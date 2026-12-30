# Sentinel HUD 0.8.15.1

- The player panel and separate player cast bar now draw before optional overlays. Diagnostics show HP, MP, cast and XP outcomes separately, including a missing player, visibility conditions, native renderer selection, covered areas, inactive casts and missing XP totals.
- Standard and curved displays use the saved panel width, measured height and current viewport. Native window priority checks for hidden or recycled windows and subtracts their visible bounds from rendering and input. Position corrections never rewrite saved anchors.
- HUD uses the current cast timing and falls back to current-job XP data when the XP widget is unavailable. Unlock the layout to preview idle casts and XP without a level target. Previews never count as live readings.
- A successful locked display can replace the matching stock player gauge for a single draw. Failed, stale, fully covered or incomplete replacements leave the native drawing path available. CP and GP, target widgets and saved native visibility settings are preserved.
- Open **Player → Player bar diagnostics** or **Diagnostics** in `/shud`. The same live information and controls appear in the HUD component editor in Hub and Prism. Global opacity and native window priority are available in that editor too.

## Check in game

1. Compare idle and combat in Standard and Arc modes with **Show when → Always**. Test with HUD alone, with Prism and with Hub. Close settings to rule out another plugin window covering the saved position.
2. Unlock layout, check the cast and XP previews, then lock it. Start and cancel a real cast. Check a job earning XP and one with no XP target. Arc uses the separate cast module. For Standard, turning on the separate module replaces the attached cast.
3. Slide a native menu across each bar and confirm exposed sections stay visible and clickable. Try both native-window priority settings. Check automatically managed, native, HUD and combined ownership.
4. Switch jobs, reload HUD, restart the client and verify your layout and colours. Disable each replacement and verify the original game widget still follows its own HUD layout visibility.

Windows automation exercises simulated gauges and real ImGui drawing. Live game checks remain pending.
