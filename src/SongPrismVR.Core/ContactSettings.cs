using System.Globalization;

namespace SongPrismVR.Core;

public sealed class ContactSettings
{
    public bool Enabled { get; set; }
    public bool BodyEnabled { get; set; }
    public bool MotionEnabled { get; set; } = true;
    public bool ShowLocations { get; set; }
    public bool HapticsEnabled { get; set; } = true;
    public double HapticStrengthPercent { get; set; } = 15;
    public double HapticDurationMs { get; set; } = 30;
    public ContactResponse Head { get; set; } = new();

    public ContactResponse Chest { get; set; } = new();
    public ContactResponse Thighs { get; set; } = new();
    public ContactResponse Pelvis { get; set; } = new();

    internal static bool Nonnegative(double n) => double.IsFinite(n) && BitConverter.DoubleToInt64Bits(n) >= 0;

    public static bool TryParseNumber(string text, out double value)
    {
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            || !Nonnegative(value) || text.TrimStart().StartsWith("-", StringComparison.Ordinal)) return false;
        return value != 0 || !text.Split('e', 'E')[0].Any(c => c >= '1' && c <= '9');
    }

    public bool IsValid()
    {
        double ns = HapticDurationMs * 1_000_000;
        return Nonnegative(HapticStrengthPercent) && HapticStrengthPercent <= 100 &&
            (HapticStrengthPercent == 0 || (float)(HapticStrengthPercent / 100) > 0) &&
            Nonnegative(HapticDurationMs) && ns < 9223372036854775808d &&
            (HapticDurationMs == 0 || ns >= 1) &&
            Head?.IsValid() == true && Chest?.IsValid() == true &&
            Thighs?.IsValid() == true && Pelvis?.IsValid() == true;
    }

    public static ContactSettings Gated(ContactSettings? requested, bool accepted) =>
        accepted && requested?.IsValid() == true ? requested : new ContactSettings();
}

// A hand touching several targets counts as one continuous contact. Losing
// tracking cannot prove separation. Wait for a tracked sample outside all targets.
public sealed class ContactLatch
{
    private int _held;

    public int Update(int touching, int tracked)
    {
        int entered = touching & tracked & ~_held;
        _held = (_held & ~tracked) | (touching & tracked);
        return entered;
    }
}
