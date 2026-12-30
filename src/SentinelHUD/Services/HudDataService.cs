using System.Globalization;
using System.Numerics;
using System.Text;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;
using SentinelHUD.Core;
using NativeCharacter = FFXIVClientStructs.FFXIV.Client.Game.Character.Character;
using SentinelCore.Dalamud.Jobs;
using SentinelCore.Jobs;
using LuminaAction = Lumina.Excel.Sheets.Action;

namespace SentinelHUD.Services;

public sealed class HudDataService
{
    private readonly IObjectTable objectTable;
    private readonly ITargetManager targetManager;
    private readonly IDataManager dataManager;
    private readonly Dictionary<uint, JobMetadata> jobs;
    private readonly Dictionary<uint, string> actionNames = new();
    private readonly Dictionary<uint, string> statusNames = new();
    private readonly StringBuilder statusBuilder = new(192);

    public HudDataService(IObjectTable objectTable, ITargetManager targetManager, IDataManager dataManager)
    {
        this.objectTable = objectTable;
        this.targetManager = targetManager;
        this.dataManager = dataManager;
        jobs = new DalamudJobMetadataProvider(dataManager)
            .Snapshot()
            .ToDictionary(job => job.ClassJobId);
    }

    public IPlayerCharacter? LocalPlayer
    {
        get
        {
            var actor = objectTable.LocalPlayer;
            if (IsUsable(actor)) return actor;
            // The local wrapper can lag behind the object table on a reload.
            var state = Plugin.PlayerState;
            if (!state.IsLoaded || state.EntityId is 0 or 0xe0000000) return null;
            var current = objectTable.SearchById(state.EntityId) as IPlayerCharacter;
            return IsUsable(current) && current!.EntityId == state.EntityId ? current : null;
        }
    }

    public bool IsCombatJob(ICharacter actor) => GetJob(actor)?.Category is
        JobCategory.Tank or JobCategory.Healer or JobCategory.MeleeDps or JobCategory.PhysicalRangedDps
        or JobCategory.MagicalRangedDps or JobCategory.LimitedJob;

    // The XP addon can be hidden, initializing or still on the previous job.
    // Ask the current player for both values. Do not synthesize a level cap
    // from a generic XP table, especially on limited or level-synced jobs.
    public static unsafe ExperienceGauge? Experience(uint id, out bool capped)
    {
        capped = false;
        if (id is 0 or > byte.MaxValue || !Plugin.PlayerState.IsLoaded || Plugin.PlayerState.ClassJob.RowId != id)
            return null;
        var state = FFXIVClientStructs.FFXIV.Client.Game.UI.PlayerState.Instance();
        if (state == null || !state->IsLoaded || state->CurrentClassJobId != id) return null;
        var max = state->GetCurrentClassJobMaxLevel();
        if (max > 0 && Plugin.PlayerState.Level >= max)
        {
            capped = true;
            return null;
        }
        var needed = state->GetCurrentClassJobNeededExp();
        var current = state->GetCurrentClassJobExp();
        return ExperienceGauge.Read(id,state->CurrentClassJobId,current,needed,0);
    }

    public IGameObject? Target => Validate(targetManager.Target);

    public IGameObject? FocusTarget => Validate(targetManager.FocusTarget);

    public IGameObject? ResolveTargetOfTarget(IGameObject? target)
    {
        if (target is null
            || !IsUsable(target)
            || target.TargetObjectId == 0
            || target.TargetObjectId == ulong.MaxValue)
            return null;
        return Validate(objectTable.SearchById(target.TargetObjectId));
    }

    public JobMetadata? GetJob(IGameObject actor)
        => actor is ICharacter character && jobs.TryGetValue(character.ClassJob.RowId, out var metadata)
            ? metadata
            : null;

    public string GetRoleName(IGameObject actor)
        => GetJob(actor)?.Category switch
        {
            JobCategory.Tank => "Tank",
            JobCategory.Healer => "Healer",
            JobCategory.MeleeDps => "Melee DPS",
            JobCategory.PhysicalRangedDps => "Physical Ranged DPS",
            JobCategory.MagicalRangedDps => "Magical Ranged DPS",
            JobCategory.LimitedJob => "Limited Job",
            JobCategory.Crafter => "Crafter",
            JobCategory.Gatherer => "Gatherer",
            _ => "Other",
        };

    public RoleHue GetRoleHue(IGameObject actor) => GetJob(actor)?.RoleHue ?? RoleHue.Neutral;

    public float GetDistance(IGameObject actor)
    {
        var player = LocalPlayer;
        if (player is null)
            return float.NaN;
        var centreDistance = Vector3.Distance(player.Position, actor.Position);
        return Math.Max(0f, centreDistance - player.HitboxRadius - actor.HitboxRadius);
    }

    public unsafe CastSnapshot GetCastSnapshot(IGameObject? actor)
    {
        if (!IsUsable(actor) || actor is not ICharacter) return default;
        try
        {
            if (actor is IBattleChara battle)
            {
                // Prefer Dalamud's display timing, which includes cast speed adjustments.
                if (!battle.IsCasting) return default;
                var live = CastSnapshot.Create(battle.GameObjectId,true,battle.CastActionId,battle.CastActionType,
                    battle.CurrentCastTime,battle.TotalCastTime);
                if (live.IsCasting) return live;
            }
            var native = (NativeCharacter*)actor.Address;
            if (native == null || native->VirtualTable == null) return default;
            // Character's virtual getter also supports characters without an IBattleChara wrapper.
            var cast = native->GetCastInfo();
            return cast == null ? default : CastSnapshot.Create(actor.GameObjectId, cast->IsCasting,
                cast->ActionId, cast->ActionType, cast->CurrentCastTime, cast->TotalCastTime);
        }
        catch { return default; }
    }

    public string GetCastName(CastSnapshot cast)
    {
        if (!cast.IsCasting || cast.ActionId == 0)
            return string.Empty;
        if (actionNames.TryGetValue(cast.ActionId, out var cached))
            return cached;

        var name = dataManager.GetExcelSheet<LuminaAction>().TryGetRow(cast.ActionId, out var action)
            ? action.Name.ToString()
            : string.Empty;
        if (string.IsNullOrWhiteSpace(name))
            name = string.Create(CultureInfo.InvariantCulture, $"Action {cast.ActionId}");
        actionNames[cast.ActionId] = name;
        return name;
    }

    public string GetStatusSummary(IBattleChara actor, int maximumStatuses = 5)
    {
        statusBuilder.Clear();
        var written = 0;
        foreach (var status in actor.StatusList)
        {
            if (status.StatusId == 0)
                continue;
            var name = GetStatusName(status.StatusId);
            if (name.Length == 0)
                continue;
            if (written > 0)
                statusBuilder.Append("  •  ");
            statusBuilder.Append(name);
            if (status.RemainingTime > 0f && status.RemainingTime < 3600f)
                statusBuilder.Append(CultureInfo.InvariantCulture, $" {status.RemainingTime:0}s");
            written++;
            if (written >= maximumStatuses)
                break;
        }
        return statusBuilder.ToString();
    }

    private string GetStatusName(uint statusId)
    {
        if (statusNames.TryGetValue(statusId, out var cached))
            return cached;
        var name = dataManager.GetExcelSheet<Status>().TryGetRow(statusId, out var status)
            ? status.Name.ToString()
            : string.Empty;
        statusNames[statusId] = name;
        return name;
    }

    private static IGameObject? Validate(IGameObject? actor) => IsUsable(actor) ? actor : null;

    private static bool IsUsable(IGameObject? actor)
    {
        try
        {
            return actor is not null && actor.IsValid() && actor.Address != nint.Zero;
        }
        catch
        {
            return false;
        }
    }
}

