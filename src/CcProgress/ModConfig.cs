using StardewModdingAPI.Utilities;

namespace CcProgress;

public sealed class ModConfig
{
    /// <summary>Opens and closes the detail panel.</summary>
    public KeybindList ToggleKey { get; set; } = KeybindList.Parse("F8");

    /// <summary>Show the small "CC 6/30" line in the top-left corner.</summary>
    public bool ShowHudLine { get; set; } = true;
}
