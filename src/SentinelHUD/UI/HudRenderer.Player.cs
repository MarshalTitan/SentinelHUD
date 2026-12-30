using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;
using SentinelCore.Diagnostics;
using SentinelCore.UI;
using SentinelHUD.Core;
using SentinelHUD.Services;

namespace SentinelHUD.UI;

public sealed partial class HudRenderer
{
    internal PlayerGaugeLease Gauges { get; } = new();
    internal BarState HealthState { get; private set; }
    internal BarState ManaState { get; private set; }
    internal BarState CastState { get; private set; }
    internal BarState ExperienceState { get; private set; }
    internal Vector2 PanelPosition { get; private set; }
    internal Vector2 PanelSize { get; private set; }
    internal bool ExperienceFromPlayer { get; private set; }
    internal string LastFailure { get; private set; } = "";
    private HudReplacements painted;
    private ExperienceGauge? experience;
    private bool previewXp;
    private uint frameJob;
    private long nextError;
    private ScreenRectangle hpArea, mpArea, xpArea, castArea;

    private static ScreenRectangle ContentBounds(Vector2 start)
    {
        var width = Math.Max(1f,ImGui.GetContentRegionAvail().X);
        return new(start.X,start.Y,start.X+width,Math.Max(start.Y+1,ImGui.GetCursorScreenPos().Y-ImGui.GetStyle().ItemSpacing.Y));
    }

    private ScreenRectangle ArcBounds(bool mana)
    {
        var count = ArcHitRegions.BandsPerTrack;
        int first = mana ? count : 0;
        if (playerArc.HitBandCount < first + count) return default;
        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        for (int i=first;i<first+count;i++)
        {
            var band = playerArc.GetHitBand(i);
            min = Vector2.Min(min,band.Minimum);
            max = Vector2.Max(max,band.Maximum);
        }
        return new(min.X,min.Y,max.X,max.Y);
    }

    private static BarState Owner(string id, BarState current)
    {
        var choice = HudStudio.For(id);
        return current != BarState.Pending || choice.AllowHud ? current :
            choice.Mode == HudMode.Native ? BarState.NativeOwner : BarState.PrismOwner;
    }

    internal void Failed(Exception e)
    {
        Gauges.Clear();
        if (HealthState == BarState.Pending) HealthState = ManaState = BarState.Failed;
        if (CastState == BarState.Pending) CastState = BarState.Failed;
        if (ExperienceState == BarState.Pending) ExperienceState = BarState.Failed;
        LastFailure = e.GetType().Name;
        if (Environment.TickCount64 < nextError) return;
        nextError = Environment.TickCount64 + 15000;
        diagnostics.Error("HUD drawing was interrupted. Native gauges remain available.", e);
    }

    private void DrawVitals(Configuration c, RuntimeVisibilityState runtime, ICharacter? player)
    {
        hpArea = mpArea = xpArea = castArea = default;
        var moving = condition[ConditionFlag.BetweenAreas] || condition[ConditionFlag.BetweenAreas51];
        BarState Gate(HudModuleConfiguration m) => PlayerVisibility.Check(c.Enabled, gameGui.GameUiHidden,
            runtime.IsLoggedIn, moving, c.Locked, m, runtime.IsInCombat, runtime.IsInDuty, player != null);
        var gate = Gate(c.Player);
        var separate = c.PlayerCast.Enabled;
        HealthState = ManaState = Owner("parameters",gate);
        ExperienceState = !c.Player.ShowExperience ? BarState.ExperienceOff : Owner("experience",gate);
        CastState = Owner("casts",separate ? Gate(c.PlayerCast) : gate);
        frameJob = player?.ClassJob.RowId ?? 0;
        playerCastSnapshot = moving || !runtime.IsLoggedIn ? default : data.GetCastSnapshot(player);
        if (CastState == BarState.Pending)
        {
            var hasFields = separate
                ? c.PlayerCast.ShowCastBar || c.PlayerCast.ShowCastName || c.PlayerCast.ShowCastPercentage || c.PlayerCast.ShowCastRemainingTime
                : c.Player.ShowCastBar || c.Player.ShowCastName || c.Player.ShowCastPercentage || c.Player.ShowCastRemainingTime;
            if (!separate && c.Player.BarStyle == HudBarStyle.Arc) CastState = BarState.SeparateOff;
            else if (!hasFields && c.Locked) CastState = BarState.NoFields;
            else if (!playerCastSnapshot.IsCasting && c.Locked) CastState = BarState.Idle;
        }

        if (ManaState == BarState.Pending)
        {
            if (c.Player.MpDisplay == MpDisplayMode.Off) ManaState = BarState.Disabled;
            else if (player?.MaxMp == 0) ManaState = BarState.NoResource;
        }
        experience = null;
        previewXp = ExperienceFromPlayer = false;
        if (ExperienceState == BarState.Pending)
        {
            ExperienceState = moving || !runtime.IsLoggedIn ? BarState.MissingGauge : ReadExperience(frameJob);
            if (!c.Locked && experience == null)
            {
                previewXp = true;
                experience = new ExperienceGauge(62,100,0);
                ExperienceState = BarState.Pending;
            }
        }

        var attachments = HealthState != BarState.Pending;
        if (!attachments || ExperienceState == BarState.Pending || (!separate && CastState == BarState.Pending))
        {
            try
            {
                DrawModule(HudModuleKind.Player, c.Player, c, player,
                    attachments ? DrawAttachedMeters : DrawPlayer, actorRequired:false,
                    transparentBackground:attachments, attachmentsOnly:attachments);
            }
            catch (Exception e) { Failed(e); }
        }
        PlayerVisible = PlayerVisibility.Visible(HealthState) || PlayerVisibility.Visible(ManaState);
        if (separate && CastState == BarState.Pending)
        {
            try { DrawSeparateCast(HudModuleKind.PlayerCast, c.PlayerCast, c, player, runtime); }
            catch (Exception e) { Failed(e); }
        }
        if (!c.Locked || player == null || moving || !runtime.IsLoggedIn || LastFailure.Length != 0) return;

        // The stock resource widget can also contain CP/GP. Do not take it over
        // unless both resources are represented for a combat job.
        var allowed = HudReplacements.None;
        static bool Live(BarState state) => state is BarState.Rendered or BarState.Clipped;
        if (Live(HealthState) && Live(ManaState) && player.MaxHp > 0 &&
            data.IsCombatJob(player) && c.Player.MpDisplay is MpDisplayMode.BarOnly or MpDisplayMode.BarAndText)
            allowed |= HudReplacements.Parameters;
        if (Live(ExperienceState)) allowed |= HudReplacements.Experience;
        if (Live(CastState) && playerCastSnapshot.IsCasting &&
            (separate ? c.PlayerCast.ShowCastBar : c.Player.ShowCastBar)) allowed |= HudReplacements.Casts;
        Gauges.Publish(allowed & painted,frameJob,Environment.TickCount64);
    }

    private unsafe BarState ReadExperience(uint job)
    {
        if (job == 0) return BarState.MissingGauge;
        try
        {
            var addon = gameGui.GetAddonByName<FFXIVClientStructs.FFXIV.Client.UI.AddonExp>("_Exp");
            bool loaded = addon != null && addon->RootNode != null;
            if (loaded && addon->ClassJob == job)
            {
                experience = ExperienceGauge.Read(job,addon->ClassJob,addon->CurrentExp,addon->RequiredExp,addon->RestedExp);
                if (experience != null) return BarState.Pending;
            }
            // Never mix a prior job's native gauge with current player-state data.
            experience = HudDataService.Experience(job,out bool capped);
            if (capped) return BarState.NoExperience;
            ExperienceFromPlayer = experience != null;
            if (experience != null) return BarState.Pending;
            if (loaded && addon->ClassJob == job && addon->RequiredExp == 0) return BarState.NoExperience;
            return !loaded ? BarState.MissingGauge : addon->ClassJob != job ? BarState.SwitchingJob : BarState.InvalidGauge;
        }
        catch { return BarState.MissingGauge; }
    }

    // Run after the draw-list clipper. An empty auto-size pass, an invisible
    // rectangle and a drawing exception must not claim a live replacement.
    private void FinishVitals(HudModuleKind kind, bool began, bool emitted, Vector2 position, Vector2 size,
        Vector2 origin, Vector2 viewport, Configuration config)
    {
        if (kind is not (HudModuleKind.Player or HudModuleKind.PlayerCast)) return;
        var area = ScreenRectangle.FromPositionSize(position,size);
        var separate = kind == HudModuleKind.PlayerCast;
        BarState Result(HudReplacements id, bool preview, ScreenRectangle bounds)
        {
            if (!NativeUiOcclusionMask.Valid(bounds)) bounds = area;
            var hit = NativeUiOcclusion.Mask.Intersects(bounds);
            var covered = hit && NativeUiOcclusion.Mask.FullyCovers(bounds);
            var visible = ScreenRectangle.FromPositionSize(origin,viewport).Intersects(bounds) && area.Intersects(bounds);
            return PlayerVisibility.Result(began, emitted && (painted & id) != 0,visible,covered,hit,preview);
        }
        if (!separate)
        {
            PanelPosition = position;
            PanelSize = size;
            if (HealthState == BarState.Pending) HealthState = Result(HudReplacements.Parameters,!config.Locked,hpArea);
            if (ManaState == BarState.Pending)
                ManaState = config.Player.MpDisplay == MpDisplayMode.TextOnly && PlayerVisibility.Visible(HealthState)
                    ? BarState.TextOnly : Result(HudReplacements.Parameters,!config.Locked,mpArea);
            if (ExperienceState == BarState.Pending) ExperienceState = Result(HudReplacements.Experience,previewXp,xpArea);
        }
        if (separate == config.PlayerCast.Enabled && CastState == BarState.Pending)
        {
            CastState = Result(HudReplacements.Casts,!playerCastSnapshot.IsCasting,castArea);
            if (PlayerVisibility.Visible(CastState) && !(separate ? config.PlayerCast.ShowCastBar : config.Player.ShowCastBar))
                CastState = BarState.TextOnly;
        }
    }
}
