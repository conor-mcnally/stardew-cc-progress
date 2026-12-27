namespace CcProgress.Core;

public static class ProgressCalculator
{
    /// <summary>The six Community Centre rooms, in the order the game lists them.</summary>
    public static readonly string[] RoomOrder =
        { "Crafts Room", "Pantry", "Fish Tank", "Boiler Room", "Bulletin Board", "Vault" };

    public static CcSummary Summarise(
        IReadOnlyList<BundleDefinition> bundles,
        IReadOnlyDictionary<int, bool[]> donated,
        bool isJoja)
    {
        if (isJoja)
            return new CcSummary(SummaryState.Joja, Array.Empty<RoomStatus>());

        var rooms = RoomOrder
            .Select(room => new RoomStatus(
                room,
                bundles.Where(b => b.Room == room)
                       .OrderBy(b => b.Index)
                       .Select(b => Status(b, donated.TryGetValue(b.Index, out var flags) ? flags : Array.Empty<bool>()))
                       .ToList()))
            .Where(r => r.BundlesTotal > 0)
            .ToList();

        if (rooms.Count == 0)
            return CcSummary.Empty;

        var state = rooms.All(r => r.IsComplete) ? SummaryState.Complete : SummaryState.InProgress;
        return new CcSummary(state, rooms);
    }

    private static BundleStatus Status(BundleDefinition bundle, bool[] flags)
    {
        var donated = Enumerable.Range(0, bundle.Items.Count)
            .Select(i => i < flags.Length && flags[i])
            .ToList();
        int filled = donated.Count(d => d);
        var missing = Enumerable.Range(0, bundle.Items.Count).Where(i => !donated[i]).ToList();
        return new BundleStatus(bundle, donated, filled, filled >= bundle.SlotsRequired, missing);
    }
}
