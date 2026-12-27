using CcProgress.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;

namespace CcProgress;

/// <summary>
/// The detail panel: one row per room with its bundles as clickable icons. Clicking a bundle opens
/// a card with just that bundle's items; only one is open at a time.
/// </summary>
internal sealed class ProgressMenu : IClickableMenu
{
    private const int Pad = 36;
    private const int HeaderHeight = 52;
    private const int HintHeight = 36;
    private const int RoomMinHeight = 84;
    private const int NameColumn = 230;
    private const int IconSize = 64;          // JunimoNote bundle sprite (16px) at 4x
    private const int IconGap = 10;
    private const int CardPad = 14;
    private const int CardTitleHeight = 44;
    private const int ItemRowHeight = 40;
    private const int ItemColumnWidth = 300;
    private const int RoomGap = 8;

    /// <summary>The bundle left open, remembered between openings (per split-screen player).</summary>
    private static readonly PerScreen<int?> Remembered = new(() => null);

    private readonly PanelModel model;
    private readonly Texture2D junimoNote;
    private readonly Dictionary<string, Item> icons = new();
    private readonly List<RoomSlot> slots = new();
    private int? selected;
    private int contentHeight;
    private int scroll;
    private string hover = "";

    private sealed record IconSlot(BundleView Bundle, Rectangle Rect);
    private sealed record RoomSlot(RoomView Room, int Y, int Height, List<IconSlot> Icons, BundleView? Open, int CardY, int CardHeight);

    public ProgressMenu(CcSummary summary, IReadOnlySet<NeedMatch> useful)
    {
        model = PanelModel.Build(summary, useful, GameReader.ItemName, GameReader.BundleName);
        junimoNote = Game1.content.Load<Texture2D>("LooseSprites\\JunimoNote");
        selected = model.Rooms.SelectMany(r => r.Bundles).Any(b => b.Index == Remembered.Value) ? Remembered.Value : null;
        Layout();
        ScrollToOpenCard();
    }

    private int InnerWidth => width - Pad * 2;
    private int ContentTop => yPositionOnScreen + Pad + HeaderHeight + HintHeight;
    private int ViewHeight => height - Pad * 2 - HeaderHeight - HintHeight;
    private int MaxScroll => Math.Max(0, contentHeight - ViewHeight);
    private int ItemColumns => Math.Max(1, (InnerWidth - CardPad * 2) / ItemColumnWidth);

    private void Layout()
    {
        var vp = Game1.uiViewport;
        width = Math.Clamp((int)(vp.Width * 0.6f), Math.Min(700, vp.Width - 32), 1000);

        slots.Clear();
        int y = 0;
        if (model.Message is not null)
        {
            y = Game1.parseText(model.Message, Game1.smallFont, InnerWidth).Split('\n').Length * ItemRowHeight;
        }
        else
        {
            int perRow = Math.Max(1, (InnerWidth - NameColumn) / (IconSize + IconGap));
            foreach (var room in model.Rooms)
            {
                var iconSlots = room.Bundles.Select((b, i) => new IconSlot(b, new Rectangle(
                    NameColumn + i % perRow * (IconSize + IconGap),
                    y + 10 + i / perRow * (IconSize + IconGap),
                    IconSize, IconSize))).ToList();
                int rows = (room.Bundles.Count + perRow - 1) / perRow;
                int rowHeight = Math.Max(RoomMinHeight, rows * (IconSize + IconGap) + 14);

                var open = room.Bundles.FirstOrDefault(b => b.Index == selected);
                int cardHeight = open is null ? 0 : CardPad * 2 + CardTitleHeight + (open.Items.Count + ItemColumns - 1) / ItemColumns * ItemRowHeight;

                slots.Add(new RoomSlot(room, y, rowHeight, iconSlots, open, y + rowHeight, cardHeight));
                y += rowHeight + cardHeight + (open is null ? 0 : RoomGap) + RoomGap;
            }
        }
        contentHeight = y;

        height = Math.Min((int)(vp.Height * 0.88f), Pad * 2 + HeaderHeight + HintHeight + contentHeight);
        xPositionOnScreen = (vp.Width - width) / 2;
        yPositionOnScreen = (vp.Height - height) / 2;
        initializeUpperRightCloseButton();
        scroll = Math.Clamp(scroll, 0, MaxScroll);
    }

    /// <summary>Keep the open card in view after opening it.</summary>
    private void ScrollToOpenCard()
    {
        var slot = slots.FirstOrDefault(s => s.Open is not null);
        if (slot is null) return;
        int bottom = slot.CardY + slot.CardHeight;
        if (bottom - scroll > ViewHeight) scroll = Math.Min(MaxScroll, bottom - ViewHeight);
        if (slot.Y < scroll) scroll = slot.Y;
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) => Layout();

    public override void receiveScrollWheelAction(int direction) => ScrollBy(direction > 0 ? -80 : 80);

    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Down) ScrollBy(40);
        else if (key == Keys.Up) ScrollBy(-40);
        else base.receiveKeyPress(key); // Escape / menu button closes
    }

    private void ScrollBy(int delta) => scroll = Math.Clamp(scroll + delta, 0, MaxScroll);

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        base.receiveLeftClick(x, y, playSound); // close button
        if (IconAt(x, y) is not { } icon)
            return;

        selected = PanelModel.Toggle(selected, icon.Bundle.Index);
        Remembered.Value = selected;
        Game1.playSound(selected is null ? "shwip" : "smallSelect");
        Layout();
        ScrollToOpenCard();
    }

    public override void performHoverAction(int x, int y)
    {
        base.performHoverAction(x, y);
        hover = IconAt(x, y) is { } icon ? $"{icon.Bundle.Name} - {icon.Bundle.Status.Replace(" of:", "")}" : "";
    }

    private IconSlot? IconAt(int x, int y) =>
        slots.SelectMany(s => s.Icons).FirstOrDefault(i => Visible(i.Rect.Y, i.Rect.Height) && ToScreen(i.Rect).Contains(x, y));

    private Rectangle ToScreen(Rectangle r) => new(xPositionOnScreen + Pad + r.X, ContentTop + r.Y - scroll, r.Width, r.Height);

    private bool Visible(int contentY, int h) => contentY - scroll >= 0 && contentY - scroll + h <= ViewHeight;

    public override void draw(SpriteBatch b)
    {
        b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.4f);
        drawTextureBox(b, xPositionOnScreen, yPositionOnScreen, width, height, Color.White);

        int left = xPositionOnScreen + Pad;
        int top = yPositionOnScreen + Pad;

        // The big font only if the header fits; on narrow windows or high UI scale use the small one.
        var headerFont = Game1.dialogueFont.MeasureString(model.Header).X <= InnerWidth - 48 ? Game1.dialogueFont : Game1.smallFont;
        Utility.drawTextWithShadow(b, model.Header, headerFont, new Vector2(left, top), Game1.textColor);

        if (model.Message is not null)
        {
            int y = ContentTop;
            foreach (string line in Game1.parseText(model.Message, Game1.smallFont, InnerWidth).Split('\n'))
            {
                b.DrawString(Game1.smallFont, line, new Vector2(left, y), Game1.textColor);
                y += ItemRowHeight;
            }
        }
        else
        {
            b.DrawString(Game1.smallFont, "Click a bundle to see what it needs.", new Vector2(left, top + HeaderHeight), Game1.textColor * 0.55f,
                0f, Vector2.Zero, 0.85f, SpriteEffects.None, 1f);
        }

        foreach (var slot in slots)
        {
            DrawRoom(b, slot, left);
            if (slot.Open is not null)
                DrawCard(b, slot, left);
        }

        if (scroll > 0)
            b.DrawString(Game1.smallFont, "^", new Vector2(xPositionOnScreen + width - Pad - 12, ContentTop - 26), Game1.textColor * 0.6f);
        if (scroll < MaxScroll)
            b.DrawString(Game1.smallFont, "v", new Vector2(xPositionOnScreen + width - Pad - 12, yPositionOnScreen + height - Pad - 16), Game1.textColor * 0.6f);

        base.draw(b); // close button
        if (hover.Length > 0)
            drawHoverText(b, hover, Game1.smallFont);
        drawMouse(b);
    }

    private void DrawRoom(SpriteBatch b, RoomSlot slot, int left)
    {
        var room = slot.Room;
        if (Visible(slot.Y, 76))
        {
            int y = ContentTop + slot.Y - scroll;
            b.DrawString(Game1.smallFont, room.Name, new Vector2(left, y + 8), Game1.textColor);
            b.DrawString(Game1.smallFont, room.Subtitle, new Vector2(left, y + 38), (room.IsComplete ? new Color(60, 120, 40) : Game1.textColor) * 0.7f,
                0f, Vector2.Zero, 0.8f, SpriteEffects.None, 1f);
            int barW = NameColumn - 30;
            b.Draw(Game1.staminaRect, new Rectangle(left, y + 66, barW, 8), Color.Black * 0.2f);
            b.Draw(Game1.staminaRect, new Rectangle(left, y + 66, (int)(barW * room.Progress), 8), new Color(92, 168, 60));
        }

        foreach (var icon in slot.Icons)
        {
            if (!Visible(icon.Rect.Y, icon.Rect.Height))
                continue;
            var r = ToScreen(icon.Rect);
            var bundle = icon.Bundle;

            // Same sprite the game's bundle menu uses: idle frame, or the finished frame for complete bundles.
            int sx = bundle.Color * 256 % 512 + 16 * (bundle.IsComplete ? 15 : 1);
            int sy = 244 + bundle.Color * 256 / 512 * 16;
            b.Draw(junimoNote, r, new Rectangle(sx, sy, 16, 16), bundle.IsComplete ? Color.White * 0.8f : Color.White);

            if (bundle.Index == selected)
                Outline(b, r, Game1.textColor, 3);
            if (bundle.HasUseful)
                b.Draw(Game1.staminaRect, new Rectangle(r.Right - 14, r.Top + 2, 12, 12), new Color(40, 160, 40));
        }
    }

    private void DrawCard(SpriteBatch b, RoomSlot slot, int left)
    {
        var bundle = slot.Open!;
        int cardTop = slot.CardY;

        // Background and border, drawn only for the part in view.
        int visTop = Math.Max(cardTop, scroll), visBottom = Math.Min(cardTop + slot.CardHeight, scroll + ViewHeight);
        if (visBottom > visTop)
        {
            var bg = new Rectangle(left, ContentTop + visTop - scroll, InnerWidth, visBottom - visTop);
            b.Draw(Game1.staminaRect, bg, Color.White * 0.3f);
            Outline(b, bg, new Color(91, 43, 11) * 0.4f, 2);
        }

        if (Visible(cardTop + CardPad, 32))
        {
            var pos = new Vector2(left + CardPad, ContentTop + cardTop + CardPad - scroll);
            b.DrawString(Game1.smallFont, bundle.Name, pos, Game1.textColor);
            float nameW = Game1.smallFont.MeasureString(bundle.Name + "  ").X;
            b.DrawString(Game1.smallFont, "- " + bundle.Status, pos + new Vector2(nameW, 0),
                bundle.IsComplete ? new Color(60, 120, 40) : Game1.textColor * 0.7f);
        }

        int cols = ItemColumns;
        for (int i = 0; i < bundle.Items.Count; i++)
        {
            int rowY = cardTop + CardPad + CardTitleHeight + i / cols * ItemRowHeight;
            if (!Visible(rowY, 32))
                continue;
            var item = bundle.Items[i];
            int x = left + CardPad + i % cols * ItemColumnWidth;
            int y = ContentTop + rowY - scroll;

            // drawInMenu centres a 32px icon (scale 0.5) at location + 32.
            if (GameReader.IconItemId(item.Item) is { } iconId)
                Icon(iconId).drawInMenu(b, new Vector2(x - 16, y - 14), 0.5f, item.Donated ? 0.4f : 1f, 0.9f, StackDrawType.Hide, Color.White, false);

            var color = item.Useful ? new Color(40, 140, 40) : Game1.textColor * (item.Donated ? 0.4f : 0.9f);
            string text = (item.Useful ? "> " : "") + item.Text;
            var textPos = new Vector2(x + 40, y);
            b.DrawString(Game1.smallFont, text, textPos, color);
            if (item.Donated)
            {
                float w = Game1.smallFont.MeasureString(text).X;
                b.Draw(Game1.staminaRect, new Rectangle((int)textPos.X, y + 16, (int)w, 2), Game1.textColor * 0.4f);
            }
        }
    }

    private static void Outline(SpriteBatch b, Rectangle r, Color c, int t)
    {
        b.Draw(Game1.staminaRect, new Rectangle(r.X - t, r.Y - t, r.Width + t * 2, t), c);
        b.Draw(Game1.staminaRect, new Rectangle(r.X - t, r.Bottom, r.Width + t * 2, t), c);
        b.Draw(Game1.staminaRect, new Rectangle(r.X - t, r.Y, t, r.Height), c);
        b.Draw(Game1.staminaRect, new Rectangle(r.Right, r.Y, t, r.Height), c);
    }

    private Item Icon(string qualifiedId)
    {
        if (!icons.TryGetValue(qualifiedId, out var icon))
            icons[qualifiedId] = icon = ItemRegistry.Create(qualifiedId, allowNull: true) ?? ItemRegistry.Create("(O)0");
        return icon;
    }
}
