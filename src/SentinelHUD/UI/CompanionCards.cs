using Dalamud.Bindings.ImGui;
using SentinelCore.UI;
using SentinelHUD.Core;

namespace SentinelHUD.UI;

internal sealed class CompanionCards(Action<SentinelPluginStatus> open)
{
    private sealed record Card(SentinelPluginDefinition Plugin, string Status, bool Loaded,
        string[]? Details, SentinelCardAction? Action);

    private IReadOnlyList<SentinelPluginStatus>? previous;
    private bool previousAvailable;
    private Card[] cards = [];
    private string summary = string.Empty;

    public void Draw(IReadOnlyList<SentinelPluginStatus> statuses, bool available, float scale)
    {
        // Discovery replaces its snapshot as a unit. Reuse labels, actions and details between refreshes.
        if (!ReferenceEquals(previous, statuses) || previousAvailable != available)
        {
            previous = statuses;
            previousAvailable = available;
            summary = available ? SentinelEcosystemRegistry.Summarize(statuses).Description
                : "Waiting for a fresh plugin list.";
            cards = statuses.Select(s => Create(s, available)).ToArray();
        }

        ImGui.TextWrapped(summary);
        ImGui.TextWrapped("All companions are optional. Loaded plugins may still need configuration.");
        ImGui.Spacing();
        foreach (var card in cards)
            SentinelStatusCard.DrawPlugin(card.Plugin.InternalName, card.Plugin.DisplayName, card.Status,
                card.Loaded, required: false, scale, card.Plugin.Description, card.Details, card.Action);
        ImGui.Spacing();
    }

    private Card Create(SentinelPluginStatus status, bool available)
    {
        if (!available) return new(status.Definition, "UNKNOWN", false, null, null);
        var loaded = status.State == SentinelCompanionState.Enabled;
        var label = loaded ? "LOADED" :
            status.State == SentinelCompanionState.InstalledDisabled ? "DISABLED" : "NOT INSTALLED";
        var action = !loaded ? "Installer" : status.HasConfigUi ? "Open settings" : status.HasMainUi ? "Open" : null;
        return new(status.Definition, label, loaded,
            status.Version is null ? null : [$"Installed version: v{status.Version}",
                loaded ? "Loaded / readiness not queried" : "Installed / not loaded"],
            action == null ? null : new(action, true, () => open(status)));
    }
}
