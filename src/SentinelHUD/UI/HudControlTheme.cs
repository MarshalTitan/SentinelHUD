using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using SentinelCore.UI;
using SentinelHUD.Core;

namespace SentinelHUD.UI;

/// <summary>The inspector can draw before, after or inside the standalone HUD window.</summary>
internal sealed class HudControlTheme(SentinelModernMotion shellMotion) : IDisposable
{
    private readonly SentinelModernMotion inspectorMotion = new();
    private int windowLayout;
    private int inspectorLayout;
    private float inspectorScale;

    public bool Inspecting { get; private set; }
    private int Layout => Inspecting ? inspectorLayout : windowLayout;
    public bool Modern => Layout >= (int)ConfigurationWindowTheme.SentinelModern;
    public bool Obsidian => Layout >= (int)ConfigurationWindowTheme.Obsidian;
    public float Scale => Inspecting ? inspectorScale : Obsidian ? ObsidianStyle.Scale : ImGuiHelpers.GlobalScale;
    public SentinelModernMotion Motion => Inspecting ? inspectorMotion : shellMotion;

    public void PrepareWindow(ConfigurationWindowTheme local) => windowLayout = Appearance.Resolve((int)local);

    public bool Inspect(string id, Configuration settings, ObsidianFonts? fonts, bool systemReducedMotion,
        Action<string> draw)
    {
        if (Inspecting) return false;

        // The containing plugin owns the ImGui style, opacity and fonts. Borrow its
        // matching Core state only for this call, without preparing a second window.
        using var host = EmbeddedTheme.Inherit();
        inspectorLayout = host.Present ? host.Layout : ObsidianStyle.Active
            ? (int)ConfigurationWindowTheme.Obsidian
            : Appearance.Resolve((int)settings.Appearance.ConfigurationTheme);
        // An older host may not advertise a theme. Local studio draws already have
        // the right style on the stack, so never apply that scope twice.
        using var fallback = !host.Present && !ObsidianStyle.Active &&
            inspectorLayout >= (int)ConfigurationWindowTheme.Obsidian
            ? ObsidianStyle.Push(settings.Design, fonts) : default;
        inspectorScale = host.Present ? host.Scale : ObsidianStyle.Scale;
        inspectorMotion.BeginFrame(ImGui.GetIO().DeltaTime, systemReducedMotion ||
            (host.Present ? host.ReducedMotion : settings.Design.ReducedMotion));

        ImGui.PushID("HUD.Inspector." + id);
        Inspecting = true;
        try
        {
            draw(id);
            return true;
        }
        finally
        {
            Inspecting = false;
            ImGui.PopID();
        }
    }

    public bool DrawSwitch(string label, ref bool value) => SentinelModernSwitch.Draw(
        $"SentinelHUD.Toggle.{label}", value ? "On" : "Off", ref value, Motion, Scale, width: 100f);

    public void Dispose() => inspectorMotion.Dispose();
}
