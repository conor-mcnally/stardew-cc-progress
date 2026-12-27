using CcProgress.Core;
using static CcProgress.Tests.ProgressCalculatorTests;

namespace CcProgress.Tests;

public class HudTextTests
{
    [Theory]
    [InlineData("LeftShift + C", "Shift+C")]
    [InlineData("F8", "F8")]
    [InlineData("F8, LeftShift + C", "F8")]
    [InlineData("RightControl + LeftAlt + B", "Ctrl+Alt+B")]
    [InlineData("", "")]
    public void KeyLabel(string keybind, string expected) => Assert.Equal(expected, HudText.KeyLabel(keybind));

    [Fact]
    public void Main_WithAndWithoutStar()
    {
        var s = ProgressCalculator.Summarise(Bundles(("Pantry/0", SpringCrops)), new Dictionary<int, bool[]>(), false);

        Assert.Equal("CC 0/1  (0/1 rooms)", HudText.Main(s, carryingUseful: false));
        Assert.Equal("CC 0/1  (0/1 rooms)  *", HudText.Main(s, carryingUseful: true));
    }

    [Fact]
    public void Parse_ReadsBundleColour()
    {
        Assert.Equal(6, BundleParser.Parse("Pantry/3", QualityCrops).Color);
        Assert.Equal(0, BundleParser.Parse("Pantry/0", "Spring Crops/O 465 20/24 1 0/").Color);
    }
}
