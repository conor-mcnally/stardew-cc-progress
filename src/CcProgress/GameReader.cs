using CcProgress.Core;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TokenizableStrings;

namespace CcProgress;

/// <summary>Turns live game state into Core inputs. Read-only.</summary>
internal static class GameReader
{
    public static CcSummary Read()
    {
        if (!Context.IsWorldReady || Game1.netWorldState?.Value is not { } world)
            return CcSummary.Empty;

        bool isJoja = Game1.MasterPlayer.mailReceived.Contains("JojaMember");
        var definitions = BundleParser.ParseAll(world.BundleData);

        // NetWorldState.Bundles is synced to farmhands too, unlike reading via the location.
        var donated = new Dictionary<int, bool[]>();
        foreach (int key in world.Bundles.Keys)
            donated[key] = world.Bundles[key];

        return ProgressCalculator.Summarise(definitions, donated, isJoja);
    }

    public static IReadOnlySet<NeedMatch> ReadUseful(CcSummary summary)
    {
        if (summary.State != SummaryState.InProgress)
            return new HashSet<NeedMatch>();

        var carried = Game1.player.Items
            .OfType<StardewValley.Object>()
            .Where(o => o.TypeDefinitionId == "(O)")
            .Select(o => new CarriedItem(o.ItemId, o.Quality, o.Stack, o.Category));
        return InventoryMatcher.FindUseful(summary, carried, Game1.player.Money);
    }

    public static string BundleName(BundleDefinition bundle) => TokenParser.ParseText(bundle.DisplayName);

    /// <summary>The item to draw as an icon, or null for none (gold, unknown categories).</summary>
    public static string? IconItemId(BundleItem item) => item.CategoryId switch
    {
        -5 => "(O)176", // egg
        -6 => "(O)184", // milk
        int => null,
        null when item.IsGold => null,
        null => "(O)" + item.ItemId,
    };

    public static string ItemName(BundleItem item)
    {
        if (item.IsGold)
            return $"{item.Quantity:N0}g";

        string name = item.CategoryId switch
        {
            -5 => "Any Egg",
            -6 => "Any Milk",
            int cat => "Any " + StardewValley.Object.GetCategoryDisplayName(cat),
            null => ItemRegistry.GetDataOrErrorItem("(O)" + item.ItemId).DisplayName,
        };
        string quality = item.Quality switch { 1 => "Silver ", 2 => "Gold ", >= 3 => "Iridium ", _ => "" };
        string count = item.Quantity > 1 ? $" x{item.Quantity}" : "";
        return quality + name + count;
    }
}
