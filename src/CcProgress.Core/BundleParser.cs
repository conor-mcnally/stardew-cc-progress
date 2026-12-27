namespace CcProgress.Core;

/// <summary>
/// Parses the game's bundle data: key "Room/index", value
/// "name/reward/id qty quality .../colour/slotsRequired/sprite/displayName".
/// </summary>
public static class BundleParser
{
    public static BundleDefinition Parse(string key, string value)
    {
        var keyParts = key.Split('/');
        if (keyParts.Length != 2 || !int.TryParse(keyParts[1], out int index))
            throw new FormatException($"Bad bundle key '{key}'.");

        var fields = value.Split('/');
        if (fields.Length < 3)
            throw new FormatException($"Bad bundle value for '{key}'.");

        string name = fields[0];
        var items = ParseItems(fields[2], key);

        int slots = items.Count;
        if (fields.Length > 4 && !string.IsNullOrWhiteSpace(fields[4]))
        {
            if (!int.TryParse(fields[4], out slots))
                throw new FormatException($"Bad slot count for '{key}'.");
            slots = Math.Clamp(slots, 0, items.Count);
        }

        string display = fields.Length > 6 && !string.IsNullOrWhiteSpace(fields[6]) ? fields[6] : name;

        int color = fields.Length > 3 && int.TryParse(fields[3], out int c) ? c : 0;

        return new BundleDefinition(index, keyParts[0], name, display, items, slots, color);
    }

    public static IReadOnlyList<BundleDefinition> ParseAll(IReadOnlyDictionary<string, string> data)
    {
        var result = new List<BundleDefinition>();
        foreach (var (key, value) in data)
        {
            try { result.Add(Parse(key, value)); }
            catch (FormatException) { /* skip entries we can't read rather than break the whole view */ }
        }
        return result;
    }

    private static List<BundleItem> ParseItems(string field, string key)
    {
        var tokens = field.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0 || tokens.Length % 3 != 0)
            throw new FormatException($"Bad requirements for '{key}'.");

        var items = new List<BundleItem>();
        for (int i = 0; i < tokens.Length; i += 3)
        {
            if (!int.TryParse(tokens[i + 1], out int qty) || !int.TryParse(tokens[i + 2], out int quality))
                throw new FormatException($"Bad requirement in '{key}'.");
            string id = tokens[i].StartsWith("(O)") ? tokens[i][3..] : tokens[i];
            items.Add(new BundleItem(id, qty, quality));
        }
        return items;
    }
}
