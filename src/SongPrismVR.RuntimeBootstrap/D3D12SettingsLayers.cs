using System.Runtime.InteropServices;

namespace Doorstop;

internal static partial class D3D12OpenXrPanelRuntime
{
    private static XrPosef SettingsPose()
    {
        XrPosef pose = IdentityPose();
        pose.Position.Z = -1.2f;
        return pose;
    }

    private static readonly XrExtent2Df SettingsSize = new() { Width = 1.2f, Height = .9f };

    internal static bool HitSettings(OpenXrControllerPose aim, out float u, out float v) =>
        TryIntersectPanel(aim, SettingsPose(), SettingsSize, out u, out v) &&
        float.IsFinite(u) && float.IsFinite(v);

    // Reuse the released images until the page changes. Only the cursor pose
    // changes every frame. Neither quad writes into a game or eye texture.
    private sealed class SettingsLayers : IDisposable
    {
        private PanelResources? _surface, _cursor;
        private IntPtr _surfaceLayer, _cursorLayer, _library;
        private UploadDelegate? _upload;
        private const int CursorSize = 64;
        private bool _cursorReady;

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate int UploadDelegate(IntPtr device, IntPtr queue, IntPtr destination,
            [In] byte[] pixels, uint length, int format);

        public uint Render(SettingsMenu menu, IntPtr loader, IntPtr session, IntPtr space,
            IntPtr device, IntPtr queue, IntPtr layers, uint count,
            AcquireSwapchainImageDelegate acquire, WaitSwapchainImageDelegate wait,
            ReleaseSwapchainImageDelegate release)
        {
            if (!menu.Visible) return count;
            uint originalCount = count;
            try
            {
                if (_upload == null)
                {
                    string root = Path.GetDirectoryName(Environment.ProcessPath)!;
                    _library = NativeLibrary.Load(Path.Combine(root, "vrmod", "runtime",
                        "SongPrismVR.UnityD3D12Probe.dll"));
                    _upload = LoadExport<UploadDelegate>(_library, "spvr_upload_settings");
                }

                PanelResources Create(uint width, uint height) =>
                    CreatePanel(loader, session, new D3D12ResourceDescription { Width = width, Height = height },
                        out _, out string stage) ?? throw new InvalidOperationException(stage);

                void Upload(PanelResources panel, byte[] pixels)
                {
                    uint index = AcquireAndWaitEyeImage(panel.Swapchain, acquire, wait);
                    try
                    {
                        int hr = _upload(device, queue, panel.Images[index].Texture, pixels,
                            checked((uint)pixels.Length), checked((int)panel.Format));
                        Marshal.ThrowExceptionForHR(hr);
                    }
                    finally
                    {
                        XrSwapchainImageReleaseInfo info = new() { Type = 57 };
                        Check(release(panel.Swapchain, ref info), "release settings image");
                    }
                }

                _surface ??= Create(SettingsMenu.Width, SettingsMenu.Height);
                if (menu.Dirty)
                {
                    Upload(_surface, menu.Draw(_surface.Format is 87 or 91));
                    menu.Dirty = false;
                }
                if (menu.PointerHit && !_cursorReady)
                {
                    _cursor ??= Create(CursorSize, CursorSize);
                    Upload(_cursor, CursorPixels());
                    _cursorReady = true;
                }

                void Submit(PanelResources panel, ref IntPtr pointer, XrPosef pose, XrExtent2Df size, ulong flags)
                {
                    XrCompositionLayerQuad quad = new()
                    {
                        Type = XrTypeCompositionLayerQuad, Space = space, LayerFlags = flags,
                        Pose = pose, Size = size,
                        SubImage = new XrSwapchainSubImage
                        {
                            Swapchain = panel.Swapchain,
                            ImageRect = new XrRect2Di
                            {
                                Extent = new XrExtent2Di { Width = (int)panel.Width, Height = (int)panel.Height }
                            }
                        }
                    };
                    if (pointer == IntPtr.Zero) pointer = Marshal.AllocHGlobal(Marshal.SizeOf<XrCompositionLayerQuad>());
                    Marshal.StructureToPtr(quad, pointer, false);
                    Marshal.WriteIntPtr(layers, checked((int)count * IntPtr.Size), pointer);
                    count++;
                }

                Submit(_surface, ref _surfaceLayer, SettingsPose(), SettingsSize, 0);
                if (menu.PointerHit)
                {
                    XrPosef pose = SettingsPose();
                    pose.Position.X = (menu.U - .5f) * SettingsSize.Width;
                    pose.Position.Y = (.5f - menu.V) * SettingsSize.Height;
                    pose.Position.Z += .001f;
                    Submit(_cursor!, ref _cursorLayer, pose, new XrExtent2Df { Width = .034f, Height = .034f },
                        XrCompositionLayerBlendTextureSourceAlphaBit);
                }
            }
            catch (Exception error)
            {
                menu.Close();
                Dispose();
                Append("vr-settings-layer-failure", error);
                return originalCount;
            }
            return count;
        }

        private static byte[] CursorPixels()
        {
            byte[] pixels = new byte[CursorSize * CursorSize * 4];
            for (int y = 0; y < CursorSize; y++)
            for (int x = 0; x < CursorSize; x++)
            {
                float dx = x - 31.5f, dy = y - 31.5f;
                float radius = MathF.Sqrt(dx * dx + dy * dy);
                if (radius is > 28 or (> 8 and < 16)) continue;
                int i = (y * CursorSize + x) * 4;
                if (radius is <= 5 or (>= 19 and <= 25))
                    pixels[i] = pixels[i + 1] = pixels[i + 2] = 255;
                pixels[i + 3] = 255;
            }
            return pixels;
        }

        public void Dispose()
        {
            _surface?.Dispose();
            _cursor?.Dispose();
            _surface = _cursor = null;
            _cursorReady = false;
            Marshal.FreeHGlobal(_surfaceLayer);
            Marshal.FreeHGlobal(_cursorLayer);
            _surfaceLayer = _cursorLayer = IntPtr.Zero;
            _upload = null;
            if (_library != IntPtr.Zero) NativeLibrary.Free(_library);
            _library = IntPtr.Zero;
        }
    }
}
