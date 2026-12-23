using System.Numerics;

namespace SentinelHUD.Core;

public enum HudModuleKind
{
    Player,
    Target,
    FocusTarget,
    TargetOfTarget,
    TargetingMeCounter,
    PlayerCast,
    TargetCast,
    CurrencyTracker,
}

public enum HudBarStyle { Standard, Arc }
public enum ArcOrientation { Auto, Left, Right }
public enum ArcValueFormat { CurrentAndTotal, CurrentOnly }
public enum CurrencyOrientation { Horizontal, Vertical }

public enum SelfHighlightMode
{
    Off,
    Always,
    CombatOnly,
    DutyOnly,
}

public enum ModuleVisibilityCondition
{
    Always,
    CombatOnly,
    DutyOnly,
    CombatOrDuty,
}

public enum ShieldDisplayMode
{
    Off,
    TextOnly,
    BarOnly,
    BarAndText,
}

public enum MpDisplayMode
{
    Off,
    TextOnly,
    BarOnly,
    BarAndText,
}

public enum HpColourMode
{
    StaticRoleBased,
    HealthStateGradient,
}

public enum HudTextAlignment
{
    Left,
    Center,
    Right,
}

public enum HudNumberFormat
{
    Full,
    Compact,
}

public enum ModuleClickableArea
{
    WholeModule,
    HeaderOrName,
}

public enum NativeTargetOverlayMode
{
    Off,
    Always,
    CombatOnly,
}

public enum NativeTargetHpFormat
{
    CurrentAndMaximum,
    Percentage,
    CurrentMaximumAndPercentage,
}

public enum HighlightColourPreset
{
    Yellow,
    Green,
    Blue,
    White,
    Custom,
}

public enum DangerColourPreset
{
    Red,
    Orange,
    Yellow,
    Custom,
}

public enum PlayerPositionMarkerStyle
{
    GroundProjected,
    CameraFacing,
}

public enum QuestRewardSelectionMode
{
    Manual,
    FirstReward,
    CurrentJobReward,
    AllaganPiece,
}

public enum PvPThreatVisibility
{
    AllPvPDuties,
    FrontlineOnly,
}

public enum ConfigurationWindowTheme
{
    Classic,
    SentinelModern,
    Obsidian,
}

public sealed class ModuleLayoutConfiguration
{
    public float AnchorX { get; set; }
    public float AnchorY { get; set; }
}

public abstract class HudModuleConfiguration
{
    public bool Enabled { get; set; } = true;
    public ModuleVisibilityCondition Visibility { get; set; } = ModuleVisibilityCondition.Always;
    public bool ClickToTarget { get; set; } = true;
    public bool RightClickContextMenu { get; set; } = true;
    public ModuleClickableArea ClickableArea { get; set; } = ModuleClickableArea.WholeModule;
    public float Scale { get; set; } = 1f;
    public float Opacity { get; set; } = 0.92f;
    public float Width { get; set; } = 285f;
    public float BarHeight { get; set; } = 20f;
    public HudBarStyle BarStyle { get; set; } = HudBarStyle.Standard;
    public ArcOrientation ArcOrientation { get; set; } = ArcOrientation.Auto;
    public float ArcHeight { get; set; } = 240f;
    public float ArcTextScale { get; set; } = 1f;
    public ArcValueFormat ArcValueFormat { get; set; } = ArcValueFormat.CurrentAndTotal;
    public bool ArcShowPercentages { get; set; } = true;
    public HudTextAlignment HpTextAlignment { get; set; } = HudTextAlignment.Center;
    public HudNumberFormat NumberFormat { get; set; } = HudNumberFormat.Full;
    public bool BorderEnabled { get; set; } = true;
    public float BorderOpacity { get; set; } = 0.72f;
    public bool FixedPosition { get; set; }
    public int MoveGroup { get; set; }
    public ModuleLayoutConfiguration Layout { get; set; } = new();
}

public sealed class PlayerModuleConfiguration : HudModuleConfiguration
{
    public bool ShowName { get; set; } = true;
    public bool ShowJob { get; set; } = true;
    public bool ShowRole { get; set; }
    public bool ShowLevel { get; set; } = true;
    public bool ShowCurrentHp { get; set; } = true;
    public bool ShowMaximumHp { get; set; } = true;
    public bool ShowHpPercentage { get; set; } = true;
    public bool ShowExperience { get; set; }
    public bool ShowMp { get; set; } = true;
    public MpDisplayMode MpDisplay { get; set; } = MpDisplayMode.BarAndText;
    public bool ShowShield { get; set; } = true;
    public ShieldDisplayMode ShieldDisplay { get; set; } = ShieldDisplayMode.BarAndText;
    public bool ShowCastName { get; set; } = true;
    public bool ShowCastBar { get; set; } = true;
    public bool ShowCastPercentage { get; set; } = true;
    public bool ShowCastRemainingTime { get; set; }
    public bool ShowStatuses { get; set; }
}

public sealed class CastModuleConfiguration : HudModuleConfiguration
{
    public bool ShowCastName { get; set; } = true;
    public bool ShowCastBar { get; set; } = true;
    public bool ShowCastPercentage { get; set; } = true;
    public bool ShowCastRemainingTime { get; set; } = true;
}

public sealed class CurrencyTrackerConfiguration : HudModuleConfiguration
{
    public CurrencyTrackerConfiguration() { Enabled = false; ClickToTarget = false; RightClickContextMenu = false; }
    public CurrencyOrientation Orientation { get; set; } = CurrencyOrientation.Horizontal;
    public CurrencyAlignment Alignment { get; set; } = CurrencyAlignment.Left;
    public bool ShowNames { get; set; }
    public bool ShowCaps { get; set; } = true;
    public bool ShowIcons { get; set; } = true;
    // A saved JSON array must replace the default. Json.NET appends to an initialized mutable list.
    public uint[] SelectedCurrencies { get; set; } = [1];

    public void SetCurrencySelected(uint itemId, bool selected)
    {
        if (!selected)
            SelectedCurrencies = Array.FindAll(SelectedCurrencies, id => id != itemId);
        else if (SelectedCurrencies.Length < CurrencyPolicy.MaximumSelected && !SelectedCurrencies.Contains(itemId))
            SelectedCurrencies = [.. SelectedCurrencies, itemId];
    }
}

public sealed class TargetModuleConfiguration : HudModuleConfiguration
{
    public bool ShowName { get; set; } = true;
    public bool ShowCurrentHp { get; set; } = true;
    public bool ShowMaximumHp { get; set; } = true;
    public bool ShowHpPercentage { get; set; } = true;
    public bool ShowDistance { get; set; } = true;
    public bool ShowJob { get; set; }
    public bool ShowRole { get; set; }
    public bool ShowLevel { get; set; } = true;
    public MpDisplayMode MpDisplay { get; set; } = MpDisplayMode.Off;
    public bool ShowShield { get; set; } = true;
    public ShieldDisplayMode ShieldDisplay { get; set; } = ShieldDisplayMode.BarAndText;
    public bool ShowCastName { get; set; } = true;
    public bool ShowCastBar { get; set; } = true;
    public bool ShowCastPercentage { get; set; } = true;
    public bool ShowStatuses { get; set; }
    public NativeTargetOverlayConfiguration NativeHpOverlay { get; set; } = new();
}

public sealed class FocusTargetModuleConfiguration : HudModuleConfiguration
{
    public bool ShowName { get; set; } = true;
    public bool ShowCurrentHp { get; set; } = true;
    public bool ShowMaximumHp { get; set; } = true;
    public bool ShowHpPercentage { get; set; } = true;
    public bool ShowDistance { get; set; } = true;
    public MpDisplayMode MpDisplay { get; set; } = MpDisplayMode.Off;
    public bool ShowShield { get; set; } = true;
    public ShieldDisplayMode ShieldDisplay { get; set; } = ShieldDisplayMode.BarAndText;
    public bool ShowCastName { get; set; } = true;
    public bool ShowCastBar { get; set; } = true;
    public bool ShowCastPercentage { get; set; } = true;
    public FocusTargetsTargetConfiguration TargetOfFocus { get; set; } = new();
}

public sealed class FocusTargetsTargetConfiguration
{
    public bool Show { get; set; } = true;
    public bool ShowName { get; set; } = true;
    public bool ShowCurrentHp { get; set; } = true;
    public bool ShowHpPercentage { get; set; } = true;
    public bool ShowJob { get; set; } = true;
    public bool ShowLevel { get; set; } = true;
    public bool ClickToTarget { get; set; } = true;
    public bool RightClickContextMenu { get; set; } = true;
}

public sealed class TargetOfTargetModuleConfiguration : HudModuleConfiguration
{
    public bool ShowName { get; set; } = true;
    public bool ShowCurrentHp { get; set; } = true;
    public bool ShowMaximumHp { get; set; }
    public bool ShowHpPercentage { get; set; } = true;
    public bool ShowDistance { get; set; }
}

public sealed class TargetingMeCounterConfiguration : HudModuleConfiguration
{
    public PvPThreatVisibility PvPVisibility { get; set; } = PvPThreatVisibility.FrontlineOnly;
    public bool HideWhenZero { get; set; } = true;
    public bool ShowJobs { get; set; }
    public bool ShowTargeterDetails { get; set; }
    public float NumberSize { get; set; } = 64f;
    public float JobTextSize { get; set; } = 16f;
    public float DetailTextSize { get; set; } = 14f;
    public SerializableColour NormalColour { get; set; } = new()
    {
        Red = 0.94f,
        Green = 0.94f,
        Blue = 0.96f,
        Alpha = 1f,
    };
    public SerializableColour ModerateColour { get; set; } = new()
    {
        Red = 1f,
        Green = 0.82f,
        Blue = 0.20f,
        Alpha = 1f,
    };
    public SerializableColour HighColour { get; set; } = new()
    {
        Red = 1f,
        Green = 0.48f,
        Blue = 0.12f,
        Alpha = 1f,
    };
    public SerializableColour ExtremeColour { get; set; } = new()
    {
        Red = 1f,
        Green = 0.14f,
        Blue = 0.12f,
        Alpha = 1f,
    };
}

public sealed class SerializableColour
{
    public float Red { get; set; }
    public float Green { get; set; }
    public float Blue { get; set; }
    public float Alpha { get; set; } = 1f;

    public Vector4 ToVector4() => new(Red, Green, Blue, Alpha);

    public void Set(Vector4 colour)
    {
        Red = colour.X;
        Green = colour.Y;
        Blue = colour.Z;
        Alpha = colour.W;
    }
}

public sealed class SelfHighlightConfiguration
{
    public SelfHighlightMode Mode { get; set; } = SelfHighlightMode.Off;
    public HighlightColourPreset ColourPreset { get; set; } = HighlightColourPreset.Yellow;
    public SerializableColour CustomColour { get; set; } = new()
    {
        Red = 1f,
        Green = 0.82f,
        Blue = 0.22f,
        Alpha = 1f,
    };
    public float Intensity { get; set; } = 0.58f;
}

public sealed class PlayerPositionMarkerConfiguration
{
    public bool UseEncounterPalette { get; set; }
    // Kept as a migration bridge for schema-v2 configurations.
    public bool Enabled { get; set; }
    public SelfHighlightMode Mode { get; set; } = SelfHighlightMode.Off;
    public PlayerPositionMarkerStyle Style { get; set; } = PlayerPositionMarkerStyle.CameraFacing;
    public HighlightColourPreset ColourPreset { get; set; } = HighlightColourPreset.White;
    public SerializableColour CustomColour { get; set; } = new()
    {
        Red = 1f,
        Green = 1f,
        Blue = 1f,
        Alpha = 1f,
    };
    public float Radius { get; set; } = 0.18f;
    public float Opacity { get; set; } = 0.88f;
    public bool ShowBorder { get; set; } = true;
    public float BorderThickness { get; set; } = 1.25f;
    public bool DangerDetectionEnabled { get; set; } = true;
    public DangerColourPreset DangerColourPreset { get; set; } = DangerColourPreset.Red;
    public SerializableColour CustomDangerColour { get; set; } = new()
    {
        Red = 1f,
        Green = 0.12f,
        Blue = 0.08f,
        Alpha = 1f,
    };
}

public sealed class EncounterAwarenessConfiguration
{
    public EncounterPaletteConfiguration Palette { get; set; } = new();
    public NativeOmenColourConfiguration NativeColours { get; set; } = new();
    public EncounterOverlayConfiguration Overlay { get; set; } = new();
    public bool Enabled { get; set; }
    public bool NativeDetectionEnabled { get; set; } = true;
    public bool SplatoonIntegrationEnabled { get; set; }
    public bool TreatUnclassifiedSplatoonGeometryAsDanger { get; set; }
}

public sealed class ConvenienceConfiguration
{
    public bool PreventAfkDisconnect { get; set; }
    public bool SkipDialogue { get; set; }
    public bool SkipCutscenes { get; set; }
    public QuestRewardSelectionMode QuestRewardSelection { get; set; } = QuestRewardSelectionMode.Manual;
}

public sealed class NativeTargetOverlayConfiguration
{
    public NativeTargetOverlayMode Mode { get; set; } = NativeTargetOverlayMode.Off;
    public NativeTargetHpFormat HpFormat { get; set; } = NativeTargetHpFormat.CurrentMaximumAndPercentage;
    public HudNumberFormat NumberFormat { get; set; } = HudNumberFormat.Full;
    public float OffsetX { get; set; }
    public float OffsetY { get; set; } = 4f;
}

public sealed class ModernWindowConfiguration
{
    public bool Minimized { get; set; }
    public float ExpandedWidth { get; set; } = 920f;
    public float ExpandedHeight { get; set; } = 720f;
}

public sealed class HudAppearanceConfiguration
{
    public bool FollowPrismHp { get; set; }
    public bool FollowPrismMp { get; set; }
    public bool FollowPrismXp { get; set; }
    public SerializableColour Experience { get; set; } = new() { Red = 1f, Green = 0.76f, Blue = 0.28f, Alpha = 1f };
    public float WindowOpacity { get; set; } = 1f;

    public ConfigurationWindowTheme ConfigurationTheme { get; set; } = ConfigurationWindowTheme.SentinelModern;
    public ModernWindowConfiguration ModernWindow { get; set; } = new();
    public HpColourMode PlayerHpColourMode { get; set; } = HpColourMode.StaticRoleBased;
    public HpColourMode TargetHpColourMode { get; set; } = HpColourMode.StaticRoleBased;
    public SerializableColour PlayerHealth { get; set; } = new() { Red = 0.28f, Green = 0.76f, Blue = 0.43f, Alpha = 1f };
    public SerializableColour FriendlyHealth { get; set; } = new() { Red = 0.30f, Green = 0.72f, Blue = 0.48f, Alpha = 1f };
    public SerializableColour HostileHealth { get; set; } = new() { Red = 0.88f, Green = 0.20f, Blue = 0.18f, Alpha = 1f };
    public SerializableColour NeutralHealth { get; set; } = new() { Red = 0.56f, Green = 0.56f, Blue = 0.60f, Alpha = 1f };
    public SerializableColour Shield { get; set; } = new() { Red = 0.18f, Green = 0.55f, Blue = 1f, Alpha = 1f };
    public SerializableColour Mp { get; set; } = new() { Red = 0.22f, Green = 0.45f, Blue = 0.92f, Alpha = 1f };
}

public sealed class ExtendedCameraZoomConfiguration
{
    public bool Enabled { get; set; }
    public float MaximumZoomDistance { get; set; } = CameraZoomPolicy.DefaultExtendedMaximum;
}

public class HudConfigurationData
{
    public const int CurrentVersion = 16;

    public int Version { get; set; } = CurrentVersion;
    public bool Enabled { get; set; } = true;
    public GoalTrackerBook Tracker { get; set; } = new();
    // Retain the original serialized visibility key for pre-tracker settings files.
    public bool ShowGoalPins
    {
        get => Tracker?.Default?.Enabled == true;
        set => ((Tracker ??= new()).Default ??= new()).Enabled = value;
    }
    public LayoutBook Layouts { get; set; } = new();
    public bool Locked { get; set; } = true;
    public float GlobalScale { get; set; } = 1f;
    public float GlobalOpacity { get; set; } = 1f;
    public bool RespectNativeWindows { get; set; } = true;
    public PlayerModuleConfiguration Player { get; set; } = HudConfigurationDefaults.CreatePlayer();
    public TargetModuleConfiguration Target { get; set; } = HudConfigurationDefaults.CreateTarget();
    public CastModuleConfiguration PlayerCast { get; set; } = HudConfigurationDefaults.CreateCast(false);
    public CastModuleConfiguration TargetCast { get; set; } = HudConfigurationDefaults.CreateCast(true);
    public CurrencyTrackerConfiguration CurrencyTracker { get; set; } = HudConfigurationDefaults.CreateCurrencyTracker();
    public FocusTargetModuleConfiguration FocusTarget { get; set; } = HudConfigurationDefaults.CreateFocusTarget();
    public TargetOfTargetModuleConfiguration TargetOfTarget { get; set; } = HudConfigurationDefaults.CreateTargetOfTarget();
    public TargetingMeCounterConfiguration TargetingMeCounter { get; set; } = HudConfigurationDefaults.CreateTargetingMeCounter();
    public SelfHighlightConfiguration SelfHighlight { get; set; } = new();
    public PlayerPositionMarkerConfiguration PlayerPositionMarker { get; set; } = new();
    public ExtendedCameraZoomConfiguration Camera { get; set; } = new();
    public EncounterAwarenessConfiguration EncounterAwareness { get; set; } = new();
    public ConvenienceConfiguration Convenience { get; set; } = new();
    public HudAppearanceConfiguration Appearance { get; set; } = new();
}

public static class HudSizingPolicy
{
    public const float MinimumWidth = 180f;
    public const float CurrencyMinimumWidth = 64f;
    public const float MaximumWidth = 640f;
    public const float MinimumBarHeight = 8f;
    public const float MaximumBarHeight = 34f;
    public const float DefaultBarHeight = 20f;
}

public static class HudConfigurationDefaults
{
    public static CurrencyTrackerConfiguration CreateCurrencyTracker() => new()
    {
        Enabled = false, ClickToTarget = false, RightClickContextMenu = false, BorderEnabled = false,
        Width = 480f, Layout = new ModuleLayoutConfiguration { AnchorX = 0.5f, AnchorY = 0.97f },
    };

    public static CastModuleConfiguration CreateCast(bool target) => new()
    {
        Enabled = false,
        ClickToTarget = false,
        RightClickContextMenu = false,
        BorderEnabled = false,
        Width = 320f,
        Layout = new ModuleLayoutConfiguration { AnchorX = 0.5f, AnchorY = target ? 0.65f : 0.7f },
    };

    public static PlayerModuleConfiguration CreatePlayer() => new()
    {
        Layout = new ModuleLayoutConfiguration { AnchorX = 0.025f, AnchorY = 0.76f },
        Width = 285f,
    };

    public static TargetModuleConfiguration CreateTarget() => new()
    {
        Layout = new ModuleLayoutConfiguration { AnchorX = 0.73f, AnchorY = 0.76f },
        Width = 320f,
        ShowJob = true,
    };

    public static FocusTargetModuleConfiguration CreateFocusTarget() => new()
    {
        Layout = new ModuleLayoutConfiguration { AnchorX = 0.73f, AnchorY = 0.53f },
        Scale = 0.92f,
        Width = 300f,
    };

    public static TargetOfTargetModuleConfiguration CreateTargetOfTarget() => new()
    {
        Layout = new ModuleLayoutConfiguration { AnchorX = 0.73f, AnchorY = 0.91f },
        Scale = 0.86f,
        Opacity = 0.86f,
        Width = 260f,
        BarHeight = 16f,
    };

    public static TargetingMeCounterConfiguration CreateTargetingMeCounter() => new()
    {
        Layout = new ModuleLayoutConfiguration { AnchorX = 0.45f, AnchorY = 0.24f },
        Width = 220f,
        Opacity = 1f,
        BorderEnabled = false,
        BorderOpacity = 0f,
        ClickToTarget = false,
        RightClickContextMenu = false,
    };

    public static HudConfigurationData CreateAll() => new();
}

public static class HudConfigurationMigrator
{
    public static T Normalize<T>(T configuration)
        where T : HudConfigurationData
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var sourceVersion = configuration.Version;
        configuration.Player ??= HudConfigurationDefaults.CreatePlayer();
        configuration.Target ??= HudConfigurationDefaults.CreateTarget();
        configuration.PlayerCast ??= HudConfigurationDefaults.CreateCast(false);
        configuration.TargetCast ??= HudConfigurationDefaults.CreateCast(true);
        configuration.CurrencyTracker ??= HudConfigurationDefaults.CreateCurrencyTracker();
        configuration.FocusTarget ??= HudConfigurationDefaults.CreateFocusTarget();
        configuration.TargetOfTarget ??= HudConfigurationDefaults.CreateTargetOfTarget();
        configuration.TargetingMeCounter ??= HudConfigurationDefaults.CreateTargetingMeCounter();
        configuration.SelfHighlight ??= new SelfHighlightConfiguration();
        (configuration.Layouts ??= new()).Normalize();
        (configuration.Tracker ??= new()).Normalize();
        configuration.PlayerPositionMarker ??= new PlayerPositionMarkerConfiguration();
        configuration.Camera ??= new ExtendedCameraZoomConfiguration();
        configuration.EncounterAwareness ??= new EncounterAwarenessConfiguration();
        EncounterColourPolicy.Normalize(configuration.EncounterAwareness);
        configuration.Convenience ??= new ConvenienceConfiguration();
        configuration.Appearance ??= new HudAppearanceConfiguration();
        configuration.Appearance.ModernWindow ??= new ModernWindowConfiguration();
        configuration.Target.NativeHpOverlay ??= new NativeTargetOverlayConfiguration();
        configuration.FocusTarget.TargetOfFocus ??= new FocusTargetsTargetConfiguration();
        configuration.SelfHighlight.CustomColour ??= new SerializableColour
        {
            Red = 1f,
            Green = 0.82f,
            Blue = 0.22f,
            Alpha = 1f,
        };
        configuration.PlayerPositionMarker.CustomColour ??= new SerializableColour
        {
            Red = 1f,
            Green = 1f,
            Blue = 1f,
            Alpha = 1f,
        };
        configuration.PlayerPositionMarker.CustomDangerColour ??= new SerializableColour
        {
            Red = 1f,
            Green = 0.12f,
            Blue = 0.08f,
            Alpha = 1f,
        };

        configuration.Appearance.PlayerHealth ??= new HudAppearanceConfiguration().PlayerHealth;
        configuration.Appearance.FriendlyHealth ??= new HudAppearanceConfiguration().FriendlyHealth;
        configuration.Appearance.HostileHealth ??= new HudAppearanceConfiguration().HostileHealth;
        configuration.Appearance.NeutralHealth ??= new HudAppearanceConfiguration().NeutralHealth;
        configuration.Appearance.Shield ??= new HudAppearanceConfiguration().Shield;
        configuration.Appearance.Experience ??= new HudAppearanceConfiguration().Experience;
        configuration.Appearance.Mp ??= new HudAppearanceConfiguration().Mp;
        configuration.TargetingMeCounter.NormalColour ??= HudConfigurationDefaults.CreateTargetingMeCounter().NormalColour;
        configuration.TargetingMeCounter.ModerateColour ??= HudConfigurationDefaults.CreateTargetingMeCounter().ModerateColour;
        configuration.TargetingMeCounter.HighColour ??= HudConfigurationDefaults.CreateTargetingMeCounter().HighColour;
        configuration.TargetingMeCounter.ExtremeColour ??= HudConfigurationDefaults.CreateTargetingMeCounter().ExtremeColour;

        ApplyMigrations(configuration, sourceVersion);

        configuration.Appearance.ModernWindow.ExpandedWidth = ClampFinite(
            configuration.Appearance.ModernWindow.ExpandedWidth, 720f, 16384f, 920f);
        configuration.Appearance.ModernWindow.ExpandedHeight = ClampFinite(
            configuration.Appearance.ModernWindow.ExpandedHeight, 560f, 16384f, 720f);

        NormalizeModule(configuration.Player, HudConfigurationDefaults.CreatePlayer().Layout);
        NormalizeModule(configuration.Target, HudConfigurationDefaults.CreateTarget().Layout);
        NormalizeModule(configuration.PlayerCast, HudConfigurationDefaults.CreateCast(false).Layout);
        NormalizeModule(configuration.TargetCast, HudConfigurationDefaults.CreateCast(true).Layout);
        NormalizeModule(configuration.CurrencyTracker, HudConfigurationDefaults.CreateCurrencyTracker().Layout);
        configuration.CurrencyTracker.SelectedCurrencies = CurrencyPolicy.NormalizeSelection(configuration.CurrencyTracker.SelectedCurrencies).ToArray();
        if (!Enum.IsDefined(configuration.CurrencyTracker.Orientation)) configuration.CurrencyTracker.Orientation = CurrencyOrientation.Horizontal;
        if (!Enum.IsDefined(configuration.CurrencyTracker.Alignment)) configuration.CurrencyTracker.Alignment = CurrencyAlignment.Left;
        NormalizeModule(configuration.FocusTarget, HudConfigurationDefaults.CreateFocusTarget().Layout);
        NormalizeModule(configuration.TargetOfTarget, HudConfigurationDefaults.CreateTargetOfTarget().Layout);
        NormalizeModule(configuration.TargetingMeCounter, HudConfigurationDefaults.CreateTargetingMeCounter().Layout);

        configuration.GlobalScale = ClampFinite(configuration.GlobalScale, 0.65f, 1.75f, 1f);
        configuration.GlobalOpacity = ClampFinite(configuration.GlobalOpacity, 0.2f, 1f, 1f);
        configuration.SelfHighlight.Intensity = ClampFinite(configuration.SelfHighlight.Intensity, 0.15f, 1f, 0.58f);
        configuration.PlayerPositionMarker.Radius = ClampFinite(
            configuration.PlayerPositionMarker.Radius,
            PlayerPositionMarkerPolicy.MinimumRadius,
            PlayerPositionMarkerPolicy.MaximumRadius,
            PlayerPositionMarkerPolicy.DefaultRadius);
        configuration.PlayerPositionMarker.Opacity = ClampFinite(
            configuration.PlayerPositionMarker.Opacity,
            0.1f,
            1f,
            PlayerPositionMarkerPolicy.DefaultOpacity);
        configuration.PlayerPositionMarker.BorderThickness = ClampFinite(
            configuration.PlayerPositionMarker.BorderThickness,
            PlayerPositionMarkerPolicy.MinimumBorderThickness,
            PlayerPositionMarkerPolicy.MaximumBorderThickness,
            PlayerPositionMarkerPolicy.DefaultBorderThickness);
        configuration.Camera.MaximumZoomDistance = CameraZoomPolicy.NormalizeMaximum(
            configuration.Camera.MaximumZoomDistance);

        var colour = configuration.SelfHighlight.CustomColour;
        colour.Red = ClampFinite(colour.Red, 0f, 1f, 1f);
        colour.Green = ClampFinite(colour.Green, 0f, 1f, 0.82f);
        colour.Blue = ClampFinite(colour.Blue, 0f, 1f, 0.22f);
        colour.Alpha = ClampFinite(colour.Alpha, 0f, 1f, 1f);

        var markerColour = configuration.PlayerPositionMarker.CustomColour;
        markerColour.Red = ClampFinite(markerColour.Red, 0f, 1f, 1f);
        markerColour.Green = ClampFinite(markerColour.Green, 0f, 1f, 1f);
        markerColour.Blue = ClampFinite(markerColour.Blue, 0f, 1f, 1f);
        markerColour.Alpha = ClampFinite(markerColour.Alpha, 0f, 1f, 1f);

        NormalizeColour(configuration.PlayerPositionMarker.CustomDangerColour,
            new Vector4(1f, 0.12f, 0.08f, 1f));

        NormalizeColour(configuration.Appearance.PlayerHealth, new Vector4(0.28f, 0.76f, 0.43f, 1f));
        NormalizeColour(configuration.Appearance.FriendlyHealth, new Vector4(0.30f, 0.72f, 0.48f, 1f));
        NormalizeColour(configuration.Appearance.HostileHealth, new Vector4(0.88f, 0.20f, 0.18f, 1f));
        NormalizeColour(configuration.Appearance.NeutralHealth, new Vector4(0.56f, 0.56f, 0.60f, 1f));
        NormalizeColour(configuration.Appearance.Shield, new Vector4(0.18f, 0.55f, 1f, 1f));
        NormalizeColour(configuration.Appearance.Experience, new Vector4(1f, .76f, .28f, 1f));
        NormalizeColour(configuration.Appearance.Mp, new Vector4(0.22f, 0.45f, 0.92f, 1f));
        NormalizeColour(configuration.TargetingMeCounter.NormalColour, new Vector4(0.94f, 0.94f, 0.96f, 1f));
        NormalizeColour(configuration.TargetingMeCounter.ModerateColour, new Vector4(1f, 0.82f, 0.20f, 1f));
        NormalizeColour(configuration.TargetingMeCounter.HighColour, new Vector4(1f, 0.48f, 0.12f, 1f));
        NormalizeColour(configuration.TargetingMeCounter.ExtremeColour, new Vector4(1f, 0.14f, 0.12f, 1f));

        if (!Enum.IsDefined(configuration.SelfHighlight.Mode))
            configuration.SelfHighlight.Mode = SelfHighlightMode.Off;
        if (!Enum.IsDefined(configuration.SelfHighlight.ColourPreset))
            configuration.SelfHighlight.ColourPreset = HighlightColourPreset.Yellow;
        if (!Enum.IsDefined(configuration.PlayerPositionMarker.ColourPreset))
            configuration.PlayerPositionMarker.ColourPreset = HighlightColourPreset.White;
        if (!Enum.IsDefined(configuration.PlayerPositionMarker.Mode))
            configuration.PlayerPositionMarker.Mode = SelfHighlightMode.Off;
        if (!Enum.IsDefined(configuration.PlayerPositionMarker.Style))
            configuration.PlayerPositionMarker.Style = PlayerPositionMarkerStyle.CameraFacing;
        if (!Enum.IsDefined(configuration.PlayerPositionMarker.DangerColourPreset))
            configuration.PlayerPositionMarker.DangerColourPreset = DangerColourPreset.Red;
        if (!Enum.IsDefined(configuration.Player.ShieldDisplay))
            configuration.Player.ShieldDisplay = ShieldDisplayMode.BarAndText;
        if (!Enum.IsDefined(configuration.Target.ShieldDisplay))
            configuration.Target.ShieldDisplay = ShieldDisplayMode.BarAndText;
        if (!Enum.IsDefined(configuration.FocusTarget.ShieldDisplay))
            configuration.FocusTarget.ShieldDisplay = ShieldDisplayMode.BarAndText;
        if (!Enum.IsDefined(configuration.Player.MpDisplay))
            configuration.Player.MpDisplay = MpDisplayMode.BarAndText;
        if (!Enum.IsDefined(configuration.Target.MpDisplay))
            configuration.Target.MpDisplay = MpDisplayMode.Off;
        if (!Enum.IsDefined(configuration.FocusTarget.MpDisplay))
            configuration.FocusTarget.MpDisplay = MpDisplayMode.Off;
        if (!Enum.IsDefined(configuration.Appearance.PlayerHpColourMode))
            configuration.Appearance.PlayerHpColourMode = HpColourMode.StaticRoleBased;
        if (!Enum.IsDefined(configuration.Appearance.TargetHpColourMode))
            configuration.Appearance.TargetHpColourMode = HpColourMode.StaticRoleBased;
        if (!Enum.IsDefined(configuration.Target.NativeHpOverlay.Mode))
            configuration.Target.NativeHpOverlay.Mode = NativeTargetOverlayMode.Off;
        if (!Enum.IsDefined(configuration.Target.NativeHpOverlay.HpFormat))
            configuration.Target.NativeHpOverlay.HpFormat = NativeTargetHpFormat.CurrentMaximumAndPercentage;
        if (!Enum.IsDefined(configuration.Target.NativeHpOverlay.NumberFormat))
            configuration.Target.NativeHpOverlay.NumberFormat = HudNumberFormat.Full;
        if (!Enum.IsDefined(configuration.Convenience.QuestRewardSelection))
            configuration.Convenience.QuestRewardSelection = QuestRewardSelectionMode.Manual;
        if (!Enum.IsDefined(configuration.TargetingMeCounter.PvPVisibility))
            configuration.TargetingMeCounter.PvPVisibility = PvPThreatVisibility.FrontlineOnly;
        if (!Enum.IsDefined(configuration.Appearance.ConfigurationTheme))
            configuration.Appearance.ConfigurationTheme = ConfigurationWindowTheme.SentinelModern;

        configuration.TargetingMeCounter.NumberSize = ClampFinite(
            configuration.TargetingMeCounter.NumberSize, 24f, 120f, 64f);
        configuration.TargetingMeCounter.JobTextSize = ClampFinite(
            configuration.TargetingMeCounter.JobTextSize, 10f, 40f, 16f);
        configuration.TargetingMeCounter.DetailTextSize = ClampFinite(
            configuration.TargetingMeCounter.DetailTextSize, 10f, 28f, 14f);

        configuration.Target.NativeHpOverlay.OffsetX = ClampFinite(configuration.Target.NativeHpOverlay.OffsetX, -500f, 500f, 0f);
        configuration.Target.NativeHpOverlay.OffsetY = ClampFinite(configuration.Target.NativeHpOverlay.OffsetY, -250f, 250f, 4f);
        configuration.PlayerPositionMarker.Enabled = configuration.PlayerPositionMarker.Mode != SelfHighlightMode.Off;
        configuration.Player.ShowMp = configuration.Player.MpDisplay != MpDisplayMode.Off;
        configuration.Player.ShowShield = configuration.Player.ShieldDisplay != ShieldDisplayMode.Off;
        configuration.Target.ShowShield = configuration.Target.ShieldDisplay != ShieldDisplayMode.Off;
        configuration.FocusTarget.ShowShield = configuration.FocusTarget.ShieldDisplay != ShieldDisplayMode.Off;

        configuration.Version = HudConfigurationData.CurrentVersion;
        return configuration;
    }

    private static void NormalizeModule(HudModuleConfiguration module, ModuleLayoutConfiguration fallback)
    {
        module.MoveGroup = Math.Clamp(module.MoveGroup, 0, 8);
        module.Layout ??= new ModuleLayoutConfiguration
        {
            AnchorX = fallback.AnchorX,
            AnchorY = fallback.AnchorY,
        };
        module.Scale = ClampFinite(module.Scale, 0.6f, 1.8f, 1f);
        module.Opacity = ClampFinite(module.Opacity, 0.15f, 1f, 0.92f);
        module.Width = ClampFinite(module.Width, module is CurrencyTrackerConfiguration
            ? HudSizingPolicy.CurrencyMinimumWidth : HudSizingPolicy.MinimumWidth, HudSizingPolicy.MaximumWidth, 285f);
        module.BarHeight = ClampFinite(module.BarHeight, HudSizingPolicy.MinimumBarHeight, HudSizingPolicy.MaximumBarHeight, HudSizingPolicy.DefaultBarHeight);
        module.ArcHeight = ClampFinite(module.ArcHeight, ArcBarGeometry.MinimumHeight, ArcBarGeometry.MaximumHeight, 240f);
        module.ArcTextScale = ClampFinite(module.ArcTextScale, 0.5f, 2f, 1f);
        if (!Enum.IsDefined(module.BarStyle)) module.BarStyle = HudBarStyle.Standard;
        if (!Enum.IsDefined(module.ArcOrientation)) module.ArcOrientation = ArcOrientation.Auto;
        if (!Enum.IsDefined(module.ArcValueFormat)) module.ArcValueFormat = ArcValueFormat.CurrentAndTotal;
        module.BorderOpacity = ClampFinite(module.BorderOpacity, 0f, 1f, 0.72f);
        if (!Enum.IsDefined(module.Visibility))
            module.Visibility = ModuleVisibilityCondition.Always;
        if (!Enum.IsDefined(module.HpTextAlignment))
            module.HpTextAlignment = HudTextAlignment.Center;
        if (!Enum.IsDefined(module.NumberFormat))
            module.NumberFormat = HudNumberFormat.Full;
        if (!Enum.IsDefined(module.ClickableArea))
            module.ClickableArea = ModuleClickableArea.WholeModule;
        module.Layout.AnchorX = ClampFinite(module.Layout.AnchorX, 0f, 1f, fallback.AnchorX);
        module.Layout.AnchorY = ClampFinite(module.Layout.AnchorY, 0f, 1f, fallback.AnchorY);
    }

    private static void ApplyMigrations(HudConfigurationData configuration, int sourceVersion)
    {
        var version = Math.Max(0, sourceVersion);
        while (version < HudConfigurationData.CurrentVersion)
        {
            switch (version)
            {
                case 0:
                    // Schema 1 established the modular player/target layout.
                    version = 1;
                    break;
                case 1:
                    // Schema 2 added awareness and camera settings. Property initializers supply
                    // defaults only when these fields did not exist in the older document.
                    version = 2;
                    break;
                case 2:
                    configuration.Player.Width = HudConfigurationDefaults.CreatePlayer().Width;
                    configuration.Target.Width = HudConfigurationDefaults.CreateTarget().Width;
                    configuration.FocusTarget.Width = HudConfigurationDefaults.CreateFocusTarget().Width;
                    configuration.TargetOfTarget.Width = HudConfigurationDefaults.CreateTargetOfTarget().Width;
                    configuration.PlayerPositionMarker.Mode = configuration.PlayerPositionMarker.Enabled
                        ? SelfHighlightMode.Always
                        : SelfHighlightMode.Off;
                    configuration.Player.ShieldDisplay = configuration.Player.ShowShield
                        ? ShieldDisplayMode.BarAndText
                        : ShieldDisplayMode.Off;
                    configuration.Target.ShieldDisplay = configuration.Target.ShowShield
                        ? ShieldDisplayMode.BarAndText
                        : ShieldDisplayMode.Off;
                    configuration.FocusTarget.ShieldDisplay = configuration.FocusTarget.ShowShield
                        ? ShieldDisplayMode.BarAndText
                        : ShieldDisplayMode.Off;
                    version = 3;
                    break;
                case 3:
                    configuration.Player.MpDisplay = configuration.Player.ShowMp
                        ? MpDisplayMode.BarAndText
                        : MpDisplayMode.Off;
                    configuration.Target.MpDisplay = MpDisplayMode.Off;
                    configuration.FocusTarget.MpDisplay = MpDisplayMode.Off;
                    version = 4;
                    break;
                case 4:
                    // Schema 5 added player casts and Focus Target's Target. Their initializers
                    // populate only the newly introduced settings.
                    version = 5;
                    break;
                case 5:
                    // Schema 6 makes actor modules targetable. Existing v5 layout and display
                    // values are deliberately untouched.
                    configuration.Player.ClickToTarget = true;
                    configuration.Target.ClickToTarget = true;
                    configuration.FocusTarget.ClickToTarget = true;
                    configuration.TargetOfTarget.ClickToTarget = true;
                    configuration.Player.ClickableArea = ModuleClickableArea.WholeModule;
                    configuration.Target.ClickableArea = ModuleClickableArea.WholeModule;
                    configuration.FocusTarget.ClickableArea = ModuleClickableArea.WholeModule;
                    configuration.TargetOfTarget.ClickableArea = ModuleClickableArea.WholeModule;
                    version = 6;
                    break;
                case 6:
                    // Schema 7 adds independent native context menus, two-axis editor state,
                    // encounter awareness and opt-in convenience settings. Existing values are
                    // preserved; only the new capabilities receive defaults.
                    configuration.Player.RightClickContextMenu = true;
                    configuration.Target.RightClickContextMenu = true;
                    configuration.FocusTarget.RightClickContextMenu = true;
                    configuration.TargetOfTarget.RightClickContextMenu = true;
                    configuration.FocusTarget.TargetOfFocus.RightClickContextMenu = true;
                    version = 7;
                    break;
                case 7:
                    // Schema 8 changes only the marker presentation default. The exact actor/
                    // terrain origin, visibility, radius, colours, opacity, border and danger
                    // settings remain untouched.
                    configuration.PlayerPositionMarker.Style = PlayerPositionMarkerStyle.CameraFacing;
                    version = 8;
                    break;
                case 8:
                    // Schema 9 adds opt-in dialogue/cutscene skipping and reward selection.
                    // Property initializers provide Off/Manual defaults only for the new fields;
                    // every pre-existing convenience and HUD value remains unchanged.
                    version = 9;
                    break;
                case 9:
                    // Schema 10 adds the standalone PvP threat counter. Existing HUD,
                    // awareness, camera and quest-convenience values remain untouched.
                    configuration.TargetingMeCounter = HudConfigurationDefaults.CreateTargetingMeCounter();
                    version = 10;
                    break;
                case 10:
                    // Schema 11 adds only the configuration-window presentation selector.
                    // HUD layout, module styling and every gameplay setting remain untouched.
                    configuration.Appearance.ConfigurationTheme = ConfigurationWindowTheme.SentinelModern;
                    version = 11;
                    break;
                case 11:
                    // Schema 12 records only Modern minimize state and expanded dimensions.
                    // Initializers supply the new fields; all prior settings remain untouched.
                    version = 12;
                    break;
                case 12:
                    // Initializers add opt-in arcs and disabled independent casts. Preserve every old field.
                    version = 13;
                    break;
                case 13:
                    // Schema 14 defaults new arc text options and an opt-in currency module only.
                    version = 14;
                    break;
                case 14:
                    // New visual systems are opt-in. Initializers preserve every existing module value.
                    version = 15;
                    break;
                case 15:
                    // Native window clipping is a new default only; preserve all existing HUD settings.
                    version = 16;
                    break;
                default:
                    version = HudConfigurationData.CurrentVersion;
                    break;
            }
        }
    }

    private static float ClampFinite(float value, float minimum, float maximum, float fallback)
        => float.IsFinite(value) ? Math.Clamp(value, minimum, maximum) : fallback;

    private static void NormalizeColour(SerializableColour colour, Vector4 fallback)
    {
        colour.Red = ClampFinite(colour.Red, 0f, 1f, fallback.X);
        colour.Green = ClampFinite(colour.Green, 0f, 1f, fallback.Y);
        colour.Blue = ClampFinite(colour.Blue, 0f, 1f, fallback.Z);
        colour.Alpha = ClampFinite(colour.Alpha, 0f, 1f, fallback.W);
    }
}
