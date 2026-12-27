using Neradio.Core.Stations;

namespace Neradio.Core.Tests.Stations;

public sealed class StationOrderTests
{
    [Fact]
    public void ByTheUsersName()
    {
        using var language = new DeviceLanguage("en-US");
        var renamed = Station("Radio Zulu");
        renamed.UserName = "Best of all";

        var sorted = StationOrder.Sort([Station("Coast"), renamed, Station("Alfa FM")], SortKey.Name, isDescending: false);

        Assert.Equal(["Alfa FM", "Best of all", "Coast"], Names(sorted));
    }

    [Fact]
    public void ByNameZToA()
    {
        using var language = new DeviceLanguage("en-US");

        var sorted = StationOrder.Sort([Station("Bremen"), Station("Coast"), Station("Alfa FM")], SortKey.Name, isDescending: true);

        Assert.Equal(["Coast", "Bremen", "Alfa FM"], Names(sorted));
    }

    [Fact]
    public void ByCountry()
    {
        using var language = new DeviceLanguage("en-US");

        var sorted = StationOrder.Sort([Station("Coast", "US"), Station("Bremen", "DE")], SortKey.Country, isDescending: false);

        Assert.Equal(["Bremen", "Coast"], Names(sorted));
    }

    [Fact]
    public void ByCountryZToA()
    {
        using var language = new DeviceLanguage("en-US");
        Station[] stations = [Station("Kitchen Radio"), Station("Bremen", "DE"), Station("Coast", "US"), Station("Alfa FM", "US")];

        var sorted = StationOrder.Sort(stations, SortKey.Country, isDescending: true);

        Assert.Equal(["Alfa FM", "Coast", "Bremen", "Kitchen Radio"], Names(sorted));
    }

    [Fact]
    public void ByGenre()
    {
        using var language = new DeviceLanguage("en-US");

        var sorted = StationOrder.Sort(Genres(), SortKey.Genre, isDescending: false);

        Assert.Equal(["Bremen", "Alfa FM", "Coast", "Kitchen Radio"], Names(sorted));
    }

    [Fact]
    public void ByGenreZToA()
    {
        using var language = new DeviceLanguage("en-US");

        var sorted = StationOrder.Sort(Genres(), SortKey.Genre, isDescending: true);

        Assert.Equal(["Coast", "Alfa FM", "Bremen", "Kitchen Radio"], Names(sorted));
    }

    [Fact]
    public void SmallLettersAndAccents()
    {
        using var language = new DeviceLanguage("en-US");
        Station[] stations = [Station("Radio Zulu"), Station("radio beta"), Station("Ràdio Valira"), Station("Alfa FM")];

        var sorted = StationOrder.Sort(stations, SortKey.Name, isDescending: false);

        Assert.Equal(["Alfa FM", "radio beta", "Ràdio Valira", "Radio Zulu"], Names(sorted));
    }

    [Fact]
    public void DeviceInRussian()
    {
        using var language = new DeviceLanguage("ru-RU");

        var sorted = StationOrder.Sort([Station("Alfa FM"), Station("Радио Вера")], SortKey.Name, isDescending: false);

        Assert.Equal(["Радио Вера", "Alfa FM"], Names(sorted));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StationsWithOneNameKeepTheirOrder(bool isDescending)
    {
        using var language = new DeviceLanguage("en-US");
        var first = Station("Coast");
        var second = Station("coast");

        var sorted = StationOrder.Sort([first, second], SortKey.Name, isDescending);

        Assert.Equal([first, second], sorted);
    }

    private static Station[] Genres() =>
    [
        Station("Coast", null, "pop", "rock"),
        Station("Kitchen Radio"),
        Station("Alfa FM", null, "pop"),
        Station("Bremen", null, "Jazz"),
    ];

    private static Station Station(string name, string? country = null, params string[] genres) =>
        new() { Name = name, Country = country, Genres = genres, PrimaryStream = new Uri("https://a.example/live") };

    private static string[] Names(Station[] stations) => stations.Select(station => station.DisplayName).ToArray();
}
