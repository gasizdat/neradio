namespace Neradio.Core.Playback.Abstractions;

// Decodes and mixes the streams the core downloads.
public interface IAudioEngine
{
    // A stream opened while another one's audio plays stays silent until about 4 seconds of its own
    // are buffered and the other one gives way: once its audio has run out after PlayOut, when it
    // leaves, with a crossfade, or once it's disposed. One that rebuffers keeps its place. The bands
    // are its equalizer's 10 gains in dB, as IAudioStream.SetBands takes them.
    IAudioStream Open(string contentType, float[] bands);

    // From 0 to 1, for every stream, the ones opened later included.
    void SetVolume(float volume);
}
