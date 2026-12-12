using System.Text;
using Neradio.Core.Stations;

namespace Neradio.Core.Tests.Stations;

public sealed class StationListWriterTests
{
    private const string Id = "5f0c2b7e-3d4a-4c1b-9e8f-0a1b2c3d4e5f";

    private static Station Full() => new()
    {
        Id = new Guid(Id),
        Name = "Night Owl",
        Logo = new Uri("https://c.example/logo.png"),
        PrimaryStream = new Uri("https://c.example/live"),
        AlternateStreams = [new Uri("http://c.example/backup")],
        Genres = ["jazz", "lounge"],
        Country = "US",
        Language = "english",
        Bitrate = 128,
    };

    [Fact]
    public void EveryFieldReadsBack()
    {
        var station = Full();

        var read = WriteAndRead(station).Single();

        Assert.Equal(station.Id, read.Id);
        Assert.Equal(station.Name, read.Name);
        Assert.Equal(station.Logo, read.Logo);
        Assert.Equal(station.PrimaryStream, read.PrimaryStream);
        Assert.Equal(station.AlternateStreams, read.AlternateStreams);
        Assert.Equal(station.Genres, read.Genres);
        Assert.Equal(station.Country, read.Country);
        Assert.Equal(station.Language, read.Language);
        Assert.Equal(station.Bitrate, read.Bitrate);
    }

    [Fact]
    public void StationsKeepTheirOrder()
    {
        Station[] stations =
        [
            new() { Name = "A", PrimaryStream = new Uri("https://a.example/live") },
            new() { Name = "B", PrimaryStream = new Uri("https://b.example/live") },
        ];

        var read = WriteAndRead(stations);

        Assert.Equal(["A", "B"], read.Select(station => station.Name));
    }

    [Fact]
    public void RenamedStation()
    {
        var station = Full();
        station.UserName = "Glitch";

        var read = WriteAndRead(station).Single();

        Assert.Equal("Glitch", read.Name);
        Assert.Equal(station.Id, read.Id);
        Assert.Equal(station.PrimaryStream, read.PrimaryStream);
        Assert.Equal(station.AlternateStreams, read.AlternateStreams);
    }

    [Fact]
    public void StationWithTheUsersPicture()
    {
        var station = Full();
        station.UserLogo = "0f1e2d3c.png";

        var text = Encoding.UTF8.GetString(StationListWriter.Write([station]));

        Assert.Contains("\"logo\": \"https://c.example/logo.png\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("0f1e2d3c", text, StringComparison.Ordinal);
    }

    [Fact]
    public void StationWithoutIdGenresOrCountry()
    {
        var station = new Station { Name = "Plain", PrimaryStream = new Uri("https://p.example/live") };

        var text = Encoding.UTF8.GetString(StationListWriter.Write([station]));

        Assert.DoesNotContain("\"id\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"genres\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"country\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"logo\"", text, StringComparison.Ordinal);
    }

    private static Station[] WriteAndRead(params Station[] stations)
    {
        var bytes = StationListWriter.Write(stations);
        using var stream = new MemoryStream(bytes);
        Assert.True(StationListReader.TryRead(stream, out var read));
        return read;
    }
}
