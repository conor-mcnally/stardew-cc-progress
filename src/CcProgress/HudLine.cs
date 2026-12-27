using CcProgress.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace CcProgress;

/// <summary>A faint one-line progress readout in the top-left corner. No box, no background.</summary>
internal static class HudLine
{
    private const float Scale = 0.85f;
    private const float Opacity = 0.65f;

    public static void Draw(SpriteBatch b, CcSummary s, bool carryingUseful, string keyLabel)
    {
        string text = HudText.Main(s, carryingUseful);
        // The Mines, Skull Cavern and Volcano draw the floor number in this corner, so step below it.
        bool floorNumberShown = Game1.currentLocation is StardewValley.Locations.MineShaft or StardewValley.Locations.VolcanoDungeon;
        var pos = new Vector2(16, floorNumberShown ? 96 : 12);
        var font = Game1.smallFont;
        b.DrawString(font, text, pos + new Vector2(2, 2), Color.Black * (Opacity * 0.5f), 0f, Vector2.Zero, Scale, SpriteEffects.None, 1f);
        b.DrawString(font, text, pos, (carryingUseful ? Color.LightGreen : Color.White) * Opacity, 0f, Vector2.Zero, Scale, SpriteEffects.None, 1f);

        // A fainter reminder of the key that opens the panel.
        if (keyLabel.Length > 0)
        {
            var hintPos = pos + new Vector2(font.MeasureString(text + "   ").X * Scale, 0);
            b.DrawString(font, keyLabel, hintPos + new Vector2(2, 2), Color.Black * (Opacity * 0.25f), 0f, Vector2.Zero, Scale * 0.9f, SpriteEffects.None, 1f);
            b.DrawString(font, keyLabel, hintPos, Color.White * (Opacity * 0.55f), 0f, Vector2.Zero, Scale * 0.9f, SpriteEffects.None, 1f);
        }
    }
}
