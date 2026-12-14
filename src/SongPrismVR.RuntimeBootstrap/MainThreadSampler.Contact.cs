using System.Numerics;
using System.Diagnostics;
using System.Runtime.InteropServices;
using SongPrismVR.Core;

namespace Doorstop;

internal sealed partial class MainThreadSampler
{
    private readonly ContactSettings _contact = VrSettingsRuntime.Current.Contact;
    private readonly List<ContactTarget> _contactTargets = new();
    private readonly Dictionary<string, IntPtr> _transformCalls = new();
    private readonly ContactLatch _contactLatch = new();
    private long _motionStamp;
    private bool _contactActive;
    private int _contactSerial;
    private long _contactTick, _scanAfter, _nextSample, _retryAfter;

    private readonly record struct LocalPose(Vector3 Position, Quaternion Rotation, Vector3 Scale);

    private enum ContactPart { Head, Chest, Thigh, Pelvis }

    private readonly record struct ContactSample(bool Changed, Vector3 Xr, Vector3 Pivot, int Tracked, float Radius);

    private sealed class ContactTarget
    {
        public IntPtr Bone, End;
        public nuint Handle, EndHandle;
        public ContactPart Part;
        public string Name = "";
        public float MotionWeight;
        public int Index;
        public readonly ContactMotion Motion = new();
        public LocalPose Original, Written;
        public bool Applied, Live;
        public ContactSample? PendingLog;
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
                    foreach (ContactTarget target in _contactTargets)
                    {
                        RestoreContactMotion(core, target);
                        target.Motion.Reset();
                        target.Mask = 0;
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
                FindContactTargets(core);
                _scanAfter = now + (_contactTargets.Count == 0 ? 1000 : 4000);
            }

            Vector3 origin = (UnboxContact<Vector3>(left) + UnboxContact<Vector3>(right)) * .5f;
            Quaternion view = ReadContact<Quaternion>(core, eye, "get_rotation");
            Vector3? World(Vector3? point) => point.HasValue
                ? origin + Vector3.Transform(point.Value * scale, view) : null;
            Vector3? l = World(frame.Left), r = World(frame.Right);
            bool sample = RuntimeProbe.LoggingEnabled && _contact.ShowLocations && now >= _nextSample;
            if (sample) _nextSample = now + 80;
            // Measure every target against the animated pose before applying any
            // offsets. In particular, Hips is an ancestor of the other targets.
            foreach (var target in _contactTargets)
            {
                RestoreContactMotion(core, target);
                target.Live = false;
            }
            int mask = 0, live = 0;
            foreach (var target in _contactTargets)
            {
                if (!IsUnityObjectAlive(core, target.Bone) ||
                    (target.End != IntPtr.Zero && !IsUnityObjectAlive(core, target.End))) continue;
                IntPtr go = InvokeInstanceObject(core, "UnityEngine", "Component", "get_gameObject", target.Bone);
                if (!InvokeInstanceBool(core, "UnityEngine", "GameObject", "get_activeInHierarchy", go))
                {
                    target.Motion.Reset();
                    target.Mask = 0;
                    continue;
                }

                target.Live = true;
                live++;
                Vector3 pivot = ReadContact<Vector3>(core, target.Bone, "get_position");
                (Vector3 center, float radius, ContactResponse profile) = ContactGeometry(core, target, pivot, scale);
                int hit = ContactMotion.Measure(center, radius, l, r, out Vector3 push);
                mask |= hit;
                bool changed = target.Mask != hit;
                target.Mask = hit;
                bool moving = target.Motion.Moving;
                if (_contact.MotionEnabled && (hit != 0 || moving)) target.Motion.Step(push, profile, dt);

                if (RuntimeProbe.LoggingEnabled && (changed || sample || (moving && !target.Motion.Moving)))
                {
                    Vector3 xr = Vector3.Transform(center - origin, Quaternion.Inverse(view)) / scale;
                    target.PendingLog = new(changed, xr, pivot, frame.Tracked, radius);
                }
            }

            // Apply Hips last so child bone writes use the original animated
            // parent transform. Their local offsets then move with the pelvis.
            foreach (var target in _contactTargets)
            {
                if (_contact.MotionEnabled && target.Live && target.Motion.Moving) ApplyContactMotion(core, target);
                if (target.PendingLog is { } entry)
                {
                    target.PendingLog = null;
                    Vector3 actual = ReadContact<Vector3>(core, target.Bone, "get_position");
                    Vector3 local = ReadContact<Vector3>(core, target.Bone, "get_localPosition");
                    Vector3 basis = target.Applied ? target.Original.Position : local;
                    ContactLog(entry.Changed ? "edge" : "sample", FormattableString.Invariant(
                        $"tick={now};node={target.Index};bone={target.Name};part={target.Part};mask={target.Mask};tracked={entry.Tracked};target={entry.Xr.X:F5},{entry.Xr.Y:F5},{-entry.Xr.Z:F5};eye={origin.X:F5},{origin.Y:F5},{origin.Z:F5};scale={scale:F4};radius={entry.Radius:F5};base={basis.X:F6},{basis.Y:F6},{basis.Z:F6};local={local.X:F6},{local.Y:F6},{local.Z:F6};delta={(actual-entry.Pivot).Length():F7};frame={_lastStereoPumpFrameCount}"));
                }
            }
            if (live < _contactTargets.Count) _scanAfter = Math.Min(_scanAfter, now + 500);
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

    private (Vector3 Center, float Radius, ContactResponse Profile) ContactGeometry(
        IntPtr core, ContactTarget target, Vector3 pivot, float scale)
    {
        if (target.Part == ContactPart.Head)
            return (pivot + Vector3.UnitY * .085f, .125f + .035f * scale, _contact.Head);
        if (target.Part == ContactPart.Pelvis)
            return (pivot, .090f + .018f * scale, _contact.Pelvis);

        Vector3 end = ReadContact<Vector3>(core, target.End, "get_position");
        return target.Part == ContactPart.Chest
            ? (end, .060f + .018f * scale, _contact.Chest)
            : (Vector3.Lerp(pivot, end, .36f), .074f + .018f * scale, _contact.Thighs);
    }

    // Use visible skin transforms and match parent links within each rig.
    // Outfits can share the same transforms, so each pointer is scanned once.
    private void FindContactTargets(IntPtr core)
    {
        var skins = FindClass(core, "UnityEngine", "SkinnedMeshRenderer");
        var visible = FindMethod(core, "UnityEngine", "Renderer", "get_isVisible");
        var bones = FindMethod(skins, "get_bones");
        HashSet<IntPtr> seen = new();
        Dictionary<IntPtr, string> names = new();
        Dictionary<(IntPtr, string), IntPtr> children = new();
        foreach (IntPtr skin in FindObjectsOfTypeAll(core, skins, 32768))
        {
            if (!UnboxContact<bool>(Invoke(visible, skin))) continue;
            foreach (IntPtr bone in ReadObjectArray(Invoke(bones, skin), 2048))
            {
                if (!seen.Add(bone) || !IsUnityObjectAlive(core, bone)) continue;
                string? name = InvokeInstanceString(core, "UnityEngine", "Object", "get_name", bone);
                if (name == "Head")
                    names.Add(bone, name);
                else if (_contact.BodyEnabled && name is
                    "Spine2" or "Hips" or "OPAI_L0" or "OPAI_R0" or "OPAI_L1" or "OPAI_R1"
                    or "LeftUpLeg" or "RightUpLeg" or "LeftLeg" or "RightLeg")
                {
                    names.Add(bone, name);
                    var parent = Invoke(TransformMethod(core, "get_parent"), bone);
                    children.TryAdd((parent, name), bone);
                }
            }
        }

        Dictionary<IntPtr, (ContactPart Part, string Name, IntPtr End, float Weight)> found = new();
        foreach (var (bone, name) in names)
        {
            if (name == "Head") found.Add(bone, (ContactPart.Head, name, IntPtr.Zero, 1));
            else if (name == "Spine2")
            {
                AddChain(bone, "OPAI_L0", "OPAI_L1", ContactPart.Chest, .85f);
                AddChain(bone, "OPAI_R0", "OPAI_R1", ContactPart.Chest, .85f);
            }
            else if (name == "Hips")
            {
                bool left = AddChain(bone, "LeftUpLeg", "LeftLeg", ContactPart.Thigh, .30f);
                bool right = AddChain(bone, "RightUpLeg", "RightLeg", ContactPart.Thigh, .30f);
                if (left || right) found.Add(bone, (ContactPart.Pelvis, name, IntPtr.Zero, .18f));
            }
        }

        bool AddChain(IntPtr parent, string rootName, string endName, ContactPart part, float weight)
        {
            if (!children.TryGetValue((parent, rootName), out var root) ||
                !children.TryGetValue((root, endName), out var end)) return false;
            found.Add(root, (part, rootName, end, weight));
            return true;
        }

        for (int i = _contactTargets.Count - 1; i >= 0; i--)
        {
            ContactTarget old = _contactTargets[i];
            if (found.TryGetValue(old.Bone, out var match) && old.End == match.End)
            {
                found.Remove(old.Bone);
                continue;
            }
            RestoreContactMotion(core, old);
            FreeGcHandle(ref old.Handle);
            FreeGcHandle(ref old.EndHandle);
            _contactTargets.RemoveAt(i);
        }
        foreach (var (bone, match) in found)
        {
            ContactTarget target = new()
            {
                Bone = bone, End = match.End, Index = ++_contactSerial, Part = match.Part,
                Name = match.Name, MotionWeight = match.Weight
            };
            // Register before acquiring handles so ResetContact owns partial acquisitions.
            _contactTargets.Add(target);
            target.Handle = RootObject(bone, "contact bone");
            if (target.End != IntPtr.Zero) target.EndHandle = RootObject(target.End, "contact endpoint");
        }
        _contactTargets.Sort((a, b) => a.Part.CompareTo(b.Part));
        ContactLog("targets", $"heads={_contactTargets.Count(t => t.Part == ContactPart.Head)};" +
            $"chest={_contactTargets.Count(t => t.Part == ContactPart.Chest)};" +
            $"thighs={_contactTargets.Count(t => t.Part == ContactPart.Thigh)};" +
            $"pelvis={_contactTargets.Count(t => t.Part == ContactPart.Pelvis)};scanMs={Environment.TickCount64 - _contactTick}");
    }

    private LocalPose ReadLocal(IntPtr core, IntPtr bone) => new(
        ReadContact<Vector3>(core, bone, "get_localPosition"),
        ReadContact<Quaternion>(core, bone, "get_localRotation"),
        ReadContact<Vector3>(core, bone, "get_localScale"));

    private void ApplyContactMotion(IntPtr core, ContactTarget target)
    {
        IntPtr bone = target.Bone;
        IntPtr parent = Invoke(TransformMethod(core, "get_parent"), bone);
        if (parent == IntPtr.Zero) return;
        var motion = target.Motion;
        float weight = target.MotionWeight;
        Vector3 position = ReadContact<Vector3>(core, bone, "get_position");
        var parentRotation = ReadContact<Quaternion>(core, parent, "get_rotation");
        Quaternion tilt = Quaternion.Inverse(parentRotation) *
            Quaternion.Slerp(Quaternion.Identity, motion.Rotation, weight) * parentRotation;
        LocalPose basis = ReadLocal(core, bone);
        target.Original = basis;
        CallContactValue(TransformMethod(core, "set_position", 1), bone, position + motion.Offset * weight);
        target.Written = new(ReadContact<Vector3>(core, bone, "get_localPosition"),
            Quaternion.Normalize(tilt * basis.Rotation), basis.Scale * Vector3.Lerp(Vector3.One, motion.Scale, weight));
        target.Applied = true;
        CallContactValue(TransformMethod(core, "set_localRotation", 1), bone, target.Written.Rotation);
        CallContactValue(TransformMethod(core, "set_localScale", 1), bone, target.Written.Scale);
    }

    // Restore each channel only if the game hasn't animated it since our write.
    private void RestoreContactMotion(IntPtr core, ContactTarget target)
    {
        if (!target.Applied || !IsUnityObjectAlive(core, target.Bone)) return;
        LocalPose current = ReadLocal(core, target.Bone);
        if (current.Position == target.Written.Position)
            CallContactValue(TransformMethod(core, "set_localPosition", 1), target.Bone, target.Original.Position);
        if (Math.Abs(Quaternion.Dot(current.Rotation, target.Written.Rotation)) >= .999999f)
            CallContactValue(TransformMethod(core, "set_localRotation", 1), target.Bone, target.Original.Rotation);
        if (current.Scale == target.Written.Scale)
            CallContactValue(TransformMethod(core, "set_localScale", 1), target.Bone, target.Original.Scale);
        target.Applied = false;
    }

    private void ResetContact(IntPtr core)
    {
        if (!_contactActive) return;
        ContactLog("retiring", $"targets={_contactTargets.Count}");
        foreach (ContactTarget target in _contactTargets)
        {
            try { RestoreContactMotion(core, target); }
            catch (Exception e) { ContactLog("restore-error", e.Message); }
            FreeGcHandle(ref target.Handle);
            FreeGcHandle(ref target.EndHandle);
        }
        _contactTargets.Clear();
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
