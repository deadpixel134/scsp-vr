using System.Numerics;

namespace Doorstop;

internal sealed partial class MainThreadSampler
{
    private readonly ContactMarker[] _markers = { new(), new() };
    private bool _markerFailed;

    // Markers are visual only. Destroy the built-in primitive's collider
    // before activating it and keep its private material out of shared assets.
    private sealed class ContactMarker
    {
        public IntPtr Object, Material, Transform;
        public nuint ObjectHandle, MaterialHandle, TransformHandle;
        public bool Visible;
        public bool? Touching;
    }

    private void SetMarker(IntPtr core, int index, Vector3? point, float scale, bool touching)
    {
        if (_markerFailed) return;
        var marker = _markers[index];
        try
        {
            if (point == null)
            {
                if (marker.Visible && IsUnityObjectAlive(core, marker.Object))
                    InvokeInstanceBooleanSetter(core, "UnityEngine", "GameObject", "SetActive", marker.Object, false);
                marker.Visible = false;
                return;
            }
            if (!IsUnityObjectAlive(core, marker.Object) || !IsUnityObjectAlive(core, marker.Material))
            {
                ReleaseMarker(core, marker);
                CreateMarker(core, marker);
            }
            var transform = FindClass(core, "UnityEngine", "Transform");
            CallContactValue(FindMethod(transform, "set_position", 1), marker.Transform, point.Value);
            CallContactValue(FindMethod(transform, "set_localScale", 1), marker.Transform, new Vector3(.07f * scale));
            if (touching != marker.Touching)
            {
                IntPtr color = touching ? BoxColor(core, 1, .32f, .015f, 1) : BoxColor(core, 0, .85f, .8f, 1);
                InvokeWithObjectArgument(FindMethod(core, "UnityEngine", "Material", "set_color", 1), marker.Material, color);
                marker.Touching = touching;
                ContactLog("marker", $"hand={index};color={(touching ? "orange" : "teal")}");
            }
            if (!marker.Visible)
            {
                InvokeInstanceBooleanSetter(core, "UnityEngine", "GameObject", "SetActive", marker.Object, true);
                marker.Visible = true;
            }
        }
        catch (Exception e)
        {
            _markerFailed = true;
            ContactLog("marker-error", e.Message);
            foreach (var item in _markers) ReleaseMarker(core, item);
        }
    }

    private void CreateMarker(IntPtr core, ContactMarker marker)
    {
        IntPtr go = FindClass(core, "UnityEngine", "GameObject");
        marker.Object = CallContactValue(FindMethod(go, "CreatePrimitive", 1), IntPtr.Zero, 0); // Sphere
        marker.ObjectHandle = RootObject(marker.Object, "contact marker");
        InvokeInstanceBooleanSetter(core, "UnityEngine", "GameObject", "SetActive", marker.Object, false);
        IntPtr component = FindMethodBySignature(go, "GetComponent", "System.Type");
        IntPtr collider = InvokeWithObjectArgument(component, marker.Object,
            GetManagedType(FindClassAcrossImages("UnityEngine", "Collider")));
        if (collider != IntPtr.Zero)
        {
            InvokeInstanceBooleanSetter(FindImage("UnityEngine.PhysicsModule.dll"), "UnityEngine", "Collider",
                "set_enabled", collider, false);
            DestroyContactObject(core, collider);
        }
        marker.Transform = Invoke(FindMethod(go, "get_transform"), marker.Object);
        marker.TransformHandle = RootObject(marker.Transform, "marker transform");
        var rendererClass = FindClass(core, "UnityEngine", "Renderer");
        IntPtr renderer = InvokeWithObjectArgument(component, marker.Object, GetManagedType(rendererClass));
        if (renderer == IntPtr.Zero) throw new InvalidOperationException("Missing marker renderer.");
        marker.Material = Invoke(FindMethod(rendererClass, "get_material"), renderer);
        marker.MaterialHandle = RootObject(marker.Material, "marker material");
        var find = FindMethod(core, "UnityEngine", "Shader", "Find", 1);
        foreach (string name in new[] { "Universal Render Pipeline/Unlit", "Unlit/Color", "Sprites/Default" })
        {
            var shader = InvokeWithObjectArgument(find, IntPtr.Zero, NewManagedString(name));
            if (shader == IntPtr.Zero) continue;
            InvokeWithObjectArgument(FindMethod(core, "UnityEngine", "Material", "set_shader", 1), marker.Material, shader);
            ContactLog("marker-shader", name);
            break;
        }
    }

    private void DestroyContactObject(IntPtr core, IntPtr instance) =>
        InvokeWithObjectArgument(FindMethod(core, "UnityEngine", "Object", "Destroy", 1), IntPtr.Zero, instance);

    private void ReleaseMarker(IntPtr core, ContactMarker marker)
    {
        try
        {
            if (IsUnityObjectAlive(core, marker.Object)) DestroyUnityGameObject(core, marker.Object);
            if (IsUnityObjectAlive(core, marker.Material)) DestroyContactObject(core, marker.Material);
        }
        catch (Exception e) { ContactLog("marker-cleanup", e.Message); }
        FreeGcHandle(ref marker.TransformHandle);
        FreeGcHandle(ref marker.MaterialHandle);
        FreeGcHandle(ref marker.ObjectHandle);
        marker.Object = marker.Material = marker.Transform = IntPtr.Zero;
        marker.Visible = false;
        marker.Touching = null;
    }
}
