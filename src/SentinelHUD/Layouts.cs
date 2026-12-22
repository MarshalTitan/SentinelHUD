using SentinelCore.UI;
using SentinelHUD.Core;

namespace SentinelHUD;

public sealed partial class Plugin
{
    private (uint Job,bool Pvp)? lastLayout;

    private bool RestoreLayout(string data,bool apply)
    {
        if(!Framework.IsInFrameworkUpdateThread || HudLayout.Parse(data) is not {} layout)return false;
        if(!apply)return true;
        if(!configuration.Current.Locked)return false;
        configuration.Update(c=>layout.Apply(c));
        hudRenderer.RequestRepositionAll();
        return true;
    }

    private void RegisterLayouts()
    {
        string Capture() => Framework.IsInFrameworkUpdateThread ? HudLayout.Capture(configuration.Current).Encode() : "";
        bool RestorePreferences(string data,bool apply)
        {
            if(!Framework.IsInFrameworkUpdateThread || !configuration.Current.Locked ||
                !LayoutPreferences.Restore(configuration.Current,data,false))return false;
            if(apply)
            {
                configuration.Update(c=>LayoutPreferences.Restore(c,data,true));
                hudRenderer.RequestRepositionAll();
            }
            return true;
        }
        lifetime.Add(new PlanningPort(PluginInterface,"SentinelHUD",()=>[],
            snapshot:()=>LayoutPreferences.Export(configuration.Current),restore:RestorePreferences));
        try
        {
            var load=PluginInterface.GetIpcProvider<string,bool>("Sentinel.SentinelHUD.LayoutRestore.v1");
            load.RegisterFunc(data=>RestoreLayout(data,true));
            lifetime.Add(()=>load.UnregisterFunc());
            var capture=PluginInterface.GetIpcProvider<string>("Sentinel.SentinelHUD.LayoutCapture.v1");
            capture.RegisterFunc(Capture);
            lifetime.Add(()=>capture.UnregisterFunc());
        }
        catch {PluginLog.Warning("HUD layout integration is unavailable.");}
    }

    private void CheckLayout()
    {
        var config=configuration.Current;
        if(!config.Layouts.Automatic || !ClientState.IsLoggedIn){lastLayout=null;return;}
        if(!config.Locked || ObjectTable.LocalPlayer is not {} player)return;
        var id=player.ClassJob.RowId;
        if(id==0)return;
        var pvp=ClientState.IsPvPExcludingDen;
        if(lastLayout==(id,pvp))return;
        lastLayout=(id,pvp);
        if(config.Layouts.Resolve(id,pvp) is {} json&&!RestoreLayout(json,true))
            PluginLog.Warning("Skipped invalid HUD layout.");
    }
}
