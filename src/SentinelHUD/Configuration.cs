using Dalamud.Configuration;
using SentinelCore.UI;
using SentinelHUD.Core;

namespace SentinelHUD;

[Serializable]
public sealed class Configuration : HudConfigurationData, IPluginConfiguration
{
    public void SetHudLock(bool locked)
    {
        Locked=locked;
        Tracker.Current().Locked=locked;
        Tracker.Preview(!locked && Tracker.Current().Enabled);
    }

    public ObsidianOptions Design { get; set; } = new();

    // Keep deserialization defaults for existing installations and recovery files.
    public static Configuration CreateNew() => new()
    {
        Appearance = { ConfigurationTheme = ConfigurationWindowTheme.Obsidian },
    };
}
