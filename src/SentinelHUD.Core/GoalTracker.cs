using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SentinelHUD.Core;

/// <summary>Cosmetics only. No progress or achievement names are stored by HUD.</summary>
public sealed record GoalTrackerOptions
{
    public bool Enabled { get; set; }
    public bool Locked { get; set; } = true;
    public float X { get; set; } = .5f;
    public float Y { get; set; } = .02f;
    public float Scale { get; set; } = 1;
    public float TextSize { get; set; } = 1;
    public float Opacity { get; set; } = .91f;
    public bool Background { get; set; } = true;
    public bool Border { get; set; } = true;
    public int Maximum { get; set; } = 2;
    public bool Names { get; set; } = true;
    public bool Progress { get; set; } = true;
    public bool Daily { get; set; } = true;
    public bool Bars { get; set; }
    public bool Compact { get; set; } = true;

    public bool Valid() => X is >= 0 and <= 1 && Y is >= 0 and <= 1 &&
        Scale is >= .5f and <= 2 && TextSize is >= .7f and <= 1.8f &&
        Opacity is >= 0 and <= 1 && Maximum is >= 1 and <= 10;

    public void ResetPosition() { X=.5f; Y=.02f; }
    public Vector2 Position(Vector2 origin,Vector2 area,Vector2 size) =>
        LayoutPolicy.ToPixelPosition(new() { AnchorX=X, AnchorY=Y },origin,area,size);
    public Vector2 Anchor(Vector2 pixel,Vector2 origin,Vector2 area,Vector2 size,LayoutBook book)
    {
        if (book.Snap) pixel=LayoutBook.SnapToGrid(pixel,origin,book.Grid);
        var a=LayoutPolicy.ToNormalizedPosition(pixel,origin,area,size);
        return new(area.X <= size.X ? X : a.AnchorX, area.Y <= size.Y ? Y : a.AnchorY);
    }
}

/// <summary>Default settings and optional, locally keyed character copies. Active identity
/// and all input / preview state are transient. Imported layouts touch only the active copy.</summary>
public sealed class GoalTrackerBook
{
    public GoalTrackerOptions Default { get; set; } = new();
    public Dictionary<string,GoalTrackerOptions> Characters { get; set; } = [];
    public bool PerCharacter { get; set; }
    private string? key;
    private ulong active;
    private bool preview, samples;
    public bool Available() => key!=null;
    public bool Previewing() => preview;
    public bool SampleOnly() => preview && samples;
    public void Preview(bool on,bool sampleOnly=false)
    {
        preview=on;
        samples=on && sampleOnly;
    }
    public bool Select(ulong contentId)
    {
        if (active==contentId) return false;
        Preview(false);
        active=contentId;
        key=active==0 ? null : Convert.ToHexString(SHA256.HashData(BitConverter.GetBytes(active)));
        return true;
    }
    public void Normalize()
    {
        if (Default?.Valid()!=true) Default = new();
        Characters ??= [];
        if (Characters.Count>256)
            Characters=Characters.Take(256).ToDictionary(x=>x.Key,x=>x.Value);
    }
    public GoalTrackerOptions Current()
    {
        if (!PerCharacter || key==null) return Default;
        if (!Characters.TryGetValue(key,out var choice) || choice?.Valid()!=true)
            Characters[key]=choice=Default with { };
        return choice;
    }
    public void Use(GoalTrackerOptions options,bool keepPreview=false)
    {
        if (PerCharacter && key!=null) Characters[key]=options with { };
        else Default=options with { };
        if (!keepPreview) Preview(false);
    }

    private static readonly JsonSerializerOptions Strict = new()
    { MaxDepth=2, AllowDuplicateProperties=false, UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow };

    public string Describe(bool capture)
    {
        var json=JsonSerializer.SerializeToNode(Current())!.AsObject();
        json["PerCharacter"]=PerCharacter;
        if (!capture)
        {
            json["CharacterAvailable"]=Available();
            json["Preview"]=preview;
            json["Editing"]=!Current().Locked;
        }
        return json.ToJsonString();
    }

    // Validate every property before changing the active character or mutating a field.
    private GoalTrackerOptions? Validate(string patch,out bool local,out bool keepPreview)
    {
        local=PerCharacter;
        keepPreview=false;
        if (patch is not { Length: >=3 and <=2048 }) return null;
        try
        {
            using var doc=JsonDocument.Parse(patch,new() { MaxDepth=2,AllowDuplicateProperties=false });
            var root=doc.RootElement;
            if (root.ValueKind!=JsonValueKind.Object || root.GetPropertyCount()==0) return null;
            // Appearance patches preserve a preview. Explicit visibility, lock and
            // character switches, including a full backup restore, end it.
            keepPreview=!root.TryGetProperty("PerCharacter",out _) && !root.TryGetProperty("Locked",out _) &&
                        !root.TryGetProperty("Enabled",out _);
            if (root.TryGetProperty("PerCharacter",out var mode))
            {
                if (mode.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) return null;
                local=mode.GetBoolean();
            }
            if (local && key==null) return null;
            var initial=local && Characters.TryGetValue(key!,out var item) && item?.Valid()==true ? item : Default;
            var next=JsonSerializer.SerializeToNode(initial)!.AsObject();
            foreach (var f in root.EnumerateObject())
            {
                if (f.Name=="PerCharacter") continue;
                if (!next.ContainsKey(f.Name)) return null;
                next[f.Name]=System.Text.Json.Nodes.JsonNode.Parse(f.Value.GetRawText());
            }
            var value=next.Deserialize<GoalTrackerOptions>(Strict);
            if (value?.Valid()!=true) return null;
            return value;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException or OverflowException)
        { return null; }
    }
    public static string Command(GoalTrackerBook book,string request,Action<Action<GoalTrackerBook>> update)
    {
        if(request is not {Length:>0 and <=2052}) return "";
        switch(request)
        {
            case "capture": return book.Describe(true);
            case "status": break;
            case "edit":
            case "unlock": update(b=>{ b.Current().Locked=false; b.Preview(true); }); break;
            case "lock": update(b=>{ b.Current().Locked=true; b.Preview(false); }); break;
            case "reset": update(b=>b.Current().ResetPosition()); break;
            case "preview": book.Preview(true,true); break;
            case "stoppreview": book.Preview(false); break;
            default:
                if (!request.StartsWith("set:",StringComparison.Ordinal)) return "";
                var options=book.Validate(request[4..],out var local,out var keepPreview);
                if (options==null) return "";
                update(b=>{ b.PerCharacter=local; b.Use(options,keepPreview); });
                break;
        }
        return book.Describe(false);
    }
}
