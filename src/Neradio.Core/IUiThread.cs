namespace Neradio.Core;

// How core code hands a step to the UI's thread, which alone changes the user's library and lists. The
// app's host implements it, as the thread is the platform's.
public interface IUiThread
{
    Task RunAsync(Action action);
}
