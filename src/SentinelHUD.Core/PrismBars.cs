using System.Globalization;
using System.Numerics;

namespace SentinelHUD.Core;

// The contract contains only a tint, accent and quality. Preserve the user's
// saved colour values and alpha in every path, including a provider reload.
public readonly record struct PrismBarPalette(Vector4 Track, Vector4 Rim, Vector4 Hp, Vector4 Mp, Vector4 Xp, int Quality)
{
    public static PrismBarPalette? Parse(string? text)
    {
        if (text is not { Length: 15 } || text[6] != '|' || text[13] != '|' || text[14] is < '0' or > '3'
            || !uint.TryParse(text.AsSpan(0, 6), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var tint)
            || !uint.TryParse(text.AsSpan(7, 6), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var accent))
            return null;

        static Vector4 Rgb(uint hex) => new((hex >> 16) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 1f);
        var edge = Vector4.Lerp(Rgb(accent), Vector4.One, .38f);
        return new PrismBarPalette(Vector4.Lerp(Rgb(0x070C15), Rgb(tint), .34f), edge,
            Vector4.Lerp(edge, Rgb(0x38E891), .61f), Vector4.Lerp(edge, Rgb(0x8263FF), .65f),
            Vector4.Lerp(edge, Rgb(0xFFC85A), .68f), text[14] - '0');
    }

    public static Vector4 LinkedColour(Vector4 saved, Vector4? linked) =>
        linked is { } colour ? colour with { W = saved.W } : saved;
}

public sealed class PrismBarLink(Func<string?> readPalette)
{
    private long nextRead;
    public PrismBarPalette? Current { get; private set; }

    public void Refresh(bool enabled, long milliseconds)
    {
        if (!enabled)
        {
            Current = null;
            nextRead = 0;
            return;
        }
        if (milliseconds < nextRead) return;
        nextRead = milliseconds + 1000;
        try { Current = PrismBarPalette.Parse(readPalette()); }
        catch (Exception) { Current = null; } // Optional plugin can unload between lookup and call.
    }
}

public readonly record struct ExperienceGauge(uint Current, uint Required, uint Rested)
{
    public static ExperienceGauge? Read(uint job, byte gaugeJob, uint current, uint required, uint rested)
    {
        // _Exp can retain the previous job while transitioning. Zero targets
        // and placeholder values have no meaningful percentage.
        if (job == 0 || job != gaugeJob || required is 0 or > int.MaxValue || current > required)
            return null;
        return new(current, required, rested > int.MaxValue ? 0 : Math.Min(rested, required - current));
    }

    public float Fraction => (float)Current / Required;
    public float RestedFraction => (float)Rested / Required;
}
