namespace CcProgress.Core;

/// <summary>An item the player carries. GameQuality uses the game's scale: 0, 1, 2, 4 (iridium).</summary>
public sealed record CarriedItem(string ItemId, int GameQuality, int Stack, int Category = 0);

/// <summary>A missing bundle slot the player could fill with what they carry right now.</summary>
public sealed record NeedMatch(int BundleIndex, int Slot);

public static class InventoryMatcher
{
    public static IReadOnlySet<NeedMatch> FindUseful(CcSummary summary, IEnumerable<CarriedItem> carried, int money)
    {
        var items = carried.ToList();
        var result = new HashSet<NeedMatch>();

        foreach (var bundle in summary.Rooms.SelectMany(r => r.Bundles).Where(b => !b.IsComplete))
        {
            foreach (int slot in bundle.MissingSlots)
            {
                var need = bundle.Bundle.Items[slot];
                long have = need.IsGold
                    ? money
                    : items.Where(c => Fits(c, need) && c.GameQuality >= MinGameQuality(need.Quality))
                           .Sum(c => (long)c.Stack);
                if (have >= need.Quantity)
                    result.Add(new NeedMatch(bundle.Bundle.Index, slot));
            }
        }
        return result;
    }

    /// <summary>True when a carried item (not just money) can fill a missing slot: drives the HUD star.</summary>
    public static bool CarryingDonatable(CcSummary summary, IReadOnlySet<NeedMatch> useful)
    {
        var bundles = summary.Rooms.SelectMany(r => r.Bundles).ToDictionary(b => b.Bundle.Index, b => b.Bundle);
        return useful.Any(m => bundles.TryGetValue(m.BundleIndex, out var b) && !b.Items[m.Slot].IsGold);
    }

    /// <summary>Same rule as the game: categories match on item category, and Dinosaur Egg (107) counts as an egg.</summary>
    private static bool Fits(CarriedItem c, BundleItem need) => need.CategoryId switch
    {
        int cat => c.Category == cat || (cat == EggCategory && c.ItemId == DinosaurEgg),
        null => c.ItemId == need.ItemId,
    };

    private const int EggCategory = -5;
    private const string DinosaurEgg = "107";

    /// <summary>Bundle data uses 3 for iridium; the game's item quality uses 4.</summary>
    private static int MinGameQuality(int bundleQuality) => bundleQuality >= 3 ? 4 : bundleQuality;
}
