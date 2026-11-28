namespace Neradio.Core.Playback.Abstractions;

// Decodes and mixes the streams the core downloads.
public interface IAudioEngine
{
    // A stream opened while another one's audio plays stays silent until about 4 seconds of its own
    // are buffered and that audio has run out, or, when that stream leaves, until they crossfade.
    IAudioStream Open(string contentType);

    // From 0 to 1, for every stream, the ones opened later included.
    void SetVolume(float volume);
}
