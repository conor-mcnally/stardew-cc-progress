using CcProgress.Core;

namespace CcProgress.Tests;

public class ProgressCalculatorTests
{
    // Real bundle strings from a 1.6.15 save.
    internal const string Geologist = "Geologist's/O 749 5/80 1 0 86 1 0 84 1 0 82 1 0/1///Geologist's";
    internal const string QualityCrops = "Quality Crops/BO 15 1/24 5 2 254 5 2 276 5 2 270 5 2/6/3//Quality Crops";
    internal const string SpringCrops = "Spring Crops/O 465 20/24 1 0 188 1 0 190 1 0 192 1 0/0///Spring Crops";
    internal const string Construction = "Construction/BO 114 1/388 99 0 388 99 0 390 99 0 709 10 0/4///Construction";
    internal const string Vault2500 = "2,500g/O 220 3/-1 2500 2500/4///2,500g";
    internal const string Missing = "The Missing//348 1 1 807 1 0 74 1 0 454 5 2 795 1 2 445 1 0/1/5//The Missing";

    internal static IReadOnlyList<BundleDefinition> Bundles(params (string key, string value)[] entries) =>
        BundleParser.ParseAll(entries.ToDictionary(e => e.key, e => e.value));

    internal static bool[] Flags(string bits) => bits.Select(c => c == '1').ToArray();

    private static BundleStatus Only(CcSummary s) => s.Rooms.Single().Bundles.Single();

    [Fact]
    public void Geologist_ThreeOfFourDonated()
    {
        var s = ProgressCalculator.Summarise(
            Bundles(("Boiler Room/21", Geologist)),
            new Dictionary<int, bool[]> { [21] = Flags("110100000000") },
            isJoja: false);

        var b = Only(s);
        Assert.Equal(3, b.SlotsFilled);
        Assert.False(b.IsComplete);
        Assert.Equal(new[] { 2 }, b.MissingSlots);
        Assert.Equal(1, b.SlotsLeft);
    }

    [Fact]
    public void QualityCrops_ThreeOfFour_IsComplete()
    {
        var s = ProgressCalculator.Summarise(
            Bundles(("Pantry/3", QualityCrops)),
            new Dictionary<int, bool[]> { [3] = Flags("111000000000") },
            isJoja: false);

        Assert.True(Only(s).IsComplete);
        Assert.Equal(0, Only(s).SlotsLeft);
    }

    [Fact]
    public void MissingProgressEntry_MeansNothingDonated()
    {
        var s = ProgressCalculator.Summarise(
            Bundles(("Pantry/0", SpringCrops)),
            new Dictionary<int, bool[]>(),
            isJoja: false);

        Assert.Equal(0, Only(s).SlotsFilled);
        Assert.Equal(new[] { 0, 1, 2, 3 }, Only(s).MissingSlots);
    }

    [Fact]
    public void ShortArray_TreatedAsNotDonated()
    {
        var s = ProgressCalculator.Summarise(
            Bundles(("Pantry/0", SpringCrops)),
            new Dictionary<int, bool[]> { [0] = Flags("1") },
            isJoja: false);

        Assert.Equal(1, Only(s).SlotsFilled);
        Assert.Equal(new[] { 1, 2, 3 }, Only(s).MissingSlots);
    }

    [Fact]
    public void Rooms_InGameOrder_JojaMartExcluded()
    {
        var s = ProgressCalculator.Summarise(
            Bundles(
                ("Vault/23", Vault2500),
                ("Abandoned Joja Mart/36", Missing),
                ("Pantry/0", SpringCrops),
                ("Boiler Room/21", Geologist),
                ("Crafts Room/17", Construction)),
            new Dictionary<int, bool[]>(),
            isJoja: false);

        Assert.Equal(new[] { "Crafts Room", "Pantry", "Boiler Room", "Vault" }, s.Rooms.Select(r => r.Name));
        Assert.Equal(4, s.BundlesTotal);
    }

    [Fact]
    public void Totals()
    {
        var s = ProgressCalculator.Summarise(
            Bundles(
                ("Crafts Room/17", Construction),
                ("Boiler Room/21", Geologist),
                ("Vault/23", Vault2500)),
            new Dictionary<int, bool[]>
            {
                [17] = Flags("111100000000"),
                [21] = Flags("110100000000"),
                [23] = Flags("100"),
            },
            isJoja: false);

        Assert.Equal(2, s.BundlesDone);
        Assert.Equal(3, s.BundlesTotal);
        Assert.Equal(2, s.RoomsDone);
        Assert.Equal(3, s.RoomsTotal);
        Assert.Equal(SummaryState.InProgress, s.State);
    }

    [Fact]
    public void State_Joja()
    {
        var s = ProgressCalculator.Summarise(Bundles(("Pantry/0", SpringCrops)), new Dictionary<int, bool[]>(), isJoja: true);

        Assert.Equal(SummaryState.Joja, s.State);
    }

    [Fact]
    public void State_Complete()
    {
        var s = ProgressCalculator.Summarise(
            Bundles(("Vault/23", Vault2500)),
            new Dictionary<int, bool[]> { [23] = Flags("100") },
            isJoja: false);

        Assert.Equal(SummaryState.Complete, s.State);
    }

    [Fact]
    public void State_NoSave()
    {
        var s = ProgressCalculator.Summarise(Array.Empty<BundleDefinition>(), new Dictionary<int, bool[]>(), isJoja: false);

        Assert.Equal(SummaryState.NoSave, s.State);
    }
}
