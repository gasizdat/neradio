using System.Text;
using Microsoft.Extensions.Time.Testing;
using Neradio.Core.Stations;

namespace Neradio.Core.Tests.Stations;

public sealed class UserLibraryTests
{
    private const string IdC = "5f0c2b7e-3d4a-4c1b-9e8f-0a1b2c3d4e5f";

    private const string StationA = """{"name": "SomaFM Groove Salad Classic", "streams": ["https://a.example/live"], "logo": "https://a.example/logo.png", "genres": ["ambient"]}""";
    private const string StationB = """{"name": "SomaFM n5MD", "streams": ["https://b.example/live"], "genres": ["jazz"]}""";
    private const string StationC = $$"""{"id": "{{IdC}}", "name": "Night Owl", "streams": ["https://c.example/live"], "country": "US"}""";
    private const string ThreeStations = $$"""{"version": 1, "stations": [{{StationA}}, {{StationB}}, {{StationC}}]}""";

    private static readonly byte[] PictureBytes = [1, 2, 3, 4];

    private readonly MemoryFolder _folder = new();

    // Storage

    [Fact]
    public async Task WrittenThenReadGivesTheSameLibrary()
    {
        var library = await StartAsync();
        var (a, b, c) = await StationsAsync(library);
        var favorites = library.Groups.First();
        var night = library.CreateGroup("Night drive")!;
        var sunday = library.CreateGroup("Sunday mornings")!;
        library.Rename(favorites, "Best");
        library.SetPicture(night, PictureBytes, "png");
        library.Add(night, c);
        library.Add(night, a);
        library.Add(favorites, b);
        library.Add(sunday, a);
        library.Rename(a, "Morning ambient");
        library.SetPicture(b, PictureBytes, "jpg");
        library.ShowInitials(c);
        // In the station list's form, which StationId.Parse takes.
        Assert.Contains($"\"id\": \"{IdC}\"", _folder.Text("library.json"), StringComparison.Ordinal);

        var restarted = await StartAsync();

        var (a2, b2, c2) = await StationsAsync(restarted);
        Assert.Equal(["Best", "Night drive", "Sunday mornings"], restarted.Groups.Select(group => group.Name));
        Assert.Equal([b2], restarted.Groups.ElementAt(0).Stations);
        Assert.Equal([c2, a2], restarted.Groups.ElementAt(1).Stations);
        Assert.Equal([a2], restarted.Groups.ElementAt(2).Stations);
        Assert.Equal(night.Picture, restarted.Groups.ElementAt(1).Picture);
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
        library.Rename(favorites, "Best");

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
    public async Task GroupNameOfSpacesOnly()
    {
        var library = await StartAsync();

        var group = library.CreateGroup("   ");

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

        library.Rename(favorites, "Best");
        library.Delete(favorites);

        Assert.Equal("Best", library.Groups.Single().Name);
    }

    [Fact]
    public async Task EmptyGroupName()
    {
        var library = await StartAsync();
        var night = library.CreateGroup("Night drive")!;

        library.Rename(night, " ");

        Assert.Equal("Night drive", night.Name);
    }

    [Fact]
    public async Task PictureForAGroup()
    {
        var library = await StartAsync();
        var night = library.CreateGroup("Night drive")!;

        library.SetPicture(night, PictureBytes, "png");

        Assert.Equal(PictureBytes, library.ReadPicture(night.Picture!));
    }

    [Fact]
    public async Task PictureTakenAway()
    {
        var library = await StartAsync();
        var night = library.CreateGroup("Night drive")!;
        library.SetPicture(night, PictureBytes, "png");

        library.RemovePicture(night);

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
        library.Rename(a, "Morning ambient");
        library.Add(night, a);
        library.Add(favorites, a);

        library.Delete(night);

        var restarted = await StartAsync();
        var (a2, _, _) = await StationsAsync(restarted);
        Assert.Equal(["Favorites"], restarted.Groups.Select(group => group.Name));
        Assert.Equal([a2], restarted.Groups.Single().Stations);
        Assert.Equal("Morning ambient", a2.DisplayName);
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

    // Pictures

    [Fact]
    public async Task GroupPictureReplaced()
    {
        var library = await StartAsync();
        var night = library.CreateGroup("Night drive")!;
        library.SetPicture(night, PictureBytes, "png");
        var first = night.Picture;

        library.SetPicture(night, [5, 6], "png");

        Assert.Equal([night.Picture!], _folder.List("logos"));
        Assert.NotEqual(first, night.Picture);
    }

    [Fact]
    public async Task DeletedGroupsPicture()
    {
        var library = await StartAsync();
        var night = library.CreateGroup("Night drive")!;
        library.SetPicture(night, PictureBytes, "png");

        library.Delete(night);

        Assert.Empty(_folder.List("logos"));
    }

    [Fact]
    public async Task UnnamedPictureRemovedAtStart()
    {
        var library = await StartAsync();
        var night = library.CreateGroup("Night drive")!;
        library.SetPicture(night, PictureBytes, "png");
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

        library.SetPicture(a, PictureBytes, "png");

        Assert.True(pictureWhenChanged);
    }

    // Station overrides

    [Fact]
    public async Task RenameAStation()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);

        library.Rename(a, " Morning ambient ");

        Assert.Equal("Morning ambient", a.DisplayName);
        Assert.Equal("SomaFM Groove Salad Classic", a.Name);
    }

    [Fact]
    public async Task RenamedStationInNoGroup()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);

        library.Rename(a, "Morning ambient");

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
        library.Rename(a, "Morning ambient");

        library.Rename(a, "  ");

        Assert.Null(a.UserName);
        Assert.Equal("SomaFM Groove Salad Classic", a.DisplayName);
    }

    [Fact]
    public async Task PictureForAStation()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);

        library.SetPicture(a, PictureBytes, "png");

        Assert.Equal(PictureBytes, library.ReadPicture(a.UserPicture!));
        Assert.Null(a.DisplayLogo);
    }

    [Fact]
    public async Task OriginalDeleted()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        byte[] original = [1, 2, 3, 4];

        library.SetPicture(a, original, "png");
        Array.Clear(original);

        Assert.Equal(PictureBytes, library.ReadPicture(a.UserPicture!));
    }

    [Fact]
    public async Task InitialsTileInPlaceOfTheListsLogo()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);

        library.ShowInitials(a);

        Assert.Null(a.DisplayLogo);
        Assert.Null(a.UserPicture);
    }

    [Fact]
    public async Task ResetTheNameOnly()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        library.Rename(a, "Morning ambient");
        library.SetPicture(a, PictureBytes, "png");

        library.ResetName(a);

        Assert.Equal("SomaFM Groove Salad Classic", a.DisplayName);
        Assert.NotNull(a.UserPicture);
    }

    [Fact]
    public async Task ResetTheLogo()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        library.ShowInitials(a);

        library.ResetLogo(a);

        Assert.Equal(new Uri("https://a.example/logo.png"), a.DisplayLogo);
    }

    [Fact]
    public async Task StationPictureReplaced()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        library.SetPicture(a, PictureBytes, "png");
        library.SetPicture(a, [5, 6], "png");

        library.ResetLogo(a);

        Assert.Empty(_folder.List("logos"));
    }

    [Fact]
    public async Task ResetStationIsNoLongerKept()
    {
        var library = await StartAsync();
        var (a, _, _) = await StationsAsync(library);
        library.Rename(a, "Morning ambient");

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
        library.Rename(a, "Morning ambient");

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

        Assert.Throws<IOException>(() => library.Add(favorites, b));

        var restarted = await StartAsync();
        var (a2, _, _) = await StationsAsync(restarted);
        Assert.Equal([a2], restarted.Groups.First().Stations);
    }

    // Overrides survive list updates

    [Fact]
    public async Task ListRenamesTheStation()
    {
        var library = await StartAsync();
        var (_, b, _) = await StationsAsync(library);
        library.Rename(b, "Glitch");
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

    private async Task<UserLibrary> StartAsync(string list = ThreeStations)
    {
        var file = new ListFile(list);
        var stations = new StationLibrary(file);
        var library = new UserLibrary(stations, _folder, new FakeTimeProvider());
        await library.GetStationsAsync();
        return library;
    }

    // The three stations of the starter list, in its order.
    private static async Task<(Station A, Station B, Station C)> StationsAsync(UserLibrary library)
    {
        var stations = await library.GetStationsAsync();
        return (stations[0], stations[1], stations[2]);
    }
}
