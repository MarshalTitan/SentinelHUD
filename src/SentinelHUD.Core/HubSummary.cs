namespace SentinelHUD.Core;

/// <summary>Only aggregate panel state is shared. No actor data, balances or currency IDs.</summary>
public static class HubSummary
{
    public static string Format(HudConfigurationData config, bool uiHidden,
        bool player, bool target, bool focus, bool targetOfTarget)
    {
        if (!config.Enabled) return "HUD disabled\nOpen settings to enable";
        int count = (player ? 1 : 0) + (target ? 1 : 0) + (focus ? 1 : 0) + (targetOfTarget ? 1 : 0);
        string state = uiHidden ? "Game UI hidden"
            : $"{(config.Locked ? "HUD on" : "Editing")} · {count} actor {(count == 1 ? "panel" : "panels")}";
        int currencies = config.CurrencyTracker.Enabled
            ? CurrencyPolicy.NormalizeSelection(config.CurrencyTracker.SelectedCurrencies).Count : 0;
        string tracker = config.CurrencyTracker.Enabled
            ? $"{currencies} {(currencies == 1 ? "currency" : "currencies")}" : "Tracker off";
        return $"{state}\n{tracker} · Native priority {(config.RespectNativeWindows ? "on" : "off")}";
    }
}
