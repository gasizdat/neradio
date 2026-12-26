using System.Globalization;

namespace Neradio.Core.Tests.Stations;

// The device's language, until it's disposed.
internal sealed class DeviceLanguage : IDisposable
{
    private readonly CultureInfo _before = CultureInfo.CurrentCulture;

    public DeviceLanguage(string culture) => CultureInfo.CurrentCulture = new CultureInfo(culture);

    public void Dispose() => CultureInfo.CurrentCulture = _before;
}
