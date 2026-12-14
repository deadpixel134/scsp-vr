using SongPrismVR.Core;

namespace Doorstop;

// XR and Unity run at different rates. Publish presses, not transient frame states.
internal sealed class LiveFollowButton
{
    private static int _presses;
    private bool _armed;
    internal static int Presses => Volatile.Read(ref _presses);

    internal void Sample(bool? down)
    {
        if (_armed && down == true) Interlocked.Increment(ref _presses);
        // Require a released sample after focus loss or closing the settings menu.
        _armed = down == false;
    }
}

internal sealed class LiveCameraFollow
{
    private int _seen = LiveFollowButton.Presses;
    private bool _wasLive;
    private bool? _saved;
    internal bool Following { get; private set; }

    internal void ApplyDefault(bool follow)
    {
        if (_saved == follow) return;
        _saved = Following = follow;
    }

    internal void Update(bool live)
    {
        int presses = LiveFollowButton.Presses;
        if (live && _wasLive && ((_seen ^ presses) & 1) != 0)
            Following = !Following;
        _seen = presses;
        _wasLive = live;
    }

    // Only the translation origin moves. Keep the original orientation and all
    // headset, locomotion and world-drag offsets when the last origin freezes.
    internal TrackingVector3 Origin { get; set; }

    internal void Observe(TrackingVector3 source)
    {
        if (Following) Origin = source;
    }
}
