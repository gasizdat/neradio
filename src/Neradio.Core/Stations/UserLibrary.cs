using System.Globalization;

namespace Neradio.Core.Stations;

// The user's groups, and their names and logos for stations, over every station the app knows. It
// saves once for each change, and nothing else writes them. A change that can't be saved is undone,
// and throws SaveFailedException. Every change comes on the UI's thread.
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
    // The stations a list gave, rather than only the user's data. A set, as a first catalog's come after
    // those known only from the user's data.
    private readonly HashSet<Station> _listed = [];
    private readonly List<Group> _groups = [];

    public UserLibrary(StationLibrary list, IUserDataFolder folder, TimeProvider time)
    {
        _list = list;
        _folder = folder;
        _time = time;
        _loaded = new Lazy<Task>(LoadAsync);
    }

    // After each change, once it's saved, and after a first catalog is taken in.
    public event Action? Changed;

    // When a first catalog is taken in, before Changed.
    public event Action? StationsAdded;

    // Favorites first, then the user's own, in their order. None until the stations are read.
    public IEnumerable<Group> Groups => _groups;

    // Known once the stations are read: the stations came from the starter list, and no catalog has been
    // taken in since.
    public bool ListsStarterList { get; private set; }

    // The list's stations, in list order, then those known only from the user's data, then a first
    // catalog's that the starter list didn't have.
    public async Task<Station[]> GetStationsAsync()
    {
        await _loaded.Value.ConfigureAwait(false);
        return _known.Stations.ToArray();
    }

    public bool IsListed(Station station) => _listed.Contains(station);

    // Takes a downloaded catalog in at once while the starter list is listed, once the stations are read.
    // A later catalog takes effect at the next start instead: stations are only ever appended, so a
    // station's place, which its page goes by, stays the same.
    public void TakeInCatalog(Station[] catalog)
    {
        if (!ListsStarterList)
            return;
        foreach (var station in catalog)
        {
            var known = _known.Add(station);
            _listed.Add(known);
        }
        ListsStarterList = false;
        StationsAdded?.Invoke();
        Changed?.Invoke();
    }

    // In the order the groups are listed.
    public IEnumerable<Group> GroupsOf(Station station) => _groups.Where(group => group.Members.Contains(station));

    // Null when the name is empty after trimming. The station, when given, is the group's first.
    public Group? CreateGroup(string name, Station? station = null)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0)
            return null;
        var group = new Group(Guid.NewGuid(), trimmed);
        if (station is not null)
        {
            var known = _known.Add(station);
            group.Members.Add(known);
        }
        _groups.Add(group);
        Save(() => _groups.Remove(group));
        return group;
    }

    // A name that's empty after trimming, or the one the group shows, keeps the group's own name, so
    // Favorites stays unnamed until the user renames it. The logo is the group's picture to keep, or
    // null for the initials tile; a picture, as PNG, takes its place.
    public void Edit(Group group, string name, string? logo, byte[]? picture)
    {
        var stored = picture is null ? null : StorePicture(picture);
        var oldName = group.GivenName;
        var oldPicture = group.Picture;
        var trimmed = name.Trim();
        if (trimmed.Length > 0 && trimmed != group.Name)
            group.GivenName = trimmed;
        group.Picture = stored ?? logo;
        Save(() =>
        {
            group.GivenName = oldName;
            group.Picture = oldPicture;
        }, stored);
        if (group.Picture != oldPicture)
            DeletePicture(oldPicture);
    }

    // Favorites can't be deleted. A group already deleted, as by a second press, stays deleted.
    public void Delete(Group group)
    {
        if (group.IsFavorites)
            return;
        var index = _groups.IndexOf(group);
        if (index < 0)
            return;
        _groups.RemoveAt(index);
        Save(() => _groups.Insert(index, group));
        DeletePicture(group.Picture);
    }

    // A station from another list is added as the known station it is.
    public void Add(Group group, Station station)
    {
        var known = _known.Add(station);
        if (group.Members.Contains(known))
            return;
        group.Members.Add(known);
        Save(() => group.Members.Remove(known));
    }

    public void Remove(Group group, Station station)
    {
        var index = group.Members.IndexOf(station);
        if (index < 0)
            return;
        group.Members.RemoveAt(index);
        Save(() => group.Members.Insert(index, station));
    }

    // A name that's empty after trimming resets it. The logo is the user's logo to keep: null for the
    // list's, InitialsTile, or their picture; a picture, as PNG, takes its place.
    public void Edit(Station station, string name, string? logo, byte[]? picture)
    {
        var stored = picture is null ? null : StorePicture(picture);
        var oldName = station.UserName;
        var oldLogo = station.UserLogo;
        var oldPicture = station.UserPicture;
        var trimmed = name.Trim();
        station.UserName = trimmed.Length == 0 ? null : trimmed;
        station.UserLogo = stored ?? logo;
        Save(() =>
        {
            station.UserName = oldName;
            station.UserLogo = oldLogo;
        }, stored);
        if (station.UserPicture != oldPicture)
            DeletePicture(oldPicture);
    }

    public void ResetName(Station station) => Edit(station, "", station.UserLogo, null);

    public void ResetLogo(Station station) => Edit(station, station.UserName ?? "", null, null);

    // Null when the picture can't be read: gone, as after editing library.json by hand, or deleted or
    // locked while it's read. The media controls read it on any thread, so it never throws.
    public byte[]? ReadPicture(string name)
    {
        try
        {
            using var stream = _folder.OpenRead($"{Pictures}/{name}");
            if (stream is null)
                return null;
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            return copy.ToArray();
        }
        catch (Exception e) when (IsDiskFailure(e))
        {
            return null;
        }
    }

    private async Task LoadAsync()
    {
        var listed = await _list.GetStationsAsync().ConfigureAwait(false);
        foreach (var station in listed)
        {
            var known = _known.Add(station);
            _listed.Add(known);
        }
        ListsStarterList = _list.IsStarterList;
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

    // What a full or read-only disk throws, or a file another app holds.
    private static bool IsDiskFailure(Exception e) => e is IOException or UnauthorizedAccessException;

    // Written before the change that names it, so library.json never names a missing file.
    private string StorePicture(byte[] picture)
    {
        var name = $"{Guid.NewGuid():N}.png";
        try
        {
            _folder.WriteAtomically($"{Pictures}/{name}", picture);
        }
        catch (Exception e) when (IsDiskFailure(e))
        {
            throw new SaveFailedException(e);
        }
        return name;
    }

    // One that can't be deleted is left to the next start's sweep.
    private void DeletePicture(string? name)
    {
        if (name is null)
            return;
        try
        {
            _folder.Delete($"{Pictures}/{name}");
        }
        catch (Exception e) when (IsDiskFailure(e))
        {
        }
    }

    // When library.json can't be written, undoes the change and deletes the picture it stored. Once
    // it's written, the change is saved, whatever a Changed handler does.
    private void Save(Action undo, string? stored = null)
    {
        var groups = _groups.ToArray();
        var content = UserLibraryFile.Write(groups, _known.Stations);
        try
        {
            _folder.WriteAtomically(FileName, content);
        }
        catch (Exception e) when (IsDiskFailure(e))
        {
            undo();
            DeletePicture(stored);
            throw new SaveFailedException(e);
        }
        Changed?.Invoke();
    }
}
