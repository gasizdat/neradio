using Neradio.Core;

namespace Neradio.App;

// MAUI creates it on the UI's thread, with App. Not MainThread, which on Windows throws until there's a
// window, and the start-up work can come first.
public sealed class UiThread : IUiThread
{
    private readonly IDispatcher _dispatcher = Dispatcher.GetForCurrentThread()!;

    public Task RunAsync(Action action) => _dispatcher.DispatchAsync(action);
}
