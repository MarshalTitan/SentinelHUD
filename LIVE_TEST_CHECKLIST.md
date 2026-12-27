# Sentinel HUD 0.8.15.0 live checks

- [ ] Upgrade with custom colours, a disabled player module, locked positions, separate casts and custom layouts. With only HUD enabled, verify original settings and independent operation after restart.
- [ ] With Prism and HUD, cycle Automatic, Native FFXIV, Prism, Sentinel HUD and Combined on each actor, XP and cast group. Verify inline and separate casts never draw together for the same actor slot. Verify the XP strip can use its own owner. Check low HP, shields, curved layouts and text-only MP.
- [ ] With Hub enabled, edit colours, opacity, placement and size in all three windows. Verify changes appear without reopening. Confirm removing shared overrides restores legacy colours. Switch all existing themes including Liquid Crystal.
- [ ] Verify combat and duty visibility, native target labels, manual native hides, controller targeting, and status icons. With native priority enabled, place a panel over a visible gauge, lock, and check the displayed panel moves when space permits. Disable the gauge and confirm the saved anchor returns. Check CP and GP after changing jobs.
- [ ] With Profiles enabled, restore a saved profile and a backup, change jobs and switch character. Confirm independent saved appearance and layout associations. Unload Hub, Prism and HUD in different orders. Check that native controls retain their previous visibility.
- [ ] Observe framework timings, IPC counts and configuration file writes at idle and during colour drags, including with all editors closed.

# Sentinel HUD 0.8.13.0 live checks

- [ ] Select Prism / Liquid Crystal under Appearance with Prism disabled. Check the header, navigation, buttons and text. Confirm the bars keep their saved colours.
- [ ] Switch the global theme in Hub. Apply Liquid Crystal to HUD alone, minimize, restore and reload. Check the local override and bar choices persist.
- [ ] Link one bar with the native Liquid Crystal palette active. Change window themes and confirm the linked bar follows only the active Prism finish. Unlink and verify its saved colour returns.

# Sentinel HUD 0.8.12.0 live checks

- [ ] Upgrade a HUD with saved colours, layouts and custom opacities. Confirm XP and all three Prism links start off.
- [ ] In Player, turn on Show XP bar. Compare current and required XP with the game. Try a job switch, a synced duty and a capped job. Check the rested segment against the game.
- [ ] In Appearance, link HP, MP and XP independently. Switch Prism themes while the panels are visible, then disable and reload Prism. Check the saved colours return during the gap and after unlinking.
- [ ] Check standard and curved bars with shields and low HP. Verify target role colours, MP hidden or text-only modes, actor clicks and cast bars.
- [ ] Open a native window over part of the XP strip. Only the overlapping area should disappear with Respect Native Windows enabled.
- [ ] Restart with XP and two links enabled. Verify settings, character panels and layout switching.

# Sentinel HUD 0.8.9.2 - Live Test

## 0.8.9.2 Helper-canvas regression

Repeat the reported Achievements overlap with Respect Native Windows On: exposed lower arc/text/input must remain. Verify no-open-window HUD visibility, accepted bounds sources and ignored-helper reasons in Diagnostics. Saved settings stay intact. See [the focused live checks](docs/NATIVE_UI_OCCLUSION.md).

## 0.8.9.1 Native window layering

Run the complete overlapping-window, input, context-menu, edit-mode, viewport/scale and restart checklist in [docs/NATIVE_UI_OCCLUSION.md](docs/NATIVE_UI_OCCLUSION.md). Automated coverage does not replace actual FFXIV addon/control acceptance.

## 0.8.8.0 Encounter Colors and Sentinel Encounter Overlay

- [ ] Upgrade from 0.8.7.2 without deleting config. Confirm schema 15 and the normal schema-v14 backup. All old positions, styles, colors, marker/danger flags, cast preferences, currency/order, camera, convenience and configuration-window values persist. Native colors, shared palette and overlay default Off.
- [ ] Modern and Classic Encounter Awareness: open Encounter Colors/Shared Encounter Palette/Sentinel Encounter Overlay at narrow/medium/wide widths. RGBA/HEX edits, seven presets, toggles, slot pickers, sliders and scoped reset buttons remain reachable without overlap.
- [ ] With Splatoon disabled/uninstalled, enable native recoloring. With Chroma loaded, Sentinel reports Paused; disable Chroma to test the native writer. Missing native signatures/layouts must show Not Available and leave other HUD features usable without repeated errors.
- [ ] Set hostile Blue, intensity 1 and alpha 1; create a fresh enemy ground telegraph. Confirm Native status Ready/Active and the changed native tint/geometry. Existing omens from before enabling remain alone. Confirm unrelated spell/art effects retain their own rendering.
- [ ] Leave friendly recoloring Off and confirm supported friendly omens retain normal appearance. Enable it with Green; test a native friendly telegraph/ground-target preview. Note bespoke/persistent ability effects that use another rendering path.
- [ ] Enable cast transition with Red warning tint. Observe a supported single visible hostile cast blending Blue through Orange toward Red. Multiple simultaneous casts with the same omen/unknown links retain static hostile tint instead of borrowing unrelated progress. Test cast completion/cancel and target changes.
- [ ] Change color/intensity/alpha while a tracked omen is visible; test Off, HUD master Off, territory change, logout and unload. Native tint ownership must release cleanly. No stale pointer access, long-lived recolor or repeated exception is acceptable.
- [ ] Enable the shared palette; set every slot distinctly. Custom bindings retain custom colors until opted in. Select different slots for native hostile/friendly/warning and test circle/ring/line. Palette Off falls back to saved custom colors; editing a custom color/preset switches that binding to Custom.
- [ ] Opt the position marker into palette Safe/Danger. Confirm normal/unsafe colors while radius/style/opacity/modes and existing detection still work. Opt out and verify the old presets/custom colors. Player outline and actor HP/MP/cast colors remain independent.
- [ ] Without Splatoon, status is Splatoon Integration: Not Available; native colors and old HUD modules still work. With Splatoon loaded, status becomes Ready automatically; no HTTP server or extra renderer is required.
- [ ] Enable Sentinel Encounter Overlay. Draw player circle, target ring and target line. Check radius/opacity/thickness/labels, actor following, line X/Z/Y orientation/height, palette/custom colors and target changes/clear. Try all three simultaneously.
- [ ] Clear test elements, wait 15 seconds, disable overlay/HUD, change territory, log out and unload. Only Sentinel-owned elements disappear. Other Splatoon drawings stay intact. With trust-all geometry enabled, owned test circles must not feed back as danger-dot hazards.
- [ ] Disable/reload Splatoon during a test and reconnect. Status degrades/recovers without errors or crashes. Any remaining test lifetime is bounded; a HUD restart never restores transient test shapes.
- [ ] Check Standard and curved Player/Target, Focus/ToT, separate casts, click-through, marker/outline, currency, camera and existing awareness during combat. Confirm no new per-frame stalls. Reload/restart and verify all old/new settings, enabled choices and overrides persist.

Detailed setup, limitations, request API and source/ABI boundary: docs/ENCOUNTER_VISUALS.md.

## 0.8.7.2 lower arc text and target casts

- [ ] Update from 0.8.7.1 with existing configuration. Schema stays 14 and Curved bar text scale defaults 1x. Player/Target/cast/currency positions, dimensions, enabled states, colours and other options remain saved.
- [ ] Player: total HP upper outer-left, current HP lower outer-left, HP % lower inner-right. Target mirrors this on the right. MP values/percentages sit lower too. Test Auto and explicit orientations, narrow/wide modules, long values and shield/distance modes without overlaps.
- [ ] Hide maximum HP or choose Current Only: the upper total disappears, current HP remains lower, and MP respects its existing current/total option. No literal HP/MP labels appear. Confirm existing HP/MP colours and health gradients.
- [ ] Change Curved bar text scale between 0.5x, 1x and 2x on Player and Target independently. Current/total HP, HP %, MP values and MP % resize; arc height/thickness, names/levels and cast modules retain their own scales.
- [ ] Enable Separate Player cast bar AND Separate Target cast bar on their actor pages; leave visibility Always for the test. Unlock and place them apart. Target yourself and cast a heal with a cast time. Both modules show the same name/progress/percentage/remaining time, then disappear together on completion/cancel.
- [ ] Target another casting player, enemy and a casting NPC with valid game cast data. Target Cast shows that actor's cast rather than your own. Change targets, stop casting, clear target, and select a non-character object: stale casts must not remain.
- [ ] Independently disable either cast module, change visibility/fields, move/resize each, and test with its parent HP module disabled. Standard attached casts keep their saved behavior. Arc mode never attaches casts.
- [ ] Confirm smooth tubes, flat ends, shields, transparent empty/text space and direct-track targeting still work. Unlock/drag/resize and lock without drift.
- [ ] Reload and fully restart. Text scale, total visibility, arc/cast positions and all prior currency/settings changes persist.

## 0.8.7.1 currency search and right-edge layout

- [ ] Update from 0.8.7.0 without deleting configuration. Schema stays 14; every module position, arc option, cast setting, currency selection/order and appearance setting persists. Alignment initially stays Left.
- [ ] Open Currency Tracker in Modern and Classic. Search is visible at the top. Search for Mnemonics, Mathematics, Poetics, Gil and Wolf Marks; test mixed case, surrounding spaces, no matches and Clear search. Selecting a filtered entry preserves earlier selections and order.
- [ ] The tomestone choices include only Poetics, Mnemonics and Mathematics. No retired/exchange-only tomestones or Chocobo Training Manuals appear in search, the selected-order list or the HUD. If any were previously selected, Remove unavailable selections frees those selection slots.
- [ ] Enable Right alignment in Vertical mode. Icons form one column; values finish at the same right edge despite different digit counts/caps. Gain/spend currencies and confirm the column remains aligned.
- [ ] Use Move to right edge. Icons/values reach the content edge without the old empty padding. Test horizontal wrapping without reversed currency order, names/icons/caps on/off, scales and long full labels.
- [ ] Reduce module width below 180 px using settings and both editor edges. Verify the 64 px minimum, no clipped/overlapping text, a fixed opposite edge while resizing, and unchanged minimums/behavior for actor modules.
- [ ] Unlock, move and resize; lock without drift or gameplay input capture. Reload/restart and confirm alignment, width and position persist. Existing arcs, tight arc clicks and independent casts remain unchanged.

## 0.8.7.0 side arcs and Currency Tracker

- [ ] Update from 0.8.6.2 with the existing configuration. Confirm schema 14 and a schema-v13 backup. All older positions, dimensions, styles, colours, click preferences, casts, awareness, camera and compatibility settings persist. Currency Tracker defaults Off.
- [ ] Player Arc: HP/MP values sit on the outer-left side and percentages on the inner-right. Target mirrors them. Check Auto and explicit orientations at normal, narrow and enlarged sizes/scales.
- [ ] Test Current Only and Current/Total for both HP and MP; test Show/Hide resource percentages, independent HP field switches, Full/Compact numbers and unresolved actor previews. No literal HP/MP labels appear.
- [ ] Inspect smooth outer contours, subtle gloss/shading, clean flat caps, empty/partial/full fills, shields and normal/low opacity. Confirm static/hostile colours and health gradients remain readable in combat.
- [ ] Confirm locked text/empty space remains click-through and direct bar clicks/native menus work. Unlock, drag/resize both arcs and casts, then lock without drift. Standard Player/Target and Focus/ToT remain usable.
- [ ] Enable **HUD Elements > Currency Tracker** (Classic: Currency Tracker tab). Select Gil, Mnemonics, Bicolor Gemstones and Wolf Marks. Compare every displayed live amount with the game's Currency window.
- [ ] Verify the actual game icons and optional names. Toggle Show Caps; holding caps must match the game. Gil stays current-only. Company seals use the character's current rank cap for that company. Weekly tomestone earnings are not mistaken for the holding cap.
- [ ] Gain/spend currency; confirm updates within about half a second. Change selected currencies and move their Up/Down order; the visible order remains stable.
- [ ] Test compact/full, horizontal wrapping/vertical orientation, names/icons/caps toggles, Full/Compact number formatting and partial opacity. No entry overlaps or overflows the module width.
- [ ] Unlock and move the currency module near the screen bottom; resize width/entry height, adjust scale and numeric position, then lock. Gameplay stays click-through with no editor chrome.
- [ ] Log out/in or change characters. No previous character balance remains visible while the inventory is unavailable; missing values show -- rather than invented zeroes.
- [ ] Reload and fully restart. Arc text options and all currency selections, order, visibility, placement and appearance persist along with every pre-existing setting.

## 0.8.6.2 arc click regions and bottom readouts

- [ ] Update without deleting config. Schema stays 13; all style, colour, visibility, geometry, cast and Standard clickable-area preferences persist.
- [ ] Lock Player Arc and Target Arc. Hover/click directly on the visible HP/MP tracks: left-click still targets the represented actor; right-click still opens its native menu. No large rectangular hover outline appears.
- [ ] Click actors/objects through the empty middle, unused outer rectangle, names, HP/MP values and percentages. These areas must not intercept game input. Disable an MP bar and confirm its old track is also click-through.
- [ ] Repeat while moving the mouse directly from a bar into empty space. Check both arc sides, explicit orientation overrides and different sizes/scales.
- [ ] Change from a combatant to a non-character target such as Market Board. With no visible arc tracks, the previous target's track input regions must disappear.
- [ ] Unlock: full-module grab/edit regions return; move, horizontal/vertical resize and corner resize remain usable. Editing takes priority over actor clicks; locking removes editor chrome without drift.
- [ ] Player and Target HP values sit at the bottom outside; HP percentage sits at the bottom inside. Both sides mirror sensibly, wrap legibly and avoid bar geometry/each other.
- [ ] MP values sit below HP values. No literal HP or MP resource labels remain. Check current/max/percentage visibility switches and Full/Compact formatting, including unresolved-target previews.
- [ ] HP values and percentage retain HP colours/gradient; MP values retain MP colour. Check shields, flat ends, name/level visibility, distance and partial opacity.
- [ ] Standard Player/Target and Focus/ToT keep their prior presentation and Whole module/Header-only interaction choices. Native context menus remain usable.
- [ ] Player Cast/Target Cast still move and resize independently beneath the character, and show name/progress/percentage/remaining time normally.
- [ ] Reload and fully restart. Arc/cast positions, dimensions, colours, visibility and every existing setting remain saved.

## 0.8.6.1 arc refinement

- [ ] Update from 0.8.6.0 without deleting config; schema stays 13. Confirm Standard/Arc selections, mirror overrides, all positions/dimensions, colours, visibility and separate cast preferences remain saved.
- [ ] Player Standard and Target Standard retain their previous HP/MP/shield/cast presentation. Focus/ToT remain Standard.
- [ ] Player Arc and Target Arc mirror correctly in Auto; explicit Left/Right still work. Both HP and MP have flat horizontal top/bottom cuts rather than rounded tube ends.
- [ ] Check zero, partial and full HP/MP plus shield overlay/extension: fill boundaries also remain flat and tracks have no visible seams between slices.
- [ ] HP current/max/percentage text uses the same HP colour as the fill. Check custom Player HP, hostile red, friendly/neutral targets and Health-State Gradient at different HP levels.
- [ ] MP values use the configured MP colour; shield text/segments use Shield colour. Change each colour independently and check partial opacity.
- [ ] Name and level/job metadata stay grouped beside HP/MP readouts; target distance remains in that group. Check long names, narrow modules, Full/Compact numbers and larger UI scales for wrapping without overlap.
- [ ] Toggle individual HP, MP, name/level and shield fields; verify hidden readouts leave no awkward blank rows. Test an unresolved-target arc preview and a non-character target.
- [ ] Unlock: move and resize each arc, including vertical height/corners; lock/unlock repeatedly without drift. Locked mode has no editor chrome.
- [ ] Whole-module and header-only left-click targeting and right-click native menus still work with the integrated header. Editing keeps priority over actor actions.
- [ ] Move/resize Player Cast and Target Cast independently beneath the character. Check cast name, progress, percentage and remaining time; arcs never attach them.
- [ ] Reload and fully restart; styles, colours, arc/cast positions, dimensions and all other saved settings persist. Confirm Modern minimize/restore and Classic settings remain usable.

## 0.8.6.0 arcs and independent casts

- [ ] Update from 0.8.5.2 without deleting config. Confirm schema 13, the schema-v12 backup and all existing module positions, sizes, colours, interactions, awareness/camera settings and Modern minimize state. Standard remains selected; separate casts remain disabled.
- [ ] Player and Target Standard: verify the same HP/MP/shields, casts and clicks as before.
- [ ] Enable Curved / Arc on Player, then Target. Check mirrored Auto and explicit Left/Right, readable names/levels/HP/HP%/MP, Full/Compact values and long-name wrapping. Focus/ToT stay Standard.
- [ ] Verify friendly/hostile/custom colours, health-state gradient, MP modes, integrated blue shields and shield text, target distance and visibility conditions. Check zero/full HP, overflow shields and a non-character target.
- [ ] Unlock: drag each arc, resize width horizontally and height vertically/from corners, adjust thickness/scale numerically. Verify previews without a target. Lock/unlock repeatedly without drift; locked mode has no editor chrome.
- [ ] Confirm left-click targeting, header-only targeting and right-click native menus; input remains suspended while editing or over a native menu.
- [ ] Enable Separate Player cast bar. Move it beneath the character, resize it independently and test cast name/progress/percentage/remaining time. Moving/resizing either HP arc must not move this bar.
- [ ] Repeat with Separate Target cast bar; test interruption, completion and target changes. Idle gameplay hides casts; edit mode shows previews. Separate bars work with parent HP modules disabled.
- [ ] Return either actor to Standard. A separate cast replaces its attached cast without duplication; disabling the separate bar restores its saved Standard cast options.
- [ ] Set independent cast visibility/opacity/scale and confirm the bar remains readable near screen centre. Move both casts without overlapping each other.
- [ ] Test Player/Target pages in Modern and Classic at wide, medium and minimum useful widths. Restore/collapse the themed configuration header.
- [ ] Reload, then fully restart. Verify chosen styles, mirror overrides, arc dimensions, HP positions, independent cast positions/sizes/fields and all older settings persist. Change back to Standard and confirm it is still usable.

## 0.8.4.5 focused checks

- [ ] Update from 0.8.4.4 with the existing config. Diagnostics shows schema 12 and a schema-v11 backup; all actor, editor, colour, awareness, camera and convenience settings remain intact.
- [ ] Minimize in Modern. The same Sentinel Modern header remains visible, matching S Rank Sentinel; no native title strip appears.
- [ ] The icon, title, status, page context and Expand/Close controls remain readable. Settings, secondary categories and the Appearance action dock are hidden.
- [ ] Expand using the same header button; the prior full size, position and current page return. Repeat at wide, medium and minimum sizes and your normal UI scale.
- [ ] Drag unused minimized header space, then expand. The moved position and original full dimensions remain.
- [ ] Restore through `/shud` and Dalamud Open Config. Close while minimized and reopen. Reload the plugin while minimized, then expand; it remembers the full size.
- [ ] Check keyboard/controller activation of the focused Expand/Close controls and Classic's native collapse/restore. HUD overlays continue running while configuration is minimized.

## 0.8.4.4 focused checks

Historical checks for the superseded native-strip implementation. Use the 0.8.4.5 checks above for current minimize behavior.

- [ ] Update from 0.8.4.3 without deleting configuration; verify 0.8.4.4 and existing customized settings.
- [ ] Click the Modern header's minimize button. Only a compact native title strip remains; HUD overlays continue running.
- [ ] Restore using its triangle or double-click its title. The single Modern header returns with the same window size and position and selected page.
- [ ] Repeat minimize/restore several times at your normal UI scale and at the minimum useful window size.
- [ ] Drag the minimized strip, then restore. The restored window stays at the new position and keeps its previous size.
- [ ] Minimize and reopen through `/shud`, then through Dalamud Open Config. Each expands instead of closing the minimized window.
- [ ] Close the minimized strip, reopen, and verify the expanded Modern shell and unchanged configuration. Check the Classic theme's native collapse/restore too.

## 0.8.4.3 focused checks

- [ ] Update from 0.8.4.2 without deleting configuration. Verify the version is 0.8.4.3 and the customized positions, widths, heights, colours and feature switches remain unchanged after a full client restart.
- [ ] At 100% Dalamud UI scale, check wide (1440 × 900), medium (920 × 720) and minimum (720 × 560) configuration sizes. Repeat at your normal UI scale.
- [ ] Visit General, every HUD page and Layout, both Awareness pages, Camera, Questing / Convenience, Appearance, Diagnostics and Plugins. Wrapped descriptions and long labels remain fully visible; later rows move down; controls stay inside their columns.
- [ ] In Encounter Awareness, inspect **Treat unclassified visible Splatoon geometry as danger** without enabling it. Its label must wrap clear of its On/Off switch.
- [ ] In Appearance, **Target / Focus / ToT HP colour mode** wraps without drawing over the combo. The fixed Classic action dock and all navigation remain usable.
- [ ] In Camera and Layout, paired action buttons move to separate lines when needed. Long individual action labels fit inside the content region.
- [ ] Plugins lists exactly S Rank Sentinel, Classy Sentinel, Sentinel Relay and Sentinel Profiles. Versions reflect the installed plugins. Disabled entries remain distinct and neutral; absent companions never become dependency errors.
- [ ] Close/reopen configuration and change one companion's enabled state through Dalamud. The Plugins page refreshes within three seconds without HUD actions, installing or enabling companions itself.
- [ ] Confirm click-to-target, Focus Target's Target, native right-click menus, cast/shield bars and lock/unlock without drift. Existing camera, marker, threat-counter and convenience behavior should match 0.8.4.2.


## Startup and configuration migration

- [ ] Update Sentinel HUD from the Sentinel custom repository without deleting the existing configuration.
- [ ] Existing module positions, widths, scale, bar heights, colours, field toggles, visibility modes, HP/MP/shield/cast settings, Awareness settings, marker radius/opacity, camera settings and native-target offsets remain intact.
- [ ] Diagnostics reports configuration schema 12 and, when upgrading schema 11, shows a one-time `SentinelHUD.schema-v11.backup.json` path.
- [ ] Reload again and confirm the schema backup is not replaced or multiplied.
- [ ] `/shud` opens and closes configuration.
- [ ] Modern mode has no native `Sentinel HUD Configuration` title strip above the application header, including while minimized.
- [ ] The custom header collapse and close controls work; `/shud` or Dalamud reopening expands a collapsed window successfully.

## Sentinel Modern 2

- [ ] `/shud` opens in Sentinel Modern 2 after updating from 0.8.3.3 without asking you to reselect the theme.
- [ ] Confirm the midnight-navy canvas, electric-blue accents and violet/teal ambient rings are visible and restrained rather than distracting.
- [ ] Confirm the primary icon rail uses recognizable crisp icons rather than letters, remains fixed on the far left and exposes General, HUD, Awareness, Systems, Plugins, Appearance and Diagnostics through its tooltips.
- [ ] Confirm HUD's secondary sidebar opens Player, Target, Focus Target, Target-of-Target and Layout.
- [ ] Confirm Awareness's secondary sidebar opens Personal Awareness and Encounter Awareness.
- [ ] Confirm Systems' secondary sidebar opens Camera and Questing / Convenience.
- [ ] Confirm secondary categories are text-only with no `P/T/F/2/L/A/E/C/Q` letter placeholders.
- [ ] Confirm General, Plugins, Appearance and Diagnostics do not show a redundant secondary sidebar.
- [ ] Confirm the compact header has no internal scrollbar and shows icon, `Sentinel HUD`, status pill, page context, collapse and close controls on one row.
- [ ] Drag unused space in the custom header; confirm the complete configuration window moves and its new position survives reopen/restart.
- [ ] Confirm the header, rail, optional sidebar and content read as one continuous surface without heavy boxed pane divisions.
- [ ] Confirm every page title and its short explanation appear only in the right content area.
- [ ] Confirm General uses compact Core glass settings rows without a fixed-height outer card.
- [ ] Confirm General has one Lock HUD switch and no duplicate lower Unlock HUD button.
- [ ] Confirm Appearance opens directly at Bar Colours without a redundant Configuration Window section.
- [ ] Confirm page changes use a subtle fade/slide and the rail selection indicator interpolates smoothly.
- [ ] Enable Dalamud reduced motion; confirm page/rail changes become immediate and ambient movement becomes static without changing inputs.
- [ ] Toggle several modern switches and confirm each changes only its labelled setting.
- [ ] Confirm combos, sliders, colour pickers, collapsible sections and buttons remain readable and functional.
- [ ] Narrow the window and test at 1.25/1.5 UI scale; confirm long labels/descriptions wrap and controls stack below them before any overlap occurs.
- [ ] Unlock and lock the HUD; confirm the header status changes between `EDIT MODE` and `HUD LOCKED` without moving any HUD module.
- [ ] At UI scales 1.0, 1.25 and 1.5, resize to the minimum and substantially enlarge the window; confirm header, rail, secondary sidebar and Appearance action dock remain fixed while content alone scrolls.
- [ ] Confirm navigation never moves between the page heading and its settings and page content never overlaps the Appearance action dock.
- [ ] Collapse from the custom header, reopen through `/shud`, and confirm the same saved size/position returns without an empty native-title strip.
- [ ] Open Appearance, click its single `Use Classic Theme` action and confirm the original tab layout returns without changing gameplay or layout settings.
- [ ] Use the compact Classic-header action and confirm Sentinel Modern returns immediately.
- [ ] Reload the plugin and restart FFXIV; confirm the selected configuration theme persists.
- [ ] Confirm all pre-update module positions, sizes, colours and gameplay settings remain unchanged.

## Sentinel ecosystem Plugins page

- [ ] Open Plugins from the plug icon in the primary rail; confirm the page matches the Sentinel Modern surface, typography, cards and status pills.
- [ ] Confirm the summary counts installed, enabled, disabled and absent companions accurately without any `Required` warning.
- [ ] With S Rank Sentinel enabled, confirm its card reports **Enabled** and shows the installed version.
- [ ] Disable S Rank Sentinel through Dalamud; confirm the card changes to **Installed · Disabled** rather than **Not Installed**.
- [ ] Re-enable it and confirm the status returns to **Enabled** without restarting Sentinel HUD.
- [ ] Confirm an uninstalled listed companion reports **Not Installed**.
- [ ] Repeat status checks for Classy Sentinel, Sentinel Relay and Sentinel Profiles where installed.
- [ ] Confirm Sentinel HUD, SentinelCore and MINION Frontline Sentinel do not appear as companion cards.
- [ ] Confirm Sentinel HUD modules and all other features work normally with every companion missing or disabled.

## Responsive configuration text

- [ ] At a wide configuration width, confirm setting rows remain compact and each control stays in its reserved right column.
- [ ] Narrow to approximately the attached medium-width example; confirm the General interaction description wraps and the row grows instead of clipping its second line.
- [ ] Resize to the minimum supported width; confirm controls stack below wording where needed and remain usable.
- [ ] Audit General, Player, Target, Focus Target, Target-of-Target, Awareness, Encounter Awareness, Camera, Questing / Convenience, Appearance, Layout, Diagnostics and Plugins.
- [ ] Confirm long descriptions and muted runtime/helper text wrap naturally, move later content downward and never render under a slider, combo, colour control, switch or status pill.
- [ ] Confirm Plugins cards grow for wrapped descriptions/version text without horizontal overflow.
- [ ] Repeat at Dalamud UI scales 1.0, 1.25 and 1.5; confirm header and rail remain fixed while page content scrolls independently when necessary.

## Targeting Me Counter

- [ ] In PvE and outside a PvP duty, the counter remains inactive and Diagnostics explains why.
- [ ] In Frontline Only mode, enter Frontline and confirm the counter activates; enter another PvP duty and confirm it remains inactive.
- [ ] In All PvP Duties mode, confirm the counter activates in supported non-Frontline PvP.
- [ ] With no enemy hard-targeting the local player, Hide When Zero hides the counter; disabling it displays a normal-colour `0`.
- [ ] Have one enemy player hard-target the local player; the count becomes `1` promptly.
- [ ] Have several enemies hard-target the local player; the count matches the visible current hard targeters and warning colour changes at the documented threat levels.
- [ ] Enemy soft target, mouseover or nearby presence alone does not increment the count.
- [ ] Show Jobs lists each observed targeter's current job abbreviation without changing the count.
- [ ] Show Targeter Details lists current name/job/distance rows and removes them immediately when the targeter changes target or disappears.
- [ ] In Frontline, Diagnostics reports a local Battalion of 0, 1 or 2 and `BattalionTeam` as authoritative; same-Battalion allies never count and other valid Battalions can count.
- [ ] If Battalion classification is unavailable, Diagnostics reports the conservative hostile fallback; party, alliance and roster allies are still excluded.
- [ ] A dead, untargetable, despawned or out-of-object-table actor is removed without a stale row or count.
- [ ] Local death, logout, zone change and duty exit clear the snapshot safely.
- [ ] Unlock, drag and horizontally resize the counter; lock it and confirm no drift.
- [ ] Adjust scale, width, opacity, number/job/detail sizes and warning colours; reload and restart FFXIV and confirm persistence.
- [ ] Enable existing HUD, Awareness, Camera, Encounter and Convenience systems and confirm the counter remains independent.
- [ ] Run without PvP Sentinel installed; the counter works. Do not install the retired Frontline plugin; awareness remains independent.
- [ ] Diagnostics shows PvP mode, classification source, observed players/enemies, nearby enemies/allies, target count, threat level and a bounded targeter list without frame-by-frame log spam.

## Position Marker

- [ ] Off hides the marker immediately.
- [ ] Always shows the marker while logged in.
- [ ] Combat Only appears on entering combat and disappears afterward.
- [ ] Duty Only appears only while bound by duty.
- [ ] Marker and Self Highlight modes remain independent.
- [ ] Yellow, Green, Blue and White display correctly.
- [ ] Custom opens the colour picker and persists its colour.
- [ ] In Camera Facing, set size to 0.01, 0.02, 0.03, 0.04, 0.05 and 0.06; confirm each remains compact and selectable.
- [ ] In Ground Projected, confirm those values retain their yalm-radius meaning.
- [ ] Camera Facing is selected after update and remains tied to the exact actor world origin while walking, running and animating.
- [ ] Stand on an upper platform above another walkable floor; Camera Facing remains on the upper level and does not snap to the floor below.
- [ ] Fly upward on a mount; Camera Facing follows the actor vertically instead of remaining on the terrain below.
- [ ] Tilt the camera to a shallow angle; Camera Facing remains circular and does not collapse into a line.
- [ ] Zoom out normally and with Extended Zoom; Camera Facing remains readable and centred without drift.
- [ ] Switch to Ground Projected; the original terrain-plane disc remains available and follows perspective.
- [ ] Switch repeatedly between both styles; position, visibility, colour, radius, opacity, border and danger settings remain unchanged.
- [ ] Reload the plugin and restart FFXIV; the selected style persists.
- [ ] Mount/dismount and test slopes or uneven ground.
- [ ] Enabling the thin border does not increase the marker's outside radius.
- [ ] Border Thickness remains subtle and is drawn inward.

## Position Marker Danger

- [ ] Enable Encounter Awareness and **Change Position Marker colour when unsafe**.
- [ ] The marker uses its normal configured colour while safe.
- [ ] Stand inside a supported currently casting hostile telegraph; the exact-position dot changes to the configured Danger colour.
- [ ] Move the actor origin outside the hazard; the normal colour returns immediately.
- [ ] Test Red, Orange, Yellow and a visibly different Custom danger colour.
- [ ] Character animation/model movement does not change the danger result when the actor origin stays still.
- [ ] Disabling Player Danger leaves the marker at its normal colour even while a provider reports danger.

## Encounter Awareness

- [ ] With General disabled, Diagnostics reports no active hazards and the marker never changes colour.
- [ ] Enable Native Detection and test a standard visible hostile circle/cone/line where practical.
- [ ] Unsupported or scripted mechanics do not create guessed/stale hazards.
- [ ] Diagnostics reports Native provider status, territory, hazard count and current unsafe state without log spam.
- [ ] Without Splatoon installed, enabling its provider reports Not Installed and the rest of Sentinel HUD works normally.
- [ ] With Splatoon installed, Diagnostics reports Installed/Connected without requiring a hard dependency.
- [ ] With the default fail-closed setting, unclassified Splatoon drawings do not change the marker.
- [ ] Opt in to treating unclassified visible Splatoon geometry as danger and verify the warning and marker response; remember that safe-zone artwork can also be classified as danger in this mode.
- [ ] Change zone/duty and confirm cached hazards clear immediately.

## Integrated Shield

- [ ] Select Off, Text Only, Bar Only and Bar + Text.
- [ ] Gain a shield and confirm a blue portion appears inside the HP bar.
- [ ] Shield amount and segment update correctly as the shield changes.
- [ ] Shield disappearing restores the normal HP appearance.
- [ ] At full HP, the blue segment overlays the rightmost proportional part of the HP bar.
- [ ] Below full HP, shield first extends from the current HP endpoint into empty space.
- [ ] A shield larger than the empty space uses extension plus rightmost overlay without leaving the bar.
- [ ] Player, target and focus-target shield settings remain independent.

## Module width, height and persistence

- [ ] Make the Player panel wider.
- [ ] Make the Target panel wider.
- [ ] Make the Focus Target panel wider.
- [ ] Make the Target-of-Target panel wider.
- [ ] Text and icons remain normal and are not horizontally stretched.
- [ ] HP and cast bars fill the selected width.
- [ ] Test thin and thicker Bar Height values.
- [ ] Test Left, Center and Right HP/cast text alignment.
- [ ] Test Full and Compact HP number formatting.
- [ ] Width, bar height, alignment and number format survive plugin reload.
- [ ] Widths and all appearance settings survive a complete game restart.
- [ ] Copy selected appearance updates other modules without copying information visibility toggles.

## Lock/unlock drift and alignment

- [ ] Place Player and Target panels on exactly the same horizontal line.
- [ ] Unlock the HUD, then lock it without moving either panel.
- [ ] Repeat unlock → lock at least five times; neither panel moves or accumulates downward drift.
- [ ] Unlock, move both panels, lock, and confirm their visible module bodies remain aligned.
- [ ] Reload Sentinel HUD and confirm exact alignment persists.
- [ ] Restart FFXIV and confirm exact alignment persists.

## MP bar

- [ ] Player MP supports Off, Text Only, Bar Only and Bar + Text.
- [ ] Player MP text and bar align correctly and use the expected blue MP colour.
- [ ] Target and Focus Target MP modes render for actors that expose meaningful maximum MP.
- [ ] Actors without meaningful MP do not leave an empty bar or blank gap.
- [ ] Module Width changes the MP bar length without stretching its text.
- [ ] Bar Height, Full/Compact number mode and Left/Center/Right alignment apply to MP bars.
- [ ] MP modes and colour persist through plugin reload and complete game restart.

## HP colour mode

- [ ] Player Static / Role-Based mode still uses the configured player HP colour.
- [ ] Target Static / Role-Based mode keeps hostile targets red and friendly targets non-red.
- [ ] Enable Player Health-State Gradient and confirm near-full HP is green.
- [ ] Around 60–50% HP, confirm the bar transitions smoothly through yellow.
- [ ] At 35% HP and below, confirm the bar is red.
- [ ] Enable Target / Focus / ToT Health-State Gradient and confirm hostile targets follow health state instead of remaining fixed red.
- [ ] Player and Target colour modes remain independent and persist after restart.

## Compact Header

- [ ] Player name, job and level appear compactly on one line when width permits.
- [ ] A player-character target shows applicable job and level.
- [ ] An NPC target shows applicable name/level without an invented job.
- [ ] Narrow widths move metadata cleanly to another line rather than overlapping.

## Native Target HP Overlay

- [ ] Off hides the supplement.
- [ ] Always shows exact HP beneath/near the stock target HUD when a valid target exists.
- [ ] Combat Only appears and disappears with combat.
- [ ] Test Current / Maximum, Percentage and combined formats.
- [ ] Test Full and Compact number formatting.
- [ ] Adjust X/Y offsets.
- [ ] Move the stock FFXIV Target HUD element in HUD Layout and confirm the overlay follows.
- [ ] Test the normal combined Target Info layout.
- [ ] Test the separated Target Info layout; exact HP anchors to the visible Main Target HP bar.
- [ ] Diagnostics identifies the detected layout/addon, HP-gauge or root anchor source, screen position/size and visibility state.
- [ ] Enter and leave combat in Combat Only mode.
- [ ] Change targets and confirm values update.
- [ ] Clear the target and confirm the overlay disappears.
- [ ] No stale overlay remains after clearing or changing target.
- [ ] Hide the FFXIV UI and confirm the supplement disappears.

## Player Cast Bar

- [ ] Cast a spell with a cast time and confirm the cast name appears.
- [ ] The cast bar advances smoothly and obeys Player width, scale, bar height and text alignment.
- [ ] Cast percentage updates through completion.
- [ ] Enable remaining time and confirm it counts down accurately.
- [ ] Independently disable name, bar, percentage and remaining time.
- [ ] Interrupt or cancel a cast and confirm the row disappears immediately.
- [ ] Finish a cast and confirm no permanent empty row remains.

## Focus Target's Target

- [ ] Set another player as Focus Target and have them target an enemy.
- [ ] Their target's configured name, HP, HP %, job and level fields appear when applicable.
- [ ] Have the Focus Target change targets; Sentinel updates without retaining the previous actor.
- [ ] Have the Focus Target clear target; the row disappears without stale information.
- [ ] Focus an enemy that targets the player and confirm its target resolves when exposed by the client.
- [ ] NPCs do not receive a fabricated player job.
- [ ] Specific regression: Focus Target `Rocky Bear`, have Rocky Bear target `Market Board`, click `Target: Market Board`, and confirm Market Board becomes the normal hard target while Rocky Bear remains the Focus Target.
- [ ] Have the Focus Target switch between a player, enemy, NPC and targetable world object; each currently displayed entry targets where FFXIV permits it.
- [ ] Change or clear the Focus Target's target immediately before clicking; stale text clears/updates and no old object is targeted.

## Module targeting

- [ ] Lock the HUD and click Player; the normal hard target becomes the local player.
- [ ] Click Target; it reselects the actor currently represented by that module.
- [ ] Click Target-of-Target; the normal hard target becomes that represented actor.
- [ ] Click Focus Target; the focus actor becomes the normal hard target.
- [ ] Focus a player, let them target an enemy, and click the Focus Target's Target row; that child actor—not the parent focus actor—is targeted.
- [ ] Change the Focus Target's target and repeat; the newly resolved actor is targeted.
- [ ] Whole module mode accepts clicks across the visible panel and shows subtle hover feedback.
- [ ] Header / name only mode accepts clicks only over the header/name region.
- [ ] Disable Click to Target independently on every module; each disabled region becomes mouse-pass-through.
- [ ] Normal world/FFXIV UI mouse interaction works everywhere outside enabled visible regions.
- [ ] Unlock the HUD; all click-to-target actions stop and clicks edit the layout instead.
- [ ] Let an actor leave the object table before clicking; targeting fails safely and Diagnostics explains the result.

## Right-click native actor context menus

- [ ] Lock the HUD and right-click Player; an FFXIV-built actor context menu opens.
- [ ] Right-click another player represented by Target and verify only currently valid game actions appear.
- [ ] Right-click Target-of-Target and Focus Target.
- [ ] Right-click Focus Target's Target; the child actor receives the menu, not the focus parent.
- [ ] NPC/enemy actors do not receive player-only options such as Send Tell or Friend Request.
- [ ] Existing left-click targeting still works independently.
- [ ] Disable **Right-click native context menu** on a module; right-click becomes pass-through there.
- [ ] Select Header / name only; transparent space outside that region remains pass-through.
- [ ] Unlock the HUD; neither left-click targeting nor right-click menus fire while moving/resizing.
- [ ] Change/clear an actor before interacting; no stale actor menu opens.
- [ ] The originating module remains continuously visible with its HP/MP/cast bars unchanged.
- [ ] The native menu opens adjacent to the module and remains completely readable.
- [ ] Select an option and confirm normal menu input works without Sentinel stealing the click.
- [ ] Dismiss the menu by clicking outside; the continuously visible module remains in exactly the same position and size.
- [ ] Repeat from Player, Target, Target-of-Target, Focus Target and Focus Target's Target.
- [ ] After the menu closes, left-click actor targeting still works normally.
- [ ] Unlock the HUD and confirm normal editing still takes precedence without opening an actor menu.

## Visual editor and full drag resize

- [ ] Unlock the HUD; subtle borders, labels and edge/corner resize grips appear without title bars.
- [ ] Drag Player and Target by their module bodies.
- [ ] Drag left/right edges to resize width.
- [ ] Drag top/bottom edges to resize bar height and compact row geometry.
- [ ] Drag each corner to change width and bar height together.
- [ ] Resize Player, Target, Focus Target and Target-of-Target.
- [ ] Bars reflow to the new width; fonts and icons are not stretched.
- [ ] Vertical resizing changes HP/MP/cast bar height without scaling fonts.
- [ ] Precision Module Width and Bar Height sliders reflect mouse-resized values.
- [ ] Lock the HUD; all editor chrome disappears and the exact visual origins remain unchanged.
- [ ] Repeat unlock → lock at least five times; no panel drifts in any direction.
- [ ] Reload the plugin and restart FFXIV; positions and mouse-resized widths persist.

## Target and bar colours

- [ ] A hostile/enemy target HP bar is red.
- [ ] Friendly player/party/alliance targets are not incorrectly red.
- [ ] Neutral/noncombat targets use the neutral colour.
- [ ] Player HP uses the configured player colour.
- [ ] Shield uses the configured blue default colour.
- [ ] Appearance colour edits persist after restart.

## Module visibility and mouse behavior

- [ ] Test Always, Combat Only, Duty Only and Combat or Duty on each module.
- [ ] Disabled modules remain disabled.
- [ ] Unlocking temporarily exposes enabled modules/placeholders for editing.
- [ ] `/shud unlock` allows every module to drag and resize from its right edge.
- [ ] `/shud lock` removes editor borders/grips and prevents accidental movement.
- [ ] Locked panels intercept only explicitly enabled click-to-target regions.
- [ ] Positions survive plugin reload and complete game restart.
- [ ] Resolution/window changes keep modules reachable.

## Self Highlight and camera regression

- [ ] Native Self Highlight still follows the character silhouette with no geometric construction lines.
- [ ] Select Yellow; the silhouette is yellow.
- [ ] Select Green; the silhouette is green.
- [ ] Select Blue; the silhouette is blue.
- [ ] Select Custom black, orange and pink/purple; the UI reports the actual closest native palette colour and persists the picker value.
- [ ] Selecting White leaves the outline off with an explicit unsupported warning; it never silently renders Yellow.
- [ ] Custom never claims arbitrary-RGB accuracy when the applied native palette entry differs.
- [ ] Hard, mouseover, controller, tab, interaction and action targeting remain normal.
- [ ] Self Highlight survives zone changes and disappears when disabled.
- [ ] Extended Zoom still exceeds the normal limit when enabled.
- [ ] Set a clearly extended current zoom, die, and confirm the same distance is restored instead of remaining at FFXIV's stock death zoom.
- [ ] Respawn and confirm the pre-death current zoom remains restored while the configured maximum is unchanged.
- [ ] Manually adjust zoom after the death transition and confirm Sentinel does not continuously fight the new input.
- [ ] Disabling/reloading Sentinel HUD restores normal camera limits.
- [ ] First person, duty transitions, cutscenes and GPose remain safe.
- [ ] A known camera plugin conflict causes Sentinel HUD to yield.

## Prevent AFK Disconnect

- [ ] Default is Off and Diagnostics reports Off.
- [ ] Enable it while logged in; Diagnostics reports Active after the first update cycle.
- [ ] Keyboard, mouse and controller input remain normal; no movement, chat or visible key presses occur.
- [ ] Change zones and confirm the service resumes cleanly.
- [ ] Disable and re-enable it; normal timer accumulation resumes while disabled.
- [ ] Reload/unload Sentinel HUD with it enabled; disposal is clean and no background worker remains.

## Skip Dialogue

- [ ] Leave Skip Dialogue Off and confirm ordinary dialogue remains fully manual.
- [ ] Enable Skip Dialogue and confirm ordinary NPC/quest `Talk` text advances.
- [ ] Reach a multiple-response dialogue prompt; Sentinel pauses and waits for manual input.
- [ ] Reach a Yes/No prompt; Sentinel does not choose either answer.
- [ ] Close/end dialogue and confirm automation stops without interacting with gameplay UI.
- [ ] Open a quest reward window with Reward Selection set to Manual; dialogue skipping does not select or confirm a reward.

## Skip Cutscenes

- [ ] Leave Skip Cutscenes Off and confirm cutscenes retain normal manual behavior.
- [ ] Enable it, start an FC submarine/voyage cutscene and confirm the list-style `Skip cutscene? / Yes. / No.` prompt is answered with Yes automatically.
- [ ] Confirm the submarine interaction resumes normally after the cutscene closes.
- [ ] Enter another normally skippable cutscene; FFXIV's skip flow is requested and confirmed.
- [ ] Enter an unskippable/protected cutscene; Sentinel leaves it playing and Diagnostics reports that the game did not permit skipping.
- [ ] After a skipped cutscene, open an unrelated Yes/No prompt and confirm Sentinel does not answer it.
- [ ] Manually dismiss/cancel a skip prompt before Sentinel confirms it where practical; confirm no later unrelated prompt is accepted.
- [ ] Turn Skip Cutscenes Off while a request is pending; confirm pending state clears and subsequent cutscenes behave normally.
- [ ] With AutoRetainer disabled, deploy an FC submarine and confirm `Skip cutscene?` is accepted without a crash.
- [ ] With AutoRetainer enabled and its skipper active, repeat once; confirm whichever plugin acts first closes the prompt and Sentinel fails closed without a crash or unrelated confirmation.
- [ ] After a submarine cutscene, open an unrelated SelectString or Yes/No prompt and confirm Sentinel does not select it.
- [ ] Change territory or log out while pending where practical; confirm pending state clears.
- [ ] In Diagnostics, confirm the progression reports skip request, waiting, detected addon, Yes selected and completion without frame-by-frame log spam.
- [ ] Finish or leave the cutscene and confirm the service resets cleanly for the next one.

## Quest Rewards — Manual

- [ ] Set Quest Reward Selection to Manual and open a choose-one reward screen.
- [ ] Sentinel makes no selection and does not click Complete.
- [ ] Guaranteed EXP, gil, items and unlocks remain unaffected.

## Quest Rewards — First Reward

- [ ] Open a reward screen with multiple selectable choices.
- [ ] The first selectable reward is selected.
- [ ] The quest completes through the enabled Complete button.
- [ ] Change/close the reward window during the flow and confirm no stale action reaches a later window.

## Quest Rewards — Current Job

- [ ] On WAR, open a reward with tank/WAR-compatible equipment; the appropriate item is selected.
- [ ] Change to another combat job and confirm the compatible reward changes.
- [ ] Test shared role gear and confirm it is recognized from ClassJobCategory data.
- [ ] Test a crafting or gathering job with applicable gear where practical.
- [ ] When two compatible rewards exist, confirm narrower job/role compatibility wins, then higher item level, then first source order.
- [ ] When no compatible equipment exists, the first selectable reward is used and Diagnostics reports `No Job Match -> First Reward`.

## Quest Rewards — Allagan Piece

- [ ] With an Allagan Piece offered, confirm it is selected by stable item data rather than localized display text.
- [ ] If multiple supported pieces are offered, confirm the greatest `vendor value × quantity` wins.
- [ ] With no Allagan Piece offered, the first selectable reward is used and Diagnostics reports `No Allagan Piece -> First Reward`.
- [ ] Confirm the selected reward name/ID, current job, window detection and selection reason appear in Diagnostics without frame-by-frame log spam.

## Cleanup and diagnostics

- [ ] Logging out and back in recovers all enabled features.
- [ ] Entering/exiting duties and PvP does not break the HUD.
- [ ] Disabling Sentinel HUD removes panels, native-target text, silhouette and marker and restores camera limits.
- [ ] Diagnostics reports module visibility, target/focus/Focus-ToT resolution, actor menu result, highlight state, marker mode/projection/danger, encounter providers, native-target variants/anchor, camera and Anti-AFK state without frame-by-frame spam.
