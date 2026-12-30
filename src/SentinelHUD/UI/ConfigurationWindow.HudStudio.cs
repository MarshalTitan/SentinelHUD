using System.Numerics;
using Dalamud.Bindings.ImGui;
using SentinelCore.UI;
using SentinelHUD.Core;

namespace SentinelHUD.UI;

public sealed partial class ConfigurationWindow
{
    private void DrawBarStatus()
    {
        var c = configuration.Current;
        var p = renderer.PanelPosition;
        var size = renderer.PanelSize;
        ImGui.TextWrapped($"HP ({c.Player.BarStyle}) · {PlayerVisibility.Describe(renderer.HealthState)}");
        ImGui.TextWrapped($"MP · {PlayerVisibility.Describe(renderer.ManaState)}");
        ImGui.TextWrapped($"Player cast · {PlayerVisibility.Describe(renderer.CastState)}");
        ImGui.TextWrapped($"XP · {PlayerVisibility.Describe(renderer.ExperienceState)}" +
            (renderer.ExperienceFromPlayer ? " (player state)" : ""));
        if (renderer.PlayerVisible)
            ImGui.TextWrapped($"Last player panel · {p.X:0}, {p.Y:0} · {size.X:0} × {size.Y:0} · opacity {c.GlobalOpacity * c.Player.Opacity:P0}");
        if (renderer.LastFailure.Length > 0)
            ImGui.TextWrapped("Native fallback · " + renderer.LastFailure);
        if (renderer.HealthState is BarState.Clipped or BarState.Covered ||
            renderer.ManaState is BarState.Clipped or BarState.Covered ||
            renderer.ExperienceState is BarState.Clipped or BarState.Covered)
        {
            var panel = ScreenRectangle.FromPositionSize(p,size);
            foreach (var window in renderer.NativeUiOcclusion.Windows)
                if (window.Bounds.Intersects(panel)) ImGui.TextWrapped("Overlapping window · " + window.Name);
        }
    }

    private bool drawingInspector;
    private sealed record SharedDrag(string Component, ulong Character, HudLook Original, HudLook Value, HudLook Effective);
    private SharedDrag? sharedDrag;

    // Do not write a file per colour-picker frame. Commit exactly one edit on
    // release, even if the embedded inspector or the HUD window was closed.
    internal void FinishSharedDrag()
    {
        if (sharedDrag is not { } drag) return;
        if (!HudStudio.Connected || !Plugin.PlayerState.IsLoaded || Plugin.PlayerState.ContentId != drag.Character ||
            HudStudio.Get(drag.Component) != drag.Original)
        {
            sharedDrag = null;
            return;
        }
        if (ImGui.IsMouseDown(ImGuiMouseButton.Left) || ImGui.IsAnyItemActive()) return;
        sharedDrag = null;
        HudStudio.Set(drag.Component, drag.Value);
    }

    private HudLook EffectiveLook(string id) => sharedDrag?.Component == id
        ? sharedDrag.Effective : HudStudio.For(id).Look;

    private void EditShared(string id, Func<HudLook, HudLook> apply)
    {
        var original = HudStudio.Get(id);
        if (ImGui.IsMouseDown(ImGuiMouseButton.Left) || ImGui.IsAnyItemActive())
        {
            if (!HudStudio.Connected || !Plugin.PlayerState.IsLoaded) return;
            sharedDrag = new(id, Plugin.PlayerState.ContentId, original, apply(original), apply(HudStudio.For(id).Look));
        }
        else
        {
            sharedDrag = null;
            HudStudio.Set(id, apply(original));
        }
    }

    // Called synchronously during a Studio draw in HUD, Hub or Prism. Use the
    // same coordinator as /shud. Do not open our window or re-enter the studio.
    internal bool DrawHudInspection(string id)
    {
        if (drawingInspector || !Plugin.Framework.IsInFrameworkUpdateThread
            || id is not ("parameters" or "target" or "focus" or "casts" or "experience"))
            return false;
        var c = configuration.Current;
        drawingInspector = true;
        ImGui.PushID("HUD.Inspector." + id);
        try
        {
            DrawToggle("Enable Sentinel HUD", c.Enabled, value => Update(root => root.Enabled = value));
            DrawMutedText("These are your saved HUD module and layout settings. Rendering mode controls where they take effect.");
            if (DrawActionButton(c.Locked ? "Unlock HUD layout" : "Lock HUD layout"))
            {
                Update(root => root.SetHudLock(!root.Locked));
                renderer.RequestRepositionAll();
            }
            if (id is "parameters" or "experience" or "casts")
            {
                DrawToggle("Respect Native Windows",c.RespectNativeWindows,
                    value => Update(root => root.RespectNativeWindows = value));
                ImGui.TextUnformatted("Global opacity");
                DrawGlobalOpacityControl();
                ImGui.TextUnformatted("Global scale");
                DrawGlobalScaleControl();
                DrawBarStatus();
            }
            switch (id)
            {
                case "parameters":
                    DrawPlayer();
                    DrawStudioPosition(HudModuleKind.Player);
                    break;
                case "target":
                    DrawTarget();
                    DrawStudioPosition(HudModuleKind.Target);
                    break;
                case "focus":
                    DrawFocusTarget();
                    DrawStudioPosition(HudModuleKind.FocusTarget);
                    break;
                case "casts":
                    DrawMutedText("Separate bars have independent positions. An enabled separate bar replaces the inline cast for that actor. Configure attached bars under Player, Target or Focus.");
                    DrawSeparateCastSettings(HudModuleKind.PlayerCast, c.PlayerCast);
                    DrawStudioPosition(HudModuleKind.PlayerCast);
                    DrawSeparateCastSettings(HudModuleKind.TargetCast, c.TargetCast);
                    DrawStudioPosition(HudModuleKind.TargetCast);
                    break;
                case "experience":
                    DrawToggle("Enable player module", c.Player.Enabled, value => Update(root => root.Player.Enabled = value));
                    DrawToggle("Show XP bar", c.Player.ShowExperience, value => Update(root => root.Player.ShowExperience = value));
                    DrawMutedText("XP follows the player module's position, size and visibility. The game must report a valid experience total.");
                    DrawModuleSizeLayout(HudModuleKind.Player, c.Player);
                    DrawStudioPosition(HudModuleKind.Player);
                    break;
            }
            if (id != "casts" && ImGui.CollapsingHeader("HUD resource colours and Prism links"))
                DrawHudColours();
            return true;
        }
        finally
        {
            ImGui.PopID();
            drawingInspector = false;
        }
    }

    private void DrawStudioPosition(HudModuleKind kind)
    {
        ImGui.PushID("Position." + kind);
        try
        {
            if (!ImGui.CollapsingHeader($"{kind} position")) return;
            var module = GetModule(configuration.Current, kind);
            DrawToggle("Lock this position", module.FixedPosition,
                value => Update(c => GetModule(c, kind).FixedPosition = value));
            var x = module.Layout.AnchorX;
            var y = module.Layout.AnchorY;
            if (DrawSliderSetting("AnchorX", "Horizontal", null, ref x, 0, 1, "%.0f%%")
                | DrawSliderSetting("AnchorY", "Vertical", null, ref y, 0, 1, "%.0f%%"))
            {
                Update(c =>
                {
                    var layout = GetModule(c, kind).Layout;
                    layout.AnchorX = Math.Clamp(x, 0, 1);
                    layout.AnchorY = Math.Clamp(y, 0, 1);
                });
                renderer.RequestReposition(kind);
            }
            if (DrawActionButton("Reset module position")) renderer.ResetModuleLayout(kind);
            if (ImGui.CollapsingHeader("HUD layout library"))
                DrawLayoutLibrary(configuration.Current, kind);
        }
        finally { ImGui.PopID(); }
    }

    private void DrawResourceColour(string id, string label, SerializableColour colour, Action<Vector4> setter)
    {
        if (EffectiveLook(id).Foreground is not { } packed)
        {
            DrawColour(label, colour, setter);
            return;
        }
        var rgb = new Vector3(packed & 255, (packed >> 8) & 255, (packed >> 16) & 255) / 255f;
        if (DrawColourSetting("Shared." + label, label + " (shared)", "Overrides the saved resource colour.", ref rgb))
            EditShared(id, current => current with
            {
                Foreground = ImGui.ColorConvertFloat4ToU32(new Vector4(rgb, (packed >> 24) / 255f)),
            });
    }
}
