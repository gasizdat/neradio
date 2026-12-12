using Neradio.Core;

namespace Neradio.App;

public sealed class UiThread : IUiThread
{
    public Task RunAsync(Action action) => MainThread.InvokeOnMainThreadAsync(action);
}
