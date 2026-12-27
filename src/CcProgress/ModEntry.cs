using CcProgress.Core;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;

namespace CcProgress;

public sealed class ModEntry : Mod
{
    private ModConfig config = new();

    // Per screen, so each split-screen co-op player gets their own inventory highlights.
    private readonly PerScreen<CcSummary> summaryPerScreen = new(() => CcSummary.Empty);
    private readonly PerScreen<IReadOnlySet<NeedMatch>> usefulPerScreen = new(() => new HashSet<NeedMatch>());
    private CcSummary summary { get => summaryPerScreen.Value; set => summaryPerScreen.Value = value; }
    private IReadOnlySet<NeedMatch> useful { get => usefulPerScreen.Value; set => usefulPerScreen.Value = value; }

    public override void Entry(IModHelper helper)
    {
        config = helper.ReadConfig<ModConfig>();

        helper.Events.GameLoop.SaveLoaded += (_, _) => Refresh();
        helper.Events.GameLoop.DayStarted += (_, _) => Refresh();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => { summaryPerScreen.ResetAllScreens(); usefulPerScreen.ResetAllScreens(); };
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.Display.RenderedHud += OnRenderedHud;
        helper.Events.Input.ButtonsChanged += OnButtonsChanged;

        Monitor.Log("CC Progress loaded", LogLevel.Info);
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (Context.IsWorldReady && e.IsMultipleOf(60))
            Refresh();
    }

    private void Refresh()
    {
        try
        {
            summary = GameReader.Read();
            useful = GameReader.ReadUseful(summary);
        }
        catch (Exception ex)
        {
            Monitor.LogOnce($"Couldn't read Community Centre progress: {ex}", LogLevel.Warn);
            summary = CcSummary.Empty;
            useful = new HashSet<NeedMatch>();
        }
    }

    private void OnButtonsChanged(object? sender, ButtonsChangedEventArgs e)
    {
        if (!config.ToggleKey.JustPressed())
            return;

        if (Game1.activeClickableMenu is ProgressMenu menu)
        {
            menu.exitThisMenu();
            Helper.Input.SuppressActiveKeybinds(config.ToggleKey);
        }
        else if (Context.IsPlayerFree && Game1.activeClickableMenu == null)
        {
            Refresh();
            if (summary.State == SummaryState.NoSave)
                return;
            Game1.activeClickableMenu = new ProgressMenu(summary, useful);
            Helper.Input.SuppressActiveKeybinds(config.ToggleKey);
        }
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (config.ShowHudLine && summary.State == SummaryState.InProgress && !Game1.eventUp)
            HudLine.Draw(e.SpriteBatch, summary, InventoryMatcher.CarryingDonatable(summary, useful), HudText.KeyLabel(config.ToggleKey.ToString()));
    }
}
