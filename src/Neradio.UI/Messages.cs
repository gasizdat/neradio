using Neradio.Core;

namespace Neradio.UI;

// The short message the shell shows over the screen after a change, one at a time. A new one takes
// the place of the one shown, for its own few seconds.
public sealed class Messages(TimeProvider time)
{
    public const string NameNeeded = "Type a name for the new group first.";
    public const string WebAddressNeeded = "Type a web address that starts with http:// or https://.";
    public const string PictureUnreadable = "The picture couldn't be read.";
    public const string PresetNameTaken = "Another preset has that name.";

    private static readonly TimeSpan Shown = TimeSpan.FromSeconds(4);

    private readonly Lock _gate = new();
    private ITimer? _timer;
    // Tells a message apart from the one before it, whose timer may still fire.
    private int _messages;

    public string? Text { get; private set; }

    // Raised on any thread, as the message goes on a timer's.
    public event Action? Changed;

    public void Show(string text)
    {
        lock (_gate)
        {
            _timer?.Dispose();
            Text = text;
            var number = ++_messages;
            _timer = time.CreateTimer(_ => Hide(number), null, Shown, Timeout.InfiniteTimeSpan);
        }
        Changed?.Invoke();
    }

    // Runs a change to the library or the settings. False when it couldn't be saved, which the user is
    // told. Only that is caught, so an error of another kind is never taken for it.
    public bool Save(Action change, string failure = "The change couldn't be saved.")
    {
        try
        {
            change();
            return true;
        }
        catch (SaveFailedException)
        {
            Show(failure);
            return false;
        }
    }

    private void Hide(int number)
    {
        lock (_gate)
        {
            if (number != _messages)
                return;
            _timer?.Dispose();
            _timer = null;
            Text = null;
        }
        Changed?.Invoke();
    }
}
