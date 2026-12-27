namespace CcProgress.Core;

/// <summary>
/// One requirement in a bundle. ItemId "-1" means gold, with Quantity as the amount.
/// Any other negative id is an item category ("any egg" is -5), as remixed bundles use.
/// </summary>
public sealed record BundleItem(string ItemId, int Quantity, int Quality)
{
    public bool IsGold => ItemId == "-1";
    public int? CategoryId => !IsGold && int.TryParse(ItemId, out int n) && n < 0 ? n : null;
    public bool IsCategory => CategoryId.HasValue;
}

public sealed record BundleDefinition(
    int Index,
    string Room,
    string Name,
    string DisplayName,
    IReadOnlyList<BundleItem> Items,
    int SlotsRequired,
    int Color = 0);

public sealed record BundleStatus(
    BundleDefinition Bundle,
    IReadOnlyList<bool> Donated,
    int SlotsFilled,
    bool IsComplete,
    IReadOnlyList<int> MissingSlots)
{
    public int SlotsLeft => Math.Max(0, Bundle.SlotsRequired - SlotsFilled);
}

public sealed record RoomStatus(string Name, IReadOnlyList<BundleStatus> Bundles)
{
    public int BundlesDone => Bundles.Count(b => b.IsComplete);
    public int BundlesTotal => Bundles.Count;
    public bool IsComplete => BundlesDone == BundlesTotal;
}

public enum SummaryState { NoSave, Joja, InProgress, Complete }

public sealed record CcSummary(SummaryState State, IReadOnlyList<RoomStatus> Rooms)
{
    public static readonly CcSummary Empty = new(SummaryState.NoSave, Array.Empty<RoomStatus>());

    public int BundlesDone => Rooms.Sum(r => r.BundlesDone);
    public int BundlesTotal => Rooms.Sum(r => r.BundlesTotal);
    public int RoomsDone => Rooms.Count(r => r.IsComplete);
    public int RoomsTotal => Rooms.Count;
}
