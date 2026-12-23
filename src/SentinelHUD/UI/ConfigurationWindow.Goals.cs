using Dalamud.Bindings.ImGui;
using SentinelCore.UI;
using SentinelHUD.Core;

namespace SentinelHUD.UI;

public sealed partial class ConfigurationWindow
{
    private void DrawGoalTracker()
    {
        var c=configuration.Current;
        var book=c.Tracker;
        var t=book.Current();
        void Change(Action<GoalTrackerOptions> set) => Update(x=>set(x.Tracker.Current()));
        void Control(string cmd) => GoalTrackerBook.Command(book,cmd,action=>Update(x=>action(x.Tracker)));
        void ToggleOption(string name,bool value,Action<GoalTrackerOptions,bool> set)
        {
            if (ObsidianStyle.Checkbox(name,ref value)) Change(o=>set(o,value));
        }
        void Slider(string name,float value,float min,float max,Action<GoalTrackerOptions,float> set)
        {
            ImGui.SetNextItemWidth(Math.Max(60,ImGui.GetContentRegionAvail().X*.5f));
            if(ImGui.SliderFloat(name,ref value,min,max,"%.2f",ImGuiSliderFlags.AlwaysClamp))
                Change(o=>set(o,value));
        }

        ImGui.PushID("Goals.Tracker");
        try
        {
            ToggleOption("Show achievement tracker",t.Enabled,(o,v)=>{ o.Enabled=v; book.Preview(false); });
            ImGui.TextWrapped("In Goals → Tracking, enable Share pins with Sentinel HUD. The larger Pinned goals window stays independent.");
            if(!c.Enabled) ImGui.TextWrapped("Enable Sentinel HUD to see the tracker and its preview.");
            ImGui.BeginDisabled(!book.Available());
            bool perCharacter=book.PerCharacter;
            if (ObsidianStyle.Checkbox("Separate settings per character",ref perCharacter))
            {
                Update(x=>x.Tracker.PerCharacter=perCharacter);
                book.Preview(false);
                renderer.ClearGoalCache();
                t=book.Current();
            }
            ImGui.EndDisabled();
            bool locked=t.Locked;
            if (ObsidianStyle.Checkbox("Lock position",ref locked)) Control(locked?"lock":"unlock");
            if (DrawActionButton(t.Locked?"Edit position":"Finish editing")) Control(t.Locked?"edit":"lock");
            if (DrawActionButton("Reset position")) Control("reset");
            if (DrawActionButton(book.Previewing()?"Stop preview":"Preview tracker"))
                Control(book.Previewing()?"stoppreview":"preview");
            if (!t.Locked) ImGui.TextWrapped("Drag anywhere on the tracker. Lock it when finished to let clicks pass through.");
            Slider("Horizontal anchor",t.X,0,1,(o,v)=>o.X=v);
            Slider("Vertical anchor",t.Y,0,1,(o,v)=>o.Y=v);
            Slider("Tracker scale",t.Scale,.5f,2,(o,v)=>o.Scale=v);
            Slider("Text size",t.TextSize,.7f,1.8f,(o,v)=>o.TextSize=v);
            int rows=t.Maximum;
            ImGui.SetNextItemWidth(Math.Max(60,ImGui.GetContentRegionAvail().X*.5f));
            if (ImGui.SliderInt("Maximum goals",ref rows,1,10,"%d",ImGuiSliderFlags.AlwaysClamp))
                Change(o=>o.Maximum=rows);
            int format=t.Compact?0:1;
            ImGui.SetNextItemWidth(Math.Max(60,ImGui.GetContentRegionAvail().X*.5f));
            if (ImGui.Combo("Display",ref format,GoalFormats,GoalFormats.Length)) Change(o=>o.Compact=format==0);
            ToggleOption("Show background",t.Background,(o,v)=>o.Background=v);
            Slider("Background opacity",t.Opacity,0,1,(o,v)=>o.Opacity=v);
            ToggleOption("Show border",t.Border,(o,v)=>o.Border=v);
            ToggleOption("Show achievement names",t.Names,(o,v)=>o.Names=v);
            ToggleOption("Show progress",t.Progress,(o,v)=>o.Progress=v);
            ToggleOption("Show daily progress",t.Daily,(o,v)=>o.Daily=v);
            ToggleOption("Show progress bars",t.Bars,(o,v)=>o.Bars=v);
        }
        finally { ImGui.PopID(); }
    }

    private static readonly string[] GoalFormats=["Compact","Expanded"];
}
