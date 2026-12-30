using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using SentinelCore.Configuration;
using SentinelCore.Dalamud.Diagnostics;
using SentinelCore.Diagnostics;
using SentinelCore.Identity;
using SentinelCore.Lifecycle;
using SentinelHUD.Core;
using SentinelHUD.Persistence;
using SentinelHUD.Services;
using SentinelHUD.UI;

namespace SentinelHUD;

public sealed partial class Plugin : IDalamudPlugin
{
    private const string CommandName = "/shud";

    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IChatGui ChatGui { get; private set; } = null!;
    [PluginService] internal static IPluginLog PluginLog { get; private set; } = null!;
    [PluginService] internal static IObjectTable ObjectTable { get; private set; } = null!;
    [PluginService] internal static IPartyList PartyList { get; private set; } = null!;
    [PluginService] internal static ITargetManager TargetManager { get; private set; } = null!;
    [PluginService] internal static IDataManager DataManager { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static ICondition Condition { get; private set; } = null!;
    [PluginService] internal static IGameGui GameGui { get; private set; } = null!;
    [PluginService] internal static IAddonLifecycle AddonLifecycle { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static ITextureProvider TextureProvider { get; private set; } = null!;
    [PluginService] internal static IGameInteropProvider GameInterop { get; private set; } = null!;

    private readonly PluginLifetime lifetime;
    private readonly WindowSystem windows = new("SentinelHUD");
    private readonly SentinelIdentity identity;
    private readonly DalamudLoggerAdapter logger;
    private readonly DiagnosticBuffer diagnostics = new(120);
    private readonly DiagnosticTracker diagnosticTracker = new();
    private readonly ConfigurationCoordinator<Configuration> configuration;
    private readonly HudRenderer hudRenderer;
    private readonly SentinelEcosystemStatusService ecosystemStatus;
    private readonly ConfigurationWindow configurationWindow;

    public Plugin()
    {
        identity = SentinelIdentity.FromAssembly("SentinelHUD", "Sentinel HUD", "MTitan", typeof(Plugin).Assembly);
        logger = new DalamudLoggerAdapter(PluginLog);
        lifetime = new PluginLifetime(exception => logger.Error("A Sentinel HUD resource failed to dispose.", exception));

        var store = new ResilientConfigurationStore(PluginInterface, diagnostics, logger);
        configuration = lifetime.Add(new ConfigurationCoordinator<Configuration>(
            store,
            () => store.ConfigurationFileExisted ? new Configuration() : Configuration.CreateNew(),
            static value =>
            {
                value.Design ??= new();
                return HudConfigurationMigrator.Normalize(value);
            },
            saveAfterLoad: false));
        if (!store.ConfigurationFileExisted
            || store.UsedRawFallback
            || store.LoadFailed && store.BackupPath is not null
            || store.SourceVersion.GetValueOrDefault(HudConfigurationData.CurrentVersion)
               < HudConfigurationData.CurrentVersion)
        {
            configuration.SaveNow();
        }

        var data = new HudDataService(ObjectTable, TargetManager, DataManager);
        var currencies = new CurrencyDataService(DataManager);
        var highlight = lifetime.Add<ISelfHighlightService>(
            new NativeSelfHighlightService(ClientState, Condition, GameGui, data));
        var positionMarker = new PlayerPositionMarkerRenderer(GameGui);
        var nativeTargetOverlay = new NativeTargetHpOverlayRenderer(GameGui);
        var actorResolver = new ActorReferenceResolver(ObjectTable, TargetManager);
        var actorTargeting = new ActorTargetingService(actorResolver, TargetManager);
        var actorContextMenus = new ActorContextMenuService(actorResolver, GameGui);
        var actorInteractions = new ActorInteractionRenderer(actorTargeting, actorContextMenus);
        var hudEditor = new HudEditorInteractionRenderer(configuration);
        var nativeUiOcclusion = lifetime.Add(new NativeUiOcclusionService(AddonLifecycle));
        var encounterAwareness = lifetime.Add(new EncounterAwarenessService(
            ObjectTable, DataManager, PluginInterface));
        var encounterVisuals = lifetime.Add(new EncounterVisualService(ObjectTable, DataManager, PluginInterface, GameInterop));
        lifetime.Add(new AntiAfkHubBridge(
            PluginInterface, () => configuration.Current.Convenience.PreventAfkDisconnect));
        var pvpThreatTracker = new PvPThreatTracker(
            ClientState, Condition, ObjectTable, PartyList, DataManager);
        lifetime.Add(new ThreatDeathIpc(PluginInterface, ClientState, pvpThreatTracker.DeathHistory));
        var threatCounterGlyphs = FontAtlasBuildToolkitUtilities.ToGlyphRange(
            "0123456789", false, false);
        var threatCounterFont = lifetime.Add(PluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle(
            step => step.OnPreBuild(toolkit =>
                toolkit.AddDalamudDefaultFont(128f, threatCounterGlyphs))));
        lifetime.Add(new QuestConvenienceHubBridge(
            PluginInterface,
            () => QuestConvenienceHandoff.Encode(configuration.Current.Convenience.SkipDialogue,
                configuration.Current.Convenience.SkipCutscenes, (int)configuration.Current.Convenience.QuestRewardSelection)));
        ecosystemStatus = lifetime.Add(new SentinelEcosystemStatusService(
            PluginInterface, diagnostics));
        var cameraZoom = lifetime.Add<IExtendedCameraZoomService>(
            new ExtendedCameraZoomService(PluginInterface, ClientState, Condition));
        Dalamud.Plugin.Ipc.ICallGateSubscriber<string>? pins = null;
        Dalamud.Plugin.Ipc.ICallGateSubscriber<string>? namedPins = null;
        string? ReadGoalPins()
        {
            namedPins ??= PluginInterface.GetIpcSubscriber<string>("Sentinel.SentinelGoals.Hud.v2");
            if (namedPins.HasFunction) return namedPins.InvokeFunc();
            pins ??= PluginInterface.GetIpcSubscriber<string>("Sentinel.SentinelGoals.Hud.v1");
            return pins.HasFunction ? pins.InvokeFunc() : null;
        }
        Dalamud.Plugin.Ipc.ICallGateSubscriber<string>? palette = null;
        string? ReadPrismPalette()
        {
            palette ??= PluginInterface.GetIpcSubscriber<string>("SentinelPrism.Appearance.v1.Palette");
            return palette.HasFunction ? palette.InvokeFunc() : null;
        }
        hudRenderer = new HudRenderer(
            configuration,
            data,
            highlight,
            positionMarker,
            nativeTargetOverlay,
            actorInteractions,
            hudEditor,
            nativeUiOcclusion,
            cameraZoom,
            encounterAwareness,
            encounterVisuals,
            pvpThreatTracker,
            threatCounterFont,
            currencies,
            TextureProvider,
            GameGui,
            ClientState,
            Condition,
            diagnostics,
            ReadGoalPins, ReadPrismPalette);
        lifetime.Add(new PlayerGaugeFallback(AddonLifecycle,hudRenderer.Gauges,() => configuration.Current));
        configurationWindow = lifetime.Add(new ConfigurationWindow(
            configuration, hudRenderer, ecosystemStatus,
            diagnostics, store, PluginInterface));
        windows.AddWindow(configurationWindow);
        lifetime.Add(() => windows.RemoveAllWindows());

        RegisterGoalTracker();
        RegisterLayouts();
        Framework.Update += OnFrameworkUpdate;
        lifetime.Add(() => Framework.Update -= OnFrameworkUpdate);

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open Sentinel HUD settings. Options: lock, unlock, reset, enable, disable, status",
        });
        lifetime.Add(() => CommandManager.RemoveHandler(CommandName));

        lifetime.Add(SentinelCore.UI.Appearance.Attach(PluginInterface, "SentinelHUD"));
        lifetime.Add(SentinelCore.UI.HudStudio.Connect(PluginInterface, "SentinelHUD",
            Framework, ClientState, PlayerState, configurationWindow.DrawHudInspection));
        ReportReplacements();
        PluginInterface.UiBuilder.Draw += Draw;
        PluginInterface.UiBuilder.OpenConfigUi += OpenConfiguration;
        PluginInterface.UiBuilder.OpenMainUi += OpenConfiguration;
        lifetime.Add(() =>
        {
            PluginInterface.UiBuilder.Draw -= Draw;
            PluginInterface.UiBuilder.OpenConfigUi -= OpenConfiguration;
            PluginInterface.UiBuilder.OpenMainUi -= OpenConfiguration;
        });

        try
        {
            var summary = PluginInterface.GetIpcProvider<string>("Sentinel.SentinelHUD.Summary.v1");
            var stopped = lifetime.Token;
            summary.RegisterFunc(() =>
            {
                if (stopped.IsCancellationRequested || !Framework.IsInFrameworkUpdateThread)
                    return "Summary unavailable";
                if (!ClientState.IsLoggedIn)
                    return "Waiting for character";

                return HubSummary.Format(configuration.Current, GameGui.GameUiHidden,
                    hudRenderer.PlayerVisible, hudRenderer.TargetVisible,
                    hudRenderer.FocusTargetVisible, hudRenderer.TargetOfTargetVisible);
            });
            lifetime.Add(() => summary.UnregisterFunc());
        }
        catch
        {
            PluginLog.Warning("Optional HUD summary registration failed.");
        }

        diagnostics.Information($"{identity.DiagnosticPrefix} loaded with configuration schema {configuration.Current.Version}.");
        logger.Information($"{identity.DiagnosticPrefix} loaded. Shared layout support enabled.");
    }

    public void Dispose()
    {
        diagnostics.Information($"{identity.DiagnosticPrefix} unloading.");
        lifetime.Dispose();
    }

    private void Draw()
    {
        try
        {
            configurationWindow.FinishSharedDrag();
            try { hudRenderer.Draw(); }
            catch (Exception e) { hudRenderer.Failed(e); }
            windows.Draw();
            configuration.FlushIfDue();
        }
        catch (Exception exception)
        {
            if (diagnosticTracker.Throttled("draw-failure", TimeSpan.FromSeconds(15)))
            {
                diagnostics.Error("A HUD draw failed; rendering will retry automatically.", exception);
                logger.Error("Sentinel HUD draw failed; rendering will retry.", exception);
            }
        }
    }

    private HudReplacements? reportedReplacements;

    // Local controls, commands and restored layouts all flow through Current.
    // Publish changes only. Never announce a transient combat/target visibility change.
    private void ReportReplacements()
    {
        var enabled = SharedHudPolicy.Configured(configuration.Current);
        if (reportedReplacements == enabled) return;
        SentinelCore.UI.HudStudio.ReportHud(SharedHudPolicy.Components(enabled));
        reportedReplacements = enabled;
    }

    private void OnFrameworkUpdate(IFramework _)
    {
        try
        {
            SelectTrackerCharacter();
            CheckLayout();
            hudRenderer.UpdateGameState();
            ReportReplacements();
        }
        catch (Exception exception)
        {
            if (diagnosticTracker.Throttled("game-state-update-failure", TimeSpan.FromSeconds(15)))
            {
                diagnostics.Error("An awareness/camera update failed; it will retry automatically.", exception);
                logger.Error("Sentinel HUD awareness/camera update failed; retrying.", exception);
            }
        }

    }

    private void OnCommand(string _, string arguments)
    {
        switch (arguments.Trim().ToLowerInvariant())
        {
            case "":
                configurationWindow.ToggleFromCommand();
                break;
            case "lock":
                SetLocked(true);
                break;
            case "unlock":
                SetLocked(false);
                break;
            case "reset":
                hudRenderer.ResetAllLayouts();
                ChatGui.Print("[Sentinel HUD] Complete HUD layout reset to resolution-safe defaults.");
                break;
            case "enable":
                configuration.Update(config => config.Enabled = true);
                ChatGui.Print("[Sentinel HUD] Enabled.");
                break;
            case "disable":
                configuration.Update(config => config.Enabled = false);
                ChatGui.Print("[Sentinel HUD] Disabled. Configuration remains available through /shud.");
                break;
            case "status":
                ChatGui.Print(
                    $"[Sentinel HUD] enabled={configuration.Current.Enabled}, locked={configuration.Current.Locked}, "
                    + $"target={hudRenderer.TargetResolved}, focus={hudRenderer.FocusTargetResolved}, "
                    + $"highlight={configuration.Current.SelfHighlight.Mode}/{hudRenderer.SelfHighlightActive}, "
                    + $"marker={hudRenderer.PositionMarkerActive}, camera={hudRenderer.CameraZoomActive}.");
                break;
            case "help":
                ChatGui.Print("[Sentinel HUD] /shud | lock | unlock | reset | enable | disable | status");
                break;
            default:
                ChatGui.PrintError("[Sentinel HUD] Unknown option. Use /shud help.");
                break;
        }
    }

    private void SetLocked(bool locked)
    {
        configuration.Update(config => config.SetHudLock(locked));
        hudRenderer.RequestRepositionAll();
        ChatGui.Print($"[Sentinel HUD] HUD {(locked ? "locked" : "unlocked for editing")}.");
    }

    private void OpenConfiguration() => configurationWindow.OpenAndExpand();
}
