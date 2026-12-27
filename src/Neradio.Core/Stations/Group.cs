namespace Neradio.Core.Stations;

// Favorites, or one of the user's own groups. Changed only through UserLibrary.
public sealed class Group
{
    internal Group(Guid? id, string? name)
    {
        Id = id;
        GivenName = name;
    }

    // Null for Favorites.
    public Guid? Id { get; }

    public bool IsFavorites => Id is null;

    // Favorites shows as "Favorites" until the user names it, so a later translation can name it.
    public string Name => GivenName ?? "Favorites";

    // The file name of the user's picture.
    public string? Picture { get; internal set; }

    public IEnumerable<Station> Stations => Members;

    // The group's stations in the given order: those it has that aren't given follow in their own order,
    // and a given one it doesn't have is left out.
    public Station[] InOrder(IEnumerable<Station> stations) =>
        stations
            .Intersect(Members)
            .Union(Members)
            .ToArray();

    internal string? GivenName { get; set; }
    internal List<Station> Members { get; } = [];
}
