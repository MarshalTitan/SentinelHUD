using SentinelHUD.Core;

internal static class PlayerVisibilityTests
{
    public static void Run()
    {
        static void Check(bool ok)
        {
            if (!ok) throw new InvalidOperationException("Player visibility or native fallback mismatch");
        }
        var player = new HudConfigurationData().Player;
        BarState Gate(bool enabled=true, bool hidden=false, bool logged=true, bool moving=false,
            bool locked=true, bool combat=false, bool duty=false, bool actor=true) =>
            PlayerVisibility.Check(enabled,hidden,logged,moving,locked,player,combat,duty,actor);
        Check(Gate() == BarState.Pending && Gate(combat:true) == BarState.Pending);
        Check(Gate(enabled:false) == BarState.HudOff && Gate(hidden:true) == BarState.GameHidden);
        Check(Gate(logged:false) == BarState.WaitingLogin && Gate(moving:true) == BarState.BetweenAreas);
        Check(Gate(actor:false) == BarState.MissingActor && Gate(locked:false,actor:false) == BarState.Pending);
        foreach (var mode in Enum.GetValues<ModuleVisibilityCondition>())
        foreach (var combat in new[]{false,true})
        foreach (var duty in new[]{false,true})
        {
            player.Visibility = mode;
            Check((Gate(combat:combat,duty:duty) == BarState.Pending) ==
                HudVisibilityPolicy.ShouldShowModule(mode,true,combat,duty));
            Check(Gate(locked:false) == BarState.Pending);
        }
        player.Enabled = false;
        Check(Gate() == BarState.Disabled && Gate(locked:false) == BarState.Disabled);
        var lease = new PlayerGaugeLease();
        var all = HudReplacements.Parameters | HudReplacements.Experience | HudReplacements.Casts;
        foreach (var part in new[]{HudReplacements.Parameters,HudReplacements.Casts,HudReplacements.Experience})
        {
            Check(!lease.Take(part,31,0));
            lease.Publish(all,31,100);
            Check(lease.Take(part,31,120) && !lease.Take(part,31,121));
            lease.Publish(part,31,200);
            Check(!lease.Take(part,32,210) && !lease.Take(part,31,211));
            lease.Publish(all,31,300);
            Check(!lease.Take(part,31,426));
            lease.Publish(all,31,500);
            lease.Clear();
            Check(!lease.Take(part,31,501));
        }
        lease.Publish(all,31,600);
        Check(!lease.Take(HudReplacements.Target,31,601));
        Check(lease.Take(HudReplacements.Casts,31,602));
        Check(lease.Take(HudReplacements.Parameters,31,602));
        Check(lease.Take(HudReplacements.Experience,31,602));
        foreach (var state in Enum.GetValues<BarState>())
            Check(!string.IsNullOrWhiteSpace(PlayerVisibility.Describe(state)));
        Check(PlayerVisibility.Result(true,true,true,false,true,false)==BarState.Clipped);
        Check(PlayerVisibility.Result(true,true,true,true,true,false)==BarState.Covered);
        Check(PlayerVisibility.Result(true,true,false,false,false,false)==BarState.Outside);
        Check(PlayerVisibility.Result(true,false,true,false,false,false)==BarState.Failed);
        Check(PlayerVisibility.Result(false,true,true,false,false,false)==BarState.Measuring);
        Check(PlayerVisibility.Result(true,true,true,false,false,true)==BarState.Preview);
    }
}
