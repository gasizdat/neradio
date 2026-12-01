using System.Text;
using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

public sealed class StationOverridesTests
{
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task RenameAndResetFromTheStationPage(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);

        await app.ClickInRowAsync(TestStations.First, ".row-link");
        await app.ClickAsync(".now-controls .btn", "Name and logo");
        await app.TypeAsync("#station-name", "My tone");
        await app.ClickAsync(".sheet .btn--primary", "Save");
        await app.WaitForAsync(".now-name", "My tone");
        await app.WaitForAsync(".original span", $"Original name: {TestStations.First}");

        await app.GoToAsync("");
        await app.WaitForAsync(".row .tag", "Edited");
        Assert.Contains("My tone", await app.RowsAsync());

        await app.ClickInRowAsync("My tone", ".row-link");
        await app.ClickAsync(".original .btn", "Reset name");
        await app.WaitForAsync(".now-name", TestStations.First);
        Assert.False(await app.IsShownAsync(".original"));
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task PictureInitialsAndOwnLogoAgain(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".row-link");

        await app.ClickAsync(".now-controls .btn", "Name and logo");
        await app.ChooseImageAsync("station.png", TestPictures.Png(200, 200));
        await app.WaitForAsync(".sheet .logo img[src^='data:image/png']");
        await app.ClickAsync(".sheet .btn--primary", "Save");
        await app.WaitForAsync(".original .tag", "Your logo");
        await app.WaitForAsync(".now-art img[src^='data:image/png']");
        Assert.Single(await app.ListDataAsync("logos"));

        await app.ClickAsync(".now-controls .btn", "Name and logo");
        await app.ClickAsync(".sheet .btn", "Initials");
        await app.ClickAsync(".sheet .btn--primary", "Save");
        await app.WaitGoneAsync(".now-art img");
        Assert.Empty(await app.ListDataAsync("logos"));

        await app.ClickAsync(".now-controls .btn", "Name and logo");
        await app.ClickAsync(".sheet .btn", "Station’s own logo");
        await app.ClickAsync(".sheet .btn--primary", "Save");
        await OwnLogoAsync(app);
        Assert.False(await app.IsShownAsync(".original"));

        await app.ClickAsync(".now-controls .btn", "Name and logo");
        await app.ClickAsync(".sheet .btn", "Initials");
        await app.ClickAsync(".sheet .btn--primary", "Save");
        await app.ClickAsync(".original .btn", "Reset logo");
        await OwnLogoAsync(app);
        Assert.False(await app.IsShownAsync(".original"));
    }

    // By its address: the phone's WebView doesn't show an http logo on the app's https page.
    private static Task OwnLogoAsync(AppSession app) =>
        app.Page.WaitAsync("document.querySelector(\".now-art img[src$='/logo.png']\")", what: "the station's own logo");

    // A library.json copied by hand, or restored from a backup, can name a picture whose logos/ folder
    // isn't there.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ResetALogoWhosePictureIsGone(Platform platform)
    {
        var streams = TestStreams.Shared;
        var library = $$"""
            {
              "version": 1,
              "stations": [
                { "name": "{{TestStations.First}}", "streams": ["{{streams.Url("/tone.mp3")}}"], "logo": "{{streams.Url("/logo.png")}}", "genres": ["ambient"], "country": "DE", "bitrate": 64, "userLogo": "gone.png" }
              ],
              "favorites": { "stations": [] },
              "groups": []
            }
            """;
        Dictionary<string, byte[]> data = new() { ["library.json"] = Encoding.UTF8.GetBytes(library) };
        await using var app = await AppSession.StartAsync(platform, data);

        await app.ClickInRowAsync(TestStations.First, ".row-link");
        await app.ClickAsync(".original .btn", "Reset logo");
        await app.WaitGoneAsync(".original");
        await OwnLogoAsync(app);
        Assert.False(await app.IsShownAsync(".toast"));
    }
}
