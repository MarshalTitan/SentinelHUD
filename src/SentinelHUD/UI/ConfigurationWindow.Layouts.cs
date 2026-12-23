using System.Numerics;
using Dalamud.Bindings.ImGui;
using SentinelCore.UI;
using SentinelHUD.Core;

namespace SentinelHUD.UI;

public sealed partial class ConfigurationWindow
{
    private string layoutName="",selectedLayout="",layoutFeedback="";
    private bool previewSample;
    private HudLayout? importPreview;
    private int scope;
    private static readonly string[] Scopes=["Current job","Current role","PvE","PvP","Crafting","Gathering",
        "Current job in PvP","Current job in PvE","Current role in PvP","Current role in PvE"];
    private void DrawLayoutLibrary(Configuration config,HudModuleKind kind)
    {
        var m=HudLayout.Module(config,(int)kind);
        var b=config.Layouts;
        DrawToggle("Lock this element in editor",m.FixedPosition,v=>Update(c=>HudLayout.Module(c,(int)kind).FixedPosition=v));
        var group=m.MoveGroup;
        if(ImGui.SliderInt("Move group",ref group,0,8))
            Update(c=>HudLayout.Module(c,(int)kind).MoveGroup=group);
        ImGui.TextWrapped("Group 0 moves alone. Other groups move visible unlocked panels together. Overlap labels flag intersecting bounds.");
        DrawToggle("Show alignment guides",b.Guides,v=>Update(c=>c.Layouts.Guides=v));
        DrawToggle("Snap movement to grid",b.Snap,v=>Update(c=>c.Layouts.Snap=v));
        int grid=b.Grid;
        if(b.Snap && ImGui.SliderInt("Grid pixels",ref grid,2,128))Update(c=>c.Layouts.Grid=grid);
        var grip=b.Grip;
        if(ImGui.SliderFloat("Resize grip",ref grip,8,28,"%.0f px")) Update(c=>c.Layouts.Grip=grip);
        if(DrawActionButton("Larger text and solid bars"))
        {
            Update(c=>{
                c.GlobalScale=Math.Max(c.GlobalScale,1.2f); c.GlobalOpacity=1;
                for(int i=0;i<8;i++)
                {
                    var el=HudLayout.Module(c,i);
                    el.Opacity=1; el.BorderEnabled=true; el.ArcTextScale=Math.Max(1.25f,el.ArcTextScale);
                }
            });
            renderer.RequestRepositionAll();
        }
        ImGui.Checkbox("Preview sample values",ref previewSample);
        if(previewSample || importPreview!=null)
            PreviewLayout(importPreview??HudLayout.Capture(config));
        ImGui.Separator();
        ImGui.TextWrapped("Saved layouts include position, visibility, size, arc style, movement groups and locks. Native window priority and gameplay interactions stay unchanged.");
        ImGui.SetNextItemWidth(-1);
        ImGui.InputTextWithHint("##layoutName","New layout name",ref layoutName,48);
        var name=layoutName.Trim();
        var canSave=name.Length>0&&!name.Contains('#')&&!name.Any(char.IsControl)&&!b.Saved.ContainsKey(name)&&b.Saved.Count<64;
        ImGui.BeginDisabled(!canSave);
        if(DrawActionButton("Save current as new"))
        {
            Update(c=>c.Layouts.Saved[name]=HudLayout.Capture(c).Encode());
            selectedLayout=name;layoutName="";
        }
        ImGui.EndDisabled();
        ImGui.SetNextItemWidth(-1);
        if(ImGui.BeginCombo("##SavedLayouts",b.Saved.ContainsKey(selectedLayout)?selectedLayout:"Choose a saved layout"))
        {
            foreach(var key in b.Saved.Keys.Order())
                if(ImGui.Selectable(key,key==selectedLayout))selectedLayout=key;
            ImGui.EndCombo();
        }
        if(b.Saved.TryGetValue(selectedLayout,out var json))
        {
            var copy=HudLayout.Parse(json);
            if(copy!=null)
            {
                if(DrawActionButton("Load selected"))LoadLayout(copy);
                ImGui.BeginDisabled(!canSave||layoutName.Length==0);
                if(DrawActionButton("Duplicate under new name"))
                {
                    Update(c=>c.Layouts.Saved[name]=json);
                    selectedLayout=name;layoutName="";
                }
                ImGui.EndDisabled();
            }
            if(DrawActionButton("Replace selected with current"))
                Update(c=>c.Layouts.Saved[selectedLayout]=HudLayout.Capture(c).Encode());
            var job=Plugin.ObjectTable.LocalPlayer?.ClassJob.RowId??0;
            ImGui.SetNextItemWidth(-1);
            ImGui.Combo("##layoutScope",ref scope,Scopes,Scopes.Length);
            var role=LayoutBook.Role(job);
            var key=scope switch{0=>"Job "+job,1=>role,6=>"PvP job "+job,7=>"PvE job "+job,
                8=>"PvP "+role,9=>"PvE "+role,_=>Scopes[scope]};
            ImGui.TextWrapped(key+" · "+b.Links.GetValueOrDefault(key,"Unassigned"));
            ImGui.BeginDisabled(job==0 || copy==null);
            if(DrawActionButton("Assign selected"))Update(c=>c.Layouts.Links[key]=selectedLayout);
            ImGui.EndDisabled();
            if(b.Links.ContainsKey(key)&&DrawActionButton("Unassign"))Update(c=>c.Layouts.Links.Remove(key));
            if(DrawActionButton("Delete selected layout"))
            {
                Update(c=>{
                    c.Layouts.Saved.Remove(selectedLayout);
                    foreach(var k in c.Layouts.Links.Where(x=>x.Value==selectedLayout).Select(x=>x.Key).ToArray())
                        c.Layouts.Links.Remove(k);
                });
                selectedLayout="";
            }
        }
        DrawToggle("Switch layouts automatically",b.Automatic,v=>Update(c=>{
            if(v)c.Layouts.Fallback=HudLayout.Capture(c).Encode();
            c.Layouts.Automatic=v;
        }));
        ImGui.TextWrapped("Switching occurs when locked after a login, job or PvP change. Mode-specific job and role take priority, then job, role and mode. Unmatched contexts use the layout captured on activation.");
        if(b.Automatic && DrawActionButton("Use current as fallback"))Update(c=>c.Layouts.Fallback=HudLayout.Capture(c).Encode());
        if(DrawActionButton("Copy current layout")) ImGui.SetClipboardText(HudLayout.Capture(config).Encode());
        if(DrawActionButton("Preview clipboard import"))
        {
            importPreview=HudLayout.Parse(ImGui.GetClipboardText());
            layoutFeedback=importPreview==null?"Unrecognized or unsafe layout.":"Review the sample before applying.";
        }
        if(importPreview is {} draft)
        {
            if(DrawActionButton("Apply imported layout")){LoadLayout(draft);importPreview=null;}
            if(DrawActionButton("Cancel import")){layoutFeedback="";importPreview=null;}
        }
        if(DrawActionButton("Report Issue"))layoutFeedback=PlanningPort.Report(pluginInterface,"SentinelHUD")?
            "Review the local report in Rewind.":"Rewind is unavailable.";
        ImGui.TextWrapped(layoutFeedback);
        ImGui.Separator();
    }

    private void LoadLayout(HudLayout layout)
    {
        Update(c=>layout.Apply(c));
        renderer.RequestRepositionAll();
        layoutFeedback="Layout applied.";
    }

    private static void PreviewLayout(HudLayout sample)
    {
        var width=MathF.Max(100,ImGui.GetContentRegionAvail().X);
        var size=new Vector2(width,width*.5625f);
        var origin=ImGui.GetCursorScreenPos();
        var draw=ImGui.GetWindowDrawList();
        draw.AddRectFilled(origin,origin+size,ImGui.GetColorU32(ImGuiCol.FrameBg),4);
        for(var i=0;i<sample.Elements.Length;i++)
        {
            var el=sample.Elements[i];if(!el.Visible)continue;
            var scale=Math.Clamp(sample.Scale*el.Scale*width/1920,.08f,1.5f);
            var extent=Vector2.Min(size,new Vector2(el.Width,el.Style==HudBarStyle.Arc?el.ArcHeight:el.Height+30)*scale);
            var point=origin+(size-extent)*new Vector2(el.X,el.Y);
            draw.AddRectFilled(point,point+extent,ImGui.GetColorU32(ImGuiCol.Button),3);
            draw.AddRectFilled(point,point+extent*new Vector2(.72f,1),ImGui.GetColorU32(ImGuiCol.PlotHistogram),3);
            if(ImGui.IsMouseHoveringRect(point,point+extent))ImGui.SetTooltip(ModuleNames[i]+" · 72% sample");
        }
        if(sample.Tracker is {Enabled:true} tracker)
        {
            var extent=Vector2.Min(size,new Vector2(240,tracker.Compact?48:96)*tracker.Scale*sample.Scale*width/1920);
            var point=tracker.Position(origin,size,extent);
            draw.AddRectFilled(point,point+extent,ImGui.GetColorU32(ImGuiCol.CheckMark),3);
            if(ImGui.IsMouseHoveringRect(point,point+extent))ImGui.SetTooltip("Sentinel Goals · tracker");
        }
        ImGui.Dummy(size);
        ImGui.TextDisabled("Sample panel bounds · 72% fill · 16:9");
    }
}
