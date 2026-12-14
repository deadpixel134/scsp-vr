namespace Doorstop;

// Delay the short action until release, even when the panel is bound to a face button.
internal sealed class PanelGesture
{
    internal enum Action { None, HandPanel, Settings }
    private long? _pressedAt;
    private long _debounceUntil;
    private bool _waitForRelease;
    public bool Enabled { get; private set; }

    public PanelGesture(bool enabled) => Enabled = enabled;

    public void Cancel()
    {
        _pressedAt = null;
        _waitForRelease = true;
    }

    public Action Update(bool active, float value, long now, bool menuVisible)
    {
        if (!active || !float.IsFinite(value))
        {
            Cancel();
            return Action.None;
        }
        if (_waitForRelease)
        {
            if (value <= .25f) _waitForRelease = false;
            return Action.None;
        }
        if (!_pressedAt.HasValue)
        {
            if (value >= .72f)
            {
                if (now < _debounceUntil) Cancel();
                else _pressedAt = now;
            }
            return Action.None;
        }
        if (now - _pressedAt.Value >= 800)
        {
            Cancel();
            _waitForRelease = value > .25f;
            return Action.Settings;
        }
        if (value > .25f) return Action.None;
        _pressedAt = null;
        if (menuVisible) return Action.None;
        _debounceUntil = now + 250;
        Enabled = !Enabled;
        return Action.HandPanel;
    }
}
