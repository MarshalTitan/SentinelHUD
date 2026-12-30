# Sentinel HUD

## Player bars in 0.8.15.1

Use **Player → Player bar diagnostics** to see why each gauge is shown or hidden. The HUD module inspector in Prism and Hub opens the same controls. [Visibility, fallback and gameplay checks](docs/NATIVE_UI_RELEASE.md)

## Shared appearance · 0.8.15.0

Open **/shud → Appearance → Shared HUD studio**. Change a resource, cast, target, focus or XP bar here or in the shared editor in Sentinel Prism or Sentinel Hub. When HUD is running, the embedded HUD controls use your actual modules and layout library. You can edit a HUD setup even while a different renderer owns the element.

- **Automatic** honors enabled HUD modules and falls back to Prism styling or the game when a module is off. **Native FFXIV** and **Prism** suspend the corresponding HUD layer. **Sentinel HUD** uses enabled modules. **Combined** adds the available Prism finish to HUD. A rendering mode never enables a disabled module.
- To change placement, expand the HUD controls. Adjust normalized anchors or unlock the HUD and drag. The experience strip follows the player panel. Attached casts follow their actor. Separate casts have individual visibility and positioning and replace the attached bars. Standard and curved styles remain available for Player and Target.
- The studio stores appearance overrides separately from HUD layouts. Clearing an override restores the saved base colour, opacity or link. Shared foreground affects HP and MP together. Health-state gradients and shields retain their meaning. Glass, tint, glow and gradients run in the existing drawing pass. Frost is a colour effect. Rounded corners apply to straight tracks and windows.
- Disabling Prism styling leaves gameplay HUD modules enabled. Native controls keep their own FFXIV visibility. With native-window priority enabled, locked HUD panels avoid visible resource, experience, cast, target and focus bounds when space permits. Layout anchors stay unchanged. If you keep native and HUD readings visible in different positions, both remain available. HUD does not replace native CP, GP, party, alliance, quest or Limit Break displays. Their native styling is available through Prism.

## Matching Sentinel windows · 0.8.13.0

Choose **Prism / Liquid Crystal** in **/shud → Appearance → Window theme** or apply it across updated plugins in Sentinel Hub. HUD’s configuration window uses the blue and violet glass finish even without Prism installed. Your saved colours, layout and bar links stay intact. To link the bars as well, use the individual switches below.

## Prism and XP · 0.8.12.0

Open **/shud → Appearance → Sentinel Prism** to link HP, MP and XP separately. Standard bars gain rounded glossy tracks and curved bars take on the selected theme's tint and highlights. Health gradients, target disposition colours and shield colours stay distinct. Each link starts off. When Prism is inactive or unavailable, HUD uses your saved colours.

To show XP, go to **HUD Elements → Player → Show XP bar** (Classic uses **Player**). The strip follows your player panel below the standard bars or arcs. It shows the current job's progress, with a lighter segment for rested XP when available. If the game has no usable XP total, the strip hides. The original game HUD stays in place.

Prism 0.1.3.0 or later supplies its active tint, accent and quality through the local `SentinelPrism.Appearance.v1.Palette` channel. While a link is enabled, HUD reads these three values at most once a second during play. No character data is sent. XP can be used on its own with the colour picker under **Appearance**.

## Layout library · 0.8.11.0

Open **HUD Elements → Layout** (Classic uses **Layout**). Save your current HUD, then choose a layout to load, replace, duplicate under a new name or assign. You can assign the current job or role, PvE or PvP, crafting or gathering. Turn on automatic switching to capture the current layout as a fallback. Changes apply on a job or mode transition while locked. A mode-specific job or role wins, then a general job, role or mode. Returning to an unmatched context restores the fallback. Save edits you want to keep before switching jobs.

The eight panel positions, sizes, visibility, arc style, opacity and movement preferences are independent of targeting, camera controls, game settings and native-window priority. Lock a panel to prevent editor dragging or resizing. Panels with the same nonzero group move together while visible and unlocked. Overlap is advisory. The sample preview shows relative bounds with synthetic values. Clipboard imports are validated and previewed before use. The accessibility preset increases scale, contrast and arc text size. Resize grips can also be enlarged.

Hub can back up the current panel settings without saved names. Profiles and Classy can restore a captured layout while the editor is locked. Saved names, associations, other plugin settings and private data are excluded from the transfer. No companion is required for local use. Test switching, panel drag and native menu overlap in game after updating.


Gameplay overlays now respect native FFXIV windows through overlap-only clipping. **General > Respect Native Windows** defaults On; configuration remains a normal plugin window. See [native window behavior, diagnostics and live checks](docs/NATIVE_UI_OCCLUSION.md).

Sentinel HUD is a modular Dalamud enhancement layer for the normal FFXIV HUD. It provides compact player, target, focus-target and target-of-target panels whose modules and individual fields can be enabled independently. It does not attempt to replace the full native HUD.

Optional **Encounter Colors / Sentinel Encounter Overlay** adds native omen tinting, a shared opt-in palette and Sentinel-owned Splatoon test drawings. All new features start Off; Splatoon remains the world-space renderer. See [setup, source boundary and in-game checks](docs/ENCOUNTER_VISUALS.md).

### Achievement tracker

Pin a goal in `/sgoals` and enable **Tracking → Share pins with Sentinel HUD** for this character. Under `/shud` → **General → Sentinel Goals**, enable **Show achievement tracker**. The larger **Pinned goals** window has its own toggle in Goals. Use either, both or neither.

- Choose **Edit position**, drag anywhere on the tracker, then choose **Finish editing**. **Lock position** makes it click-through. The existing `/shud unlock` and `/shud lock` commands also affect the tracker. **Reset position** places it near the top centre. Grid snapping and native-window priority are respected.
- **Preview tracker** uses marked examples when no pins are available. **Compact** puts the name and totals on one row. **Expanded** separates them. Select up to ten goals, progress bars, names, counts, daily changes, border, background, opacity, text size and scale. A saved reading is distinguished from a measured zero.
- Normalized anchors track the usable viewport. Choose **Separate settings per character** to keep local copies. Job layouts include tracker settings, and older layouts leave the tracker unchanged. The Hub can edit or back up the same settings through `SentinelHUD.GoalTracker.v1` without receiving goal data.
- The tracker reads a bounded local summary once per second while visible. Updated Goals provides game titles with a separate opt-in for user labels. An older provider supplies only its existing two-line text. Names and counts are never stored by HUD. The tracker hides during zoning, logout and hidden game UI.


Current release: **0.8.13.0** · Dalamud API **15** · .NET **10**

## Modern 3 Obsidian

A new installation opens in Obsidian. Existing settings keep their selected window theme. Change themes on **Appearance** or with the Classic window theme selector. The Obsidian text size, sidebar and reduced motion controls affect the configuration window independently of HUD module sizes and colours.

General shows module settings, global controls and the interaction mode. Choose any row in HUD elements to open its settings. Use the page selector inside HUD Elements and Awareness to switch categories. The custom header retains opacity, minimize, restore, drag and close controls.

## Utility ownership cleanup — 0.8.5.0 / metadata correction 0.8.5.1

Anti-AFK and Quest Convenience now run in **Sentinel Hub**. Update Hub to **0.3.1.0** for current guidance, open `/shub` → Utilities and keep your chosen opt-ins. Existing Hub settings are unchanged; import saved HUD preferences only if needed.

HUD no longer contains either game-facing utility engine. Its Convenience page shows retained preferences for import. Schema 12, original preference values and v1 preference/claim/release contracts are retained; no automatic import or enable occurs. Hub 0.2/0.3 ownership contracts remain compatible. Disabling a utility or Hub now turns its actions off with this HUD version. HUD visuals and camera remain independently available.

Scoped Anti-AFK and Quest Convenience user PASS reports authorized this separate cleanup. The Quest reward mode was not named and submarine was not separately confirmed; unreported cases remain unverified. Cleanup runtime acceptance remains pending; see [procedure and rollback](docs/UTILITY_CLEANUP.md).

## Features

- Optional **Currency Tracker**: multiple selected currencies with live amounts, game icons and optional holding caps; compact/full, ordered, horizontal-wrapped or vertical layouts near the screen bottom. See [currency setup](docs/CURRENCY_TRACKER.md).
- Polished mirrored arcs with values on the outer side, percentages on the inner side, Current Only/Current-Total modes, smoothed edges and subtle liquid/tube shading. Tight track-only input and separate cast modules are retained.

- Optional mirrored **Curved / Arc** Player and Target HP/MP layouts with existing HP, level, shield, colour and gradient options. Standard rectangular modules remain the default. Independent Player and Target cast bars can be positioned below the character in either style. See [arc and cast layout](docs/ARC_LAYOUT.md).

- Sentinel Modern 2 configuration shell from Sentinel Core 0.3.1: one compact draggable application header, a unified full-bleed surface, crisp Font Awesome navigation, text-only category sidebars where needed, responsive settings rows, independently scrolling page content, strengthened animated ambience and reduced-motion-safe transitions. Classic remains fully available and unchanged.
- Informational Sentinel ecosystem Plugins page: distinguishes Enabled, Installed/Disabled and Not Installed companions, shows installed versions where available, and refreshes through Dalamud's public plugin-state event with a bounded fallback. Every companion remains optional.
- Player: compact name/job/level header, independently selectable HP values, MP text/bar modes, integrated shield display, own-cast name/bar/percentage/remaining time and a compact status summary.
- Target: compact player/NPC-aware header, independently selectable HP values, optional MP text/bar modes, distance, integrated shield display, cast information and statuses.
- Focus target: name, HP, optional MP text/bar modes, distance, shield and cast information, plus a compact Focus Target's Target row with safe click-to-target.
- Target-of-target: an independent small module with name, HP and optional distance.
- Visual layout editor: titleless drift-free geometry, whole-panel mouse dragging, all-edge/corner resizing for independent width and bar height, per-module scale, precision controls, background/border appearance, one-module reset, appearance copy and complete layout reset.
- Per-module visibility conditions: Always, Combat Only, Duty Only or Combat or Duty. In locked gameplay mode, each actor module can optionally target its represented actor with left-click and open FFXIV's context-sensitive native actor menu with right-click. Whole-module and header/name-only regions are available; all unrelated space remains click-through.
- Custom compact HP/MP/cast bars with Left/Center/Right text alignment, Full/Compact numbers, optional health-state gradients, hostile-red static disposition colouring and a blue shield segment inside the HP bar.
- Optional exact-HP supplement anchored read-only beneath the visible native target HP gauge. It supports both combined `_TargetInfo` and split `_TargetInfoMainTarget` layouts, including Always/Combat Only modes and X/Y fine tuning.
- Resolution-safe normalized positions with screen-boundary protection and delayed persistent saves.
- Native, model-conforming self silhouette with Off, Always, Combat Only and Duty Only modes. It follows the animated model, equipment, weapons, mount and ornament without changing any target state.
- Independent Player Position Marker centred on the local actor's exact world origin. Camera Facing (default) never snaps downward, so it follows elevated platforms and flying mounts while remaining circular at shallow camera angles and extended zoom. Ground Projected retains the opt-in terrain-plane presentation. Both support Off/Always/Combat Only/Duty Only modes, independent colour, 0.01–0.60 size control, opacity and inward border controls. Encounter Awareness changes either style to a separately configured danger colour when that exact point intersects a trusted hazard.
- Encounter Awareness providers: conservative current hostile-cast geometry for standard visible circle/donut/rectangle/cone/line/cross actions, plus optional fail-closed Splatoon geometry IPC. Unknown and encounter-specific mechanics are not guessed.
- Independent PvP Targeting Me Counter with Frontline-only or all-PvP visibility, optional zero hiding, optional job/detail rows, scalable crisp digits and configurable normal/moderate/high/extreme colours. It requires no PvP Sentinel installation.
- Optional extended third-person zoom with a configurable 20–100-yalm maximum, automatic restoration, special-camera safeguards and known camera-plugin conflict handling.
- Saved utility preferences for explicit import into Sentinel Hub; HUD contains no utility action engine.
- Compact state diagnostics without frame-by-frame logging.

## Installation

Add the Sentinel custom repository to Dalamud:

```text
https://raw.githubusercontent.com/MarshalTitan/Sentinel/main/repo.json
```

Install **Sentinel HUD** from the plugin installer. No other Sentinel plugin is required.

### Release-to-catalog publication

The live release workflow completes only after public ZIP validation, authoritative child-manifest promotion and exact public central-catalog verification. The commit-pinned shared action uses the child GITHUB_TOKEN for this repository only. DALAMUD_CATALOG_TOKEN is optional notification; absent or rejected notification falls back to hourly reconciliation with a bounded 90-minute verification wait. A stale public catalog still fails visibly. Same-source publication retries revalidate existing assets without replacing them. See [release infrastructure](docs/RELEASE_INFRASTRUCTURE.md).

## Commands

| Command | Result |
|---|---|
| `/shud` | Toggle configuration |
| `/shud lock` | Enter gameplay mode; optional actor targeting regions become active |
| `/shud unlock` | Show drag/resize editor affordances and disable target clicks |
| `/shud reset` | Reset all module positions |
| `/shud enable` | Enable overlays |
| `/shud disable` | Remove overlays while keeping configuration available |
| `/shud status` | Print a compact runtime state |
| `/shud help` | List commands |

In Sentinel Modern, minimize keeps the same Core Modern header visible, like S Rank Sentinel. The icon, title, status, page context, drag region and Expand/Close controls remain themed while settings are hidden. Use the same header button, `/shud`, or Dalamud Open Config to expand. Expanded dimensions are saved separately from header height, so a minimized reload preserves the full size; dragging unused header space retains the moved position when restoring.

## Configuration

Sentinel Modern 2 uses seven recognizable Font Awesome destinations in the far-left icon rail: General, HUD, Awareness, Systems, Plugins, Appearance and Diagnostics. HUD exposes Player, Target, Focus Target, Target-of-Target and Layout in a text-only secondary sidebar; Awareness exposes Personal Awareness and Encounter Awareness; Systems exposes Camera and Questing / Convenience. Simple destinations, including Plugins, omit the secondary sidebar. The Core custom header is the only visible title bar in Modern mode, remains fixed, supports drag/collapse/close, and Appearance provides one clear **Use Classic Theme** action in its fixed action dock. Classic keeps its existing native title bar, tab layout and compact return action.

The shell passes the live Dalamud UI scale, frame delta and reduced-motion preference into Core. Header, rail, secondary navigation and the Appearance action dock remain fixed while only content scrolls. Combo, slider, colour, interaction-status and companion-status controls use Core's responsive settings-row resolver, which measures wrapped wording, grows row height, reserves the control column and stacks controls below text before narrow widths can overlap. Long labels are prepared for Core's measured text width before drawing; switches use those same rows with a reserved On/Off control. Wrapped labels are cached per label and current font/width measurement. Long muted helper text also uses wrapped flow, action pairs move to a second line when needed, and individual long action labels wrap within the available width. Core owns all Modern window chrome, unified surface, palette, paint, motion, navigation, card, switch, status-pill and geometry primitives; Sentinel HUD retains only its page definitions, Font Awesome glyph choices and plugin-specific setting controls.

### Sentinel ecosystem status

The Plugins page lists all 15 other Sentinel plugins. A green row means Dalamud has loaded the plugin. Disabled and uninstalled companions are optional and remain neutral. Loading alone does not confirm operational readiness. Open a loaded plugin's settings when supported or use Installer to review an absent companion. HUD never automatically installs or enables another plugin. The page uses `ActivePluginsChanged` and a three-second fallback while visible. If discovery fails, the current state is shown as unknown until the next successful reading.

HP presentation is controlled by independent current, maximum and percentage switches, allowing number-only, percentage-only, current/maximum or combined formats. Full numbers remain the default; Compact displays values such as `295.9k` and `12.48m`. Shield Display supports Off, Text Only, Bar Only and Bar + Text.

MP Display supports Off, Text Only, Bar Only and Bar + Text. Player defaults to Bar + Text; Target and Focus Target default Off and omit the resource when the current actor has no meaningful maximum MP. The MP bar uses an FFXIV-style blue and obeys the module's independent width, bar height, number format and text alignment.

Player casting can independently show the current action name, progress bar, percentage and remaining time. It uses the Player module's width, scale, bar height and text alignment and occupies no space while the player is not casting.

Player, Target, Focus Target and Target-of-Target each have independent **Click to Target**, **Right-click native context menu** and **Clickable Area** settings. Direct actors are represented by object ID and re-resolved from the current object table at interaction time. Left-click assigns the current result through Dalamud's supported hard-target property. Right-click passes it to FFXIV's own HUD context-menu path, so the game decides which actions are valid for that actor and situation. Sentinel requests an adjacent on-screen popup position through the current `AgentContext` position facility, then refines it from the visible native `ContextMenu` addon's actual size. HUD modules, bars and awareness visuals continue drawing unchanged; only the transparent actor-input regions pause until the native menu closes. Unlocking removes all gameplay interaction regions and activates the move/resize editor instead.

Focus Target's Target is a compact child row in the Focus Target module. It is resolved fresh from the current Focus Target ID and current object table on every draw; absent actors are hidden rather than retained. On click, the shared actor resolver repeats the complete `current Focus Target → current target ID → current object-table object` lookup before setting the hard target. The full visible row is interactive and wins overlapping input over the parent Focus panel, so player, enemy, NPC and targetable world-object entries use the same final hard-target path as the working Target-of-Target module without retaining a child pointer.

### Configuration persistence

Schema 12 performs stepwise migrations and changes only fields introduced by the applicable schema. Schema 8 added marker Style; schema 9 added Skip Dialogue, Skip Cutscenes and Quest Reward Selection with Off/Off/Manual migration defaults; schema 10 added the Targeting Me Counter; schema 11 adds only the configuration-window theme selector and chooses Sentinel Modern. Versions 0.8.4.0 through 0.8.4.4 map that existing persisted Modern value to the current Core shell without advancing the schema or rewriting any configuration. Version 0.8.4.5 advances to schema 12 solely to remember Modern minimized state and expanded logical dimensions. Existing schema-11 values remain unchanged, and the usual schema-v11 backup is created before migration. The Plugins page stores no configuration. Existing position, visibility, colour, camera, awareness and convenience values remain untouched. The earlier reset was traced to the former generic configuration adapter living in `SentinelCore.Dalamud.dll`: current Dalamud discovers the live-update-safe config type from the calling assembly, so it could not see `SentinelHUD.Configuration` and could fall through to the legacy assembly-type-metadata path. A null result then reached the coordinator, which immediately saved fresh defaults. The replacement loader lives in `SentinelHUD.dll`, where typed discovery finds the stable configuration type. Before an older file is migrated, it creates a one-time `SentinelHUD.schema-vN.backup.json` beside Dalamud's normal configuration file, and it safely retries the same JSON without obsolete assembly type metadata if a live update still returns null or throws. An unreadable file is backed up and logged before defaults may be saved; if the backup itself cannot be created, writes are refused rather than overwriting the only recoverable copy. Diagnostics shows the load path and backup location.

### Integrated health bars

Health, shield, MP and cast bars use the module's independent Width and Bar Height rather than stretching the complete UI. At less than full HP, shield extends from the current HP endpoint into unused bar space. Any shield beyond that space overlays the rightmost part of the HP fill; at full HP the blue segment overlays the rightmost proportional part of the bar. Static / Role-Based mode keeps hostile characters red by default. The optional Health-State Gradient smoothly blends red at 35% and below through yellow at mid health to green from 80% upward; separate Player and Target/Focus/ToT modes prevent the two groups from being coupled.

### Native Target HP Overlay

The optional overlay probes the current combined `_TargetInfo` and split `_TargetInfoMainTarget` stock layouts, selects the visible variant, and reads the actual HP gauge node's screen bounds every frame. It uses node 19 for combined Target Info and node 13 for split Main Target, with read-only addon-root bounds as a safe fallback. Moving the stock target element through FFXIV HUD Layout therefore moves the supplement with it. Sentinel HUD never inserts nodes into or writes to the native addon. Diagnostics reports each variant's availability/visibility, selected addon, anchor source, position, size and any failure reason.

## Awareness implementation and safety

### Self Highlight

Version 0.2.0.0 removed the former projected circle/line/trapezoid prototype from user-facing rendering. `NativeSelfHighlightService` calls the current FFXIVClientStructs `GameObject.Highlight` render function for the local actor. FFXIV applies the outline to the actor's real draw object and propagates it to weapons, mounts and ornaments. The service never reads or writes hard target, soft target, mouseover target, nameplate mouseover, controller target, tab target, interaction target or action target.

The current FFXIVClientStructs renderer exposes a fixed `ObjectHighlightColor` palette rather than arbitrary RGB: Red, Green, Blue, Yellow, Orange, Magenta and Black. Sentinel HUD exposes Yellow/Green/Blue directly and restores a Custom picker that selects the closest real palette entry while showing the actually applied colour. White is not present in the documented palette, so a White request now fails closed and never silently renders Yellow. Native opacity/intensity is not exposed. A true arbitrary-colour silhouette would require a supported model mask/depth path; Sentinel HUD does not spoof target state, try unknown palette values, inject a graphics hook, or return to primitive geometry.

### Player Position Marker

The marker begins at the local actor's real world origin. Neither style derives its centre from the animated model, head, feet animation or screen-space bounds. **Camera Facing** projects that exact actor point directly with no terrain ray and draws a compact screen-space circle. Elevated platforms and flying mounts therefore retain their actual vertical level, camera pitch cannot compress the marker into a line, and extended zoom cannot make it unreadably small. The existing 0.01–0.60 radius setting maps deterministically to a 1.0–19.2 px outside radius in this mode. **Ground Projected** alone casts the short downward FFXIVClientStructs collision ray and retains the 24-point terrain-plane disc for users who explicitly prefer a surface-snapped marker.

This presentation follows the current Avarice player-dot principle (project the actor position and draw a screen-space filled circle) while keeping Sentinel's independent conditional visibility, border and danger-provider systems; no Avarice source or runtime dependency is included. The optional contrasting border is drawn inward in both styles, so it never enlarges the configured outside radius. Danger changes only the colour. Terrain collision availability affects only Ground Projected; Camera Facing always uses the live actor origin.

### Encounter Awareness

`EncounterAwarenessService` combines independent cached danger providers and performs allocation-free point-in-shape tests against the local player's world origin. `NativeCastDangerProvider` samples the object table at a bounded interval and only publishes hostile casts with an action omen and a supported standard shape. Unsupported, hidden, scripted and boss-specific mechanics are withheld rather than inferred.

`SplatoonDangerProvider` uses Splatoon's current optional `Splatoon.GetActiveDrawGeometryV1` IPC; no Splatoon code is copied and Sentinel HUD works normally without it. Geometry IPC v1 does not label every active drawing as danger, safe or informational. Sentinel therefore ignores unclassified drawings by default. An explicit advanced opt-in can treat all supported visible Splatoon shapes as danger, but it can also flag safe-zone artwork. Encounter-specific scripts and presets remain in Splatoon or a future separately maintained Sentinel encounter-resource repository, not in the HUD core assembly. Current Avarice was also reviewed for future hitbox/melee/positional concepts; no Avarice code or dependency is included in this release.

Before creating any Sentinel-owned encounter definition, check Splatoon's maintained [official presets and scripts](https://github.com/PunishXIV/Splatoon/tree/main/Presets). Existing vetted upstream resources should be preferred; a future Sentinel resource repository is for uncovered encounters or Sentinel-specific metadata, keyed by territory/content/actor IDs rather than localized display names.

### Targeting Me Counter

The counter is a standalone Sentinel HUD awareness module; it does not load, call or require PvP Sentinel, MINION, RSR or another targeting plugin. `PvPThreatTracker` samples the current object table at a bounded 125 ms cadence and never retains game-object pointers. In Frontline it treats native zero-based Battalion values `0`, `1` and `2` as authoritative teams. If authoritative team data is unavailable, the counter alone falls back conservatively to the current hostile flag while excluding the local player, party, alliance and roster allies.

Only live, targetable, non-dead enemy player characters currently present in the client actor set are eligible. A player counts only when their current hard-target object ID equals the local player's object ID; soft targets, mouseover, queued/future actions and opponents outside the client actor set are not observable and are not guessed. The default borderless presentation can hide zero, render a large dedicated digit font, and optionally list jobs or targeter name/job/distance. Warning colour derives from the same targeter/nearby-density policy as PvP Sentinel, while a zero count always remains visually normal. Diagnostics exposes PvP scope, local Battalion, classification source/authority, observed player/enemy and nearby ally/enemy counts, current targeters and the reason when the module is inactive.

### Utilities in Sentinel Hub

Anti-AFK, dialogue, cutscene skipping and quest reward selection moved to Hub. HUD 0.8.5.0 retains saved preferences and the v1 IPC import contract without running actions. Use Hub Utilities; [cleanup testing and rollback](docs/UTILITY_CLEANUP.md) covers the new ownership boundary. Accepted native algorithms remain in Hub, including the contextual base-addon cutscene fix and manual choices.

### Extended camera zoom

The camera service was checked against Cammy commit `c9895b2ca7a4d285aa967be46a2963cbaddd7282` (2026-05-04, API 15). Sentinel HUD uses only the narrow current/max-zoom camera fields needed for ordinary third-person zoom; it does not copy Cammy's free-camera, FoV, collision, or camera hooks. While active, it remembers the user's current live zoom while alive, restores that value during the bounded death transition when FFXIV resets it, and applies it once more on respawn. The service restores the captured normal maximum when disabled or unloaded, clamps an over-limit current zoom during restoration, and pauses in first person, GPose, cutscenes and territory transitions.

If Cammy, EasyZoom, EasyZoomReborn, ZoomTilt or PyonCam is loaded, Sentinel HUD does not write camera state. It also detects an unexpected camera-limit writer and pauses instead of continually fighting it.

## Sentinel Core adoption

Sentinel HUD is the first Sentinel Modern 2 reference consumer. The repository pins Sentinel Core tag `v0.3.1.0` at commit `300703b360a58fb4b73bf7675d31fe8cab4614cd`. Exact `0.3.1` Core packages are vendored beneath `.packages/SentinelCore/v0.3.1.0`, restored through the repository's mapped `NuGet.Config`, locked exactly, and packaged with Sentinel HUD. The consumed UI package identity is `MarshalTitan.SentinelCore.UI` version `0.3.1`; the published and vendored package SHA-256 is `e1a9ce4e1ce36042c0fcd53f4c23874d918640be10eef16c21f1cd436c6ba747`. The pinned source submodule remains available for documentation, identity verification and Core's UI tests. CI verifies the immutable source pin, tag, package identity/version, vendored/public package hashes and packaged `SentinelCore.UI.dll` assembly version before publishing.

Sentinel HUD consumes:

- configuration coordination and delayed/final saves;
- bounded diagnostics and changed/throttled state gates;
- safe lifecycle/disposal utilities;
- dynamic job/role metadata;
- Dalamud configuration/logging adapters;
- the canonical Sentinel Modern 2 custom window chrome, full-bleed style scope, unified application shell, icon rail, text-only secondary navigation, motion, ambient, glass-card, responsive settings-row, switch, status-pill, action-dock and paint primitives;
- the shared Classic palette and balanced ImGui style scopes;
- common identity/versioning.

The selected Core assemblies are packaged inside Sentinel HUD. Users do not install Sentinel Core separately, and Sentinel HUD has no runtime dependency on any other Sentinel plugin.

## Development

Requirements: .NET 10 and current Dalamud API 15 development files.

```powershell
git clone --recurse-submodules https://github.com/MarshalTitan/SentinelHUD.git
cd SentinelHUD
dotnet restore SentinelHUD.slnx --locked-mode -m:1
dotnet run --project tests/SentinelHUD.Core.Tests/SentinelHUD.Core.Tests.csproj -c Release
dotnet build src/SentinelHUD/SentinelHUD.csproj -c Release --no-restore
```

On Windows, place the current Dalamud development files under `%AppData%\XIVLauncher\addon\Hooks\dev`, or set `DALAMUD_HOME` to the directory containing `Dalamud.dll`.

## Architecture

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md). Live test steps are in [LIVE_TEST_CHECKLIST.md](LIVE_TEST_CHECKLIST.md).

## Screenshots

Screenshots will be added after the first in-game layout and colour pass.

## Known limitations

- Targeting Me Counter sees only current hard targets for enemy player actors presently loaded and resolvable by the client. It cannot see soft-target, mouseover, intent, queued/future actions or distant/unloaded enemies; conservative fallback classification may intentionally undercount rather than label an ally as hostile.
- FFXIV's native silhouette API has a fixed seven-colour palette. Custom chooses and explicitly reports the nearest real palette colour; it is not arbitrary RGB. White is unavailable and disables the outline rather than rendering the wrong colour. Native opacity/intensity is also unavailable.
- Exact White/arbitrary-RGB model silhouettes would require a separate depth/stencil render path that Dalamud does not currently expose as a supported high-level API; this release deliberately does not inject one.
- Generic native danger detection covers only currently casting hostile actions with a supported standard telegraph shape. Many encounter mechanics require maintained encounter scripts and are intentionally not guessed.
- Splatoon geometry IPC v1 does not classify all drawings as danger versus safe/informational. Unclassified geometry is ignored by default; the opt-in trust mode can produce false danger states.
- Ground Projected's downward terrain ray can be unavailable during loading or on unusual collision surfaces; that optional style falls back to the actor origin and Diagnostics reports it. Camera Facing does not use terrain collision.
- Both position-marker styles are Dalamud overlays without depth-buffer occlusion, so foreground terrain can occasionally cover incorrectly. Camera Facing intentionally keeps a stable screen-space radius for readability rather than shrinking with camera distance; Ground Projected retains natural perspective scaling and can flatten at shallow angles.
- Extended zoom changes an internal camera limit and can require maintenance after FFXIV patches. It defaults off, is isolated behind one service, validates camera state, and restores on disable/disposal.
- Sentinel HUD intentionally yields camera control when a known camera plugin is loaded; use one zoom controller at a time.
- Status display is intentionally a compact first-five summary; filtering and prioritization are future work.
- Some non-character objects do not expose meaningful HP, job, shield, status or cast data; unsupported fields are omitted safely.
- The native target supplement supports current combined and split stock target layouts and falls back to read-only root bounds if the expected gauge node is unavailable. A future FFXIV node-ID change may require maintenance; diagnostics exposes exactly which lookup failed.
- Focus Target's Target can only resolve actors currently exposed in the client object table. The row clears immediately when resolution fails, and click-to-target refuses actors that have vanished or are not currently targetable.
- Live native rendering, terrain collision, camera behavior, controller safety and full restart persistence require in-game testing because automated CI cannot launch FFXIV.


## 0.8.15.2 · Appearance

HUD module settings now use the window that opened them. In Prism or Hub, Obsidian rows, switches, sliders, dropdowns and headings work before HUD has opened. Modern 2 stays available. No player bars, visibility preferences or saved layouts change.
