using CcProgress.Core;
using static CcProgress.Tests.ProgressCalculatorTests;

namespace CcProgress.Tests;

public class InventoryMatcherTests
{
    private static CcSummary Summary(string key, string value, string bits = "") =>
        ProgressCalculator.Summarise(
            Bundles((key, value)),
            new Dictionary<int, bool[]> { [int.Parse(key.Split('/')[1])] = Flags(bits) },
            isJoja: false);

    [Fact]
    public void MatchesExactItem()
    {
        var useful = InventoryMatcher.FindUseful(Summary("Pantry/0", SpringCrops), new[] { new CarriedItem("24", 0, 1) }, money: 0);

        Assert.Equal(new[] { new NeedMatch(0, 0) }, useful);
    }

    [Fact]
    public void SumsStacksForQuantity()
    {
        var summary = Summary("Crafts Room/17", Construction);

        var twoStacks = InventoryMatcher.FindUseful(summary, new[] { new CarriedItem("388", 0, 60), new CarriedItem("388", 0, 60) }, 0);
        var oneStack = InventoryMatcher.FindUseful(summary, new[] { new CarriedItem("388", 0, 60) }, 0);

        Assert.Contains(new NeedMatch(17, 0), twoStacks);
        Assert.Contains(new NeedMatch(17, 1), twoStacks);
        Assert.Empty(oneStack);
    }

    [Fact]
    public void QualityTooLow_NoMatch()
    {
        var useful = InventoryMatcher.FindUseful(Summary("Pantry/3", QualityCrops), new[] { new CarriedItem("24", 1, 5) }, 0);

        Assert.Empty(useful);
    }

    [Fact]
    public void Iridium_SatisfiesQuality3()
    {
        const string iridiumBundle = "Test/O 1 1/24 1 3/0///Test";

        var useful = InventoryMatcher.FindUseful(Summary("Pantry/9", iridiumBundle), new[] { new CarriedItem("24", 4, 1) }, 0);

        Assert.Equal(new[] { new NeedMatch(9, 0) }, useful);
    }

    [Fact]
    public void Gold_UsesMoney()
    {
        var summary = Summary("Vault/23", Vault2500);

        Assert.Equal(new[] { new NeedMatch(23, 0) }, InventoryMatcher.FindUseful(summary, Array.Empty<CarriedItem>(), money: 3000));
        Assert.Empty(InventoryMatcher.FindUseful(summary, Array.Empty<CarriedItem>(), money: 2000));
    }

    [Fact]
    public void CompleteBundle_Ignored()
    {
        // Quality Crops needs 3 of 4; three donated already, so the 4th parsnip slot isn't useful.
        var summary = Summary("Pantry/3", QualityCrops, "011100000000");

        var useful = InventoryMatcher.FindUseful(summary, new[] { new CarriedItem("24", 2, 5) }, 0);

        Assert.Empty(useful);
    }

    [Fact]
    public void AlreadyDonatedSlot_Ignored()
    {
        var useful = InventoryMatcher.FindUseful(Summary("Pantry/0", SpringCrops, "1000"), new[] { new CarriedItem("24", 0, 1) }, 0);

        Assert.Empty(useful);
    }
}
