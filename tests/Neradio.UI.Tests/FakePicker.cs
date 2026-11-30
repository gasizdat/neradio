namespace Neradio.UI.Tests;

// The system's picker: it gives Next, null as when the user cancels, or with IsBroken set throws as
// for a file that isn't a picture.
internal sealed class FakePicker : IPicturePicker
{
    public byte[]? Next { get; set; }

    public bool IsBroken { get; set; }

    public int Opened { get; private set; }

    public Task<byte[]?> PickAsync()
    {
        Opened++;
        if (IsBroken)
            throw new InvalidDataException("Not a picture.");
        return Task.FromResult(Next);
    }
}
