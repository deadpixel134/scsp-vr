namespace SongPrismVR.Core;

public enum LiveStereoDecision { Wait, Publish, Discard, Fallback }

// Each arm refers to one writable target pair. Never carry one eye's
// completion over to the next arm, even if the same targets are reused.
public sealed class LiveStereoFrameGate
{
    private const int MaxMisses = 4;
    private int _left;
    private int _right;
    private int _misses;
    private bool _armed;

    public void Arm(int leftVersion, int rightVersion)
    {
        _left = leftVersion;
        _right = rightVersion;
        _armed = true;
    }

    public LiveStereoDecision Observe(long presentDelta, int leftVersion, int rightVersion)
    {
        if (!_armed || presentDelta <= 0)
            return LiveStereoDecision.Wait;

        _armed = false;
        // Texture.updateCount is a wrapping UInt32 and may advance more
        // than once per pass. Compare increments, not absolute versions.
        uint leftWrites = unchecked((uint)(leftVersion - _left));
        uint rightWrites = unchecked((uint)(rightVersion - _right));
        if (leftWrites != 0 && leftWrites == rightWrites)
        {
            _misses = 0;
            return LiveStereoDecision.Publish;
        }

        return ++_misses >= MaxMisses
            ? LiveStereoDecision.Fallback
            : LiveStereoDecision.Discard;
    }

    public void Reset()
    {
        _armed = false;
        _misses = 0;
    }
}
