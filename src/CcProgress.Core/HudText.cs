namespace CcProgress.Core;

/// <summary>Text for the faint corner line.</summary>
public static class HudText
{
    public static string Main(CcSummary s, bool carryingUseful) =>
        $"CC {s.BundlesDone}/{s.BundlesTotal}  ({s.RoomsDone}/{s.RoomsTotal} rooms)" + (carryingUseful ? "  *" : "");

    /// <summary>A short label for the first keybind: "LeftShift + C" becomes "Shift+C".</summary>
    public static string KeyLabel(string keybinds)
    {
        string first = keybinds.Split(',')[0].Trim();
        if (first.Length == 0)
            return "";

        var keys = first.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(k => k.StartsWith("Left") || k.StartsWith("Right") ? k[(k.StartsWith("Left") ? 4 : 5)..] : k)
            .Select(k => k == "Control" ? "Ctrl" : k);
        return string.Join("+", keys);
    }
}
