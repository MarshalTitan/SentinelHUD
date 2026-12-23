using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using SentinelHUD.Core;

internal static class TrackerTests
{
    public static void Run()
    {
        void Check(bool ok,string message) { if (!ok) throw new InvalidOperationException(message); }
        var c=JsonSerializer.Deserialize<HudConfigurationData>("""{"ShowGoalPins":true}""")!;
        var b=c.Tracker;
        int writes=0;
        string Call(string request) => GoalTrackerBook.Command(b,request,change=>{ change(b); writes++; });
        Check(b.Current().Enabled && b.Current().Locked && b.Current().Maximum==2,"Legacy visibility");
        Check(Call("""set:{"PerCharacter":true}""")=="" && writes==0,"No character cannot edit a local profile");
        b.Select(89901);
        Check(Call("""set:{"PerCharacter":true,"X":0.22,"Y":0.73,"TextSize":1.25,"Bars":true,"Maximum":8}""")!="" &&
            b.Current().X==.22f && b.Current().Bars && b.Current().Maximum==8,"Hub updates the correct character");
        var frozen=Call("capture");
        Check(!frozen.Contains("CharacterAvailable") && !frozen.Contains("89901") && !frozen.Contains("Preview") &&
            Call("status").Contains("\"CharacterAvailable\":true"),"Captured transient or identifying data");
        int validWrites=writes;
        foreach(var input in new[]{"{}","null","[]","{\"X\":2}","{\"X\":0,\"Extra\":3}","{\"Locked\":0}",
            "{\"Opacity\":null}","{\"X\":1,\"X\":0}","{\"Y\":1e400}","{\"Maximum\":11}"})
            Check(Call("set:"+input)=="" && Call("capture")==frozen && writes==validWrites,"Invalid settings changed state");
        Check(Call("edit")!="" && !b.Current().Locked && b.Previewing(),"Edit mode");
        Check(!b.SampleOnly() && Call("""set:{"X":0.22}""")!="" && b.Previewing(),"Hub editing lost preview");
        Check(Call("preview")!="" && b.SampleOnly() && Call("""set:{"Scale":1.5}""")!="" &&
              b.SampleOnly() && b.Current().Scale==1.5f,"Explicit sample preview lost on scale change");
        Check(Call("stoppreview")!="" && !b.Previewing() && !b.SampleOnly(),"Stop preview");
        Check(Call("""set:{"Enabled":false}""")!="" && Call("preview")!="" &&
            Call("""set:{"Opacity":0.4}""")!="" && b.SampleOnly(),"Hidden tracker preview dismissed by Hub");
        Check(Call("set:"+frozen)!="" && !b.Previewing(),"Restoring layout should exit preview");
        Call("edit");
        Check(Call("lock")!="" && b.Current().Locked && !b.Previewing(),"Finish editing");
        var layout=HudLayout.Capture(c).Encode();
        var prefs=LayoutPreferences.Export(c);
        Call("reset"); Check(b.Current().X==.5f && b.Current().Y==.02f,"Anchor reset");
        Check(Call("set:"+frozen)!="" && Call("capture")==frozen,"Hub profile round trip");
        b.Select(89902);
        Check(b.Current().X==.5f && !b.Current().Bars,"Separated characters");
        Call("""set:{"X":0.85}""");
        b.Select(89901);
        Check(b.Current().X==.22f,"Character preferences preserved");
        var copy=JsonSerializer.Deserialize<HudConfigurationData>(JsonSerializer.Serialize(c))!;
        copy.Tracker.Select(89902);
        Check(copy.Tracker.Current().X==.85f,"Reload persisted anchor");
        Call("reset");
        var old=JsonNode.Parse(layout)!.AsObject();old.Remove("Tracker");
        Check(HudLayout.Parse(old.ToJsonString())!.Apply(c) && b.Current().X==.5f,"Legacy layout preserves tracker");
        Check(HudLayout.Parse(layout)?.Apply(c)==true && b.Current().X==.22f,"Saved layout restore");
        Call("reset");
        Check(LayoutPreferences.Restore(c,prefs,false) && b.Current().X==.5f &&
            LayoutPreferences.Restore(c,prefs,true) && b.Current().Y==.73f,"Portable restore and dry run");
        var p=b.Current();
        foreach(var area in new[]{new Vector2(1366,768),new Vector2(3840,2160),new Vector2(1280,720)})
        {
            var origin=new Vector2(20,-16);
            var size=new Vector2(242,94);
            var anchor=p.Anchor(p.Position(origin,area,size),origin,area,size,c.Layouts);
            Check(Vector2.Distance(anchor,new(p.X,p.Y))<.001f,"Anchor drift");
            Check(p.Anchor(new Vector2(-5000,8000),origin,area,size,c.Layouts)==new Vector2(0,1),"Bounds");
        }
        b.Select(0);
        Check(!b.Available() && b.Current().X==.5f,"Logout returns to shared defaults");
    }
}
