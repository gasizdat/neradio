using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

// What Windows' media controls show, and on the phone the media session that its notification and lock
// screen draw.
public sealed class MediaControlsTests
{
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task RenamedStationShowsItsNewNameAndLogo(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await WaitForAsync(app, new MediaInfo(TestStations.First, TestStations.First, HasPicture: true));

        await app.ClickInRowAsync(TestStations.First, ".row-link");
        await app.ClickAsync(".now-controls .btn", "Name and logo");
        await app.TypeAsync("#station-name", "Renamed tone");
        await app.ClickAsync(".sheet .btn", "Initials");
        await app.ClickAsync(".sheet .btn--primary", "Save");
        await WaitForAsync(app, new MediaInfo("Renamed tone", "Renamed tone", HasPicture: false));

        await app.ClickAsync(".now-controls .btn", "Name and logo");
        await app.ClickAsync(".sheet .btn", "Station’s own logo");
        await app.ClickAsync(".sheet .btn--primary", "Save");
        await WaitForAsync(app, new MediaInfo("Renamed tone", "Renamed tone", HasPicture: true));
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task PickedPictureShowsWhileItPlays(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".row-link");
        await app.ClickAsync(".now-controls .play-btn");
        await app.ClickAsync(".now-controls .btn", "Name and logo");
        await app.ClickAsync(".sheet .btn", "Initials");
        await app.ClickAsync(".sheet .btn--primary", "Save");
        await WaitForAsync(app, new MediaInfo(TestStations.First, TestStations.First, HasPicture: false));

        await app.ClickAsync(".now-controls .btn", "Name and logo");
        await app.ChooseImageAsync("mine.png", TestPictures.Png(300, 300));
        await app.WaitForAsync(".sheet .logo img[src^='data:image/png']");
        await app.ClickAsync(".sheet .btn--primary", "Save");

        await WaitForAsync(app, new MediaInfo(TestStations.First, TestStations.First, HasPicture: true));
    }

    // Windows' media controls show no WebP picture as it's given to them.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task WebpLogoShows(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.WebpLogo, ".play-btn");
        await WaitForAsync(app, new MediaInfo(TestStations.WebpLogo, TestStations.WebpLogo, HasPicture: true));
    }

    // Neither the last station's logo, nor one that comes after the switch away from its station.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task NoOtherStationsLogoShows(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await WaitForAsync(app, new MediaInfo(TestStations.First, TestStations.First, HasPicture: true));

        await app.ClickInRowAsync(TestStations.WebpLogo, ".play-btn");
        await WaitForAsync(app, new MediaInfo(TestStations.WebpLogo, TestStations.WebpLogo, HasPicture: false));
        await app.ClickInRowAsync(TestStations.MissingLogo, ".play-btn");
        var missing = new MediaInfo(TestStations.MissingLogo, TestStations.MissingLogo, HasPicture: false);
        await WaitForAsync(app, missing);

        // Past the WebP's 4 s.
        await Task.Delay(6000, TestContext.Current.CancellationToken);
        Assert.Equal(missing, await app.MediaControlsAsync());
    }

    private static async Task WaitForAsync(AppSession app, MediaInfo expected)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(15);
        var shown = await app.MediaControlsAsync();
        while (shown != expected && DateTime.UtcNow < deadline)
        {
            await Task.Delay(250);
            shown = await app.MediaControlsAsync();
        }
        Assert.Equal(expected, shown);
    }
}
