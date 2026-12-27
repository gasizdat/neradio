using Neradio.Core.Stations;

namespace Neradio.UI;

// The addresses of the pages of one station or one group.
public static class Routes
{
    // The station's index in UserLibrary.GetStationsAsync's whole list, never in a filtered one. The
    // list only grows while the app runs, so an index names one station until it exits.
    public static string OfStation(int index) => $"stations/{index}";

    // By its ID, so a deleted group's page finds none, rather than the group after it.
    public static string OfGroup(Group group) => $"groups/{Key(group)}";

    public static string OfReorder(Group group) => $"{OfGroup(group)}/order";

    public static Group? FindGroup(IEnumerable<Group> groups, string key) =>
        groups.FirstOrDefault(group => Key(group) == key);

    private static string Key(Group group) => group.Id is { } id ? id.ToString("D") : "favorites";
}
