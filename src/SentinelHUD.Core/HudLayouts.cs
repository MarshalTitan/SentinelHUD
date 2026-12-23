using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SentinelHUD.Core;

// Explicit appearance-only format. Never deserialize a plugin configuration from a clipboard.
public sealed record Placement(float X, float Y, float Width, float Height, float Scale,
    float Opacity, HudBarStyle Style, ArcOrientation Orientation, float ArcHeight, float TextScale,
    bool Visible, bool Fixed, int Group, bool Border)
{
    public static Placement Read(HudModuleConfiguration m) => new(
        m.Layout.AnchorX, m.Layout.AnchorY, m.Width, m.BarHeight, m.Scale,
        m.Opacity, m.BarStyle, m.ArcOrientation, m.ArcHeight, m.ArcTextScale,
        m.Enabled, m.FixedPosition, m.MoveGroup, m.BorderEnabled);

    public bool Valid(int i) => X is >= 0 and <= 1 && Y is >= 0 and <= 1 &&
        Width >= (i == (int)HudModuleKind.CurrencyTracker ? 64 : 180) && Width <= 640 &&
        Height is >= 8 and <= 34 && Scale is >= .6f and <= 1.8f && Opacity is >= .15f and <= 1 &&
        Enum.IsDefined(Style) && Enum.IsDefined(Orientation) && ArcHeight is >= 100 and <= 600 &&
        TextScale is >= .5f and <= 2 && Group is >= 0 and <= 8;

    public void Apply(HudModuleConfiguration m)
    {
        m.Layout.AnchorX=X; m.Layout.AnchorY=Y; m.Width=Width; m.BarHeight=Height;
        m.Scale=Scale; m.Opacity=Opacity; m.BarStyle=Style; m.ArcOrientation=Orientation;
        m.ArcHeight=ArcHeight; m.ArcTextScale=TextScale; m.Enabled=Visible;
        m.FixedPosition=Fixed; m.MoveGroup=Group; m.BorderEnabled=Border;
    }
}

public sealed record HudLayout(int Schema, float Scale, float Opacity, Placement[] Elements)
{
    // Unset on legacy snapshots. Loading one preserves the user's current tracker.
    public GoalTrackerOptions? Tracker { get; init; }
    private static readonly JsonSerializerOptions Format = new()
    {
        MaxDepth=6, AllowDuplicateProperties=false, UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters=true
    };
    public static HudModuleConfiguration Module(HudConfigurationData c, int i) => i switch
    {
        0=>c.Player, 1=>c.Target, 2=>c.FocusTarget, 3=>c.TargetOfTarget, 4=>c.TargetingMeCounter,
        5=>c.PlayerCast, 6=>c.TargetCast, 7=>c.CurrencyTracker, _=>throw new ArgumentOutOfRangeException(nameof(i))
    };
    public static HudLayout Capture(HudConfigurationData data) =>
        new(1,data.GlobalScale,data.GlobalOpacity,Enumerable.Range(0,8).Select(i=>Placement.Read(Module(data,i))).ToArray())
            { Tracker=data.Tracker.Current() with { } };
    public string Encode() => JsonSerializer.Serialize(this,Format);
    public bool Valid()
    {
        if(Tracker?.Valid()==false || Schema!=1 || Scale is not (>= .65f and <= 1.75f) || Opacity is not (>= .2f and <= 1)
            || Elements is not {Length:8})return false;
        for(int i=0;i<8;i++)if(Elements[i]?.Valid(i)!=true)return false;
        return true;
    }
    public static HudLayout? Parse(string? json)
    {
        if(json is not {Length:>16 and <=32768})return null;
        try
        {
            var copy=JsonSerializer.Deserialize<HudLayout>(json,Format);
            return copy?.Valid()==true?copy:null;
        }
        catch(JsonException){return null;}
    }
    public bool Apply(HudConfigurationData data)
    {
        if(!Valid())return false;
        data.GlobalScale=Scale; data.GlobalOpacity=Opacity;
        if (Tracker != null) data.Tracker.Use(Tracker);
        for(int i=0;i<8;i++)Elements[i].Apply(Module(data,i));
        return true;
    }
}

public sealed class LayoutBook
{
    public Dictionary<string,string> Saved {get;set;} = [];
    public Dictionary<string,string> Links {get;set;} = [];
    public bool Automatic {get;set;}
    public bool Snap {get;set;}
    public bool Guides {get;set;} = true;
    public int Grid {get;set;} = 12;
    public float Grip {get;set;} = 12;
    public string? Fallback {get;set;}
    public void Normalize()
    {
        Saved??=[]; Links??=[];
        Grid=Math.Clamp(Grid,2,128);
        Grip=float.IsFinite(Grip)?Math.Clamp(Grip,8,28):12;
    }
    public static string Role(uint job) => job switch
    {
        1 or 3 or 19 or 21 or 32 or 37=>"Tank",
        6 or 24 or 28 or 33 or 40=>"Healer",
        2 or 4 or 20 or 22 or 29 or 30 or 34 or 39 or 41=>"Melee",
        5 or 23 or 31 or 38=>"Physical ranged",
        7 or 25 or 26 or 27 or 35 or 36 or 42=>"Caster",
        >=8 and <=15=>"Crafting", >=16 and <=18=>"Gathering", _=>"Other"
    };
    public string? Resolve(uint job,bool pvp)
    {
        if(!Automatic || job==0)return null;
        var mode=pvp?"PvP":"PvE";
        foreach(var key in new[]{mode+" job "+job, mode+" "+Role(job), "Job "+job,Role(job),mode})
            if(Links.TryGetValue(key,out var name)&&Saved.TryGetValue(name,out var json))return json;
        return Fallback;
    }
    public static Vector2 SnapToGrid(Vector2 point,Vector2 origin,int size)
    {
        size=Math.Clamp(size,2,128);
        var p=(point-origin)/size;
        return origin+new Vector2(MathF.Round(p.X),MathF.Round(p.Y))*size;
    }
    public static bool Collision(Vector2 a,Vector2 b,Vector2 c,Vector2 d) =>
        a.X<d.X && a.Y<d.Y && b.X>c.X && b.Y>c.Y;
    public static Vector2 ClampGroupDelta(Vector2 delta, Vector2 min, Vector2 max, Vector2 origin, Vector2 size)
    {
        // Leave existing partially off-screen geometry movable towards the viewport.
        return Vector2.Clamp(delta,Vector2.Min(origin-min,Vector2.Zero),Vector2.Max(origin+size-max,Vector2.Zero));
    }
}

// Flat numeric preferences for portable Core restore points. Omit saved layout
// names, switching rules, actor interaction, camera, currency IDs and game state.
public static class LayoutPreferences
{
    public static string Export(HudConfigurationData c)
    {
        Dictionary<string,float> map=new()
        {
            ["Schema"]=1,["Scale"]=c.GlobalScale,["Opacity"]=c.GlobalOpacity,
            ["Grid"]=c.Layouts.Grid,["Grip"]=c.Layouts.Grip,["Snap"]=c.Layouts.Snap?1:0,
            ["Guides"]=c.Layouts.Guides?1:0
        };
        for(int i=0;i<8;i++)
        {
            var p=Placement.Read(HudLayout.Module(c,i));
            map["X"+i]=p.X;map["Y"+i]=p.Y;map["Width"+i]=p.Width;map["Bar"+i]=p.Height;
            map["Scale"+i]=p.Scale;map["Opacity"+i]=p.Opacity;map["Arc"+i]=p.ArcHeight;
            map["Text"+i]=p.TextScale;map["Group"+i]=p.Group;
            map["Style"+i]=(int)p.Style+2*(int)p.Orientation;
            map["Flags"+i]=(p.Visible?1:0)+(p.Fixed?2:0)+(p.Border?4:0);
        }
        var t=c.Tracker.Current();
        map["GoalsX"]=t.X; map["GoalsY"]=t.Y; map["GoalsScale"]=t.Scale; map["GoalsText"]=t.TextSize;
        map["GoalsOpacity"]=t.Opacity; map["GoalsRows"]=t.Maximum;
        map["GoalsFlags"]=(t.Enabled?1:0)|(t.Locked?2:0)|(t.Background?4:0)|(t.Border?8:0)|
            (t.Names?16:0)|(t.Progress?32:0)|(t.Daily?64:0)|(t.Bars?128:0)|(t.Compact?256:0);
        return JsonSerializer.Serialize(map);
    }

    public static bool Restore(HudConfigurationData c,string data,bool apply)
    {
        if(data.Length>32768)return false;
        try
        {
            var d=JsonSerializer.Deserialize<Dictionary<string,float>>(data);
            if(d==null||d.Count is not (95 or 102)||d["Schema"]!=1)return false;
            int Int(string key,int min,int max)
            {
                var f=d[key];
                if(f<min||f>max||(int)f!=f)throw new JsonException();
                return (int)f;
            }
            var grid=Int("Grid",2,128);var snap=Int("Snap",0,1);var guides=Int("Guides",0,1);var grip=d["Grip"];
            if(grip is not (>=8 and <=28))return false;
            var placements=new Placement[8];
            for(int i=0;i<8;i++)
            {
                var flags=Int("Flags"+i,0,7);
                var style=Int("Style"+i,0,5);
                placements[i]=new(d["X"+i],d["Y"+i],d["Width"+i],d["Bar"+i],d["Scale"+i],d["Opacity"+i],
                    (HudBarStyle)(style%2),(ArcOrientation)(style/2),d["Arc"+i],d["Text"+i],(flags&1)!=0,
                    (flags&2)!=0,Int("Group"+i,0,8),(flags&4)!=0);
            }
            GoalTrackerOptions? tracker=null;
            if(d.Count==102)
            {
                int flags=Int("GoalsFlags",0,511);
                tracker=new() { X=d["GoalsX"],Y=d["GoalsY"],Scale=d["GoalsScale"],TextSize=d["GoalsText"],
                    Opacity=d["GoalsOpacity"],Maximum=Int("GoalsRows",1,10),Enabled=(flags&1)!=0,Locked=(flags&2)!=0,
                    Background=(flags&4)!=0,Border=(flags&8)!=0,Names=(flags&16)!=0,Progress=(flags&32)!=0,
                    Daily=(flags&64)!=0,Bars=(flags&128)!=0,Compact=(flags&256)!=0 };
            }
            var layout=new HudLayout(1,d["Scale"],d["Opacity"],placements) { Tracker=tracker };
            if(!layout.Valid())return false;
            if(apply)
            {
                layout.Apply(c);
                c.Layouts.Grid=grid;c.Layouts.Snap=snap==1;c.Layouts.Guides=guides==1;c.Layouts.Grip=grip;
            }
            return true;
        }
        catch(Exception e)when(e is JsonException or KeyNotFoundException){return false;}
    }
}
