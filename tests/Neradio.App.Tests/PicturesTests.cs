using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

public sealed class PicturesTests
{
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
}
