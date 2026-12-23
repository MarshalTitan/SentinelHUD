using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dalamud.Bindings.ImGui;
using SentinelCore.UI;
using SentinelHUD.Core;

namespace SentinelHUD.UI;

// Draw on HUD's clipped background layer. Only an unlocked tracker allocates
// input regions, and only for portions outside the native menu occlusion mask.
internal sealed class GoalReadout(Func<string?> read)
{
    internal sealed record Pin(string Title,int? Current,int? Target,int? Today,bool Complete);
    internal sealed record Line(string Head,string Detail,float? Fraction);
    private static readonly JsonSerializerOptions Format = new()
    {
        AllowDuplicateProperties=false, MaxDepth=3, RespectRequiredConstructorParameters=true,
        UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow
    };
    private static readonly Pin[] SamplePins =
    [
        new("Preview · Exploration",4,10,2,false),
        new("Preview · Collectibles",3,5,0,false)
    ];

    private string cached = "";
    private long nextRead;
    private Pin[] rows = [];
    private Line[] lines = [];
    private (bool,bool,bool,bool,bool,bool,int)? lastOptions;
    private readonly NativeUiInputPartition partition = new();
    private Vector2? dragOffset;
    internal Vector2 Minimum { get; private set; }
    internal Vector2 Size { get; private set; }

    internal void Clear()
    {
        cached="";
        rows=[];
        lines=[];
        lastOptions=null;
        nextRead=0;
        dragOffset=null;
    }

    internal static Pin[] Decode(string? json)
    {
        if (json is not {Length:>1 and <=8192} || json[0]!='[') return [];
        try
        {
            var pins=JsonSerializer.Deserialize<Pin[]>(json,Format);
            if (pins is not { Length: >0 and <=10 }) return [];
            foreach (var p in pins)
                if (p==null || string.IsNullOrWhiteSpace(p.Title) || p.Title.Length>80 ||
                    p.Title.Any(char.IsControl) || p.Current.HasValue!=p.Target.HasValue ||
                    p.Current is <0 or >999_999_999 || p.Target is <1 or >999_999_999 ||
                    p.Today is <-999_999_999 or >999_999_999 || (p.Today.HasValue && !p.Current.HasValue))
                    return [];
            return pins;
        }
        catch (JsonException) { return []; }
    }

    internal string Sample(bool enabled, long now)
    {
        if (!enabled)
        {
            Clear();
            return "";
        }
        if (now<nextRead) return cached;
        nextRead=now+1000;
        string? incoming;
        try { incoming=read(); } catch { incoming=null; }
        if (incoming==cached) return cached;
        lastOptions=null;
        rows=Decode(incoming);
        // Older providers offer only two text lines. Never interpret invalid JSON as labels.
        cached = rows.Length>0 || (incoming is {Length:>0 and <=160} && incoming[0]!='[' && incoming[0]!='{' &&
            incoming.Count(ch=>ch=='\n')<=1 && !incoming.Any(ch=>char.IsControl(ch) && ch!='\n'))
            ? incoming! : "";
        return cached;
    }

    internal static Line Describe(Pin p,GoalTrackerOptions o)
    {
        string title=o.Names?p.Title:"";
        string score=o.Progress ? p.Complete ? "Complete" : p.Current.HasValue
            ? $"{p.Current:N0} / {p.Target:N0}" : "Waiting" : "";
        string daily=o.Daily && p.Current.HasValue
            ? p.Today.HasValue ? $"Today {p.Today.Value:+#,##0;-#,##0;+0}" : "Saved" : "";
        string detail=score.Length>0 && daily.Length>0 ? score+" · "+daily : score+daily;
        float? fraction=o.Bars ? p.Complete ? 1f : p.Target.HasValue
            ? Math.Clamp((float)p.Current!.Value/p.Target.Value,0,1) : null : null;
        if (title.Length==0 && detail.Length==0 && !fraction.HasValue) detail="—";
        return new(title,detail,fraction);
    }

    private void Rebuild(GoalTrackerOptions options,bool demo)
    {
        var key=(options.Names,options.Progress,options.Daily,options.Bars,options.Compact,demo,options.Maximum);
        if (key==lastOptions) return;
        lastOptions=key;
        lines = demo || rows.Length>0
            ? (demo?SamplePins:rows).Take(options.Maximum).Select(p=>Describe(p,options)).ToArray()
            : cached.Split('\n').Take(options.Maximum).Select(s=>new Line(s,"",null)).ToArray();
    }

    internal void Draw(Configuration settings,bool visible,bool obsidian,NativeUiOcclusionMask? mask=null,Action<Vector2>? move=null)
    {
        var options=settings.Tracker.Current();
        bool preview=settings.Tracker.Previewing();
        if (!visible || (!options.Enabled && !preview)) { Clear(); return; }
        var text=options.Enabled && !settings.Tracker.SampleOnly() ? Sample(true,Environment.TickCount64) : "";
        bool demo=text.Length==0 || !options.Enabled;
        if (demo && !preview) { dragOffset=null; return; }
        Rebuild(options,demo);

        var view=ImGui.GetMainViewport();
        var origin=view.WorkPos;
        var area=view.WorkSize;
        if (area.X<1 || area.Y<1) { origin=view.Pos; area=ImGui.GetIO().DisplaySize; }
        if (area.X<25 || area.Y<16) { dragOffset=null; return; }
        float scale=Math.Clamp(settings.GlobalScale,.65f,1.75f)*options.Scale;
        float font=ImGui.GetFontSize()*scale*options.TextSize;
        float unit=scale*Math.Clamp(ImGui.GetIO().FontGlobalScale,.5f,3);
        float pad=8*unit;
        float gap=(options.Compact?4:9)*unit;
        float bar=options.Bars?7*unit:0;
        bool stacked=!options.Compact && options.Names && (options.Progress||options.Daily);
        float height=(stacked?2.2f:1.1f)*font+bar;
        float rowH=height+gap;
        float Width(string s)=>s.Length==0?0:ImGui.CalcTextSize(s).X*font/ImGui.GetFontSize();
        float width=130*unit;
        foreach (var line in lines)
            width=Math.Max(width,(stacked?Math.Max(Width(line.Head),Width(line.Detail)):
                Width(line.Head)+Width(line.Detail)+(line.Detail.Length>0?pad:0))+2*pad);
        // Scale the whole tracker down if necessary. Long titles clip before the counters.
        width=Math.Min(width,Math.Max(400*unit,26*font));
        Size=new(width,2*pad+rowH*lines.Length-gap);
        float fit=Math.Min(1,Math.Min(area.X/Size.X,area.Y/Size.Y));
        Size*=fit; pad*=fit; unit*=fit; font*=fit; rowH*=fit; height*=fit;
        Minimum=options.Position(origin,area,Size);
        var max=Minimum+Size;
        var draw=ImGui.GetBackgroundDrawList();
        float alpha=Math.Clamp(settings.GlobalOpacity,.2f,1);
        uint Color(uint rgb,float opacity=1)=>Obsidian.Paint(rgb,opacity*alpha);
        uint accent=obsidian || Appearance.Styled ? Obsidian.Mint : Obsidian.Gold;
        if (options.Background && options.Opacity>0)
            draw.AddRectFilled(Minimum,max,Color(Obsidian.Panel,options.Opacity),7*unit);
        if (options.Border || !options.Locked)
            draw.AddRect(Minimum,max,Color(accent,options.Locked?.74f:1),7*unit);
        float left=Minimum.X+pad,right=max.X-pad;
        void Write(string s,float x,float y,float limit,uint ink)
        {
            if (s.Length==0 || limit<=x) return;
            draw.PushClipRect(new(x,Minimum.Y),new(limit,max.Y),true);
            if (!options.Background || options.Opacity<.65f)
                draw.AddText(ImGui.GetFont(),font,new(x+unit,y+unit),Color(0,.9f),s);
            draw.AddText(ImGui.GetFont(),font,new(x,y),Color(ink),s);
            draw.PopClipRect();
        }
        for(int i=0;i<lines.Length;i++)
        {
            var line=lines[i];
            float y=Minimum.Y+pad+rowH*i;
            float detailX=stacked || line.Head.Length==0?left:Math.Max(left,right-Width(line.Detail));
            Write(line.Head,left,y,stacked || line.Detail.Length==0?right:detailX-pad,Obsidian.Ink);
            Write(line.Detail,detailX,y+(stacked?font*1.1f:0),right,Obsidian.Silver);
            if (line.Fraction is {} fraction)
            {
                float bottom=y+height;
                draw.AddRectFilled(new(left,bottom-4*unit),new(right,bottom),Color(Obsidian.Rule),2*unit);
                if(fraction>0) draw.AddRectFilled(new(left,bottom-4*unit),new(left+(right-left)*fraction,bottom),Color(accent),2*unit);
            }
        }
        if (options.Locked || move==null) { dragOffset=null; return; }
        Edit(settings,origin,area,mask,move);
    }

    private void Edit(Configuration settings,Vector2 origin,Vector2 area,NativeUiOcclusionMask? mask,Action<Vector2> move)
    {
        var mouse=ImGui.GetMousePos();
        bool blocked=mask?.Contains(mouse)==true;
        if(blocked || !ImGui.IsMouseDown(ImGuiMouseButton.Left)) dragOffset=null;
        var pieces=partition.Split(Minimum,Minimum+Size,mask);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding,Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize,0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize,Vector2.One);
        try
        {
            for(int part=0;part<pieces.Count;part++)
            {
                var r=pieces[part];
                ImGui.SetNextWindowPos(new(r.Left,r.Top),ImGuiCond.Always);
                ImGui.SetNextWindowSize(new(r.Width,r.Height),ImGuiCond.Always);
                var flags=ImGuiWindowFlags.NoDecoration|ImGuiWindowFlags.NoMove|ImGuiWindowFlags.NoSavedSettings|
                    ImGuiWindowFlags.NoDocking|ImGuiWindowFlags.NoNav|ImGuiWindowFlags.NoFocusOnAppearing|
                    ImGuiWindowFlags.NoBringToFrontOnFocus|ImGuiWindowFlags.NoBackground|ImGuiWindowFlags.NoScrollWithMouse;
                if (blocked) flags|=ImGuiWindowFlags.NoInputs;
                var began=ImGui.Begin(partition.Name("##SentinelHUD-GoalEditor",part),flags);
                try
                {
                    if (!began || blocked) continue;
                    ImGui.InvisibleButton("##DragTracker",new(r.Width,r.Height));
                    if (ImGui.IsItemHovered()) ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
                    if (ImGui.IsItemActivated()) dragOffset=mouse-Minimum;
                }
                finally { ImGui.End(); }
            }
        }
        finally { ImGui.PopStyleVar(3); }
        if (dragOffset is not {} offset || !ImGui.IsMouseDragging(ImGuiMouseButton.Left,1)) return;
        var options=settings.Tracker.Current();
        var anchor=options.Anchor(mouse-offset,origin,area,Size,settings.Layouts);
        if (MathF.Abs(options.X-anchor.X)>.00001f || MathF.Abs(options.Y-anchor.Y)>.00001f) move(anchor);
    }
}
