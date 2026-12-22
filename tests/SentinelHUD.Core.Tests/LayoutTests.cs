using System.Numerics;
using System.Text.Json;
using SentinelHUD.Core;

internal static class LayoutTests
{
    private static void Check(bool value){if(!value)throw new InvalidOperationException("Layout invariant");}
    public static void RoundTrip()
    {
        var config=new HudConfigurationData{GlobalScale=1.2f,RespectNativeWindows=false};
        config.Player.FixedPosition=true;config.Target.MoveGroup=4;
        var json=HudLayout.Capture(config).Encode();
        var target=new HudConfigurationData{RespectNativeWindows=true};
        Check(HudLayout.Parse(json)?.Apply(target)==true);
        Check(target.RespectNativeWindows && target.Player.FixedPosition && target.Target.MoveGroup==4 && target.GlobalScale==1.2f);
        Check(HudLayout.Parse(json.Replace("\"Schema\":1","\"Schema\":2"))==null);
        Check(HudLayout.Parse(json.Replace("\"Schema\":1","\"Schema\":1,\"Camera\":{}"))==null);
        Check(HudLayout.Parse(json.Replace("\"Group\":4","\"Group\":19"))==null);
        Check(HudLayout.Parse(new string('!',33000))==null);
        Check(HudLayout.Parse(json.Replace("\"Fixed\":true,",""))==null);
        var portable=LayoutPreferences.Export(config);
        target.GlobalScale=1;
        Check(LayoutPreferences.Restore(target,portable,false)&&target.GlobalScale==1);
        Check(!LayoutPreferences.Restore(target,portable.Replace("Width0","Unknown"),true)&&target.GlobalScale==1);
        Check(LayoutPreferences.Restore(target,portable,true)&&target.GlobalScale==1.2f && target.RespectNativeWindows);
        var snapshot=HudLayout.Capture(config);snapshot.Elements[7]=snapshot.Elements[7] with {Width=5000};
        target.GlobalScale=1;
        Check(!snapshot.Apply(target)&&target.GlobalScale==1);
    }
    public static void Selection()
    {
        var b=new LayoutBook{Fallback="before"};
        b.Saved["A"]="first";b.Saved["B"]="second";b.Saved["C"]="third";
        b.Links["PvP"]="A";b.Links["Tank"]="B";b.Links["PvP job 19"]="C";
        Check(b.Resolve(19,true)==null);
        b.Automatic=true;
        b=JsonSerializer.Deserialize<LayoutBook>(JsonSerializer.Serialize(b))!;
        Check(b.Resolve(19,true)=="third"&&b.Resolve(21,true)=="second"&&b.Resolve(31,true)=="first");
        Check(b.Resolve(31,false)=="before"&&b.Resolve(0,true)==null);
        Check(LayoutBook.Role(8)=="Crafting" && LayoutBook.Role(18)=="Gathering");
        Check(LayoutBook.SnapToGrid(new(24,39),new(10,10),10)==new Vector2(20,40));
        Check(LayoutBook.ClampGroupDelta(new(-50,50),new(10,20),new(70,80),Vector2.Zero,new(100,100))==new Vector2(-10,20));
        Check(LayoutBook.Collision(Vector2.Zero,new(30,40),new(28,32),new(50,50)));
        Check(!LayoutBook.Collision(Vector2.Zero,new(30,40),new(30,32),new(50,50)));
    }
}
