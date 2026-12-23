using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

// What Windows' media controls show, and on the phone the media session that its notification and lock
// screen draw. A station that connects or reconnects shows as playing, so their button stops it, and
// says so in place of the title.
public sealed class MediaControlsTests
{
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task RenamedStationShowsItsNewNameAndLogo(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.First, TestStations.First, HasPicture: true));

        await app.ClickInRowAsync(TestStations.First, ".row-link");
        await app.ClickAsync(".now-controls .btn", "Name and logo");
        await app.TypeAsync("#station-name", "Renamed tone");
        await app.ClickAsync(".sheet .btn", "Initials");
        await app.ClickAsync(".sheet .btn--primary", "Save");
        await app.WaitForMediaControlsAsync(new MediaInfo("Renamed tone", "Renamed tone", HasPicture: false));

        await app.ClickAsync(".now-controls .btn", "Name and logo");
        await app.ClickAsync(".sheet .btn", "Station’s own logo");
        await app.ClickAsync(".sheet .btn--primary", "Save");
        await app.WaitForMediaControlsAsync(new MediaInfo("Renamed tone", "Renamed tone", HasPicture: true));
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
        await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.First, TestStations.First, HasPicture: false));

        await app.ClickAsync(".now-controls .btn", "Name and logo");
        await app.ChooseImageAsync("mine.png", TestPictures.Png(300, 300));
        await app.WaitForAsync(".sheet .logo img[src^='data:image/png']");
        await app.ClickAsync(".sheet .btn--primary", "Save");

        await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.First, TestStations.First, HasPicture: true));
    }

    // Windows' media controls show no WebP picture as it's given to them.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task WebpLogoShows(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.WebpLogo, ".play-btn");
        await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.WebpLogo, TestStations.WebpLogo, HasPicture: true));
    }

    // Neither platform's own decoder reads SVG.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task SvgLogoShows(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.SvgLogo, ".play-btn");
        await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.SvgLogo, TestStations.SvgLogo, HasPicture: true));
    }

    // With the window minimized, or the phone's screen off. The row is drawn before, as a hidden page may
    // draw no new ones.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task SvgLogoShowsWhileTheAppIsOutOfSight(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.First, TestStations.First, HasPicture: true));
        await app.ShowRowAsync(TestStations.SvgLogo);

        var hide = app is PhoneApp phone ? phone.SleepAsync() : app.HideAsync();
        await hide;
        await app.Page.WaitAsync("document.visibilityState === 'hidden'", TimeSpan.FromSeconds(10), "the page hidden");
        await app.ClickInRowAsync(TestStations.SvgLogo, ".play-btn");
        await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.SvgLogo, TestStations.SvgLogo, HasPicture: true));
        await app.ReturnAsync();
    }

    // Android's WebView freezes a page that has been hidden for about a minute: its timers stop, and an
    // image gets no load event.
    [Fact]
    public async Task SvgLogoShowsWhileThePageIsFrozen()
    {
        await using var app = await AppSession.StartAsync(Platform.Phone);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.First, TestStations.First, HasPicture: true));
        await app.ShowRowAsync(TestStations.SvgLogo);

        await ((PhoneApp)app).SleepAsync();
        await app.Page.WaitAsync("document.visibilityState === 'hidden'", TimeSpan.FromSeconds(10), "the page hidden");
        await app.Page.SendAsync("Page.setWebLifecycleState", new { state = "frozen" });
        await app.ClickInRowAsync(TestStations.SvgLogo, ".play-btn");
        await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.SvgLogo, TestStations.SvgLogo, HasPicture: true));
        await app.ReturnAsync();
    }

    [Fact]
    public async Task SvgLogoShowsOnceAndroidHasEndedThePage()
    {
        await using var app = await AppSession.StartAsync(Platform.Phone);
        await ((PhoneApp)app).ReplacePageAsync();

        await app.ClickInRowAsync(TestStations.SvgLogo, ".play-btn");
        await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.SvgLogo, TestStations.SvgLogo, HasPicture: true));
    }

    // Drawn at the media controls' size, not at its own and then enlarged, which would blur the edge between
    // its black and its white over several pixels.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task SmallSvgIsDrawnSharp(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        var drawn = await app.Page.EvaluateAsync<int[]>("""
            (async () => {
                const svg = '<svg xmlns="http://www.w3.org/2000/svg" width="68" height="34"><rect width="68" height="34" fill="white"/><rect width="30.3" height="34"/></svg>';
                const image = new Image();
                image.src = 'data:image/png;base64,' + await neradio.drawSvg('data:image/svg+xml;base64,' + btoa(svg));
                await new Promise((resolve, reject) => { image.onload = resolve; image.onerror = reject; });
                const canvas = document.createElement('canvas');
                canvas.width = image.naturalWidth;
                canvas.height = image.naturalHeight;
                const context = canvas.getContext('2d');
                context.drawImage(image, 0, 0);
                const row = context.getImageData(0, canvas.height / 2, canvas.width, 1).data;
                const gray = row.filter((value, at) => at % 4 === 0 && value > 5 && value < 250);
                return [canvas.width, canvas.height, row[0], row[row.length - 4], gray.length];
            })()
            """);

        Assert.Equal([512, 256, 0, 255], drawn[..4]);
        Assert.InRange(drawn[4], 0, 2);
    }

    // A damaged SVG, and one larger than the app draws. Neither the last station's logo nor its own shows,
    // also once there was time to draw it.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task SvgThatIsNotDrawnShowsNoLogoAndTheStationPlays(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        foreach (var station in new[] { TestStations.BrokenSvgLogo, TestStations.LargeSvgLogo })
        {
            await app.ClickInRowAsync(TestStations.First, ".play-btn");
            await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.First, TestStations.First, HasPicture: true));

            await app.ClickInRowAsync(station, ".play-btn");
            var shown = new MediaInfo(station, station, HasPicture: false);
            await app.WaitForMediaControlsAsync(shown);
            await Task.Delay(5000, TestContext.Current.CancellationToken);
            Assert.Equal(shown, await app.MediaControlsAsync());
            await app.WaitForAsync(".now-mini-name", station);
            await app.WaitForAsync(".now-mini .lamp[data-status=playing]");
        }
    }

    // Neither the last station's logo, nor one that comes after the switch away from its station.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task NoOtherStationsLogoShows(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.First, TestStations.First, HasPicture: true));

        await app.ClickInRowAsync(TestStations.WebpLogo, ".play-btn");
        await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.WebpLogo, TestStations.WebpLogo, HasPicture: false));
        await app.ClickInRowAsync(TestStations.MissingLogo, ".play-btn");
        var missing = new MediaInfo(TestStations.MissingLogo, TestStations.MissingLogo, HasPicture: false);
        await app.WaitForMediaControlsAsync(missing);

        // Past the WebP's 4 s.
        await Task.Delay(6000, TestContext.Current.CancellationToken);
        Assert.Equal(missing, await app.MediaControlsAsync());
    }

    // The play/pause of Windows' media controls, and of a headset that toggles on the phone. Pressed
    // again, it plays the station.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ConnectingShowsAsPlayingAndThePressStopsIt(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await PlayWhileItSaysAsync(app, TestStations.Late, "Connecting…");

        await app.PressPlayPauseAsync();
        await StaysStoppedAsync(app);

        await app.PressPlayPauseAsync();
        await app.WaitForAsync(".now-title", "Connecting…");
    }

    // Between rounds or during one: the press ends the reconnecting.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ReconnectingShowsAsPlayingAndThePressStopsIt(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await PlayWhileItSaysAsync(app, TestStations.Refused, "Reconnecting…");

        await app.PressPlayPauseAsync();
        await StaysStoppedAsync(app);
    }

    // Late Tone reports no titles, so its name comes back as the title.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ConnectingShowsInPlaceOfTheTitleUntilTheStationPlays(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await PlayWhileItSaysAsync(app, TestStations.Late, "Connecting…");

        await app.WaitForMediaControlsAsync(new MediaInfo("Connecting…", TestStations.Late, HasPicture: false));
        Assert.True(await app.IsShownAsync(".now-title", "Connecting…"), "The station played before the media controls said it was connecting.");
        await app.WaitForAsync(".now-title .lamp[data-status=playing]");
        await app.WaitForMediaControlsAsync(new MediaInfo(TestStations.Late, TestStations.Late, HasPicture: false));
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task ReconnectingShowsInPlaceOfTheTitle(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await PlayWhileItSaysAsync(app, TestStations.Refused, "Reconnecting…");

        await app.WaitForMediaControlsAsync(new MediaInfo("Reconnecting…", TestStations.Refused, HasPicture: false));
    }

    // Android 10 to 12 draw the notification's own text. It's posted again once the station plays, with
    // no text, as Late Tone reports no titles.
    [Fact]
    public async Task NotificationSaysConnectingUntilTheStationPlays()
    {
        await using var app = await AppSession.StartAsync(Platform.Phone);
        var phone = (PhoneApp)app;
        await PlayWhileItSaysAsync(app, TestStations.Late, "Connecting…");

        await phone.WaitForNotificationAsync(TestStations.Late, "Connecting…");
        Assert.True(await app.IsShownAsync(".now-title", "Connecting…"), "The station played before the notification said it was connecting.");
        await app.WaitForAsync(".now-title .lamp[data-status=playing]");
        await phone.WaitForNotificationAsync(TestStations.Late, null);
    }

    [Fact]
    public async Task HeadsetPauseStopsAConnectingStation()
    {
        await using var app = await AppSession.StartAsync(Platform.Phone);
        await PlayWhileItSaysAsync(app, TestStations.Late, "Connecting…");

        await ((PhoneApp)app).PressPauseAsync();
        await StaysStoppedAsync(app);
    }

    // Android refuses to start the playback service of an app that has been out of sight for a while.
    // Only that stops the station here, as it would play otherwise. The play in front needs the service
    // again, which posts the first notification.
    [Fact]
    public async Task PlayRefusedInTheBackgroundStopsAndTheNextOneInFrontPlays()
    {
        await using var app = await AppSession.StartAsync(Platform.Phone);
        await app.HideAsync();
        await app.Page.WaitAsync("document.visibilityState === 'hidden'", TimeSpan.FromSeconds(10), "the page hidden");
        await Task.Delay(15000, TestContext.Current.CancellationToken);

        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.WaitForAsync(".now-mini-name", TestStations.First);
        await app.WaitForAsync(".now-mini .lamp[data-status=stopped]");
        Assert.False(await app.MediaControlsShowPlayingAsync(), "The media controls show the station as playing.");

        await app.ReturnAsync();
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.WaitForAsync(".now-mini .lamp[data-status=playing]");
        await ((PhoneApp)app).WaitForNotificationAsync(TestStations.First, null);
    }

    // With the crossfade on, Tone One plays on while Late Tone connects.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task NewStationShowsAsPlayingWhileTheOldOnePlaysOut(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".play-btn");
        await app.Ear.WaitForSoundAsync();

        var switched = DateTime.UtcNow;
        await app.ClickInRowAsync(TestStations.Late, ".play-btn");
        await app.WaitForMediaControlsAsync(new MediaInfo("Connecting…", TestStations.Late, HasPicture: false));
        await ShowsPlayingAsync(app);

        Assert.Equal(TestStations.Late, (await app.TextsAsync(".now-mini-name")).Single());
        Assert.Equal("Connecting…", (await app.TextsAsync(".now-mini-title")).Single());
        var silence = app.Ear.LongestSilence(switched, DateTime.UtcNow);
        Assert.True(silence < TimeSpan.FromSeconds(1), $"Silent for {silence.TotalSeconds:0.0} s while the new station connected.");
    }

    // From the station's page, whose status line still says so once the media controls show it playing.
    private static async Task PlayWhileItSaysAsync(AppSession app, string station, string status)
    {
        await app.ClickInRowAsync(station, ".row-link");
        await app.ClickAsync(".now-controls .play-btn");
        await app.WaitForAsync(".now-title", status);
        await ShowsPlayingAsync(app);
        Assert.True(await app.IsShownAsync(".now-title", status), $"The status line no longer says {status}");
    }

    // Windows' session follows the app's a moment later.
    private static async Task ShowsPlayingAsync(AppSession app)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
        while (!await app.MediaControlsShowPlayingAsync())
        {
            Assert.True(DateTime.UtcNow < deadline, "The media controls don't show the station as playing.");
            await Task.Delay(250);
        }
    }

    // And still 3 s later, as a press that played the station again would show within them.
    private static async Task StaysStoppedAsync(AppSession app)
    {
        const string stopped = ".now-title .lamp[data-status=stopped]";
        await app.WaitForAsync(stopped);
        var until = DateTime.UtcNow + TimeSpan.FromSeconds(3);
        while (DateTime.UtcNow < until)
        {
            Assert.True(await app.IsShownAsync(stopped), "The station played again after the stop.");
            await Task.Delay(100);
        }
    }
}
