namespace SentinelHUD.Core;

public enum SentinelCompanionState
{
    NotInstalled = 0,
    InstalledDisabled = 1,
    Enabled = 2,
}

public sealed record SentinelPluginDefinition(
    string DisplayName,
    string InternalName,
    string Description);

public readonly record struct SentinelPluginObservation(
    string InternalName,
    bool IsLoaded,
    string? Version,
    bool HasConfigUi = false,
    bool HasMainUi = false);

public sealed record SentinelPluginStatus(
    SentinelPluginDefinition Definition,
    SentinelCompanionState State,
    string? Version,
    bool HasConfigUi = false,
    bool HasMainUi = false);

public readonly record struct SentinelEcosystemSummary(
    int Total,
    int Installed,
    int Enabled,
    int Disabled)
{
    public string Description => Installed == Total && Disabled == 0
        ? "All known Sentinel companions are loaded."
        : Disabled > 0
            ? $"{Enabled} Sentinel {(Enabled == 1 ? "plugin" : "plugins")} enabled · {Disabled} installed but disabled · {Total - Installed} not installed"
            : $"{Installed} of {Total} Sentinel plugins installed · {Enabled} enabled";
}

/// <summary>
/// Canonical Sentinel HUD registry for optional, user-installed Dalamud companions.
/// Shared libraries and non-Dalamud projects intentionally do not belong here.
/// </summary>
public static class SentinelEcosystemRegistry
{
    private static readonly SentinelPluginDefinition[] Entries =
    [
        new(
            "S Rank Sentinel",
            "SRankSentinel",
            "S-rank travel, parking, tagging and recovery."),
        new(
            "Classy Sentinel",
            "ClassySentinel",
            "Controller-friendly gear-set and job launcher."),
        new(
            "Sentinel Relay",
            "SentinelRelay",
            "Two-way chat relay between FFXIV and Discord."),
        new(
            "Sentinel Profiles",
            "SentinelProfiles",
            "Manual plugin profile switching."),
        new("Sentinel Hub", "SentinelHub", "Shared dashboard, treasure maps and readiness."),
        new("Sentinel Train", "SentinelTrain", "Hunt train riding and A-rank reports."),
        new("Sentinel Leves", "SentinelLeves", "Selected battleleves and turn-ins."),
        new("Sentinel Scheduler", "SentinelScheduler", "Fishing windows and supervised sessions."),
        new("Sentinel Rewind", "SentinelRewind", "Local performance and event history."),
        new("Sentinel Duo", "SentinelDuo", "Shared progress and activities."),
        new("Sentinel Goals", "SentinelGoals", "Personal goals and optional pinned progress on this HUD."),
        new("Sentinel Inventory", "SentinelInventory", "Storage search and supply checks."),
        new("Sentinel Spoils", "SentinelSpoils", "Treasure sessions, loot and party shares."),
        new("Sentinel Farms", "SentinelFarms", "Repeated duty clears and reward tracking."),
        new("Sentinel Reset", "SentinelReset", "Daily and weekly task checklists."),
    ];

    public static IReadOnlyList<SentinelPluginDefinition> Plugins => Entries;

    public static IReadOnlyList<SentinelPluginStatus> Resolve(
        IEnumerable<SentinelPluginObservation> installedPlugins)
    {
        ArgumentNullException.ThrowIfNull(installedPlugins);
        var installed = installedPlugins
            .GroupBy(plugin => plugin.InternalName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.OrderByDescending(plugin => plugin.IsLoaded).First(),
                StringComparer.OrdinalIgnoreCase);

        return Entries.Select(definition =>
        {
            if (!installed.TryGetValue(definition.InternalName, out var observed))
            {
                return new SentinelPluginStatus(
                    definition,
                    SentinelCompanionState.NotInstalled,
                    null);
            }

            return new SentinelPluginStatus(
                definition,
                observed.IsLoaded
                    ? SentinelCompanionState.Enabled
                    : SentinelCompanionState.InstalledDisabled,
                string.IsNullOrWhiteSpace(observed.Version) ? null : observed.Version,
                observed.HasConfigUi, observed.HasMainUi);
        }).ToArray();
    }

    public static SentinelEcosystemSummary Summarize(
        IEnumerable<SentinelPluginStatus> statuses)
    {
        ArgumentNullException.ThrowIfNull(statuses);
        var snapshot = statuses.ToArray();
        var enabled = snapshot.Count(status => status.State == SentinelCompanionState.Enabled);
        var disabled = snapshot.Count(status => status.State == SentinelCompanionState.InstalledDisabled);
        return new SentinelEcosystemSummary(
            snapshot.Length,
            enabled + disabled,
            enabled,
            disabled);
    }
}
