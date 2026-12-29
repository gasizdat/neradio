using System.Globalization;

namespace Neradio.Core.Stations;

// The user's groups, recent stations and stations added by their address, and their names, logos and
// equalizer settings for stations, over every station the app knows. It saves once for each change, and
// nothing else writes them. A change that can't be saved is undone, and throws SaveFailedException. Every
// change comes on the UI's thread.
public sealed class UserLibrary
{
    private const string FileName = "library.json";
    // A file set aside is library.<UTC time>.json.
    private const string SetAsidePrefix = "library.";
    private const string SetAsideSuffix = ".json";
    private const string Pictures = "logos";
    private const int MaxRecent = 20;

    private readonly StationLibrary _list;
    private readonly ListSources _sources;
    private readonly IUserDataFolder _folder;
    private readonly TimeProvider _time;
    private readonly Lazy<Task> _loaded;
    private readonly KnownStations _known = new();
    // The built-in list's stations: the starter list's or the catalog's, then a first catalog's.
    private readonly List<Station> _builtIn = [];
    // Each added list's stations, in its order, by its entry's ID. A list whose copy couldn't be read
    // at this start has none.
    private readonly Dictionary<Guid, Station[]> _lists = [];
    // The stations any list has now, rather than only the user's data.
    private readonly HashSet<Station> _listed = [];
    private readonly List<Group> _groups = [];
    private Station[] _recent = [];
    // Those the user added by their address, in that order, also while a list has them.
    private readonly List<Station> _added = [];

    public UserLibrary(StationLibrary list, ListSources sources, IUserDataFolder folder, TimeProvider time)
    {
        _list = list;
        _sources = sources;
        _folder = folder;
        _time = time;
        _loaded = new Lazy<Task>(LoadAsync);
    }

    // After each change, once it's saved, and after a first catalog is taken in.
    public event Action? Changed;

    // When a first catalog is taken in, and when a list or a station of the user's own is added or removed,
    // before Changed.
    public event Action? ListsChanged;

    // Favorites first, then the user's own, in their order. None until the stations are read.
    public IEnumerable<Group> Groups => _groups;

    // The stations that played most recently, the latest first. None until the stations are read.
    public IEnumerable<Station> Recent => _recent;

    // The lists the user added, in the order they were added. None until the stations are read.
    public IEnumerable<ListEntry> Lists => _sources.Entries;

    // Known once the stations are read: the stations came from the starter list, and no catalog has been
    // taken in since.
    public bool ListsStarterList { get; private set; }

    public int BuiltInCount => _builtIn.Count;

    // Every station the app knows, in the order they became known: a station's index here is its page's
    // address, so stations are only ever appended while the app runs.
    public async Task<Station[]> GetStationsAsync()
    {
        await _loaded.Value.ConfigureAwait(false);
        return _known.Stations.ToArray();
    }

    // What Browse lists: the built-in list's stations, then each added list's in the lists' order, each
    // station once, in the place of the first list that has it now. Then those the user added by their
    // address, in that order, and those shown only for the rest of the user's data, in the order they
    // became known.
    public async Task<Station[]> GetShownAsync()
    {
        await _loaded.Value.ConfigureAwait(false);
        return Shown().ToArray();
    }

    public bool IsListed(Station station) => _listed.Contains(station);

    // The known station it is, or null, and then it isn't made known. For what's stored of a station
    // beside library.json.
    public Station? Match(Station station) => _known.Match(station);

    // Whether a station that matches none is gone for good, rather than missing from this start: once
    // the stations are read.
    public bool MayForgetStations() =>
        !ListsStarterList && _sources.IsEveryListRead && !_sources.IsIndexSetAside() && !IsAnyFileSetAside();

    // Whether the user added it by its address.
    public bool IsAdded(Station station) => _added.Contains(station);

    // Its page can still be reached, but it's in the app nowhere else.
    public bool IsDeleted(Station station) => _known.IsForgotten(station);

    // The list's distinct stations, in its order, appended and matched alike.
    public Station[] StationsOf(ListEntry entry) => _lists.GetValueOrDefault(entry.Id, []);

    // Takes a downloaded catalog in at once while the starter list is listed, once the stations are read.
    // A later catalog takes effect at the next start instead: stations are only ever appended, so a
    // station's place, which its page goes by, stays the same.
    public void TakeInCatalog(Station[] catalog)
    {
        if (!ListsStarterList)
            return;
        var known = TakeInList(catalog);
        var fresh = known.Except(_builtIn).ToArray();
        _builtIn.AddRange(fresh);
        ListAgain();
        ListsStarterList = false;
        ListsChanged?.Invoke();
        Changed?.Invoke();
    }

    // Adds a prepared list that isn't already there, and discards one that is. The counts are over the
    // list's distinct stations: known are those another list has, new are the rest, including those
    // known only from the user's data. An index that can't be written changes nothing, as stations can't
    // be taken back out once known, and throws SaveFailedException.
    public ListAdded AddList(PreparedList list)
    {
        if (_sources.IsAlreadyThere(list))
        {
            _sources.Discard(list);
            return new ListAdded(ListResult.AlreadyThere, null, 0, 0);
        }
        var entry = _sources.Add(list);
        var stations = TakeInList(list.Stations);
        var knownCount = stations.Count(_listed.Contains);
        _lists[entry.Id] = stations;
        ListAgain();
        ListsChanged?.Invoke();
        Changed?.Invoke();
        return new ListAdded(ListResult.Added, entry, stations.Length - knownCount, knownCount);
    }

    // Its stations stay known until the app exits, so every station's index stays its own; those no
    // other list has are no longer listed. Returns how many of those stay for the user's data, those they
    // added by their address included, or null for a list already removed. A removal that can't be saved
    // changes nothing, and throws SaveFailedException.
    public int? RemoveList(ListEntry entry)
    {
        if (!_sources.Remove(entry))
            return null;
        var stations = StationsOf(entry);
        _lists.Remove(entry.Id);
        ListAgain();
        ListsChanged?.Invoke();
        Changed?.Invoke();
        var grouped = GroupedStations();
        return stations.Count(station => !_listed.Contains(station) && IsInUserData(station, grouped));
    }

    // A station that Browse lists with that address is only found, as the user's own from now on when no
    // list has it. One that no longer shows comes back as its list had it, under the given name. Otherwise
    // it's a new station. The name has more than spaces.
    public (Station Station, bool WasThere) AddStation(Uri address, string name)
    {
        var trimmed = name.Trim();
        if (WithAddress(Shown(), address) is { } shown)
        {
            if (!IsListed(shown) && !IsAdded(shown))
                AddOwn(shown, shown.UserName);
            return (shown, true);
        }

        var gone = _known.Stations.Where(station => !IsDeleted(station));
        if (WithAddress(gone, address) is { } known)
        {
            AddOwn(known, trimmed);
            return (known, false);
        }

        var added = new Station { Name = trimmed, PrimaryStream = address };
        AddOwn(added, null);
        return (added, false);
    }

    // One the user added by its address, out of its groups and the recent stations too. False when it's
    // already deleted, as by a second press, or in a list since. A deletion that can't be saved changes
    // nothing, and throws SaveFailedException. The player still has it: Player.Deselect.
    public bool DeleteStation(Station station)
    {
        var index = _added.IndexOf(station);
        if (index < 0 || IsListed(station))
            return false;
        var recent = _recent;
        var places = GroupsOf(station)
            .Select(group => (group.Members, At: group.Members.IndexOf(station)))
            .ToArray();
        var (name, logo, picture, equalizer) = (station.UserName, station.UserLogo, station.UserPicture, station.Equalizer);

        _added.RemoveAt(index);
        _recent = _recent.Where(other => other != station).ToArray();
        foreach (var (members, at) in places)
            members.RemoveAt(at);
        (station.UserName, station.UserLogo, station.Equalizer) = (null, null, null);
        Write(() =>
        {
            _added.Insert(index, station);
            _recent = recent;
            foreach (var (members, at) in places)
                members.Insert(at, station);
            (station.UserName, station.UserLogo, station.Equalizer) = (name, logo, equalizer);
        });

        _known.Forget(station);
        DeletePicture(picture);
        ListsChanged?.Invoke();
        Changed?.Invoke();
        return true;
    }

    // In the order the groups are listed.
    public IEnumerable<Group> GroupsOf(Station station) => _groups.Where(group => group.Members.Contains(station));

    // Null when the name is empty after trimming. The stations, each once, are the group's in their
    // order, saved with it in one write.
    public Group? CreateGroup(string name, params IEnumerable<Station> stations)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0)
            return null;
        var group = new Group(Guid.NewGuid(), trimmed);
        var members = TakeIn(stations);
        group.Members.AddRange(members);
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

    // A station from another list is added as the known station it is. One deleted as the press came in
    // isn't: known again, it would be listed twice.
    public void Add(Group group, Station station)
    {
        if (IsDeleted(station))
            return;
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

    // As Group.InOrder places them, in one write. The order the group already has writes nothing.
    public void Reorder(Group group, IEnumerable<Station> stations)
    {
        var old = group.Members.ToArray();
        var ordered = group.InOrder(stations);
        if (ordered.SequenceEqual(old))
            return;
        SetMembers(group, ordered);
        Save(() => SetMembers(group, old));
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

    // Null takes its own setting away, so it plays with the global one.
    public void SetEqualizer(Station station, float[]? bands)
    {
        var old = station.Equalizer;
        station.Equalizer = bands;
        Save(() => station.Equalizer = old);
    }

    public void AddRecent(Station station)
    {
        var known = _known.Add(station);
        if (_recent.FirstOrDefault() == known)
            return;
        var recent = _recent
            .Where(other => other != known)
            .Prepend(known)
            .Take(MaxRecent)
            .ToArray();
        SetRecent(recent);
    }

    public void ClearRecent() => SetRecent([]);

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

    // The built-in list, then the added lists in index order, then library.json.
    private async Task LoadAsync()
    {
        var builtIn = await _list.GetStationsAsync().ConfigureAwait(false);
        var lists = await _sources.LoadAsync().ConfigureAwait(false);
        var known = TakeIn(builtIn);
        _builtIn.AddRange(known);
        foreach (var (entry, stations) in lists)
            _lists[entry.Id] = TakeIn(stations);
        ListAgain();
        ListsStarterList = _list.IsStarterList;
        var groups = Read(out var hasGainedId);
        _groups.AddRange(groups);
        if (hasGainedId)
            KeepIds();
    }

    private IEnumerable<Station> Shown()
    {
        var listsStations = _sources.Entries
            .Select(StationsOf)
            .SelectMany(stations => stations);
        var grouped = GroupedStations();
        var kept = _known.Stations.Where(station => !_listed.Contains(station) && IsInUserData(station, grouped));
        return _builtIn
            .Concat(listsStations)
            .Concat(_added)
            .Concat(kept)
            .Distinct();
    }

    // The first whose primary stream it is, or else the first that has it at all.
    private static Station? WithAddress(IEnumerable<Station> stations, Uri address)
    {
        var key = StreamUrl.Normalize(address);
        var matching = stations
            .Where(station => station.AlternateStreams.Prepend(station.PrimaryStream).Any(stream => StreamUrl.Normalize(stream) == key))
            .ToArray();
        return matching.FirstOrDefault(station => StreamUrl.Normalize(station.PrimaryStream) == key) ?? matching.FirstOrDefault();
    }

    // Written before a new one is known, as a station can't be taken back out.
    private void AddOwn(Station station, string? userName)
    {
        var oldName = station.UserName;
        station.UserName = userName;
        _added.Add(station);
        Write(() =>
        {
            _added.Remove(station);
            station.UserName = oldName;
        });
        _known.Add(station);
        ListsChanged?.Invoke();
        Changed?.Invoke();
    }

    // A list's stations. The file is written when one of them gives a stored station its ID.
    private Station[] TakeInList(IEnumerable<Station> stations)
    {
        var withoutId = Stored()
            .Where(station => station.Id is null)
            .ToArray();
        var known = TakeIn(stations);
        if (withoutId.Any(station => station.Id is not null))
            KeepIds();
        return known;
    }

    // Without its ID in the file, a station would be lost once its list gives it another address. A write
    // that fails is tried again at the next start.
    private void KeepIds()
    {
        try
        {
            Write(() => { });
        }
        catch (SaveFailedException)
        {
        }
    }

    // The known stations the given ones are, each once, in their order.
    private Station[] TakeIn(IEnumerable<Station> stations) =>
        stations
            .Select(_known.Add)
            .Distinct()
            .ToArray();

    private void ListAgain()
    {
        _listed.Clear();
        _listed.UnionWith(_builtIn);
        foreach (var stations in _lists.Values)
            _listed.UnionWith(stations);
    }

    private HashSet<Station> GroupedStations() =>
        _groups
            .SelectMany(group => group.Members)
            .ToHashSet();

    private bool IsInUserData(Station station, HashSet<Station> grouped) => station.IsEdited || grouped.Contains(station) || IsAdded(station);

    // Those library.json keeps a copy of.
    private Station[] Stored()
    {
        var withUserData = _known.Stations.Where(station => station.HasUserData);
        return _groups
            .SelectMany(group => group.Members)
            .Concat(_recent)
            .Concat(_added)
            .Concat(withUserData)
            .Distinct()
            .ToArray();
    }

    // Favorites alone on a first run, and when the file is set aside.
    private Group[] Read(out bool hasGainedId)
    {
        hasGainedId = false;
        bool isRead;
        Group[] groups;
        using (var json = _folder.OpenRead(FileName))
        {
            if (json is null)
                return [new Group(null, null)];
            isRead = UserLibraryFile.TryRead(json, _known, out groups, out var recent, out var added, out hasGainedId);
            _recent = recent.Take(MaxRecent).ToArray();
            _added.AddRange(added);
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

    private static void SetMembers(Group group, Station[] members)
    {
        group.Members.Clear();
        group.Members.AddRange(members);
    }

    private void SetRecent(Station[] recent)
    {
        var old = _recent;
        _recent = recent;
        Save(() => _recent = old);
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

    // Once it's written, the change is saved, whatever a Changed handler does.
    private void Save(Action undo, string? stored = null)
    {
        Write(undo, stored);
        Changed?.Invoke();
    }

    // When library.json can't be written, undoes the change and deletes the picture it stored.
    private void Write(Action undo, string? stored = null)
    {
        var stations = Stored();
        var groups = _groups.ToArray();
        var content = UserLibraryFile.Write(stations, groups, _recent, _added);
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
    }
}
