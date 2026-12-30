# Sentinel HUD 0.8.15.2

HUD module settings now use the window that opened them. In Prism or Hub, Obsidian rows, switches, sliders, dropdowns and headings work before HUD has opened. Modern 2 stays available. No player bars, visibility preferences or saved layouts change.

## Sentinel HUD 0.8.15.1

- The player panel and separate player cast bar now draw before optional overlays. Diagnostics show HP, MP, cast and XP outcomes separately, including a missing player, visibility conditions, native renderer selection, covered areas, inactive casts and missing XP totals.
- Standard and curved displays use the saved panel width, measured height and current viewport. Native window priority checks for hidden or recycled windows and subtracts their visible bounds from rendering and input. Position corrections never rewrite saved anchors.
- HUD uses the current cast timing and falls back to current-job XP data when the XP widget is unavailable. Unlock the layout to preview idle casts and XP without a level target. Previews never count as live readings.
- A successful locked display can replace the matching stock player gauge for a single draw. Failed, stale, fully covered or incomplete replacements leave the native drawing path available. CP and GP, target widgets and saved native visibility settings are preserved.
- Open **Player → Player bar diagnostics** or **Diagnostics** in `/shud`. The same live information and controls appear in the HUD component editor in Hub and Prism. Global opacity and native window priority are available in that editor too.

# 0.8.15.0

- Edit shared appearance and per-component rendering modes in HUD, Prism or Hub. Access live HUD module settings and the layout library in each editor.
- Apply shared colours, text scaling, opacity, borders and surface effects to standard and curved bars. Preserve saved HUD layouts, colours, warnings and existing Prism links.
- Keep inline XP and casts independent of the parent frame's rendering mode. Respect disabled modules, native visibility and original actor interactions. Avoid visible gauge bounds in locked layouts with native-window priority.

# 0.8.14.1

Keep sample previews active while editing through Hub. Stop preview removes the sample and its input region without locking. Explicit samples do not request live pins.

# 0.8.14.0

Move and customize the compact achievement tracker, independently of the Goals window. Includes Hub controls, per-character settings and layout support. See [tracker instructions](docs/NATIVE_UI_RELEASE.md).

# 0.8.13.0

Add Prism / Liquid Crystal as an optional configuration window theme, available locally or from Sentinel Hub. The window theme works independently of the existing HP, MP and XP links to Sentinel Prism.

# 0.8.12.0

Add independent Prism links for HP, MP and XP, plus an optional player experience gauge. User colours, saved layouts, health warnings, shield information and native-window clipping remain independent of the link. All new switches default off.

# 0.8.10.5

Sentinel Hub can now show the current number of actor panels, currency selection count and native window priority. The read-only summary excludes names, targets, balances and currency IDs. All existing layouts, settings and controls are preserved.

# 0.8.10.4

Replace an unsupported arrow in the Relay description with a plain-language description so the bundled font can render the whole row.

# 0.8.10.3

Show all 15 optional Sentinel companions with shared status cards, manual window shortcuts and explicit unknown state during discovery failures. Upgrade the three pinned SentinelCore libraries to 0.6.1.1.

# 0.8.10.1 - Optional Sentinel Goals readout

- Enable pinned progress in General and share pins from Sentinel Goals. The passive readout stays hidden by default, follows HUD visibility, scale and opacity, and uses the existing clipped background layer.

# 0.8.9.3 - Keep Currency Tracker selections after restart

- Currency Tracker now keeps disabled currencies disabled after plugin and game restarts. Saved selections replace the initial defaults, including an empty selection. The default for new configurations, currency order, layout and other HUD settings remain unchanged.

# 0.8.9.2 - Reject native helper canvases

- Correct the overbroad window admission path behind the reported exposed-HUD disappearance with Respect Native Windows enabled. Generic collision nodes and viewport-sized root/frame fallbacks no longer become screen-wide occluders.
- Read verified visible Window-component/owned collision bounds directly. Use guarded fallbacks for recognized panels/popups, with a real full-screen Map exception. Keep the existing partial drawing/input subtraction and all settings/layouts intact; schema stays 16 and Core stays 0.3.1.
- Add accepted bounds sources and ignored-helper rejection reasons to Diagnostics, plus regression coverage for full-screen helpers alongside a partially overlapping Achievements panel. Actual in-game confirmation remains pending; see docs/NATIVE_UI_OCCLUSION.md.

# 0.8.9.1 - Native window occlusion

- Respect native FFXIV windows by default: subtract native window rectangles from gameplay drawing scissors and actor/editor input regions. Preserve all portions outside the overlapping windows without re-rendering modules or changing existing geometry.
- Cover Standard/Arc Player/Target, Focus/ToT and inline focus-target rows, independent casts, threat counter, currencies, position marker, supplementary native-target text and editor chrome. Keep configuration separate and preserve native actor context menus.
- Cache candidate addon IDs/names through lifecycle invalidation plus a 1-second fallback; refresh only candidate visibility/bounds every draw. Do not retain addon pointers, modify native windows, add render hooks, or use world-object occlusion.
- Add General Respect Native Windows and Diagnostics Native UI Occlusion with names, bounds, discovery passes and clipping counts. Schema 16 preserves all prior settings; Core remains pinned to 0.3.1. Include geometry, persistence and real ImGui rendering/input/editor tests. In-game acceptance remains documented in docs/NATIVE_UI_OCCLUSION.md.

# 0.8.9.0

- Preserve up to 30 seconds of compressed Targeting Me observations before death; reuse the existing 125 ms scan.
- Publish a bounded versioned read-only deaths-only contract for Sentinel Hub, with final sample freshness and per-life identity tokens.
- Reset across respawn/territory/logout/disabled states, keep four completed snapshots in RAM, and add allocation/lifecycle regression coverage.
- Keep all existing counter, encounter visual and other HUD behaviour unchanged. See docs/THREAT_DEATHS.md for evidence limits and game acceptance.

# Changelog

## 0.8.8.0 - Encounter Colors and Sentinel Encounter Overlay

- Add opt-in native omen tinting with independent hostile/friendly RGBA/HEX/presets, intensity/alpha and staged cast-warning transitions for uniquely matched visible casts. Native factory/destruction hooks, guarded resource mapping and bounded ownership restore only Sentinel-owned values. Missing interop pauses only the new feature; Chroma coexistence pauses the native writer.
- Add an optional six-slot Danger/Warning/Safe/Friendly/Target/Objective palette. Native/overlay colors opt in per binding and retain custom fallbacks. The position marker can opt into Safe/Danger while preserving its own visibility, geometry, opacity and detection settings.
- Add a public-API Splatoon drawing bridge: Sentinel owns intent/style/lifetime; Splatoon renders. Include actor-following player circle/target ring and current-target line tests, radius/thickness/opacity/labels, per-element colors, scoped clear and 15-second expiry. Native coloring has no Splatoon dependency.
- Add validated, bounded Circle/Ring/Line/Label requests for future encounter logic, with explicit removal and finite expiry. No encounter scripts or replacement renderer. Owned/debug geometry is excluded from danger-dot feedback.
- Schema 15 adds only disabled visual defaults and preserves all old settings, including arcs/casts/currency/camera/window state. Core remains exactly 0.3.1. Document native ABI/source boundaries and actual in-game acceptance in docs/ENCOUNTER_VISUALS.md and LIVE_TEST_CHECKLIST.md.

## 0.8.7.2 - Lower arc text, split HP and target cast data

- Place resource rows near the lower end of each arc. Total HP is a separate upper outer readout; current HP is lower outer and HP percentage lower inner. Target mirrors Player. Current Only/maximum visibility omits the upper number; MP retains its existing number format.
- Add Curved bar text scale (0.5-2x) for HP/MP values and percentages without changing tube dimensions, names or levels. Text bounds grow/wrap as needed; standard text and cast scales remain independent.
- Use frame-local native Character cast snapshots through the existing cast formatter. Targeting self shares Player's snapshot, so independently enabled Player/Target cast modules can show the same cast. Other targets use their own valid cast data, including character wrappers without IBattleChara; null/invalid/cancelled casts clear safely.
- Arc pages expose their actual separate cast controls immediately after Bar style and hide unused attached-cast switches. Preserve each cast module's enable, visibility, fields, dimensions and position.
- Preserve liquid shading, smooth contours, flat caps, track-only input, Standard, currency changes and existing preferences. Schema stays 14; new text scale defaults 1x. Core remains 0.3.1.

## 0.8.7.1 - Currency search, catalog cleanup and right alignment

- Put search and its filtered scrolling checklist at the top of Currency Tracker. Add clear-search/no-results feedback and an action to remove saved unavailable selections.
- Use the game's active tomestone types (Poetics, Mnemonics and Mathematics) and exclude retired/exchange-only tomestones plus the shared Chocobo Training Manual icon group in every client language. Other existing currency choices remain available.
- Add Left/Right alignment. Right-aligned vertical entries share an icon column and right value edge; horizontal rows align to the right without reversing saved order. Remove currency window padding and add Move to right edge.
- Allow currency widths down to 64 px through both settings and editor resizing; ordinary actor modules retain their 180 px minimum. Wrapped full labels remain supported.
- Preserve schema 14 and all existing positions, selections, order, arc/cast and other preferences. New alignment defaults Left; Core stays 0.3.1.

## 0.8.7.0 - Polished side arcs and Currency Tracker

- Move HP/MP values to the outer side and percentages to the inner side, mirrored for Player/Target. Add Current Only/Current-Total and resource-percentage options without changing Standard settings or adding HP/MP labels.
- Add continuous alpha-fringed edges, shaded liquid fills and restrained tube highlights while preserving flat caps, cached bows, tight input regions, resource colours and independent casts.
- Add an opt-in Currency Tracker: game-data currency catalog and icons, selected balances at a 500 ms cadence, holding caps, rank-dependent company-seal caps, ordered multi-selection, compact/full and horizontal-wrapped/vertical layouts. The tracker is click-through during gameplay and uses the normal editor.
- Schema 14 adds only new defaults and a disabled currency module; existing positions/preferences remain intact. Core remains pinned at 0.3.1. Live balances/icons require in-game acceptance.

## 0.8.6.2 - Tight arc interactions and lower resource readouts

- Limit locked Player/Target Arc input to narrow bands along each visible HP/MP track. Text, empty interiors and unused module space stay click-through. Hide the rectangular hover outline for arcs; keep the full edit frame when unlocked.
- Mirror HP values at the bottom outside and HP percentage at the bottom inside. Put MP values below HP values, without literal HP/MP labels. Preserve resource colours, health gradients, flat ends and visible name/level metadata.
- Keep Standard clickable-area choices and rendering, independent cast modules, schema 13, saved positions and the Core 0.3.1 pin unchanged.
- Add native mouse-capture/click tests for bar regions versus empty space, mirrored text placement checks and bounded input-band coverage tests. Live actor/world clicks and restart acceptance remain in LIVE_TEST_CHECKLIST.md.

## 0.8.6.1 - Flat arc strips and resource-coloured readouts

- Replace stroked arc tubes with continuous flat-cut strip slices, including MP, partial HP fills and integrated shield segments. Retain cached bow geometry and mirrored orientation.
- Group wrapped name/level metadata and resource readouts beside each arc. HP values and percentage follow the resolved health colour/gradient; MP and shield readouts use their configured colours. Target distance joins the same group.
- Keep the header-only targeting region aligned with the integrated header. Arc previews use Full/Compact formatting and the configured health gradient.
- Preserve Standard, independent casts, all saved positions, schema 13 and the exact Core 0.3.1 pin. Add flat-cap geometry tests and native checks of actual HP/MP glyph vertex colours, opacity and readable bounds.

## 0.8.6.0 - Optional arcs and independent cast modules

- Add opt-in mirrored Player/Target HP/MP arcs using existing formatting, HP colour/gradient, integrated shield and interaction policies. Keep Standard as the default and preserve saved positions when switching.
- Add independent Player Cast and Target Cast modules using the existing live cast renderer, with their own visibility, display fields, position, width, height, scale and opacity. Arcs omit attached casts; Standard avoids duplicates when the separate bar is enabled.
- Extend the existing editor with arc-height resizing and independent cast previews. Cache bow geometry; do not rebuild paths for HP/MP changes.
- Migrate schema 12 to 13 without replacing old settings. Core remains pinned to 0.3.1. Add configuration, geometry, cast policy and native ImGui coverage; in-game acceptance remains required.

## 0.8.4.5 - Keep minimized HUD in Sentinel Modern

- Replaced 0.8.4.4's native minimized title strip with S Rank Sentinel's Core-header presentation. The same Modern header stays visible at its 56-logical-pixel height with icon, title, status, context, drag region and Core Expand/Close controls.
- Settings content, secondary categories and the action dock stay hidden while minimized. The header button, `/shud` and Dalamud Open Config restore the full dimensions without moving the window or changing its current page.
- Schema 12 adds only the minimized flag and expanded logical dimensions under Appearance. Minimize/restore saves them immediately so a header-sized ImGui record cannot erase the full size on reload. All schema-11 settings remain intact, with a schema-specific backup through the existing loader.
- Corrected logical outer constraints because Dalamud applies the UI scale: minimized height and the useful expanded minimum are scaled once.
- Added native ImGui geometry, mouse controls, keyboard/controller restore, minimized dragging, reload/reopen and Classic checks using the actual HUD presentation adapter and pinned Core shell, plus v11 migration preservation coverage.
- Sentinel Core stays exactly pinned to 0.3.1 / v0.3.1.0. Core source/packages and all HUD/gameplay services are unchanged.

## 0.8.4.4 - Working Modern minimize and restore

- Fixed the Modern header's minimize action: it previously requested native collapse while Core's expanded chrome set `NoTitleBar` and `NoCollapse`, so ImGui discarded the request.
- Queue collapse through Dalamud's top-level Window before Begin and use its native title strip only while minimized. The strip supports restoring, dragging and closing; the expanded window returns to its single Core Modern header.
- Apply collapse/expand requests once so the native restore arrow remains usable. `/shud` and Dalamud Open Config explicitly expand the same window; no size, position, configuration or HUD state is reset.
- Added repeated minimize/restore and queued-request regression coverage. Configuration schema 11 and the exact Sentinel Core 0.3.1 pin/packages remain unchanged; Sentinel Core itself was not changed.

## 0.8.4.3 - Complete responsive configuration flow

- Prepared long setting labels for the pinned Core row's measured text width, including labels without descriptions. Labels now contribute their full multiline height to the canonical row resolver.
- Routed Modern switches through those same responsive rows with a separate, keyboard-accessible On/Off control, preventing long toggle labels from covering the switch.
- Made Camera/Layout action pairs move to a following line when they do not fit; long individual action labels and diagnostic/anchor bullet rows wrap.
- Measured companion status-pill widths before allocating their columns and kept installed-but-disabled companions neutral. Corrected PvP Sentinel and Sentinel Profiles descriptions to match their current purpose.
- Added label/grapheme wrapping and action-flow cases, a wide/medium/narrow geometry matrix at three UI scales using the exact pinned Core source, and an entire customized schema-11 serialization/normalization preservation check.
- Hardened publication with explicit public-array parsing, uncached catalog requests, observed-version diagnostics, a bounded ten-minute verification deadline, and safe resume for a release already published by the same source commit.
- Preserved configuration schema 11, the five-companion Plugins implementation, all HUD/gameplay services and exact Core 0.3.1 pin/packages. Sentinel Core itself was not changed.

## 0.8.4.2 — Sentinel ecosystem status and responsive text

- Added a plug-icon **Plugins** destination to the Sentinel Modern primary rail for the five optional Dalamud companions: S Rank Sentinel, PvP Sentinel, Classy Sentinel, Sentinel Relay and Sentinel Profiles.
- Added an extensible central companion registry and public Dalamud status adapter that distinguishes Enabled, Installed/Disabled and Not Installed states and shows exposed installed versions.
- Refreshes companion state when configuration opens, when the Plugins page opens, after `ActivePluginsChanged`, and at a bounded three-second interval only while the page is visible; no plugin-manager internals or hard dependencies are used.
- Removed General's fixed-height outer child that clipped wrapped interaction text and rendered the interaction explanation through Core's measured responsive settings-row layout.
- Converted long muted helper/status copy throughout Player/Target/Focus/ToT, Awareness, Encounter, Camera, Convenience, Appearance, Layout and Diagnostics-adjacent sections to wrapped flow so narrow windows grow vertically instead of overflowing.
- Added tests for the Plugins navigation state, exact registry membership, case-insensitive installed matching, all three status states, installed versions and summary counts.
- Kept configuration schema 11, all saved settings/layouts and Classic rendering unchanged.

## 0.8.4.1 — Sentinel Modern 2 shell polish

- Hardened release publication so a verified release immediately dispatches the central Sentinel catalog generator and waits for the exact public catalog version and asset URLs; the hourly reconciliation remains a fallback.
- Updated the exact Sentinel Core pin to `v0.3.1.0` / `MarshalTitan.SentinelCore.UI` `0.3.1` and verified the required package hash.
- Replaced the duplicate native title strip in Modern mode with Core's single draggable custom header while keeping the native title bar unchanged in Classic.
- Adopted Core's unified full-bleed application surface, `0.9` procedural ambient intensity and reduced-motion-safe background treatment.
- Replaced letter placeholders with retained Font Awesome primary-rail icons and removed decorative letters from text-only secondary categories.
- Migrated shared combo, slider and colour controls to responsive Core settings rows so wrapped wording and controls stack instead of overlapping at narrow widths or larger UI scales.
- Added explicit reopen/expand handling for the custom collapse control while preserving window movement, resizing, close behavior and saved geometry.
- Kept configuration schema 11 and all gameplay/HUD defaults unchanged; Classic, module layouts, targeting, awareness, camera and quest convenience behavior are preserved.

## 0.8.4.0 — Sentinel Modern 2 reference release

- Replaced Sentinel HUD's local Modern preview renderer with the canonical `SentinelModernAppShell` from `MarshalTitan.SentinelCore.UI` 0.3.0.
- Added a compact Core header, six-item primary icon rail, conditional secondary category sidebars, Core page transitions and animated ambient treatment with Dalamud reduced-motion support.
- Adopted Core glass cards, settings rows, switches, status pills and an Appearance-only action dock; removed the local palette, card, navigation, toggle, ambient and motion implementation.
- Retained the persisted Modern theme selection without a configuration schema change and left the Classic renderer unchanged.
- Added retained and tested primary/category navigation state.
- Pinned Sentinel Core `v0.3.0.0` at commit `520f9b9837dc3286c24d6f812b8348a27f378a3e` and added CI verification for the `MarshalTitan.SentinelCore.UI` 0.3.0 package hash and packaged assembly version.
- Preserved all HUD modules, targeting interactions, editor/layout state, Awareness, camera, encounter, anti-AFK, quest convenience, commands, IPC and disposal behavior.
