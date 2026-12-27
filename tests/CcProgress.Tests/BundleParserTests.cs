using CcProgress.Core;

namespace CcProgress.Tests;

public class BundleParserTests
{
    [Fact]
    public void Parse_QualityCrops()
    {
        var b = BundleParser.Parse("Pantry/3", "Quality Crops/BO 15 1/24 5 2 254 5 2 276 5 2 270 5 2/6/3//Quality Crops");

        Assert.Equal(3, b.Index);
        Assert.Equal("Pantry", b.Room);
        Assert.Equal("Quality Crops", b.Name);
        Assert.Equal("Quality Crops", b.DisplayName);
        Assert.Equal(4, b.Items.Count);
        Assert.Equal(new BundleItem("24", 5, 2), b.Items[0]);
        Assert.Equal(new BundleItem("270", 5, 2), b.Items[3]);
        Assert.Equal(3, b.SlotsRequired);
    }

    [Fact]
    public void Parse_BlankSlots_MeansAllItems()
    {
        var b = BundleParser.Parse("Pantry/0", "Spring Crops/O 465 20/24 1 0 188 1 0 190 1 0 192 1 0/0///Spring Crops");

        Assert.Equal(4, b.SlotsRequired);
    }

    [Fact]
    public void Parse_Gold()
    {
        var b = BundleParser.Parse("Vault/23", "2,500g/O 220 3/-1 2500 2500/4///2,500g");

        var item = Assert.Single(b.Items);
        Assert.True(item.IsGold);
        Assert.Equal(2500, item.Quantity);
        Assert.Equal(1, b.SlotsRequired);
    }

    [Fact]
    public void Parse_BlankDisplayName_FallsBackToName()
    {
        var b = BundleParser.Parse("Pantry/0", "Spring Crops/O 465 20/24 1 0/0///");

        Assert.Equal("Spring Crops", b.DisplayName);
    }

    [Fact]
    public void Parse_MissingTrailingFields_FallsBackToName()
    {
        var b = BundleParser.Parse("Pantry/0", "Spring Crops/O 465 20/24 1 0/0");

        Assert.Equal("Spring Crops", b.DisplayName);
        Assert.Equal(1, b.SlotsRequired);
    }

    [Fact]
    public void Parse_StripsQualifiedPrefix()
    {
        var b = BundleParser.Parse("Pantry/0", "Spring Crops/O 465 20/(O)24 1 0/0///Spring Crops");

        Assert.Equal("24", b.Items[0].ItemId);
    }

    [Fact]
    public void ParseAll_SkipsMalformedEntries()
    {
        var data = new Dictionary<string, string>
        {
            ["Pantry/0"] = "Spring Crops/O 465 20/24 1 0 188 1 0 190 1 0 192 1 0/0///Spring Crops",
            ["Pantry/x"] = "junk",
            ["Pantry/5"] = "Broken/O 1 1/24 notanumber 0/0///",
        };

        var all = BundleParser.ParseAll(data);

        Assert.Single(all);
        Assert.Equal(0, all[0].Index);
    }
}
