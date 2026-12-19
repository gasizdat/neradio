using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

public sealed class PicturesTests
{
    // As BGRA, the framed picture's band and inside.
    private static readonly byte[] Red = [0, 0, 255, 255];
    private static readonly byte[] Blue = [255, 0, 0, 255];

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task LargePhotoIsKeptAt512Pixels(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);

        var stored = await PickForFirstStationAsync(app, "large.jpg", TestPictures.Jpeg(4000, 3000));

        Assert.Equal((512, 384), TestPictures.SizeOf(stored));
        AssertIsTheTestPicture(stored);
    }

    // As large as the A73's camera takes, 108 MP, which the app must not decode whole.
    [Fact]
    public async Task LargestCameraPhotoOnThePhone()
    {
        await using var app = await AppSession.StartAsync(Platform.Phone);

        var stored = await PickForFirstStationAsync(app, "camera.jpg", TestPictures.Jpeg(12000, 9000));

        Assert.Equal((512, 384), TestPictures.SizeOf(stored));
        AssertIsTheTestPicture(stored);
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task PortraitPhotoIsUprightAndNotSquashed(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);

        var stored = await PickForFirstStationAsync(app, "portrait.jpg", TestPictures.PortraitJpeg(3000, 4000));

        Assert.Equal((384, 512), TestPictures.SizeOf(stored));
        AssertIsTheTestPicture(stored);
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task SmallPngKeepsItsSizeAndTransparency(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);

        var stored = await PickForFirstStationAsync(app, "small.png", TestPictures.Png(200, 100, transparent: true));

        Assert.Equal((200, 100), TestPictures.SizeOf(stored));
        Assert.Equal(0, TestPictures.PixelAt(stored, 0.1, 0.5)[3]);
        Assert.True(IsBlue(TestPictures.PixelAt(stored, 0.9, 0.9)));
    }

    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task DamagedFileNamedPngShowsAMessage(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform);
        await app.ClickInRowAsync(TestStations.First, ".row-link");
        await app.ClickAsync(".now-controls .btn", "Name and logo");

        var damaged = new byte[4096];
        new Random(1).NextBytes(damaged);
        await app.ChooseImageAsync("damaged.png", damaged);

        await app.WaitForAsync(".toast", "The picture couldn't be read.");
        Assert.True(await app.IsShownAsync(".sheet"));
        Assert.False(await app.IsShownAsync(".sheet .btn", "Reset to the original"));
        Assert.Empty(await app.ListDataAsync("logos"));
    }

    // A wide picture for the station and a tall one for a group, each with a red frame and a blue
    // middle, in each spot they show in. A crop would show no red at the picture's edges, and a picture
    // that doesn't fill the spot leaves its background in the bars.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task LogosShowTheWholePictureInEverySpot(Platform platform)
    {
        var library = TestStations.Library(TestStreams.Shared, renamed: null, ("Evening", [0, 1, 2]));
        await using var app = await AppSession.StartAsync(platform, new Dictionary<string, byte[]> { ["library.json"] = library });

        var browseRow = Logo(".row", TestStations.First);
        var playerBar = Logo(".player");
        var nowPlaying = Logo(".now");
        var groupCard = Logo(".group-card", "Evening");
        var groupPage = Logo(".group-head");
        var sideBar = Logo(".side .nav-item", "Evening");

        await app.ShowRowAsync(TestStations.First);
        var list = await ShootSpotAsync(app, browseRow, 1);
        AssertColours(list, (0.5, 0.06, Red), (0.5, 0.94, Blue), (0.06, 0.25, Red), (0.94, 0.25, Red), (0.06, 0.75, Blue), (0.94, 0.75, Blue));

        await PickForFirstStationAsync(app, "wide.png", TestPictures.Framed(600, 400));
        await app.GoToAsync("groups");
        await app.ClickAsync(".group-card", "3 stations");
        await app.ClickAsync(".group-head .btn", "Name and logo");
        await app.ChooseImageAsync("tall.png", TestPictures.Framed(400, 600));
        await app.WaitForAsync(".sheet .logo img");
        await app.ClickAsync(".sheet .btn--primary", "Save");
        await app.WaitForAsync(".group-head .logo img");
        await app.GoToAsync("");
        await app.ClickInRowAsync(TestStations.First, ".play-btn");

        foreach (var desktop in new[] { true, false })
        {
            var layout = desktop ? "desktop" : "phone";
            await app.UseLayoutAsync(desktop);

            await app.GoToAsync("");
            await app.ShowRowAsync(TestStations.First);
            await AssertWholeAsync(app, browseRow, (600, 400));
            await AssertWholeAsync(app, playerBar, (600, 400));
            await app.ScreenshotAsync($"logo-fit-browse-{layout}");

            await app.GoToAsync("now");
            await AssertWholeAsync(app, nowPlaying, (600, 400));
            await app.ScreenshotAsync($"logo-fit-now-playing-{layout}");

            await app.GoToAsync("stations/0");
            await AssertWholeAsync(app, nowPlaying, (600, 400));
            await app.ScreenshotAsync($"logo-fit-station-page-{layout}");

            await app.GoToAsync("groups");
            await AssertWholeAsync(app, groupCard, (400, 600));
            await app.ScreenshotAsync($"logo-fit-groups-{layout}");

            await app.ClickAsync(".group-card", "3 stations");
            await app.WaitForAsync(".group-head h1", "Evening");
            await AssertWholeAsync(app, groupPage, (400, 600));
            if (desktop)
                await AssertWholeAsync(app, sideBar, (400, 600));
            await app.ScreenshotAsync($"logo-fit-group-page-{layout}");
        }
    }

    // Red above, blue below, and upright, rather than a photo of the phone's own that the picker
    // showed first.
    private static void AssertIsTheTestPicture(byte[] stored)
    {
        Assert.True(IsRed(TestPictures.PixelAt(stored, 0.5, 0.1)));
        Assert.True(IsBlue(TestPictures.PixelAt(stored, 0.5, 0.9)));
    }

    // As BGRA, near enough for a JPEG.
    private static bool IsRed(byte[] pixel) => pixel[2] > 200 && pixel[0] < 60;

    private static bool IsBlue(byte[] pixel) => pixel[0] > 200 && pixel[2] < 60;

    // The first shown logo of the first shown element that the selector matches and whose text
    // contains the given one.
    private static string Logo(string selector, string? text = null) => $$"""
        [...document.querySelectorAll({{JsonSerializer.Serialize(selector)}})]
            .find(e => e.getClientRects().length > 0 && ({{JsonSerializer.Serialize(text)}} === null || e.textContent.includes({{JsonSerializer.Serialize(text)}})))
            ?.querySelector('.logo')
        """;

    // Once the logo's picture has the shape of the one given, a screenshot of the screen and where the
    // spot is in it, with the colour of the spot's background.
    private static async Task<Spot> ShootSpotAsync(AppSession app, string logo, double ratio)
    {
        var isShown = $$"""
            (() => {
                const img = ({{logo}})?.querySelector('img');
                return !!img && img.complete && !img.hidden && Math.abs(img.naturalWidth / img.naturalHeight - {{ratio.ToString(CultureInfo.InvariantCulture)}}) < 0.01;
            })()
            """;
        await app.Page.WaitAsync(isShown, what: "the logo's picture");
        // The picture is checked again with each measure, as a list that draws its rows afresh gives
        // the logo an image that hasn't loaded yet.
        var measure = $$"""
            (() => {
                if (!{{isShown}})
                    return null;
                const logo = {{logo}};
                logo.scrollIntoView({ block: 'center' });
                const r = logo.getBoundingClientRect();
                return { x: r.x, y: r.y, size: r.width, width: innerWidth, height: innerHeight, background: getComputedStyle(logo.querySelector('img')).backgroundColor };
            })()
            """;
        // The page may still be settling, as Browse draws its rows afresh, and the screen shows a scroll
        // a moment after the page does. So the spot must be there, and where it was before this
        // screenshot and the one before it.
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(15);
        string? previous = null;
        while (true)
        {
            var where = await app.Page.EvaluateAsync<JsonElement>(measure);
            var shot = await app.ScreenAsync();
            var after = await app.Page.EvaluateAsync<JsonElement>(measure);
            var placed = where.GetRawText();
            var isStill = placed == after.GetRawText() && placed == previous;
            previous = placed;
            if (isStill && where.ValueKind != JsonValueKind.Null)
            {
                var rgb = where.GetProperty("background").GetString()!;
                var colour = Regex.Matches(rgb, @"\d+").Select(match => byte.Parse(match.Value)).ToArray();
                var x = where.GetProperty("x").GetDouble();
                var y = where.GetProperty("y").GetDouble();
                var width = where.GetProperty("width").GetDouble();
                var height = where.GetProperty("height").GetDouble();
                var size = where.GetProperty("size").GetDouble();
                return new Spot(shot, x / width, y / height, size / width, size / height, [colour[2], colour[1], colour[0], 255]);
            }
            Assert.True(DateTime.UtcNow < deadline, "The logo didn't show its picture and hold still.");
        }
    }

    // The framed picture shows whole, as large as fits: its band on each side, its inside in the
    // middle, and the background in the bars that a picture that isn't square leaves.
    private static async Task AssertWholeAsync(AppSession app, string logo, (int Width, int Height) picture)
    {
        var spot = await ShootSpotAsync(app, logo, (double)picture.Width / picture.Height);
        var scale = 1.0 / Math.Max(picture.Width, picture.Height);
        var width = picture.Width * scale;
        var height = picture.Height * scale;
        var left = (1 - width) / 2;
        var top = (1 - height) / 2;
        var middleOfBand = Math.Min(picture.Width, picture.Height) / 8.0 * scale;
        var points = new List<(double X, double Y, byte[] Colour)>
        {
            (left + middleOfBand, 0.5, Red),
            (left + width - middleOfBand, 0.5, Red),
            (0.5, top + middleOfBand, Red),
            (0.5, top + height - middleOfBand, Red),
            (0.5, 0.5, Blue),
        };
        if (left > 0)
            points.AddRange([(left / 2, 0.5, spot.Background), (1 - left / 2, 0.5, spot.Background)]);
        if (top > 0)
            points.AddRange([(0.5, top / 2, spot.Background), (0.5, 1 - top / 2, spot.Background)]);
        var expected = points.ToArray();
        AssertColours(spot, expected);
    }

    // The points are shares of the spot's width and height.
    private static void AssertColours(Spot spot, params (double X, double Y, byte[] Colour)[] points)
    {
        byte[][] colours = [Red, Blue, spot.Background];
        foreach (var (x, y, expected) in points)
        {
            var pixel = TestPictures.PixelAt(spot.Shot, spot.X + x * spot.Width, spot.Y + y * spot.Height);
            var nearest = colours.MinBy(colour => Distance(colour, pixel));
            if (nearest != expected)
            {
                var shown = string.Join(", ", pixel);
                var message = FormattableString.Invariant($"At ({x:0.00}, {y:0.00}) the spot shows BGRA {shown}, which is nearer another colour.");
                Assert.Fail(message);
            }
        }
    }

    private static int Distance(byte[] one, byte[] other) =>
        Enumerable.Range(0, 3).Sum(channel => (one[channel] - other[channel]) * (one[channel] - other[channel]));

    private static async Task<byte[]> PickForFirstStationAsync(AppSession app, string fileName, byte[] picture)
    {
        await app.ClickInRowAsync(TestStations.First, ".row-link");
        await app.ClickAsync(".now-controls .btn", "Name and logo");
        await app.ChooseImageAsync(fileName, picture);
        await app.WaitForAsync(".sheet .logo img[src^='data:image/png']");
        await app.ClickAsync(".sheet .btn--primary", "Save");
        await app.WaitForAsync(".original .tag", "Your logo");
        var stored = Assert.Single(await app.ListDataAsync("logos"));
        return (await app.ReadDataAsync("logos/" + stored))!;
    }

    // The share of the screenshot's width and height that the spot starts at and takes, which is its
    // share of the page's viewport, as the page fills the screen.
    private sealed record Spot(byte[] Shot, double X, double Y, double Width, double Height, byte[] Background);
}
