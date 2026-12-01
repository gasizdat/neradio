using Microsoft.AspNetCore.Components;
using Neradio.Core.Playback;
using Neradio.Core.Stations;

namespace Neradio.UI;

// A component that shows the player. It keeps no copy of the player's state: each render reads
// the player, so a new renderer shows it as it is now. StateChanged comes on any thread, and the
// state may have moved on since, so it only asks for a render. So does a change to the user's
// names and logos, which shows on the playing station too.
public abstract class PlayerView : ComponentBase, IDisposable
{
    private static readonly TimeSpan Tick = TimeSpan.FromSeconds(1);

    private ITimer? _tick;

    [Inject]
    protected Player Player { get; set; } = null!;

    [Inject]
    protected UserLibrary Library { get; set; } = null!;

    [Inject]
    protected TimeProvider Time { get; set; } = null!;

    // Whether it shows something that changes while the player's state doesn't, such as a countdown,
    // so it renders again every second. Checked after each render: it ticks only while on screen.
    protected virtual bool Ticks => false;

    protected override void OnInitialized()
    {
        Player.StateChanged += Refresh;
        Library.Changed += Refresh;
    }

    protected override void OnAfterRender(bool firstRender)
    {
        switch (Ticks, _tick)
        {
            case (true, null):
                _tick = Time.CreateTimer(_ => Refresh(), null, Tick, Tick);
                break;
            case (false, not null):
                StopTicking();
                break;
        }
    }

    public virtual void Dispose()
    {
        Player.StateChanged -= Refresh;
        Library.Changed -= Refresh;
        StopTicking();
    }

    private void Refresh() => _ = InvokeAsync(StateHasChanged);

    private void StopTicking()
    {
        _tick?.Dispose();
        _tick = null;
    }
}
