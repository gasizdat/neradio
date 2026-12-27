using System.Text;
using Microsoft.Extensions.Time.Testing;
using Neradio.Core.Playback;
using Neradio.Core.Stations;
using Neradio.Core.Tests.Playback;

namespace Neradio.Core.Tests.Stations;

public sealed class UserLibraryTests
{
    private const string IdA = "9a1d4c2e-7b3f-4e8a-8c5d-1f2e3a4b5c6d";
    private const string IdC = "5f0c2b7e-3d4a-4c1b-9e8f-0a1b2c3d4e5f";
    private const string IdNight = "0b6f3a52-8c1d-4e7a-9f20-6d5e4c3b2a19";

    private const string StationA = """{"name": "SomaFM Groove Salad Classic", "streams": ["https://a.example/live"], "logo": "https://a.example/logo.png", "genres": ["ambient"]}""";
    private const string StationB = """{"name": "SomaFM n5MD", "streams": ["https://b.example/live"], "genres": ["jazz"]}""";
    private const string StationC = $$"""{"id": "{{IdC}}", "name": "Night Owl", "streams": ["https://c.example/live"], "country": "US"}""";
    private const string StationD = """{"name": "Lounge Radio", "streams": ["https://d.example/live"]}""";
    private const string ThreeStations = $$"""{"version": 1, "stations": [{{StationA}}, {{StationB}}, {{StationC}}]}""";

    private const string K1 = """{"name": "Kitchen One", "streams": ["https://k1.example/live"]}""";
    private const string K2 = """{"name": "Kitchen Two", "streams": ["https://k2.example/live"]}""";
    private const string K3 = """{"name": "Kitchen Three", "streams": ["https://k3.example/live"]}""";
    private const string C1 = """{"name": "Club One", "streams": ["https://club1.example/live"]}""";
    private const string Shared = """{"name": "Shared", "streams": ["https://shared.example/live"]}""";
    // Station A under another list's name.
    private const string OtherA = """{"name": "Groove Salad", "streams": ["http://a.example/live/"]}""";

    private const string One = $$"""{"id": "{{IdA}}", "name": "One", "streams": ["https://same.example/live"]}""";
    private const string Two = """{"id": "a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d", "name": "Two", "streams": ["https://same.example/live"]}""";
    private const string Mine = """{"name": "Mine", "streams": ["https://same.example/live"]}""";
    // Mine fits both others equally well, so it's a station of its own.
    private const string SameStream = $$"""{"version": 1, "stations": [{{One}}, {{Two}}, {{Mine}}]}""";

    private static readonly byte[] PictureBytes = [1, 2, 3, 4];
    private static readonly Uri Kitchen = new("https://kitchen.example/live");
    // The names of ThreeStations.
    private static readonly string[] Starter = ["SomaFM Groove Salad Classic", "SomaFM n5MD", "Night Owl"];

    private readonly MemoryFolder _folder = new();
    private readonly FakeTimeProvider _time = new();
    private readonly FakeHttp _http;
    // The newest start's.
    private ListSources? _sources;

    public UserLibraryTests()
    {
        _http = new FakeHttp(_time);
    }

    // Storage

    [Fact]
    public async Task WrittenThenReadGivesTheSameLibrary()
    {
        var library = await StartAsync();
        var (a, b, c) = await StationsAsync(library);
        var favorites = library.Groups.First();
        var night = library.CreateGroup("Night drive")!;
        var sunday = library.CreateGroup("Sunday mornings")!;
        library.Edit(favorites, "Best", null, null);
        library.Edit(night, "Night drive", null, PictureBytes);
        library.Add(night, c);
        library.Add(night, a);
        library.Add(favorites, b);
        library.Add(sunday, a);
        library.Edit(a, "Morning ambient", null, null);
        library.Edit(b, "", null, PictureBytes);
        library.Edit(c, "", Station.InitialsTile, null);
        // In the station list's form, which StationId.Parse takes.
        Assert.Contains($"\"id\": \"{IdC}\"", _folder.Text("library.json"), StringComparison.Ordinal);

        var restarted = await StartAsync();

        var (a2, b2, c2) = await StationsAsync(restarted);
        Assert.Equal(["Best", "Night drive", "Sunday mornings"], restarted.Groups.Select(group => group.Name));
        Assert.Equal([b2], restarted.Groups.ElementAt(0).Stations);
        Assert.Equal([c2, a2], restarted.Groups.ElementAt(1).Stations);
        Assert.Equal([a2], restarted.Groups.ElementAt(2).Stations);
        Assert.Equal(night.Picture, restarted.Groups.ElementAt(1).Picture);
        Assert.Equal(night.Id, restarted.Groups.ElementAt(1).Id);
        Assert.Equal("Morning ambient", a2.DisplayName);
        Assert.Equal(b.UserPicture, b2.UserPicture);
        Assert.Equal(Station.InitialsTile, c2.UserLogo);
        Assert.Equal(new Guid(IdC), c2.Id);
    }

    [Fact]
    public async Task OutOfRangeIndexIsDroppedFromItsGroup()
    {
        _folder.Put("library.json", $$"""
            {"version": 1, "stations": [{{StationA}}],
             "favorites": {"stations": [5, 0, -1]},
             "groups": []}
            """);

        var library = await StartAsync();

        var (a, _, _) = await StationsAsync(library);
        Assert.Equal([a], library.Groups.Single().Stations);
    }

    // A reset deletes the picture's file, which a hand-edited name could point elsewhere.
    [Theory]
    [InlineData("../library.json")]
    [InlineData(".")]
    [InlineData("..")]
    public async Task PictureOutsideTheFolderIsDropped(string name)
    {
        _folder.Put("library.json", $$"""
            {"version": 1, "stations": [{"name": "Night Owl", "streams": ["https://c.example/live"], "userLogo": "{{name}}"}],
             "favorites": {"logo": "{{name}}", "stations": [0]}, "groups": []}
            """);

        var library = await StartAsync();

        var (_, _, c) = await StationsAsync(library);
        Assert.Null(c.UserLogo);
        Assert.Null(library.Groups.Single().Picture);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""[1, 2]""")]
    [InlineData("""{"stations": []}""")]
    [InlineData("""{"version": 1, "favorites": {"stations": []}, "groups": []}""")]
    [InlineData("""{"version": 1, "stations": {}, "favorites": {"stations": []}, "groups": []}""")]
    [InlineData("""{"version": 1, "stations": [], "groups": []}""")]
    [InlineData("""{"version": 1, "stations": [], "favorites": [], "groups": []}""")]
    [InlineData("""{"version": 1, "stations": [], "favorites": {"stations": []}}""")]
    [InlineData("""{"version": 1, "stations": [], "favorites": {"stations": []}, "groups": {}}""")]
    public async Task DamagedData(string content)
    {
        _folder.Put("library.json", content);

        var library = await StartAsync();

        var favorites = Assert.Single(library.Groups);
        Assert.True(favorites.IsFavorites);
        Assert.Empty(favorites.Stations);
        Assert.False(_folder.Files.ContainsKey("library.json"));
        var kept = Assert.Single(_folder.Files.Keys, name => name.StartsWith("library.", StringComparison.Ordinal));
        Assert.Equal(content, _folder.Text(kept));
    }

    [Fact]
    public async Task DataFromANewerVersion()
    {
        var content = $$"""{"version": 2, "stations": [{{StationA}}], "favorites": {"stations": [0]}, "groups": []}""";
        _folder.Put("library.json", content);

        var library = await StartAsync();

        Assert.Empty(library.Groups.Single().Stations);
        var kept = Assert.Single(_folder.Files.Keys, name => name.StartsWith("library.", StringComparison.Ordinal));
        Assert.Equal(content, _folder.Text(kept));
    }

    // As a hand-edited file saved in Windows-1252, whose é is the byte 0xE9.
    [Fact]
    public async Task DataThatIsntUtf8()
    {
        var text = """
            {"version": 1, "stations": [{"name": "Night Owl", "streams": ["https://c.example/live"], "userName": "Café"}],
             "favorites": {"stations": [0]}, "groups": []}
            """;
        var content = Encoding.Latin1.GetBytes(text);
        _folder.Files["library.json"] = content;

        var library = await StartAsync();

        Assert.Empty(library.Groups.Single().Stations);
        var (_, _, c) = await StationsAsync(library);
        Assert.Null(c.UserName);
        var kept = Assert.Single(_folder.Files.Keys, name => name.StartsWith("library.", StringComparison.Ordinal));
        Assert.Equal(content, _folder.Files[kept]);
    }

    // As saved by Windows PowerShell's Set-Content -Encoding UTF8.
    [Fact]
    public async Task DataWithAByteOrderMark()
    {
        var text = """
            {"version": 1, "stations": [{"name": "Night Owl", "streams": ["https://c.example/live"], "userName": "Café"}],
             "favorites": {"stations": [0]}, "groups": []}
            """;
        var bytes = Encoding.UTF8.GetBytes(text);
        _folder.Files["library.json"] = [0xEF, 0xBB, 0xBF, .. bytes];

        var library = await StartAsync();

        var (_, _, c) = await StationsAsync(library);
        Assert.Equal([c], library.Groups.Single().Stations);
        Assert.Equal("Café", c.UserName);
    }

    [Fact]
    public async Task PicturesOfASetAsideFileStay()
    {
        _folder.Put("library.json", """{"version": 2, "favorites": {"logo": "kept.png", "stations": []}}""");
        _folder.Files["logos/kept.png"] = PictureBytes;

        await StartAsync();

        Assert.True(_folder.Files.ContainsKey("logos/kept.png"));
    }

    [Fact]
    public async Task PicturesOfASetAsideFileStayAfterTheNextSave()
    {
        _folder.Put("library.json", """{"version": 2, "favorites": {"logo": "kept.png", "stations": []}}""");
        _folder.Files["logos/kept.png"] = PictureBytes;
        var library = await StartAsync();
        var favorites = library.Groups.First();
        library.Edit(favorites, "Best", null, null);

        await StartAsync();

        Assert.True(_folder.Files.ContainsKey("logos/kept.png"));
    }

    // Read as a file without stations, it would name no station's picture.
    [Fact]
    public async Task PicturesOfAFileWithMisspelledStationsStay()
    {
        _folder.Put("library.json", """
            {"version": 1, "station": [{"name": "Night Owl", "streams": ["https://c.example/live"], "userLogo": "kept.png"}],
             "favorites": {"stations": [0]}, "groups": []}
            """);
        _folder.Files["logos/kept.png"] = PictureBytes;

        await StartAsync();

        Assert.True(_folder.Files.ContainsKey("logos/kept.png"));
    }

    [Fact]
    public async Task FirstStartWritesNothing()
    {
        await StartAsync();

        Assert.Equal(0, _folder.Writes);
    }

    // Groups

    [Fact]
    public async Task FirstRun()
    {
        var library = await StartAsync();

        var favorites = Assert.Single(library.Groups);
        Assert.Equal("Favorites", favorites.Name);
        Assert.Empty(favorites.Stations);
    }

    [Fact]
    public async Task FavoritesCantBeDeleted()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var favorites = library.Groups.First();
        library.Add(favorites, a);
        var writes = _folder.Writes;
        var changes = 0;
        library.Changed += () => changes++;

        library.Delete(favorites);

        Assert.Same(favorites, library.Groups.Single());
        Assert.Equal([a], favorites.Stations);
        Assert.Equal(writes, _folder.Writes);
        Assert.Equal(0, changes);
    }

    [Fact]
    public async Task GenresArentGroups()
    {
        var library = await StartAsync();

        Assert.Single(library.Groups);
    }

    [Fact]
    public async Task NewGroup()
    {
        var library = await StartAsync();
        library.CreateGroup("Sunday mornings");

        var night = library.CreateGroup("  Night drive ");

        Assert.Equal(["Favorites", "Sunday mornings", "Night drive"], library.Groups.Select(group => group.Name));
        Assert.Empty(night!.Stations);
    }

    [Fact]
    public async Task NewGroupWithAStation()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var writes = _folder.Writes;

        var night = library.CreateGroup("Night drive", a);

        Assert.Equal([a], night!.Stations);
        Assert.Equal(writes + 1, _folder.Writes);
        var restarted = await StartAsync();
        var (a2, _, _) = await StationsAsync(restarted);
        Assert.Equal([a2], restarted.Groups.ElementAt(1).Stations);
    }

    [Fact]
    public async Task GroupNameOfSpacesOnly()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);

        var group = library.CreateGroup("   ", a);

        Assert.Null(group);
        Assert.Single(library.Groups);
        Assert.Equal(0, _folder.Writes);
    }

    [Fact]
    public async Task TwoGroupsWithOneName()
    {
        var library = await StartAsync();

        library.CreateGroup("Night drive");
        library.CreateGroup("Night drive");

        Assert.Equal(3, library.Groups.Count());
    }

    [Fact]
    public async Task RenameFavorites()
    {
        var library = await StartAsync();
        var favorites = library.Groups.First();

        library.Edit(favorites, "Best", null, null);
        library.Delete(favorites);

        Assert.Equal("Best", library.Groups.Single().Name);
    }

    // A later translation can then still name it.
    [Theory]
    [InlineData("Favorites")]
    [InlineData("  Favorites ")]
    public async Task FavoritesKeptUnnamed(string name)
    {
        var library = await StartAsync();
        var favorites = library.Groups.First();

        library.Edit(favorites, name, null, PictureBytes);

        Assert.Null(favorites.GivenName);
        Assert.NotNull(favorites.Picture);
    }

    [Fact]
    public async Task EmptyGroupName()
    {
        var library = await StartAsync();
        var night = library.CreateGroup("Night drive")!;

        library.Edit(night, " ", null, null);

        Assert.Equal("Night drive", night.Name);
    }

    [Fact]
    public async Task RenameAndPictureForAGroup()
    {
        var library = await StartAsync();
        var night = library.CreateGroup("Night drive")!;
        var writes = _folder.Writes;
        var changes = 0;
        library.Changed += () => changes++;

        library.Edit(night, " Late drive ", null, PictureBytes);

        Assert.Equal("Late drive", night.Name);
        Assert.Equal(PictureBytes, library.ReadPicture(night.Picture!));
        Assert.EndsWith(".png", night.Picture, StringComparison.Ordinal);
        // The picture, then library.json once.
        Assert.Equal(writes + 2, _folder.Writes);
        Assert.Equal(1, changes);
    }

    [Fact]
    public async Task GroupPictureKept()
    {
        var library = await StartAsync();
        var night = library.CreateGroup("Night drive")!;
        library.Edit(night, "Night drive", null, PictureBytes);
        var picture = night.Picture;

        library.Edit(night, "Late drive", picture, null);

        Assert.Equal(picture, night.Picture);
        Assert.Equal([picture!], _folder.List("logos"));
    }

    [Fact]
    public async Task PictureTakenAway()
    {
        var library = await StartAsync();
        var night = library.CreateGroup("Night drive")!;
        library.Edit(night, "Night drive", null, PictureBytes);

        library.Edit(night, "Night drive", null, null);

        Assert.Null(night.Picture);
        Assert.Empty(_folder.List("logos"));
    }

    [Fact]
    public async Task DeleteAGroup()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var favorites = library.Groups.First();
        var night = library.CreateGroup("Night drive")!;
        library.Edit(a, "Morning ambient", null, null);
        library.Add(night, a);
        library.Add(favorites, a);

        library.Delete(night);

        var restarted = await StartAsync();
        var (a2, _, _) = await StationsAsync(restarted);
        Assert.Equal(["Favorites"], restarted.Groups.Select(group => group.Name));
        Assert.Equal([a2], restarted.Groups.Single().Stations);
        Assert.Equal("Morning ambient", a2.DisplayName);
    }

    // As by a second press of Delete group, before its sheet goes.
    [Fact]
    public async Task DeletedTwice()
    {
        var library = await StartAsync();
        var night = library.CreateGroup("Night drive")!;
        library.Delete(night);
        var writes = _folder.Writes;
        var changes = 0;
        library.Changed += () => changes++;

        library.Delete(night);

        Assert.Equal(["Favorites"], library.Groups.Select(group => group.Name));
        Assert.Equal(writes, _folder.Writes);
        Assert.Equal(0, changes);
    }

    [Fact]
    public async Task AddToAGroup()
    {
        var library = await StartAsync();
        var (a, b, _) = await StationsAsync(library);
        var night = library.CreateGroup("Night drive")!;
        library.Add(night, a);

        library.Add(night, b);

        Assert.Equal([a, b], night.Stations);
    }

    [Fact]
    public async Task AddedTwice()
    {
        var library = await StartAsync();
        var (a, b, _) = await StationsAsync(library);
        var night = library.CreateGroup("Night drive")!;
        library.Add(night, a);
        library.Add(night, b);
        var writes = _folder.Writes;

        library.Add(night, a);

        Assert.Equal([a, b], night.Stations);
        Assert.Equal(writes, _folder.Writes);
    }

    [Fact]
    public async Task InSeveralGroups()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var favorites = library.Groups.First();
        var night = library.CreateGroup("Night drive")!;

        library.Add(favorites, a);
        library.Add(night, a);

        Assert.Equal([a], favorites.Stations);
        Assert.Equal([a], night.Stations);
    }

    [Fact]
    public async Task RemoveFromAGroup()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var favorites = library.Groups.First();
        var night = library.CreateGroup("Night drive")!;
        library.Add(favorites, a);
        library.Add(night, a);

        library.Remove(favorites, a);

        Assert.Empty(favorites.Stations);
        Assert.Equal([a], night.Stations);
    }

    [Fact]
    public async Task NewOrder()
    {
        var library = await StartAsync();
        var (a, b, c) = await StationsAsync(library);
        var night = library.CreateGroup("Night drive", a, b, c)!;
        var sunday = library.CreateGroup("Sunday mornings", a, b)!;
        var writes = _folder.Writes;

        library.Reorder(night, [c, a, b]);

        Assert.Equal([c, a, b], night.Stations);
        Assert.Equal([a, b], sunday.Stations);
        Assert.Equal(writes + 1, _folder.Writes);
        var restarted = await StartAsync();
        var stored = restarted.Groups.Single(group => group.Name == "Night drive");
        Assert.Equal([c.Name, a.Name, b.Name], stored.Stations.Select(station => station.Name));
    }

    [Fact]
    public async Task StationAddedMeanwhile()
    {
        var library = await StartAsync();
        var (a, b, c) = await StationsAsync(library);
        var night = library.CreateGroup("Night drive", a, b)!;
        library.Add(night, c);

        library.Reorder(night, [b, a]);

        Assert.Equal([b, a, c], night.Stations);
    }

    [Fact]
    public async Task StationRemovedMeanwhile()
    {
        var library = await StartAsync();
        var (a, b, c) = await StationsAsync(library);
        var night = library.CreateGroup("Night drive", a, b, c)!;
        library.Remove(night, b);

        library.Reorder(night, [c, b, a]);

        Assert.Equal([c, a], night.Stations);
    }

    [Fact]
    public async Task AddToAGroupInTheUsersOwnOrder()
    {
        var library = await StartAsync();
        var (a, b, c) = await StationsAsync(library);
        var night = library.CreateGroup("Night drive", a, b)!;
        library.Reorder(night, [b, a]);

        library.Add(night, c);

        Assert.Equal([b, a, c], night.Stations);
    }

    [Fact]
    public async Task OrderThatCantBeSaved()
    {
        var library = await StartAsync();
        var (a, b, c) = await StationsAsync(library);
        var night = library.CreateGroup("Night drive", a, b, c)!;
        var changes = 0;
        library.Changed += () => changes++;
        _folder.FailNextWrite = true;

        Assert.Throws<SaveFailedException>(() => library.Reorder(night, [c, b, a]));

        Assert.Equal([a, b, c], night.Stations);
        Assert.Equal(0, changes);
    }

    [Fact]
    public async Task SameOrderWritesNothing()
    {
        var library = await StartAsync();
        var (a, b, _) = await StationsAsync(library);
        var night = library.CreateGroup("Night drive", a, b)!;
        var writes = _folder.Writes;
        var changes = 0;
        library.Changed += () => changes++;

        library.Reorder(night, [a, b]);

        Assert.Equal(writes, _folder.Writes);
        Assert.Equal(0, changes);
    }

    [Fact]
    public async Task ExportFollowsTheNewOrder()
    {
        var library = await StartAsync();
        var (a, b, c) = await StationsAsync(library);
        var night = library.CreateGroup("Night drive", a, b, c)!;

        library.Reorder(night, [c, a, b]);

        var content = StationListWriter.Write(night.Stations);
        using var written = new MemoryStream(content);
        Assert.True(StationListReader.TryRead(written, out var exported));
        Assert.Equal([c.Name, a.Name, b.Name], exported.Select(station => station.Name));
    }

    [Fact]
    public async Task GroupStationGainsAnId()
    {
        _folder.Put("library.json", $$"""
            {"version": 1, "stations": [{"name": "Night Owl", "streams": ["https://c.example/live"]}],
             "favorites": {"stations": [0]}, "groups": []}
            """);

        var library = await StartAsync();

        var (_, _, c) = await StationsAsync(library);
        Assert.Equal([c], library.Groups.Single().Stations);
        Assert.Equal(new Guid(IdC), c.Id);
    }

    // As when a group's block is copied by hand: the second one could otherwise never be opened.
    [Fact]
    public async Task TwoGroupsWithOneId()
    {
        _folder.Put("library.json", $$"""
            {"version": 1, "stations": [{{StationA}}, {{StationB}}],
             "favorites": {"stations": []},
             "groups": [{"id": "{{IdNight}}", "name": "Night drive", "stations": [0]},
                        {"id": "{{IdNight}}", "name": "Night drive copy", "stations": [1]}]}
            """);

        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var (night, copy) = (library.Groups.ElementAt(1), library.Groups.ElementAt(2));
        library.Add(library.Groups.First(), a);

        Assert.Equal(new Guid(IdNight), night.Id);
        Assert.NotEqual(night.Id, copy.Id);
        Assert.NotNull(copy.Id);
        var restarted = await StartAsync();
        var (a2, b2, _) = await StationsAsync(restarted);
        Assert.Equal([night.Id, copy.Id], restarted.Groups.Skip(1).Select(group => group.Id));
        Assert.Equal(["Night drive", "Night drive copy"], restarted.Groups.Skip(1).Select(group => group.Name));
        Assert.Equal([a2], restarted.Groups.ElementAt(1).Stations);
        Assert.Equal([b2], restarted.Groups.ElementAt(2).Stations);
    }

    [Fact]
    public async Task SameStationFromAnotherList()
    {
        var library = await StartAsync();
        var (_, _, c) = await StationsAsync(library);
        var favorites = library.Groups.First();
        library.Add(favorites, c);
        var fromAnotherList = new Station { Id = new Guid(IdC), Name = "Night Owl", PrimaryStream = new Uri("https://other.example/owl") };

        library.Add(favorites, fromAnotherList);

        Assert.Equal([c], favorites.Stations);
    }

    [Fact]
    public async Task StationInTwoGroups()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var favorites = library.Groups.First();
        var night = library.CreateGroup("Night drive")!;
        library.Add(night, a);
        library.Add(favorites, a);

        var groups = library.GroupsOf(a);

        Assert.Equal([favorites, night], groups);
    }

    [Fact]
    public async Task StationInNoGroup()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        library.CreateGroup("Night drive");

        Assert.Empty(library.GroupsOf(a));
    }

    [Fact]
    public async Task ChangedAfterTheSave()
    {
        var library = await StartAsync();
        var writesWhenChanged = -1;
        library.Changed += () => writesWhenChanged = _folder.Writes;

        library.CreateGroup("Night drive");

        Assert.Equal(1, writesWhenChanged);
    }

    // Stations the user's data refers to

    [Fact]
    public async Task StationLeavesItsList()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var favorites = library.Groups.First();
        library.Add(favorites, a);

        var updated = await StartAsync($$"""{"version": 1, "stations": [{{StationB}}, {{StationC}}]}""");

        var stations = await updated.GetStationsAsync();
        Assert.Equal(["SomaFM n5MD", "Night Owl", "SomaFM Groove Salad Classic"], stations.Select(station => station.Name));
        var kept = updated.Groups.Single().Stations.Single();
        Assert.Same(stations[^1], kept);
        Assert.Equal(new Uri("https://a.example/live"), kept.PrimaryStream);
    }

    [Fact]
    public async Task ListChangesTheStation()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var favorites = library.Groups.First();
        library.Add(favorites, a);
        var newLogo = StationA.Replace("https://a.example/logo.png", "https://a.example/new.png", StringComparison.Ordinal);

        var updated = await StartAsync($$"""{"version": 1, "stations": [{{newLogo}}]}""");

        var station = updated.Groups.Single().Stations.Single();
        Assert.Equal(new Uri("https://a.example/new.png"), station.Logo);
        var stations = await updated.GetStationsAsync();
        Assert.Single(stations);
    }

    [Fact]
    public async Task CopyTakesTheListsValuesAtTheNextSave()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var favorites = library.Groups.First();
        library.Add(favorites, a);
        var newLogo = StationA.Replace("https://a.example/logo.png", "https://a.example/new.png", StringComparison.Ordinal);
        var updated = await StartAsync($$"""{"version": 1, "stations": [{{newLogo}}]}""");
        updated.CreateGroup("Night drive");

        var listless = await StartAsync("""{"version": 1, "stations": []}""");

        var station = listless.Groups.First().Stations.Single();
        Assert.Equal(new Uri("https://a.example/new.png"), station.Logo);
    }

    [Fact]
    public async Task FavoriteLeavesTheCatalog()
    {
        StoreCatalog($$"""{"version": 1, "stations": [{{StationA}}, {{StationB}}]}""");
        var library = await StartAsync();
        var (a, _) = await TwoStationsAsync(library);
        var night = library.CreateGroup("Night drive")!;
        library.Add(library.Groups.First(), a);
        library.Add(night, a);
        StoreCatalog($$"""{"version": 1, "stations": [{{StationB}}]}""");

        var restarted = await StartAsync();

        var stations = await restarted.GetStationsAsync();
        Assert.Equal(["SomaFM n5MD", "SomaFM Groove Salad Classic"], stations.Select(station => station.Name));
        var kept = stations[^1];
        Assert.Equal([kept], restarted.Groups.ElementAt(0).Stations);
        Assert.Equal([kept], restarted.Groups.ElementAt(1).Stations);
        Assert.Equal(new Uri("https://a.example/live"), kept.PrimaryStream);
        Assert.False(restarted.IsListed(kept));
    }

    [Fact]
    public async Task StationOfAListAfterARestart()
    {
        var library = await StartAsync(SameStream);
        var mine = (await library.GetStationsAsync())[2];
        library.Add(library.Groups.First(), mine);
        library.AddRecent(mine);

        var restarted = await StartAsync(SameStream);
        var shown = await restarted.GetShownAsync();
        restarted.AddRecent(shown[2]);

        Assert.Equal(["One", "Two", "Mine"], shown.Select(station => station.Name));
        Assert.Equal([shown[2]], restarted.Groups.First().Stations);
        Assert.Equal([shown[2]], restarted.Recent);
    }

    // As left by a version before this one, which took the copy of such a station for a new one at each start.
    [Theory]
    [InlineData(SameStream)]
    [InlineData(ThreeStations)]
    public async Task FileWithThreeCopiesOfAStation(string list)
    {
        const string kitchen = """{"name": "Mine", "streams": ["https://same.example/live"], "userName": "Kitchen"}""";
        const string lounge = """{"name": "Mine", "streams": ["https://same.example/live"], "userName": "Lounge"}""";
        _folder.Put("library.json", $$"""
            {"version": 1, "stations": [{{One}}, {{Two}}, {{Mine}}, {{kitchen}}, {{lounge}}],
             "favorites": {"stations": [0, 1, 2, 3, 4]}, "groups": [], "recent": [4, 3, 2]}
            """);

        var library = await StartAsync(list);

        Assert.Equal(["One", "Two", "Kitchen"], library.Groups.Single().Stations.Select(station => station.DisplayName));
        Assert.Equal(["Kitchen"], library.Recent.Select(station => station.DisplayName));
        Assert.Single(await ShownAsync(library), name => name == "Mine");
    }

    // A first catalog

    [Fact]
    public async Task FirstCatalog()
    {
        var library = await StartAsync();
        var (a, b, c) = await StationsAsync(library);
        var time = new FakeTimeProvider();
        var http = new FakeHttp(time);
        var engine = new FakeEngine();
        var player = new Player(new HttpClient(http), time, engine, new Settings(new MemoryFolder()), library);
        http.Stream(a.PrimaryStream);
        player.Play(a);
        http.LastBody(a.PrimaryStream).Send([1]);
        engine.Streams[^1].Play();
        var events = new List<string>();
        library.ListsChanged += () => events.Add("ListsChanged");
        library.Changed += () => events.Add("Changed");
        Assert.True(library.ListsStarterList);

        library.TakeInCatalog(Read($$"""{"version": 1, "stations": [{{StationD}}, {{StationB}}]}"""));

        var stations = await library.GetStationsAsync();
        Assert.Equal([a, b, c], stations[..3]);
        Assert.Equal(["SomaFM Groove Salad Classic", "SomaFM n5MD", "Night Owl", "Lounge Radio"], stations.Select(station => station.Name));
        Assert.Equal(["ListsChanged", "Changed"], events);
        Assert.False(library.ListsStarterList);
        Assert.Same(a, player.Station);
        Assert.Equal(PlayerState.Playing, player.State);
        Assert.False(engine.Streams[^1].IsStopped);
    }

    [Fact]
    public async Task LaterCatalog()
    {
        StoreCatalog($$"""{"version": 1, "stations": [{{StationA}}]}""");
        var library = await StartAsync();
        var changes = 0;
        library.ListsChanged += () => changes++;
        library.Changed += () => changes++;
        Assert.False(library.ListsStarterList);
        StoreCatalog($$"""{"version": 1, "stations": [{{StationB}}]}""");

        library.TakeInCatalog(Read($$"""{"version": 1, "stations": [{{StationB}}]}"""));

        var stations = await library.GetStationsAsync();
        Assert.Equal(["SomaFM Groove Salad Classic"], stations.Select(station => station.Name));
        Assert.Equal(0, changes);
        var restarted = await StartAsync();
        var afterRestart = await restarted.GetStationsAsync();
        Assert.Equal(["SomaFM n5MD"], afterRestart.Select(station => station.Name));
    }

    [Fact]
    public async Task UsersDataSurvives()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        library.Add(library.Groups.First(), a);
        library.Edit(a, "Morning ambient", null, null);
        var listedA = $$"""{"id": "{{IdA}}", "name": "Groove Salad Classic", "streams": ["http://a.example/live/"]}""";

        library.TakeInCatalog(Read($$"""{"version": 1, "stations": [{{listedA}}]}"""));

        var favorite = library.Groups.First().Stations.Single();
        Assert.Same(a, favorite);
        Assert.Equal("Morning ambient", favorite.DisplayName);
        Assert.Equal(new Guid(IdA), favorite.Id);
        var stations = await library.GetStationsAsync();
        Assert.Equal(3, stations.Length);
    }

    [Fact]
    public async Task StationKeepsItsPlaceWhenACatalogIsTakenIn()
    {
        var library = await StartAsync();
        var before = await library.GetStationsAsync();

        library.TakeInCatalog(Read($$"""{"version": 1, "stations": [{{StationD}}, {{StationC}}, {{StationA}}]}"""));

        var after = await library.GetStationsAsync();
        for (var index = 0; index < before.Length; index++)
            Assert.Same(before[index], after[index]);
    }

    [Fact]
    public async Task ListedStations()
    {
        _folder.Put("library.json", $$"""
            {"version": 1, "stations": [{"name": "Kept", "streams": ["https://kept.example/live"]}],
             "favorites": {"stations": [0]}, "groups": []}
            """);
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);

        library.TakeInCatalog(Read($$"""{"version": 1, "stations": [{{StationD}}]}"""));

        var stations = await library.GetStationsAsync();
        Assert.Equal(["SomaFM Groove Salad Classic", "SomaFM n5MD", "Night Owl", "Kept", "Lounge Radio"], stations.Select(station => station.Name));
        Assert.True(library.IsListed(a));
        Assert.True(library.IsListed(stations[^1]));
        Assert.False(library.IsListed(stations[3]));
    }

    [Fact]
    public async Task UserDataStationListedByAFirstCatalog()
    {
        _folder.Put("library.json", $$"""
            {"version": 1, "stations": [{"name": "Kept", "streams": ["https://kept.example/live"]}],
             "favorites": {"stations": [0]}, "groups": []}
            """);
        var library = await StartAsync();
        var kept = library.Groups.First().Stations.Single();

        library.TakeInCatalog(Read("""{"version": 1, "stations": [{"name": "Kept FM", "streams": ["https://kept.example/live"]}]}"""));

        Assert.True(library.IsListed(kept));
    }

    // Lists the user added

    [Fact]
    public async Task TwoLists()
    {
        var library = await StartAsync();

        await AddListAsync(library, "kitchen.json", K1, OtherA, K2);
        await AddListAsync(library, "club.json", K2, C1);

        string[] order = ["SomaFM Groove Salad Classic", "SomaFM n5MD", "Night Owl", "Kitchen One", "Kitchen Two", "Club One"];
        Assert.Equal(order, await ShownAsync(library));
        var restarted = await StartAsync();
        Assert.Equal(order, await ShownAsync(restarted));
        Assert.Equal(["kitchen.json", "club.json"], restarted.Lists.Select(entry => entry.Name));
    }

    [Fact]
    public async Task StationAlreadyInTheCatalog()
    {
        var library = await StartAsync();
        var (_, _, c) = await StationsAsync(library);
        var otherC = $$"""{"id": "{{IdC}}", "name": "Owl at night", "streams": ["https://elsewhere.example/live"]}""";

        var added = await AddListAsync(library, "kitchen.json", K1, otherC, K2);

        Assert.Equal(ListResult.Added, added.Result);
        Assert.Equal(2, added.New);
        Assert.Equal(1, added.Known);
        var shown = await library.GetShownAsync();
        Assert.Single(shown, station => station.Id == new Guid(IdC));
        Assert.Equal("Night Owl", c.DisplayName);
        Assert.Equal(["SomaFM Groove Salad Classic", "SomaFM n5MD", "Night Owl", "Kitchen One", "Kitchen Two"], shown.Select(station => station.Name));
    }

    [Fact]
    public async Task StationTheUserRenamed()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        library.Edit(a, "Glitch", null, null);

        await AddListAsync(library, "kitchen.json", OtherA);

        Assert.Equal("Glitch", a.DisplayName);
        var restarted = await StartAsync();
        var (a2, _, _) = await StationsAsync(restarted);
        Assert.Equal("Glitch", a2.DisplayName);
        Assert.Equal("SomaFM Groove Salad Classic", a2.Name);
    }

    [Fact]
    public async Task ListWhoseCopyCantBeReadIsSkippedAndKept()
    {
        var library = await StartAsync();
        var entry = (await AddListAsync(library, "kitchen.json", K1)).Entry!;
        _folder.Put($"lists/{entry.File}", "not json");

        var restarted = await StartAsync();

        Assert.DoesNotContain("Kitchen One", await ShownAsync(restarted));
        var kept = Assert.Single(restarted.Lists);
        Assert.Empty(restarted.StationsOf(kept));
    }

    [Fact]
    public async Task ListAddedBeforeTheFirstCatalog()
    {
        var library = await StartAsync();
        await AddListAsync(library, "kitchen.json", K1);

        library.TakeInCatalog(Read($$"""{"version": 1, "stations": [{{StationD}}, {{StationB}}]}"""));

        Assert.Equal(["SomaFM Groove Salad Classic", "SomaFM n5MD", "Night Owl", "Lounge Radio", "Kitchen One"], await ShownAsync(library));
    }

    [Fact]
    public async Task StationAFirstCatalogSharesWithAnAddedList()
    {
        var library = await StartAsync();
        await AddListAsync(library, "kitchen.json", K1, K2);

        library.TakeInCatalog(Read($$"""{"version": 1, "stations": [{{StationD}}, {{K1}}]}"""));

        Assert.Equal(["SomaFM Groove Salad Classic", "SomaFM n5MD", "Night Owl", "Lounge Radio", "Kitchen One", "Kitchen Two"], await ShownAsync(library));
        var shown = await library.GetShownAsync();
        Assert.Equal(shown.Length, shown.Distinct().Count());
    }

    [Fact]
    public async Task ListAddedWhileARemovedListsStationIsShown()
    {
        var library = await StartAsync();
        var kitchen = await AddListAsync(library, "kitchen.json", K1);
        var k1 = library.StationsOf(kitchen.Entry!).Single();
        library.Add(library.Groups.First(), k1);
        library.RemoveList(kitchen.Entry!);

        await AddListAsync(library, "club.json", C1);

        Assert.Equal(["SomaFM Groove Salad Classic", "SomaFM n5MD", "Night Owl", "Club One", "Kitchen One"], await ShownAsync(library));
    }

    [Fact]
    public async Task ListRemovedAndAddedAgain()
    {
        var library = await StartAsync();
        var kitchen = await AddListAsync(library, "kitchen.json", K1, K2, K3);
        var k1 = library.StationsOf(kitchen.Entry!)[0];
        library.Add(library.Groups.First(), k1);
        library.RemoveList(kitchen.Entry!);

        var again = await AddListAsync(library, "kitchen.json", K1, K2, K3);

        Assert.Equal(ListResult.Added, again.Result);
        Assert.Equal(3, again.New);
        Assert.Equal(0, again.Known);
        Assert.Equal(["SomaFM Groove Salad Classic", "SomaFM n5MD", "Night Owl", "Kitchen One", "Kitchen Two", "Kitchen Three"], await ShownAsync(library));
    }

    [Fact]
    public async Task SameFileTwice()
    {
        var library = await StartAsync();
        await AddListAsync(library, "kitchen.json", K1);
        var events = 0;
        library.ListsChanged += () => events++;

        var again = await AddListAsync(library, "kitchen.json", K1);

        Assert.Equal(ListResult.AlreadyThere, again.Result);
        Assert.Null(again.Entry);
        Assert.Single(library.Lists);
        Assert.Single(_folder.List("lists"));
        Assert.Equal(0, events);
    }

    [Fact]
    public async Task SameAddressTwice()
    {
        var url = new Uri("https://example.org/stations.json");
        var library = await StartAsync();
        _http.Bytes(url, Encoding.UTF8.GetBytes($$"""{"version": 1, "stations": [{{K1}}]}"""), "application/json");
        library.AddList((await _sources!.PrepareUrlAsync(url.AbsoluteUri)).List!);
        _http.Bytes(url, Encoding.UTF8.GetBytes($$"""{"version": 1, "stations": [{{K1}}, {{K2}}]}"""), "application/json");

        var again = library.AddList((await _sources.PrepareUrlAsync(url.AbsoluteUri)).List!);

        Assert.Equal(ListResult.AlreadyThere, again.Result);
        Assert.Single(library.Lists);
        Assert.Single(_folder.List("lists"));
        Assert.DoesNotContain("Kitchen Two", await ShownAsync(library));
    }

    // The reader keeps both entries, as their streams differ; both match the one known station.
    [Fact]
    public async Task ListWithTwoEntriesForOneStationCountsItOnce()
    {
        var twoStreams = """{"name": "Two streams", "streams": ["https://s1.example/live", "https://s2.example/live"]}""";
        var library = await StartAsync($$"""{"version": 1, "stations": [{{twoStreams}}]}""");

        var added = await AddListAsync(
            library,
            "kitchen.json",
            """{"name": "First", "streams": ["https://s1.example/live"]}""",
            """{"name": "Second", "streams": ["https://s2.example/live"]}""");

        Assert.Equal(0, added.New);
        Assert.Equal(1, added.Known);
        Assert.Equal(["Two streams"], library.StationsOf(added.Entry!).Select(station => station.Name));
    }

    [Fact]
    public async Task StationWithoutAnIdThatAnotherListHasToo()
    {
        var library = await StartAsync(SameStream);

        var added = await AddListAsync(library, "kitchen.json", Mine, K1);

        Assert.Equal(1, added.New);
        Assert.Equal(1, added.Known);
        Assert.Equal(["One", "Two", "Mine", "Kitchen One"], await ShownAsync(library));
    }

    [Fact]
    public async Task AddListReadsNoFile()
    {
        var library = await StartAsync();
        var preparation = await PrepareAsync("kitchen.json", K1);
        _folder.FailOpensWith = new IOException("No file is read on the UI's thread.");

        var added = library.AddList(preparation.List!);

        Assert.Equal(ListResult.Added, added.Result);
    }

    [Fact]
    public async Task IndexWriteThatFailsChangesNothing()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var before = await library.GetStationsAsync();
        var preparation = await PrepareAsync("kitchen.json", K1, $$"""{"id": "{{IdA}}", "name": "A", "streams": ["https://a.example/live"]}""");
        _folder.FailWritesTo = "lists.json";
        var events = 0;
        library.ListsChanged += () => events++;

        Assert.Throws<SaveFailedException>(() => library.AddList(preparation.List!));

        Assert.Equal(before, await library.GetStationsAsync());
        Assert.Null(a.Id);
        Assert.Empty(library.Lists);
        Assert.Empty(_folder.List("lists"));
        Assert.Equal(0, events);
    }

    [Fact]
    public async Task AddedListRaisesListsChangedThenChanged()
    {
        var library = await StartAsync();
        var events = new List<string>();
        library.ListsChanged += () => events.Add("ListsChanged");
        library.Changed += () => events.Add("Changed");

        await AddListAsync(library, "kitchen.json", K1);

        Assert.Equal(["ListsChanged", "Changed"], events);
    }

    [Fact]
    public async Task StationsKeepTheirIndexesWhenListsChange()
    {
        var library = await StartAsync();
        var before = await library.GetStationsAsync();

        var kitchen = await AddListAsync(library, "kitchen.json", K1, OtherA);
        var added = await library.GetStationsAsync();
        library.RemoveList(kitchen.Entry!);
        var after = await library.GetStationsAsync();

        Assert.Equal(before, added[..before.Length]);
        Assert.Equal(added, after);
    }

    // Removing a list

    [Fact]
    public async Task RemoveAList()
    {
        var library = await StartAsync();
        var kitchen = (await AddListAsync(library, "kitchen.json", K1, K2)).Entry!;
        var (k1, k2) = (library.StationsOf(kitchen)[0], library.StationsOf(kitchen)[1]);
        var favorites = library.Groups.First();
        library.Add(favorites, k1);
        var events = new List<string>();
        library.ListsChanged += () => events.Add("ListsChanged");
        library.Changed += () => events.Add("Changed");

        library.RemoveList(kitchen);

        Assert.Equal(["SomaFM Groove Salad Classic", "SomaFM n5MD", "Night Owl", "Kitchen One"], await ShownAsync(library));
        Assert.Equal([k1], favorites.Stations);
        Assert.False(library.IsListed(k1));
        Assert.Contains(k2, await library.GetStationsAsync());
        Assert.Empty(library.Lists);
        Assert.Empty(_folder.List("lists"));
        Assert.Equal(["ListsChanged", "Changed"], events);
    }

    [Fact]
    public async Task StationAnotherListHas()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var kitchen = (await AddListAsync(library, "kitchen.json", K1, OtherA)).Entry!;

        library.RemoveList(kitchen);

        Assert.True(library.IsListed(a));
        Assert.Equal(["SomaFM Groove Salad Classic", "SomaFM n5MD", "Night Owl"], await ShownAsync(library));
    }

    [Fact]
    public async Task StationTwoListsShare()
    {
        var library = await StartAsync();
        var kitchen = (await AddListAsync(library, "kitchen.json", Shared, K1)).Entry!;
        await AddListAsync(library, "club.json", C1, Shared);
        Assert.Equal(["SomaFM Groove Salad Classic", "SomaFM n5MD", "Night Owl", "Shared", "Kitchen One", "Club One"], await ShownAsync(library));

        library.RemoveList(kitchen);

        Assert.Equal(["SomaFM Groove Salad Classic", "SomaFM n5MD", "Night Owl", "Club One", "Shared"], await ShownAsync(library));
    }

    [Fact]
    public async Task RemovedForGood()
    {
        var url = new Uri("https://example.org/stations.json");
        _http.Bytes(url, Encoding.UTF8.GetBytes($$"""{"version": 1, "stations": [{{K1}}]}"""), "application/json");
        var library = await StartAsync();
        var entry = library.AddList((await _sources!.PrepareUrlAsync(url.AbsoluteUri)).List!).Entry!;

        library.RemoveList(entry);

        var restarted = await StartAsync();
        Assert.Empty(restarted.Lists);
        Assert.DoesNotContain("Kitchen One", await ShownAsync(restarted));
    }

    [Fact]
    public async Task RemovalThatCantBeSaved()
    {
        var library = await StartAsync();
        var kitchen = (await AddListAsync(library, "kitchen.json", K1)).Entry!;
        _folder.FailWritesTo = "lists.json";
        var events = 0;
        library.ListsChanged += () => events++;

        Assert.Throws<SaveFailedException>(() => library.RemoveList(kitchen));

        Assert.Equal([kitchen], library.Lists);
        Assert.Contains("Kitchen One", await ShownAsync(library));
        Assert.True(_folder.Files.ContainsKey($"lists/{kitchen.File}"));
        Assert.Equal(0, events);
    }

    // "Removal message" holds this rule.
    [Fact]
    public async Task RemovalMessage()
    {
        var library = await StartAsync();
        var kitchen = (await AddListAsync(library, "kitchen.json", K1, K2, K3)).Entry!;
        var stations = library.StationsOf(kitchen);
        library.Add(library.Groups.First(), stations[0]);
        library.Edit(stations[1], "Glitch", null, null);
        var club = (await AddListAsync(library, "club.json", C1)).Entry!;

        var kept = library.RemoveList(kitchen);
        var none = library.RemoveList(club);

        Assert.Equal(2, kept);
        Assert.Equal(0, none);
    }

    [Fact]
    public async Task ListRemovedTwice()
    {
        var library = await StartAsync();
        var kitchen = (await AddListAsync(library, "kitchen.json", K1)).Entry!;
        library.RemoveList(kitchen);
        var events = 0;
        library.ListsChanged += () => events++;

        var kept = library.RemoveList(kitchen);

        Assert.Null(kept);
        Assert.Empty(library.Lists);
        Assert.Equal(0, events);
    }

    [Fact]
    public async Task RenamedStationOfARemovedListIsStillShown()
    {
        var library = await StartAsync();
        var kitchen = (await AddListAsync(library, "kitchen.json", K1)).Entry!;
        var k1 = library.StationsOf(kitchen).Single();
        library.Edit(k1, "Glitch", null, null);

        library.RemoveList(kitchen);

        Assert.Contains(k1, await library.GetShownAsync());
    }

    // A group from an added list

    [Fact]
    public async Task AcceptTheOffer()
    {
        var library = await StartAsync();
        library.CreateGroup("Night drive");
        var kitchen = (await AddListAsync(library, "kitchen.json", K1, K2)).Entry!;
        var writes = _folder.Writes;

        var group = library.CreateGroup(kitchen.GroupName, library.StationsOf(kitchen))!;

        Assert.Equal(1, _folder.Writes - writes);
        Assert.Equal(["Favorites", "Night drive", "kitchen"], library.Groups.Select(each => each.Name));
        Assert.Equal(["Kitchen One", "Kitchen Two"], group.Stations.Select(station => station.Name));
        var restarted = await StartAsync();
        Assert.Equal(["Kitchen One", "Kitchen Two"], restarted.Groups.Last().Stations.Select(station => station.Name));
    }

    [Fact]
    public async Task GroupWithAKnownStation()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var kitchen = (await AddListAsync(library, "kitchen.json", K1, OtherA, K2)).Entry!;

        var group = library.CreateGroup(kitchen.GroupName, library.StationsOf(kitchen))!;

        Assert.Equal(3, group.Stations.Count());
        Assert.Same(a, group.Stations.ElementAt(1));
    }

    [Fact]
    public async Task GroupThatCantBeSaved()
    {
        var library = await StartAsync();
        var kitchen = (await AddListAsync(library, "kitchen.json", K1, K2)).Entry!;
        _folder.FailWritesTo = "library.json";

        Assert.Throws<SaveFailedException>(() => library.CreateGroup(kitchen.GroupName, library.StationsOf(kitchen)));

        Assert.Equal([kitchen], library.Lists);
        Assert.Single(library.Groups);
    }

    [Fact]
    public async Task ListRemovedGroupKept()
    {
        var library = await StartAsync();
        var kitchen = (await AddListAsync(library, "kitchen.json", K1, K2)).Entry!;
        var group = library.CreateGroup(kitchen.GroupName, library.StationsOf(kitchen))!;

        library.RemoveList(kitchen);

        Assert.Equal(["Kitchen One", "Kitchen Two"], group.Stations.Select(station => station.Name));
        Assert.Equal(["SomaFM Groove Salad Classic", "SomaFM n5MD", "Night Owl", "Kitchen One", "Kitchen Two"], await ShownAsync(library));
    }

    // Pictures

    [Fact]
    public async Task GroupPictureReplaced()
    {
        var library = await StartAsync();
        var night = library.CreateGroup("Night drive")!;
        library.Edit(night, "Night drive", null, PictureBytes);
        var first = night.Picture;

        library.Edit(night, "Night drive", null, [5, 6]);

        Assert.Equal([night.Picture!], _folder.List("logos"));
        Assert.NotEqual(first, night.Picture);
    }

    [Fact]
    public async Task DeletedGroupsPicture()
    {
        var library = await StartAsync();
        var night = library.CreateGroup("Night drive")!;
        library.Edit(night, "Night drive", null, PictureBytes);

        library.Delete(night);

        Assert.Empty(_folder.List("logos"));
    }

    [Fact]
    public async Task UnnamedPictureRemovedAtStart()
    {
        var library = await StartAsync();
        var night = library.CreateGroup("Night drive")!;
        library.Edit(night, "Night drive", null, PictureBytes);
        _folder.Files["logos/left-by-a-crash.png"] = PictureBytes;

        await StartAsync();

        Assert.Equal([night.Picture!], _folder.List("logos"));
    }

    // A save cut off before its move leaves library.json.tmp, which isn't a file set aside.
    [Fact]
    public async Task UnnamedPictureRemovedBesideAnUnfinishedSave()
    {
        _folder.Put("library.json.tmp", "{");
        _folder.Put("library.json", """{"version": 1, "stations": [], "favorites": {"stations": []}, "groups": []}""");
        _folder.Files["logos/left-by-a-crash.png"] = PictureBytes;

        await StartAsync();

        Assert.Empty(_folder.List("logos"));
    }

    [Fact]
    public async Task PictureWrittenBeforeTheSaveThatNamesIt()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var pictureWhenChanged = false;
        library.Changed += () => pictureWhenChanged = library.ReadPicture(a.UserPicture!) is not null;

        library.Edit(a, "", null, PictureBytes);

        Assert.True(pictureWhenChanged);
    }

    // A picture's file can be deleted between the check and the open, or locked by another app.
    [Theory]
    [InlineData(typeof(FileNotFoundException))]
    [InlineData(typeof(IOException))]
    [InlineData(typeof(UnauthorizedAccessException))]
    public async Task PictureThatCantBeRead(Type failure)
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        library.Edit(a, "", null, PictureBytes);
        _folder.FailOpensWith = (Exception)Activator.CreateInstance(failure)!;

        var picture = library.ReadPicture(a.UserPicture!);

        Assert.Null(picture);
    }

    [Fact]
    public async Task PictureThatsGone()
    {
        var library = await StartAsync();

        Assert.Null(library.ReadPicture("gone.png"));
    }

    // Station overrides

    [Fact]
    public async Task RenameAStation()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);

        library.Edit(a, " Morning ambient ", null, null);

        Assert.Equal("Morning ambient", a.DisplayName);
        Assert.Equal("SomaFM Groove Salad Classic", a.Name);
    }

    [Fact]
    public async Task RenamedStationInNoGroup()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);

        library.Edit(a, "Morning ambient", null, null);

        var restarted = await StartAsync();
        var (a2, _, _) = await StationsAsync(restarted);
        Assert.Equal("Morning ambient", a2.DisplayName);
        Assert.Empty(restarted.GroupsOf(a2));
    }

    [Fact]
    public async Task EmptyStationName()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        library.Edit(a, "Morning ambient", null, null);

        library.Edit(a, "  ", null, null);

        Assert.Null(a.UserName);
        Assert.Equal("SomaFM Groove Salad Classic", a.DisplayName);
    }

    [Fact]
    public async Task RenameAndPictureForAStation()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var writes = _folder.Writes;
        var changes = 0;
        library.Changed += () => changes++;

        library.Edit(a, "Morning ambient", null, PictureBytes);

        Assert.Equal("Morning ambient", a.DisplayName);
        Assert.Equal(PictureBytes, library.ReadPicture(a.UserPicture!));
        Assert.EndsWith(".png", a.UserPicture, StringComparison.Ordinal);
        Assert.Null(a.DisplayLogo);
        // The picture, then library.json once.
        Assert.Equal(writes + 2, _folder.Writes);
        Assert.Equal(1, changes);
    }

    [Fact]
    public async Task StationPictureKept()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        library.Edit(a, "", null, PictureBytes);
        var picture = a.UserPicture;

        library.Edit(a, "Morning ambient", picture, null);

        Assert.Equal(picture, a.UserPicture);
        Assert.Equal([picture!], _folder.List("logos"));
    }

    [Fact]
    public async Task OriginalDeleted()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        byte[] original = [1, 2, 3, 4];

        library.Edit(a, "", null, original);
        Array.Clear(original);

        Assert.Equal(PictureBytes, library.ReadPicture(a.UserPicture!));
    }

    [Fact]
    public async Task InitialsTileInPlaceOfTheListsLogo()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);

        library.Edit(a, "", Station.InitialsTile, null);

        Assert.Null(a.DisplayLogo);
        Assert.Null(a.UserPicture);
    }

    [Fact]
    public async Task ResetTheNameOnly()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        library.Edit(a, "Morning ambient", null, PictureBytes);

        library.ResetName(a);

        Assert.Equal("SomaFM Groove Salad Classic", a.DisplayName);
        Assert.NotNull(a.UserPicture);
    }

    [Fact]
    public async Task ResetTheLogo()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        library.Edit(a, "Morning ambient", Station.InitialsTile, null);

        library.ResetLogo(a);

        Assert.Equal(new Uri("https://a.example/logo.png"), a.DisplayLogo);
        Assert.Equal("Morning ambient", a.DisplayName);
    }

    [Fact]
    public async Task StationPictureReplaced()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        library.Edit(a, "", null, PictureBytes);
        library.Edit(a, "", null, [5, 6]);

        library.ResetLogo(a);

        Assert.Empty(_folder.List("logos"));
    }

    [Fact]
    public async Task ResetStationIsNoLongerKept()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        library.Edit(a, "Morning ambient", null, null);

        library.ResetName(a);

        Assert.DoesNotContain("SomaFM Groove Salad Classic", _folder.Text("library.json"), StringComparison.Ordinal);
    }

    // Kept across restarts

    [Fact]
    public async Task Restart()
    {
        var library = await StartAsync();
        var (a, b, _) = await StationsAsync(library);
        var night = library.CreateGroup("Night drive")!;
        library.Add(night, b);
        library.Add(night, a);
        library.Edit(a, "Morning ambient", null, null);

        var restarted = await StartAsync();

        var (a2, b2, _) = await StationsAsync(restarted);
        Assert.Equal(["Favorites", "Night drive"], restarted.Groups.Select(group => group.Name));
        Assert.Equal([b2, a2], restarted.Groups.ElementAt(1).Stations);
        Assert.Equal("Morning ambient", a2.DisplayName);
    }

    [Fact]
    public async Task AppClosedRightAfterAChange()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);

        var favorites = library.Groups.First();
        library.Add(favorites, a);

        var restarted = await StartAsync();
        var (a2, _, _) = await StationsAsync(restarted);
        Assert.Equal([a2], restarted.Groups.First().Stations);
    }

    [Fact]
    public async Task SaveCutOffLeavesTheStateBefore()
    {
        var library = await StartAsync();
        var (a, b, _) = await StationsAsync(library);
        var favorites = library.Groups.First();
        library.Add(favorites, a);
        _folder.FailNextWrite = true;

        Assert.Throws<SaveFailedException>(() => library.Add(favorites, b));

        Assert.Equal([a], favorites.Stations);
        var restarted = await StartAsync();
        var (a2, _, _) = await StationsAsync(restarted);
        Assert.Equal([a2], restarted.Groups.First().Stations);
    }

    // A change that can't be saved

    [Fact]
    public async Task SaveFails()
    {
        var library = await StartAsync();
        var (a, b, _) = await StationsAsync(library);
        var changes = 0;
        library.Changed += () => changes++;
        _folder.FailWritesTo = "library.json";

        var failure = Assert.Throws<SaveFailedException>(() => library.Edit(a, "Glitch", null, null));

        Assert.IsType<IOException>(failure.InnerException);
        Assert.Equal("SomaFM Groove Salad Classic", a.DisplayName);
        Assert.Equal(0, changes);
        _folder.FailWritesTo = null;
        library.Add(library.Groups.First(), b);
        var restarted = await StartAsync();
        var (a2, _, _) = await StationsAsync(restarted);
        Assert.Null(a2.UserName);
    }

    [Fact]
    public async Task PictureThatCantBeSaved()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var changes = 0;
        library.Changed += () => changes++;
        // The picture is written first.
        _folder.FailNextWrite = true;

        Assert.Throws<SaveFailedException>(() => library.Edit(a, "Glitch", null, PictureBytes));

        Assert.Null(a.UserLogo);
        Assert.Null(a.UserName);
        Assert.Empty(_folder.List("logos"));
        Assert.Equal(0, _folder.Writes);
        Assert.Equal(0, changes);
    }

    // Each change, undone whole when library.json can't be written: the in-memory library is as before,
    // so the next save writes it as it was, and no picture the change stored is kept.
    [Theory]
    [InlineData("create a group")]
    [InlineData("create a group with a station")]
    [InlineData("rename a group and give it a picture")]
    [InlineData("take a group's picture away")]
    [InlineData("delete a group")]
    [InlineData("add to a group")]
    [InlineData("remove from a group")]
    [InlineData("rename a station and give it a picture")]
    [InlineData("show a station's initials")]
    [InlineData("reset a station's name")]
    [InlineData("reset a station's logo")]
    [InlineData("keep a recent station")]
    [InlineData("clear the recent stations")]
    public async Task EachChangeUndoneWhenItCantBeSaved(string change)
    {
        var library = await StartAsync();
        var (a, b, c) = await StationsAsync(library);
        var favorites = library.Groups.First();
        var night = library.CreateGroup("Night drive")!;
        var sunday = library.CreateGroup("Sunday mornings")!;
        library.Edit(night, "Night drive", null, PictureBytes);
        library.Add(night, a);
        library.Add(night, c);
        library.Add(favorites, b);
        library.Edit(a, "Morning ambient", null, [5, 6]);
        library.AddRecent(a);
        library.AddRecent(b);
        var file = _folder.Text("library.json");
        var pictures = _folder.List("logos");
        var groups = library.Groups.ToArray();
        var changes = 0;
        library.Changed += () => changes++;
        _folder.FailWritesTo = "library.json";
        Action run = change switch
        {
            "create a group" => () => library.CreateGroup("Late drive"),
            "create a group with a station" => () => library.CreateGroup("Late drive", b),
            "rename a group and give it a picture" => () => library.Edit(night, "Late drive", null, [7, 8]),
            "take a group's picture away" => () => library.Edit(night, "Night drive", null, null),
            "delete a group" => () => library.Delete(night),
            "add to a group" => () => library.Add(sunday, b),
            "remove from a group" => () => library.Remove(night, a),
            "rename a station and give it a picture" => () => library.Edit(b, "Glitch", null, [7, 8]),
            "show a station's initials" => () => library.Edit(a, "Morning ambient", Station.InitialsTile, null),
            "reset a station's name" => () => library.ResetName(a),
            "reset a station's logo" => () => library.ResetLogo(a),
            "keep a recent station" => () => library.AddRecent(c),
            "clear the recent stations" => library.ClearRecent,
            _ => throw new ArgumentOutOfRangeException(nameof(change)),
        };

        Assert.Throws<SaveFailedException>(run);

        Assert.Equal(0, changes);
        Assert.Equal(groups, library.Groups);
        Assert.Equal([b, a], library.Recent);
        Assert.Equal(pictures.Order(), _folder.List("logos").Order());
        _folder.FailWritesTo = null;
        library.Edit(c, "", null, null);
        Assert.Equal(file, _folder.Text("library.json"));
    }

    // The change is saved, so it isn't undone.
    [Fact]
    public async Task ChangedHandlerThatThrows()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var favorites = library.Groups.First();
        library.Changed += () => throw new InvalidOperationException("A screen failed.");

        Assert.Throws<InvalidOperationException>(() => library.Add(favorites, a));

        Assert.Equal([a], favorites.Stations);
        var restarted = await StartAsync();
        var (a2, _, _) = await StationsAsync(restarted);
        Assert.Equal([a2], restarted.Groups.First().Stations);
    }

    // The old picture is left to the next start's sweep.
    [Fact]
    public async Task OldPictureThatCantBeDeleted()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        library.Edit(a, "", null, PictureBytes);
        var old = a.UserPicture!;
        _folder.FailDeletes = true;

        library.Edit(a, "", null, [5, 6]);

        Assert.NotEqual(old, a.UserPicture);
        Assert.Contains(old, _folder.List("logos"));
        _folder.FailDeletes = false;
        await StartAsync();
        Assert.Equal([a.UserPicture!], _folder.List("logos"));
    }

    [Fact]
    public async Task DeletedGroupsPictureThatCantBeDeleted()
    {
        var library = await StartAsync();
        var night = library.CreateGroup("Night drive")!;
        library.Edit(night, "Night drive", null, PictureBytes);
        _folder.FailDeletes = true;

        library.Delete(night);

        Assert.Single(library.Groups);
    }

    // Overrides survive list updates

    [Fact]
    public async Task ListRenamesTheStation()
    {
        var library = await StartAsync();
        var (_, b, _) = await StationsAsync(library);
        library.Edit(b, "Glitch", null, null);
        var renamed = StationB.Replace("SomaFM n5MD", "SomaFM n5MD (32k)", StringComparison.Ordinal);

        var updated = await StartAsync($$"""{"version": 1, "stations": [{{renamed}}]}""");

        var stations = await updated.GetStationsAsync();
        var station = stations.Single();
        Assert.Equal("Glitch", station.DisplayName);
        updated.ResetName(station);
        Assert.Equal("SomaFM n5MD (32k)", station.DisplayName);
    }

    [Fact]
    public async Task RenamedStationGainsAnId()
    {
        _folder.Put("library.json", """
            {"version": 1, "stations": [{"name": "Night Owl", "streams": ["https://c.example/live"], "userName": "Owl"}],
             "favorites": {"stations": []}, "groups": []}
            """);

        var library = await StartAsync();

        var (_, _, c) = await StationsAsync(library);
        Assert.Equal("Owl", c.DisplayName);
        Assert.Equal(new Guid(IdC), c.Id);
    }

    [Fact]
    public async Task MergedStoredEntriesKeepTheFirstOverride()
    {
        _folder.Put("library.json", $$"""
            {"version": 1, "stations": [
                {"name": "Owl one", "streams": ["https://c.example/live"], "userName": "First"},
                {"id": "{{IdC}}", "name": "Owl two", "streams": ["https://elsewhere.example/owl"], "userName": "Second"}],
             "favorites": {"stations": [0, 1]}, "groups": []}
            """);

        var library = await StartAsync();

        var (_, _, c) = await StationsAsync(library);
        Assert.Equal("First", c.DisplayName);
        Assert.Equal([c], library.Groups.Single().Stations);
    }

    // A station's own equalizer setting

    [Fact]
    public async Task EqualizerKeptForAStationWithoutAnId()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);

        library.SetEqualizer(a, Jazz);

        var restarted = await StartAsync();
        var (a2, _, _) = await StationsAsync(restarted);
        Assert.Null(a2.Id);
        Assert.Equal(Jazz, a2.Equalizer);
    }

    [Fact]
    public async Task EqualizerKeptWhenTheStationGainsAnId()
    {
        _folder.Put("library.json", """
            {"version": 1, "stations": [{"name": "Night Owl", "streams": ["https://c.example/live"], "equalizer": [3, 2, 1, 2, -1, -1, 0, 1, 2, 3]}],
             "favorites": {"stations": []}, "groups": []}
            """);

        var library = await StartAsync();

        var (_, _, c) = await StationsAsync(library);
        Assert.Equal(new Guid(IdC), c.Id);
        Assert.Equal(Jazz, c.Equalizer);
    }

    // Its equalizer setting doesn't make it edited: the Edited tag is for a name or a logo.
    [Fact]
    public async Task StationWithOnlyItsEqualizerHasAnEntryUntilItGoes()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);

        library.SetEqualizer(a, Jazz);

        Assert.Contains("SomaFM Groove Salad Classic", _folder.Text("library.json"), StringComparison.Ordinal);
        Assert.False(a.IsEdited);
        library.SetEqualizer(a, null);
        Assert.DoesNotContain("SomaFM Groove Salad Classic", _folder.Text("library.json"), StringComparison.Ordinal);
        var restarted = await StartAsync();
        var (a2, _, _) = await StationsAsync(restarted);
        Assert.Null(a2.Equalizer);
    }

    [Theory]
    [InlineData("[1, 2, 3]")]
    [InlineData("\"Jazz\"")]
    [InlineData("null")]
    public async Task DamagedEqualizerTakesNoSettingOfItsOwn(string value)
    {
        _folder.Put("library.json", $$"""
            {"version": 1, "stations": [{"name": "Night Owl", "streams": ["https://c.example/live"], "userName": "Owl", "equalizer": {{value}}}],
             "favorites": {"stations": []}, "groups": []}
            """);

        var library = await StartAsync();

        var (_, _, c) = await StationsAsync(library);
        Assert.Null(c.Equalizer);
        Assert.Equal("Owl", c.DisplayName);
    }

    // Only a group, a name or a logo keeps a removed list's station in Browse.
    [Fact]
    public async Task EqualizerAloneDoesntKeepARemovedListsStation()
    {
        var library = await StartAsync();
        var kitchen = await AddListAsync(library, "kitchen.json", K1);
        var k1 = library.StationsOf(kitchen.Entry!).Single();
        library.SetEqualizer(k1, Jazz);

        var kept = library.RemoveList(kitchen.Entry!);

        Assert.Equal(0, kept);
        Assert.DoesNotContain("Kitchen One", await ShownAsync(library));
        Assert.Equal(Jazz, k1.Equalizer);
    }

    [Fact]
    public async Task EqualizerThatCantBeSaved()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        library.SetEqualizer(a, Jazz);
        _folder.FailNextWrite = true;

        Assert.Throws<SaveFailedException>(() => library.SetEqualizer(a, null));

        Assert.Equal(Jazz, a.Equalizer);
    }

    // Recent stations

    [Fact]
    public async Task TwoRecentStations()
    {
        var library = await StartAsync();
        var (a, b) = await TwoStationsAsync(library);

        library.AddRecent(a);
        library.AddRecent(b);

        Assert.Equal([b, a], library.Recent);
    }

    [Fact]
    public async Task RecentStationPlayedAgain()
    {
        var library = await StartAsync();
        var (a, b) = await TwoStationsAsync(library);
        library.AddRecent(a);
        library.AddRecent(b);

        library.AddRecent(a);

        Assert.Equal([a, b], library.Recent);
    }

    [Fact]
    public async Task LatestStationPlayedAgainSavesNothing()
    {
        var library = await StartAsync();
        var (a, _) = await TwoStationsAsync(library);
        library.AddRecent(a);
        var writes = _folder.Writes;

        library.AddRecent(a);

        Assert.Equal(writes, _folder.Writes);
    }

    [Fact]
    public async Task OneRecentStationTooMany()
    {
        var library = await StartAsync(ManyStations(21));
        var stations = await library.GetStationsAsync();

        foreach (var station in stations)
            library.AddRecent(station);

        Assert.Equal(stations[1..].Reverse(), library.Recent);
    }

    [Fact]
    public async Task RecentStationsAfterARestart()
    {
        var library = await StartAsync();
        var (a, b) = await TwoStationsAsync(library);
        library.AddRecent(b);
        library.AddRecent(a);

        var restarted = await StartAsync();

        var (a2, b2) = await TwoStationsAsync(restarted);
        Assert.Equal([a2, b2], restarted.Recent);
    }

    [Fact]
    public async Task RecentStationsListRemoved()
    {
        var library = await StartAsync();
        var kitchen = (await AddListAsync(library, "kitchen.json", K1)).Entry!;
        library.AddRecent(library.StationsOf(kitchen).Single());
        library.RemoveList(kitchen);

        var restarted = await StartAsync();

        var recent = Assert.Single(restarted.Recent);
        Assert.Equal("Kitchen One", recent.Name);
        Assert.Equal(new Uri("https://k1.example/live"), recent.PrimaryStream);
        Assert.Contains(recent, await restarted.GetStationsAsync());
    }

    [Fact]
    public async Task RecentStationOfARemovedListIsNotShown()
    {
        var library = await StartAsync();
        var kitchen = (await AddListAsync(library, "kitchen.json", K1)).Entry!;
        var k1 = library.StationsOf(kitchen).Single();
        library.AddRecent(k1);

        var kept = library.RemoveList(kitchen);

        Assert.Equal(0, kept);
        Assert.DoesNotContain("Kitchen One", await ShownAsync(library));
        Assert.Equal([k1], library.Recent);
        var restarted = await StartAsync();
        Assert.DoesNotContain("Kitchen One", await ShownAsync(restarted));
        Assert.Single(restarted.Recent);
    }

    [Fact]
    public async Task RenamedRecentStationKeepsItsListsName()
    {
        var library = await StartAsync();
        var kitchen = (await AddListAsync(library, "kitchen.json", K1)).Entry!;
        var k1 = library.StationsOf(kitchen).Single();
        library.Edit(k1, "Glitch", null, null);
        library.AddRecent(k1);
        library.RemoveList(kitchen);

        var restarted = await StartAsync();

        var recent = Assert.Single(restarted.Recent);
        Assert.Equal("Glitch", recent.DisplayName);
        restarted.ResetName(recent);
        Assert.Equal("Kitchen One", recent.DisplayName);
    }

    // A station that plays without being in any list, as a hand check's does.
    [Fact]
    public async Task RecentStationTheAppDidntKnow()
    {
        var library = await StartAsync();
        var unknown = Read($$"""{"version": 1, "stations": [{{StationD}}]}""").Single();

        library.AddRecent(unknown);

        Assert.Contains(unknown, await library.GetStationsAsync());
        var restarted = await StartAsync();
        Assert.Equal(["Lounge Radio"], restarted.Recent.Select(station => station.Name));
    }

    // Browse looks each station's index up by the station, so none can be there twice.
    [Theory]
    [InlineData("star")]
    [InlineData("new group")]
    [InlineData("play")]
    public async Task StationThatSharesItsStreamWithTwoOthersStaysKnownOnce(string use)
    {
        var library = await StartAsync(SameStream);
        var stations = await library.GetStationsAsync();
        var mine = stations[2];

        switch (use)
        {
            case "star":
                library.Add(library.Groups.First(), mine);
                break;
            case "new group":
                library.CreateGroup("Night drive", mine);
                break;
            case "play":
                library.AddRecent(mine);
                break;
        }

        Assert.Equal(stations, await library.GetStationsAsync());
    }

    [Fact]
    public async Task StationPlayedAtEachOfFourStarts()
    {
        for (var start = 1; start <= 4; start++)
        {
            var library = await StartAsync(SameStream);
            var stations = await library.GetStationsAsync();

            library.AddRecent(stations[2]);

            Assert.Equal([stations[2]], library.Recent);
        }
    }

    // As saved by a version before this one.
    [Fact]
    public async Task DataWithoutRecentStations()
    {
        _folder.Put("library.json", $$"""{"version": 1, "stations": [{{StationA}}], "favorites": {"stations": [0]}, "groups": []}""");

        var library = await StartAsync();

        Assert.Empty(library.Recent);
        Assert.Single(library.Groups.Single().Stations);
    }

    [Theory]
    [InlineData("[7, 1, -1, 0, 1, \"0\"]", new[] { "SomaFM n5MD", "SomaFM Groove Salad Classic" })]
    [InlineData("{}", new string[0])]
    public async Task RecentIndexesThatAreNoStation(string recent, string[] expected)
    {
        _folder.Put("library.json", $$"""
            {"version": 1, "stations": [{{StationA}}, {{StationB}}], "favorites": {"stations": []}, "groups": [], "recent": {{recent}}}
            """);

        var library = await StartAsync();

        Assert.Equal(expected, library.Recent.Select(station => station.Name));
    }

    [Fact]
    public async Task ClearedRecentStations()
    {
        var library = await StartAsync();
        var (a, _) = await TwoStationsAsync(library);
        library.AddRecent(a);

        library.ClearRecent();

        Assert.Empty(library.Recent);
        var restarted = await StartAsync();
        Assert.Empty(restarted.Recent);
    }

    // Stations the user adds by their address

    [Fact]
    public async Task OwnStationAfterARestart()
    {
        var library = await StartAsync();

        var (station, wasThere) = library.AddStation(Kitchen, " Kitchen Radio ");

        Assert.False(wasThere);
        Assert.Equal("Kitchen Radio", station.Name);
        Assert.Equal(Kitchen, station.PrimaryStream);
        Assert.Null(station.UserName);
        Assert.Same(station, (await library.GetStationsAsync())[^1]);
        var restarted = await StartAsync();
        Assert.Equal(StarterAnd("Kitchen Radio"), await ShownAsync(restarted));
        var again = (await restarted.GetStationsAsync())[^1];
        Assert.True(restarted.IsAdded(again));
        Assert.False(restarted.IsListed(again));
    }

    [Fact]
    public async Task OwnStationsKeepTheirOrderAfterARestart()
    {
        var library = await StartAsync();
        library.AddStation(Kitchen, "Kitchen Radio");
        var (club, _) = library.AddStation(new Uri("https://club1.example/live"), "Club");
        library.Add(library.Groups.First(), club);
        Assert.Equal(StarterAnd("Kitchen Radio", "Club"), await ShownAsync(library));

        var restarted = await StartAsync();

        Assert.Equal(StarterAnd("Kitchen Radio", "Club"), await ShownAsync(restarted));
    }

    // "Where the user's own stations are" holds this rule.
    [Fact]
    public async Task OwnStationsComeBeforeThoseShownOnlyForTheUsersData()
    {
        var library = await StartAsync();
        var list = await AddListAsync(library, "kitchen.json", K1);
        library.Add(library.Groups.First(), library.StationsOf(list.Entry!)[0]);
        library.RemoveList(list.Entry!);

        library.AddStation(Kitchen, "Kitchen Radio");

        Assert.Equal(StarterAnd("Kitchen Radio", "Kitchen One"), await ShownAsync(library));
    }

    [Fact]
    public async Task AddressOfAStationInTheCatalog()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var writes = _folder.Writes;

        var (station, wasThere) = library.AddStation(new Uri("http://a.example/live/"), "Mine");

        Assert.True(wasThere);
        Assert.Same(a, station);
        Assert.Equal("SomaFM Groove Salad Classic", station.DisplayName);
        Assert.False(library.IsAdded(a));
        Assert.Equal(writes, _folder.Writes);
        Assert.Equal(Starter, await ShownAsync(library));
    }

    [Fact]
    public async Task AddressOfTwoStations()
    {
        var library = await StartAsync($$"""{"version": 1, "stations": [{{One}}, {{Two}}]}""");

        var (station, wasThere) = library.AddStation(new Uri("https://same.example/live"), "Third");

        Assert.True(wasThere);
        Assert.Equal("One", station.Name);
        Assert.Equal(["One", "Two"], await ShownAsync(library));
    }

    // The one whose primary stream it is comes first, wherever it is in Browse.
    [Fact]
    public async Task AddressThatIsOneStationsAlternateAndAnothersPrimary()
    {
        const string alternate = $$"""{"id": "{{IdC}}", "name": "Alternate", "streams": ["https://x.example/live", "https://same.example/live"]}""";
        var library = await StartAsync($$"""{"version": 1, "stations": [{{alternate}}, {{One}}]}""");

        var (station, _) = library.AddStation(new Uri("https://same.example/live"), "Third");

        Assert.Equal("One", station.Name);
    }

    [Fact]
    public async Task AddressOfAStationOfARemovedListInFavorites()
    {
        var library = await StartAsync();
        var list = await AddListAsync(library, "kitchen.json", K1);
        var a = library.StationsOf(list.Entry!)[0];
        var favorites = library.Groups.First();
        library.Add(favorites, a);
        library.RemoveList(list.Entry!);

        var (station, wasThere) = library.AddStation(a.PrimaryStream, "Mine");
        library.Remove(favorites, a);

        Assert.True(wasThere);
        Assert.Same(a, station);
        Assert.Equal("Kitchen One", a.DisplayName);
        Assert.Equal(StarterAnd("Kitchen One"), await ShownAsync(library));
        var restarted = await StartAsync();
        Assert.Equal(StarterAnd("Kitchen One"), await ShownAsync(restarted));
    }

    [Fact]
    public async Task AddressOfARecentStationOfARemovedList()
    {
        var library = await StartAsync();
        var list = await AddListAsync(library, "kitchen.json", K1);
        var radioOne = library.StationsOf(list.Entry!)[0];
        library.AddRecent(radioOne);
        library.RemoveList(list.Entry!);

        var (station, wasThere) = library.AddStation(radioOne.PrimaryStream, "Kitchen");

        Assert.False(wasThere);
        Assert.Same(radioOne, station);
        Assert.Equal("Kitchen", station.DisplayName);
        Assert.Equal("Kitchen One", station.Name);
        Assert.Equal([station], library.Recent);
        var shown = await library.GetShownAsync();
        Assert.Same(station, shown[^1]);
    }

    // The player goes on with the same station.
    [Fact]
    public async Task AddressOfTheSelectedStationOfARemovedList()
    {
        var library = await StartAsync();
        var list = await AddListAsync(library, "kitchen.json", K1);
        var selected = library.StationsOf(list.Entry!)[0];
        library.RemoveList(list.Entry!);

        library.AddStation(selected.PrimaryStream, "Kitchen");
        library.Add(library.Groups.First(), selected);

        Assert.Equal("Kitchen", selected.DisplayName);
        var restarted = await StartAsync();
        Assert.Equal("Kitchen", Assert.Single(restarted.Groups.First().Stations).DisplayName);
    }

    [Fact]
    public async Task AddressOfARecentStationThatLeftTheCatalog()
    {
        var before = await StartAsync($$"""{"version": 1, "stations": [{{StationA}}, {{StationD}}]}""");
        var (_, d) = await TwoStationsAsync(before);
        before.AddRecent(d);
        var library = await StartAsync($$"""{"version": 1, "stations": [{{StationA}}]}""");

        var (station, wasThere) = library.AddStation(new Uri("https://d.example/live"), "Kitchen");

        Assert.False(wasThere);
        Assert.Equal("Lounge Radio", station.Name);
        Assert.Equal([station], library.Recent);
        Assert.Equal(2, (await library.GetStationsAsync()).Length);
    }

    // Browse lists one with the address, and a removed list's has it as its primary stream.
    [Fact]
    public async Task ShownStationsAlternateComesBeforeAGoneStationsPrimary()
    {
        const string alternate = $$"""{"id": "{{IdA}}", "name": "Alternate", "streams": ["https://x.example/live", "https://same.example/live"]}""";
        var library = await StartAsync($$"""{"version": 1, "stations": [{{alternate}}]}""");
        var list = await AddListAsync(library, "two.json", Two);
        library.RemoveList(list.Entry!);

        var (station, wasThere) = library.AddStation(new Uri("https://same.example/live"), "Third");

        Assert.True(wasThere);
        Assert.Equal("Alternate", station.Name);
    }

    [Fact]
    public async Task OwnStationLaterInTheCatalogToo()
    {
        var before = await StartAsync();
        var (own, _) = before.AddStation(new Uri("https://d.example/live"), "Mine");
        before.Add(before.Groups.First(), own);

        var library = await StartAsync($$"""{"version": 1, "stations": [{{StationD}}, {{StationA}}]}""");

        Assert.Equal(["Lounge Radio", "SomaFM Groove Salad Classic"], await ShownAsync(library));
        var station = Assert.Single(library.Groups.First().Stations);
        Assert.Equal("Lounge Radio", station.DisplayName);
        Assert.True(library.IsAdded(station));
        Assert.True(library.IsListed(station));
    }

    [Fact]
    public async Task ListRemovedWithAStationTheUserAlsoAddedByItsAddress()
    {
        var library = await StartAsync();
        var (own, _) = library.AddStation(new Uri("https://k1.example/live"), "Mine");
        var list = await AddListAsync(library, "kitchen.json", K1, K2);

        var kept = library.RemoveList(list.Entry!);

        Assert.Equal(1, kept);
        Assert.Equal(StarterAnd("Mine"), await ShownAsync(library));
        Assert.True(library.IsAdded(own));
    }

    [Fact]
    public async Task AddThatCantBeSaved()
    {
        var library = await StartAsync();
        var known = await library.GetStationsAsync();
        _folder.FailNextWrite = true;

        Assert.Throws<SaveFailedException>(() => library.AddStation(Kitchen, "Kitchen Radio"));

        Assert.Equal(known, await library.GetStationsAsync());
        Assert.Equal(Starter, await ShownAsync(library));
        var (station, wasThere) = library.AddStation(Kitchen, "Kitchen");
        Assert.False(wasThere);
        Assert.Null(station.UserName);
        Assert.Equal(StarterAnd("Kitchen"), await ShownAsync(library));
    }

    [Fact]
    public async Task AddOfAGoneStationThatCantBeSaved()
    {
        var library = await StartAsync();
        var list = await AddListAsync(library, "kitchen.json", K1);
        var gone = library.StationsOf(list.Entry!)[0];
        library.RemoveList(list.Entry!);
        _folder.FailNextWrite = true;

        Assert.Throws<SaveFailedException>(() => library.AddStation(gone.PrimaryStream, "Kitchen"));

        Assert.Null(gone.UserName);
        Assert.False(library.IsAdded(gone));
        Assert.Equal(Starter, await ShownAsync(library));
    }

    // As saved by a version before this one.
    [Theory]
    [InlineData("")]
    [InlineData(""", "added": {}""")]
    [InlineData(""", "added": [9, "0"]""")]
    public async Task DataWithoutOwnStations(string added)
    {
        _folder.Put("library.json", $$"""{"version": 1, "stations": [{{StationD}}], "favorites": {"stations": [0]}, "groups": []{{added}}}""");

        var library = await StartAsync();

        var station = Assert.Single(library.Groups.Single().Stations);
        Assert.False(library.IsAdded(station));
    }

    // The shell and Browse read their stations again on the first, and draw them on the second.
    [Fact]
    public async Task AddingAndDeletingRaiseListsChangedThenChanged()
    {
        var library = await StartAsync();
        var raised = new List<(string Event, int Shown)>();
        void Note(string name) => raised.Add((name, library.GetShownAsync().Result.Length));
        library.ListsChanged += () => Note("lists");
        library.Changed += () => Note("changed");

        var (station, _) = library.AddStation(Kitchen, "Kitchen Radio");
        Assert.Equal([("lists", 4), ("changed", 4)], raised);
        raised.Clear();
        library.DeleteStation(station);

        Assert.Equal([("lists", 3), ("changed", 3)], raised);
    }

    // The ID a list gives a stored station

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MovedWithinTheCatalog(bool isOwn)
    {
        var before = await StartAsync(isOwn ? ThreeStations : ManyStations(1));
        var station = isOwn ? before.AddStation(new Uri("https://s1.example/live"), "Mine").Station : (await before.GetStationsAsync())[0];
        before.Add(before.Groups.First(), station);
        await StartAsync($$"""{"version": 1, "stations": [{"id": "{{IdNight}}", "name": "Moved", "streams": ["https://s1.example/live"]}]}""");

        var library = await StartAsync($$"""{"version": 1, "stations": [{"id": "{{IdNight}}", "name": "Moved", "streams": ["https://elsewhere.example/live"]}]}""");

        Assert.Equal(["Moved"], await ShownAsync(library));
        Assert.Equal("Moved", Assert.Single(library.Groups.First().Stations).Name);
    }

    [Fact]
    public async Task IdFromAListAddedInTheSameRun()
    {
        var library = await StartAsync();
        library.AddStation(new Uri("https://k1.example/live"), "Mine");

        await AddListAsync(library, "kitchen.json", $$"""{"id": "{{IdNight}}", "name": "Kitchen One", "streams": ["https://k1.example/live"]}""");

        Assert.Contains(IdNight, _folder.Text("library.json"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task IdFromAFirstCatalog()
    {
        var library = await StartAsync();
        library.AddStation(new Uri("https://k1.example/live"), "Mine");

        library.TakeInCatalog(Read($$"""{"version": 1, "stations": [{"id": "{{IdNight}}", "name": "Kitchen One", "streams": ["https://k1.example/live"]}]}"""));

        Assert.Contains(IdNight, _folder.Text("library.json"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task LoadThatGivesNoIdWritesNothing()
    {
        var before = await StartAsync();
        var (a, _, c) = await StationsAsync(before);
        before.Add(before.Groups.First(), a);
        before.Add(before.Groups.First(), c);
        before.AddStation(Kitchen, "Kitchen Radio");
        var writes = _folder.Writes;

        await StartAsync();

        Assert.Equal(writes, _folder.Writes);
    }

    [Fact]
    public async Task IdThatCantBeWrittenIsWrittenAtTheNextStart()
    {
        const string withId = $$"""{"version": 1, "stations": [{"id": "{{IdNight}}", "name": "Kitchen One", "streams": ["https://k1.example/live"]}]}""";
        var before = await StartAsync();
        before.AddStation(new Uri("https://k1.example/live"), "Mine");
        _folder.FailNextWrite = true;
        await StartAsync(withId);
        Assert.DoesNotContain(IdNight, _folder.Text("library.json"), StringComparison.Ordinal);

        await StartAsync(withId);

        Assert.Contains(IdNight, _folder.Text("library.json"), StringComparison.Ordinal);
    }

    // Deleting an own station

    [Fact]
    public async Task DeleteAnOwnStation()
    {
        var library = await StartAsync();
        var (station, _) = library.AddStation(Kitchen, "Kitchen Radio");
        var night = library.CreateGroup("Night drive", station)!;
        library.Add(library.Groups.First(), station);
        library.Edit(station, "Glitch", null, PictureBytes);
        library.SetEqualizer(station, Jazz);
        var writes = _folder.Writes;

        Assert.True(library.DeleteStation(station));

        Assert.Equal(writes + 1, _folder.Writes);
        Assert.Equal(Starter, await ShownAsync(library));
        Assert.Empty(library.Groups.First().Stations);
        Assert.Empty(night.Stations);
        Assert.True(library.IsDeleted(station));
        Assert.Empty(_folder.List("logos"));
        Assert.DoesNotContain("kitchen.example", _folder.Text("library.json"), StringComparison.Ordinal);
        Assert.Same(station, (await library.GetStationsAsync())[^1]);
        Assert.Equal(Starter, await ShownAsync(await StartAsync()));
    }

    [Fact]
    public async Task DeleteTheStationThatPlayedLast()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        var (station, _) = library.AddStation(Kitchen, "Kitchen Radio");
        library.AddRecent(a);
        library.AddRecent(station);

        library.DeleteStation(station);

        Assert.Equal([a], library.Recent);
        var restarted = await StartAsync();
        Assert.Equal("SomaFM Groove Salad Classic", Assert.Single(restarted.Recent).Name);
    }

    [Fact]
    public async Task DeletedStationTwice()
    {
        var library = await StartAsync();
        var (station, _) = library.AddStation(Kitchen, "Kitchen Radio");
        library.DeleteStation(station);
        var writes = _folder.Writes;

        Assert.False(library.DeleteStation(station));

        Assert.Equal(writes, _folder.Writes);
    }

    // A press on the star that comes in as the station is deleted. Listed twice, it would break Browse.
    [Fact]
    public async Task DeletedStationIsntAddedToAGroup()
    {
        var library = await StartAsync();
        var (station, _) = library.AddStation(Kitchen, "Kitchen Radio");
        library.DeleteStation(station);
        var writes = _folder.Writes;

        library.Add(library.Groups.First(), station);

        Assert.Empty(library.Groups.First().Stations);
        Assert.Equal(4, (await library.GetStationsAsync()).Length);
        Assert.Equal(writes, _folder.Writes);
    }

    // A press on its page as a list with the station comes in.
    [Fact]
    public async Task StationAListHasIsntDeleted()
    {
        var library = await StartAsync();
        var (station, _) = library.AddStation(new Uri("https://k1.example/live"), "Mine");
        await AddListAsync(library, "kitchen.json", K1);

        Assert.False(library.DeleteStation(station));

        Assert.True(library.IsAdded(station));
        Assert.False(library.IsDeleted(station));
    }

    [Fact]
    public async Task AddedAgainAfterADelete()
    {
        var library = await StartAsync();
        var (wrong, _) = library.AddStation(new Uri("http://kitchen.example/live"), "Kichen");
        library.DeleteStation(wrong);

        var (station, wasThere) = library.AddStation(Kitchen, "Kitchen");

        Assert.False(wasThere);
        Assert.NotSame(wrong, station);
        Assert.Equal("Kitchen", station.Name);
        Assert.Null(station.UserName);
        Assert.Equal(Kitchen, station.PrimaryStream);
        Assert.False(library.IsDeleted(station));
        Assert.True(library.IsDeleted(wrong));
        Assert.Equal(StarterAnd("Kitchen"), await ShownAsync(library));
        Assert.Equal(StarterAnd("Kitchen"), await ShownAsync(await StartAsync()));
    }

    [Fact]
    public async Task ListWithADeletedStationAddsANewOne()
    {
        var library = await StartAsync();
        var (own, _) = library.AddStation(new Uri("https://k1.example/live"), "Mine");
        library.DeleteStation(own);

        var list = await AddListAsync(library, "kitchen.json", K1);

        Assert.Equal(1, list.New);
        Assert.NotSame(own, Assert.Single(library.StationsOf(list.Entry!)));
        Assert.Equal(StarterAnd("Kitchen One"), await ShownAsync(library));
    }

    [Fact]
    public async Task DeleteThatCantBeSaved()
    {
        var library = await StartAsync();
        var (a, b, _) = await StationsAsync(library);
        library.AddStation(new Uri("https://club1.example/live"), "Club");
        var (station, _) = library.AddStation(Kitchen, "Kitchen Radio");
        library.AddStation(new Uri("https://k2.example/live"), "Kitchen Two");
        var night = library.CreateGroup("Night drive", a, station, b)!;
        library.AddRecent(a);
        library.AddRecent(station);
        library.AddRecent(b);
        library.Edit(station, "Glitch", null, PictureBytes);
        library.SetEqualizer(station, Jazz);
        var shown = await library.GetShownAsync();
        var changes = 0;
        library.Changed += () => changes++;
        _folder.FailNextWrite = true;

        Assert.Throws<SaveFailedException>(() => library.DeleteStation(station));

        Assert.Equal(0, changes);
        Assert.Equal(shown, await library.GetShownAsync());
        Assert.Equal([a, station, b], night.Stations);
        Assert.Equal([b, station, a], library.Recent);
        Assert.Equal("Glitch", station.DisplayName);
        Assert.NotNull(library.ReadPicture(station.UserPicture!));
        Assert.Equal(Jazz, station.Equalizer);
        Assert.False(library.IsDeleted(station));
    }

    private static float[] Jazz => Preset.BuiltIn[6].Bands;

    private static string[] StarterAnd(params string[] names) => [.. Starter, .. names];

    private static string ManyStations(int count)
    {
        var entries = Enumerable
            .Range(1, count)
            .Select(number => $$"""{"name": "Station {{number}}", "streams": ["https://s{{number}}.example/live"]}""");
        return $$"""{"version": 1, "stations": [{{string.Join(", ", entries)}}]}""";
    }

    private async Task<UserLibrary> StartAsync(string list = ThreeStations)
    {
        var file = new ListFile(list);
        var stations = new StationLibrary(file, _folder);
        _sources = new ListSources(new HttpClient(_http), _folder, _time);
        var library = new UserLibrary(stations, _sources, _folder, _time);
        await library.GetStationsAsync();
        return library;
    }

    // Prepares a file of that name, as the Station lists page does, and adds it to this start's library.
    private async Task<ListAdded> AddListAsync(UserLibrary library, string name, params string[] entries)
    {
        var preparation = await PrepareAsync(name, entries);
        return library.AddList(preparation.List!);
    }

    private Task<ListPreparation> PrepareAsync(string name, params string[] entries)
    {
        var json = $$"""{"version": 1, "stations": [{{string.Join(", ", entries)}}]}""";
        var bytes = Encoding.UTF8.GetBytes(json);
        return _sources!.PrepareFileAsync(name, new MemoryStream(bytes));
    }

    private static async Task<string[]> ShownAsync(UserLibrary library)
    {
        var shown = await library.GetShownAsync();
        return shown.Select(station => station.Name).ToArray();
    }

    // The three stations of the starter list, in its order.
    private static async Task<(Station A, Station B, Station C)> StationsAsync(UserLibrary library)
    {
        var stations = await library.GetStationsAsync();
        return (stations[0], stations[1], stations[2]);
    }

    private static async Task<(Station A, Station B)> TwoStationsAsync(UserLibrary library)
    {
        var stations = await library.GetStationsAsync();
        return (stations[0], stations[1]);
    }

    private void StoreCatalog(string json) => _folder.Files["catalog.json.gz"] = Gzip.Pack(json);

    private static Station[] Read(string json)
    {
        var bytes = Encoding.UTF8.GetBytes(json);
        StationListReader.TryRead(new MemoryStream(bytes), out var stations);
        return stations;
    }
}
