using System.Numerics;

namespace SentinelHUD.Core;

/// <summary>Configured capability, independent of frame visibility and the selected owner.</summary>
[Flags]
public enum HudReplacements
{
    None = 0, Parameters = 1, Experience = 2, Casts = 4, Target = 8, Focus = 16,
}

public static class SharedHudPolicy
{
    public static string? Component(HudModuleKind kind) => kind switch
    {
        HudModuleKind.Player => "parameters",
        HudModuleKind.Target => "target",
        HudModuleKind.FocusTarget => "focus",
        HudModuleKind.PlayerCast or HudModuleKind.TargetCast => "casts",
        _ => null,
    };

    public static HudReplacements Configured(HudConfigurationData c)
    {
        if (!c.Enabled) return HudReplacements.None;
        var enabled = HudReplacements.None;
        if (c.Player.Enabled)
        {
            enabled |= HudReplacements.Parameters;
            if (c.Player.ShowExperience) enabled |= HudReplacements.Experience;
        }
        if (c.Target.Enabled) enabled |= HudReplacements.Target;
        if (c.FocusTarget.Enabled) enabled |= HudReplacements.Focus;
        if (Separate(c.PlayerCast) || Separate(c.TargetCast)
            || c.Player.Enabled && CastPresentationPolicy.ShowAttached(c.Player, c.PlayerCast)
               && (c.Player.ShowCastName || c.Player.ShowCastBar || c.Player.ShowCastPercentage || c.Player.ShowCastRemainingTime)
            || c.Target.Enabled && CastPresentationPolicy.ShowAttached(c.Target, c.TargetCast)
               && (c.Target.ShowCastName || c.Target.ShowCastBar || c.Target.ShowCastPercentage)
            || c.FocusTarget.Enabled && (c.FocusTarget.ShowCastName || c.FocusTarget.ShowCastBar || c.FocusTarget.ShowCastPercentage))
            enabled |= HudReplacements.Casts;
        return enabled;

        static bool Separate(CastModuleConfiguration cast) => cast.Enabled &&
            (cast.ShowCastName || cast.ShowCastBar || cast.ShowCastPercentage || cast.ShowCastRemainingTime);
    }

    public static string[] Components(HudReplacements enabled)
    {
        var result = new List<string>(5);
        if ((enabled & HudReplacements.Parameters) != 0) result.Add("parameters");
        if ((enabled & HudReplacements.Experience) != 0) result.Add("experience");
        if ((enabled & HudReplacements.Casts) != 0) result.Add("casts");
        if ((enabled & HudReplacements.Target) != 0) result.Add("target");
        if ((enabled & HudReplacements.Focus) != 0) result.Add("focus");
        return result.ToArray();
    }

    // Remaining stock widgets may also hold CP, GP, target status icons or
    // other information. Move only the displayed rectangle, never saved anchors.
    public static Vector2 AvoidNative(Vector2 position, Vector2 size, Vector2 origin, Vector2 viewport,
        ReadOnlySpan<ScreenRectangle> blockers)
    {
        position = LayoutPolicy.KeepReachable(position, origin, viewport, size);
        if (!LayoutPolicy.IsFinite(size) || size.X <= 0f || size.Y <= 0f ||
            !LayoutPolicy.IsFinite(origin) || !LayoutPolicy.IsFinite(viewport) ||
            size.X > viewport.X || size.Y > viewport.Y) return position;
        if (blockers.IsEmpty || !Overlaps(position, size, blockers)) return position;
        var best = position;
        var distance = float.MaxValue;
        foreach (var r in blockers)
        {
            Consider(new(position.X, r.Top - size.Y - 3f), blockers);
            Consider(new(position.X, r.Bottom + 3f), blockers);
            Consider(new(r.Left - size.X - 3f, position.Y), blockers);
            Consider(new(r.Right + 3f, position.Y), blockers);
        }
        // A stock gauge on each axis can obstruct all four straight moves.
        // Only inspect corners if those cheaper candidates all failed.
        if (distance == float.MaxValue)
        {
            foreach (var x in blockers)
            foreach (var y in blockers)
            {
                Consider(new(x.Left - size.X - 3f, y.Top - size.Y - 3f), blockers);
                Consider(new(x.Right + 3f, y.Top - size.Y - 3f), blockers);
                Consider(new(x.Left - size.X - 3f, y.Bottom + 3f), blockers);
                Consider(new(x.Right + 3f, y.Bottom + 3f), blockers);
            }
        }
        return best;

        void Consider(Vector2 candidate, ReadOnlySpan<ScreenRectangle> obstacles)
        {
            if (!LayoutPolicy.IsFinite(candidate)) return;
            candidate = Vector2.Clamp(candidate, origin, origin + (viewport - size));
            var d = Vector2.DistanceSquared(position, candidate);
            if (d >= distance || Overlaps(candidate, size, obstacles)) return;
            best = candidate;
            distance = d;
        }

        static bool Overlaps(Vector2 p, Vector2 dimensions, ReadOnlySpan<ScreenRectangle> obstacles)
        {
            var bounds = ScreenRectangle.FromPositionSize(p, dimensions);
            foreach (var r in obstacles) if (NativeUiOcclusionMask.Valid(r) && bounds.Intersects(r)) return true;
            return false;
        }
    }
}
