using System.Text;
using Neradio.Core.Stations;

namespace Neradio.Core.Tests.Stations;

internal sealed class ListFile(string json) : IStationListFile
{
    public int Opened { get; private set; }

    public Task<Stream> OpenAsync()
    {
        Opened++;
        var bytes = Encoding.UTF8.GetBytes(json);
        return Task.FromResult<Stream>(new MemoryStream(bytes));
    }
}
