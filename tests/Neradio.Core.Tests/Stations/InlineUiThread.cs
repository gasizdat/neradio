namespace Neradio.Core.Tests.Stations;

// Runs each step at once, on the caller's thread.
internal sealed class InlineUiThread : IUiThread
{
    public Task RunAsync(Action action)
    {
        action();
        return Task.CompletedTask;
    }
}
