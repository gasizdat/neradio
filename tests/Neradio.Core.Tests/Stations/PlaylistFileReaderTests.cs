using System.Text;
using Neradio.Core.Stations;

namespace Neradio.Core.Tests.Stations;

public sealed class PlaylistFileReaderTests
{
    private const int Western = 1252;
    private const int Cyrillic = 1251;

    // The format

    [Fact]
    public void M3uFile()
    {
        var stations = Read("#EXTM3U\r\n#EXTINF:-1,One\r\nhttp://a.example/live\r\n#EXTINF:-1,Two\r\nhttp://b.example/live\r\n");

        Assert.Equal(["One", "Two"], Names(stations));
    }

    [Fact]
    public void M3uFileWithoutItsHeader()
    {
        var stations = Read("\n#extinf:-1,Jazz Lounge\nhttps://a.example/live");

        Assert.Equal(["Jazz Lounge"], Names(stations));
    }

    [Fact]
    public void AddressesAlone()
    {
        var stations = Read("# My stations\n\nhttps://a.example/live\nhttps://b.example/live\n");

        Assert.Equal(["a.example/live", "b.example/live"], Names(stations));
    }

    [Fact]
    public void PlsFileInAnyLetterCase()
    {
        var stations = Read("[Playlist]\nnumberofentries=1\nFILE1=https://a.example/live\ntitle1=Jazz Lounge\nVersion=2\n");

        Assert.Equal(["Jazz Lounge"], Names(stations));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a list")]
    [InlineData("<!DOCTYPE html>\n<a href=\"https://a.example/live\">\nhttps://a.example/live")]
    [InlineData("""{"version": 2, "stations": []}""")]
    [InlineData("D:\\Music\\song.mp3\nhttps://a.example/live")]
    public void NeitherFormat(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);

        Assert.False(PlaylistFileReader.TryRead(bytes, Western, out var stations));
        Assert.Empty(stations);
    }

    [Theory]
    [InlineData("#EXTM3U\n#EXT-X-STREAM-INF:BANDWIDTH=128000\nhttps://a.example/low.m3u8")]
    [InlineData("#EXTM3U\n#EXT-X-TARGETDURATION:10\n#EXTINF:10,\nhttps://a.example/1.ts")]
    public void HlsPlaylist(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);

        Assert.False(PlaylistFileReader.TryRead(bytes, Western, out _));
    }

    // Entries

    [Fact]
    public void Titles()
    {
        var station = Assert.Single(Read("#EXTM3U\n#EXTINF:-1,Jazz Lounge\nhttps://a.example/live"));

        Assert.Equal("Jazz Lounge", station.Name);
        Assert.Equal(new Uri("https://a.example/live"), station.PrimaryStream);
        Assert.Empty(station.AlternateStreams);
        Assert.Null(station.Id);
    }

    [Fact]
    public void CommasInTheLine()
    {
        var station = Assert.Single(Read("#EXTM3U\n#EXTINF:-1 group-title=\"Jazz, Blues\",Jazz Lounge, Berlin\nhttps://a.example/live"));

        Assert.Equal("Jazz Lounge, Berlin", station.Name);
    }

    [Fact]
    public void OtherLinesBetweenTheTitleAndItsAddress()
    {
        var station = Assert.Single(Read("#EXTM3U\n#EXTINF:-1,Jazz Lounge\n#EXTGRP:Jazz\n\nhttps://a.example/live"));

        Assert.Equal("Jazz Lounge", station.Name);
    }

    [Theory]
    [InlineData("https://a.example/live", "a.example/live")]
    [InlineData("https://a.example:8000/live?key=1234", "a.example:8000/live")]
    [InlineData("https://user:secret@a.example/live", "a.example/live")]
    public void EntryWithoutATitle(string address, string name)
    {
        var station = Assert.Single(Read($"#EXTM3U\n{address}"));

        Assert.Equal(name, station.Name);
        Assert.Equal(new Uri(address), station.PrimaryStream);
    }

    [Fact]
    public void MusicFiles()
    {
        var stations = Read("#EXTM3U\n#EXTINF:215,Artist - Song\nD:\\Music\\song.mp3\n/music/other.mp3\n");

        Assert.Empty(stations);
    }

    [Fact]
    public void SkippedEntryKeepsItsTitleToItself()
    {
        var stations = Read("#EXTM3U\n#EXTINF:215,Artist - Song\nD:\\Music\\song.mp3\nhttps://a.example/live");

        Assert.Equal(["a.example/live"], Names(stations));
    }

    [Fact]
    public void PlsTitlesGoByTheirNumbers()
    {
        var stations = Read("""
            [playlist]
            Title2=Two
            File1=https://a.example/live
            File2=https://b.example/live
            File3=ftp://c.example/live
            File4=https://d.example/live
            Title1=One
            Title1=Uno
            Title3=Three
            """);

        Assert.Equal(["One", "Two", "d.example/live"], Names(stations));
    }

    // Text

    [Fact]
    public void ByteOrderMark()
    {
        byte[] bytes = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("#EXTM3U\n#EXTINF:-1,Радио Джаз\nhttps://a.example/live")];

        Assert.True(PlaylistFileReader.TryRead(bytes, Western, out var stations));

        Assert.Equal(["Радио Джаз"], Names(stations));
    }

    [Theory]
    [InlineData(Western, "Radio München")]
    [InlineData(Cyrillic, "Радио Джаз")]
    public void OlderEncoding(int codePage, string title)
    {
        var bytes = InCodePage(codePage, $"#EXTM3U\n#EXTINF:-1,{title}\nhttps://a.example/live");

        Assert.True(PlaylistFileReader.TryRead(bytes, codePage, out var stations));

        Assert.Equal([title], Names(stations));
    }

    // As from a hand-edited lists.json.
    [Theory]
    [InlineData(-1)]
    [InlineData(7)]
    [InlineData(99999999)]
    public void CodePageThatDoesntExist(int codePage)
    {
        var bytes = InCodePage(Western, "#EXTM3U\n#EXTINF:-1,Radio München\nhttps://a.example/live");

        Assert.True(PlaylistFileReader.TryRead(bytes, codePage, out var stations));

        Assert.Equal(["Radio München"], Names(stations));
    }

    // Hindi has none.
    [Theory]
    [InlineData("ru-RU", 1251)]
    [InlineData("de-DE", 1252)]
    [InlineData("hi-IN", 1252)]
    public void CodePageOfTheDevicesLanguage(string culture, int codePage)
    {
        using var _ = new DeviceLanguage(culture);

        Assert.Equal(codePage, PlaylistFileReader.DeviceCodePage);
    }

    // Entries that are one station

    // As SomaFM's groovesalad.pls.
    [Fact]
    public void PlsOfOneStationOnFourServers()
    {
        var station = Assert.Single(Read("""
            [playlist]
            numberofentries=4
            File1=https://ice4.example/groovesalad-128-aac
            Title1=Groove Salad (#1): chilled beats
            Length1=-1
            File2=https://ice2.example/groovesalad-128-aac
            Title2=Groove Salad (#2): chilled beats
            Length2=-1
            File3=https://ice6.example/groovesalad-128-aac
            Title3=Groove Salad (#3): chilled beats
            Length3=-1
            File4=https://ice1.example/groovesalad-128-aac
            Title4=Groove Salad (#4): chilled beats
            Length4=-1
            Version=2
            """));

        AssertGrooveSalad(station);
    }

    // As SomaFM's groovesalad.m3u.
    [Fact]
    public void M3uOfOneStationOnFourServers()
    {
        var station = Assert.Single(Read("""
            #EXTM3U
            #EXTINF:-1,Groove Salad (#1): chilled beats
            https://ice4.example/groovesalad-128-aac
            #EXTINF:-1,GROOVE SALAD (#2): chilled beats
            https://ice2.example/groovesalad-128-aac
            #EXTINF:-1,Groove Salad (#3): chilled beats
            https://ice6.example/groovesalad-128-aac
            #EXTINF:-1,Groove Salad (#4): chilled beats
            https://ice1.example/groovesalad-128-aac
            """));

        AssertGrooveSalad(station);
    }

    [Fact]
    public void SameTitleFurtherDown()
    {
        var stations = Read("""
            #EXTM3U
            #EXTINF:-1,Jazz Lounge
            https://a.example/live
            #EXTINF:-1,Radio Bremen
            https://b.example/live
            #EXTINF:-1,Jazz Lounge
            https://c.example/live
            """);

        Assert.Equal(["Jazz Lounge", "Radio Bremen", "Jazz Lounge"], Names(stations));
    }

    [Fact]
    public void SameAddressTwiceIsOneStation()
    {
        var stations = Read("""
            #EXTM3U
            #EXTINF:-1,Jazz Lounge
            https://a.example/live
            #EXTINF:-1,Radio Bremen
            https://b.example/live
            #EXTINF:-1,Jazz again
            http://a.example/live/
            """);

        Assert.Equal(["Jazz Lounge", "Radio Bremen"], Names(stations));
    }

    [Theory]
    [InlineData("(#1 - 41/500) Jazz Lounge", "Jazz Lounge")]
    [InlineData("Jazz Lounge (#12)", "Jazz Lounge")]
    [InlineData("Z100 (#1 Hit Music Station)", "Z100 (#1 Hit Music Station)")]
    [InlineData("Jazz (Berlin)", "Jazz (Berlin)")]
    public void ServersNumber(string title, string name)
    {
        var station = Assert.Single(Read($"[playlist]\nFile1=https://a.example/live\nTitle1={title}"));

        Assert.Equal(name, station.Name);
    }

    [Fact]
    public void NothingButTheNumber()
    {
        var stations = Read("""
            [playlist]
            File1=https://a.example/live
            Title1=(#1 - 41/500)
            File2=https://b.example/live
            Title2=(#2 - 12/500)
            """);

        Assert.Equal(["a.example/live", "b.example/live"], Names(stations));
    }

    private static void AssertGrooveSalad(Station station)
    {
        Assert.Equal("Groove Salad: chilled beats", station.Name);
        Assert.Equal(new Uri("https://ice4.example/groovesalad-128-aac"), station.PrimaryStream);
        Assert.Equal(["ice2.example", "ice6.example", "ice1.example"], station.AlternateStreams.Select(stream => stream.Host));
    }

    private static Station[] Read(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        Assert.True(PlaylistFileReader.TryRead(bytes, Western, out var stations));
        return stations;
    }

    private static byte[] InCodePage(int codePage, string text)
    {
        var encoding = CodePagesEncodingProvider.Instance.GetEncoding(codePage)!;
        return encoding.GetBytes(text);
    }

    private static IEnumerable<string> Names(Station[] stations) => stations.Select(station => station.Name);
}
