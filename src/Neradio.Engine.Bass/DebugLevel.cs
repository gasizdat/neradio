#if DEBUG
using ManagedBass;
using Neradio.Core.Playback.Abstractions;

namespace Neradio.Engine.Bass;

// The app tests' ear on the phone, which has no audio meter to read: the mix's peak, from 0 to 1, over
// the last 20 ms it played, lowered as for a prompt, before the device's volume. 0 while nothing plays.
public static class DebugLevel
{
    public static float Of(IAudioEngine engine)
    {
        var mixer = ((BassEngine)engine).Mixer;
        var levels = new float[1];
        var flags = LevelRetrievalFlags.Mono | LevelRetrievalFlags.VolPan;
        return ManagedBass.Bass.ChannelGetLevel(mixer, levels, 0.02f, flags) ? levels[0] : 0;
    }
}
#endif
