namespace SentinelHUD.Core;

// A configuration capability is not evidence that any bar was drawn.
// These outcomes are transient, including during preview and native menu clipping.
public enum BarState
{
    Pending, HudOff, GameHidden, WaitingLogin, BetweenAreas, Disabled, Combat, Duty, CombatOrDuty,
    MissingActor, NativeOwner, PrismOwner, Idle, NoFields, SeparateOff, ExperienceOff, NoExperience,
    NoResource, MissingGauge, SwitchingJob, InvalidGauge, Preview, Rendered, TextOnly, Clipped,
    Covered, Outside, Measuring, Failed
}

public static class PlayerVisibility
{
    public static BarState Check(bool enabled, bool hidden, bool loggedIn, bool moving, bool locked,
        HudModuleConfiguration module, bool combat, bool duty, bool hasActor)
    {
        if (!enabled) return BarState.HudOff;
        if (hidden) return BarState.GameHidden;
        if (!module.Enabled) return BarState.Disabled;
        if (!locked) return BarState.Pending;
        if (!loggedIn) return BarState.WaitingLogin;
        if (moving) return BarState.BetweenAreas;
        if (!hasActor) return BarState.MissingActor;
        if (HudVisibilityPolicy.ShouldShowModule(module.Visibility, loggedIn, combat, duty)) return BarState.Pending;
        return module.Visibility switch
        {
            ModuleVisibilityCondition.CombatOnly => BarState.Combat,
            ModuleVisibilityCondition.DutyOnly => BarState.Duty,
            _ => BarState.CombatOrDuty
        };
    }

    public static bool Visible(BarState state) =>
        state is BarState.Preview or BarState.Rendered or BarState.Clipped or BarState.TextOnly;

    public static BarState Result(bool began, bool emitted, bool onscreen, bool covered, bool partial, bool preview)
    {
        if (!began) return BarState.Measuring;
        if (!emitted) return BarState.Failed;
        if (!onscreen) return BarState.Outside;
        if (covered) return BarState.Covered;
        if (partial) return BarState.Clipped;
        return preview ? BarState.Preview : BarState.Rendered;
    }

    public static string Describe(BarState state) => state switch
    {
        BarState.HudOff => "Sentinel HUD is disabled in General",
        BarState.GameHidden => "Game UI is hidden",
        BarState.WaitingLogin => "Waiting for login",
        BarState.BetweenAreas => "Changing areas",
        BarState.Disabled => "Module disabled",
        BarState.Combat => "Waiting for combat",
        BarState.Duty => "Waiting for a duty",
        BarState.CombatOrDuty => "Waiting for combat or a duty",
        BarState.MissingActor => "Waiting for the local player",
        BarState.NativeOwner => "Native FFXIV selected",
        BarState.PrismOwner => "Prism selected for the native gauge",
        BarState.Idle => "Waiting for an active cast",
        BarState.NoFields => "All cast fields are off",
        BarState.SeparateOff => "Arc layout needs the separate player cast bar enabled",
        BarState.ExperienceOff => "Show XP bar is off",
        BarState.NoExperience => "No XP target for this level or job",
        BarState.NoResource => "No MP available for this job",
        BarState.MissingGauge => "Waiting for XP data",
        BarState.SwitchingJob => "Waiting for XP data for the current job",
        BarState.InvalidGauge => "Invalid XP reading",
        BarState.Preview => "Editing preview",
        BarState.Rendered => "Drawn",
        BarState.TextOnly => "Text only",
        BarState.Clipped => "Partly covered by a native window",
        BarState.Covered => "Covered by native windows",
        BarState.Outside => "Outside the viewport",
        BarState.Measuring => "Measuring the panel",
        BarState.Failed => "Draw failed or emitted no geometry. Native fallback allowed",
        _ => "Waiting for the next HUD draw"
    };
}

// A successful frame permits at most one native draw skip per matching widget.
// No addon's visibility is ever toggled. Stalls, reloads and job transitions fail open.
public sealed class PlayerGaugeLease
{
    private HudReplacements available;
    private uint job;
    private long time;
    public void Clear() => available = HudReplacements.None;
    public void Publish(HudReplacements drawn, uint currentJob, long now)
    {
        job = currentJob;
        time = now;
        available = drawn & (HudReplacements.Parameters | HudReplacements.Casts | HudReplacements.Experience);
    }
    public bool Take(HudReplacements gauge, uint currentJob, long now)
    {
        if (gauge is not (HudReplacements.Parameters or HudReplacements.Casts or HudReplacements.Experience)
            || (available & gauge) == 0) return false;
        available &= ~gauge;
        return currentJob != 0 && currentJob == job && now - time is >= 0 and <= 125;
    }
}
