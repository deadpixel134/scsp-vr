using System.Numerics;
using System.Runtime.InteropServices;
using SongPrismVR.Core;

namespace Doorstop;

internal readonly record struct ContactFrame(Vector3? Left, Vector3? Right)
{
    internal int Tracked => (Left.HasValue ? 1 : 0) | (Right.HasValue ? 2 : 0);
}

// Only the XR thread owns the session. Unity reads the latest pair of poses
// and queues entry edges without holding the lock during scene traversal.
internal static class ContactInput
{
    private static readonly object Sync = new();
    private static ContactFrame _latest;
    private static long _stamp;
    private static int _pending;

    public static ContactFrame Read()
    {
        lock (Sync) return Environment.TickCount64 - _stamp <= 150 ? _latest : default;
    }

    public static void Pulse(int hands)
    {
        lock (Sync) _pending |= hands & _latest.Tracked;
    }

    public static int Publish(ContactFrame frame)
    {
        lock (Sync)
        {
            long now = Environment.TickCount64;
            int result = now - _stamp <= 150 ? _pending & frame.Tracked : 0;
            _pending = 0;
            _latest = frame;
            _stamp = now;
            return result;
        }
    }

    public static void Clear() => Publish(default);
}

internal sealed partial class OpenXrControllerActions
{
    private ContactSettings _contactSettings = new();
    private ContactFrame _contactFrame;
    private IntPtr _haptic;
    private ApplyHapticDelegate? _applyHaptic;

    [StructLayout(LayoutKind.Sequential)]
    private struct HapticActionInfo
    {
        public int Type;
        public IntPtr Next, Action;
        public ulong SubactionPath;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HapticVibration
    {
        public int Type;
        public IntPtr Next;
        public long Duration;
        public float Frequency, Amplitude;
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate int ApplyHapticDelegate(IntPtr session, ref HapticActionInfo info, ref HapticVibration effect);

    public void UpdateContact(bool stereo)
    {
        if (!_contactSettings.Enabled) return;
        int entered = ContactInput.Publish(stereo ? _contactFrame : default);
        if (entered == 0 || _applyHaptic == null || !_contactSettings.HapticsEnabled ||
            _contactSettings.HapticStrengthPercent == 0 || _contactSettings.HapticDurationMs == 0 ||
            !ContactConsent.IsAccepted()) return;

        void Apply(ulong path)
        {
            HapticActionInfo info = new() { Type = 59, Action = _haptic, SubactionPath = path };
            HapticVibration pulse = new()
            {
                Type = 13, Duration = (long)(_contactSettings.HapticDurationMs * 1_000_000),
                Amplitude = (float)(_contactSettings.HapticStrengthPercent / 100)
            };
            int result = _applyHaptic(_session, ref info, ref pulse);
            Log("contact-pulse", $"hand={HandName(path == _leftHandPath ? VrHand.Left : VrHand.Right)};result={result};tick={Environment.TickCount64}");
        }
        if ((entered & 1) != 0) Apply(_leftHandPath);
        if ((entered & 2) != 0) Apply(_rightHandPath);
    }
}
