using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using SentinelCore.UI;
using SentinelHUD.Core;

namespace SentinelHUD.Services;

// Only skip one draw, never edit a game visibility flag or retain any addon pointer.
// A draw ticket comes from the last complete frame, not the studio's configured owner.
internal sealed class PlayerGaugeFallback : IDisposable
{
    private readonly IAddonLifecycle lifecycle;
    private readonly HudRendererSource source;
    private readonly PlayerGaugeLease lease;
    private static readonly string[] Names = ["_ParameterWidget", "_Exp", "_CastBar"];
    internal delegate Configuration HudRendererSource();

    internal PlayerGaugeFallback(IAddonLifecycle lifecycle, PlayerGaugeLease lease, HudRendererSource source)
    {
        this.lifecycle = lifecycle;
        this.source = source;
        this.lease = lease;
        try
        {
            foreach (var name in Names) lifecycle.RegisterListener(AddonEvent.PreDraw, name, Before);
        }
        catch
        {
            // Keep the native fallback available if this client lacks the draw callback.
            Dispose();
        }
    }

    private void Before(AddonEvent _, AddonArgs args)
    {
        var (gauge, id) = args.AddonName switch
        {
            "_ParameterWidget" => (HudReplacements.Parameters, "parameters"),
            "_Exp" => (HudReplacements.Experience, "experience"),
            "_CastBar" => (HudReplacements.Casts, "casts"),
            _ => (HudReplacements.None, "")
        };
        if (gauge == HudReplacements.None) return;
        var config = source();
        if (!config.Enabled || !config.Locked || !Plugin.PlayerState.IsLoaded ||
            !HudStudio.For(id).AllowHud || (SharedHudPolicy.Configured(config) & gauge) == 0)
            return;
        if (lease.Take(gauge, Plugin.PlayerState.ClassJob.RowId, Environment.TickCount64))
            args.PreventOriginal();
    }

    public void Dispose()
    {
        lease.Clear();
        lifecycle.UnregisterListener(AddonEvent.PreDraw, Before);
    }
}
