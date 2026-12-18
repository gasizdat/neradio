namespace Neradio.UI;

// What the platform does with the station's audio. The app registers it, as only it can tell: on
// Android the station is lowered while another app's short prompt plays.
public sealed record DeviceAudio(bool LowersForPrompts);
