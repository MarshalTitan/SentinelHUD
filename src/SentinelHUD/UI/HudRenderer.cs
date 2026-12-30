using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Plugin.Services;
using SentinelCore.Configuration;
using SentinelCore.Diagnostics;
using SentinelCore.UI;
using SentinelHUD.Core;
using SentinelHUD.Services;

namespace SentinelHUD.UI;

public sealed partial class HudRenderer
{
    private static readonly Vector2 UnknownWindowSize = new(285f, 120f);
    private readonly ConfigurationCoordinator<Configuration> configuration;
    private readonly HudDataService data;
    private readonly ISelfHighlightService selfHighlight;
    private readonly PlayerPositionMarkerRenderer positionMarker;
    private readonly NativeTargetHpOverlayRenderer nativeTargetOverlay;
    private readonly ActorInteractionRenderer actorInteractions;
    private readonly HudEditorInteractionRenderer hudEditor;
    public NativeUiOcclusionService NativeUiOcclusion { get; }
    private readonly NativeUiDrawClipper nativeUiClipper = new();
    public int NativeUiClippedModules { get; private set; }
    public int NativeUiClippedSharedLayers { get; private set; }
    private readonly IExtendedCameraZoomService cameraZoom;
    private readonly EncounterAwarenessService encounterAwareness;
    public EncounterVisualService EncounterVisuals { get; }
    private readonly PvPThreatTracker pvpThreatTracker;
    private readonly IFontHandle threatCounterFont;
    private readonly CurrencyDataService currencies;
    private readonly CurrencyTrackerRenderer currencyRenderer;
    public CurrencyDataService Currencies => currencies;
    private readonly IGameGui gameGui;
    private readonly IClientState clientState;
    private readonly ICondition condition;
    private readonly DiagnosticBuffer diagnostics;
    private readonly Dictionary<HudModuleKind, LayoutRuntimeState> layoutStates = new();
    private readonly StringBuilder focusTargetLineBuilder = new(192);
    private readonly ArcHudRenderer playerArc = new();
    private readonly ArcHudRenderer targetArc = new();
    private CastSnapshot playerCastSnapshot;
    private CastSnapshot targetCastSnapshot;
    private IGameObject? focusTargetTarget;
    private Vector2 headerMinimum;
    private Vector2 headerMaximum;
    private bool hasHeaderBounds;
    private int renderedMeterCount;
    private float meterOpacity = 1f;
    private HudLook? panelLook;
    private float baseScale = 1f;
    private float PanelScale => baseScale * (panelLook?.TextScale ?? 1f);
    private static bool ShowCasts => HudStudio.For("casts").AllowHud;
    private static bool ShowExperience => HudStudio.For("experience").AllowHud;
    private HudDiagnosticState lastDiagnosticState;
    private bool hasDiagnosticState;

    private readonly GoalReadout goalReadout;
    internal void ClearGoalCache() => goalReadout.Clear();
    private readonly Action<Vector2> moveGoals;
    private readonly PrismBarLink prism;
    public bool PrismLinked => prism.Current.HasValue;
    private PrismBarPalette? HpStyle => configuration.Current.Appearance.FollowPrismHp ? prism.Current : null;
    private PrismBarPalette? MpStyle => configuration.Current.Appearance.FollowPrismMp ? prism.Current : null;
    private Vector4 MpColour => PrismBarPalette.LinkedColour(configuration.Current.Appearance.Mp.ToVector4(), MpStyle?.Mp);

    public HudRenderer(
        ConfigurationCoordinator<Configuration> configuration,
        HudDataService data,
        ISelfHighlightService selfHighlight,
        PlayerPositionMarkerRenderer positionMarker,
        NativeTargetHpOverlayRenderer nativeTargetOverlay,
        ActorInteractionRenderer actorInteractions,
        HudEditorInteractionRenderer hudEditor,
        NativeUiOcclusionService nativeUiOcclusion,
        IExtendedCameraZoomService cameraZoom,
        EncounterAwarenessService encounterAwareness,
        EncounterVisualService encounterVisuals,
        PvPThreatTracker pvpThreatTracker,
        IFontHandle threatCounterFont,
        CurrencyDataService currencies,
        ITextureProvider textures,
        IGameGui gameGui,
        IClientState clientState,
        ICondition condition,
        DiagnosticBuffer diagnostics,
        Func<string?> readGoalPins, Func<string?> readPrismPalette)
    {
        prism = new PrismBarLink(readPrismPalette);
        goalReadout = new GoalReadout(readGoalPins);
        moveGoals = anchor => configuration.Update(c=>
        {
            var t=c.Tracker.Current();
            t.X=anchor.X;
            t.Y=anchor.Y;
        }, TimeSpan.FromMilliseconds(650));
        this.configuration = configuration;
        this.data = data;
        this.selfHighlight = selfHighlight;
        this.positionMarker = positionMarker;
        this.nativeTargetOverlay = nativeTargetOverlay;
        this.actorInteractions = actorInteractions;
        this.hudEditor = hudEditor;
        NativeUiOcclusion = nativeUiOcclusion;
        nativeUiClipper.Mask = nativeUiOcclusion.Mask;
        this.cameraZoom = cameraZoom;
        this.encounterAwareness = encounterAwareness;
        EncounterVisuals = encounterVisuals;
        this.pvpThreatTracker = pvpThreatTracker;
        this.threatCounterFont = threatCounterFont;
        this.currencies = currencies;
        currencyRenderer = new CurrencyTrackerRenderer(textures);
        this.gameGui = gameGui;
        this.clientState = clientState;
        this.condition = condition;
        this.diagnostics = diagnostics;
        foreach (var kind in Enum.GetValues<HudModuleKind>())
            layoutStates[kind] = new LayoutRuntimeState();
    }

    public bool PlayerVisible { get; private set; }
    public bool TargetVisible { get; private set; }
    public bool FocusTargetVisible { get; private set; }
    public bool TargetOfTargetVisible { get; private set; }
    public bool TargetResolved { get; private set; }
    public bool FocusTargetResolved { get; private set; }
    public bool TargetOfTargetResolved { get; private set; }
    public bool FocusTargetTargetResolved { get; private set; }
    public bool SelfHighlightActive => selfHighlight.IsActive;
    public string SelfHighlightState => selfHighlight.StateReason;
    public string SelfHighlightAppliedColour => selfHighlight.AppliedColourName;
    public bool SelfHighlightSupportsArbitraryColour => selfHighlight.SupportsArbitraryColour;
    public bool PositionMarkerActive => positionMarker.IsActive;
    public bool PositionMarkerUsedTerrainProjection => positionMarker.UsedTerrainProjection;
    public string PositionMarkerState => positionMarker.StateReason;
    public bool NativeTargetOverlayActive => nativeTargetOverlay.IsActive;
    public string NativeTargetOverlayState => nativeTargetOverlay.StateReason;
    public Vector2 NativeTargetOverlayAnchor => nativeTargetOverlay.AnchorPosition;
    public Vector2 NativeTargetOverlaySize => nativeTargetOverlay.AnchorSize;
    public bool NativeTargetOverlayTargetExists => nativeTargetOverlay.TargetExists;
    public bool NativeTargetSplitAddonAvailable => nativeTargetOverlay.SplitAddonAvailable;
    public bool NativeTargetSplitAddonVisible => nativeTargetOverlay.SplitAddonVisible;
    public bool NativeTargetCombinedAddonAvailable => nativeTargetOverlay.CombinedAddonAvailable;
    public bool NativeTargetCombinedAddonVisible => nativeTargetOverlay.CombinedAddonVisible;
    public string NativeTargetDetectedAddon => nativeTargetOverlay.DetectedAddonName;
    public string NativeTargetDetectedLayout => nativeTargetOverlay.DetectedLayout;
    public string NativeTargetAnchorSource => nativeTargetOverlay.AnchorSource;
    public string FocusTargetClickState => actorInteractions.LastActionResult;
    public string ActorContextMenuState => actorInteractions.LastContextMenuResult;
    public bool NativeActorContextMenuVisible => actorInteractions.NativeContextMenuVisible;
    public bool ActorInputSuspendedForContextMenu => actorInteractions.ShouldSuspendActorInput;
    public string ActorContextMenuPlacementState => actorInteractions.ContextMenuPlacementState;
    public Vector2 ActorContextMenuPosition => actorInteractions.ContextMenuPosition;
    public Vector2 ActorContextMenuSize => actorInteractions.ContextMenuSize;
    public bool CameraZoomActive => cameraZoom.IsActive;
    public string CameraZoomState => cameraZoom.StateReason;
    public string? CameraConflict => cameraZoom.ConflictingPluginName;
    public float CameraCurrentMaximum => cameraZoom.CurrentMaximum;
    public bool EncounterAwarenessEnabled => encounterAwareness.IsEnabled;
    public bool PlayerInDanger => encounterAwareness.IsPlayerInDanger;
    public int EncounterHazardCount => encounterAwareness.ActiveHazardCount;
    public string EncounterNativeState => encounterAwareness.NativeState;
    public string EncounterSplatoonState => encounterAwareness.SplatoonState;
    public bool SplatoonInstalled => encounterAwareness.SplatoonInstalled;
    public bool SplatoonConnected => encounterAwareness.SplatoonConnected;
    public string ActiveEncounter => encounterAwareness.ActiveEncounter;
    public bool TargetingMeCounterVisible { get; private set; }
    public PvPThreatSnapshot PvPThreat => pvpThreatTracker.Current;

    public void UpdateGameState()
    {
        var config = configuration.Current;
        var localPlayer = data.LocalPlayer;
        var appearance = config.Appearance;
        prism.Refresh(config.Enabled && localPlayer != null && clientState.IsLoggedIn
            && (appearance.FollowPrismHp || appearance.FollowPrismMp || appearance.FollowPrismXp),
            Environment.TickCount64);
        var isDead = localPlayer is not null && (localPlayer.IsDead || localPlayer.CurrentHp == 0);
        cameraZoom.Update(config.Camera, config.Enabled, isDead);
        selfHighlight.Update(config.SelfHighlight, config.Enabled);
        encounterAwareness.Update(config.EncounterAwareness, config.Enabled,
            clientState.IsLoggedIn, clientState.TerritoryType, localPlayer);
        EncounterVisuals.Update(config.EncounterAwareness,
            config.Enabled && clientState.IsLoggedIn && localPlayer is not null
            && !condition[ConditionFlag.BetweenAreas] && !condition[ConditionFlag.BetweenAreas51],
            clientState.IsLoggedIn ? clientState.TerritoryType : 0, localPlayer, data.Target);
        pvpThreatTracker.Update(config.TargetingMeCounter, config.Enabled);
        currencies.Update(config.CurrencyTracker, config.Enabled, clientState.IsLoggedIn && localPlayer is not null);
    }

    public void Draw()
    {
        Gauges.Clear();
        painted = HudReplacements.None;
        HealthState = ManaState = CastState = ExperienceState = BarState.Pending;
        LastFailure = "";
        actorInteractions.RefreshContextMenuState();
        var viewport = ImGui.GetMainViewport();
        var config = configuration.Current;
        NativeUiOcclusion.Update(config.RespectNativeWindows && config.Enabled
            && clientState.IsLoggedIn && !gameGui.GameUiHidden, viewport.Pos, viewport.Size,
            config.Enabled && clientState.IsLoggedIn && !gameGui.GameUiHidden);
        NativeUiClippedModules = 0; NativeUiClippedSharedLayers = 0;
        var background = ImGui.GetBackgroundDrawList();
        var foreground = ImGui.GetForegroundDrawList();
        var firstBackgroundIndex = (uint)background.IdxBuffer.Size;
        var firstForegroundIndex = (uint)foreground.IdxBuffer.Size;
        try { DrawGameplay(); }
        finally
        {
            if (nativeUiClipper.Apply(background, firstBackgroundIndex)) NativeUiClippedSharedLayers++;
            if (nativeUiClipper.Apply(foreground, firstForegroundIndex)) NativeUiClippedSharedLayers++;
        }
    }

    // Window styling and the resource links are independent preferences.
    private Vector4 headingColour;
    private bool obsidian;

    private void DrawGameplay()
    {
        var config = configuration.Current;
        obsidian = Appearance.Resolve((int)config.Appearance.ConfigurationTheme) == Obsidian.Theme;
        headingColour = obsidian ? Obsidian.Color(Obsidian.Mint) : SentinelPalette.HeaderGold;
        actorInteractions.BeginFrame();
        hudEditor.BeginFrame();
        ResetVisibilityState();
        var runtime = GetRuntimeVisibilityState();
        var player = config.Enabled ? data.LocalPlayer : null;
        DrawVitals(config,runtime,player);
        var target = config.Enabled ? data.Target : null;

        positionMarker.Draw(config.PlayerPositionMarker, config.Enabled, player,
            runtime.IsLoggedIn, runtime.IsInCombat, runtime.IsInDuty,
            encounterAwareness.IsPlayerInDanger, config.EncounterAwareness.Palette);
        nativeTargetOverlay.Draw(config.Target.NativeHpOverlay, config.Enabled && HudStudio.For("target").AllowHud,
            runtime.IsLoggedIn, runtime.IsInCombat, target);

        goalReadout.Draw(config, config.Enabled && !gameGui.GameUiHidden && runtime.IsLoggedIn
            && player != null && !condition[ConditionFlag.BetweenAreas] && !condition[ConditionFlag.BetweenAreas51], obsidian,
            NativeUiOcclusion.Mask, moveGoals);
        if (!config.Enabled || gameGui.GameUiHidden)
        {
            RecordState(config);
            return;
        }

        var focus = data.FocusTarget;

        var sameActor = CastSnapshot.SameActor(player?.GameObjectId ?? 0, target?.GameObjectId ?? 0);
        targetCastSnapshot = CastSnapshot.ForTarget(player?.GameObjectId ?? 0, playerCastSnapshot,
            target?.GameObjectId ?? 0, sameActor ? playerCastSnapshot : data.GetCastSnapshot(target));
        var targetOfTarget = data.ResolveTargetOfTarget(target);
        focusTargetTarget = data.ResolveTargetOfTarget(focus);
        TargetResolved = target is not null;
        FocusTargetResolved = focus is not null;
        TargetOfTargetResolved = targetOfTarget is not null;
        FocusTargetTargetResolved = focusTargetTarget is not null;

        if (ShouldDrawModule(config.Target, config.Locked, runtime) && (target is not null || !config.Locked))
        {
            if (HudStudio.For("target").AllowHud)
            {
                DrawModule(HudModuleKind.Target, config.Target, config, target, DrawTarget);
                TargetVisible = true;
            }
            else if (target != null)
                DrawAttachmentsOnly(HudModuleKind.Target, config.Target, config, target);
        }
        if (ShouldDrawModule(config.FocusTarget, config.Locked, runtime) && (focus is not null || !config.Locked))
        {
            if (HudStudio.For("focus").AllowHud)
            {
                DrawModule(HudModuleKind.FocusTarget, config.FocusTarget, config, focus, DrawFocusTarget);
                FocusTargetVisible = true;
            }
            else if (focus != null)
                DrawAttachmentsOnly(HudModuleKind.FocusTarget, config.FocusTarget, config, focus);
        }
        if (ShouldDrawModule(config.TargetOfTarget, config.Locked, runtime)
            && (targetOfTarget is not null || !config.Locked))
        {
            DrawModule(HudModuleKind.TargetOfTarget, config.TargetOfTarget, config,
                targetOfTarget, DrawTargetOfTarget);
            TargetOfTargetVisible = true;
        }
        if (ShouldDrawThreatCounter(config.TargetingMeCounter, config.Locked,
                pvpThreatTracker.Current))
        {
            DrawModule(HudModuleKind.TargetingMeCounter, config.TargetingMeCounter, config,
                null, DrawTargetingMeCounter, actorRequired: false, transparentBackground: true);
            TargetingMeCounterVisible = true;
        }

        if (ShowCasts)
        {
            DrawSeparateCast(HudModuleKind.TargetCast, config.TargetCast, config, target, runtime);
        }
        if (ShouldDrawModule(config.CurrencyTracker, config.Locked, runtime))
            DrawModule(HudModuleKind.CurrencyTracker, config.CurrencyTracker, config, null,
                DrawCurrencies, actorRequired: false, transparentBackground: true);

        if (config.Locked)
        {
            if (!actorInteractions.ShouldSuspendActorInput)
                actorInteractions.Draw(NativeUiOcclusion.Mask, obsidian);
        }
        else
        {
            hudEditor.Draw(NativeUiOcclusion.Mask);
        }
        RecordState(config);
    }

    public void RequestRepositionAll()
    {
        foreach (var state in layoutStates.Values)
            state.ApplySavedPosition = true;
    }

    public void RequestReposition(HudModuleKind kind) => layoutStates[kind].ApplySavedPosition = true;

    public void ResetModuleLayout(HudModuleKind kind)
    {
        configuration.Update(config => GetModule(config, kind).Layout = GetDefaultModule(kind).Layout);
        RequestReposition(kind);
    }

    public void ResetAllLayouts()
    {
        configuration.Update(config =>
        {
            config.Tracker.Current().ResetPosition();
            foreach (var kind in Enum.GetValues<HudModuleKind>())
                GetModule(config, kind).Layout = GetDefaultModule(kind).Layout;
        });
        RequestRepositionAll();
    }

    public void CopyAppearanceToOtherModules(HudModuleKind sourceKind)
    {
        configuration.Update(config =>
        {
            var source = GetModule(config, sourceKind);
            foreach (var kind in Enum.GetValues<HudModuleKind>())
            {
                if (kind == sourceKind)
                    continue;
                var target = GetModule(config, kind);
                target.Scale = source.Scale;
                target.Width = source.Width;
                target.BarHeight = source.BarHeight;
                target.Opacity = source.Opacity;
                target.BorderEnabled = source.BorderEnabled;
                target.BorderOpacity = source.BorderOpacity;
                target.HpTextAlignment = source.HpTextAlignment;
                target.NumberFormat = source.NumberFormat;
            }
        });
        RequestRepositionAll();
    }

    public void RestoreCameraDefaults() => cameraZoom.Restore();
    public void RetryCameraZoom() => cameraZoom.RetryAfterConflict();

    // An inline cast or XP meter keeps its own owner even if its parent frame is native.
    // Keep the saved anchor, suppress the parent frame, actions and empty background.
    private void DrawAttachmentsOnly(HudModuleKind kind, HudModuleConfiguration module, Configuration root, IGameObject actor)
    {
        var xp = module is PlayerModuleConfiguration { ShowExperience: true } && ShowExperience;
        var cast = ShowCasts && actor is IBattleChara && (module switch
        {
            PlayerModuleConfiguration => CastPresentationPolicy.ShowAttached(module, root.PlayerCast) && playerCastSnapshot.IsCasting,
            TargetModuleConfiguration => CastPresentationPolicy.ShowAttached(module, root.TargetCast) && targetCastSnapshot.IsCasting,
            FocusTargetModuleConfiguration => true,
            _ => false,
        });
        if (xp || cast)
            DrawModule(kind, module, root, actor, DrawAttachedMeters, transparentBackground: true, attachmentsOnly: true);
    }

    private void DrawAttachedMeters(IGameObject? actor, HudModuleConfiguration module)
    {
        if (module is PlayerModuleConfiguration player)
        {
            if (ExperienceState == BarState.Pending && experience is { } gauge)
            {
                var before = ImGui.GetWindowDrawList().IdxBuffer.Size;
                var xpStart = ImGui.GetCursorScreenPos();
                DrawExperience(player,gauge);
                xpArea = ContentBounds(xpStart);
                if (ImGui.GetWindowDrawList().IdxBuffer.Size > before) painted |= HudReplacements.Experience;
            }
            if (!configuration.Current.PlayerCast.Enabled && CastState == BarState.Pending)
            {
                var before = ImGui.GetWindowDrawList().IdxBuffer.Size;
                var castStart = ImGui.GetCursorScreenPos();
                if (playerCastSnapshot.IsCasting)
                    DrawCast(playerCastSnapshot,player,player.ShowCastName,player.ShowCastBar,
                        player.ShowCastPercentage,player.ShowCastRemainingTime);
                else if (!configuration.Current.Locked)
                    DrawMeter(.62f,0f,player.BarHeight,"Cast preview",player.HpTextAlignment,
                        SentinelPalette.AccentBlue,Vector4.Zero,resourceLook:HudStudio.For("casts").Look);
                castArea = ContentBounds(castStart);
                if (ImGui.GetWindowDrawList().IdxBuffer.Size > before) painted |= HudReplacements.Casts;
            }
            return;
        }
        if (!ShowCasts || actor is not IBattleChara battle) return;
        switch (module)
        {
            case TargetModuleConfiguration t when CastPresentationPolicy.ShowAttached(t, configuration.Current.TargetCast):
                DrawCast(targetCastSnapshot, t, t.ShowCastName, t.ShowCastBar, t.ShowCastPercentage, false);
                break;
            case FocusTargetModuleConfiguration f:
                DrawCast(data.GetCastSnapshot(battle), f, f.ShowCastName, f.ShowCastBar, f.ShowCastPercentage, false);
                break;
        }
    }

    private void DrawModule(HudModuleKind kind, HudModuleConfiguration module, Configuration root,
        IGameObject? actor, Action<IGameObject?, HudModuleConfiguration> drawContent,
        bool actorRequired = true, bool transparentBackground = false, bool attachmentsOnly = false)
    {
        var viewport = ImGui.GetMainViewport();
        var state = layoutStates[kind];
        using var style = SentinelStyleScope.PushWindow(module.Scale * root.GlobalScale);
        var layoutSize = new Vector2(module.Width, state.LastContentSize.Y);
        var desiredPosition = LayoutPolicy.ToPixelPosition(module.Layout, viewport.WorkPos,
            viewport.WorkSize, layoutSize);
        var component = SharedHudPolicy.Component(kind);
        // Keep player bars at their saved anchors when replacing native gauges.
        // Other stock widgets (including CP/GP) remain placement obstacles.
        var own = HudReplacements.None;
        if (kind == HudModuleKind.Player && actor is ICharacter owner)
        {
            if (!attachmentsOnly && data.IsCombatJob(owner) && owner.MaxMp > 0 &&
                root.Player.MpDisplay is MpDisplayMode.BarOnly or MpDisplayMode.BarAndText)
                own |= HudReplacements.Parameters;
            if (experience != null) own |= HudReplacements.Experience;
            if (CastPresentationPolicy.ShowAttached(root.Player,root.PlayerCast) && playerCastSnapshot.IsCasting && root.Player.ShowCastBar && ShowCasts)
                own |= HudReplacements.Casts;
        }
        if (kind == HudModuleKind.PlayerCast && root.PlayerCast.ShowCastBar) own |= HudReplacements.Casts;
        if (root.Locked && component != null)
            desiredPosition = SharedHudPolicy.AvoidNative(desiredPosition, layoutSize, viewport.WorkPos,
                viewport.WorkSize, NativeUiOcclusion.Obstacles(own));
        panelLook = component == null || attachmentsOnly ? null : HudStudio.For(component).Look;
        baseScale = module.Scale * root.GlobalScale;
        var panelOpacity = (panelLook?.Opacity ?? module.Opacity) * root.GlobalOpacity;
        ImGui.SetNextWindowPos(desiredPosition, ImGuiCond.Always);

        // A fixed width and measured height avoids inheriting an auto-fit width
        // from an empty or previously suppressed frame.
        ImGui.SetNextWindowSize(new Vector2(module.Width, 0f), ImGuiCond.Always);
        ImGui.SetNextWindowBgAlpha(panelOpacity * ((panelLook?.Background >> 24) / 255f ?? 1f));
        var arc = !attachmentsOnly && kind is HudModuleKind.Player or HudModuleKind.Target && module.BarStyle == HudBarStyle.Arc;
        var currency = kind == HudModuleKind.CurrencyTracker;
        if (currency) ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        var thickness = panelLook?.Thickness ?? (module.BorderEnabled ? 1f : 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, arc ? 0f : thickness);
        ImGui.PushStyleVar(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha
            * (arc || module is CastModuleConfiguration ? module.Opacity * root.GlobalOpacity : 1f));
        if (panelLook?.Rounding is { } rounding) ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, rounding);
        var borderColour = PrismMeter.ColourOr(panelLook?.Border, headingColour with { W = module.BorderOpacity });
        borderColour.W *= root.GlobalOpacity;
        ImGui.PushStyleColor(ImGuiCol.Border, borderColour);
        var savedHeading = headingColour;
        var colours = 1;
        if (obsidian || panelLook?.Background != null)
        {
            ImGui.PushStyleColor(ImGuiCol.WindowBg, PrismMeter.ColourOr(panelLook?.Background, Obsidian.Color(0x141618)));
            colours++;
        }
        if (obsidian || panelLook?.Text != null)
        {
            headingColour = PrismMeter.ColourOr(panelLook?.Text, savedHeading);
            ImGui.PushStyleColor(ImGuiCol.Text, PrismMeter.ColourOr(panelLook?.Text, Obsidian.Color(Obsidian.Ink)));
            ImGui.PushStyleColor(ImGuiCol.TextDisabled, PrismMeter.ColourOr(panelLook?.Text, Obsidian.Color(Obsidian.Silver)));
            colours += 2;
        }
        try
        {
            var flags = ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoScrollbar
                        | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoSavedSettings
                        | ImGuiWindowFlags.NoDocking | ImGuiWindowFlags.NoNav
                        | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoInputs
                        | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoTitleBar;
            if (transparentBackground || arc)
                flags |= ImGuiWindowFlags.NoBackground;

            var title = kind switch
            {
                HudModuleKind.Player => "Player##SentinelHUD-Player",
                HudModuleKind.Target => "Target##SentinelHUD-Target",
                HudModuleKind.FocusTarget => "Focus Target##SentinelHUD-FocusTarget",
                HudModuleKind.TargetOfTarget => "Target of Target##SentinelHUD-TargetOfTarget",
                HudModuleKind.PlayerCast => "Player Cast##SentinelHUD-PlayerCast",
                HudModuleKind.TargetCast => "Target Cast##SentinelHUD-TargetCast",
                HudModuleKind.CurrencyTracker => "Currency Tracker##SentinelHUD-CurrencyTracker",
                _ => "Targeting Me Counter##SentinelHUD-TargetingMeCounter",
            };
            var began = ImGui.Begin(title, flags);
            var moduleDrawList = ImGui.GetWindowDrawList();
            var firstIndex = moduleDrawList.IdxBuffer.Size;
            var measured = ImGui.IsWindowAppearing();
            try
            {
                ImGui.SetWindowFontScale(PanelScale);
                hasHeaderBounds = false;
                renderedMeterCount = 0;
                meterOpacity = module.Opacity * root.GlobalOpacity;
                if (began)
                {
                    if (actorRequired && actor is null && arc)
                        DrawArcPreview(kind, module);
                    else if (actorRequired && actor is null)
                        SentinelUi.MutedText("No actor resolved — drag this module into place.");
                    else
                        drawContent(actor, module);
                }

                if (kind == HudModuleKind.PlayerCast && moduleDrawList.IdxBuffer.Size > firstIndex)
                    painted |= HudReplacements.Casts;

                var actualPosition = ImGui.GetWindowPos();
                var actualSize = ImGui.GetWindowSize();
                var reachablePosition = LayoutPolicy.KeepReachable(actualPosition,
                    viewport.WorkPos, viewport.WorkSize, actualSize);
                if (Vector2.DistanceSquared(actualPosition, reachablePosition) > 0.25f)
                {
                    actualPosition = reachablePosition;
                    ImGui.SetWindowPos(actualPosition, ImGuiCond.Always);
                }

                state.LastContentSize = actualSize.X > 0f && actualSize.Y > 0f
                    ? actualSize
                    : UnknownWindowSize;
                state.LastViewportPosition = viewport.WorkPos;
                state.LastViewportSize = viewport.WorkSize;
                state.ApplySavedPosition = false;

                var maximum = actualPosition + state.LastContentSize;
                if (!root.Locked && !attachmentsOnly)
                {
                    hudEditor.Register(kind, actualPosition, maximum, module.Width,
                        module.BarHeight, renderedMeterCount, arc, module.ArcHeight,
                        module.Scale * root.GlobalScale);
                }
                else if (!attachmentsOnly && actor is not null && (module.ClickToTarget || module.RightClickContextMenu))
                {
                    if (arc)
                    {
                        // Non-character targets have no arcs; never reuse the previous actor's track regions.
                        if (began && actor is ICharacter)
                            actorInteractions.RegisterArc(kind == HudModuleKind.Player ? playerArc : targetArc,
                                actor.GameObjectId, module.ClickToTarget, module.RightClickContextMenu,
                                actualPosition, maximum);
                    }
                    else if (module.ClickableArea == ModuleClickableArea.WholeModule)
                        actorInteractions.Register(actualPosition, maximum, actor.GameObjectId,
                            module.ClickToTarget, module.RightClickContextMenu);
                    else if (hasHeaderBounds)
                        actorInteractions.Register(headerMinimum, headerMaximum, actor.GameObjectId,
                            module.ClickToTarget, module.RightClickContextMenu,
                            placementMinimum: actualPosition, placementMaximum: maximum);
                }
            }
            finally
            {
                ImGui.End();
                if (NativeUiOcclusion.Mask.Intersects(ScreenRectangle.FromPositionSize(
                    desiredPosition, state.LastContentSize)) && nativeUiClipper.Apply(moduleDrawList))
                    NativeUiClippedModules++;
                FinishVitals(kind,began && !measured,moduleDrawList.IdxBuffer.Size > firstIndex,
                    desiredPosition,state.LastContentSize,viewport.Pos,viewport.Size,root);
            }
        }
        finally
        {
            ImGui.PopStyleColor(colours);
            ImGui.PopStyleVar((currency ? 3 : 2) + (panelLook?.Rounding != null ? 1 : 0));
            headingColour = savedHeading;
            panelLook = null;
        }
    }

    private void DrawPlayer(IGameObject? actor, HudModuleConfiguration baseConfiguration)
    {
        var config = (PlayerModuleConfiguration)baseConfiguration;
        var start = ImGui.GetWindowDrawList().IdxBuffer.Size;
        if (actor is not ICharacter character)
        {
            if (configuration.Current.Locked) return;
            if (config.BarStyle == HudBarStyle.Arc) DrawArcPreview(HudModuleKind.Player,config);
            else
            {
                DrawMeter(.76f,0f,config.BarHeight,"HP preview",config.HpTextAlignment,
                    configuration.Current.Appearance.PlayerHealth.ToVector4(),Vector4.Zero);
                if (config.MpDisplay != MpDisplayMode.Off)
                    DrawMeter(.54f,0f,config.BarHeight,"MP preview",config.HpTextAlignment,MpColour,Vector4.Zero);
            }
            if (ImGui.GetWindowDrawList().IdxBuffer.Size > start) painted |= HudReplacements.Parameters;
            DrawAttachedMeters(null,config);
            return;
        }
        if (config.BarStyle == HudBarStyle.Arc)
        {
            DrawActorArc(actor, character, HudModuleKind.Player, config, config.MpDisplay,
                config.ShieldDisplay, config.ShowName, config.ShowLevel, config.ShowJob, config.ShowRole);
            hpArea = ArcBounds(false);
            mpArea = ArcBounds(true);
        }
        else
        {
            DrawCompactHeader(actor, character, config.ShowName, config.ShowJob, config.ShowRole,
                config.ShowLevel, true);
            var hpStart = ImGui.GetCursorScreenPos();
            DrawHealth(character, actor, HudModuleKind.Player, config, config.ShieldDisplay);
            hpArea = ContentBounds(hpStart);
            DrawShieldText(character, config.ShieldDisplay);
            var mpStart = ImGui.GetCursorScreenPos();
            DrawMp(character, config, config.MpDisplay);
            mpArea = ContentBounds(mpStart);
        }
        if (ImGui.GetWindowDrawList().IdxBuffer.Size > start) painted |= HudReplacements.Parameters;
        DrawAttachedMeters(actor, config);
        if (config.ShowStatuses && actor is IBattleChara battleChara)
            DrawStatuses(battleChara);
    }

    private void DrawTarget(IGameObject? actor, HudModuleConfiguration baseConfiguration)
    {
        var config = (TargetModuleConfiguration)baseConfiguration;
        if (actor is null)
            return;
        if (actor is ICharacter character)
        {
            if (config.BarStyle == HudBarStyle.Arc)
                DrawActorArc(actor, character, HudModuleKind.Target, config, config.MpDisplay,
                    config.ShieldDisplay, config.ShowName, config.ShowLevel, config.ShowJob, config.ShowRole);
            else
            {
                DrawCompactHeader(actor, character, config.ShowName, config.ShowJob, config.ShowRole,
                    config.ShowLevel, actor.ObjectKind == ObjectKind.Pc);
                DrawHealth(character, actor, HudModuleKind.Target, config, config.ShieldDisplay);
                DrawShieldText(character, config.ShieldDisplay);
                DrawMp(character, config, config.MpDisplay);
            }
        }
        else if (config.ShowName)
        {
            var headerStart = ImGui.GetCursorScreenPos();
            ImGui.TextColored(headingColour, actor.Name.TextValue);
            CaptureHeader(headerStart);
        }
        if (config.ShowDistance && (config.BarStyle != HudBarStyle.Arc || actor is not ICharacter))
            ImGui.TextUnformatted(HudFormatting.Distance(data.GetDistance(actor)));
        DrawAttachedMeters(actor, config);
        if (config.ShowStatuses && actor is IBattleChara battleChara)
            DrawStatuses(battleChara);
    }

    private void DrawActorArc(IGameObject actor, ICharacter character, HudModuleKind kind,
        HudModuleConfiguration module, MpDisplayMode mpMode, ShieldDisplayMode shieldMode,
        bool showName, bool showLevel, bool showJob, bool showRole)
    {
        var metadata = showLevel ? $"Lv.{character.Level}" : string.Empty;
        if (actor.ObjectKind == ObjectKind.Pc && showJob && data.GetJob(actor) is { } job)
            metadata = AppendHeaderPart(metadata, job.Abbreviation);
        if (actor.ObjectKind == ObjectKind.Pc && showRole)
            metadata = AppendHeaderPart(metadata, data.GetRoleName(actor));
        var (current, maximum, percentage) = GetHpVisibility(module);
        var hpText = ArcTextPolicy.HpCurrent(character.CurrentHp, module, current);
        var mpText = character.MaxMp > 0 && mpMode is MpDisplayMode.TextOnly or MpDisplayMode.BarAndText
            ? ArcTextPolicy.Values(character.CurrentMp, character.MaxMp, module) : string.Empty;
        var shieldText = character.ShieldPercentage > 0 && shieldMode is ShieldDisplayMode.TextOnly or ShieldDisplayMode.BarAndText
            ? $"Shield {HudFormatting.Shield(character.MaxHp, character.ShieldPercentage)}" : string.Empty;
        var text = new ArcReadout(showName ? actor.Name.TextValue : string.Empty, metadata,
            hpText, mpText, shieldText,
            kind == HudModuleKind.Target && configuration.Current.Target.ShowDistance
                ? HudFormatting.Distance(data.GetDistance(actor)) : string.Empty,
            ArcTextPolicy.Percentage(character.CurrentHp, character.MaxHp, module, percentage),
            ArcTextPolicy.Percentage(character.CurrentMp, character.MaxMp, module, mpText.Length > 0),
            ArcTextPolicy.HpMaximum(character.MaxHp, module, maximum));
        var fraction = character.MaxHp == 0 ? 0f : Math.Clamp((float)character.CurrentHp / character.MaxHp, 0f, 1f);
        var shield = shieldMode is ShieldDisplayMode.BarOnly or ShieldDisplayMode.BarAndText
            ? character.ShieldPercentage / 100f : 0f;
        DrawArc(kind, module, fraction, shield,
            character.MaxMp == 0 ? 0f : (float)character.CurrentMp / character.MaxMp,
            character.MaxMp > 0 && mpMode is MpDisplayMode.BarOnly or MpDisplayMode.BarAndText,
            text, ResolveHealthColour(actor, kind, fraction));
    }

    private void DrawArc(HudModuleKind kind, HudModuleConfiguration module, float hp, float shield,
        float mp, bool showMp, ArcReadout text, Vector4 colour)
    {
        var root = configuration.Current;
        var renderer = kind == HudModuleKind.Player ? playerArc : targetArc;
        renderer.Draw(module, kind,
            module.Scale * root.GlobalScale, module.Opacity * root.GlobalOpacity,
            hp, shield, mp, showMp, text, colour,
            PrismMeter.ColourOr(panelLook?.Foreground, MpColour), root.Appearance.Shield.ToVector4(),
            HpStyle, MpStyle, panelLook, root.GlobalOpacity);
        hasHeaderBounds = renderer.HeaderBounds.Visible;
        headerMinimum = renderer.HeaderBounds.Minimum;
        headerMaximum = renderer.HeaderBounds.Maximum;
    }

    private void DrawArcPreview(HudModuleKind kind, HudModuleConfiguration module)
    {
        var root = configuration.Current;
        var isPlayer = kind == HudModuleKind.Player;
        var showName = isPlayer ? root.Player.ShowName : root.Target.ShowName;
        var showLevel = isPlayer ? root.Player.ShowLevel : root.Target.ShowLevel;
        var mp = isPlayer ? root.Player.MpDisplay : root.Target.MpDisplay;
        var shield = isPlayer ? root.Player.ShieldDisplay : root.Target.ShieldDisplay;
        var (current, maximum, percentage) = GetHpVisibility(module);
        var hpText = ArcTextPolicy.HpCurrent(120000, module, current);
        var text = new ArcReadout(showName ? (isPlayer ? "Player preview" : "Target preview") : string.Empty,
            showLevel ? "Lv.100" : string.Empty, hpText,
            mp is MpDisplayMode.TextOnly or MpDisplayMode.BarAndText
                ? ArcTextPolicy.Values(8000, 10000, module) : string.Empty,
            shield is ShieldDisplayMode.TextOnly or ShieldDisplayMode.BarAndText ? "Shield 20%" : string.Empty,
            !isPlayer && root.Target.ShowDistance ? "10.0y" : string.Empty,
            ArcTextPolicy.Percentage(120000, 150000, module, percentage),
            ArcTextPolicy.Percentage(8000, 10000, module, mp is MpDisplayMode.TextOnly or MpDisplayMode.BarAndText),
            ArcTextPolicy.HpMaximum(150000, module, maximum));
        var colour = isPlayer ? PrismBarPalette.LinkedColour(root.Appearance.PlayerHealth.ToVector4(), HpStyle?.Hp)
            : root.Appearance.HostileHealth.ToVector4();
        colour = HpColourPolicy.Resolve(isPlayer ? root.Appearance.PlayerHpColourMode : root.Appearance.TargetHpColourMode, 0.8f, colour);
        DrawArc(kind, module, 0.8f, shield is ShieldDisplayMode.BarOnly or ShieldDisplayMode.BarAndText ? 0.2f : 0f,
            0.8f, mp is MpDisplayMode.BarOnly or MpDisplayMode.BarAndText, text, colour);
    }

    private void DrawCurrencies(IGameObject? _, HudModuleConfiguration module)
    {
        currencyRenderer.Draw((CurrencyTrackerConfiguration)module, currencies.Snapshot,
            module.Scale * configuration.Current.GlobalScale, module.Opacity * configuration.Current.GlobalOpacity,
            !configuration.Current.Locked);
        renderedMeterCount = currencyRenderer.RowCount;
    }

    private void DrawSeparateCast(HudModuleKind kind, CastModuleConfiguration cast, Configuration root,
        IGameObject? actor, RuntimeVisibilityState runtime)
    {
        if (root.Locked && !cast.ShowCastBar && !cast.ShowCastName
            && !cast.ShowCastPercentage && !cast.ShowCastRemainingTime) return;
        var snapshot = kind == HudModuleKind.PlayerCast ? playerCastSnapshot : targetCastSnapshot;
        if (!CastPresentationPolicy.ShowSeparate(cast, root.Locked,
                snapshot.IsCasting, runtime.IsLoggedIn, runtime.IsInCombat, runtime.IsInDuty)) return;
        DrawModule(kind, cast, root, actor, kind == HudModuleKind.PlayerCast ? DrawPlayerCastContent : DrawTargetCastContent,
            actorRequired: false, transparentBackground: true);
    }

    private void DrawPlayerCastContent(IGameObject? _, HudModuleConfiguration module)
        => DrawSeparateCastContent(playerCastSnapshot, module);

    private void DrawTargetCastContent(IGameObject? _, HudModuleConfiguration module)
        => DrawSeparateCastContent(targetCastSnapshot, module);

    private void DrawSeparateCastContent(CastSnapshot snapshot, HudModuleConfiguration module)
    {
        var cast = (CastModuleConfiguration)module;
        if (snapshot.IsCasting)
            DrawCast(snapshot, cast, cast.ShowCastName, cast.ShowCastBar,
                cast.ShowCastPercentage, cast.ShowCastRemainingTime);
        else if (!configuration.Current.Locked)
        {
            var text = cast.ShowCastName ? "Cast preview" : string.Empty;
            if (cast.ShowCastPercentage) text += " 62%";
            if (cast.ShowCastRemainingTime) text += " 1.1s";
            if (cast.ShowCastBar) DrawMeter(0.62f, 0f, cast.BarHeight, text,
                cast.HpTextAlignment, PrismMeter.ColourOr(panelLook?.Foreground, SentinelPalette.AccentBlue), Vector4.Zero);
            else ImGui.TextWrapped(text.Length > 0 ? text : "Cast preview (all fields off)");
        }
    }

    private void DrawFocusTarget(IGameObject? actor, HudModuleConfiguration baseConfiguration)
    {
        var config = (FocusTargetModuleConfiguration)baseConfiguration;
        if (actor is null)
            return;
        if (config.ShowName)
        {
            var headerStart = ImGui.GetCursorScreenPos();
            ImGui.TextColored(headingColour, actor.Name.TextValue);
            CaptureHeader(headerStart);
        }
        if (actor is ICharacter character)
        {
            DrawHealth(character, actor, HudModuleKind.FocusTarget, config, config.ShieldDisplay);
            DrawShieldText(character, config.ShieldDisplay);
            DrawMp(character, config, config.MpDisplay);
        }
        if (config.ShowDistance)
            ImGui.TextUnformatted(HudFormatting.Distance(data.GetDistance(actor)));
        DrawAttachedMeters(actor, config);
        DrawFocusTargetTarget(config);
    }

    private void DrawTargetOfTarget(IGameObject? actor, HudModuleConfiguration baseConfiguration)
    {
        var config = (TargetOfTargetModuleConfiguration)baseConfiguration;
        if (actor is null)
            return;
        if (config.ShowName)
        {
            var headerStart = ImGui.GetCursorScreenPos();
            ImGui.TextColored(headingColour, actor.Name.TextValue);
            CaptureHeader(headerStart);
        }
        if (actor is ICharacter character)
            DrawHealth(character, actor, HudModuleKind.TargetOfTarget, config, ShieldDisplayMode.Off);
        if (config.ShowDistance)
            ImGui.TextUnformatted(HudFormatting.Distance(data.GetDistance(actor)));
    }

    private void DrawTargetingMeCounter(IGameObject? _, HudModuleConfiguration baseConfiguration)
    {
        const float atlasFontSize = 128f;
        var config = (TargetingMeCounterConfiguration)baseConfiguration;
        var snapshot = pvpThreatTracker.Current;
        var root = configuration.Current;
        var opacity = Math.Clamp(config.Opacity * root.GlobalOpacity, 0.05f, 1f);
        var colour = ResolveThreatColour(config, snapshot);
        colour.W *= opacity;
        var overallScale = config.Scale * root.GlobalScale;
        var normalFontBaseSize = Math.Max(1f, ImGui.GetFontSize() / Math.Max(0.01f, overallScale));

        ImGui.PushStyleVar(ImGuiStyleVar.Alpha, opacity);
        try
        {
            using (threatCounterFont.Push())
            {
                ImGui.SetWindowFontScale(overallScale * config.NumberSize / atlasFontSize);
                DrawCenteredText(snapshot.TargeterCount.ToString(), colour);
            }

            ImGui.SetWindowFontScale(overallScale);
            if (config.ShowJobs && snapshot.Targeters.Count > 0)
            {
                ImGui.SetWindowFontScale(overallScale * config.JobTextSize / normalFontBaseSize);
                DrawCenteredText(string.Join("  ", snapshot.Targeters.Select(targeter =>
                    targeter.JobAbbreviation)), colour);
            }

            if (config.ShowTargeterDetails && snapshot.Targeters.Count > 0)
            {
                ImGui.SetWindowFontScale(overallScale * config.DetailTextSize / normalFontBaseSize);
                foreach (var targeter in snapshot.Targeters)
                    DrawCenteredText($"{targeter.JobAbbreviation}  {targeter.Name}  {targeter.Distance:0.0}y",
                        colour);
            }

            if (!root.Locked && !snapshot.Active)
            {
                ImGui.SetWindowFontScale(overallScale);
                DrawCenteredText("Targeting Me Counter", colour);
            }
        }
        finally
        {
            ImGui.SetWindowFontScale(overallScale);
            ImGui.PopStyleVar();
        }
    }

    private static void DrawCenteredText(string text, Vector4 colour)
    {
        var width = ImGui.CalcTextSize(text).X;
        var available = ImGui.GetContentRegionAvail().X;
        if (available > width)
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (available - width) * 0.5f);
        ImGui.TextColored(colour, text);
    }

    private static Vector4 ResolveThreatColour(TargetingMeCounterConfiguration config,
        PvPThreatSnapshot snapshot) => snapshot.TargeterCount == 0
        ? config.NormalColour.ToVector4()
        : snapshot.Level switch
        {
            PvPThreatLevel.Extreme => config.ExtremeColour.ToVector4(),
            PvPThreatLevel.High => config.HighColour.ToVector4(),
            PvPThreatLevel.Moderate => config.ModerateColour.ToVector4(),
            _ => config.NormalColour.ToVector4(),
        };

    private void DrawCompactHeader(IGameObject actor, ICharacter character, bool showName,
        bool showJob, bool showRole, bool showLevel, bool allowPlayerJob)
    {
        var headerStart = ImGui.GetCursorScreenPos();
        var metadata = string.Empty;
        if (allowPlayerJob && showJob && data.GetJob(actor) is { } job)
            metadata = job.Abbreviation;
        if (allowPlayerJob && showRole)
            metadata = AppendHeaderPart(metadata, data.GetRoleName(actor));
        if (showLevel)
            metadata = AppendHeaderPart(metadata, $"Lv.{character.Level}");

        if (!showName)
        {
            if (metadata.Length > 0)
            {
                ImGui.TextDisabled(metadata);
                CaptureHeader(headerStart);
            }
            return;
        }
        var name = actor.Name.TextValue;
        if (metadata.Length == 0)
        {
            ImGui.TextColored(headingColour, name);
            CaptureHeader(headerStart);
            return;
        }

        var available = ImGui.GetContentRegionAvail().X;
        var nameWidth = ImGui.CalcTextSize(name).X;
        var metadataWidth = ImGui.CalcTextSize(metadata).X;
        var startX = ImGui.GetCursorPosX();
        ImGui.TextColored(headingColour, name);
        if (nameWidth + metadataWidth + 16f <= available)
        {
            ImGui.SameLine(startX + available - metadataWidth);
            ImGui.TextDisabled(metadata);
        }
        else
        {
            ImGui.TextDisabled(metadata);
        }
        CaptureHeader(headerStart);
    }

    private void CaptureHeader(Vector2 minimum)
    {
        var windowMaximumX = ImGui.GetWindowPos().X + ImGui.GetWindowSize().X
                             - ImGui.GetStyle().WindowPadding.X;
        var maximumY = Math.Max(ImGui.GetItemRectMax().Y,
            minimum.Y + ImGui.GetTextLineHeight());
        headerMinimum = minimum;
        headerMaximum = new Vector2(windowMaximumX, maximumY);
        hasHeaderBounds = headerMaximum.X > headerMinimum.X && headerMaximum.Y > headerMinimum.Y;
    }

    private void DrawHealth(ICharacter character, IGameObject actor, HudModuleKind kind,
        HudModuleConfiguration module, ShieldDisplayMode shieldDisplay)
    {
        var (showCurrent, showMaximum, showPercentage) = GetHpVisibility(module);
        var formatted = HudFormatting.HitPoints(character.CurrentHp, character.MaxHp,
            showCurrent, showMaximum, showPercentage, module.NumberFormat);
        var showShieldBar = shieldDisplay is ShieldDisplayMode.BarOnly or ShieldDisplayMode.BarAndText;
        if (formatted.Length == 0 && !showShieldBar)
            return;

        var fraction = character.MaxHp == 0
            ? 0f
            : Math.Clamp((float)character.CurrentHp / character.MaxHp, 0f, 1f);
        var shieldFraction = showShieldBar ? Math.Clamp(character.ShieldPercentage / 100f, 0f, 1f) : 0f;
        DrawMeter(fraction, shieldFraction, module.BarHeight, formatted, module.HpTextAlignment,
            ResolveHealthColour(actor, kind, fraction), configuration.Current.Appearance.Shield.ToVector4(), HpStyle,
            HpStyle.HasValue ? module.Opacity * configuration.Current.GlobalOpacity : null);
    }

    private void DrawMp(ICharacter character, HudModuleConfiguration module, MpDisplayMode mode)
    {
        if (mode == MpDisplayMode.Off || character.MaxMp == 0)
            return;

        var current = character.CurrentMp;
        var maximum = character.MaxMp;
        var text = $"MP  {HudFormatting.Number(current, module.NumberFormat)} / "
                   + HudFormatting.Number(maximum, module.NumberFormat);
        if (mode == MpDisplayMode.TextOnly)
        {
            ImGui.TextUnformatted(text);
            return;
        }

        var fraction = Math.Clamp((float)current / maximum, 0f, 1f);
        var overlay = mode == MpDisplayMode.BarAndText ? text : string.Empty;
        DrawMeter(fraction, 0f, module.BarHeight, overlay, module.HpTextAlignment,
            PrismMeter.ColourOr(panelLook?.Foreground, MpColour), Vector4.Zero, MpStyle,
            MpStyle.HasValue ? module.Opacity * configuration.Current.GlobalOpacity : null);
    }

    private void DrawExperience(PlayerModuleConfiguration module, ExperienceGauge gauge)
    {
        var appearance = configuration.Current.Appearance;
        var style = appearance.FollowPrismXp ? prism.Current : null;
        var xp = HudStudio.For("experience").Look;
        var colour = PrismMeter.ColourOr(xp.Foreground, PrismBarPalette.LinkedColour(appearance.Experience.ToVector4(), style?.Xp));
        var rested = colour with { W = colour.W * .32f };
        var label = previewXp ? "XP preview" : $"XP  {gauge.Fraction * 100f:0.0}%";
        var full = $"{label}   {HudFormatting.Number(gauge.Current, module.NumberFormat)} / {HudFormatting.Number(gauge.Required, module.NumberFormat)}";
        var text = !previewXp && ImGui.CalcTextSize(full).X + 12f <= ImGui.GetContentRegionAvail().X ? full : label;
        DrawMeter(gauge.Fraction, gauge.RestedFraction, Math.Max(module.BarHeight, ImGui.GetTextLineHeight() + 2f),
            text, module.HpTextAlignment, colour, rested, style, module.Opacity * configuration.Current.GlobalOpacity, xp);
    }

    private void DrawShieldText(ICharacter character, ShieldDisplayMode mode)
    {
        if (character.ShieldPercentage == 0
            || mode is not (ShieldDisplayMode.TextOnly or ShieldDisplayMode.BarAndText))
            return;
        ImGui.TextColored(configuration.Current.Appearance.Shield.ToVector4(),
            $"Shield  {HudFormatting.Shield(character.MaxHp, character.ShieldPercentage)}");
    }

    private void DrawCast(CastSnapshot cast, HudModuleConfiguration module,
        bool showName, bool showBar, bool showPercentage, bool showRemainingTime)
    {
        if (!cast.IsCasting)
            return;
        var headerStart = ImGui.GetCursorScreenPos();
        var total = cast.Total;
        var current = cast.Current;
        var fraction = cast.Progress;
        var name = showName ? data.GetCastName(cast) : string.Empty;
        var percentage = showPercentage ? HudFormatting.CastPercentage(current, total) : string.Empty;
        var remaining = showRemainingTime ? HudFormatting.RemainingCastTime(current, total) : string.Empty;
        var overlay = name;
        if (percentage.Length > 0)
            overlay = overlay.Length == 0 ? percentage : $"{overlay} — {percentage}";
        if (remaining.Length > 0)
            overlay = overlay.Length == 0 ? remaining : $"{overlay} — {remaining}";
        var look = HudStudio.For("casts").Look;
        if (showBar)
        {
            DrawMeter(fraction, 0f, module.BarHeight, overlay, module.HpTextAlignment,
                PrismMeter.ColourOr(look.Foreground, SentinelPalette.AccentBlue), Vector4.Zero, resourceLook: look);
        }
        else if (overlay.Length > 0)
        {
            ImGui.PushStyleVar(ImGuiStyleVar.Alpha, meterOpacity);
            ImGui.SetWindowFontScale(baseScale * (look.TextScale ?? 1f));
            try
            {
                if (look.Text is { } text) ImGui.TextColored(PrismMeter.ColourOr(text, Vector4.One), overlay);
                else ImGui.TextUnformatted(overlay);
            }
            finally { ImGui.SetWindowFontScale(PanelScale); ImGui.PopStyleVar(); }
        }
        if (module is CastModuleConfiguration && (showBar || overlay.Length > 0)) CaptureHeader(headerStart);
    }

    private void DrawMeter(float fraction, float shieldFraction, float height,
        string overlay, HudTextAlignment alignment, Vector4 fillColour, Vector4 shieldColour,
        PrismBarPalette? style = null, float? resourceOpacity = null, HudLook? resourceLook = null)
    {
        var look = resourceLook ?? panelLook;
        var textScale = baseScale * (look?.TextScale ?? 1f);
        if (textScale != PanelScale) ImGui.SetWindowFontScale(textScale);
        try
        {
            if (look?.TextScale != null && overlay.Length > 0) height = Math.Max(height, ImGui.GetTextLineHeight() + 2f);
            DrawMeterContent(fraction, shieldFraction, height, overlay, alignment, fillColour, shieldColour,
                style, resourceOpacity, look);
        }
        finally { if (textScale != PanelScale) ImGui.SetWindowFontScale(PanelScale); }
    }

    private void DrawMeterContent(float fraction, float shieldFraction, float height, string overlay,
        HudTextAlignment alignment, Vector4 fillColour, Vector4 shieldColour, PrismBarPalette? style,
        float? resourceOpacity, HudLook? look)
    {
        renderedMeterCount++;
        var width = Math.Max(60f, ImGui.GetContentRegionAvail().X);
        var size = new Vector2(width, height);
        var minimum = ImGui.GetCursorScreenPos();
        var maximum = minimum + size;
        ImGui.Dummy(size);
        var drawList = ImGui.GetWindowDrawList();
        var shieldLayout = ShieldBarPolicy.Calculate(fraction, shieldFraction);
        var opacity = resourceOpacity ?? meterOpacity;
        if (style.HasValue || PrismMeter.HasFinish(look))
            PrismMeter.Draw(drawList, minimum, maximum, style ?? PrismMeter.Standard,
                shieldLayout, fillColour, shieldColour, opacity, look, configuration.Current.GlobalOpacity);
        else
        {
            var background = new Vector4(0.045f, 0.05f, 0.065f, 0.92f);
            background.W *= opacity;
            fillColour.W *= opacity;
            shieldColour.W *= opacity;
            drawList.AddRectFilled(minimum, maximum, ImGui.ColorConvertFloat4ToU32(background), 2f);

            var hpEnd = minimum.X + (width * shieldLayout.HealthEnd);
            if (hpEnd > minimum.X)
                drawList.AddRectFilled(minimum, new Vector2(hpEnd, maximum.Y),
                    ImGui.ColorConvertFloat4ToU32(fillColour), 2f);
            if (shieldLayout.HasOverlay)
            {
                var overlayStart = minimum.X + (width * shieldLayout.ShieldOverlayStart);
                drawList.AddRectFilled(new Vector2(overlayStart, minimum.Y),
                    new Vector2(hpEnd, maximum.Y), ImGui.ColorConvertFloat4ToU32(shieldColour), 2f);
            }
            if (shieldLayout.HasExtension)
            {
                var extensionEnd = minimum.X + (width * shieldLayout.ShieldExtensionEnd);
                drawList.AddRectFilled(new Vector2(hpEnd, minimum.Y),
                    new Vector2(extensionEnd, maximum.Y), ImGui.ColorConvertFloat4ToU32(shieldColour), 2f);
            }
            drawList.AddRect(minimum, maximum, (uint)(160f * opacity) << 24, 2f);
        }
        if (overlay.Length == 0)
            return;

        var textSize = ImGui.CalcTextSize(overlay);
        var textX = alignment switch
        {
            HudTextAlignment.Left => minimum.X + 5f,
            HudTextAlignment.Right => maximum.X - textSize.X - 5f,
            _ => minimum.X + ((width - textSize.X) * 0.5f),
        };
        var textPosition = new Vector2(Math.Max(minimum.X + 3f, textX),
            minimum.Y + ((height - textSize.Y) * 0.5f));
        drawList.PushClipRect(minimum, maximum, true);
        drawList.AddText(textPosition + Vector2.One, (uint)(208f * opacity) << 24, overlay);
        var text = look?.Text ?? 0xFFF5F5F5u;
        drawList.AddText(textPosition, ((uint)((text >> 24) * opacity) << 24) | (text & 0x00FFFFFFu), overlay);
        drawList.PopClipRect();
    }

    private Vector4 ResolveHealthColour(IGameObject actor, HudModuleKind kind, float healthFraction)
    {
        var appearance = configuration.Current.Appearance;
        var mode = kind == HudModuleKind.Player
            ? appearance.PlayerHpColourMode
            : appearance.TargetHpColourMode;
        Vector4 staticColour;
        if (kind == HudModuleKind.Player)
        {
            staticColour = PrismBarPalette.LinkedColour(appearance.PlayerHealth.ToVector4(), HpStyle?.Hp);
        }
        else if (actor is ICharacter character && character.StatusFlags.HasFlag(StatusFlags.Hostile))
        {
            staticColour = appearance.HostileHealth.ToVector4();
        }
        else if (actor.ObjectKind == ObjectKind.Pc
                 || actor is ICharacter { StatusFlags: var flags }
                 && (flags.HasFlag(StatusFlags.PartyMember)
                     || flags.HasFlag(StatusFlags.AllianceMember)
                     || flags.HasFlag(StatusFlags.Friend)))
        {
            staticColour = appearance.FriendlyHealth.ToVector4();
        }
        else
        {
            staticColour = appearance.NeutralHealth.ToVector4();
        }

        return HpColourPolicy.Resolve(mode, healthFraction, PrismMeter.ColourOr(panelLook?.Foreground, staticColour));
    }

    private void DrawStatuses(IBattleChara actor)
    {
        var statuses = data.GetStatusSummary(actor);
        if (statuses.Length > 0)
            ImGui.TextWrapped(statuses);
    }

    private void DrawFocusTargetTarget(FocusTargetModuleConfiguration parent)
    {
        var config = parent.TargetOfFocus;
        if (!config.Show)
            return;
        var actor = focusTargetTarget;
        if (actor is null)
        {
            if (!configuration.Current.Locked)
                ImGui.TextDisabled("Focus Target's Target: unavailable");
            return;
        }

        focusTargetLineBuilder.Clear();
        if (config.ShowName)
        {
            focusTargetLineBuilder.Append("Target: ");
            focusTargetLineBuilder.Append(actor.Name.TextValue);
        }

        if (actor is ICharacter character)
        {
            if (config.ShowJob && actor.ObjectKind == ObjectKind.Pc && data.GetJob(actor) is { } job)
                AppendFocusTargetPart(job.Abbreviation);
            if (config.ShowLevel)
                AppendFocusTargetPart($"Lv.{character.Level}");
            if (config.ShowCurrentHp || config.ShowHpPercentage)
            {
                var hp = HudFormatting.HitPoints(character.CurrentHp, character.MaxHp,
                    config.ShowCurrentHp, config.ShowCurrentHp, config.ShowHpPercentage,
                    parent.NumberFormat);
                if (hp.Length > 0)
                    AppendFocusTargetPart(hp);
            }
        }

        if (focusTargetLineBuilder.Length == 0)
            return;

        var colour = configuration.Current.Appearance.NeutralHealth.ToVector4();
        if (actor is ICharacter healthCharacter)
        {
            var fraction = healthCharacter.MaxHp == 0
                ? 0f
                : Math.Clamp((float)healthCharacter.CurrentHp / healthCharacter.MaxHp, 0f, 1f);
            colour = ResolveHealthColour(actor, HudModuleKind.FocusTarget, fraction);
        }

        ImGui.PushStyleColor(ImGuiCol.Text, colour);
        try
        {
            ImGui.TextWrapped(focusTargetLineBuilder.ToString());
        }
        finally
        {
            ImGui.PopStyleColor();
        }
        if (config.ClickToTarget || config.RightClickContextMenu)
            actorInteractions.RegisterLastItem(ActorReference.CurrentFocusTargetTarget,
                config.ClickToTarget, config.RightClickContextMenu,
                expandToContentWidth: true);
    }

    private void AppendFocusTargetPart(string value)
    {
        if (focusTargetLineBuilder.Length > 0)
            focusTargetLineBuilder.Append(" — ");
        focusTargetLineBuilder.Append(value);
    }

    private RuntimeVisibilityState GetRuntimeVisibilityState()
        => new(clientState.IsLoggedIn, condition[ConditionFlag.InCombat],
            condition.Any(ConditionFlag.BoundByDuty, ConditionFlag.BoundByDuty56,
                ConditionFlag.BoundByDuty95));

    private static bool ShouldDrawModule(HudModuleConfiguration module, bool locked,
        RuntimeVisibilityState runtime)
        => module.Enabled && (!locked || HudVisibilityPolicy.ShouldShowModule(module.Visibility,
            runtime.IsLoggedIn, runtime.IsInCombat, runtime.IsInDuty));

    private static bool ShouldDrawThreatCounter(TargetingMeCounterConfiguration config,
        bool locked, PvPThreatSnapshot snapshot) =>
        config.Enabled
        && (!locked || snapshot.Active && (!config.HideWhenZero || snapshot.TargeterCount > 0));

    private static string AppendHeaderPart(string current, string next)
        => current.Length == 0 ? next : $"{current}    {next}";

    private static (bool Current, bool Maximum, bool Percentage) GetHpVisibility(HudModuleConfiguration module)
        => module switch
        {
            PlayerModuleConfiguration player => (player.ShowCurrentHp, player.ShowMaximumHp,
                player.ShowHpPercentage),
            TargetModuleConfiguration target => (target.ShowCurrentHp, target.ShowMaximumHp,
                target.ShowHpPercentage),
            FocusTargetModuleConfiguration focus => (focus.ShowCurrentHp, focus.ShowMaximumHp,
                focus.ShowHpPercentage),
            TargetOfTargetModuleConfiguration targetOfTarget => (targetOfTarget.ShowCurrentHp,
                targetOfTarget.ShowMaximumHp, targetOfTarget.ShowHpPercentage),
            _ => (false, false, false),
        };

    private void RecordState(Configuration config)
    {
        var state = new HudDiagnosticState(config.Enabled, PlayerVisible, TargetVisible,
            FocusTargetVisible, TargetOfTargetVisible, TargetResolved, FocusTargetResolved,
            TargetOfTargetResolved, FocusTargetTargetResolved,
            config.SelfHighlight.Mode, SelfHighlightActive,
            SelfHighlightState, config.PlayerPositionMarker.Mode, PositionMarkerActive,
            PositionMarkerState, config.Target.NativeHpOverlay.Mode, NativeTargetOverlayActive,
            NativeTargetOverlayState, config.Camera.Enabled, CameraZoomActive, CameraZoomState);
        if (hasDiagnosticState && state == lastDiagnosticState)
            return;
        lastDiagnosticState = state;
        hasDiagnosticState = true;
        diagnostics.Debug(
            $"HUD state changed: player={PlayerVisible}, target={TargetVisible}/{TargetResolved}, "
            + $"focus={FocusTargetVisible}/{FocusTargetResolved}, target-of-target={TargetOfTargetVisible}/{TargetOfTargetResolved}, "
            + $"focus-target-of-target={FocusTargetTargetResolved}, "
            + $"highlight={config.SelfHighlight.Mode}/{SelfHighlightActive} ({SelfHighlightState}), "
            + $"marker={config.PlayerPositionMarker.Mode}/{config.PlayerPositionMarker.Style}/{PositionMarkerActive} ({PositionMarkerState}), "
            + $"native-target={config.Target.NativeHpOverlay.Mode}/{NativeTargetOverlayActive} ({NativeTargetOverlayState}), "
            + $"camera={config.Camera.Enabled}/{CameraZoomActive} ({CameraZoomState}).");
    }

    private void ResetVisibilityState()
    {
        PlayerVisible = false;
        TargetVisible = false;
        FocusTargetVisible = false;
        TargetOfTargetVisible = false;
        TargetingMeCounterVisible = false;
        TargetResolved = false;
        FocusTargetResolved = false;
        TargetOfTargetResolved = false;
        FocusTargetTargetResolved = false;
        focusTargetTarget = null;
    }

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

    private static HudModuleConfiguration GetDefaultModule(HudModuleKind kind)
        => kind switch
        {
            HudModuleKind.Player => HudConfigurationDefaults.CreatePlayer(),
            HudModuleKind.Target => HudConfigurationDefaults.CreateTarget(),
            HudModuleKind.FocusTarget => HudConfigurationDefaults.CreateFocusTarget(),
            HudModuleKind.TargetOfTarget => HudConfigurationDefaults.CreateTargetOfTarget(),
            HudModuleKind.PlayerCast => HudConfigurationDefaults.CreateCast(false),
            HudModuleKind.TargetCast => HudConfigurationDefaults.CreateCast(true),
            HudModuleKind.CurrencyTracker => HudConfigurationDefaults.CreateCurrencyTracker(),
            _ => HudConfigurationDefaults.CreateTargetingMeCounter(),
        };

    private sealed class LayoutRuntimeState
    {
        public bool ApplySavedPosition { get; set; } = true;
        public Vector2 LastContentSize { get; set; } = UnknownWindowSize;
        public float LastEditChromeHeight { get; set; }
        public Vector2 LastViewportPosition { get; set; } = new(float.NaN, float.NaN);
        public Vector2 LastViewportSize { get; set; } = new(float.NaN, float.NaN);
    }

    private readonly record struct RuntimeVisibilityState(bool IsLoggedIn, bool IsInCombat, bool IsInDuty);

    private readonly record struct HudDiagnosticState(
        bool HudEnabled, bool PlayerVisible, bool TargetVisible, bool FocusTargetVisible,
        bool TargetOfTargetVisible, bool TargetResolved, bool FocusTargetResolved,
        bool TargetOfTargetResolved, bool FocusTargetTargetResolved,
        SelfHighlightMode HighlightMode, bool HighlightActive,
        string HighlightState, SelfHighlightMode MarkerMode, bool MarkerActive, string MarkerState,
        NativeTargetOverlayMode NativeTargetMode, bool NativeTargetActive, string NativeTargetState,
        bool CameraEnabled, bool CameraActive, string CameraState);
}

