using System.Collections.Concurrent;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

// Station lists the user adds, from the test server's address or a file, and groups exported to a
// file, each through the platform's own dialogs.
public sealed class ListsTests
{
    private const string ExportedGroup = "neradio test export";

    private static readonly string[] Listed = ["List Tone A", "List Tone B", "List Tone C"];

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ListFromAWebAddressStaysAfterARestart(Platform platform)
    {
        var streams = TestStreams.Shared;
        streams.List = List(Listed);
        await using var app = await AppSession.StartAsync(platform);

        await AddFromAddressAsync(app);
        await app.WaitForAsync(".sheet .added", "Added list.json: 3 new stations.");
        await app.ClickAsync(".sheet .btn", "Done");
        await app.GoToAsync("");
        await app.ShowRowAsync(Listed[2]);

        // A day must pass before the list is checked again, so the copy is all the restart reads.
        streams.List = null;
        var requests = streams.ListRequests;
        await app.RestartAsync();

        await app.ShowRowAsync(Listed[2]);
        Assert.Equal(requests, streams.ListRequests);
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task OfferMakesAGroupOfTheList(Platform platform)
    {
        TestStreams.Shared.List = List(Listed);
        await using var app = await AppSession.StartAsync(platform);

        await AddFromAddressAsync(app);
        await app.ClickAsync(".sheet .btn--primary", "Make a group “list”");

        await app.WaitForAsync("[role=status]", "Made the group list.");
        await app.GoToAsync("groups");
        await app.ClickAsync(".group-card", "3 stations");
        await app.WaitForAsync(".group-head h1", "list");
        await app.WaitForAsync(".list .row");
        Assert.Equal(Listed, await app.RowsAsync());
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task RemovedListKeepsOnlyItsStarredStation(Platform platform)
    {
        TestStreams.Shared.List = List(Listed);
        await using var app = await AppSession.StartAsync(platform);
        await AddFromAddressAsync(app);
        await app.ClickAsync(".sheet .btn", "Done");
        await app.GoToAsync("");
        await app.ClickInRowAsync(Listed[1], ".star");

        await app.GoToAsync("settings/lists");
        await app.ClickAsync(".icon-btn", "Remove list.json");

        await app.WaitForAsync("[role=status]", "Removed list.json. 1 of its stations stays, for your groups and names.");
        await app.WaitGoneAsync(".row .row-title span", "list.json");
        await app.GoToAsync("");
        await app.ClickAsync(".segment", "Name");
        await app.TypeAsync("input[type=search]", "List Tone");
        // A's row may only be off the screen until the search applies.
        await WaitForRowsAsync(app, Listed[1]);
        await app.GoToAsync("groups/favorites");
        await app.WaitForAsync(".group-head h1", "Favorites");
        await WaitForRowsAsync(app, Listed[1]);
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ListPickedThroughTheFilePicker(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.GoToAsync("settings/lists");
        await app.ClickAsync(".btn", "Add a list from a file or a web address");

        var name = $"neradio-test-{Guid.NewGuid():N}.json";
        await app.ChooseListAsync(name, List(Listed));

        await app.WaitForAsync(".sheet .added", $"Added {name}: 3 new stations.");
        await app.ClickAsync(".sheet .btn", "Done");
        await app.WaitForAsync(".row-meta", "From a file · 3 stations");
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ExportReadsBackAsTheGroupsStations(Platform platform)
    {
        var library = TestStations.Library(TestStreams.Shared, null, (ExportedGroup, [0, 1]));
        await using var app = await AppSession.StartAsync(platform, new Dictionary<string, byte[]> { ["library.json"] = library });
        await OpenExportedGroupAsync(app);

        var saved = await app.ExportAsync(ExportedGroup + ".json");

        using var list = JsonDocument.Parse(saved);
        var names = list.RootElement
            .GetProperty("stations")
            .EnumerateArray()
            .Select(station => station.GetProperty("name").GetString())
            .ToArray();
        Assert.Equal([TestStations.First, TestStations.Second], names);
    }

    // A folder that lets a file be made but not written, as a full disk does to a file the save
    // dialog made. The file must have been there, for the app to have deleted it: the dialog makes a
    // file and deletes it, to see that it can, then makes the one it returns.
    [Fact]
    public async Task ExportThatCantBeWrittenLeavesNoFile()
    {
        var library = TestStations.Library(TestStreams.Shared, null, (ExportedGroup, [0, 1]));
        await using var app = await AppSession.StartAsync(Platform.Windows, new Dictionary<string, byte[]> { ["library.json"] = library });
        await OpenExportedGroupAsync(app);
        var folder = Directory.CreateTempSubdirectory("neradio-app-tests-");
        try
        {
            var user = WindowsIdentity.GetCurrent().User!;
            var security = folder.GetAccessControl();
            security.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.WriteData | FileSystemRights.AppendData, InheritanceFlags.ObjectInherit, PropagationFlags.InheritOnly, AccessControlType.Deny));
            folder.SetAccessControl(security);
            var changes = new ConcurrentQueue<WatcherChangeTypes>();
            using var watcher = new FileSystemWatcher(folder.FullName);
            watcher.Created += (_, change) => changes.Enqueue(change.ChangeType);
            watcher.Deleted += (_, change) => changes.Enqueue(change.ChangeType);
            watcher.EnableRaisingEvents = true;
            var path = Path.Combine(folder.FullName, ExportedGroup + ".json");

            await ((WindowsApp)app).ExportToAsync(path);

            await app.WaitForAsync("[role=status]", "The list couldn't be saved.");
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
            while (changes.Count < 4 && DateTime.UtcNow < deadline)
                await Task.Delay(100, TestContext.Current.CancellationToken);
            Assert.Equal([WatcherChangeTypes.Created, WatcherChangeTypes.Deleted, WatcherChangeTypes.Created, WatcherChangeTypes.Deleted], changes);
            Assert.False(File.Exists(path));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private static byte[] List(IEnumerable<string> names)
    {
        var stations = names.Select(name => TestStations.Entry(name, TestStreams.Shared.Url($"/tone.mp3?station={Uri.EscapeDataString(name)}"), null, "ambient"));
        return JsonSerializer.SerializeToUtf8Bytes(new { version = 1, stations });
    }

    private static async Task AddFromAddressAsync(AppSession app)
    {
        await app.GoToAsync("settings/lists");
        await app.ClickAsync(".btn", "Add a list from a file or a web address");
        await app.TypeAsync("#list-address", TestStreams.Shared.Url("/list.json"));
        await app.ClickAsync(".sheet .btn--primary", "Add");
        await app.WaitForAsync(".sheet .added");
    }

    // The shown rows' names, once they're these.
    private static async Task WaitForRowsAsync(AppSession app, params string[] names)
    {
        var expected = JsonSerializer.Serialize(names);
        try
        {
            await app.Page.WaitAsync($"JSON.stringify([...document.querySelectorAll('.row')].filter(row => row.getClientRects().length > 0).map(row => row.querySelector('.row-title span').textContent.trim())) === {JsonSerializer.Serialize(expected)}", what: expected);
        }
        catch (TimeoutException)
        {
            Assert.Equal(names, await app.RowsAsync());
        }
    }

    private static async Task OpenExportedGroupAsync(AppSession app)
    {
        await app.GoToAsync("groups");
        await app.ClickAsync(".group-card", "2 stations");
        await app.WaitForAsync(".group-head h1", ExportedGroup);
    }
}
