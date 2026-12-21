using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using SentinelCore.UI;
using SentinelHUD.Core;

namespace SentinelHUD.UI;

public sealed partial class ConfigurationWindow
{
    private static readonly ObsidianPage[] ObsidianPages =
    [
        new(0, "General", ObsidianIcon.Gear),
        new(1, "HUD Elements", ObsidianIcon.Grid),
        new(2, "Awareness", ObsidianIcon.Target),
        new(3, "Systems", ObsidianIcon.Picture),
        new(4, "Plugins", ObsidianIcon.Plug, true),
        new(5, "Appearance", ObsidianIcon.Brush),
        new(6, "Diagnostics", ObsidianIcon.Pulse),
    ];

    private static readonly SentinelHudModernContentPage[] ElementPages =
    [
        SentinelHudModernContentPage.Player, SentinelHudModernContentPage.Target,
        SentinelHudModernContentPage.FocusTarget, SentinelHudModernContentPage.TargetOfTarget,
        SentinelHudModernContentPage.CurrencyTracker, SentinelHudModernContentPage.Layout,
    ];
    private static readonly SentinelHudModernContentPage[] AwarenessPages =
    [
        SentinelHudModernContentPage.Awareness, SentinelHudModernContentPage.EncounterAwareness,
    ];

    private readonly ObsidianFonts fonts;
    private readonly Action<int> selectObsidianPage;
    private readonly Action<ObsidianCanvas> drawObsidianPage;
    private readonly Action saveDesign;
    private ObsidianStyle.Scope obsidianStyle;
    private bool obsidianActive;
    private float ControlScale => obsidianActive ? ObsidianStyle.Scale : ImGuiHelpers.GlobalScale;

    private void PopObsidian()
    {
        obsidianStyle.Dispose();
        obsidianStyle = default;
    }

    private void DrawObsidianShell()
    {
        var config = configuration.Current;
        var scale = ImGuiHelpers.GlobalScale;
        modernWindowState.ObserveFrame(ImGui.GetWindowSize() / scale);
        modernShellState.Motion.BeginFrame(ImGui.GetIO().DeltaTime,
            config.Design.ReducedMotion || pluginInterface.UiBuilder.ShouldUseReducedMotion);

        // Navigation state also remembers the last secondary tab on a theme switch.
        var selected = 0;
        var id = modernNavigation.PrimaryPageId;
        for (var i = 0; i < ModernPrimaryNavigation.Length; i++)
            if (ModernPrimaryNavigation[i].Id == id)
                selected = i;

        var status = !config.Enabled ? "HUD disabled" : config.Locked ? "HUD locked" : "Edit mode";
        var signal = new ObsidianSignal(status, config.Enabled && config.Locked ? Obsidian.Mint : Obsidian.Gold,
            !config.Enabled ? "Enable Sentinel HUD on General." :
            config.Locked ? "Configured actor interactions are active." : "Editing suspends targeting interactions.");
        ObsidianWindow.Draw("Sentinel HUD", scale, config.Design, Opacity, modernWindowState.IsMinimized,
            requestModernCollapse, requestModernClose, status, ObsidianPages, selected, selectObsidianPage,
            [signal], drawObsidianPage);
    }

    private void DrawObsidianPage(ObsidianCanvas canvas)
    {
        var (title, description) = GetModernPageMetadata(modernNavigation.ContentPage);
        canvas.Text(title, 5, 40, 35, canvas.Width - 10, bold: true);
        if (modernNavigation.ContentPage == SentinelHudModernContentPage.General)
        {
            DrawObsidianGeneral(canvas);
            return;
        }
        canvas.Cursor(0, 77);
        ImGui.PushTextWrapPos();
        try { ImGui.TextDisabled(description); }
        finally { ImGui.PopTextWrapPos(); }
        ImGui.Spacing();

        if (modernNavigation.PrimaryPage is SentinelHudModernPrimaryPage.Hud or SentinelHudModernPrimaryPage.Awareness)
        {
            var pages = modernNavigation.PrimaryPage == SentinelHudModernPrimaryPage.Hud ? ElementPages : AwarenessPages;
            ImGui.SetNextItemWidth(-1);
            if (ImGui.BeginCombo("##HUD.Page", title))
            {
                try
                {
                    foreach (var page in pages)
                    {
                        var selected = modernNavigation.ContentPage == page;
                        if (ImGui.Selectable(GetModernPageMetadata(page).Title, selected))
                            modernNavigation.SelectContent(page);
                        if (selected)
                            ImGui.SetItemDefaultFocus();
                    }
                }
                finally { ImGui.EndCombo(); }
            }
        }
        ImGui.PushID((int)modernNavigation.ContentPage);
        try { DrawModernPage(); }
        finally { ImGui.PopID(); }
    }

    private void DrawObsidianGeneral(ObsidianCanvas page)
    {
        var config = configuration.Current;
        var wide = page.Width >= 900;
        var width = wide ? (page.Width - 18) / 2 : page.Width;
        const float height = 391;
        var global = page.At(0, 85, width, height);
        global.Card("Global HUD", ObsidianIcon.Tune);
        if (Toggle(global, "Enable Sentinel HUD", 89, config.Enabled))
            Update(c => c.Enabled = !c.Enabled);
        if (Toggle(global, "Lock HUD", 143, config.Locked))
        {
            Update(c => c.Locked = !c.Locked);
            renderer.RequestRepositionAll();
        }
        if (Toggle(global, "Respect native windows", 197, config.RespectNativeWindows,
                "Native menus cover only overlapping HUD graphics and input regions."))
            Update(c => c.RespectNativeWindows = !c.RespectNativeWindows);

        DrawSlider(global, "Global scale", 261, drawGlobalScaleControl,
            "Scales all HUD modules without changing their saved anchors.");
        DrawSlider(global, "Global opacity", 339, drawGlobalOpacityControl,
            "Adjusts all HUD modules while preserving individual opacity settings.");

        var elements = page.At(wide ? width + 18 : 0, wide ? 85 : global.Height + 103, width, height);
        elements.Card("HUD elements", ObsidianIcon.Grid);
        DrawElement(elements, 0, config.Player.Enabled);
        DrawElement(elements, 1, config.Target.Enabled);
        DrawElement(elements, 2, config.FocusTarget.Enabled);
        DrawElement(elements, 3, config.TargetOfTarget.Enabled);
        DrawElement(elements, 4, config.CurrencyTracker.Enabled);
        DrawElement(elements, 5, null);

        var mode = page.At(0, (wide ? 103 : height + 121) + height, page.Width, 169);
        mode.Card("Interaction mode", ObsidianIcon.Target, reserve: 157);
        var state = !config.Enabled ? "Disabled" : config.Locked ? "Locked" : "Editing";
        mode.Pill(state, mode.Width - 158, 12, 134, 37,
            config.Enabled && config.Locked ? Obsidian.Mint : Obsidian.Gold, dot: true);
        mode.Text(!config.Enabled ? "Enable Sentinel HUD to show your configured modules." :
            config.Locked ? "Configured targeting interactions are active." : "Drag modules to move them. Drag edges or corners to resize.",
            24, 93, 22, mode.Width - 48);
        mode.Text(!config.Enabled ? "Your saved layout and module settings are preserved." :
            config.Locked ? "Unrelated HUD space remains click-through. Unlock the HUD to edit it." :
            "Actor targeting is suspended while editing. Lock the HUD to finish.",
            24, 132, 20, mode.Width - 48, Obsidian.Silver);
        var pins = page.At(0, (wide ? 103 : height + 121) + height + 186, page.Width, 125);
        pins.Card("Sentinel Goals", ObsidianIcon.Target);
        if (Toggle(pins, "Show pinned goals", 91, config.ShowGoalPins,
            "Turn on sharing in Sentinel Goals under Tracking. Up to two pins appear at the top of the screen."))
            Update(c => c.ShowGoalPins = !c.ShowGoalPins);
        pins.Finish();
    }

    private static bool Toggle(ObsidianCanvas card, string label, float y, bool enabled, string? hint = null)
    {
        card.Text(label, 24, y, 22, card.Width - 109);
        card.Toggle(card.Width - 74, y, enabled);
        card.Line(22, y + 27, card.Width - 22, y + 27);
        return card.Hit(label, 12, y - 25, card.Width - 24, 50, hint);
    }

    private static void DrawSlider(ObsidianCanvas card, string label, float y, Action draw, string hint)
    {
        var width = card.Width * .5f;
        card.Text(label, 24, y, 22, card.Width - width - 60);
        card.Cursor(card.Width - width - 24, y - ImGui.GetFrameHeight() / (2 * card.Scale));
        ImGui.SetNextItemWidth(width * card.Scale);
        draw();
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(hint);
    }

    private void DrawElement(ObsidianCanvas card, int index, bool? enabled)
    {
        var page = ElementPages[index];
        var label = GetModernPageMetadata(page).Title;
        var y = 89 + 54 * index;
        if (index > 0)
            card.Line(22, y - 27, card.Width - 22, y - 27);
        card.Text(label, 24, y, 22, card.Width - 178);
        card.Text(enabled switch { true => "On", false => "Off", _ => "Edit" },
            card.Width - 147, y, 20, 84, enabled == true ? Obsidian.Mint : Obsidian.Silver, align: 1);
        card.Icon(ObsidianIcon.Right, card.Width - 31, y, 19);
        if (!card.Hit(label, 12, y - 25, card.Width - 24, 50))
            return;
        SelectModernPrimaryPage(SentinelHudModernNavigationState.HudId);
        modernNavigation.SelectContent(page);
    }

    private void DrawThemeSelector()
    {
        var theme = Appearance.Resolve((int)configuration.Current.Appearance.ConfigurationTheme);
        if (!ObsidianStyle.SelectTheme(ref theme))
            return;
        Update(c => c.Appearance.ConfigurationTheme = (ConfigurationWindowTheme)theme);
        configuration.SaveNow();
    }

    private void DrawObsidianSettings()
    {
        var design = configuration.Current.Design;
        design.DrawTextSize(saveDesign);
        DrawToggle("Icons only in sidebar", design.IconRail, value => Update(c => c.Design.IconRail = value));
        DrawToggle("Reduced motion", design.ReducedMotion, value => Update(c => c.Design.ReducedMotion = value));
    }

    private void SaveDesign() => configuration.SaveNow();
}
