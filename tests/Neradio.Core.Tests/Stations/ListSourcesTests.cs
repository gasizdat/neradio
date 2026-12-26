using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Time.Testing;
using Neradio.Core.Stations;
using Neradio.Core.Tests.Playback;

namespace Neradio.Core.Tests.Stations;

public sealed class ListSourcesTests
{
    private const string Kitchen = """
        {"version": 1, "stations": [
          {"name": "One", "streams": ["https://a.example/live"]},
          {"name": "Two", "streams": ["https://b.example/live"]},
          {"name": "Three", "streams": ["https://c.example/live"]}]}
        """;

    private static readonly Uri ListUrl = new("https://example.org/stations.json");

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 12, 8, 0, 0, TimeSpan.Zero));
    private readonly MemoryFolder _folder = new();
    private readonly FakeHttp _http;

    public ListSourcesTests()
    {
        _http = new FakeHttp(_time);
    }

    // Adding from a file

    [Fact]
    public async Task PreparedListHoldsItsStationsAndHash()
    {
        var sources = await StartAsync();
        var bytes = Encoding.UTF8.GetBytes(Kitchen);

        var preparation = await sources.PrepareFileAsync("kitchen.json", new MemoryStream(bytes));

        Assert.Equal(ListResult.Added, preparation.Result);
        var list = preparation.List!;
        Assert.Equal("kitchen.json", list.Name);
        Assert.Equal(["One", "Two", "Three"], list.Stations.Select(station => station.Name));
        Assert.Equal(SHA256.HashData(bytes), list.Hash);
        Assert.Equal(bytes, _folder.Files[$"lists/{list.File}"]);
        Assert.False(_folder.Files.ContainsKey("lists.json"));
    }

    [Fact]
    public async Task FileThatCantBeRead()
    {
        var sources = await StartAsync();

        var preparation = await sources.PrepareFileAsync("cloud.json", new FailingStream());

        Assert.Equal(ListResult.NotRead, preparation.Result);
        Assert.Empty(_folder.Files);
    }

    [Fact]
    public async Task ListWithoutStations()
    {
        var sources = await StartAsync();

        var preparation = await PrepareFileAsync(sources, "empty.json", """{"version": 1, "stations": []}""");

        Assert.Equal(ListResult.NoStations, preparation.Result);
        Assert.Empty(_folder.Files);
    }

    [Fact]
    public async Task FileThatIsntAList()
    {
        var sources = await StartAsync();

        var preparation = await PrepareFileAsync(sources, "photo.json", "not json");

        Assert.Equal(ListResult.NotAList, preparation.Result);
        Assert.Empty(_folder.Files);
    }

    [Fact]
    public async Task CopyThatCantBeSavedIsntAdded()
    {
        var sources = await StartAsync();
        _folder.FailNextWrite = true;

        var preparation = await PrepareFileAsync(sources, "kitchen.json", Kitchen);

        Assert.Equal(ListResult.NotSaved, preparation.Result);
        Assert.Empty(_folder.Files);
        Assert.Empty(sources.Entries);
    }

    [Fact]
    public async Task IndexThatCantBeSavedDeletesTheCopy()
    {
        var sources = await StartAsync();
        var list = (await PrepareFileAsync(sources, "kitchen.json", Kitchen)).List!;
        _folder.FailWritesTo = "lists.json";

        Assert.Throws<SaveFailedException>(() => sources.Add(list));

        Assert.Empty(sources.Entries);
        Assert.Empty(_folder.Files);
        Assert.False(sources.IsAlreadyThere(list));
    }

    // The copy the app keeps

    [Fact]
    public async Task OriginalFileDeleted()
    {
        var sources = await StartAsync();
        var list = (await PrepareFileAsync(sources, "kitchen.json", Kitchen)).List!;
        sources.Add(list);

        var restarted = new ListSources(new HttpClient(_http), _folder, _time);
        var read = await restarted.LoadAsync();

        var (entry, stations) = Assert.Single(read);
        Assert.Equal("kitchen.json", entry.Name);
        Assert.Equal(["One", "Two", "Three"], stations.Select(station => station.Name));
    }

    [Fact]
    public async Task OfflineStart()
    {
        _http.Bytes(ListUrl, Encoding.UTF8.GetBytes(Kitchen), "application/json");
        var sources = await StartAsync();
        var list = (await sources.PrepareUrlAsync(ListUrl.AbsoluteUri)).List!;
        sources.Add(list);
        _http.Refuse(ListUrl);
        var requests = _http.Requests.Count;

        var restarted = new ListSources(new HttpClient(_http), _folder, _time);
        var read = await restarted.LoadAsync();

        var (entry, stations) = Assert.Single(read);
        Assert.Equal(ListUrl, entry.Url);
        Assert.Equal(3, stations.Length);
        Assert.Equal(requests, _http.Requests.Count);
    }

    [Fact]
    public async Task CopyWithoutAnEntryIsDeletedAtStart()
    {
        var sources = await StartAsync();
        var list = (await PrepareFileAsync(sources, "kitchen.json", Kitchen)).List!;
        sources.Add(list);
        _folder.Put("lists/left-by-a-crash", Kitchen);

        await StartAsync();

        Assert.Equal([list.File], _folder.List("lists"));
    }

    [Fact]
    public async Task CopyWithoutAnIndexIsDeletedAtStart()
    {
        _folder.Put("lists/left-by-a-crash", Kitchen);

        var sources = await StartAsync();

        Assert.Empty(sources.Entries);
        Assert.Empty(_folder.List("lists"));
    }

    [Fact]
    public async Task DamagedIndexIsSetAsideAndItsCopiesKept()
    {
        var sources = await StartAsync();
        var list = (await PrepareFileAsync(sources, "kitchen.json", Kitchen)).List!;
        sources.Add(list);
        var index = _folder.Text("lists.json");
        _folder.Put("lists.json", "not json");

        var damaged = await StartAsync();

        Assert.Empty(damaged.Entries);
        Assert.False(_folder.Files.ContainsKey("lists.json"));
        var setAside = Assert.Single(_folder.List(""), name => name.StartsWith("lists.", StringComparison.Ordinal));
        Assert.Equal([list.File], _folder.List("lists"));

        // Restoring it by hand brings the list back.
        _folder.Files.Remove(setAside);
        _folder.Put("lists.json", index);
        var restored = await StartAsync();
        Assert.Equal("kitchen.json", Assert.Single(restored.Entries).Name);
    }

    [Fact]
    public async Task CopyThatCantBeReadIsSkippedAndKept()
    {
        var sources = await StartAsync();
        var list = (await PrepareFileAsync(sources, "kitchen.json", Kitchen)).List!;
        sources.Add(list);
        _folder.Put($"lists/{list.File}", "not json");

        var restarted = new ListSources(new HttpClient(_http), _folder, _time);
        var read = await restarted.LoadAsync();

        Assert.Empty(read);
        Assert.Single(restarted.Entries);
        Assert.True(_folder.Files.ContainsKey($"lists/{list.File}"));
    }

    // Lists that add nothing

    [Fact]
    public async Task SameBytesAreAlreadyThere()
    {
        var sources = await StartAsync();
        var first = (await PrepareFileAsync(sources, "kitchen.json", Kitchen)).List!;
        sources.Add(first);

        var again = (await PrepareFileAsync(sources, "copy of kitchen.json", Kitchen)).List!;

        Assert.True(sources.IsAlreadyThere(again));
    }

    [Fact]
    public async Task SameBytesAreAlreadyThereAfterARestart()
    {
        var sources = await StartAsync();
        sources.Add((await PrepareFileAsync(sources, "kitchen.json", Kitchen)).List!);

        var restarted = await StartAsync();
        var again = (await PrepareFileAsync(restarted, "kitchen.json", Kitchen)).List!;

        Assert.True(restarted.IsAlreadyThere(again));
    }

    [Fact]
    public async Task SameAddressIsAlreadyThere()
    {
        _http.Bytes(ListUrl, Encoding.UTF8.GetBytes(Kitchen), "application/json");
        var other = new Uri("http://EXAMPLE.org/stations.json/");
        _http.Bytes(other, Gzip.Pack(Kitchen), "application/gzip");
        var sources = await StartAsync();
        sources.Add((await sources.PrepareUrlAsync(ListUrl.AbsoluteUri)).List!);

        var again = (await sources.PrepareUrlAsync(other.AbsoluteUri)).List!;

        Assert.True(sources.IsAlreadyThere(again));
    }

    [Fact]
    public async Task OtherListIsntAlreadyThere()
    {
        var sources = await StartAsync();
        sources.Add((await PrepareFileAsync(sources, "kitchen.json", Kitchen)).List!);

        var club = (await PrepareFileAsync(sources, "kitchen.json", Kitchen.Replace("One", "Uno"))).List!;

        Assert.False(sources.IsAlreadyThere(club));
    }

    // Removing

    [Fact]
    public async Task RemovedListIsGoneAfterARestart()
    {
        var sources = await StartAsync();
        var list = (await PrepareFileAsync(sources, "kitchen.json", Kitchen)).List!;
        var entry = sources.Add(list);

        sources.Remove(entry);

        Assert.Empty(sources.Entries);
        Assert.Empty(_folder.List("lists"));
        Assert.False(sources.IsAlreadyThere(list));
        var restarted = await StartAsync();
        Assert.Empty(restarted.Entries);
    }

    [Fact]
    public async Task ListRemovedTwice()
    {
        var sources = await StartAsync();
        var list = (await PrepareFileAsync(sources, "kitchen.json", Kitchen)).List!;
        var entry = sources.Add(list);
        var first = sources.Remove(entry);
        var writes = _folder.Writes;

        var second = sources.Remove(entry);

        Assert.True(first);
        Assert.False(second);
        Assert.Equal(writes, _folder.Writes);
    }

    [Fact]
    public async Task RemovalThatCantBeSavedKeepsTheList()
    {
        var sources = await StartAsync();
        var list = (await PrepareFileAsync(sources, "kitchen.json", Kitchen)).List!;
        var entry = sources.Add(list);
        _folder.FailWritesTo = "lists.json";

        Assert.Throws<SaveFailedException>(() => sources.Remove(entry));

        Assert.Equal([entry], sources.Entries);
        Assert.True(_folder.Files.ContainsKey($"lists/{list.File}"));
        Assert.True(sources.IsAlreadyThere(list));
    }

    // Adding from a web address

    [Fact]
    public async Task ListFromAWebAddress()
    {
        _http.Bytes(ListUrl, Gzip.Pack(Kitchen), "application/gzip", etag: "\"v1\"");
        var sources = await StartAsync();

        var preparation = await sources.PrepareUrlAsync(" https://example.org/stations.json ");
        var entry = sources.Add(preparation.List!);

        Assert.Equal(ListResult.Added, preparation.Result);
        Assert.Equal(3, preparation.List!.Stations.Length);
        Assert.Equal("stations.json", entry.Name);
        Assert.Equal(ListUrl, entry.Url);
        Assert.Equal("\"v1\"", entry.ETag);
        Assert.Equal(_time.GetUtcNow(), entry.Checked);
    }

    [Theory]
    [InlineData("example")]
    [InlineData("ftp://example.org/stations.json")]
    [InlineData("")]
    public async Task AddressThatIsntAWebAddress(string text)
    {
        var sources = await StartAsync();

        var preparation = await sources.PrepareUrlAsync(text);

        Assert.Equal(ListResult.NotAWebAddress, preparation.Result);
        Assert.Empty(_http.Requests);
    }

    [Fact]
    public async Task Offline()
    {
        _http.Refuse(ListUrl);
        var sources = await StartAsync();

        var preparation = await sources.PrepareUrlAsync(ListUrl.AbsoluteUri);

        Assert.Equal(ListResult.NotDownloaded, preparation.Result);
        Assert.Empty(_folder.Files);
    }

    [Fact]
    public async Task ErrorAnswerIsNotDownloaded()
    {
        _http.Status(ListUrl, HttpStatusCode.NotFound);
        var sources = await StartAsync();

        var preparation = await sources.PrepareUrlAsync(ListUrl.AbsoluteUri);

        Assert.Equal(ListResult.NotDownloaded, preparation.Result);
    }

    [Fact]
    public async Task TimeoutAddsNothing()
    {
        _http.Hang(ListUrl);
        var sources = await StartAsync();

        var preparing = sources.PrepareUrlAsync(ListUrl.AbsoluteUri);
        _time.Advance(TimeSpan.FromSeconds(59));
        Assert.False(preparing.IsCompleted);
        _time.Advance(TimeSpan.FromSeconds(1));
        var preparation = await preparing;

        Assert.Equal(ListResult.NotDownloaded, preparation.Result);
        Assert.Empty(_folder.Files);
    }

    [Fact]
    public async Task BodyOverTheCapIsTooLarge()
    {
        _http.Stream(ListUrl, "application/json");
        var sources = await StartAsync();

        var preparing = sources.PrepareUrlAsync(ListUrl.AbsoluteUri);
        var body = _http.LastBody(ListUrl);
        var chunk = new byte[1024 * 1024];
        for (var sent = 0; sent <= ListContent.MaxSize && !preparing.IsCompleted; sent += chunk.Length)
            body.Send(chunk);
        var preparation = await preparing;

        Assert.Equal(ListResult.TooLarge, preparation.Result);
        Assert.Empty(_folder.Files);
    }

    // Updates to a list from a web address

    [Fact]
    public async Task ListChanged()
    {
        var old = await AddFromUrlAsync(etag: "\"v1\"");
        _time.Advance(TimeSpan.FromHours(25));
        var sources = await StartAsync();
        var changed = Kitchen.Replace("]}", """, {"name": "Four", "streams": ["https://d.example/live"]}]}""", StringComparison.Ordinal);
        _http.Bytes(ListUrl, Encoding.UTF8.GetBytes(changed), "application/json", etag: "\"v2\"");

        await CheckAsync(sources);

        var entry = Assert.Single(sources.Entries);
        Assert.Equal("\"v2\"", entry.ETag);
        Assert.Equal(_time.GetUtcNow(), entry.Checked);
        Assert.Equal([entry.File], _folder.List("lists"));
        Assert.NotEqual(old.File, entry.File);
        var (_, stations) = Assert.Single(await new ListSources(new HttpClient(_http), _folder, _time).LoadAsync());
        Assert.Equal(4, stations.Length);
    }

    [Fact]
    public async Task CheckFails()
    {
        var old = await AddFromUrlAsync(etag: "\"v1\"");
        _time.Advance(TimeSpan.FromHours(25));
        var sources = await StartAsync();
        _http.Status(ListUrl, HttpStatusCode.InternalServerError);

        await CheckAsync(sources);

        Assert.Equal(old, Assert.Single(sources.Entries));
        Assert.Equal([old.File], _folder.List("lists"));
        var (_, stations) = Assert.Single(await new ListSources(new HttpClient(_http), _folder, _time).LoadAsync());
        Assert.Equal(3, stations.Length);
    }

    [Fact]
    public async Task UnchangedListSendsItsETagAndKeepsItsCopy()
    {
        var old = await AddFromUrlAsync(etag: "\"v1\"");
        _time.Advance(TimeSpan.FromHours(25));
        var sources = await StartAsync();
        _http.Status(ListUrl, HttpStatusCode.NotModified);

        await CheckAsync(sources);

        Assert.Equal(["\"v1\""], _http.LastRequest!.Headers.IfNoneMatch.Select(tag => tag.ToString()));
        var entry = Assert.Single(sources.Entries);
        Assert.Equal(old.File, entry.File);
        Assert.Equal("\"v1\"", entry.ETag);
        Assert.Equal(_time.GetUtcNow(), entry.Checked);
    }

    [Fact]
    public async Task ListWhoseCopyCouldntBeReadIsDownloadedWithoutTheETag()
    {
        var old = await AddFromUrlAsync(etag: "\"v1\"");
        _folder.Put($"lists/{old.File}", "not json");
        _time.Advance(TimeSpan.FromHours(25));
        var sources = await StartAsync();
        _http.Bytes(ListUrl, Encoding.UTF8.GetBytes(Kitchen), "application/json", etag: "\"v1\"");

        await CheckAsync(sources);

        Assert.Empty(_http.LastRequest!.Headers.IfNoneMatch);
        var (_, stations) = Assert.Single(await new ListSources(new HttpClient(_http), _folder, _time).LoadAsync());
        Assert.Equal(3, stations.Length);
    }

    [Fact]
    public async Task ListThatGrewPastTheCapKeepsItsCopyAndCountsAsChecked()
    {
        var old = await AddFromUrlAsync(etag: "\"v1\"");
        _time.Advance(TimeSpan.FromHours(25));
        var sources = await StartAsync();
        _http.Bytes(ListUrl, new byte[ListContent.MaxSize + 1], "application/json", etag: "\"v2\"");

        await CheckAsync(sources);

        var entry = Assert.Single(sources.Entries);
        Assert.Equal(old.File, entry.File);
        Assert.Equal("\"v1\"", entry.ETag);
        Assert.Equal(_time.GetUtcNow(), entry.Checked);
        Assert.Equal([old.File], _folder.List("lists"));
        var restarted = await StartAsync();
        Assert.Empty(restarted.Due());
    }

    [Fact]
    public async Task ListTheReaderRejectsKeepsItsCopyAndCountsAsChecked()
    {
        var old = await AddFromUrlAsync(etag: "\"v1\"");
        _time.Advance(TimeSpan.FromHours(25));
        var sources = await StartAsync();
        _http.Bytes(ListUrl, Encoding.UTF8.GetBytes("<html>"), "text/html", etag: "\"v2\"");

        await CheckAsync(sources);

        var entry = Assert.Single(sources.Entries);
        Assert.Equal(old.File, entry.File);
        Assert.Equal("\"v1\"", entry.ETag);
        Assert.Equal(_time.GetUtcNow(), entry.Checked);
    }

    [Theory]
    [InlineData("""{"version": 1, "stations": []}""")]
    [InlineData("[playlist]\nnumberofentries=0\n")]
    public async Task UpdateWithoutStations(string update)
    {
        var old = await AddFromUrlAsync(etag: "\"v1\"");
        _time.Advance(TimeSpan.FromHours(25));
        var sources = await StartAsync();
        _http.Text(ListUrl, update);

        await CheckAsync(sources);

        var entry = Assert.Single(sources.Entries);
        Assert.Equal(old.File, entry.File);
        Assert.Equal("\"v1\"", entry.ETag);
        Assert.Equal(_time.GetUtcNow(), entry.Checked);
        var stations = await StationsAtStartAsync();
        Assert.Equal(["One", "Two", "Three"], stations.Select(station => station.Name));
    }

    // Playlist files

    [Fact]
    public async Task PlsFromAWebAddress()
    {
        var url = new Uri("https://example.org/kitchen.pls");
        _http.Text(url, "[playlist]\nFile1=https://a.example/live\nTitle1=One\n", "audio/x-scpls");
        var sources = await StartAsync();
        var preparation = await sources.PrepareUrlAsync(url.AbsoluteUri);
        sources.Add(preparation.List!);
        Assert.Empty((await StartAsync()).Due());

        _time.Advance(TimeSpan.FromHours(25));
        _http.Text(url, "[playlist]\nFile1=https://a.example/live\nTitle1=One\nFile2=https://b.example/live\nTitle2=Two\n", "audio/x-scpls");
        await CheckAsync(await StartAsync());

        var stations = await StationsAtStartAsync();
        Assert.Equal(["One", "Two"], stations.Select(station => station.Name));
    }

    [Fact]
    public async Task M3uReadAtTheNextStart()
    {
        var sources = await StartAsync();
        sources.Add((await PrepareFileAsync(sources, "radio.txt", "#EXTM3U\n#EXTINF:-1,One\nhttps://a.example/live")).List!);

        var stations = await StationsAtStartAsync();

        Assert.Equal("One", Assert.Single(stations).Name);
    }

    [Fact]
    public async Task PlaylistOfMusicFiles()
    {
        var sources = await StartAsync();

        var preparation = await PrepareFileAsync(sources, "music.m3u", "#EXTM3U\nD:\\Music\\song.mp3");

        Assert.Equal(ListResult.NoStations, preparation.Result);
        Assert.Empty(_folder.Files);
    }

    [Fact]
    public async Task DevicesLanguageChangedSince()
    {
        _http.Bytes(ListUrl, Windows1251("Радио Джаз"), "audio/x-mpegurl");
        using (new DeviceLanguage("ru-RU"))
        {
            var sources = await StartAsync();
            var preparation = await sources.PrepareUrlAsync(ListUrl.AbsoluteUri);
            sources.Add(preparation.List!);
        }

        using var _ = new DeviceLanguage("en-US");
        var atStart = await StationsAtStartAsync();
        Assert.Equal("Радио Джаз", Assert.Single(atStart).Name);

        _time.Advance(TimeSpan.FromHours(25));
        _http.Bytes(ListUrl, Windows1251("Радио Блюз"), "audio/x-mpegurl");
        await CheckAsync(await StartAsync());
        var updated = await StationsAtStartAsync();
        Assert.Equal("Радио Блюз", Assert.Single(updated).Name);
    }

    // From before the app noted it.
    [Fact]
    public async Task IndexWithoutACodePageTakesTheDevices()
    {
        _folder.Files["lists/copy"] = Windows1251("Радио Джаз");
        _folder.Put("lists.json", """{"version": 1, "lists": [{"id": "9a1d4c2e-7b3f-4e8a-8c5d-1f2e3a4b5c6d", "name": "jazz.m3u", "file": "copy"}]}""");
        using var _ = new DeviceLanguage("ru-RU");

        var stations = await StationsAtStartAsync();

        Assert.Equal("Радио Джаз", Assert.Single(stations).Name);
    }

    [Fact]
    public async Task SecondStartInADayChecksNothing()
    {
        await AddFromUrlAsync();
        _time.Advance(TimeSpan.FromHours(23));

        var sources = await StartAsync();

        Assert.Empty(sources.Due());
    }

    [Fact]
    public async Task ListFromAFileIsNeverChecked()
    {
        var sources = await StartAsync();
        sources.Add((await PrepareFileAsync(sources, "kitchen.json", Kitchen)).List!);
        _time.Advance(TimeSpan.FromDays(3));

        Assert.Empty((await StartAsync()).Due());
    }

    [Fact]
    public async Task ListRemovedDuringItsCheckStaysRemoved()
    {
        await AddFromUrlAsync(etag: "\"v1\"");
        _time.Advance(TimeSpan.FromHours(25));
        var sources = await StartAsync();
        _http.Bytes(ListUrl, Gzip.Pack(Kitchen), "application/gzip", etag: "\"v2\"");
        var check = Assert.Single(sources.Due());

        var result = await sources.CheckAsync(check, CancellationToken.None);
        sources.Remove(check.Entry);
        sources.Apply([result!]);

        Assert.Empty(sources.Entries);
        Assert.Empty(_folder.List("lists"));
        Assert.Empty((await StartAsync()).Entries);
    }

    [Fact]
    public async Task ListAddedDuringACheckIsKept()
    {
        await AddFromUrlAsync(etag: "\"v1\"");
        _time.Advance(TimeSpan.FromHours(25));
        var sources = await StartAsync();
        _http.Bytes(ListUrl, Gzip.Pack(Kitchen), "application/gzip", etag: "\"v2\"");
        var check = Assert.Single(sources.Due());

        var result = await sources.CheckAsync(check, CancellationToken.None);
        sources.Add((await PrepareFileAsync(sources, "club.json", Kitchen.Replace("One", "Uno"))).List!);
        sources.Apply([result!]);

        Assert.Equal(["stations.json", "club.json"], sources.Entries.Select(entry => entry.Name));
        var restarted = await StartAsync();
        Assert.Equal(["stations.json", "club.json"], restarted.Entries.Select(entry => entry.Name));
        Assert.Equal("\"v2\"", restarted.Entries.First().ETag);
    }

    [Fact]
    public async Task ListCheckedSinceItWasShownIsRemovedByItsId()
    {
        var shown = await AddFromUrlAsync(etag: "\"v1\"");
        _time.Advance(TimeSpan.FromHours(25));
        var sources = await StartAsync();
        _http.Bytes(ListUrl, Gzip.Pack(Kitchen), "application/gzip", etag: "\"v2\"");
        await CheckAsync(sources);

        sources.Remove(shown);

        Assert.Empty(sources.Entries);
        Assert.Empty(_folder.List("lists"));
    }

    [Fact]
    public async Task ResultThatCantBeSavedKeepsTheList()
    {
        var old = await AddFromUrlAsync(etag: "\"v1\"");
        _time.Advance(TimeSpan.FromHours(25));
        var sources = await StartAsync();
        _http.Bytes(ListUrl, Gzip.Pack(Kitchen), "application/gzip", etag: "\"v2\"");
        var check = Assert.Single(sources.Due());
        var result = await sources.CheckAsync(check, CancellationToken.None);
        _folder.FailWritesTo = "lists.json";

        sources.Apply([result!]);

        Assert.Equal(old, Assert.Single(sources.Entries));
        Assert.Equal([old.File], _folder.List("lists"));
    }

    // Names

    [Theory]
    [InlineData("https://example.org/lists/club.json", "club.json")]
    [InlineData("https://example.org/lists/club.json?token=1", "club.json")]
    [InlineData("https://example.org/lists/", "lists")]
    [InlineData("https://example.org/my%20club.json", "my club.json")]
    [InlineData("https://example.org/", "example.org")]
    [InlineData("https://example.org", "example.org")]
    public void NameOfAWebAddress(string url, string name)
    {
        Assert.Equal(name, ListSources.NameOf(new Uri(url)));
    }

    [Fact]
    public async Task NameOfAFile()
    {
        var sources = await StartAsync();

        var preparation = await PrepareFileAsync(sources, "club.json.gz", Kitchen);

        Assert.Equal("club.json.gz", preparation.List!.Name);
    }

    [Theory]
    [InlineData("kitchen.json", "kitchen")]
    [InlineData("club.json.gz", "club")]
    [InlineData("Club.JSON", "Club")]
    [InlineData("kitchen.pls", "kitchen")]
    [InlineData("kitchen.M3U", "kitchen")]
    [InlineData("kitchen.m3u8", "kitchen")]
    [InlineData("kitchen.m3u.gz", "kitchen")]
    [InlineData("kitchen.gz", "kitchen")]
    [InlineData("example.org", "example.org")]
    public void GroupName(string name, string groupName)
    {
        var entry = new ListEntry(Guid.NewGuid(), name, null, "f", null, null, null);

        Assert.Equal(groupName, entry.GroupName);
    }

    private async Task<ListSources> StartAsync()
    {
        var sources = new ListSources(new HttpClient(_http), _folder, _time);
        await sources.LoadAsync();
        return sources;
    }

    // Of the one list, as the next start reads it.
    private async Task<Station[]> StationsAtStartAsync()
    {
        var sources = new ListSources(new HttpClient(_http), _folder, _time);
        var read = await sources.LoadAsync();
        return Assert.Single(read).Stations;
    }

    private static byte[] Windows1251(string title)
    {
        var encoding = CodePagesEncodingProvider.Instance.GetEncoding(1251)!;
        return encoding.GetBytes($"#EXTM3U\n#EXTINF:-1,{title}\nhttps://a.example/live");
    }

    // Adds the list at ListUrl, as a start before this one did.
    private async Task<ListEntry> AddFromUrlAsync(string? etag = null)
    {
        _http.Bytes(ListUrl, Encoding.UTF8.GetBytes(Kitchen), "application/json", etag);
        var sources = await StartAsync();
        var preparation = await sources.PrepareUrlAsync(ListUrl.AbsoluteUri);
        return sources.Add(preparation.List!);
    }

    // The check of each list that's due, and its results applied, as StartupUpdates runs them.
    private static async Task CheckAsync(ListSources sources)
    {
        var results = new List<ListChecked>();
        foreach (var check in sources.Due())
        {
            var result = await sources.CheckAsync(check, CancellationToken.None);
            if (result is not null)
                results.Add(result);
        }
        sources.Apply(results);
    }

    private static Task<ListPreparation> PrepareFileAsync(ListSources sources, string name, string json)
    {
        var bytes = Encoding.UTF8.GetBytes(json);
        return sources.PrepareFileAsync(name, new MemoryStream(bytes));
    }

    // A file whose read fails, as a cloud file's while offline.
    private sealed class FailingStream : MemoryStream
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            ValueTask.FromException<int>(new IOException("The cloud file isn't available."));
    }
}
