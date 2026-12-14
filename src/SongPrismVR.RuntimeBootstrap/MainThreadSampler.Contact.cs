using System.Numerics;
using System.Diagnostics;
using System.Runtime.InteropServices;
using SongPrismVR.Core;

namespace Doorstop;

internal sealed partial class MainThreadSampler
{
    private readonly ContactSettings _contact = VrSettingsRuntime.Current.Contact;
    private readonly List<HeadTarget> _heads = new();
    private readonly Dictionary<string, IntPtr> _transformCalls = new();
    private readonly ContactLatch _contactLatch = new();
    private long _motionStamp;
    private bool _contactActive;
    private int _contactSerial;
    private long _contactTick, _scanAfter, _nextSample, _retryAfter;

    private readonly record struct LocalPose(Vector3 Position, Quaternion Rotation, Vector3 Scale);

    private sealed class HeadTarget
    {
        public IntPtr Bone;
        public nuint Handle;
        public int Index;
        public readonly ContactMotion Motion = new();
        public LocalPose Original, Written;
        public bool Applied;
        public int Mask;
    }

    private void UpdateContact(IntPtr core, IntPtr eye, IntPtr left, IntPtr right, float scale)
    {
        long now = Environment.TickCount64;
        if (!_contact.Enabled || now < _retryAfter) return;
        try
        {
            var frame = ContactInput.Read();
            if (frame.Tracked == 0 && !_contactActive) return;
            if (scale <= 0 || !ContactConsent.IsAccepted())
            {
                ResetContact(core);
                _retryAfter = now + 500;
                return;
            }
            if (frame.Tracked == 0)
            {
                if (_contactActive)
                {
                    foreach (HeadTarget head in _heads)
                    {
                        RestoreHead(core, head);
                        head.Motion.Reset();
                        head.Mask = 0;
                    }
                    for (int i = 0; i < _markers.Length; i++) SetMarker(core, i, null, scale, false);
                }
                return;
            }
            long stamp = Stopwatch.GetTimestamp();
            float dt = _motionStamp == 0 ? 1f / 60 :
                Math.Clamp((stamp - _motionStamp) / (float)Stopwatch.Frequency, .001f, .05f);
            _motionStamp = stamp;
            _contactActive = true;
            _contactTick = now;
            if (now >= _scanAfter)
            {
                FindHeads(core);
                _scanAfter = now + (_heads.Count == 0 ? 1000 : 4000);
            }

            Vector3 origin = (UnboxContact<Vector3>(left) + UnboxContact<Vector3>(right)) * .5f;
            Quaternion view = ReadContact<Quaternion>(core, eye, "get_rotation");
            Vector3? World(Vector3? point) => point.HasValue
                ? origin + Vector3.Transform(point.Value * scale, view) : null;
            Vector3? l = World(frame.Left), r = World(frame.Right);
            bool sample = RuntimeProbe.LoggingEnabled && _contact.ShowLocations && now >= _nextSample;
            if (sample) _nextSample = now + 80;
            int mask = 0, live = 0;
            foreach (var head in _heads)
            {
                if (!IsUnityObjectAlive(core, head.Bone)) continue;
                RestoreHead(core, head);
                IntPtr go = InvokeInstanceObject(core, "UnityEngine", "Component", "get_gameObject", head.Bone);
                if (!InvokeInstanceBool(core, "UnityEngine", "GameObject", "get_activeInHierarchy", go)) continue;
                live++;
                Vector3 pivot = ReadContact<Vector3>(core, head.Bone, "get_position");
                // The shared Head pivot is at the base of the skull. Move the
                // sphere up to cover the face and crown, not the neck.
                Vector3 center = pivot + Vector3.UnitY * .085f;
                int hit = ContactMotion.Measure(center, .125f + .035f * scale, l, r, out Vector3 push);
                mask |= hit;
                bool changed = head.Mask != hit;
                head.Mask = hit;
                bool moving = head.Motion.Moving;
                if (_contact.MotionEnabled && (hit != 0 || moving))
                {
                    head.Motion.Step(push, _contact.Head, dt);
                    if (head.Motion.Moving) ApplyHead(core, head);
                }
                if (RuntimeProbe.LoggingEnabled && (changed || sample || (moving && !head.Motion.Moving)))
                {
                    Vector3 target = Vector3.Transform(center - origin, Quaternion.Inverse(view)) / scale;
                    Vector3 actual = ReadContact<Vector3>(core, head.Bone, "get_position");
                    Vector3 local = ReadContact<Vector3>(core, head.Bone, "get_localPosition");
                    Vector3 basis = head.Applied ? head.Original.Position : local;
                    ContactLog(changed ? "edge" : "sample", FormattableString.Invariant(
                        $"tick={now};node={head.Index};mask={hit};tracked={frame.Tracked};target={target.X:F5},{target.Y:F5},{-target.Z:F5};eye={origin.X:F5},{origin.Y:F5},{origin.Z:F5};scale={scale:F4};base={basis.X:F6},{basis.Y:F6},{basis.Z:F6};local={local.X:F6},{local.Y:F6},{local.Z:F6};delta={(actual-pivot).Length():F7};frame={_lastStereoPumpFrameCount}"));
                }
            }
            if (live < _heads.Count) _scanAfter = Math.Min(_scanAfter, now + 500);
            int entered = live > 0 ? _contactLatch.Update(mask, frame.Tracked) : 0;
            if (entered != 0 && _contact.HapticsEnabled) ContactInput.Pulse(entered);
            if (_contact.ShowLocations)
            {
                SetMarker(core, 0, l, scale, (mask & 1) != 0);
                SetMarker(core, 1, r, scale, (mask & 2) != 0);
            }
        }
        catch (Exception e)
        {
            ContactLog("error", e.Message);
            ResetContact(core);
            _retryAfter = now + 5000;
        }
    }

    // Discover only common skin transforms. Never use model IDs, outfit names
    // or paths. Multiple visible meshes can reference the same head.
    private void FindHeads(IntPtr core)
    {
        var skins = FindClass(core, "UnityEngine", "SkinnedMeshRenderer");
        var visible = FindMethod(core, "UnityEngine", "Renderer", "get_isVisible");
        var bones = FindMethod(skins, "get_bones");
        HashSet<IntPtr> found = new();
        HashSet<IntPtr> seen = new();
        foreach (IntPtr skin in FindObjectsOfTypeAll(core, skins, 32768))
        {
            if (!UnboxContact<bool>(Invoke(visible, skin))) continue;
            foreach (IntPtr bone in ReadObjectArray(Invoke(bones, skin), 2048))
            {
                if (!seen.Add(bone)) continue;
                if (InvokeInstanceString(core, "UnityEngine", "Object", "get_name", bone) == "Head")
                    found.Add(bone);
            }
        }
        for (int i = _heads.Count - 1; i >= 0; i--)
        {
            HeadTarget old = _heads[i];
            if (found.Remove(old.Bone)) continue;
            RestoreHead(core, old);
            FreeGcHandle(ref old.Handle);
            _heads.RemoveAt(i);
        }
        foreach (IntPtr bone in found)
            _heads.Add(new HeadTarget { Bone = bone, Index = ++_contactSerial, Handle = RootObject(bone, "contact head") });
        ContactLog("targets", $"heads={_heads.Count};scanMs={Environment.TickCount64 - _contactTick}");
    }

    private LocalPose ReadLocal(IntPtr core, IntPtr bone) => new(
        ReadContact<Vector3>(core, bone, "get_localPosition"),
        ReadContact<Quaternion>(core, bone, "get_localRotation"),
        ReadContact<Vector3>(core, bone, "get_localScale"));

    private void ApplyHead(IntPtr core, HeadTarget head)
    {
        IntPtr bone = head.Bone;
        IntPtr parent = Invoke(TransformMethod(core, "get_parent"), bone);
        if (parent == IntPtr.Zero) return;
        var motion = head.Motion;
        Vector3 position = ReadContact<Vector3>(core, bone, "get_position");
        var parentRotation = ReadContact<Quaternion>(core, parent, "get_rotation");
        Quaternion tilt = Quaternion.Inverse(parentRotation) * motion.Rotation * parentRotation;
        LocalPose basis = ReadLocal(core, bone);
        head.Original = basis;
        CallContactValue(TransformMethod(core, "set_position", 1), bone, position + motion.Offset);
        head.Written = new(ReadContact<Vector3>(core, bone, "get_localPosition"),
            Quaternion.Normalize(tilt * basis.Rotation), basis.Scale * motion.Scale);
        head.Applied = true;
        CallContactValue(TransformMethod(core, "set_localRotation", 1), bone, head.Written.Rotation);
        CallContactValue(TransformMethod(core, "set_localScale", 1), bone, head.Written.Scale);
    }

    // Restore each channel only if the game hasn't animated it since our write.
    private void RestoreHead(IntPtr core, HeadTarget head)
    {
        if (!head.Applied || !IsUnityObjectAlive(core, head.Bone)) return;
        LocalPose current = ReadLocal(core, head.Bone);
        if (current.Position == head.Written.Position)
            CallContactValue(TransformMethod(core, "set_localPosition", 1), head.Bone, head.Original.Position);
        if (Math.Abs(Quaternion.Dot(current.Rotation, head.Written.Rotation)) >= .999999f)
            CallContactValue(TransformMethod(core, "set_localRotation", 1), head.Bone, head.Original.Rotation);
        if (current.Scale == head.Written.Scale)
            CallContactValue(TransformMethod(core, "set_localScale", 1), head.Bone, head.Original.Scale);
        head.Applied = false;
    }

    private void ResetContact(IntPtr core)
    {
        if (!_contactActive) return;
        ContactLog("retiring", $"heads={_heads.Count}");
        foreach (HeadTarget head in _heads)
        {
            try { RestoreHead(core, head); }
            catch (Exception e) { ContactLog("restore-error", e.Message); }
            FreeGcHandle(ref head.Handle);
        }
        _heads.Clear();
        foreach (var marker in _markers) ReleaseMarker(core, marker);
        _markerFailed = _contactActive = false;
        _scanAfter = 0;
        // Losing the stereo session or both poses is not a physical release.
        _motionStamp = 0;
        ContactInput.Clear();
        ContactLog("retired", "complete");
    }

    private IntPtr TransformMethod(IntPtr core, string name, int count = 0)
    {
        if (!_transformCalls.TryGetValue(name, out var method))
            _transformCalls.Add(name, method = FindMethod(core, "UnityEngine", "Transform", name, count));
        return method;
    }

    private T ReadContact<T>(IntPtr core, IntPtr bone, string getter) where T : unmanaged =>
        UnboxContact<T>(Invoke(TransformMethod(core, getter), bone));

    private unsafe T UnboxContact<T>(IntPtr box) where T : unmanaged
    {
        if (box == IntPtr.Zero) throw new InvalidOperationException("No Unity value.");
        return *(T*)_api.ObjectUnbox(box);
    }

    private unsafe IntPtr CallContactValue<T>(IntPtr method, IntPtr instance, T value) where T : unmanaged
    {
        IntPtr arg = (IntPtr)(&value);
        IntPtr result = _api.RuntimeInvoke(method, instance, (IntPtr)(&arg), out var exception);
        if (exception != IntPtr.Zero) throw new InvalidOperationException(DescribeIl2CppException(exception));
        return result;
    }

    private void ContactLog(string name, string reason)
    {
        if (!RuntimeProbe.LoggingEnabled) return;
        RuntimeProbe.Append(_logPath, new ProbeEvent
        {
            TimestampUtc = DateTimeOffset.UtcNow, Event = "contact-" + name,
            BootstrapVersion = RuntimeProbe.BootstrapVersion, ProcessId = Environment.ProcessId,
            Architecture = RuntimeInformation.ProcessArchitecture.ToString(), Scene = _stereoPumpScene,
            Reason = reason
        });
    }
}
