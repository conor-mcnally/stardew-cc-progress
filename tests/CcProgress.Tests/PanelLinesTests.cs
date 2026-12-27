using CcProgress.Core;
using static CcProgress.Tests.ProgressCalculatorTests;

namespace CcProgress.Tests;

public class PanelLinesTests
{
    private const string Blacksmith = "Blacksmith's/BO 13 1/334 1 0 335 1 0 336 1 0/2///Blacksmith's";

    private static string Name(BundleItem i) => i.IsGold ? $"{i.Quantity:N0}g" : $"item{i.ItemId}" + (i.Quantity > 1 ? $" x{i.Quantity}" : "");
    private static string BundleName(BundleDefinition b) => b.DisplayName;

    private static CcSummary BoilerRoom() => ProgressCalculator.Summarise(
        Bundles(("Boiler Room/20", Blacksmith), ("Boiler Room/21", Geologist)),
        new Dictionary<int, bool[]> { [20] = Flags("111000000"), [21] = Flags("110100000000") },
        isJoja: false);

    private static IReadOnlyList<PanelLine> Build(CcSummary s, params NeedMatch[] useful) =>
        PanelLines.Build(s, useful.ToHashSet(), Name, BundleName);

    [Fact]
    public void Header_InProgress()
    {
        Assert.Equal("Community Centre - 1/2 bundles, 0/1 rooms", PanelLines.Header(BoilerRoom()));
    }

    [Fact]
    public void Header_Complete()
    {
        var s = ProgressCalculator.Summarise(Bundles(("Vault/23", Vault2500)), new Dictionary<int, bool[]> { [23] = Flags("1") }, false);

        Assert.Equal("Community Centre complete!", PanelLines.Header(s));
    }

    [Fact]
    public void Joja_ShowsMessageOnly()
    {
        var s = ProgressCalculator.Summarise(Bundles(("Pantry/0", SpringCrops)), new Dictionary<int, bool[]>(), isJoja: true);

        var line = Assert.Single(Build(s));
        Assert.Equal(PanelLineKind.Message, line.Kind);
        Assert.Equal("You joined Joja - the Community Centre is being turned into a warehouse.", line.Text);
    }

    [Fact]
    public void Room_DoneBundle_OpenBundle_MissingItem()
    {
        var lines = Build(BoilerRoom());

        Assert.Equal(
            new[]
            {
                (PanelLineKind.Room, "Boiler Room  1/2"),
                (PanelLineKind.BundleDone, "Blacksmith's - done"),
                (PanelLineKind.BundleOpen, "Geologist's - 1 more"),
                (PanelLineKind.Item, "item84"),
            },
            lines.Select(l => (l.Kind, l.Text)));
        Assert.Equal(0.5f, lines[0].Progress);
        Assert.Equal("84", lines[3].Item?.ItemId);
    }

    [Fact]
    public void PartialBundle_SaysMoreOf_AndListsEveryMissingItem()
    {
        var s = ProgressCalculator.Summarise(Bundles(("Pantry/3", QualityCrops)), new Dictionary<int, bool[]> { [3] = Flags("1000") }, false);

        var lines = Build(s);

        Assert.Equal("Quality Crops - 2 more of:", lines[1].Text);
        Assert.Equal(new[] { "item254 x5", "item276 x5", "item270 x5" }, lines.Skip(2).Select(l => l.Text));
    }

    [Fact]
    public void UsefulItem_IsHighlighted()
    {
        var lines = Build(BoilerRoom(), new NeedMatch(21, 2));

        Assert.True(lines[3].Highlight);
        Assert.False(lines[2].Highlight);
    }
}
