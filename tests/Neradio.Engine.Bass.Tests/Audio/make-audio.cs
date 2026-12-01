#:package NAudio.Wasapi
#:property TargetFramework=net10.0-windows10.0.19041.0
#:property PublishAot=false
#:property AllowUnsafeBlocks=true
#:property BuiltInComInteropSupport=true

// Makes the engine tests' audio: 5 seconds of a 440 Hz tone in each format the engine decodes, a
// 660 Hz one to tell two streams apart in a crossfade, and an Ogg file of two chained streams with
// their own titles. BASSenc (MP3, Ogg Vorbis, Opus) is fetched from un4seen into a temporary
// folder, never committed; AAC comes from Windows' own encoder.
// Run on Windows, from this folder: dotnet run make-audio.cs -- .
using System.IO.Compression;
using System.Runtime.InteropServices;
using NAudio.MediaFoundation;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

const int Rate = 44100;
const int Channels = 2;
const double Seconds = 5;

var output = Path.GetFullPath(args[0]);
var bass = Path.Combine(Path.GetTempPath(), "neradio-make-audio");
using (var http = new HttpClient())
{
    foreach (var archive in new[] { "bass24", "bassenc24", "bassenc_mp324", "bassenc_ogg24", "bassenc_opus24" })
    {
        var folder = Path.Combine(bass, archive);
        if (Directory.Exists(folder))
            continue;
        var zip = await http.GetByteArrayAsync($"https://www.un4seen.com/files/{archive}.zip");
        using var stream = new MemoryStream(zip);
        ZipFile.ExtractToDirectory(stream, folder);
    }
}
foreach (var library in new[] { "bass24/x64/bass.dll", "bassenc24/x64/bassenc.dll", "bassenc_mp324/x64/bassenc_mp3.dll", "bassenc_ogg24/x64/bassenc_ogg.dll", "bassenc_opus24/x64/bassenc_opus.dll" })
{
    var path = Path.Combine(bass, library);
    NativeLibrary.Load(path);
}
Native.Check(Native.BASS_Init(0, Rate, 0, 0, 0));

Encode("tone.mp3", 440, (channel, file) => Native.BASS_Encode_MP3_StartFile(channel, "-b 64", Native.Unicode, file));
Encode("high.mp3", 660, (channel, file) => Native.BASS_Encode_MP3_StartFile(channel, "-b 64", Native.Unicode, file));
Encode("tone.ogg", 440, (channel, file) => Native.BASS_Encode_OGG_StartFile(channel, "-b 64", Native.Unicode, file));
Encode("tone.opus", 440, (channel, file) => Native.BASS_Encode_OPUS_StartFile(channel, "--bitrate 32", Native.Unicode, file));
Encode("first.ogg", 440, (channel, file) => Native.BASS_Encode_OGG_StartFile(channel, "-b 64 --serial 1 -a \"Artist One\" -t \"Title One\"", Native.Unicode, file));
Encode("second.ogg", 440, (channel, file) => Native.BASS_Encode_OGG_StartFile(channel, "-b 64 --serial 2 -a \"Artist Two\" -t \"Title Two\"", Native.Unicode, file));
var first = Path.Combine(output, "first.ogg");
var second = Path.Combine(output, "second.ogg");
byte[] chained = [.. File.ReadAllBytes(first), .. File.ReadAllBytes(second)];
File.WriteAllBytes(Path.Combine(output, "chained.ogg"), chained);
File.Delete(first);
File.Delete(second);

MediaFoundationApi.Startup();
var samples = Tone(440);
var floats = MemoryMarshal.Cast<byte, float>(samples);
var pcm = new byte[floats.Length * 2];
var shorts = MemoryMarshal.Cast<byte, short>(pcm.AsSpan());
for (var i = 0; i < floats.Length; i++)
    shorts[i] = (short)(floats[i] * short.MaxValue);
EncodeAac(pcm, Path.Combine(output, "tone.aac"));

// Windows' ADTS file sink puts two AAC frames under each header, which stations don't, and which
// Windows' decoder reads only the first of. So the encoder's raw frames each get their own header.
static void EncodeAac(byte[] pcm, string file)
{
    var type = Type.GetTypeFromCLSID(new Guid("93af0c51-2275-45d2-a35b-f2ba21caed00"))!;
    var encoder = (IMFTransform)Activator.CreateInstance(type)!;
    var output = MediaFoundationApi.CreateMediaType();
    output.SetGUID(MediaFoundationAttributes.MF_MT_MAJOR_TYPE, MediaTypes.MFMediaType_Audio);
    output.SetGUID(MediaFoundationAttributes.MF_MT_SUBTYPE, AudioSubtypes.MFAudioFormat_AAC);
    output.SetUINT32(MediaFoundationAttributes.MF_MT_AUDIO_BITS_PER_SAMPLE, 16);
    output.SetUINT32(MediaFoundationAttributes.MF_MT_AUDIO_SAMPLES_PER_SECOND, Rate);
    output.SetUINT32(MediaFoundationAttributes.MF_MT_AUDIO_NUM_CHANNELS, Channels);
    // 96 kbps, the lowest the encoder takes.
    output.SetUINT32(MediaFoundationAttributes.MF_MT_AUDIO_AVG_BYTES_PER_SECOND, 12000);
    encoder.SetOutputType(0, output, _MFT_SET_TYPE_FLAGS.None);
    var input = MediaFoundationApi.CreateMediaType();
    input.SetGUID(MediaFoundationAttributes.MF_MT_MAJOR_TYPE, MediaTypes.MFMediaType_Audio);
    input.SetGUID(MediaFoundationAttributes.MF_MT_SUBTYPE, AudioSubtypes.MFAudioFormat_PCM);
    input.SetUINT32(MediaFoundationAttributes.MF_MT_AUDIO_BITS_PER_SAMPLE, 16);
    input.SetUINT32(MediaFoundationAttributes.MF_MT_AUDIO_SAMPLES_PER_SECOND, Rate);
    input.SetUINT32(MediaFoundationAttributes.MF_MT_AUDIO_NUM_CHANNELS, Channels);
    encoder.SetInputType(0, input, _MFT_SET_TYPE_FLAGS.None);
    encoder.ProcessMessage(MFT_MESSAGE_TYPE.MFT_MESSAGE_NOTIFY_BEGIN_STREAMING, IntPtr.Zero);

    using var adts = File.Create(file);
    var step = Rate * Channels * 2 / 10;
    for (var offset = 0; offset < pcm.Length; offset += step)
    {
        var length = Math.Min(step, pcm.Length - offset);
        var buffer = MediaFoundationApi.CreateMemoryBuffer(length);
        buffer.Lock(out var pointer, out _, out _);
        Marshal.Copy(pcm, offset, pointer, length);
        buffer.Unlock();
        buffer.SetCurrentLength(length);
        var sample = MediaFoundationApi.CreateSample();
        sample.AddBuffer(buffer);
        // In 100 ns units.
        sample.SetSampleTime(10_000_000L * offset / (step * 10));
        sample.SetSampleDuration(10_000_000L * length / (step * 10));
        encoder.ProcessInput(0, sample, 0);
        Marshal.ReleaseComObject(sample);
        Marshal.ReleaseComObject(buffer);
        WriteFrames(encoder, adts);
    }
    encoder.ProcessMessage(MFT_MESSAGE_TYPE.MFT_MESSAGE_COMMAND_DRAIN, IntPtr.Zero);
    WriteFrames(encoder, adts);
}

static void WriteFrames(IMFTransform encoder, Stream adts)
{
    while (true)
    {
        var buffer = MediaFoundationApi.CreateMemoryBuffer(8192);
        var sample = MediaFoundationApi.CreateSample();
        sample.AddBuffer(buffer);
        var buffers = new[] { new MFT_OUTPUT_DATA_BUFFER { pSample = sample } };
        var result = encoder.ProcessOutput(_MFT_PROCESS_OUTPUT_FLAGS.None, 1, buffers, out _);
        if (result == 0)
        {
            buffer.GetCurrentLength(out var length);
            buffer.Lock(out var pointer, out _, out _);
            var frame = new byte[length];
            Marshal.Copy(pointer, frame, 0, length);
            buffer.Unlock();
            adts.Write(AdtsHeader(length));
            adts.Write(frame);
        }
        Marshal.ReleaseComObject(sample);
        Marshal.ReleaseComObject(buffer);
        if (result == MediaFoundationErrors.MF_E_TRANSFORM_NEED_MORE_INPUT)
            return;
        Marshal.ThrowExceptionForHR(result);
    }
}

// ISO/IEC 13818-7: MPEG-4 AAC LC at 44.1 kHz, stereo, no CRC, one frame.
static byte[] AdtsHeader(int frameLength)
{
    var length = frameLength + 7;
    return [0xFF, 0xF1, 0x50, (byte)(0x80 | (length >> 11)), (byte)(length >> 3), (byte)(((length & 7) << 5) | 0x1F), 0xFC];
}

void Encode(string name, double frequency, Func<int, string, int> start)
{
    var channel = Native.BASS_StreamCreate(Rate, Channels, Native.Decode | Native.Float, Native.Push, 0);
    Native.Check(channel != 0);
    var tone = Tone(frequency);
    unsafe
    {
        fixed (byte* data = tone)
            Native.BASS_StreamPutData(channel, (nint)data, tone.Length | Native.End);
    }
    Native.Check(start(channel, Path.Combine(output, name)) != 0);
    var buffer = new byte[64 * 1024];
    while (Native.BASS_ChannelGetData(channel, buffer, buffer.Length) > 0)
    {
    }
    Native.BASS_Encode_Stop(channel);
    Native.BASS_StreamFree(channel);
}

static byte[] Tone(double frequency)
{
    var frames = (int)(Rate * Seconds);
    var samples = new float[frames * Channels];
    for (var frame = 0; frame < frames; frame++)
    {
        var value = (float)(0.5 * Math.Sin(2 * Math.PI * frequency * frame / Rate));
        samples[frame * Channels] = value;
        samples[frame * Channels + 1] = value;
    }
    var bytes = MemoryMarshal.AsBytes(samples.AsSpan());
    return bytes.ToArray();
}

static class Native
{
    public const int Decode = 0x200000;
    public const int Float = 0x100;
    public const int Unicode = unchecked((int)0x80000000);
    public const int End = unchecked((int)0x80000000);
    public const nint Push = -1;

    [DllImport("bass")] public static extern bool BASS_Init(int device, int freq, int flags, nint win, nint clsid);
    [DllImport("bass")] public static extern int BASS_ErrorGetCode();
    [DllImport("bass")] public static extern int BASS_StreamCreate(int freq, int chans, int flags, nint proc, nint user);
    [DllImport("bass")] public static extern int BASS_StreamPutData(int handle, nint buffer, int length);
    [DllImport("bass")] public static extern int BASS_ChannelGetData(int handle, byte[] buffer, int length);
    [DllImport("bass")] public static extern bool BASS_StreamFree(int handle);
    [DllImport("bassenc")] public static extern bool BASS_Encode_Stop(int handle);
    [DllImport("bassenc_mp3", CharSet = CharSet.Unicode)] public static extern int BASS_Encode_MP3_StartFile(int handle, string options, int flags, string file);
    [DllImport("bassenc_ogg", CharSet = CharSet.Unicode)] public static extern int BASS_Encode_OGG_StartFile(int handle, string options, int flags, string file);
    [DllImport("bassenc_opus", CharSet = CharSet.Unicode)] public static extern int BASS_Encode_OPUS_StartFile(int handle, string options, int flags, string file);

    public static void Check(bool ok)
    {
        if (!ok)
            throw new InvalidOperationException($"BASS error {BASS_ErrorGetCode()}");
    }
}
