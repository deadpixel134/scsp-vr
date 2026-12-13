namespace SongPrismVR.Core;

/// <summary>Wait for complete pairs from one settled live camera before overlapping work.</summary>
public struct LiveCopyGate
{
    private long _started;
    private long _last;
    private bool _active;

    public bool Observe(long now, bool live, bool dynamicUi)
    {
        if (!live || dynamicUi)
        {
            this = default;
            return false;
        }
        if (!_active || now < _last || now - _last >= 750)
        {
            _active = true;
            _started = now;
        }
        _last = now;
        return now - _started >= 2_000;
    }
}
