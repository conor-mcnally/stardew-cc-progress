namespace CcProgress.Core;

public enum PanelLineKind { Message, Room, BundleDone, BundleOpen, Item }

/// <summary>One row of the detail panel. Progress is set on room rows; Item on item rows.</summary>
public sealed record PanelLine(PanelLineKind Kind, string Text, bool Highlight = false, float? Progress = null, BundleItem? Item = null);

/// <summary>Lays out the detail panel as a flat list of rows, so the menu only has to draw and scroll.</summary>
public static class PanelLines
{
    public static string Header(CcSummary s) => s.State switch
    {
        SummaryState.Complete => "Community Centre complete!",
        SummaryState.InProgress => $"Community Centre - {s.BundlesDone}/{s.BundlesTotal} bundles, {s.RoomsDone}/{s.RoomsTotal} rooms",
        _ => "Community Centre",
    };

    public static IReadOnlyList<PanelLine> Build(
        CcSummary summary,
        IReadOnlySet<NeedMatch> useful,
        Func<BundleItem, string> itemName,
        Func<BundleDefinition, string> bundleName)
    {
        if (summary.State == SummaryState.Joja)
            return new[] { new PanelLine(PanelLineKind.Message, "You joined Joja - the Community Centre is being turned into a warehouse.") };
        if (summary.State == SummaryState.NoSave)
            return new[] { new PanelLine(PanelLineKind.Message, "No farm loaded.") };

        var lines = new List<PanelLine>();
        foreach (var room in summary.Rooms)
        {
            lines.Add(new PanelLine(PanelLineKind.Room, $"{room.Name}  {room.BundlesDone}/{room.BundlesTotal}",
                Progress: (float)room.BundlesDone / room.BundlesTotal));

            foreach (var b in room.Bundles)
            {
                string name = bundleName(b.Bundle);
                if (b.IsComplete)
                {
                    lines.Add(new PanelLine(PanelLineKind.BundleDone, $"{name} - done"));
                    continue;
                }

                string ofAny = b.MissingSlots.Count > b.SlotsLeft ? " of:" : "";
                lines.Add(new PanelLine(PanelLineKind.BundleOpen, $"{name} - {b.SlotsLeft} more{ofAny}"));
                foreach (int slot in b.MissingSlots)
                {
                    var item = b.Bundle.Items[slot];
                    lines.Add(new PanelLine(PanelLineKind.Item, itemName(item),
                        Highlight: useful.Contains(new NeedMatch(b.Bundle.Index, slot)), Item: item));
                }
            }
        }
        return lines;
    }
}
