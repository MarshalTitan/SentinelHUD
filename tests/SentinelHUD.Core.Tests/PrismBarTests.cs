using System.Numerics;
using System.Text.Json;
using SentinelHUD.Core;

internal static class PrismBarTests
{
    private static void Check(bool value)
    {
        if (!value) throw new InvalidOperationException("Prism HUD invariant failed.");
    }

    public static void Palette()
    {
        foreach (var invalid in new string?[] { null, "", "000000|FFFFFF|4", "000000|FFFFFF|0 ",
                     "00000 |FFFFFF|0", "000000xFFFFFF|1", "000000|FFXXFF|0", "000000|FFFFFF|-" })
            Check(PrismBarPalette.Parse(invalid) is null);

        var calls = 0;
        var source = new PrismBarLink(() => ++calls switch
        {
            1 => "5266cd|0898ff|2",
            2 => throw new InvalidOperationException("provider reloading"),
            3 => "22282D|23CC99|0",
            _ => ""
        });
        source.Refresh(false, 10);
        Check(calls == 0 && source.Current is null);
        source.Refresh(true, 11);
        source.Refresh(true, 1010);
        Check(calls == 1 && source.Current is { Quality: 2 });
        var blue = source.Current!.Value;
        Check(blue.Hp != blue.Mp && blue.Mp != blue.Xp && blue.Hp != blue.Xp);
        var custom = new Vector4(.83f, .3f, .2f, .41f);
        Check(PrismBarPalette.LinkedColour(custom, null) == custom);
        var linked = PrismBarPalette.LinkedColour(custom, blue.Hp);
        Check(linked.W == custom.W && linked.X == blue.Hp.X);
        Check(HpColourPolicy.Resolve(HpColourMode.HealthStateGradient, .21f, linked) == HpColourPolicy.LowHealth);
        source.Refresh(true, 1011);
        Check(calls == 2 && source.Current is null);
        source.Refresh(true, 2020);
        Check(calls == 3 && source.Current is { Quality: 0 } green && green.Rim != blue.Rim);
        source.Refresh(false, 2021);
        Check(calls == 3 && source.Current is null);
        source.Refresh(true, 2022);
        Check(calls == 4 && source.Current is null);
    }

    public static void Persistence()
    {
        var config = JsonSerializer.Deserialize<HudConfigurationData>("{}")!;
        HudConfigurationMigrator.Normalize(config);
        var appearance = config.Appearance;
        Check(!config.Player.ShowExperience && !appearance.FollowPrismHp
            && !appearance.FollowPrismMp && !appearance.FollowPrismXp);
        config.Player.ShowExperience = true;
        appearance.PlayerHealth.Red = .83f;
        appearance.Mp.Alpha = .29f;
        appearance.Experience.Blue = .37f;
        appearance.FollowPrismHp = appearance.FollowPrismXp = true;
        var layout = HudLayout.Capture(config);
        var reload = JsonSerializer.Deserialize<HudConfigurationData>(JsonSerializer.Serialize(config))!;
        HudConfigurationMigrator.Normalize(reload);
        Check(layout.Apply(reload));
        var saved = reload.Appearance;
        Check(reload.Player.ShowExperience && saved.FollowPrismHp && !saved.FollowPrismMp && saved.FollowPrismXp);
        Check(saved.PlayerHealth.Red == .83f && saved.Mp.Alpha == .29f && saved.Experience.Blue == .37f);
        Check(reload.RespectNativeWindows);
    }

    public static void Experience()
    {
        Check(ExperienceGauge.Read(0, 0, 0, 1, 0) is null);
        Check(ExperienceGauge.Read(23, 31, 900, 1000, 100) is null);
        Check(ExperienceGauge.Read(23, 23, 0, 0, 0) is null);
        Check(ExperienceGauge.Read(23, 23, 0, uint.MaxValue, 0) is null);
        Check(ExperienceGauge.Read(23, 23, 1200, 1000, 0) is null);
        Check(ExperienceGauge.Read(23, 23, 0, 1000, uint.MaxValue) is { Rested: 0 });
        Check(ExperienceGauge.Read(23, 23, 1000, 1000, 900) is { Fraction: 1, Rested: 0 });
        Check(ExperienceGauge.Read(43, 43, 750, 1000, 2000) is { Fraction: .75f, RestedFraction: .25f });
    }
}
