using CcProgress.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace CcProgress;

/// <summary>The F8 detail panel: rooms, bundles and the items each still needs. Draw and scroll only.</summary>
internal sealed class ProgressMenu : IClickableMenu
{
    private const int LineHeight = 40;
    private const int Pad = 36;
    private const int HeaderHeight = 72;

    private readonly string header;
    private readonly IReadOnlyList<PanelLine> source;
    private IReadOnlyList<PanelLine> lines = Array.Empty<PanelLine>();
    private readonly Dictionary<string, Item> icons = new();
    private int scroll;

    public ProgressMenu(CcSummary summary, IReadOnlySet<NeedMatch> useful)
    {
        header = PanelLines.Header(summary);
        source = PanelLines.Build(summary, useful, GameReader.ItemName, GameReader.BundleName);
        Layout();
    }

    private int VisibleLines => Math.Max(1, (height - Pad * 2 - HeaderHeight) / LineHeight);
    private int MaxScroll => Math.Max(0, lines.Count - VisibleLines);

    private void Layout()
    {
        var vp = Game1.uiViewport;
        width = Math.Clamp((int)(vp.Width * 0.6f), Math.Min(640, vp.Width - 32), 1000);

        // Wrap messages (e.g. the Joja one) into one row per line, so the box is sized to fit them.
        lines = source.SelectMany(l => l.Kind != PanelLineKind.Message
                ? new[] { l }
                : Game1.parseText(l.Text, Game1.smallFont, width - Pad * 2).Split('\n').Select(t => l with { Text = t }))
            .ToList();
        height = Math.Min((int)(vp.Height * 0.85f), Pad * 2 + HeaderHeight + lines.Count * LineHeight);
        xPositionOnScreen = (vp.Width - width) / 2;
        yPositionOnScreen = (vp.Height - height) / 2;
        initializeUpperRightCloseButton();
        scroll = Math.Clamp(scroll, 0, MaxScroll);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) => Layout();

    public override void receiveScrollWheelAction(int direction) => ScrollBy(direction > 0 ? -3 : 3);

    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Down) ScrollBy(1);
        else if (key == Keys.Up) ScrollBy(-1);
        else base.receiveKeyPress(key); // Escape / menu button closes
    }

    private void ScrollBy(int delta)
    {
        int next = Math.Clamp(scroll + delta, 0, MaxScroll);
        if (next != scroll)
        {
            scroll = next;
            Game1.playSound("shiny4");
        }
    }

    public override void draw(SpriteBatch b)
    {
        b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.4f);
        drawTextureBox(b, xPositionOnScreen, yPositionOnScreen, width, height, Color.White);

        int left = xPositionOnScreen + Pad;
        int top = yPositionOnScreen + Pad;
        // The big font only if the header fits; on narrow windows or high UI scale use the small one.
        var headerFont = Game1.dialogueFont.MeasureString(header).X <= width - Pad * 2 - 48 ? Game1.dialogueFont : Game1.smallFont;
        Utility.drawTextWithShadow(b, Game1.parseText(header, headerFont, width - Pad * 2 - 48), headerFont, new Vector2(left, top), Game1.textColor);

        int y = top + HeaderHeight;
        foreach (var line in lines.Skip(scroll).Take(VisibleLines))
        {
            DrawLine(b, line, left, y, width - Pad * 2);
            y += LineHeight;
        }

        if (scroll > 0)
            b.DrawString(Game1.smallFont, "^", new Vector2(xPositionOnScreen + width - Pad - 12, top + HeaderHeight - 28), Game1.textColor * 0.6f);
        if (scroll < MaxScroll)
            b.DrawString(Game1.smallFont, "v", new Vector2(xPositionOnScreen + width - Pad - 12, yPositionOnScreen + height - Pad - 20), Game1.textColor * 0.6f);

        base.draw(b); // close button
        drawMouse(b);
    }

    private void DrawLine(SpriteBatch b, PanelLine line, int left, int y, int innerWidth)
    {
        var font = Game1.smallFont;
        switch (line.Kind)
        {
            case PanelLineKind.Room:
                b.DrawString(font, line.Text, new Vector2(left, y), Game1.textColor);
                int barX = left + innerWidth / 2, barW = innerWidth / 2, barY = y + 12;
                b.Draw(Game1.staminaRect, new Rectangle(barX, barY, barW, 12), Color.Black * 0.25f);
                b.Draw(Game1.staminaRect, new Rectangle(barX, barY, (int)(barW * (line.Progress ?? 0)), 12), new Color(92, 168, 60));
                break;

            case PanelLineKind.BundleDone:
                b.DrawString(font, line.Text, new Vector2(left + 24, y), new Color(60, 120, 40) * 0.8f);
                break;

            case PanelLineKind.BundleOpen:
                b.DrawString(font, line.Text, new Vector2(left + 24, y), Game1.textColor);
                break;

            case PanelLineKind.Item:
                // drawInMenu centres a 32px icon (scale 0.5) at location + 32, so it spans left+40..left+72.
                if (line.Item is not null && GameReader.IconItemId(line.Item) is { } iconId)
                    Icon(iconId).drawInMenu(b, new Vector2(left + 24, y - 14), 0.5f, 1f, 0.9f, StackDrawType.Hide, Color.White, false);
                b.DrawString(font, (line.Highlight ? "> " : "") + line.Text, new Vector2(left + 80, y),
                    line.Highlight ? new Color(40, 140, 40) : Game1.textColor * 0.85f);
                break;

            default:
                b.DrawString(font, line.Text, new Vector2(left, y), Game1.textColor);
                break;
        }
    }

    private Item Icon(string qualifiedId)
    {
        if (!icons.TryGetValue(qualifiedId, out var icon))
            icons[qualifiedId] = icon = ItemRegistry.Create(qualifiedId, allowNull: true) ?? ItemRegistry.Create("(O)0");
        return icon;
    }
}
