using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using SentinelCore.Configuration;
using SentinelCore.Diagnostics;
using SentinelCore.UI;
using SentinelHUD.Core;
using SentinelHUD.Persistence;
using SentinelHUD.Services;

namespace SentinelHUD.UI;

public sealed partial class ConfigurationWindow : Window, IDisposable
{
    private static readonly string[] HighlightModes = ["Off", "Always", "Combat Only", "Duty Only"];
    private static readonly string[] HighlightColours = ["Yellow", "Green", "Blue", "White", "Custom"];
    private static readonly string[] DangerColours = ["Red", "Orange", "Yellow", "Custom"];
    private static readonly string[] MarkerStyles = ["Ground Projected", "Camera Facing"];
    private static readonly string[] ModuleNames = ["Player", "Target", "Focus Target", "Target of Target", "Targeting Me Counter", "Player Cast", "Target Cast", "Currency Tracker"];
    private static readonly string[] ArcValueFormats = ["Current + Total", "Current Only"];
    private static readonly string[] CurrencyOrientations = ["Horizontal / Wrap", "Vertical"];
    private static readonly string[] CurrencyAlignments = ["Left", "Right"];
    private static readonly string[] EncounterRoles = ["Danger", "Warning", "Safe", "Friendly", "Target", "Objective"];
    private static readonly string[] EncounterPresets = ["Choose preset...", "Red", "Orange", "Yellow", "Green", "Blue", "Purple", "Pink"];
    private static readonly string[] BarStyles = ["Standard", "Curved / Arc"];
    private static readonly string[] ArcOrientations = ["Auto / mirrored", "Left side", "Right side"];
    private static readonly string[] ClickableAreas = ["Whole module", "Header / name only"];
    private static readonly string[] ModuleVisibilityModes = ["Always", "Combat Only", "Duty Only", "Combat or Duty"];
    private static readonly string[] ShieldModes = ["Off", "Text Only", "Bar Only", "Bar + Text"];
    private static readonly string[] MpModes = ["Off", "Text Only", "Bar Only", "Bar + Text"];
    private static readonly string[] HpColourModes = ["Static / Role-Based", "Health-State Gradient"];
    private static readonly string[] TextAlignments = ["Left", "Center", "Right"];
    private static readonly string[] NumberFormats = ["Full", "Compact"];
    private static readonly string[] NativeOverlayModes = ["Off", "Always", "Combat Only"];
    private static readonly string[] NativeOverlayFormats = ["Current / Maximum", "Percentage", "Current / Maximum + Percentage"];
    private static readonly string[] PvPThreatVisibilityModes = ["All PvP Duties", "Frontline Only"];
    private static readonly SentinelModernNavItem[] ModernPrimaryNavigation =
    [
        new(SentinelHudModernNavigationState.GeneralId, null, "General")
        {
            DrawIcon = static context => DrawModernNavigationIcon(FontAwesomeIcon.Cog, context),
        },
        new(SentinelHudModernNavigationState.HudId, null, "HUD Elements")
        {
            DrawIcon = static context => DrawModernNavigationIcon(FontAwesomeIcon.Desktop, context),
        },
        new(SentinelHudModernNavigationState.AwarenessId, null, "Awareness")
        {
            DrawIcon = static context => DrawModernNavigationIcon(FontAwesomeIcon.Eye, context),
        },
        new(SentinelHudModernNavigationState.SystemsId, null, "Systems")
        {
            DrawIcon = static context => DrawModernNavigationIcon(FontAwesomeIcon.Tools, context),
        },
        new(SentinelHudModernNavigationState.PluginsId, null, "Plugins")
        {
            DrawIcon = static context => DrawModernNavigationIcon(FontAwesomeIcon.Plug, context),
        },
        new(SentinelHudModernNavigationState.AppearanceId, null, "Appearance")
        {
            DrawIcon = static context => DrawModernNavigationIcon(FontAwesomeIcon.Palette, context),
        },
        new(SentinelHudModernNavigationState.DiagnosticsId, null, "Diagnostics")
        {
            DrawIcon = static context => DrawModernNavigationIcon(FontAwesomeIcon.Bug, context),
        },
    ];

    private static readonly Vector2 ClassicMinimumWindowSize = new(720f, 560f);
    private readonly ConfigurationCoordinator<Configuration> configuration;
    private readonly HudRenderer renderer;
    private readonly SentinelEcosystemStatusService ecosystemStatus;
    private readonly CompanionCards companionCards;
    private string? companionError;
    private readonly DiagnosticBuffer diagnostics;
    private readonly ResilientConfigurationStore configurationStore;
    private readonly IDalamudPluginInterface pluginInterface;
    private readonly SentinelModernStyleScope modernStyle = new();
    private readonly SentinelModernAppShellState modernShellState = new();
    private readonly SentinelHudModernNavigationState modernNavigation = new();
    private readonly SentinelHudModernWindowState modernWindowState;
    private readonly Action<string> selectModernPrimaryPage;
    private readonly Action drawModernPage;
    private readonly Action drawModernSecondaryNavigation;
    private readonly Action drawModernActionDock;
    private readonly Action requestModernCollapse;
    private readonly Action requestModernClose;
    private readonly Action<SentinelModernIconDrawContext> drawModernPluginIcon;
    private readonly Action drawGlobalScaleControl;
    private readonly Action drawGlobalOpacityControl;
    private readonly Action drawHudModeStatusControl;
    private readonly ImGuiWindowFlags classicWindowFlags;
    private SentinelWindowOpacity.ForegroundScope classicOpacity;
    private SentinelWindowOpacity Opacity => new(configuration.Current.Appearance.WindowOpacity,
        value => Update(c => c.Appearance.WindowOpacity = value), () => configuration.SaveNow());
    private int selectedLayoutModule;
    private string currencySearch = string.Empty;
    private bool modernThemeActive;
    private IDisposable? activeClassicStyleScope;
    private bool disposed;
    private readonly Dictionary<string, (float Width, float FontSize, float TextWidth, string Text)> wrappedLabels = new();

    public ConfigurationWindow(
        ConfigurationCoordinator<Configuration> configuration,
        HudRenderer renderer,
        SentinelEcosystemStatusService ecosystemStatus,
        DiagnosticBuffer diagnostics,
        ResilientConfigurationStore configurationStore,
        IDalamudPluginInterface pluginInterface)
        : base("Sentinel HUD Configuration##SentinelHUD-Configuration")
    {
        this.configuration = configuration;
        modernWindowState = new SentinelHudModernWindowState(configuration.Current.Appearance.ModernWindow,
            SentinelModernAppLayoutOptions.Compact.HeaderHeight);
        this.renderer = renderer;
        this.ecosystemStatus = ecosystemStatus;
        companionCards = new CompanionCards(OpenCompanion);
        this.diagnostics = diagnostics;
        this.configurationStore = configurationStore;
        this.pluginInterface = pluginInterface;
        fonts = new ObsidianFonts(pluginInterface);
        drawObsidianPage = DrawObsidianPage;
        selectObsidianPage = id => SelectModernPrimaryPage(ModernPrimaryNavigation[id].Id);
        saveDesign = SaveDesign;
        selectModernPrimaryPage = SelectModernPrimaryPage;
        drawModernPage = DrawModernPage;
        drawModernSecondaryNavigation = DrawModernSecondaryNavigation;
        drawModernActionDock = DrawModernActionDock;
        requestModernCollapse = RequestModernCollapse;
        requestModernClose = RequestModernClose;
        var pluginDirectory = pluginInterface.AssemblyLocation?.DirectoryName;
        var crest = new SentinelPluginCrest(Plugin.TextureProvider, pluginDirectory is null ? string.Empty : Path.Combine(pluginDirectory, "assets", "icon.png"));
        drawModernPluginIcon = context => crest.Draw(context, DrawModernPluginIcon);
        drawGlobalScaleControl = DrawGlobalScaleControl;
        drawGlobalOpacityControl = DrawGlobalOpacityControl;
        drawHudModeStatusControl = DrawHudModeStatusControl;
        classicWindowFlags = Flags;
        Size = new Vector2(920f, 720f);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = ClassicMinimumWindowSize };
    }

    public override void PreDraw()
    {
        activeClassicStyleScope?.Dispose();
        activeClassicStyleScope = null;
        modernStyle.Pop();
        PopObsidian();
        var theme = (ConfigurationWindowTheme)Appearance.Resolve((int)configuration.Current.Appearance.ConfigurationTheme);
        obsidianActive = theme == ConfigurationWindowTheme.Obsidian;
        modernThemeActive = obsidianActive || theme == ConfigurationWindowTheme.SentinelModern;
        if (!modernThemeActive && modernWindowState.IsMinimized)
        {
            modernWindowState.Expand();
            PersistModernWindow();
        }
        SentinelWindowOpacity.Prepare(configuration.Current.Appearance.WindowOpacity, modernThemeActive);
        ModernWindowPresentation.Prepare(this, modernWindowState, modernThemeActive,
            classicWindowFlags, ClassicMinimumWindowSize);
        if (modernThemeActive)
        {
            if (obsidianActive)
            {
                Flags |= ImGuiWindowFlags.NoBackground;
                if (!modernWindowState.IsMinimized)
                {
                    var height = MathF.Max(320f, (ImGui.GetMainViewport().WorkSize.Y - 20f) / ImGuiHelpers.GlobalScale);
                    if (SizeCondition == ImGuiCond.FirstUseEver)
                        Size = new Vector2(920f, MathF.Min(height, 720f));
                    SizeConstraints = new WindowSizeConstraints
                    {
                        MinimumSize = new Vector2(720f, MathF.Min(height, 560f)),
                        MaximumSize = new Vector2(float.MaxValue),
                    };
                }
                obsidianStyle = ObsidianStyle.Push(configuration.Current.Design, fonts);
            }
            modernStyle.PushAppShell(ControlScale);
        }
        else
        {
            activeClassicStyleScope = SentinelStyleScope.PushWindow();
            classicOpacity = SentinelWindowOpacity.PushForeground(configuration.Current.Appearance.WindowOpacity);
        }
    }

    public override void PostDraw()
    {
        classicOpacity.Dispose();
        classicOpacity = default;
        modernStyle.Pop();
        PopObsidian();
        activeClassicStyleScope?.Dispose();
        activeClassicStyleScope = null;
    }

    public override void Draw()
    {
        if (modernThemeActive)
        {
            if (obsidianActive)
                DrawObsidianShell();
            else
                DrawModernShell();
            return;
        }

        DrawClassicShell();
    }

    private void DrawClassicShell()
    {
        Opacity.DrawClassic(ImGuiHelpers.GlobalScale);
        DrawSectionHeader("Sentinel HUD");
        ImGui.TextDisabled("Modular enhancements for the native FFXIV HUD");
        DrawThemeSelector();
        ImGui.Spacing();
        if (!ImGui.BeginTabBar("SentinelHUD-SettingsTabs"))
            return;
        try
        {
            DrawTab("General", DrawGeneral);
            DrawTab("Player", DrawPlayer);
            DrawTab("Target", DrawTarget);
            DrawTab("Focus Target", DrawFocusTarget);
            DrawTab("Target-of-Target", DrawTargetOfTarget);
            DrawTab("Currency Tracker", DrawCurrencyTracker);
            DrawTab("Awareness", DrawAwareness);
            DrawTab("Encounter Awareness", DrawEncounterAwareness);
            DrawTab("Camera", DrawCamera);
            DrawTab("Appearance", DrawAppearance);
            DrawTab("Layout", DrawLayout);
            DrawTab("Diagnostics", DrawDiagnostics);
        }
        finally
        {
            ImGui.EndTabBar();
        }
    }

    private void DrawModernShell()
    {
        var page = modernNavigation.ContentPage;
        var (title, _) = GetModernPageMetadata(page);
        var locked = configuration.Current.Locked;
        var options = new SentinelModernAppShellOptions(
            "SentinelHUD.Modern2",
            "Sentinel HUD",
            modernNavigation.PrimaryPageId)
        {
            DrawPluginIcon = drawModernPluginIcon,
            WindowOpacity = Opacity,
            CanvasOpacity = SentinelWindowOpacity.Normalize(configuration.Current.Appearance.WindowOpacity),
            ContextLabel = title,
            Status = new SentinelModernStatusPillOptions(
                locked ? "HUD LOCKED" : "EDIT MODE",
                locked ? SentinelModernPillTone.Ready : SentinelModernPillTone.Warning)
            {
                Tooltip = locked
                    ? "Gameplay mode; configured actor interactions are active."
                    : "Visual editor active; targeting interactions are suspended.",
            },
            Scale = ImGuiHelpers.GlobalScale,
            DeltaTime = ImGui.GetIO().DeltaTime,
            ReducedMotion = pluginInterface.UiBuilder.ShouldUseReducedMotion,
            AmbientIntensity = 0.9f,
            SurfaceStyle = SentinelModernAppSurfaceStyle.Unified,
            EnableWindowDragging = true,
            RequestCollapse = requestModernCollapse,
            RequestClose = requestModernClose,
        };

        ModernWindowPresentation.DrawShell(
            options,
            modernWindowState,
            modernShellState,
            ModernPrimaryNavigation,
            selectModernPrimaryPage,
            drawModernPage,
            modernNavigation.HasSecondaryNavigation ? drawModernSecondaryNavigation : null,
            page == SentinelHudModernContentPage.Appearance ? drawModernActionDock : null);
    }

    private void DrawModernPage()
    {
        var page = modernNavigation.ContentPage;
        var (title, description) = GetModernPageMetadata(page);
        if (!obsidianActive)
        {
            SentinelModernUi.PageHeading(title, description);
            ImGui.Spacing();
        }

        switch (page)
        {
            case SentinelHudModernContentPage.General: DrawModernGeneral(); break;
            case SentinelHudModernContentPage.Player: DrawPlayer(); break;
            case SentinelHudModernContentPage.Target: DrawTarget(); break;
            case SentinelHudModernContentPage.FocusTarget: DrawFocusTarget(); break;
            case SentinelHudModernContentPage.TargetOfTarget: DrawTargetOfTarget(); break;
            case SentinelHudModernContentPage.CurrencyTracker: DrawCurrencyTracker(); break;
            case SentinelHudModernContentPage.Layout: DrawLayout(); break;
            case SentinelHudModernContentPage.Awareness: DrawAwareness(); break;
            case SentinelHudModernContentPage.EncounterAwareness: DrawEncounterAwareness(); break;
            case SentinelHudModernContentPage.Camera: DrawCamera(); break;
            case SentinelHudModernContentPage.Convenience: DrawCamera(); break;
            case SentinelHudModernContentPage.Appearance: DrawAppearance(); break;
            case SentinelHudModernContentPage.Diagnostics: DrawDiagnostics(); break;
            case SentinelHudModernContentPage.Plugins: DrawPlugins(); break;
        }
    }

    private void DrawModernSecondaryNavigation()
    {
        switch (modernNavigation.PrimaryPage)
        {
            case SentinelHudModernPrimaryPage.Hud:
                SentinelModernSecondaryNavigation.GroupLabel("HUD Elements");
                DrawModernSecondaryItem(SentinelHudModernContentPage.Player, "Player");
                DrawModernSecondaryItem(SentinelHudModernContentPage.Target, "Target");
                DrawModernSecondaryItem(SentinelHudModernContentPage.FocusTarget, "Focus Target");
                DrawModernSecondaryItem(SentinelHudModernContentPage.TargetOfTarget, "Target-of-Target");
                DrawModernSecondaryItem(SentinelHudModernContentPage.CurrencyTracker, "Currency Tracker");
                ImGui.Spacing();
                SentinelModernSecondaryNavigation.GroupLabel("Tools");
                DrawModernSecondaryItem(SentinelHudModernContentPage.Layout, "Layout");
                break;

            case SentinelHudModernPrimaryPage.Awareness:
                SentinelModernSecondaryNavigation.GroupLabel("Personal");
                DrawModernSecondaryItem(SentinelHudModernContentPage.Awareness, "Awareness");
                ImGui.Spacing();
                SentinelModernSecondaryNavigation.GroupLabel("Encounter");
                DrawModernSecondaryItem(
                    SentinelHudModernContentPage.EncounterAwareness,
                    "Encounter Awareness");
                break;

            case SentinelHudModernPrimaryPage.Systems:
                SentinelModernSecondaryNavigation.GroupLabel("Systems");
                DrawModernSecondaryItem(SentinelHudModernContentPage.Camera, "Camera");
                break;
        }
    }

    private void DrawModernSecondaryItem(SentinelHudModernContentPage page, string label)
    {
        if (SentinelModernSecondaryNavigation.Item(
                $"SentinelHUD.Secondary.{page}",
                label,
                modernNavigation.ContentPage == page,
                modernShellState.Motion,
                ImGuiHelpers.GlobalScale))
            modernNavigation.SelectContent(page);
    }

    private void DrawModernActionDock()
    {
        SentinelModernActionDock.Status("Sentinel Modern 2 is active");
        ImGui.SameLine();
        if (SentinelModernActionDock.PrimaryButton(
                "SentinelHUD.UseClassic",
                "Use Classic Theme",
                new Vector2(190f * ImGuiHelpers.GlobalScale, 0f),
                ImGuiHelpers.GlobalScale))
        {
            Appearance.ChooseLocal((int)ConfigurationWindowTheme.Classic);
            Update(c => c.Appearance.ConfigurationTheme = ConfigurationWindowTheme.Classic);
        }
    }

    private void DrawModernGeneral()
    {
        var scale = ControlScale;
        SentinelModernUi.SectionHeader("Global HUD");
        DrawToggle("Enable Sentinel HUD", configuration.Current.Enabled, value => Update(c => c.Enabled = value));
        if (DrawToggle("Lock HUD", configuration.Current.Locked, value => Update(c => c.SetHudLock(value))))
            renderer.RequestRepositionAll();
        DrawToggle("Respect Native Windows", configuration.Current.RespectNativeWindows,
            value => Update(c => c.RespectNativeWindows = value));
        DrawMutedText("Native menus cover only overlapping HUD graphics and input regions. Configuration stays a normal plugin window.");

        DrawResponsiveSettingsRow(
            "SentinelHUD.GlobalScale",
            "Global scale",
            "Scales all Sentinel HUD modules without changing their saved anchors.",
            drawGlobalScaleControl,
            scale: scale);
        DrawResponsiveSettingsRow(
            "SentinelHUD.GlobalOpacity",
            "Global opacity",
            "Applies a shared opacity multiplier while retaining module appearance values.",
            drawGlobalOpacityControl,
            scale: scale);
        DrawResponsiveSettingsRow(
            "SentinelHUD.InteractionMode",
            "Interaction mode",
            configuration.Current.Locked
                ? "Gameplay mode is active. Enabled actor regions use the configured targeting interactions; unrelated HUD space remains click-through."
                : "Visual editing is active. Drag modules to move them and use their edges or corners to resize them. Actor actions are suspended while editing.",
            drawHudModeStatusControl,
            controlWidth: 130f,
            scale: scale);
        SentinelModernUi.SectionHeader("Sentinel Goals");
        DrawGoalTracker();
    }

    private void DrawHudModeStatusControl()
        => SentinelModernStatusPill.Draw(
            new SentinelModernStatusPillOptions(
                configuration.Current.Locked ? "Locked" : "Editing",
                configuration.Current.Locked
                    ? SentinelModernPillTone.Ready
                    : SentinelModernPillTone.Warning),
            modernShellState.Motion,
            ControlScale);

    private void DrawGlobalScaleControl()
    {
        var value = configuration.Current.GlobalScale;
        if (!ImGui.SliderFloat("##GlobalScale", ref value, 0.65f, 1.75f, "%.2fx"))
            return;
        Update(c => c.GlobalScale = value);
        renderer.RequestRepositionAll();
    }

    private void DrawGlobalOpacityControl()
    {
        var value = configuration.Current.GlobalOpacity;
        if (OpacitySlider("##GlobalOpacity", ref value, 0.2f))
            Update(c => c.GlobalOpacity = value);
    }

    private void SelectModernPrimaryPage(string id)
    {
        if (modernNavigation.SelectPrimary(id)
            && string.Equals(id, SentinelHudModernNavigationState.PluginsId, StringComparison.Ordinal))
            ecosystemStatus.Refresh(force: true);
    }

    public void OpenAndExpand()
    {
        IsOpen = true;
        var wasMinimized = modernWindowState.IsMinimized;
        modernWindowState.Expand();
        if (wasMinimized)
            PersistModernWindow();
        ecosystemStatus.Refresh(force: true);
    }

    public void ToggleFromCommand()
    {
        if (!IsOpen || modernWindowState.IsMinimized)
        {
            OpenAndExpand();
            return;
        }

        IsOpen = false;
    }

    private void RequestModernCollapse()
    {
        if (modernWindowState.IsMinimized)
            modernWindowState.Expand();
        else
            modernWindowState.Minimize(SentinelModernAppLayoutOptions.Compact.HeaderHeight);
        PersistModernWindow();
    }

    private void PersistModernWindow()
    {
        Update(c => modernWindowState.SaveTo(c.Appearance.ModernWindow));
        configuration.SaveNow();
    }

    private void RequestModernClose() => IsOpen = false;

    private static void DrawModernPluginIcon(SentinelModernIconDrawContext context)
        => DrawFontAwesomeIcon(
            FontAwesomeIcon.ShieldAlt,
            context.DrawList,
            context.Minimum,
            context.Maximum,
            SentinelThemePalette.Text);

    private static void DrawModernNavigationIcon(
        FontAwesomeIcon icon,
        SentinelModernNavIconDrawContext context)
        => DrawFontAwesomeIcon(
            icon,
            context.DrawList,
            context.Minimum,
            context.Maximum,
            context.Colour);

    private static void DrawFontAwesomeIcon(
        FontAwesomeIcon icon,
        ImDrawListPtr drawList,
        Vector2 minimum,
        Vector2 maximum,
        Vector4 colour)
    {
        var glyph = icon.ToIconString();
        ImGui.PushFont(UiBuilder.IconFont);
        try
        {
            var size = ImGui.CalcTextSize(glyph);
            drawList.AddText(
                minimum + (((maximum - minimum) - size) * 0.5f),
                ImGui.GetColorU32(colour),
                glyph);
        }
        finally
        {
            ImGui.PopFont();
        }
    }

    private static (string Title, string Description) GetModernPageMetadata(
        SentinelHudModernContentPage page)
        => page switch
        {
            SentinelHudModernContentPage.General => ("General", "Global state, editing mode and shared HUD behaviour."),
            SentinelHudModernContentPage.Player => ("Player", "Choose exactly what your own compact actor panel displays."),
            SentinelHudModernContentPage.Target => ("Target", "Target data, casting information and native target-bar overlay."),
            SentinelHudModernContentPage.FocusTarget => ("Focus Target", "Focus information and the focus target's current target."),
            SentinelHudModernContentPage.TargetOfTarget => ("Target-of-Target", "A compact, independently positioned represented-actor panel."),
            SentinelHudModernContentPage.CurrencyTracker => ("Currency Tracker", "Selected currencies, live balances and game icons in one compact HUD module."),
            SentinelHudModernContentPage.Layout => ("Layout", "Visual editor, reset tools and appearance-copy actions."),
            SentinelHudModernContentPage.Awareness => ("Awareness", "Self visibility, true-position marker and incoming PvP attention."),
            SentinelHudModernContentPage.EncounterAwareness => ("Encounter Awareness", "Trusted hazard providers and exact-position danger feedback."),
            SentinelHudModernContentPage.Camera => ("Camera", "Optional extended third-person zoom with conflict-safe restoration."),
            SentinelHudModernContentPage.Convenience => ("Camera", "Extended camera zoom."),
            SentinelHudModernContentPage.Appearance => ("Appearance", "Sentinel presentation and shared bar-colour choices."),
            SentinelHudModernContentPage.Diagnostics => ("Diagnostics", "Live state and compact evidence for troubleshooting."),
            _ => ("Plugins", "Optional Sentinel companions detected through Dalamud's supported plugin interface."),
        };

    private void DrawPlugins()
    {
        ecosystemStatus.Refresh();
        SentinelModernUi.SectionHeader("SENTINEL ECOSYSTEM");
        companionCards.Draw(ecosystemStatus.Snapshot, ecosystemStatus.Current, ControlScale);
        if (companionError != null) ImGui.TextWrapped(companionError);
        DrawMutedText(ecosystemStatus.StateDescription);
    }

    private void OpenCompanion(SentinelPluginStatus status)
    {
        companionError = null;
        try
        {
            if (status.State != SentinelCompanionState.Enabled)
            {
                pluginInterface.OpenPluginInstallerTo(searchText: status.Definition.DisplayName);
                return;
            }
            // Recheck on click so a reload cannot route the action to a stale plugin object.
            var current = pluginInterface.InstalledPlugins.FirstOrDefault(p => p.IsLoaded &&
                string.Equals(p.InternalName, status.Definition.InternalName, StringComparison.OrdinalIgnoreCase));
            if (current != null && status.HasConfigUi && current.HasConfigUi) current.OpenConfigUi();
            else if (current != null && !status.HasConfigUi && current.HasMainUi) current.OpenMainUi();
            else
            {
                companionError = "The companion changed while opening it. Please try again.";
                ecosystemStatus.Refresh(force: true);
            }
        }
        catch (Exception)
        {
            companionError = "The companion window could not be opened.";
        }
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        activeClassicStyleScope?.Dispose();
        activeClassicStyleScope = null;
        modernStyle.Dispose();
        PopObsidian();
        fonts.Dispose();
        modernShellState.Dispose();
    }

    private void DrawGeneral()
    {
        var config = configuration.Current;
        DrawToggle("Enable Sentinel HUD", config.Enabled, value => Update(c => c.Enabled = value));
        if (DrawToggle("Lock HUD", config.Locked, value => Update(c => c.SetHudLock(value))))
            renderer.RequestRepositionAll();
        DrawToggle("Respect Native Windows", config.RespectNativeWindows,
            value => Update(c => c.RespectNativeWindows = value));

        var globalScale = config.GlobalScale;
        if (ImGui.SliderFloat("Global scale", ref globalScale, 0.65f, 1.75f, "%.2fx"))
        {
            Update(c => c.GlobalScale = globalScale);
            renderer.RequestRepositionAll();
        }
        var globalOpacity = config.GlobalOpacity;
        if (OpacitySlider("Global opacity", ref globalOpacity, 0.2f))
            Update(c => c.GlobalOpacity = globalOpacity);

        ImGui.Spacing();
        ImGui.TextWrapped(config.Locked
            ? "Gameplay mode is active. Enabled interaction regions use left-click to target and right-click for FFXIV's native actor menu; other HUD space remains click-through."
            : "Visual editing is active. Drag the panel body to move it, any edge to resize one axis, or a corner to resize width and bar height together. Actor actions are disabled.");
        ImGui.Separator();
        ImGui.TextUnformatted("Sentinel Goals");
        DrawGoalTracker();
    }

    private void DrawPlayer()
    {
        var config = configuration.Current.Player;
        DrawModuleVisibility(HudModuleKind.Player, config);
        if (!drawingInspector && ImGui.CollapsingHeader("Player bar diagnostics")) DrawBarStatus();
        DrawBarStyle(HudModuleKind.Player, config);
        DrawToggle("Show XP bar", config.ShowExperience, value => Update(c => c.Player.ShowExperience = value));
        if (config.ShowExperience)
            DrawMutedText("XP follows the player panel when the game reports a valid experience total. Choose colours and Prism links in Appearance.");
        if (config.BarStyle == HudBarStyle.Arc)
            DrawSeparateCastSettings(HudModuleKind.PlayerCast, configuration.Current.PlayerCast);
        if (OpenSection("Information"))
        {
            DrawToggle("Show character name", config.ShowName, value => Update(c => c.Player.ShowName = value));
            DrawToggle("Show job", config.ShowJob, value => Update(c => c.Player.ShowJob = value));
            DrawToggle("Show role", config.ShowRole, value => Update(c => c.Player.ShowRole = value));
            DrawToggle("Show level", config.ShowLevel, value => Update(c => c.Player.ShowLevel = value));
            DrawHpToggles(config.ShowCurrentHp, config.ShowMaximumHp, config.ShowHpPercentage,
                value => Update(c => c.Player.ShowCurrentHp = value),
                value => Update(c => c.Player.ShowMaximumHp = value),
                value => Update(c => c.Player.ShowHpPercentage = value));
            DrawMpMode(config.MpDisplay, value => Update(c => c.Player.MpDisplay = value));
            DrawShieldMode(config.ShieldDisplay, value => Update(c => c.Player.ShieldDisplay = value));
            if (config.BarStyle == HudBarStyle.Standard)
            {
                DrawToggle("Show cast name", config.ShowCastName,
                    value => Update(c => c.Player.ShowCastName = value));
                DrawToggle("Show cast bar", config.ShowCastBar,
                    value => Update(c => c.Player.ShowCastBar = value));
                DrawToggle("Show cast percentage", config.ShowCastPercentage,
                    value => Update(c => c.Player.ShowCastPercentage = value));
                DrawToggle("Show remaining cast time", config.ShowCastRemainingTime,
                    value => Update(c => c.Player.ShowCastRemainingTime = value));
            }
            DrawToggle("Show statuses (first five)", config.ShowStatuses,
                value => Update(c => c.Player.ShowStatuses = value));
        }
        DrawModuleSizeLayout(HudModuleKind.Player, config);
        DrawModuleAppearance(HudModuleKind.Player, config);
        if (config.BarStyle == HudBarStyle.Standard)
            DrawSeparateCastSettings(HudModuleKind.PlayerCast, configuration.Current.PlayerCast);
    }

    private void DrawTarget()
    {
        var config = configuration.Current.Target;
        DrawModuleVisibility(HudModuleKind.Target, config);
        DrawBarStyle(HudModuleKind.Target, config);
        if (config.BarStyle == HudBarStyle.Arc)
            DrawSeparateCastSettings(HudModuleKind.TargetCast, configuration.Current.TargetCast);
        if (OpenSection("Information"))
        {
            DrawToggle("Show target name", config.ShowName, value => Update(c => c.Target.ShowName = value));
            DrawToggle("Show job for player targets", config.ShowJob, value => Update(c => c.Target.ShowJob = value));
            DrawToggle("Show role for player targets", config.ShowRole, value => Update(c => c.Target.ShowRole = value));
            DrawToggle("Show level", config.ShowLevel, value => Update(c => c.Target.ShowLevel = value));
            DrawHpToggles(config.ShowCurrentHp, config.ShowMaximumHp, config.ShowHpPercentage,
                value => Update(c => c.Target.ShowCurrentHp = value),
                value => Update(c => c.Target.ShowMaximumHp = value),
                value => Update(c => c.Target.ShowHpPercentage = value));
            DrawMpMode(config.MpDisplay, value => Update(c => c.Target.MpDisplay = value));
            DrawToggle("Show distance", config.ShowDistance, value => Update(c => c.Target.ShowDistance = value));
            DrawShieldMode(config.ShieldDisplay, value => Update(c => c.Target.ShieldDisplay = value));
            if (config.BarStyle == HudBarStyle.Standard)
            {
                DrawToggle("Show cast name", config.ShowCastName, value => Update(c => c.Target.ShowCastName = value));
                DrawToggle("Show cast bar", config.ShowCastBar, value => Update(c => c.Target.ShowCastBar = value));
                DrawToggle("Show cast percentage", config.ShowCastPercentage,
                    value => Update(c => c.Target.ShowCastPercentage = value));
            }
            DrawToggle("Show statuses (first five)", config.ShowStatuses,
                value => Update(c => c.Target.ShowStatuses = value));
        }
        DrawModuleSizeLayout(HudModuleKind.Target, config);
        DrawModuleAppearance(HudModuleKind.Target, config);
        DrawNativeTargetOverlay(config.NativeHpOverlay);
        if (config.BarStyle == HudBarStyle.Standard)
            DrawSeparateCastSettings(HudModuleKind.TargetCast, configuration.Current.TargetCast);
    }

    private void DrawBarStyle(HudModuleKind kind, HudModuleConfiguration module)
    {
        if (!OpenSection("Bar style")) return;
        var style = (int)module.BarStyle;
        if (DrawComboSetting($"{kind}.BarStyle", "Layout style",
                "Standard keeps the existing rectangular layout. Arcs use a mirrored vertical bow.", ref style, BarStyles))
            Update(c => GetModule(c, kind).BarStyle = (HudBarStyle)style);
        if (module.BarStyle != HudBarStyle.Arc) return;
        var valueFormat = (int)module.ArcValueFormat;
        if (DrawComboSetting($"{kind}.ArcValueFormat", "Value format",
                "HP total sits above current HP; MP retains current/total. Current Only hides totals for both. Individual HP switches still apply.",
                ref valueFormat, ArcValueFormats))
            Update(c => GetModule(c, kind).ArcValueFormat = (ArcValueFormat)valueFormat);
        DrawToggle("Show resource percentages", module.ArcShowPercentages,
            value => Update(c => GetModule(c, kind).ArcShowPercentages = value));
        var textScale = module.ArcTextScale;
        if (DrawSliderSetting($"{kind}.ArcTextScale", "Curved bar text scale",
                "Resizes HP/MP values and percentages independently of the bars. Names and levels keep the module scale.",
                ref textScale, 0.5f, 2f, "%.2fx"))
            Update(c => GetModule(c, kind).ArcTextScale = textScale);
        var orientation = (int)module.ArcOrientation;
        if (DrawComboSetting($"{kind}.ArcOrientation", "Orientation",
                "Auto places the Player arc on the left and Target arc on the right.", ref orientation, ArcOrientations))
            Update(c => GetModule(c, kind).ArcOrientation = (ArcOrientation)orientation);
        var height = module.ArcHeight;
        if (DrawSliderSetting($"{kind}.ArcHeight", "Arc height", "Vertical editor edges also change this height.",
                ref height, ArcBarGeometry.MinimumHeight, ArcBarGeometry.MaximumHeight, "%.0f px"))
            Update(c => GetModule(c, kind).ArcHeight = height);
        DrawMutedText("Total HP sits upper outer; current HP and MP sit lower outer, with percentages lower inner. Orientation mirrors them. Width controls the footprint; Bar height controls tube thickness.");
        DrawMutedText("Arc mode never attaches casts. Enable the separate cast bar below to place it independently.");
        if (DrawActionButton("Place arc near centre"))
        {
            Update(c => GetModule(c, kind).Layout = new ModuleLayoutConfiguration
            {
                AnchorX = ArcBarGeometry.IsRight(module.ArcOrientation, kind) ? 0.64f : 0.36f,
                AnchorY = 0.42f,
            });
            renderer.RequestReposition(kind);
        }
    }

    private void DrawSeparateCastSettings(HudModuleKind kind, CastModuleConfiguration cast)
    {
        ImGui.PushID(kind.ToString());
        try
        {
            if (!OpenSection(kind == HudModuleKind.PlayerCast ? "Separate Player cast bar" : "Separate Target cast bar")) return;
            DrawMutedText("Enable for an independent cast module. Configure its position in the unlocked HUD; Layout also lists it separately. When enabled it replaces the Standard module's attached cast. Arc mode always keeps casts separate.");
            DrawMutedText("Player and Target casts have separate enable switches. Self-targeting can show the same cast in both; unlock to place them apart.");
            DrawToggle("Enable separate cast bar", cast.Enabled,
                value => Update(c => GetModule(c, kind).Enabled = value));
            if (!cast.Enabled) return;
            var visibility = (int)cast.Visibility;
            if (DrawComboSetting($"{kind}.Visibility", "Show when", "Visible only during a cast in gameplay; edit mode supplies a preview.",
                    ref visibility, ModuleVisibilityModes))
                Update(c => GetModule(c, kind).Visibility = (ModuleVisibilityCondition)visibility);
            DrawToggle("Show cast name", cast.ShowCastName,
                value => Update(c => ((CastModuleConfiguration)GetModule(c, kind)).ShowCastName = value));
            DrawToggle("Show cast bar", cast.ShowCastBar,
                value => Update(c => ((CastModuleConfiguration)GetModule(c, kind)).ShowCastBar = value));
            DrawToggle("Show cast percentage", cast.ShowCastPercentage,
                value => Update(c => ((CastModuleConfiguration)GetModule(c, kind)).ShowCastPercentage = value));
            DrawToggle("Show remaining cast time", cast.ShowCastRemainingTime,
                value => Update(c => ((CastModuleConfiguration)GetModule(c, kind)).ShowCastRemainingTime = value));
            DrawModuleSizeLayout(kind, cast);
            DrawModuleAppearance(kind, cast);
        }
        finally { ImGui.PopID(); }
    }

    private void DrawCurrencyTracker()
    {
        var config = configuration.Current.CurrencyTracker;
        DrawToggle("Enable Currency Tracker", config.Enabled, value => Update(c => c.CurrencyTracker.Enabled = value));
        var catalog = renderer.Currencies.Catalog;
        DrawMutedText("Find currencies");
        ImGui.SetNextItemWidth(Math.Max(80f, ImGui.GetContentRegionAvail().X));
        ImGui.InputTextWithHint("##CurrencySearch", "Search currencies...", ref currencySearch, 128);
        if (currencySearch.Length > 0 && ImGui.SmallButton("Clear search")) currencySearch = string.Empty;
        var matches = 0;
        var listHeight = Math.Clamp(ImGui.GetContentRegionAvail().Y * 0.4f, 140f, 260f);
        var open = ImGui.BeginChild("##CurrencyChoices", new Vector2(0f, listHeight), true);
        try
        {
            if (open)
            foreach (var entry in catalog)
            {
                if (!CurrencyPolicy.MatchesSearch(entry.Name, currencySearch)) continue;
                matches++;
                ImGui.PushID((int)entry.ItemId);
                DrawToggle(entry.Name, config.SelectedCurrencies.Contains(entry.ItemId),
                    value => Update(c => c.CurrencyTracker.SetCurrencySelected(entry.ItemId, value)));
                ImGui.PopID();
            }
            if (open && matches == 0) DrawMutedText(catalog.Count == 0 ? "Waiting for currency data." : "No currencies match your search.");
        }
        finally { ImGui.EndChild(); }
        DrawMutedText($"{matches} of {catalog.Count} currencies. Choose up to 24; use Selected display order below to reorder them.");
        DrawToggle("Show names (full mode)", config.ShowNames, value => Update(c => c.CurrencyTracker.ShowNames = value));
        DrawToggle("Show caps", config.ShowCaps, value => Update(c => c.CurrencyTracker.ShowCaps = value));
        DrawToggle("Show icons", config.ShowIcons, value => Update(c => c.CurrencyTracker.ShowIcons = value));
        var orientation = (int)config.Orientation;
        if (DrawComboSetting("Currency.Orientation", "Orientation", "Horizontal entries wrap to fit the module width.",
                ref orientation, CurrencyOrientations))
            Update(c => c.CurrencyTracker.Orientation = (CurrencyOrientation)orientation);
        var alignment = (int)config.Alignment;
        if (DrawComboSetting("Currency.Alignment", "Alignment", "Right aligns each row; vertical mode also keeps icons in one column.",
                ref alignment, CurrencyAlignments))
            Update(c => c.CurrencyTracker.Alignment = (CurrencyAlignment)alignment);
        var numberFormat = (int)config.NumberFormat;
        if (DrawComboSetting("Currency.Numbers", "Number format", "Full or compact currency amounts.", ref numberFormat, NumberFormats))
            Update(c => c.CurrencyTracker.NumberFormat = (HudNumberFormat)numberFormat);
        var opacity = config.Opacity;
        if (DrawSliderSetting("Currency.Opacity", "Opacity", "Applies to currency icons and text.", ref opacity, 0.15f, 1f, "%.2f"))
            Update(c => c.CurrencyTracker.Opacity = opacity);
        DrawModuleSizeLayout(HudModuleKind.CurrencyTracker, config);
        var x = config.Layout.AnchorX; var y = config.Layout.AnchorY;
        if (DrawSliderSetting("Currency.X", "Horizontal position", "Normalized screen position; unlock to drag directly.", ref x, 0f, 1f, "%.3f"))
            Update(c => c.CurrencyTracker.Layout.AnchorX = x);
        if (DrawActionButton("Move to right edge"))
        {
            Update(c => c.CurrencyTracker.Layout.AnchorX = 1f);
            renderer.RequestReposition(HudModuleKind.CurrencyTracker);
        }
        if (DrawSliderSetting("Currency.Y", "Vertical position", "Normalized screen position; the default is near the bottom.", ref y, 0f, 1f, "%.3f"))
            Update(c => c.CurrencyTracker.Layout.AnchorY = y);
        DrawMutedText(renderer.Currencies.State);
        if (OpenSection("Selected display order"))
        {
            if (catalog.Count > 0 && config.SelectedCurrencies.Any(id => !catalog.Any(entry => entry.ItemId == id))
                && DrawActionButton("Remove unavailable selections"))
                Update(c => c.CurrencyTracker.SelectedCurrencies = Array.FindAll(c.CurrencyTracker.SelectedCurrencies,
                    id => catalog.Any(entry => entry.ItemId == id)));
            for (var i = 0; i < config.SelectedCurrencies.Length; i++)
            {
                var id = config.SelectedCurrencies[i];
                var definition = catalog.FirstOrDefault(entry => entry.ItemId == id);
                if (definition is null) continue;
                ImGui.PushID((int)id);
                ImGui.TextWrapped(definition.Name);
                var up = ImGui.SmallButton("Up"); ImGui.SameLine();
                var down = ImGui.SmallButton("Down");
                ImGui.PopID();
                if (up && i > 0 || down && i + 1 < config.SelectedCurrencies.Length)
                {
                    var from = i; var to = up ? i - 1 : i + 1;
                    Update(c => (c.CurrencyTracker.SelectedCurrencies[from], c.CurrencyTracker.SelectedCurrencies[to])
                        = (c.CurrencyTracker.SelectedCurrencies[to], c.CurrencyTracker.SelectedCurrencies[from]));
                    break;
                }
            }
        }
    }

    private void DrawFocusTarget()
    {
        var config = configuration.Current.FocusTarget;
        DrawModuleVisibility(HudModuleKind.FocusTarget, config);
        if (OpenSection("Information"))
        {
            DrawToggle("Show focus target name", config.ShowName,
                value => Update(c => c.FocusTarget.ShowName = value));
            DrawHpToggles(config.ShowCurrentHp, config.ShowMaximumHp, config.ShowHpPercentage,
                value => Update(c => c.FocusTarget.ShowCurrentHp = value),
                value => Update(c => c.FocusTarget.ShowMaximumHp = value),
                value => Update(c => c.FocusTarget.ShowHpPercentage = value));
            DrawMpMode(config.MpDisplay, value => Update(c => c.FocusTarget.MpDisplay = value));
            DrawToggle("Show distance", config.ShowDistance,
                value => Update(c => c.FocusTarget.ShowDistance = value));
            DrawShieldMode(config.ShieldDisplay,
                value => Update(c => c.FocusTarget.ShieldDisplay = value));
            DrawToggle("Show cast name", config.ShowCastName,
                value => Update(c => c.FocusTarget.ShowCastName = value));
            DrawToggle("Show cast bar", config.ShowCastBar,
                value => Update(c => c.FocusTarget.ShowCastBar = value));
            DrawToggle("Show cast percentage", config.ShowCastPercentage,
                value => Update(c => c.FocusTarget.ShowCastPercentage = value));
        }
        if (OpenSection("Focus Target's Target"))
        {
            var targetOfFocus = config.TargetOfFocus;
            ImGui.TextWrapped("Shows the actor currently targeted by your Focus Target when that actor is present in the client object table.");
            DrawToggle("Show##FocusToT", targetOfFocus.Show,
                value => Update(c => c.FocusTarget.TargetOfFocus.Show = value));
            DrawToggle("Show name##FocusToT", targetOfFocus.ShowName,
                value => Update(c => c.FocusTarget.TargetOfFocus.ShowName = value));
            DrawToggle("Show HP##FocusToT", targetOfFocus.ShowCurrentHp,
                value => Update(c => c.FocusTarget.TargetOfFocus.ShowCurrentHp = value));
            DrawToggle("Show HP percentage##FocusToT", targetOfFocus.ShowHpPercentage,
                value => Update(c => c.FocusTarget.TargetOfFocus.ShowHpPercentage = value));
            DrawToggle("Show job when applicable##FocusToT", targetOfFocus.ShowJob,
                value => Update(c => c.FocusTarget.TargetOfFocus.ShowJob = value));
            DrawToggle("Show level##FocusToT", targetOfFocus.ShowLevel,
                value => Update(c => c.FocusTarget.TargetOfFocus.ShowLevel = value));
            DrawToggle("Click to target##FocusToT", targetOfFocus.ClickToTarget,
                value => Update(c => c.FocusTarget.TargetOfFocus.ClickToTarget = value));
            DrawToggle("Right-click native context menu##FocusToT",
                targetOfFocus.RightClickContextMenu,
                value => Update(c => c.FocusTarget.TargetOfFocus.RightClickContextMenu = value));
            DrawMutedText("Only the visible target row receives mouse input; the rest of a locked module stays click-through.");
        }
        DrawModuleSizeLayout(HudModuleKind.FocusTarget, config);
        DrawModuleAppearance(HudModuleKind.FocusTarget, config);
    }

    private void DrawTargetOfTarget()
    {
        var config = configuration.Current.TargetOfTarget;
        DrawModuleVisibility(HudModuleKind.TargetOfTarget, config);
        if (OpenSection("Information"))
        {
            DrawToggle("Show name", config.ShowName, value => Update(c => c.TargetOfTarget.ShowName = value));
            DrawHpToggles(config.ShowCurrentHp, config.ShowMaximumHp, config.ShowHpPercentage,
                value => Update(c => c.TargetOfTarget.ShowCurrentHp = value),
                value => Update(c => c.TargetOfTarget.ShowMaximumHp = value),
                value => Update(c => c.TargetOfTarget.ShowHpPercentage = value));
            DrawToggle("Show distance", config.ShowDistance,
                value => Update(c => c.TargetOfTarget.ShowDistance = value));
        }
        DrawModuleSizeLayout(HudModuleKind.TargetOfTarget, config);
        DrawModuleAppearance(HudModuleKind.TargetOfTarget, config);
    }

    private void DrawAwareness()
    {
        DrawSectionHeader("Self Highlight");
        var highlight = configuration.Current.SelfHighlight;
        ImGui.TextWrapped("Uses FFXIV's native model-conforming silhouette renderer without changing any targeting state.");
        var mode = (int)highlight.Mode;
        if (DrawComboSetting(
                "SelfHighlight.Mode",
                "Mode",
                "Choose when the model-conforming self highlight is visible.",
                ref mode,
                HighlightModes))
            Update(c => c.SelfHighlight.Mode = (SelfHighlightMode)mode);
        DrawHighlightColour(highlight.ColourPreset, highlight.CustomColour, "SelfHighlight",
            value => Update(c => c.SelfHighlight.ColourPreset = value),
            value => Update(c => c.SelfHighlight.CustomColour.Set(value)));
        var nativeSelection = NativeHighlightPolicy.Resolve(highlight);
        ImGui.TextWrapped(nativeSelection.IsSupported
            ? highlight.ColourPreset == HighlightColourPreset.Custom
                ? $"Applied native silhouette palette colour: {nativeSelection.DisplayName}. The requested custom RGB remains saved and visible in the picker."
                : $"Applied native colour: {nativeSelection.DisplayName}."
            : "White is not substituted: the native silhouette is disabled because the current FFXIV outline palette has no White entry.");
        DrawMutedText("The model-conforming renderer exposes Red, Green, Blue, Yellow, Orange, Magenta and Black. Custom uses the closest real native palette colour (shown above); it never silently reports the requested RGB as exact.");
        DrawMutedText($"Runtime state: {renderer.SelfHighlightState}");

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();
        DrawSectionHeader("Player Position Marker");
        var marker = configuration.Current.PlayerPositionMarker;
        var markerMode = (int)marker.Mode;
        if (DrawComboSetting(
                "PositionMarker.Mode",
                "Mode",
                "Choose when the exact-position marker is visible.",
                ref markerMode,
                HighlightModes))
            Update(c => c.PlayerPositionMarker.Mode = (SelfHighlightMode)markerMode);
        var markerStyle = (int)marker.Style;
        if (DrawComboSetting(
                "PositionMarker.Style",
                "Style",
                "Camera Facing stays round and readable; Ground Projected follows the terrain plane.",
                ref markerStyle,
                MarkerStyles))
            Update(c => c.PlayerPositionMarker.Style = (PlayerPositionMarkerStyle)markerStyle);
        DrawMutedText(marker.Style == PlayerPositionMarkerStyle.CameraFacing
            ? "Camera Facing uses the exact actor world origin with no terrain snap, then keeps the dot circular and readable on screen."
            : "Ground Projected follows the terrain plane and naturally flattens at shallow camera angles.");
        DrawHighlightColour(marker.ColourPreset, marker.CustomColour, "PositionMarker",
            value => Update(c => c.PlayerPositionMarker.ColourPreset = value),
            value => Update(c => c.PlayerPositionMarker.CustomColour.Set(value)));

        var radius = marker.Radius;
        if (DrawSliderSetting(
                "PositionMarker.Radius",
                "Marker radius",
                "Total outside marker radius, including its optional border.",
                ref radius,
                PlayerPositionMarkerPolicy.MinimumRadius,
                PlayerPositionMarkerPolicy.MaximumRadius,
                marker.Style == PlayerPositionMarkerStyle.CameraFacing ? "%.2f size" : "%.2f yalms"))
            Update(c => c.PlayerPositionMarker.Radius = radius);
        DrawMutedText(marker.Style == PlayerPositionMarkerStyle.CameraFacing
            ? $"Total outside radius: {PlayerPositionMarkerPolicy.ResolveCameraFacingRadius(marker.Radius):0.0} px, including any border."
            : "Radius is the total outside world radius, including any border.");
        var opacity = marker.Opacity;
        if (DrawSliderSetting(
                "PositionMarker.Opacity",
                "Marker opacity",
                null,
                ref opacity,
                0.1f,
                1f,
                "%.2f"))
            Update(c => c.PlayerPositionMarker.Opacity = opacity);
        DrawToggle("Thin contrasting border", marker.ShowBorder,
            value => Update(c => c.PlayerPositionMarker.ShowBorder = value));
        if (marker.ShowBorder)
        {
            var thickness = marker.BorderThickness;
            if (DrawSliderSetting(
                    "PositionMarker.BorderThickness",
                    "Border thickness",
                    "Drawn inward so it never enlarges the configured marker radius.",
                    ref thickness,
                    PlayerPositionMarkerPolicy.MinimumBorderThickness,
                    PlayerPositionMarkerPolicy.MaximumBorderThickness, "%.2f px"))
                Update(c => c.PlayerPositionMarker.BorderThickness = thickness);
            DrawMutedText("The border is drawn inward and does not increase the configured radius.");
        }
        var markerPreview = PlayerPositionMarkerPolicy.ResolveColour(marker, false, configuration.Current.EncounterAwareness.Palette);
        ImGui.TextUnformatted("Marker preview:");
        ImGui.SameLine();
        ImGui.ColorButton("Position marker preview##SentinelHUD", markerPreview);
        DrawMutedText($"Runtime state: {renderer.PositionMarkerState}");

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();
        DrawSectionHeader("Threat Awareness");
        var threat = configuration.Current.TargetingMeCounter;
        DrawToggle("Enable Targeting Me Counter", threat.Enabled,
            value => Update(c => c.TargetingMeCounter.Enabled = value));
        ImGui.TextWrapped("Counts currently observed enemy PvP players whose hard target is you. It cannot detect soft targets, mouseover, queued attacks, future intent, or enemies outside the client-resolved actor set.");
        var threatVisibility = (int)threat.PvPVisibility;
        if (DrawComboSetting(
                "TargetingMe.PvPVisibility",
                "PvP visibility",
                null,
                ref threatVisibility,
                PvPThreatVisibilityModes))
            Update(c => c.TargetingMeCounter.PvPVisibility = (PvPThreatVisibility)threatVisibility);
        DrawToggle("Hide when count is 0", threat.HideWhenZero,
            value => Update(c => c.TargetingMeCounter.HideWhenZero = value));
        DrawToggle("Show targeter jobs", threat.ShowJobs,
            value => Update(c => c.TargetingMeCounter.ShowJobs = value));
        DrawToggle("Show targeter name / job / distance details", threat.ShowTargeterDetails,
            value => Update(c => c.TargetingMeCounter.ShowTargeterDetails = value));

        var threatScale = threat.Scale;
        if (DrawSliderSetting(
                "TargetingMe.Scale", "Counter scale", null,
                ref threatScale, 0.6f, 1.8f, "%.2fx"))
        {
            Update(c => c.TargetingMeCounter.Scale = threatScale);
            renderer.RequestReposition(HudModuleKind.TargetingMeCounter);
        }
        var threatWidth = threat.Width;
        if (DrawSliderSetting(
                "TargetingMe.Width", "Counter width", null,
                ref threatWidth,
                HudSizingPolicy.MinimumWidth, HudSizingPolicy.MaximumWidth, "%.0f px"))
        {
            Update(c => c.TargetingMeCounter.Width = threatWidth);
            renderer.RequestReposition(HudModuleKind.TargetingMeCounter);
        }
        var threatOpacity = threat.Opacity;
        if (DrawSliderSetting(
                "TargetingMe.Opacity", "Counter opacity", null,
                ref threatOpacity, 0.15f, 1f, "%.0f%%"))
            Update(c => c.TargetingMeCounter.Opacity = threatOpacity);
        var numberSize = threat.NumberSize;
        if (DrawSliderSetting(
                "TargetingMe.NumberSize", "Counter number size", null,
                ref numberSize, 24f, 120f, "%.0f px"))
            Update(c => c.TargetingMeCounter.NumberSize = numberSize);
        var jobSize = threat.JobTextSize;
        if (DrawSliderSetting(
                "TargetingMe.JobTextSize", "Job text size", null,
                ref jobSize, 10f, 40f, "%.0f px"))
            Update(c => c.TargetingMeCounter.JobTextSize = jobSize);
        if (threat.ShowTargeterDetails)
        {
            var detailSize = threat.DetailTextSize;
            if (DrawSliderSetting(
                    "TargetingMe.DetailTextSize", "Detail text size", null,
                    ref detailSize, 10f, 28f, "%.0f px"))
                Update(c => c.TargetingMeCounter.DetailTextSize = detailSize);
        }

        if (OpenSection("Threat warning colours"))
        {
            DrawColour("Normal / low", threat.NormalColour,
                value => Update(c => c.TargetingMeCounter.NormalColour.Set(value)));
            DrawColour("Moderate", threat.ModerateColour,
                value => Update(c => c.TargetingMeCounter.ModerateColour.Set(value)));
            DrawColour("High", threat.HighColour,
                value => Update(c => c.TargetingMeCounter.HighColour.Set(value)));
            DrawColour("Extreme", threat.ExtremeColour,
                value => Update(c => c.TargetingMeCounter.ExtremeColour.Set(value)));
            DrawMutedText("Nearby enemy density can raise the warning level even before every enemy hard-targets you.");
        }
        if (DrawActionButton("Reset Targeting Me Counter position"))
            renderer.ResetModuleLayout(HudModuleKind.TargetingMeCounter);
        DrawMutedText($"Runtime: {renderer.PvPThreat.Explanation}");
    }

    private void DrawEncounterAwareness()
    {
        var encounter = configuration.Current.EncounterAwareness;
        var marker = configuration.Current.PlayerPositionMarker;
        DrawSectionHeader("General");
        DrawToggle("Enable Encounter Awareness", encounter.Enabled,
            value => Update(c => c.EncounterAwareness.Enabled = value));
        ImGui.TextWrapped("Hazards are isolated behind providers. The marker tests the local player's actual world-position point against cached geometry. Native colors and Sentinel overlay drawing have independent switches below.");

        ImGui.Spacing();
        DrawSectionHeader("Player Danger");
        DrawToggle("Change Position Marker colour when unsafe", marker.DangerDetectionEnabled,
            value => Update(c => c.PlayerPositionMarker.DangerDetectionEnabled = value));
        var dangerPreset = (int)marker.DangerColourPreset;
        if (DrawComboSetting(
                "Encounter.DangerColour", "Danger colour", null,
                ref dangerPreset, DangerColours))
            Update(c => c.PlayerPositionMarker.DangerColourPreset = (DangerColourPreset)dangerPreset);
        if (marker.DangerColourPreset == DangerColourPreset.Custom)
        {
            var custom = new Vector3(marker.CustomDangerColour.Red,
                marker.CustomDangerColour.Green, marker.CustomDangerColour.Blue);
            if (DrawColourSetting(
                    "Encounter.CustomDangerColour",
                    "Custom danger colour",
                    null,
                    ref custom))
                Update(c => c.PlayerPositionMarker.CustomDangerColour.Set(new Vector4(custom, 1f)));
        }
        var dangerPreview = PlayerPositionMarkerPolicy.ResolveColour(marker, true, encounter.Palette);
        ImGui.TextUnformatted("Danger preview:");
        ImGui.SameLine();
        ImGui.ColorButton("Danger preview##SentinelHUD", dangerPreview);
        ImGui.TextUnformatted($"Player currently unsafe: {renderer.PlayerInDanger}");

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();
        DrawSectionHeader("Native Detection");
        DrawToggle("Enable conservative visible-cast detection", encounter.NativeDetectionEnabled,
            value => Update(c => c.EncounterAwareness.NativeDetectionEnabled = value));
        ImGui.TextWrapped("Uses hostile casts only when current action data exposes a supported standard circle, donut, rectangle, cone, line or cross and a native omen/telegraph. Unknown and boss-specific mechanics are skipped rather than guessed.");
        DrawMutedText($"Status: {renderer.EncounterNativeState}");

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();
        DrawSectionHeader("Splatoon Integration");
        DrawToggle("Enable optional Splatoon IPC", encounter.SplatoonIntegrationEnabled,
            value => Update(c => c.EncounterAwareness.SplatoonIntegrationEnabled = value));
        DrawToggle("Treat unclassified visible Splatoon geometry as danger",
            encounter.TreatUnclassifiedSplatoonGeometryAsDanger,
            value => Update(c => c.EncounterAwareness.TreatUnclassifiedSplatoonGeometryAsDanger = value));
        ImGui.TextWrapped("Splatoon's current geometry IPC v1 exposes active shapes but not whether each is Danger, Safe or Information. Sentinel fails closed by default. The opt-in above treats every supported visible area as dangerous and may therefore flag safe-zone drawings.");
        ImGui.TextWrapped($"Installed / connected: {renderer.SplatoonInstalled} / {renderer.SplatoonConnected}");
        DrawMutedText($"Status: {renderer.EncounterSplatoonState}");
        ImGui.TextWrapped($"Active encounter: {renderer.ActiveEncounter}");
        ImGui.TextWrapped($"Current trusted hazards: {renderer.EncounterHazardCount}");
        DrawEncounterVisuals();
    }

    private void DrawEncounterVisuals()
    {
        var encounter = configuration.Current.EncounterAwareness;
        var visuals = renderer.EncounterVisuals;
        if (OpenSection("Encounter Colors"))
        {
            var native = encounter.NativeColours;
            DrawToggle("Enable Native AoE Recoloring", native.Enabled,
                value => Update(c => c.EncounterAwareness.NativeColours.Enabled = value));
            DrawMutedText($"Native AoE recolouring: {visuals.NativeState}");
            DrawMutedText("Applies to newly observed native omens. Native colours, overlay drawings and hazard detection have independent enable switches.");
            DrawEncounterBinding("Hostile", "Hostile AoE color", native.Hostile, c => c.EncounterAwareness.NativeColours.Hostile);
            DrawToggle("Enable Friendly AoE Recoloring", native.RecolourFriendly,
                value => Update(c => c.EncounterAwareness.NativeColours.RecolourFriendly = value));
            DrawEncounterBinding("Friendly", "Friendly / non-hostile AoE color", native.Friendly, c => c.EncounterAwareness.NativeColours.Friendly);
            var intensity = native.Intensity; var opacity = native.Opacity;
            if (DrawSliderSetting("Encounter.Native.Intensity", "AoE intensity", "RGB brightness multiplier.", ref intensity, 0.1f, 2f, "%.2fx"))
                Update(c => c.EncounterAwareness.NativeColours.Intensity = intensity);
            if (DrawSliderSetting("Encounter.Native.Opacity", "AoE alpha", "Multiplies the native resource alpha.", ref opacity, 0f, 1f, "%.2f"))
                Update(c => c.EncounterAwareness.NativeColours.Opacity = opacity);
            DrawToggle("Enable Cast Warning Transition", native.CastWarningTransition,
                value => Update(c => c.EncounterAwareness.NativeColours.CastWarningTransition = value));
            DrawEncounterBinding("CastWarning", "Cast warning color", native.CastWarning, c => c.EncounterAwareness.NativeColours.CastWarning);
            DrawMutedText("Matched hostile casts blend through orange toward the warning color. Ambiguous or unavailable cast links retain the hostile color.");
            if (DrawActionButton("Reset Native Colors to Defaults"))
                Update(c => c.EncounterAwareness.NativeColours = new NativeOmenColourConfiguration());
        }
        if (OpenSection("Shared Encounter Palette"))
        {
            DrawToggle("Enable shared encounter palette", encounter.Palette.Enabled,
                value => Update(c => c.EncounterAwareness.Palette.Enabled = value));
            DrawMutedText("Each supported element can opt into a palette slot or retain its custom color.");
            foreach (var role in Enum.GetValues<EncounterColourRole>())
            {
                var captured = role;
                DrawEncounterColour("Palette." + role, EncounterRoles[(int)role], encounter.Palette.Get(role),
                    (c, value) => c.EncounterAwareness.Palette.Get(captured).Set(value));
            }
            DrawToggle("Position marker uses encounter palette (Safe / Danger)", configuration.Current.PlayerPositionMarker.UseEncounterPalette,
                value => Update(c => c.PlayerPositionMarker.UseEncounterPalette = value));
            if (DrawActionButton("Reset Encounter Palette")) Update(c => c.EncounterAwareness.Palette = new EncounterPaletteConfiguration());
        }
        if (OpenSection("Sentinel Encounter Overlay"))
        {
            var overlay = encounter.Overlay;
            DrawToggle("Enable Sentinel Encounter Overlay", overlay.Enabled,
                value => Update(c => c.EncounterAwareness.Overlay.Enabled = value));
            DrawMutedText($"Splatoon Integration: {visuals.OverlayState}");
            DrawMutedText(visuals.OverlayDetail);
            DrawMutedText("Splatoon renders Sentinel-owned elements; the tests expire after 15 seconds and clear on territory change or disable.");
            var radius = overlay.Radius; var thickness = overlay.Thickness; var opacity = overlay.Opacity;
            if (DrawSliderSetting("Encounter.Overlay.Radius", "Test radius", "World units (yalms).", ref radius, 0.1f, 50f, "%.1f"))
                Update(c => c.EncounterAwareness.Overlay.Radius = radius);
            if (DrawSliderSetting("Encounter.Overlay.Thickness", "Line / ring thickness", "Screen pixels.", ref thickness, 0.5f, 12f, "%.1f px"))
                Update(c => c.EncounterAwareness.Overlay.Thickness = thickness);
            if (DrawSliderSetting("Encounter.Overlay.Opacity", "Overlay opacity", null, ref opacity, 0f, 1f, "%.2f"))
                Update(c => c.EncounterAwareness.Overlay.Opacity = opacity);
            DrawToggle("Show test labels", overlay.ShowLabels, value => Update(c => c.EncounterAwareness.Overlay.ShowLabels = value));
            DrawEncounterBinding("PlayerCircle", "Player circle color", overlay.PlayerCircle, c => c.EncounterAwareness.Overlay.PlayerCircle);
            DrawEncounterBinding("TargetRing", "Target ring color", overlay.TargetRing, c => c.EncounterAwareness.Overlay.TargetRing);
            DrawEncounterBinding("TargetLine", "Objective line color", overlay.TargetLine, c => c.EncounterAwareness.Overlay.TargetLine);
            ImGui.TextUnformatted("Encounter Overlay Test");
            ImGui.BeginDisabled(!overlay.Enabled || !visuals.OverlayReady);
            try
            {
                if (DrawActionButton("Draw test circle around player")) visuals.Test(EncounterOverlayTest.PlayerCircle);
                if (DrawActionButton("Draw test target ring")) visuals.Test(EncounterOverlayTest.TargetRing);
                if (DrawActionButton("Draw test line to target")) visuals.Test(EncounterOverlayTest.TargetLine);
            }
            finally { ImGui.EndDisabled(); }
            if (DrawActionButton("Clear test elements")) visuals.ClearTests();
            DrawMutedText(visuals.TestState);
            if (DrawActionButton("Reset Encounter Overlay Settings"))
                Update(c => c.EncounterAwareness.Overlay = new EncounterOverlayConfiguration());
        }
    }

    private void DrawEncounterBinding(string id, string label, EncounterColourBinding binding,
        Func<Configuration, EncounterColourBinding> getBinding)
    {
        ImGui.PushID("Encounter." + id);
        try
        {
            DrawToggle(label + ": use encounter palette", binding.Source == EncounterColourSource.Palette,
                value => Update(c => getBinding(c).Source = value ? EncounterColourSource.Palette : EncounterColourSource.Custom));
            if (binding.Source == EncounterColourSource.Palette)
            {
                var role = (int)binding.Role;
                if (DrawComboSetting(id + ".Role", "Palette slot", null, ref role, EncounterRoles))
                    Update(c => getBinding(c).Role = (EncounterColourRole)role);
                if (!configuration.Current.EncounterAwareness.Palette.Enabled)
                    DrawMutedText("The shared palette is off; the saved custom color is used.");
            }
            DrawEncounterColour(id, label + " (custom)", binding.Custom, (c, value) =>
            { getBinding(c).Source = EncounterColourSource.Custom; getBinding(c).Custom.Set(value); });
        }
        finally { ImGui.PopID(); }
    }

    private void DrawEncounterColour(string id, string label, SerializableColour colour, Action<Configuration, Vector4> setter)
    {
        var next = colour.ToVector4(); var changed = false;
        const ImGuiColorEditFlags flags = ImGuiColorEditFlags.DisplayHex | ImGuiColorEditFlags.AlphaBar;
        if (modernThemeActive)
            DrawResponsiveSettingsRow("Encounter.Colour." + id, label, "RGBA picker / HEX input",
                () => changed = ImGui.ColorEdit4("##Value", ref next, flags), 230f, ControlScale);
        else changed = ImGui.ColorEdit4(label + "##Encounter." + id, ref next, flags);
        if (changed) Update(c => setter(c, next));
        var preset = 0;
        if (DrawComboSetting("Encounter.Preset." + id, "Preset", null, ref preset, EncounterPresets) && preset > 0)
        {
            var value = EncounterColourPolicy.Preset(preset - 1);
            Update(c => setter(c, value));
        }
    }

    private void DrawCamera()
    {
        DrawSectionHeader("Extended Zoom");
        var camera = configuration.Current.Camera;
        DrawToggle("Extended zoom enabled", camera.Enabled, value => Update(c => c.Camera.Enabled = value));
        var maximum = camera.MaximumZoomDistance;
        if (DrawSliderSetting(
                "Camera.MaximumZoom",
                "Maximum zoom distance",
                "Sets the normal third-person zoom ceiling while the feature is enabled.",
                ref maximum,
                CameraZoomPolicy.StockMaximum,
                CameraZoomPolicy.MaximumSupported, "%.1f yalms"))
            Update(c => c.Camera.MaximumZoomDistance = maximum);
        ImGui.TextWrapped("Changes only the normal third-person maximum. Your live zoom distance is restored through death/respawn. It pauses for first person, GPose, cutscenes, transitions, and known camera-control plugins.");
        if (DrawActionButton("Disable and restore normal camera limits"))
        {
            Update(c => c.Camera.Enabled = false);
            renderer.RestoreCameraDefaults();
        }
        SameLineIfActionFits("Retry after conflict");
        if (DrawActionButton("Retry after conflict"))
            renderer.RetryCameraZoom();
        ImGui.TextWrapped($"Runtime state: {renderer.CameraZoomState}");
        ImGui.TextWrapped($"Current maximum: {renderer.CameraCurrentMaximum:0.0} yalms");
        if (renderer.CameraConflict is not null)
            ImGui.TextWrapped($"Camera controller detected: {renderer.CameraConflict}. Sentinel HUD will not compete with it.");
    }

    private void DrawAppearance()
    {
        if (ImGui.CollapsingHeader("Shared HUD studio"))
            HudStudio.Draw();
        if (modernThemeActive)
        {
            DrawSectionHeader("Configuration window");
            DrawThemeSelector();
            if (obsidianActive)
                DrawObsidianSettings();
        }
        DrawHudColours();
    }

    private void DrawHudColours()
    {
        var appearance = configuration.Current.Appearance;
        DrawSectionHeader("Sentinel Prism");
        if (Appearance.Caption == ThemeSpec.LiquidCrystalName)
            DrawMutedText("Liquid Crystal styles this window. Each bar can also follow the active finish in Sentinel Prism.");
        DrawToggle("Follow Prism for HP", appearance.FollowPrismHp, value => Update(c => c.Appearance.FollowPrismHp = value));
        DrawToggle("Follow Prism for MP", appearance.FollowPrismMp, value => Update(c => c.Appearance.FollowPrismMp = value));
        DrawToggle("Follow Prism for XP", appearance.FollowPrismXp, value => Update(c => c.Appearance.FollowPrismXp = value));
        if (appearance.FollowPrismHp || appearance.FollowPrismMp || appearance.FollowPrismXp)
            DrawMutedText(renderer.PrismLinked
                ? "Prism linked. HP warnings, target colours and shields retain their meaning."
                : "Waiting for an active Prism theme. Using saved bar colours.");
        DrawMutedText("Links style standard bars and arcs. Enable the XP bar in Player. Turning off a link restores your saved style.");
        DrawSectionHeader("Bar Colours");
        DrawMutedText("Shared studio overrides take priority over base colours and Prism links. HP and MP share one parameter finish. Health-state warnings still take priority. Clear overrides in the studio to restore your saved colours.");
        var playerMode = (int)appearance.PlayerHpColourMode;
        if (DrawComboSetting(
                "Appearance.PlayerHpColourMode",
                "Player HP colour mode",
                null,
                ref playerMode,
                HpColourModes))
            Update(c => c.Appearance.PlayerHpColourMode = (HpColourMode)playerMode);
        var targetMode = (int)appearance.TargetHpColourMode;
        if (DrawComboSetting(
                "Appearance.TargetHpColourMode",
                "Target / Focus / ToT HP colour mode",
                null,
                ref targetMode,
                HpColourModes))
            Update(c => c.Appearance.TargetHpColourMode = (HpColourMode)targetMode);
        DrawMutedText("Gradient: green at high HP, yellow through mid HP, red at 35% and below.");
        ImGui.Spacing();
        DrawResourceColour("parameters", "Player HP", appearance.PlayerHealth, value => Update(c => c.Appearance.PlayerHealth.Set(value)));
        DrawColour("Friendly HP", appearance.FriendlyHealth, value => Update(c => c.Appearance.FriendlyHealth.Set(value)));
        DrawColour("Hostile HP", appearance.HostileHealth, value => Update(c => c.Appearance.HostileHealth.Set(value)));
        DrawColour("Neutral HP", appearance.NeutralHealth, value => Update(c => c.Appearance.NeutralHealth.Set(value)));
        DrawColour("Shield", appearance.Shield, value => Update(c => c.Appearance.Shield.Set(value)));
        DrawResourceColour("experience", "XP", appearance.Experience, value => Update(c => c.Appearance.Experience.Set(value)));
        DrawResourceColour("parameters", "MP", appearance.Mp, value => Update(c => c.Appearance.Mp.Set(value)));
        ImGui.Spacing();
        ImGui.TextWrapped("In Static / Role-Based mode, hostile characters use red; players, party/alliance members and friends use the friendly colour; other objects use neutral. Health-State Gradient intentionally overrides disposition colours.");
        DrawMutedText("Background, border, number style and alignment remain independently configurable per module.");
    }

    private void DrawLayout()
    {
        var config = configuration.Current;
        ImGui.TextWrapped("Unlock the HUD to open the visual editor. Drag the body to move, horizontal edges for width, vertical edges for bar height, or a corner for both. Text is reflowed and never stretched. The titleless origin remains identical in both modes.");
        if (DrawActionButton(config.Locked ? "Unlock HUD" : "Lock HUD"))
        {
            Update(c => c.SetHudLock(!c.Locked));
            renderer.RequestRepositionAll();
        }
        if (!modernThemeActive)
            ImGui.SetNextItemWidth(220f);
        DrawComboSetting(
            "Layout.SelectedModule",
            "Selected module",
            "Reset or copy appearance from this module.",
            ref selectedLayoutModule,
            ModuleNames);
        var kind = (HudModuleKind)selectedLayoutModule;
        DrawLayoutLibrary(config,kind);
        if (DrawActionButton("Reset selected module"))
            renderer.ResetModuleLayout(kind);
        SameLineIfActionFits("Reset complete HUD layout");
        if (DrawActionButton("Reset complete HUD layout"))
            renderer.ResetAllLayouts();
        if (DrawActionButton("Copy selected appearance to other modules"))
            renderer.CopyAppearanceToOtherModules(kind);
        DrawMutedText("Copies scale, width, bar height, opacity, border, HP alignment and number format only.");

        ImGui.Separator();
        DrawMutedText("Saved normalized anchors");
        foreach (var moduleKind in Enum.GetValues<HudModuleKind>())
        {
            var module = GetModule(configuration.Current, moduleKind);
            DrawWrappedBullet($"{ModuleNames[(int)moduleKind]}: {module.Layout.AnchorX:0.000}, {module.Layout.AnchorY:0.000}");
        }
    }

    private void DrawDiagnostics()
    {
        var config = configuration.Current;
        ImGui.TextWrapped($"Configuration schema: {config.Version}");
        ImGui.TextWrapped($"Configuration load: {configurationStore.StateDescription}");
        if (configurationStore.BackupPath is not null)
            ImGui.TextWrapped($"Migration/recovery backup: {configurationStore.BackupPath}");
        ImGui.TextWrapped($"HUD enabled / locked: {config.Enabled} / {config.Locked}");
        ImGui.Separator();
        ImGui.TextUnformatted("Native UI Occlusion");
        ImGui.TextWrapped($"Respect Native Windows: {config.RespectNativeWindows}; {renderer.NativeUiOcclusion.State}");
        ImGui.TextWrapped($"Visible blocking addons: {renderer.NativeUiOcclusion.Windows.Count}; cached candidates: {renderer.NativeUiOcclusion.CandidateCount}");
        ImGui.TextWrapped($"Clipped gameplay modules: {renderer.NativeUiClippedModules}; shared marker/text/editor layers: {renderer.NativeUiClippedSharedLayers}");
        ImGui.TextWrapped($"Discovery passes: {renderer.NativeUiOcclusion.DiscoveryCount} (lifecycle invalidation + 1 second fallback)");
        foreach (var window in renderer.NativeUiOcclusion.Windows)
        {
            var r = window.Bounds;
            ImGui.TextUnformatted($"{window.Name} ({window.Source}): [{r.Left:0}, {r.Top:0}] - [{r.Right:0}, {r.Bottom:0}]");
        }
        if (renderer.NativeUiOcclusion.Rejected.Count > 0 && ImGui.TreeNode("Ignored native helpers / unsafe bounds"))
        {
            foreach (var ignored in renderer.NativeUiOcclusion.Rejected)
                ImGui.TextUnformatted($"{ignored.Name}: {ignored.Reason}");
            ImGui.TreePop();
        }
        ImGui.Separator();
        ImGui.TextWrapped($"Sentinel ecosystem status: {ecosystemStatus.StateDescription}");
        DrawBarStatus();
        ImGui.TextWrapped($"Target visible / resolved: {renderer.TargetVisible} / {renderer.TargetResolved}");
        ImGui.TextWrapped($"Focus visible / resolved: {renderer.FocusTargetVisible} / {renderer.FocusTargetResolved}");
        ImGui.TextWrapped($"Focus Target's Target resolved: {renderer.FocusTargetTargetResolved}");
        ImGui.TextWrapped($"Focus Target click state: {renderer.FocusTargetClickState}");
        ImGui.TextWrapped($"Actor context-menu state: {renderer.ActorContextMenuState}");
        ImGui.TextWrapped($"Native context menu visible: {renderer.NativeActorContextMenuVisible}");
        ImGui.TextWrapped($"Actor input suspended for menu: {renderer.ActorInputSuspendedForContextMenu}");
        ImGui.TextWrapped($"Context-menu placement: {renderer.ActorContextMenuPlacementState}");
        if (renderer.NativeActorContextMenuVisible)
        {
            ImGui.TextWrapped($"Native menu position: {renderer.ActorContextMenuPosition.X:0}, {renderer.ActorContextMenuPosition.Y:0}");
            ImGui.TextWrapped($"Native menu size: {renderer.ActorContextMenuSize.X:0} × {renderer.ActorContextMenuSize.Y:0}");
        }
        ImGui.TextWrapped($"Target-of-target visible / resolved: {renderer.TargetOfTargetVisible} / {renderer.TargetOfTargetResolved}");
        ImGui.TextWrapped($"Self highlight mode / active: {config.SelfHighlight.Mode} / {renderer.SelfHighlightActive}");
        ImGui.TextWrapped($"Self highlight applied colour: {renderer.SelfHighlightAppliedColour}");
        ImGui.TextWrapped($"Self highlight state: {renderer.SelfHighlightState}");
        ImGui.TextWrapped($"Position marker mode / style / active: {config.PlayerPositionMarker.Mode} / {config.PlayerPositionMarker.Style} / {renderer.PositionMarkerActive}");
        ImGui.TextWrapped($"Position marker terrain projection: {renderer.PositionMarkerUsedTerrainProjection}");
        ImGui.TextWrapped($"Position marker state: {renderer.PositionMarkerState}");
        ImGui.TextWrapped($"Encounter awareness enabled / player unsafe: {renderer.EncounterAwarenessEnabled} / {renderer.PlayerInDanger}");
        ImGui.TextWrapped($"Encounter hazards: {renderer.EncounterHazardCount}");
        ImGui.TextWrapped($"Native danger provider: {renderer.EncounterNativeState}");
        ImGui.TextWrapped($"Splatoon provider: {renderer.EncounterSplatoonState}");
        ImGui.TextWrapped($"Native target overlay mode / active: {config.Target.NativeHpOverlay.Mode} / {renderer.NativeTargetOverlayActive}");
        ImGui.TextWrapped($"Native overlay target exists: {renderer.NativeTargetOverlayTargetExists}");
        ImGui.TextWrapped($"Split addon available / visible: {renderer.NativeTargetSplitAddonAvailable} / {renderer.NativeTargetSplitAddonVisible}");
        ImGui.TextWrapped($"Combined addon available / visible: {renderer.NativeTargetCombinedAddonAvailable} / {renderer.NativeTargetCombinedAddonVisible}");
        ImGui.TextWrapped($"Detected layout / addon: {renderer.NativeTargetDetectedLayout} / {renderer.NativeTargetDetectedAddon}");
        ImGui.TextWrapped($"Anchor source: {renderer.NativeTargetAnchorSource}");
        ImGui.TextWrapped($"Native target overlay state: {renderer.NativeTargetOverlayState}");
        if (renderer.NativeTargetOverlayActive)
        {
            ImGui.TextWrapped($"Native target anchor: {renderer.NativeTargetOverlayAnchor.X:0.0}, {renderer.NativeTargetOverlayAnchor.Y:0.0}");
            ImGui.TextWrapped($"Native target bounds: {renderer.NativeTargetOverlaySize.X:0.0} × {renderer.NativeTargetOverlaySize.Y:0.0}");
        }
        ImGui.TextWrapped($"Extended zoom enabled / active: {config.Camera.Enabled} / {renderer.CameraZoomActive}");
        ImGui.TextWrapped($"Extended zoom state: {renderer.CameraZoomState}");
        ImGui.TextWrapped("Utility actions: owned by Sentinel Hub; no HUD utility engine.");
        ImGui.Separator();
        ImGui.TextWrapped($"Targeting Me Counter visible / active: {renderer.TargetingMeCounterVisible} / {renderer.PvPThreat.Active}");
        ImGui.TextWrapped($"PvP mode: {renderer.PvPThreat.PvPMode}");
        ImGui.TextWrapped($"Local Battalion/team: {(renderer.PvPThreat.LocalBattalion <= 2 ? renderer.PvPThreat.LocalBattalion.ToString() : "UNRESOLVED")}");
        ImGui.TextWrapped($"Classification source / authoritative: {renderer.PvPThreat.Source} / {renderer.PvPThreat.ClassificationAuthoritative}");
        ImGui.TextWrapped($"Observed players / enemies: {renderer.PvPThreat.ObservedPlayerCount} / {renderer.PvPThreat.ObservedEnemyCount}");
        ImGui.TextWrapped($"Nearby enemies / allies: {renderer.PvPThreat.NearbyEnemyCount} / {renderer.PvPThreat.NearbyFriendlyCount}");
        ImGui.TextWrapped($"Currently targeting me: {renderer.PvPThreat.TargeterCount}");
        ImGui.TextWrapped($"Threat warning level: {renderer.PvPThreat.Level}");
        ImGui.TextWrapped($"Classification state: {renderer.PvPThreat.Explanation}");
        if (renderer.PvPThreat.Targeters.Count > 0
            && ImGui.TreeNode($"Observed hard targeters ({renderer.PvPThreat.TargeterCount})"))
        {
            foreach (var targeter in renderer.PvPThreat.Targeters)
                DrawWrappedBullet($"{targeter.JobAbbreviation} — {targeter.Name}, {targeter.Distance:0.0}y");
            ImGui.TreePop();
        }
        if (DrawActionButton("Clear diagnostic history"))
            diagnostics.Clear();
        ImGui.Separator();
        if (ImGui.BeginChild("SentinelHUD-DiagnosticHistory", Vector2.Zero, true))
        {
            foreach (var entry in diagnostics.Snapshot().TakeLast(40))
            {
                ImGui.TextDisabled($"{entry.Timestamp.LocalDateTime:HH:mm:ss} [{entry.Level}]");
                ImGui.SameLine();
                ImGui.TextWrapped(entry.Message);
            }
        }
        ImGui.EndChild();
    }

    private void DrawModuleVisibility(HudModuleKind kind, HudModuleConfiguration module)
    {
        if (!OpenSection("Visibility"))
            return;
        DrawToggle("Enable module", module.Enabled, value => Update(c => GetModule(c, kind).Enabled = value));
        var visibility = (int)module.Visibility;
        if (DrawComboSetting(
                $"{kind}.Visibility",
                "Show when",
                "Controls when the enabled module occupies HUD space.",
                ref visibility,
                ModuleVisibilityModes))
            Update(c => GetModule(c, kind).Visibility = (ModuleVisibilityCondition)visibility);
        DrawToggle("Click to target", module.ClickToTarget,
            value => Update(c => GetModule(c, kind).ClickToTarget = value));
        DrawToggle("Right-click native context menu", module.RightClickContextMenu,
            value => Update(c => GetModule(c, kind).RightClickContextMenu = value));
        if (module.BarStyle == HudBarStyle.Arc && kind is HudModuleKind.Player or HudModuleKind.Target)
            DrawMutedText("Arc style: only the visible bars accept gameplay clicks; text and empty space stay click-through. Unlock for full-module editing.");
        else if (module.ClickToTarget || module.RightClickContextMenu)
        {
            var clickableArea = (int)module.ClickableArea;
            if (DrawComboSetting(
                    $"{kind}.ClickableArea",
                    "Clickable area",
                    "Choose how much of the locked actor panel accepts targeting input.",
                    ref clickableArea,
                    ClickableAreas))
                Update(c => GetModule(c, kind).ClickableArea = (ModuleClickableArea)clickableArea);
        }
        DrawMutedText("Unlocking the HUD temporarily shows enabled modules for editing.");
        DrawMutedText("Edit mode overrides actor actions. If both actor interactions are disabled, the locked region is fully mouse-pass-through.");
    }

    private void DrawModuleSizeLayout(HudModuleKind kind, HudModuleConfiguration module)
    {
        if (!OpenSection("Size / Layout"))
            return;
        var scale = module.Scale;
        if (DrawSliderSetting(
                $"{kind}.Scale",
                "Module scale",
                "Scales type and controls without changing the saved panel width.",
                ref scale,
                0.6f,
                1.8f,
                "%.2fx"))
        {
            Update(c => GetModule(c, kind).Scale = scale);
            renderer.RequestReposition(kind);
        }
        var width = module.Width;
        if (DrawSliderSetting(
                $"{kind}.Width",
                "Module width",
                "Extends bars and text layout without stretching fonts or icons.",
                ref width,
                kind == HudModuleKind.CurrencyTracker ? HudSizingPolicy.CurrencyMinimumWidth : HudSizingPolicy.MinimumWidth,
                HudSizingPolicy.MaximumWidth,
                "%.0f px"))
        {
            Update(c => GetModule(c, kind).Width = width);
            renderer.RequestReposition(kind);
        }
        var barHeight = module.BarHeight;
        if (DrawSliderSetting(
                $"{kind}.BarHeight",
                kind == HudModuleKind.CurrencyTracker ? "Entry height" : "Bar height",
                kind == HudModuleKind.CurrencyTracker ? "Controls currency icon/row height independently of text scale."
                    : "Controls HP, MP and cast-bar thickness independently of font scale.",
                ref barHeight,
                HudSizingPolicy.MinimumBarHeight,
                HudSizingPolicy.MaximumBarHeight,
                "%.0f px"))
            Update(c => GetModule(c, kind).BarHeight = barHeight);
        if (DrawActionButton("Reset this module's position"))
            renderer.ResetModuleLayout(kind);
    }

    private void DrawModuleAppearance(HudModuleKind kind, HudModuleConfiguration module)
    {
        if (!OpenSection("Appearance"))
            return;
        var component = SharedHudPolicy.Component(kind);
        var look = component is null ? null : EffectiveLook(component);
        if (look?.Opacity != null || look?.Thickness != null || look?.Border != null)
            DrawMutedText("Shared appearance overrides are active. Shared edits update Prism and Hub. Remove overrides in Appearance to restore the saved module values.");
        var opacity = look?.Opacity ?? module.Opacity;
        if (DrawSliderSetting(
                $"{kind}.BackgroundOpacity",
                "Background opacity",
                null,
                ref opacity,
                look?.Opacity != null ? 0f : 0.15f,
                1f,
                "%.0f%%"))
        {
            if (component != null && look?.Opacity != null)
                EditShared(component, current => current with { Opacity = opacity });
            else Update(c => GetModule(c, kind).Opacity = opacity);
        }
        var border = look?.Thickness is { } thickness ? thickness > 0f : module.BorderEnabled;
        DrawToggle("Window border", border, value =>
        {
            if (component != null && look?.Thickness != null)
                EditShared(component, current => current with { Thickness = value ? 1f : 0f });
            else Update(c => GetModule(c, kind).BorderEnabled = value);
        });
        if (border)
        {
            var borderOpacity = look?.Border is { } packed ? (packed >> 24) / 255f : module.BorderOpacity;
            if (DrawSliderSetting(
                    $"{kind}.BorderOpacity",
                    "Border opacity",
                    null,
                    ref borderOpacity,
                    0f,
                    1f,
                    "%.0f%%"))
            {
                if (component != null && look?.Border is { } colour)
                    EditShared(component, current => current with
                    {
                        Border = (colour & 0x00FFFFFFu) | ((uint)Math.Clamp(borderOpacity * 255f, 0, 255) << 24),
                    });
                else Update(c => GetModule(c, kind).BorderOpacity = borderOpacity);
            }
        }
        var alignment = (int)module.HpTextAlignment;
        if (DrawComboSetting(
                $"{kind}.TextAlignment",
                "HP / cast text alignment",
                null,
                ref alignment,
                TextAlignments))
            Update(c => GetModule(c, kind).HpTextAlignment = (HudTextAlignment)alignment);
        var numberFormat = (int)module.NumberFormat;
        if (DrawComboSetting(
                $"{kind}.NumberFormat",
                "HP number format",
                null,
                ref numberFormat,
                NumberFormats))
            Update(c => GetModule(c, kind).NumberFormat = (HudNumberFormat)numberFormat);
    }

    private void DrawNativeTargetOverlay(NativeTargetOverlayConfiguration overlay)
    {
        if (!OpenSection("Native Target HP Overlay"))
            return;
        ImGui.TextWrapped("Draws exact Sentinel HP beneath the visible stock target HP gauge. It detects combined _TargetInfo and split _TargetInfoMainTarget layouts, follows HUD Layout movement, and never modifies native nodes.");
        var mode = (int)overlay.Mode;
        if (DrawComboSetting(
                "Target.NativeOverlay.Mode",
                "Overlay mode",
                null,
                ref mode,
                NativeOverlayModes))
            Update(c => c.Target.NativeHpOverlay.Mode = (NativeTargetOverlayMode)mode);
        var format = (int)overlay.HpFormat;
        if (DrawComboSetting(
                "Target.NativeOverlay.HpFormat",
                "Overlay HP format",
                null,
                ref format,
                NativeOverlayFormats))
            Update(c => c.Target.NativeHpOverlay.HpFormat = (NativeTargetHpFormat)format);
        var numberFormat = (int)overlay.NumberFormat;
        if (DrawComboSetting(
                "Target.NativeOverlay.NumberFormat",
                "Overlay number format",
                null,
                ref numberFormat,
                NumberFormats))
            Update(c => c.Target.NativeHpOverlay.NumberFormat = (HudNumberFormat)numberFormat);
        var offsetX = overlay.OffsetX;
        if (DrawSliderSetting(
                "Target.NativeOverlay.OffsetX",
                "Horizontal offset",
                null,
                ref offsetX,
                -250f,
                250f,
                "%.0f px"))
            Update(c => c.Target.NativeHpOverlay.OffsetX = offsetX);
        var offsetY = overlay.OffsetY;
        if (DrawSliderSetting(
                "Target.NativeOverlay.OffsetY",
                "Vertical offset",
                null,
                ref offsetY,
                -120f,
                120f,
                "%.0f px"))
            Update(c => c.Target.NativeHpOverlay.OffsetY = offsetY);
        DrawMutedText($"Runtime state: {renderer.NativeTargetOverlayState}");
    }

    private void DrawShieldMode(ShieldDisplayMode current, Action<ShieldDisplayMode> setter)
    {
        var mode = (int)current;
        if (DrawComboSetting(
                "Module.ShieldDisplay",
                "Shield display",
                "Choose text, integrated bar overlay, both, or neither.",
                ref mode,
                ShieldModes))
            setter((ShieldDisplayMode)mode);
    }

    private void DrawMpMode(MpDisplayMode current, Action<MpDisplayMode> setter)
    {
        var mode = (int)current;
        if (DrawComboSetting(
                "Module.MpDisplay",
                "MP display",
                "Choose MP text, bar, both, or neither.",
                ref mode,
                MpModes))
            setter((MpDisplayMode)mode);
    }

    private void DrawHighlightColour(HighlightColourPreset preset, SerializableColour custom,
        string id, Action<HighlightColourPreset> setPreset, Action<Vector4> setCustom)
    {
        var selected = (int)preset;
        if (DrawComboSetting(
                $"{id}.ColourPreset",
                "Colour",
                null,
                ref selected,
                HighlightColours))
            setPreset((HighlightColourPreset)selected);
        if (preset == HighlightColourPreset.Custom)
        {
            var value = new Vector3(custom.Red, custom.Green, custom.Blue);
            if (DrawColourSetting(
                    $"{id}.CustomColour",
                    "Custom colour",
                    null,
                    ref value))
                setCustom(new Vector4(value, 1f));
        }
    }

    private void DrawColour(string label, SerializableColour colour, Action<Vector4> setter)
    {
        var value = new Vector3(colour.Red, colour.Green, colour.Blue);
        if (DrawColourSetting($"Appearance.{label}", label, null, ref value))
            setter(new Vector4(value, 1f));
    }

    private void DrawResponsiveSettingsRow(
        string id, string label, string? description, Action drawControl,
        float controlWidth = 180f, float scale = 1f)
        => DrawResponsiveSettingsRow(
            id, label, description, drawControl,
            SentinelModernSettingsRowLayoutOptions.Default with
            {
                PreferredControlWidth = controlWidth,
                MinimumControlWidth = MathF.Min(controlWidth, 120f),
            },
            scale);

    private void DrawResponsiveSettingsRow(
        string id, string label, string? description, Action drawControl,
        SentinelModernSettingsRowLayoutOptions options, float scale)
    {
        var columns = SentinelModernSettingsRowLayout.ResolveColumns(
            ImGui.GetContentRegionAvail().X, scale, options);
        SentinelModernSettingsRow.Draw(
            id, WrapSettingLabel(label, columns.TextWidth), description, drawControl, options, scale);
    }

    private string WrapSettingLabel(string label, float width)
    {
        var fontSize = ImGui.GetFontSize();
        var textWidth = ImGui.CalcTextSize(label).X;
        if (wrappedLabels.TryGetValue(label, out var cached)
            && cached.Width == width && cached.FontSize == fontSize && cached.TextWidth == textWidth)
            return cached.Text;

        var wrapped = ConfigurationFlowPolicy.WrapLabel(label, width, text => ImGui.CalcTextSize(text).X);
        // Keep only the current measurement per label, even while continuously resizing.
        wrappedLabels[label] = (width, fontSize, textWidth, wrapped);
        return wrapped;
    }

    private void SameLineIfActionFits(string nextLabel)
    {
        var nextWidth = ImGui.CalcTextSize(nextLabel).X + ImGui.GetStyle().FramePadding.X * 2f;
        if (ConfigurationFlowPolicy.FitsInline(
                ImGui.GetItemRectSize().X, nextWidth, ImGui.GetStyle().ItemSpacing.X,
                ImGui.GetContentRegionAvail().X))
            ImGui.SameLine();
    }

    private bool DrawActionButton(string label)
    {
        var available = ImGui.GetContentRegionAvail().X;
        var padding = ImGui.GetStyle().FramePadding;
        var wrapped = WrapSettingLabel(label, MathF.Max(1f, available - padding.X * 2f));
        var textSize = ImGui.CalcTextSize(wrapped);
        ImGui.PushID(label);
        try
        {
            return ImGui.Button(
                $"{wrapped}###Action",
                new Vector2(MathF.Min(available, textSize.X + padding.X * 2f),
                    MathF.Max(ImGui.GetFrameHeight(), textSize.Y + padding.Y * 2f)));
        }
        finally
        {
            ImGui.PopID();
        }
    }

    private static void DrawWrappedBullet(string text)
    {
        ImGui.Bullet();
        ImGui.SameLine();
        ImGui.TextWrapped(text);
    }

    private bool DrawComboSetting(
        string id,
        string label,
        string? description,
        ref int value,
        string[] choices)
    {
        if (!modernThemeActive)
            return ImGui.Combo($"{label}##{id}", ref value, choices, choices.Length);

        var next = value;
        var changed = false;
        DrawResponsiveSettingsRow(
            $"SentinelHUD.Setting.{id}",
            label,
            description,
            () => changed = ImGui.Combo("##Value", ref next, choices, choices.Length),
            controlWidth: 230f,
            scale: ControlScale);
        value = next;
        return changed;
    }

    // Saved values are fractions. ImGui formats and rounds the slider's
    // underlying value, so convert only during actual percentage edits.
    private static bool OpacitySlider(string id, ref float fraction, float minimum)
    {
        var percent = fraction * 100f;
        if (!ImGui.SliderFloat(id, ref percent, minimum * 100f, 100f, "%.0f%%", ImGuiSliderFlags.AlwaysClamp))
            return false;
        fraction = percent / 100f;
        return true;
    }

    private static bool SettingSlider(string id, ref float value, float minimum, float maximum, string format)
        => maximum == 1f && format == "%.0f%%"
            ? OpacitySlider(id, ref value, minimum)
            : ImGui.SliderFloat(id, ref value, minimum, maximum, format);

    private bool DrawSliderSetting(
        string id,
        string label,
        string? description,
        ref float value,
        float minimum,
        float maximum,
        string format)
    {
        if (!modernThemeActive)
            return SettingSlider($"{label}##{id}", ref value, minimum, maximum, format);

        var next = value;
        var changed = false;
        DrawResponsiveSettingsRow(
            $"SentinelHUD.Setting.{id}",
            label,
            description,
            () => changed = SettingSlider("##Value", ref next, minimum, maximum, format),
            controlWidth: 230f,
            scale: ControlScale);
        value = next;
        return changed;
    }

    private bool DrawColourSetting(
        string id,
        string label,
        string? description,
        ref Vector3 value)
    {
        if (!modernThemeActive)
            return ImGui.ColorEdit3($"{label}##{id}", ref value);

        var next = value;
        var changed = false;
        DrawResponsiveSettingsRow(
            $"SentinelHUD.Setting.{id}",
            label,
            description,
            () => changed = ImGui.ColorEdit3("##Value", ref next),
            controlWidth: 230f,
            scale: ControlScale);
        value = next;
        return changed;
    }

    private void DrawHpToggles(bool current, bool maximum, bool percentage,
        Action<bool> setCurrent, Action<bool> setMaximum, Action<bool> setPercentage)
    {
        DrawToggle("Show current HP", current, setCurrent);
        DrawToggle("Show maximum HP", maximum, setMaximum);
        DrawToggle("Show HP percentage", percentage, setPercentage);
    }

    private bool OpenSection(string title)
    {
        if (!modernThemeActive)
            return ImGui.CollapsingHeader(title, ImGuiTreeNodeFlags.DefaultOpen);
        return SentinelModernControls.CollapsingSection(title);
    }

    private static void DrawTab(string title, Action draw)
    {
        if (!ImGui.BeginTabItem(title))
            return;
        try
        {
            ImGui.Spacing();
            draw();
        }
        finally
        {
            ImGui.EndTabItem();
        }
    }

    private bool DrawToggle(string label, bool current, Action<bool> setter)
    {
        if (modernThemeActive)
        {
            var value = current;
            var separator = label.IndexOf("##", StringComparison.Ordinal);
            var visibleLabel = separator >= 0 ? label[..separator] : label;
            var changed = false;
            DrawResponsiveSettingsRow(
                $"SentinelHUD.ToggleRow.{label}",
                visibleLabel,
                null,
                () => changed = SentinelModernSwitch.Draw(
                    $"SentinelHUD.Toggle.{label}",
                    value ? "On" : "Off",
                    ref value,
                    modernShellState.Motion,
                    ControlScale,
                    width: 100f),
                controlWidth: 100f,
                scale: ControlScale);
            if (!changed)
                return false;
            setter(value);
            return true;
        }

        var classicValue = current;
        if (!ImGui.Checkbox(label, ref classicValue))
            return false;
        setter(classicValue);
        return true;
    }

    private void DrawSectionHeader(string title)
    {
        if (!modernThemeActive)
        {
            SentinelUi.SectionHeader(title);
            return;
        }

        SentinelModernUi.SectionHeader(title);
    }

    private void DrawMutedText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!modernThemeActive)
        {
            ImGui.TextDisabled(text);
            return;
        }

        ImGui.PushStyleColor(ImGuiCol.Text, SentinelThemePalette.Muted);
        try
        {
            ImGui.TextWrapped(text);
        }
        finally
        {
            ImGui.PopStyleColor();
        }
    }

    private void Update(Action<Configuration> mutation)
        => configuration.Update(mutation, drawingInspector ? TimeSpan.FromMilliseconds(250) : null);

    private static HudModuleConfiguration GetModule(Configuration config, HudModuleKind kind)
        => kind switch
        {
            HudModuleKind.Player => config.Player,
            HudModuleKind.Target => config.Target,
            HudModuleKind.FocusTarget => config.FocusTarget,
            HudModuleKind.TargetOfTarget => config.TargetOfTarget,
            HudModuleKind.PlayerCast => config.PlayerCast,
            HudModuleKind.TargetCast => config.TargetCast,
            HudModuleKind.CurrencyTracker => config.CurrencyTracker,
            _ => config.TargetingMeCounter,
        };
}

