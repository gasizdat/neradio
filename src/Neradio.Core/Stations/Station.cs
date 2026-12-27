namespace Neradio.Core.Stations;

public sealed class Station
{
    // The user's logo when they chose the initials tile over the list's logo. Any other user's logo is
    // the file name of their picture.
    public const string InitialsTile = "initials";

    // Set later only by KnownStations, when a station without an ID matches an entry with one.
    public Guid? Id { get; internal set; }
    public required string Name { get; init; }
    public Uri? Logo { get; init; }
    public required Uri PrimaryStream { get; init; }
    public Uri[] AlternateStreams { get; init; } = [];
    public string[] Genres { get; init; } = [];
    // All of them as one text, as its row shows them and a sort by genre compares them.
    public string GenreText => string.Join(", ", Genres);
    public string? Country { get; init; }
    public string? Language { get; init; }
    public int? Bitrate { get; init; }

    // Set only by UserLibrary. Name and Logo stay the list's.
    public string? UserName { get; internal set; }
    public string? UserLogo { get; internal set; }
    // Its own equalizer setting's bands; null while it plays with the global setting.
    public float[]? Equalizer { get; internal set; }

    public string DisplayName => UserName ?? Name;

    // The list's logo, unless the user chose one of their own. UserPicture shows before it.
    public Uri? DisplayLogo => UserLogo is null ? Logo : null;

    // The file name of the user's picture, which shows in place of any logo.
    public string? UserPicture => UserLogo is InitialsTile ? null : UserLogo;

    public bool IsEdited => UserName is not null || UserLogo is not null;

    // What library.json keeps of the user's own for it, besides its groups.
    internal bool HasUserData => IsEdited || Equalizer is not null;
}
