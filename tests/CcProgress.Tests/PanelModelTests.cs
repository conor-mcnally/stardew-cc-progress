using CcProgress.Core;
using static CcProgress.Tests.ProgressCalculatorTests;

namespace CcProgress.Tests;

public class PanelModelTests
{
    private const string Blacksmith = "Blacksmith's/BO 13 1/334 1 0 335 1 0 336 1 0/2///Blacksmith's";

    private static string Name(BundleItem i) => i.IsGold ? $"{i.Quantity:N0}g" : $"item{i.ItemId}" + (i.Quantity > 1 ? $" x{i.Quantity}" : "");
    private static string BundleName(BundleDefinition b) => b.DisplayName;

    private static CcSummary BoilerRoom() => ProgressCalculator.Summarise(
        Bundles(("Boiler Room/20", Blacksmith), ("Boiler Room/21", Geologist)),
        new Dictionary<int, bool[]> { [20] = Flags("111000000"), [21] = Flags("110100000000") },
        isJoja: false);

    private static PanelModel Build(CcSummary s, params NeedMatch[] useful) =>
        PanelModel.Build(s, useful.ToHashSet(), Name, BundleName);

    [Fact]
    public void Header_InProgress() =>
        Assert.Equal("Community Centre - 1/2 bundles, 0/1 rooms", Build(BoilerRoom()).Header);

    [Fact]
    public void Header_Complete()
    {
        var s = ProgressCalculator.Summarise(Bundles(("Vault/23", Vault2500)), new Dictionary<int, bool[]> { [23] = Flags("1") }, false);

        Assert.Equal("Community Centre complete!", Build(s).Header);
    }

    [Fact]
    public void Joja_ShowsMessage_NoRooms()
    {
        var s = ProgressCalculator.Summarise(Bundles(("Pantry/0", SpringCrops)), new Dictionary<int, bool[]>(), isJoja: true);

        var m = Build(s);
        Assert.Equal("You joined Joja - the Community Centre is being turned into a warehouse.", m.Message);
        Assert.Empty(m.Rooms);
    }

    [Fact]
    public void Room_Subtitle_AndProgress()
    {
        var room = Build(BoilerRoom()).Rooms.Single();

        Assert.Equal("Boiler Room", room.Name);
        Assert.Equal("1/2 bundles", room.Subtitle);
        Assert.Equal(0.5f, room.Progress);
        Assert.Null(Build(BoilerRoom()).Message);
    }

    [Fact]
    public void CompleteRoom_SubtitleSaysComplete()
    {
        var s = ProgressCalculator.Summarise(Bundles(("Vault/23", Vault2500)), new Dictionary<int, bool[]> { [23] = Flags("1") }, false);

        Assert.Equal("complete", Build(s).Rooms.Single().Subtitle);
    }

    [Fact]
    public void Bundle_CarriesColour_Status_AndAllItemsWithDonatedFlags()
    {
        var geo = Build(BoilerRoom()).Rooms.Single().Bundles[1];

        Assert.Equal(21, geo.Index);
        Assert.Equal("Geologist's", geo.Name);
        Assert.Equal(1, geo.Color);
        Assert.False(geo.IsComplete);
        Assert.Equal("1 more", geo.Status);
        Assert.Equal(new[] { "item80", "item86", "item84", "item82" }, geo.Items.Select(i => i.Text));
        Assert.Equal(new[] { true, true, false, true }, geo.Items.Select(i => i.Donated));
    }

    [Fact]
    public void DoneBundle_StatusDone()
    {
        Assert.Equal("done", Build(BoilerRoom()).Rooms.Single().Bundles[0].Status);
    }

    [Fact]
    public void PartialBundle_SaysMoreOf()
    {
        var s = ProgressCalculator.Summarise(Bundles(("Pantry/3", QualityCrops)), new Dictionary<int, bool[]> { [3] = Flags("1000") }, false);

        Assert.Equal("2 more of:", Build(s).Rooms.Single().Bundles.Single().Status);
    }

    [Fact]
    public void UsefulItem_MarksItemAndBundle()
    {
        var m = Build(BoilerRoom(), new NeedMatch(21, 2));
        var geo = m.Rooms.Single().Bundles[1];

        Assert.True(geo.HasUseful);
        Assert.True(geo.Items[2].Useful);
        Assert.False(geo.Items[0].Useful);
        Assert.False(m.Rooms.Single().Bundles[0].HasUseful);
    }

    [Fact]
    public void Toggle_OpensClosesAndSwitches()
    {
        Assert.Equal(21, PanelModel.Toggle(null, 21));
        Assert.Null(PanelModel.Toggle(21, 21));
        Assert.Equal(20, PanelModel.Toggle(21, 20));
    }
}
