using System.Globalization;

namespace Neradio.Core.Stations;

// The user's groups, and their names and logos for stations, over every station the app knows. It
// saves after each change, and nothing else writes them. Every change comes on the UI's thread.
public sealed class UserLibrary
{
    private const string FileName = "library.json";
    // A file set aside is library.<UTC time>.json.
    private const string SetAsidePrefix = "library.";
    private const string SetAsideSuffix = ".json";
    private const string Pictures = "logos";

    private readonly StationLibrary _list;
    private readonly IUserDataFolder _folder;
    private readonly TimeProvider _time;
    private readonly Lazy<Task> _loaded;
    private readonly KnownStations _known = new();
    private readonly List<Group> _groups = [];

    public UserLibrary(StationLibrary list, IUserDataFolder folder, TimeProvider time)
    {
        _list = list;
        _folder = folder;
        _time = time;
        _loaded = new Lazy<Task>(LoadAsync);
    }

    // After each change, once it's saved.
    public event Action? Changed;

    // Favorites first, then the user's own, in their order. None until the stations are read.
    public IEnumerable<Group> Groups => _groups;

    // The list's stations, in list order, then those known only from the user's data.
    public async Task<Station[]> GetStationsAsync()
    {
        await _loaded.Value.ConfigureAwait(false);
        return _known.Stations.ToArray();
    }

    // In the order the groups are listed.
    public IEnumerable<Group> GroupsOf(Station station) => _groups.Where(group => group.Members.Contains(station));

    // Null when the name is empty after trimming.
    public Group? CreateGroup(string name)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0)
            return null;
        var group = new Group(Guid.NewGuid(), trimmed);
        _groups.Add(group);
        Save();
        return group;
    }

    public void Rename(Group group, string name)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0)
            return;
        group.GivenName = trimmed;
        Save();
    }

    public void SetPicture(Group group, byte[] picture, string extension)
    {
        var old = group.Picture;
        group.Picture = StorePicture(picture, extension);
        Save();
        DeletePicture(old);
    }

    public void RemovePicture(Group group)
    {
        var old = group.Picture;
        group.Picture = null;
        Save();
        DeletePicture(old);
    }

    // Favorites can't be deleted.
    public void Delete(Group group)
    {
        if (group.IsFavorites)
            return;
        _groups.Remove(group);
        Save();
        DeletePicture(group.Picture);
    }

    // A station from another list is added as the known station it is.
    public void Add(Group group, Station station)
    {
        var known = _known.Add(station);
        if (group.Members.Contains(known))
            return;
        group.Members.Add(known);
        Save();
    }

    public void Remove(Group group, Station station)
    {
        if (group.Members.Remove(station))
            Save();
    }

    // A name that's empty after trimming resets it.
    public void Rename(Station station, string name)
    {
        var trimmed = name.Trim();
        station.UserName = trimmed.Length == 0 ? null : trimmed;
        Save();
    }

    public void ResetName(Station station) => Rename(station, "");

    public void SetPicture(Station station, byte[] picture, string extension)
    {
        var name = StorePicture(picture, extension);
        SetLogo(station, name);
    }

    public void ShowInitials(Station station) => SetLogo(station, Station.InitialsTile);

    public void ResetLogo(Station station) => SetLogo(station, null);

    // Null when the file is gone, as after editing library.json by hand.
    public byte[]? ReadPicture(string name)
    {
        using var stream = _folder.OpenRead($"{Pictures}/{name}");
        if (stream is null)
            return null;
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    private async Task LoadAsync()
    {
        var listed = await _list.GetStationsAsync().ConfigureAwait(false);
        foreach (var station in listed)
            _known.Add(station);
        var groups = Read();
        _groups.AddRange(groups);
    }

    // Favorites alone on a first run, and when the file is set aside.
    private Group[] Read()
    {
        bool isRead;
        Group[] groups;
        using (var json = _folder.OpenRead(FileName))
        {
            if (json is null)
                return [new Group(null, null)];
            isRead = UserLibraryFile.TryRead(json, _known, out groups);
        }

        if (!isRead)
        {
            var stamp = _time.GetUtcNow().ToString("yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture);
            _folder.Rename(FileName, $"{SetAsidePrefix}{stamp}{SetAsideSuffix}");
            return [new Group(null, null)];
        }

        // Only after a read, and while no file is set aside: the pictures of a file set aside stay, so
        // repairing it brings them back.
        if (!IsAnyFileSetAside())
            SweepPictures(groups);
        return groups;
    }

    private bool IsAnyFileSetAside() =>
        _folder
            .List("")
            .Any(name => name != FileName
                && name.StartsWith(SetAsidePrefix, StringComparison.Ordinal)
                && name.EndsWith(SetAsideSuffix, StringComparison.Ordinal));

    // Pictures left by a crash between a save and the delete that follows it.
    private void SweepPictures(Group[] groups)
    {
        var groupPictures = groups.Select(group => group.Picture);
        var stationPictures = _known.Stations.Select(station => station.UserPicture);
        var named = groupPictures
            .Concat(stationPictures)
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal);
        var unnamed = _folder
            .List(Pictures)
            .Where(name => !named.Contains(name));
        foreach (var name in unnamed)
            DeletePicture(name);
    }

    private void SetLogo(Station station, string? logo)
    {
        var old = station.UserPicture;
        station.UserLogo = logo;
        Save();
        DeletePicture(old);
    }

    // Written before the save that names it, so library.json never names a missing file.
    private string StorePicture(byte[] picture, string extension)
    {
        var name = $"{Guid.NewGuid():N}.{extension}";
        _folder.WriteAtomically($"{Pictures}/{name}", picture);
        return name;
    }

    private void DeletePicture(string? name)
    {
        if (name is not null)
            _folder.Delete($"{Pictures}/{name}");
    }

    private void Save()
    {
        var groups = _groups.ToArray();
        var content = UserLibraryFile.Write(groups, _known.Stations);
        _folder.WriteAtomically(FileName, content);
        Changed?.Invoke();
    }
}
