using Dalamud.Plugin.Services;
using Dalamud.IoC;
using SentinelHUD.Core;

namespace SentinelHUD;

public sealed partial class Plugin
{
    [PluginService] internal static IPlayerState PlayerState { get; private set; } = null!;

    private void SelectTrackerCharacter()
    {
        if (!configuration.Current.Tracker.Select(ClientState.IsLoggedIn && PlayerState.IsLoaded ? PlayerState.ContentId : 0)) return;
        hudRenderer.ClearGoalCache();
        lastLayout=null;
    }

    private void RegisterGoalTracker()
    {
        try
        {
            var controls=PluginInterface.GetIpcProvider<string,string>("SentinelHUD.GoalTracker.v1");
            controls.RegisterFunc(request=>
            {
                if (!Framework.IsInFrameworkUpdateThread) return "";
                SelectTrackerCharacter();
                return GoalTrackerBook.Command(configuration.Current.Tracker,request,
                    action=>configuration.Update(c=>action(c.Tracker)));
            });
            lifetime.Add(()=>controls.UnregisterFunc());
        }
        catch { PluginLog.Warning("Goal tracker remote controls are unavailable. Local controls remain active."); }
    }
}
