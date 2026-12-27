using System.Numerics;
using SentinelHUD.Core;

internal static class SharedHudTests
{
    public static void Capabilities()
    {
        var c = new HudConfigurationData();
        Check("parameters", "casts", "target", "focus");
        c.Player.ShowExperience = true;
        c.Player.Visibility = ModuleVisibilityCondition.CombatOnly;
        c.Locked = false;
        Check("parameters", "experience", "casts", "target", "focus");
        c.Player.BarStyle = c.Target.BarStyle = HudBarStyle.Arc;
        c.FocusTarget.Enabled = false;
        Check("parameters", "experience", "target");
        c.PlayerCast.Enabled = true;
        Check("parameters", "experience", "casts", "target");
        c.Player.Enabled = c.Target.Enabled = false;
        Check("casts");
        c.PlayerCast.ShowCastName = c.PlayerCast.ShowCastBar = c.PlayerCast.ShowCastPercentage =
            c.PlayerCast.ShowCastRemainingTime = false;
        Check();
        c.Enabled = false;
        c.Player.Enabled = true;
        Check();
        c.Enabled = true;
        Check("parameters", "experience");
        if (SharedHudPolicy.Component(HudModuleKind.TargetCast) != "casts" ||
            SharedHudPolicy.Component(HudModuleKind.PlayerCast) != "casts" ||
            SharedHudPolicy.Component(HudModuleKind.TargetOfTarget) != null ||
            SharedHudPolicy.Component(HudModuleKind.CurrencyTracker) != null)
            throw new InvalidOperationException("Unrelated modules inherited a shared owner.");

        void Check(params string[] expected)
        {
            var actual = SharedHudPolicy.Components(SharedHudPolicy.Configured(c));
            if (!actual.SequenceEqual(expected))
                throw new InvalidOperationException($"Expected {string.Join(",", expected)}, got {string.Join(",", actual)}.");
        }
    }

    public static void NativePlacement()
    {
        var saved = new Vector2(110, 80);
        var size = new Vector2(100, 40);
        var origin = new Vector2(50, 40);
        var viewport = new Vector2(530, 320);
        ScreenRectangle[] gauges = [new(80, 70, 300, 130), new(100, 130, 230, 200)];
        var position = SharedHudPolicy.AvoidNative(saved, size, origin, viewport, gauges);
        if (gauges.Any(g => g.Intersects(ScreenRectangle.FromPositionSize(position, size))) ||
            position.X < origin.X || position.Y < origin.Y || position.X + size.X > origin.X + viewport.X ||
            position.Y + size.Y > origin.Y + viewport.Y)
            throw new InvalidOperationException("HUD overlapped visible gauges or moved outside the viewport.");
        if (SharedHudPolicy.AvoidNative(position, size, origin, viewport, gauges) != position ||
            SharedHudPolicy.AvoidNative(saved, size, origin, viewport, []) != saved ||
            SharedHudPolicy.AvoidNative(saved, size, origin, viewport, [new(50, 40, 580, 360)]) != saved)
            throw new InvalidOperationException("Unavailable or impractical native bounds changed a saved position.");
    }
}
