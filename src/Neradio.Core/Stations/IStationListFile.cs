namespace Neradio.Core.Stations;

// The station list the app ships with. The app's host opens it, as the file lives in its package.
public interface IStationListFile
{
    Task<Stream> OpenAsync();
}
