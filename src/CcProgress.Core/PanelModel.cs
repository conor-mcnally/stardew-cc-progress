namespace CcProgress.Core;

public sealed record ItemView(BundleItem Item, string Text, bool Donated, bool Useful);

public sealed record BundleView(
    int Index,
    string Name,
    int Color,
    bool IsComplete,
    string Status,
    bool HasUseful,
    IReadOnlyList<ItemView> Items);

public sealed record RoomView(string Name, int Done, int Total, IReadOnlyList<BundleView> Bundles)
{
    public bool IsComplete => Done == Total;
    public float Progress => Total == 0 ? 0 : (float)Done / Total;
    public string Subtitle => IsComplete ? "complete" : $"{Done}/{Total} bundles";
}

/// <summary>What the panel shows: one row per room with its bundles as icons, and one bundle opened at a time.</summary>
public sealed record PanelModel(string Header, string? Message, IReadOnlyList<RoomView> Rooms)
{
    public static PanelModel Build(
        CcSummary summary,
        IReadOnlySet<NeedMatch> useful,
        Func<BundleItem, string> itemName,
        Func<BundleDefinition, string> bundleName)
    {
        string header = summary.State switch
        {
            SummaryState.Complete => "Community Centre complete!",
            SummaryState.InProgress => $"Community Centre - {summary.BundlesDone}/{summary.BundlesTotal} bundles, {summary.RoomsDone}/{summary.RoomsTotal} rooms",
            _ => "Community Centre",
        };

        string? message = summary.State switch
        {
            SummaryState.Joja => "You joined Joja - the Community Centre is being turned into a warehouse.",
            SummaryState.NoSave => "No farm loaded.",
            _ => null,
        };
        if (message is not null)
            return new PanelModel(header, message, Array.Empty<RoomView>());

        var rooms = summary.Rooms
            .Select(r => new RoomView(r.Name, r.BundlesDone, r.BundlesTotal, r.Bundles.Select(b => Bundle(b, useful, itemName, bundleName)).ToList()))
            .ToList();
        return new PanelModel(header, null, rooms);
    }

    /// <summary>Clicking the open bundle closes it; clicking another switches to it.</summary>
    public static int? Toggle(int? selected, int clicked) => selected == clicked ? null : clicked;

    private static BundleView Bundle(BundleStatus b, IReadOnlySet<NeedMatch> useful, Func<BundleItem, string> itemName, Func<BundleDefinition, string> bundleName)
    {
        var items = b.Bundle.Items
            .Select((item, slot) => new ItemView(item, itemName(item), b.Donated[slot],
                !b.IsComplete && useful.Contains(new NeedMatch(b.Bundle.Index, slot))))
            .ToList();

        string status = b.IsComplete
            ? "done"
            : $"{b.SlotsLeft} more" + (b.MissingSlots.Count > b.SlotsLeft ? " of:" : "");

        return new BundleView(b.Bundle.Index, bundleName(b.Bundle), b.Bundle.Color, b.IsComplete, status, items.Any(i => i.Useful), items);
    }
}
