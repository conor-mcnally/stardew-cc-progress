using CcProgress.Core;
using static CcProgress.Tests.ProgressCalculatorTests;

namespace CcProgress.Tests;

/// <summary>Remixed bundles can ask for "any egg" (-5) / "any milk" (-6) instead of a specific item.</summary>
public class CategoryIngredientTests
{
    // Remix "Home Cook's" bundle as the game writes it into the save.
    private const string HomeCook = "Home Cook's/O 221 5/-5 10 0 -6 10 0 246 100 0/2///Home Cook's";

    private static CcSummary Summary() => ProgressCalculator.Summarise(
        Bundles(("Pantry/2", HomeCook)), new Dictionary<int, bool[]>(), isJoja: false);

    [Fact]
    public void Parse_NegativeIds_AreCategories_NotGold()
    {
        var b = BundleParser.Parse("Pantry/2", HomeCook);

        Assert.True(b.Items[0].IsCategory);
        Assert.False(b.Items[0].IsGold);
        Assert.Equal(-5, b.Items[0].CategoryId);
        Assert.True(b.Items[1].IsCategory);
        Assert.False(b.Items[2].IsCategory);
        Assert.False(BundleParser.Parse("Vault/23", Vault2500).Items[0].IsCategory);
    }

    [Fact]
    public void AnyEgg_MatchesByCategory()
    {
        var useful = InventoryMatcher.FindUseful(Summary(), new[] { new CarriedItem("176", 0, 10, Category: -5) }, 0);

        Assert.Equal(new[] { new NeedMatch(2, 0) }, useful);
    }

    [Fact]
    public void AnyMilk_MatchesByCategory_AndSumsStacks()
    {
        var useful = InventoryMatcher.FindUseful(Summary(),
            new[] { new CarriedItem("184", 0, 4, Category: -6), new CarriedItem("186", 0, 6, Category: -6) }, 0);

        Assert.Equal(new[] { new NeedMatch(2, 1) }, useful);
    }

    [Fact]
    public void DinosaurEgg_CountsAsAnyEgg()
    {
        // The game special-cases (O)107 as an egg for category bundles.
        var useful = InventoryMatcher.FindUseful(Summary(), new[] { new CarriedItem("107", 0, 10, Category: 0) }, 0);

        Assert.Equal(new[] { new NeedMatch(2, 0) }, useful);
    }

    [Fact]
    public void WrongCategory_NoMatch()
    {
        var useful = InventoryMatcher.FindUseful(Summary(), new[] { new CarriedItem("24", 0, 10, Category: -75) }, 0);

        Assert.Empty(useful);
    }
}

/// <summary>The HUD star should mean "you're carrying something to donate", not "you can afford a Vault bundle".</summary>
public class HudSignalTests
{
    private static CcSummary VaultAndSpring() => ProgressCalculator.Summarise(
        Bundles(("Vault/23", Vault2500), ("Pantry/0", SpringCrops)), new Dictionary<int, bool[]>(), isJoja: false);

    [Fact]
    public void GoldOnly_DoesNotLightTheStar()
    {
        var s = VaultAndSpring();
        var useful = InventoryMatcher.FindUseful(s, Array.Empty<CarriedItem>(), money: 50_000);

        Assert.NotEmpty(useful);
        Assert.False(InventoryMatcher.CarryingDonatable(s, useful));
    }

    [Fact]
    public void CarriedItem_LightsTheStar()
    {
        var s = VaultAndSpring();
        var useful = InventoryMatcher.FindUseful(s, new[] { new CarriedItem("24", 0, 1) }, money: 0);

        Assert.True(InventoryMatcher.CarryingDonatable(s, useful));
    }
}
