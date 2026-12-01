using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

public sealed class GroupsTests
{
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task CreateRenameAndDeleteFromTheGroupsScreen(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);

        await app.GoToAsync("groups");
        await app.ClickAsync(".page-head .btn", "New group");
        await app.TypeAsync("#new-group", "Night");
        await app.ClickAsync(".sheet .btn--primary", "Create");
        await app.WaitForAsync(".group-head h1", "Night");
        Assert.StartsWith("groups/", await app.RouteAsync());

        await app.ClickAsync(".group-head .btn", "Name and logo");
        await app.TypeAsync("#group-name", "Night drive");
        await app.ClickAsync(".sheet .btn--primary", "Save");
        await app.WaitForAsync(".group-head h1", "Night drive");

        await app.ClickAsync(".group-head .btn", "Name and logo");
        await app.ClickAsync(".sheet .btn", "Delete group");
        await app.WaitForAsync("[role=status]", "Deleted Night drive. Its stations are still in the app.");
        Assert.Equal("groups", await app.RouteAsync());
        Assert.Equal(["Favorites"], await GroupNamesAsync(app));
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task AddAndRemoveStationsFromTheAddToGroupSheet(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);

        await app.ClickInRowAsync(TestStations.First, ".row-link");
        await app.ClickAsync(".chip--add", "Add to a group");
        await app.TypeAsync("#new-group-name", "Tones");
        await app.ClickAsync(".sheet .btn", "Create and add");
        await app.WaitForAsync(".sheet .check-name", "Tones");
        await app.ClickAsync(".sheet .check-name", "Favorites");
        await app.ClickAsync(".sheet .btn--primary", "Done");
        await app.WaitForAsync(".chip--member", "Favorites");
        Assert.Equal(["Favorites", "Tones"], await app.TextsAsync(".chip--member"));

        await app.ClickAsync(".chip--member button", "Remove from Favorites");
        await app.WaitGoneAsync(".chip--member", "Favorites");
        await app.GoToAsync("");
        await app.ClickInRowAsync("Station 05", ".row-link");
        await app.ClickAsync(".chip--add", "Add to a group");
        await app.ClickAsync(".sheet .check-name", "Tones");
        await app.ClickAsync(".sheet .btn--primary", "Done");

        await app.GoToAsync("groups");
        await app.ClickAsync(".group-card", "2 stations");
        await app.WaitForAsync(".list .row");
        Assert.Equal([TestStations.First, "Station 05"], await app.RowsAsync());
        await app.ClickInRowAsync(TestStations.First, "button[aria-label='Remove from Tones']");
        await app.WaitGoneAsync(".row .row-title span", TestStations.First);
        Assert.Equal(["Station 05"], await app.RowsAsync());
        await app.GoToAsync("groups/favorites");
        await app.WaitForAsync(".page .hint", "Add stations from their page.");
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task PictureForAGroupAndTakenAway(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.GoToAsync("groups/favorites");

        await app.ClickAsync(".group-head .btn", "Name and logo");
        await app.ChooseImageAsync("group.png", TestPictures.Png(300, 300));
        await app.WaitForAsync(".sheet .logo img");
        await app.ClickAsync(".sheet .btn--primary", "Save");
        await app.WaitForAsync(".group-head .logo img");
        var pictures = await app.ListDataAsync("logos");
        Assert.Single(pictures);

        await app.ClickAsync(".group-head .btn", "Name and logo");
        await app.ClickAsync(".sheet .btn", "Initials");
        await app.ClickAsync(".sheet .btn--primary", "Save");
        await app.WaitGoneAsync(".group-head .logo img");
        Assert.Empty(await app.ListDataAsync("logos"));
        // Favorites keeps its own name: only the picture was the user's.
        Assert.Equal(["Favorites"], await GroupNamesAsync(app));
    }

    private static async Task<string[]> GroupNamesAsync(AppSession app)
    {
        await app.GoToAsync("groups");
        await app.WaitForAsync(".group-card");
        return await app.Page.EvaluateAsync<string[]>("[...document.querySelectorAll('.group-card .row-title > span:first-child')].map(e => e.textContent.trim())");
    }
}
