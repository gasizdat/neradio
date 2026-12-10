using System.IO.Compression;
using System.Text.Json;
using Neradio.App.Tests.Harness;

namespace Neradio.App.Tests;

// Against the published catalog, on GitHub: a first run downloads it.
public sealed class CatalogTests
{
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task FirstRunListsTheStarterListThenTheCatalog(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform, checksCatalog: true);
        Assert.Equal(TestStations.First, (await app.RowsAsync())[0]);
        // The download may already be done, so the "getting" text is pinned in Browse's own tests.
        Assert.False(await app.IsShownAsync(".catalog-notice", "neradio gets the full catalog at a later start."));

        var catalog = await DownloadedCatalogAsync(app);
        await app.WaitGoneAsync(".catalog-notice");

        // Its stations come after the starter list's, until the next start.
        Assert.Equal(TestStations.First, (await app.RowsAsync())[0]);
        await app.ClickAsync(".segment", "Name");
        await app.TypeAsync("input[type=search]", catalog[0]);
        await app.WaitForAsync(".row-title span", catalog[0]);

        await app.RestartAsync();

        var rows = await app.RowsAsync();
        Assert.Equal(catalog[..3], rows[..3]);
        Assert.False(await app.IsShownAsync(".catalog-notice"));
    }

    // A real station, so it tries the first few until one plays.
    [Theory]
    [MemberData(nameof(AppTarget.Platforms), MemberType = typeof(AppTarget))]
    public async Task CountrySearchListsOnlyThatCountry(Platform platform)
    {
        await using var app = await AppSession.StartAsync(platform, checksCatalog: true);
        await DownloadedCatalogAsync(app);
        await app.RestartAsync();

        await app.ClickAsync(".segment", "Country");
        await app.TypeAsync("input[type=search]", "germany");
        await app.Page.WaitAsync("document.querySelector('.row .row-meta')?.textContent.trim().endsWith('DE')", what: "German stations");

        var countries = await app.TextsAsync(".row-meta");
        Assert.NotEmpty(countries);
        Assert.All(countries, meta => Assert.EndsWith("DE", meta));
        var names = await app.RowsAsync();
        foreach (var name in names.Take(5))
        {
            await app.ClickInRowAsync(name, ".play-btn");
            await app.ClickAsync("a.now-mini");
            try
            {
                await app.WaitForAsync(".now-title .lamp[data-status=playing]");
                return;
            }
            catch (TimeoutException)
            {
                await app.GoToAsync("");
            }
        }
        Assert.Fail($"None of {string.Join(", ", names.Take(5))} played.");
    }

    // The names of the downloaded catalog's stations, in its order, once it's stored.
    private static async Task<string[]> DownloadedCatalogAsync(AppSession app)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(60);
        var packed = await app.ReadDataAsync("catalog.json.gz");
        while (packed is null && DateTime.UtcNow < deadline)
        {
            await Task.Delay(500);
            packed = await app.ReadDataAsync("catalog.json.gz");
        }
        Assert.NotNull(packed);
        using var json = new GZipStream(new MemoryStream(packed), CompressionMode.Decompress);
        using var document = await JsonDocument.ParseAsync(json);
        return document.RootElement
            .GetProperty("stations")
            .EnumerateArray()
            .Select(station => station.GetProperty("name").GetString()!)
            .ToArray();
    }
}
