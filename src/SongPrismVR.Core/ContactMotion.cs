using System.Numerics;

namespace SongPrismVR.Core;

public sealed class ContactResponse
{
    public double StrengthPercent { get; set; } = 40;
    public double DurationMultiplier { get; set; } = 0.4;
    public double RangePercent { get; set; } = 75;
    public double TiltPercent { get; set; } = 50;
    public double StretchPercent { get; set; } = 45;

    private static bool Representable(double n) =>
        ContactSettings.Nonnegative(n) && float.IsFinite((float)n) && (n == 0 || (float)n > 0);

    public bool IsValid() =>
        Representable(StrengthPercent) && Representable(StrengthPercent / 100) &&
        DurationMultiplier > 0 && Representable(DurationMultiplier) && Representable(4 / DurationMultiplier) &&
        Representable(RangePercent) && Representable(.03 * RangePercent / 100) &&
        Representable(TiltPercent) && Representable(.003 * TiltPercent) &&
        Representable(StretchPercent) && Representable(StretchPercent / 50);
}

// One spring per rig node. Keep the displacement in character meters so
// scaling the virtual camera does not change the character's compliance.
public sealed class ContactMotion
{
    private Vector3 _velocity;
    private Vector3 _response;
    public Vector3 Offset { get; private set; }
    public Quaternion Rotation { get; private set; } = Quaternion.Identity;
    public Vector3 Scale { get; private set; } = Vector3.One;
    public bool Moving => _response != Vector3.Zero || _velocity != Vector3.Zero;

    public void Reset()
    {
        _response = _velocity = Offset = Vector3.Zero;
        Rotation = Quaternion.Identity;
        Scale = Vector3.One;
    }

    public static int Measure(Vector3 center, float radius, Vector3? left, Vector3? right, out Vector3 push)
    {
        Vector3 total = default;
        int Test(Vector3? hand, int bit)
        {
            if (!hand.HasValue) return 0;
            Vector3 delta = center - hand.Value;
            float distance = delta.Length();
            if (!(distance < radius)) return 0;
            if (distance > 1e-6f) total += delta * ((radius - distance) / distance);
            return bit;
        }
        int mask = Test(left, 1) | Test(right, 2);
        push = total;
        return mask;
    }

    public void Step(Vector3 push, ContactResponse settings, float seconds)
    {
        // Protect the skeleton even for extreme but valid profile values.
        Vector3 goal = Limit(push * (float)Math.Min(10, settings.StrengthPercent / 100), .045f);
        float damping = (float)Math.Clamp(4 / settings.DurationMultiplier, 1, 24);
        float remaining = Math.Clamp(seconds, 0f, .1f);
        while (remaining > 0)
        {
            float dt = Math.Min(remaining, 1f / 180);
            _velocity += ((goal - _response) * 625f - 2 * damping * _velocity) * dt;
            _response += _velocity * dt;
            remaining -= dt;
        }
        if (goal == Vector3.Zero && _response.LengthSquared() < 1e-10f && _velocity.LengthSquared() < 1e-7f)
            _response = _velocity = default;

        Offset = Limit(_response, (float)Math.Min(.05, .03 * settings.RangePercent / 100));
        Vector3 tilt = Vector3.Cross(Vector3.UnitY, _response);
        float length = tilt.Length();
        float angle = (float)Math.Min(Math.Min(.45, settings.TiltPercent * .003), length * 12);
        Rotation = length > 1e-6f ? Quaternion.CreateFromAxisAngle(tilt / length, angle) : Quaternion.Identity;
        float stretch = (float)Math.Min(.12, _response.Length() * settings.StretchPercent / 50);
        float radial = 1 / MathF.Sqrt(1 + stretch);
        Scale = new Vector3(radial, 1 + stretch, radial);
    }

    private static Vector3 Limit(Vector3 value, float maximum)
    {
        float length = value.Length();
        return length > maximum ? value * (maximum / length) : value;
    }
}
