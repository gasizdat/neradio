using Microsoft.AspNetCore.Components;
using Neradio.Core.Playback;

namespace Neradio.UI;

// A component that shows the player. It keeps no copy of the player's state: each render reads
// the player, so a new renderer shows it as it is now. StateChanged comes on any thread, and the
// state may have moved on since, so it only asks for a render.
public abstract class PlayerView : ComponentBase, IDisposable
{
    [Inject]
    protected Player Player { get; set; } = null!;

    protected override void OnInitialized() => Player.StateChanged += Refresh;

    public virtual void Dispose() => Player.StateChanged -= Refresh;

    private void Refresh() => _ = InvokeAsync(StateHasChanged);
}
