using Dalamud.Plugin;
using SentinelCore.Diagnostics;
using SentinelHUD.Core;

namespace SentinelHUD.Services;

public sealed class SentinelEcosystemStatusService : IDisposable
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(3);
    private readonly IDalamudPluginInterface pluginInterface;
    private readonly DiagnosticBuffer diagnostics;
    private IReadOnlyList<SentinelPluginStatus> snapshot =
        SentinelEcosystemRegistry.Resolve(Array.Empty<SentinelPluginObservation>());
    private long nextRefresh;
    private string? lastFailureMessage;
    private bool disposed;

    public SentinelEcosystemStatusService(
        IDalamudPluginInterface pluginInterface,
        DiagnosticBuffer diagnostics)
    {
        this.pluginInterface = pluginInterface;
        this.diagnostics = diagnostics;
        pluginInterface.ActivePluginsChanged += OnActivePluginsChanged;
        Refresh(force: true);
    }

    public IReadOnlyList<SentinelPluginStatus> Snapshot => snapshot;

    public bool Current { get; private set; }

    public string StateDescription { get; private set; } = "Waiting for the first Dalamud plugin snapshot.";

    public void Refresh(bool force = false)
    {
        if (disposed || !force && Environment.TickCount64 < Volatile.Read(ref nextRefresh))
            return;

        Volatile.Write(ref nextRefresh, Environment.TickCount64 + (long)RefreshInterval.TotalMilliseconds);
        try
        {
            var observed = pluginInterface.InstalledPlugins.Select(plugin =>
                new SentinelPluginObservation(
                    plugin.InternalName,
                    plugin.IsLoaded,
                    plugin.Version.ToString(),
                    plugin.IsLoaded && plugin.HasConfigUi,
                    plugin.IsLoaded && plugin.HasMainUi));
            snapshot = SentinelEcosystemRegistry.Resolve(observed);
            var summary = SentinelEcosystemRegistry.Summarize(snapshot);
            StateDescription = $"Dalamud plugin snapshot ready: {summary.Enabled} enabled, {summary.Disabled} disabled, {summary.Total - summary.Installed} not installed.";
            Current = true;
            lastFailureMessage = null;
        }
        catch (Exception exception)
        {
            Current = false;
            StateDescription = "Plugin discovery is temporarily unavailable. Retrying automatically.";
            if (!string.Equals(lastFailureMessage, exception.Message, StringComparison.Ordinal))
            {
                lastFailureMessage = exception.Message;
                diagnostics.Warning($"Sentinel ecosystem status refresh failed: {exception.Message}");
            }
        }
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        pluginInterface.ActivePluginsChanged -= OnActivePluginsChanged;
    }

    private void OnActivePluginsChanged(IActivePluginsChangedEventArgs _)
        => Volatile.Write(ref nextRefresh, 0);
}
