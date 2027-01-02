# Project report

Ongoing record of completed bug fixes, new features, and meaningful improvements.
Dates use Asia/Tokyo.

## Bug fixes

- **2026-10-26 — Fixed camera switching.** Corrected obstacle recovery that could hold the rendered camera near the previous view; changed the alleyway and another moving zone to fixed views. Equal-priority overlapping zones now select the most recently entered zone, selected cameras are enabled automatically, and follow-camera control stops while a fixed zone is active. Fixed views cut instantly; aiming keeps smooth transitions. Verification reported in **Add shaders to the game**: Unity Play-mode checks passed at 42 sampled positions across eight zones, plus aiming transitions. Scene saved. The dead-body story sequence intentionally overrides exploration near the body.
- **2026-10-13 — Tree-rendering performance correction prepared.** Queued restoration of the previous tree rendering after an earlier warning repair extended full-detail visibility. Compilation passed; application in the editor and FPS improvement were not confirmed. Source: **Add more game features**.

## New features and improvements

- **2026-10-26 — Health shown through screen redness.** Replaced the HP number and bar with a red tint that strengthens as health drops, fades after health pickups, and clears at full health. File: `Assets/_Scripts/Systems/SurvivalHUD.cs`. Compilation passed; Play-mode appearance was not verified in that chat. Source: **Add more game features**.
- **2026-10-26 — Camera diagnostics and repair tools.** Added alleyway diagnostics, a fixed-alleyway reframing option, and camera-zone validation tools. Compilation reported successful. Source: **Add shaders to the game**.
- **2026-10-26 — Asset and script cleanup audits.** Created reports in `CleanupAudit/` identifying likely unused assets and tracing script usage. Static inspection only; no assets or scripts deleted and no build/play test performed for the audits. Source: **Troubleshoot ground painting**.
- **2026-10-16 — Exploration camera system.** Added follow behavior outside zones, fixed viewpoints, a moving-camera example, smooth blends, delayed exits, and shoulder-aim priority. Compilation passed; scene setup was queued and in-game framing remained unverified at that point. Source: **Add more game features**.
- **2026-10-12 — Japanese localization prepared.** Added Japanese UI, prompts, dialogue, and font setup. Compilation passed; automatic editor setup and in-game display still required confirmation. Source: **Add more game features**.

## Known issues from reviews

- **2026-10-22 — Rising cinematic shot setup.** Review found the shot in Follow mode, cinematic zones disabled, and Approach Marker progress unsuitable for the intended entrance-to-exit rise. No changes were made in that review. Runtime and editor compilation passed; motion and timing remained unverified because automated testing stalled during license initialization. Source: **Add more game features**. Later fixed-zone changes may supersede parts of this setup; recheck before treating it as a current bug.

## Reporting notes

- Tracking started on 2026-10-26.
- Initial partial backfill on 2026-10-26 covers recent turns from **Add more game features**, **Add shaders to the game**, and **Troubleshoot ground painting**. Older pages and the portfolio chat remain to be reviewed; this is not yet a complete history.
- Verification above is attributed to the source chats; these checks were not rerun while compiling this report.
- For each entry, include the date, what changed, affected files, and verification where available. Replace the empty-section placeholder when adding the first entry.

## 2026-10-27 — Rigged dog enemy

- Replaced the static dog in `MainGame` with a reusable enemy prefab using the existing dog model and material. Added an editable 21-bone quadruped skeleton, skin weights for 5,261 vertices, and idle, walk, run, bite, hurt, and death animations. The Unity prefab and mesh asset contain the rig; the original FBX remains the source model.
- Added 40 HP, a 15-damage bite with a dodgeable windup, bullet damage through the existing projectile system, hit reactions that interrupt attacks, and death that disables navigation/collisions before the body sinks away.
- Added random roaming around the spawn point, pauses between walks, sight and movement-based hearing, NavMesh pursuit, last-known-position memory, a territory limit, complete-path checks, and patrol recovery. The dog uses the existing agent-type-0 NavMesh; no navigation surface or bake was changed. Testing caught and corrected a patrol arrival-distance mismatch and Unity's automatically assigned agent height offset, so the dog continues patrolling and stands on the ground.
- Affected files: `Assets/EnemyTypes/Dog/` (runtime AI, rigged prefab, weighted mesh, controller, six animation clips, editor setup/verification tools, README, and Unity metadata), `Assets/Scenes/Prototyping/MainGame.unity`, and this report. Source assets are in the existing `Assets/SketchFabs/Dog/` folder.
- Verification: Unity 6000.0.60f1 editor compilation passed. Rig validation confirmed normalized skin weights, matching bind poses, animation assignment, and real mesh deformation; six animation poses were rendered and reviewed. All 21 Play-mode assertions passed, covering grounded placement, advancing frames, roaming, pursuit, bite timing and single-hit damage, dodging, wall obstruction, interruption, damage from the existing projectile prefab, invalid damage, pause, death, and disabled hitboxes/navigation. Results and previews are in `Logs/DogEnemy/`. The editor was returned to Edit mode. Standalone build and extended manual gameplay balancing remain unverified.

## 2026-10-27 — Dog jump attack

- Replaced the dog's short standing bite animation with a 1.15-second pounce: crouch, hind-leg push-off, airborne leg poses, forward reach, landing compression, and recovery. The dog jumps approximately 0.62 m high and lunges up to 1.1 m toward the player's position when the attack begins.
- Synchronized the damage collider with the animated jump and moved the single 15-damage check to 0.65 seconds. Attacks begin within 2 m and require the player within 1.25 m at impact. Players can sidestep the committed direction; scenery and NavMesh edges constrain travel. Hits interrupt the pounce, cancel its damage/travel, and restore the collider. Pause freezes the airborne attack.
- Updated the existing prefab and attack clip in place, with an editor upgrade tool that preserves the rig and other enemy settings. Fixed pose previews to render fresh baked skinning for each sample, and added jump-pose and Play-mode verification.
- Affected files: `Assets/EnemyTypes/Dog/Runtime/DogEnemyAI.cs`, `Assets/EnemyTypes/Dog/Editor/DogEnemySetup.cs`, `Assets/EnemyTypes/Dog/Editor/DogEnemyVerification.cs`, `Assets/EnemyTypes/Dog/Editor/DogEnemyPlayVerification.cs`, `Assets/EnemyTypes/Dog/Animations/DogBite.anim`, `Assets/EnemyTypes/Dog/DogAnimator.controller`, `Assets/EnemyTypes/Dog/DogEnemy.prefab`, and `Assets/EnemyTypes/Dog/README.md`. Saved the current `MainGame` scene.
- Verification: editor compilation passed; six jump phases were rendered and visually reviewed; baked-mesh checks confirmed all paws leave the ground and return after landing. All 32 Play-mode assertions passed, including forward motion, airborne skeleton/hitbox alignment, single impact damage, sidestepping, non-homing direction, wall obstruction, midair interruption, pause, landing, original projectile damage, and death. Preview and results: `Logs/DogEnemy/jump-attack-poses.png` and `Logs/DogEnemy/play-verification.txt`. Standalone build and extended gameplay balancing were not tested.

## 2026-10-27 — Shooting style selected by camera zone

- Added a **Shooting Mode** dropdown to each camera zone: **Use Player Default**, **Classic**, or **Shoulder Aim**. Added **Default Shooting Mode** to the player. Existing zones inherit the player default, which remains shoulder aiming.
- Classic mode keeps the exploration camera, hides the crosshair, and restores stationary character-relative aiming: A/D turns and W/S raises/lowers the gun while aiming. Space toggles the aiming stance; left click/J fires and R/K reloads. Shots follow the muzzle rather than the camera target. Fixed-camera obstacle handling remains active while aiming in Classic mode.
- Zone overrides follow the winning camera zone, including overlap priority and entry order. Leaving all zones restores the player default. Switching styles while aiming keeps the gun raised, safely restores camera/cursor control, and cancels the old shoulder blend when entering Classic mode.
- Affected files: `Assets/_Scripts/Player/ShootingMode.cs`, `Assets/_Scripts/Player/TankControls.cs`, `Assets/_Scripts/Player/ShoulderAim.cs`, `Assets/_Scripts/Gun/GunController.cs`, `Assets/_Scripts/Systems/CamSwitcher.cs`, `Assets/_Scripts/Systems/ExplorationCameraRig.cs`, `Assets/_Scripts/Systems/Editor/ShootingModeValidation.cs`, associated new Unity metadata, `CAMERA_SHOTS.md`, and the saved `MainGame` scene with the new default fields. No zone was forced to Classic; the user can choose the desired encounters in the Inspector.
- Verification: Unity editor compilation passed; existing camera-zone regression checks passed; all 28 Play-mode integration checks passed with controlled inputs and actual projectile instances. Checks covered classic turning/pitch limits/no movement, camera ownership, fixed-shot obstacle handling, muzzle versus crosshair trajectories, shared magazine consumption, live mode switching while aiming, cursor/crosshair cleanup, inheritance, overlap, disabled zones, exit fallback, and focus loss. Results: `Logs/Combat/shooting-modes.txt`. Standalone build and manual keyboard/controller playtesting were not performed.

## 2026-10-27 — Laser sight for classic shooting

- Added a red laser beam and small surface impact dot while the player aims in Classic mode. The sight follows the animated muzzle, stops at the nearest scenery or enemy hitbox, and ignores the player's colliders, projectiles, and non-combat triggers. Open-space aiming uses a 30 m beam without a floating impact dot.
- The sight hides when the player lowers the gun, reloads, pauses, dies, enters dialogue or a story shot, or switches to Shoulder Aim. Existing weapons receive the component automatically at runtime. The original long green guide cylinder remains hidden. Color, width, range, and dot size can be customized with the Classic Laser Sight component.
- Affected files: `Assets/_Scripts/Gun/ClassicLaserSight.cs`, `Assets/Resources/ClassicLaserSight.shader`, their Unity metadata, `Assets/_Scripts/Gun/GunController.cs`, `Assets/_Scripts/Systems/Editor/ShootingModeValidation.cs`, and `CAMERA_SHOTS.md`.
- Verification: Unity editor compilation passed and all 39 controlled Play-mode integration checks passed, including the previous shooting-mode checks plus laser creation, muzzle alignment/range, wall and enemy trigger detection, owner/non-combat-trigger filtering, reload/pause/lowered-gun hiding, and mode switching. A rendered visibility check passed, and `Logs/Combat/classic-laser.png` was visually reviewed. Results: `Logs/Combat/shooting-modes.txt`. Unity was returned to Edit mode. Standalone builds and extended manual gameplay were not tested.

## 2026-11-02 — Keep snow outside sheltered areas

- The existing snowEffect now receives roof protection automatically when its scene loads. Snowflakes disappear on solid scenery instead of resting on or travelling through it, and newly spawned flakes beneath overhead colliders are removed.
- Uses downward roof checks to support single-sided roof meshes, excludes Player and Enemy layers and trigger volumes, and only probes newly emitted particles to limit ongoing physics work. Roofs need solid colliders to provide shelter.
- Affected files: Assets/_Scripts/Systems/SnowShelter.cs.
- Verification: scene snowEffect and existing collision settings inspected; the new script compiled successfully against the installed Unity 6000.0.60f1 assemblies. Visual indoor/outdoor testing has not yet been performed.


## 2026-11-02 — Playable village opening

- Added a runtime opening in MainGame using the existing car, girl, alley and body discovery. The player hears her arrival thoughts, checks dispatch at the car with E, completes the girl's existing Japanese conversation, hears three original muffled knocks from the alley, then reaches the existing one-time body reveal and a final investigation thought.
- Early exploration remains possible; the dialogue and reveal unlock in order. Pausing freezes progression, cancelled dialogue does not count as completed, and reloading the scene starts the opening again. The existing nearby spawn is preserved; distant spawns are moved beside the car only when a NavMesh point is available.
- Added dialogue completion notification so progression follows finished conversations rather than button presses or timers. No scene assets or camera compositions are overwritten.
- Affected files: Assets/_Scripts/Systems/OpeningSequence.cs, Assets/_Scripts/Systems/DialogueSystem.cs, Assets/_Scripts/Systems/Editor/OpeningSequenceValidation.cs.
- Verification: runtime and editor scripts compiled successfully against the project Unity assemblies. An isolated additive-scene integration check is queued on editor import for ordered interactions, cancellation, pause and the complete opening flow; its execution has not been confirmed. In-game visual/audio verification remains pending.


## 2026-11-02 — Body reveal no longer missed during alley dialogue

- Fixed a missed-reveal case when the player passes the body while the alley subtitle is still playing. The opening now remembers entering the discovery area and retries the camera reveal after dialogue or quick-turn activity finishes.
- Distance triggers and the alley sound now use the subject's configured focus offset, keeping them aligned with the visible body.
- Strengthened opening validation to cross the body trigger during dialogue, walk away, and run the actual story camera through start/hold/return before checking the final thought.
- Affected files: Assets/_Scripts/Systems/OpeningSequence.cs, StoryFocusShot.cs, Editor/OpeningSequenceValidation.cs. Runtime and editor compilation passed. The stronger editor regression check is queued for the next import; its new result has not yet been confirmed. Visual gameplay check pending.


## 2026-11-02 — Live opening-sequence diagnosis

- Added editor-only state capture during Play mode to diagnose the reported missing alley cue and body reveal in the actual MainGame scene. Captures the current story beat, dialogue, trigger bounds, player/body positions, camera readiness and reveal status once per second to Logs/Opening/live-state.txt.
- No gameplay trigger or scene settings changed in this diagnostic step. Root cause remains under investigation despite the isolated regression test passing.
- Affected file: Assets/_Scripts/Systems/Editor/OpeningLiveDiagnostics.cs.

## 2026-11-02 — Restore the original body reveal

- Removed the new opening's alley knocking, alley thought, body-reveal gate/retries and added aftermath thought. The opening now ends after the girl's conversation and never changes the original Deadman Discovery trigger or camera/dialogue settings.
- Restored StoryFocusShot's original proximity calculation. The existing camera move, hold and body dialogue remain under the pre-existing story-camera system. Removed temporary live-state capture.
- Retained arrival, car dispatch and girl dialogue. Updated the opening check to assert that the original body trigger remains enabled throughout the intro.
- Affected files: OpeningSequence.cs, StoryFocusShot.cs, Editor/OpeningSequenceValidation.cs; removed Editor/OpeningLiveDiagnostics.cs and its metadata. Runtime and editor compilation passed; visual playtesting pending.


## 2026-11-04 — Shootable main-menu prototype

- Added a separate MainMenu scene workflow using the existing village/alley and player character. The character remains stationary, follows the mouse with her aim, and right-click fires a visible menu projectile with the existing weapon animation and sound.
- Play, Settings and Quit appear as simple targets on the right. A target only activates when the projectile reaches its collider; it breaks into twelve short-lived fragments before navigation. Misses do not navigate, and duplicate hits are blocked during the transition.
- Settings has shootable volume down/up, fullscreen and Back targets. Volume persists into gameplay; Quit stops Play mode in the Editor and exits in builds. Menu shots have no gameplay damage path or ammunition limit.
- Setup creates Assets/Scenes/MainMenu.unity from the saved MainGame scenery and places it first in Build Settings. The source MainGame scene and gameplay controls are not edited.
- Created MainMenu and registered it as the first enabled build scene; MainGame remains enabled. Added a foreground camera so scenery cannot hide the character or targets, plus an explicitly included unlit shader for the boards, fragments and tracers. Added MAIN_MENU.md with controls and setup notes.
- Affected files: Assets/_Scripts/Menu/GunMenu.cs, MenuBullet.cs, MenuFragment.cs, ShootableMenuTarget.cs; Assets/_Scripts/Systems/Editor/GunMenuSetup.cs; Assets/Resources/MenuSurface.shader; Assets/Scenes/MainMenu.unity and metadata; ProjectSettings/EditorBuildSettings.asset; MAIN_MENU.md; Logs/Menu/setup-result.txt and manual-validation.txt.
- Verification: Unity 6000.0.60f1 compiled the scripts and ran scene setup successfully. In Play mode, verified the visible alley menu, mouse aiming, Settings, volume down/up, Back, missed shots leaving the menu unchanged, Quit stopping the preview, and Play loading MainGame with its Japanese arrival dialogue and HUD. Rechecked target rendering, Settings, Back and Play after the final target-depth and shader changes. MainMenu is left open in Edit mode, ready to preview. Standalone fullscreen/application exit and audio listening remain unverified.

## 2026-11-04 — Plane Crash title and Pixelta game UI

- Converted the two supplied TTF files into reusable TextMeshPro assets with saved static SDF atlases and materials at Assets/Resources/Fonts/PlaneCrash.asset and Pixelta.asset. The original files remain in Assets/Fonts. Added Tools/Fonts/Prepare Game Fonts to repeat setup and validation.
- Applied Plane Crash only to the main-menu title. This font uses lowercase character slots for its distressed capital lettering, so the title renders as NO DAWN instead of the pictograms mapped to uppercase slots.
- Applied Pixelta to menu buttons, settings, hints, reticle, dialogue labels and the SurvivalHUD (including ammunition, controls, pause/death text). Pixelta is also the TMP default for new text. Existing Noto Sans JP remains the fallback for Japanese and unsupported symbols; Japanese text is not translated or replaced. Dynamic fallback data is cleared on build.
- Affected files: Assets/_Scripts/Systems/GameFonts.cs; Assets/_Scripts/Systems/Editor/GameFontSetup.cs; Assets/_Scripts/Menu/GunMenu.cs; Assets/_Scripts/Systems/DialogueSystem.cs and SurvivalHUD.cs; Assets/Resources/Fonts and metadata; Assets/Resources/Japanese/JapaneseFont.asset; Assets/Art/Packs/Unity/TextMesh Pro/Resources/TMP Settings.asset; MAIN_MENU.md. Verification notes: Logs/Fonts/setup-result.txt; preview captures: Assets/Logs/Fonts.
- Verification: Unity 6000.0.60f1 compiled the final scripts and successfully reran font setup. Verified saved atlas/material sub-assets, essential Latin glyphs and Japanese fallback. Play-mode inspection confirmed Plane Crash on the title and Pixelta on the remaining menu and gameplay text, including inactive HUD labels. Visually checked the corrected title, menu buttons, ammo and Japanese arrival subtitle; confirmed the player loop advanced. Restored the background-run setting and left MainMenu open outside Play mode. Standalone build rendering has not been tested.

## 2026-11-04 — Main-menu laser, editable placement and scene cleanup

- Added a red muzzle-to-aim laser with endpoint dot. The beam checks the first menu target with the same 0.025m sweep radius as menu bullets. Color and width can be adjusted on Menu Controller. Only the menu is affected.
- Removed the runtime character/camera placement override. Menu Character and Menu Camera are now authored scene objects with serialized references. Move Menu Character with W or Transform Position outside Play mode, then save; the running menu preserves her position while rotating to aim. Retained weapon animation, muzzle flash and shot audio without gameplay Gun, movement or health components.
- Cleaned MainMenu from 954 to 117 objects: removed enemies, NPCs, dialogue, discovery triggers, extra gameplay cameras, navigation and off-screen/inactive scenery. Kept the visible alley, character, light, ambience, terrain and menu snow with its roof-protection component and scenery colliders. Shared project assets and MainGame were not edited. A pre-cleanup backup is Logs/Menu/MainMenu-before-cleanup-20261104-074311.unity.
- Scene size reduced from 847,920 bytes to 341473 bytes (about 60%). This measures serialized scene size; FPS and standalone load time were not benchmarked.
- Affected files: Assets/_Scripts/Menu/GunMenu.cs; Assets/_Scripts/Systems/Editor/MenuSceneCleanup.cs and metadata; Assets/Scenes/MainMenu.unity; MAIN_MENU.md; Logs/Menu/cleanup-result.txt. Preview: Assets/Logs/Menu/clean-menu.png.
- Verification: Unity compiled the menu changes and saved the scene through the Editor. Confirmed advancing Play-mode frames, one laser renderer, no TankControls or ZombieAI in the menu, and visible character/title/buttons/alley. Fired actual menu projectiles at Settings, Back and Play; each navigated correctly and Play loaded MainGame. Runtime character position matched the authored scene position. No new errors appeared in the check; a prior CLI timeout remained in historical logs. Added explicit snow shelter protection after this visual check; indoor snow behavior and standalone build remain unverified. Restored the temporary background-run setting, exited Play mode and selected Menu Character for editing.

## 2026-11-04 — Main-menu shooting feedback

- Added a short camera recoil kick, an 80ms warm screen flash and a reticle pulse whenever a menu shot actually fires. Camera motion settles over 180ms and restores the authored transform before mouse aiming is calculated, preventing accumulated camera drift.
- Added a four-tick hit marker that fades over 220ms when a projectile reaches a menu target, alongside the existing break fragments. Feedback uses a separate nonblocking overlay and runs only in MainMenu; it does not add gameplay damage effects or change the character's authored position.
- Affected files: Assets/_Scripts/Menu/MenuShotFeedback.cs and metadata; Assets/_Scripts/Menu/GunMenu.cs; MAIN_MENU.md. Peak-effect inspection capture: Assets/Logs/Menu/shot-feedback-peak.png.
- Verification: Unity compiled the changes; confirmed advancing Play-mode frames. Live probes verified nonzero camera recoil, visible flash alpha and exact camera position/rotation recovery. Fired real projectiles to open Settings and return with Back. Checked zero raycast-blocking images in the feedback overlay and visually inspected flash/hit-marker rendering by temporarily holding the peak effect; normal timing was restored afterward. No new errors were observed. Restored the background-run setting and returned to Edit mode, preserving the existing unsaved scene edits. Standalone rendering and subjective motion feel remain unverified.

## 2026-11-04 — Left-click menu shooting

- Changed MainMenu shooting to the left mouse button and updated both main-menu/settings hints and the controls documentation.
- Affected files: Assets/_Scripts/Menu/GunMenu.cs; MAIN_MENU.md.
- Verification: inspected the input binding (GetMouseButtonDown(0)) and both hint strings. Live mouse input and Unity compilation were not retested for this binding-only change.

## 2026-11-04 — First-person equipment and condition inspection

- Added an I-key first-person equipment check with smooth entry/return, mouse focus between the gun and wrist, and I/Esc exit. The character remains stationary and cannot fire or reload during inspection. Esc closes the view without also opening Pause. Enemies/world simulation keep running.
- Added a separate visual-only hands/pistol prefab, using the current sleeves and weapon plus basic five-finger close-up palm meshes, wrist bandage/stains and readable skin shading. A procedural tilt/magazine-out-and-back motion checks ammunition without modifying loaded/reserve counts. These are basic low-poly meshes, not the detailed textured hands of the concept artwork or a newly authored reload animation.
- Japanese contextual labels show actual loaded/capacity/reserve ammo, condition and an approximate remaining-hit count. Condition updates on damage/healing; the estimate uses the last observed damage amount, initially 10. Removed the permanent ammo/combat/controls HUD and shoulder-aim crosshair. Kept dialogue, interaction prompts, pause/restart controls and the existing blood health vignette; dialogue overlays defer/hide during inspection.
- Added camera/control ownership guards for story shots, dialogue, movement and weapons. Closing, death and scene teardown restore the authored camera, cursor, layer mask and body rendering. The inspection camera/models are reused while in the scene and removed on teardown. No MainGame scene or source player prefab asset was edited.
- Affected files: Assets/_Scripts/Systems/PlayerInspection.cs, InspectionViewModel.cs, Editor/InspectionViewSetup.cs and metadata; Assets/Resources/Inspection (prefab, generated meshes/materials/skin shader and metadata); Assets/_Scripts/Systems/SurvivalHUD.cs, DialogueSystem.cs, StoryCameraDirector.cs; Assets/_Scripts/Player/TankControls.cs and ShoulderAim.cs; Assets/_Scripts/Gun/GunController.cs; INSPECTION.md; Logs/Inspection/manual-validation.txt. Preview: Assets/Logs/Inspection/inspection-preview.png.
- Verification: Unity 6000.0.60f1 compiled the final scripts and shader; visually inspected the view and final hand shader. Direct keyboard/mouse testing covered I opening, left-click checking, W movement blocking and Esc closing without pausing. Confirmed unchanged ammo, blocked shooting/reloading, live damage/healing labels, death restoring camera/body and clean restart with one hands/system instance. Final prefab opens after art refinements. Corrected intermediate generated-mesh name warnings. Restored the temporary background-run setting and left MainGame open in Edit mode. Standalone builds, a complete tour of camera/story zones and audio listening remain unverified; detailed hand artwork/animation polish remains a limitation of this first implementation.

## 2026-11-04 — Simplify equipment view and add wrist health watch

- Removed the gun-inspection/magazine animation, click-to-check action and check/reload sound. The pistol stays in its held pose and actual ammunition text stays visible above it. Normal gameplay reload behavior remains available outside the equipment view.
- Restored both hands from the original player geometry, pose and materials. Removed custom procedural palm generation and its mesh/skin assets after verifying they were unreferenced. Replaced the added bandage/stain details and floating health text with a compact physical wrist watch: five red health boxes, with depleted boxes shown dark.
- Set the active MainGame player maximum health and HealthManager's default to 50. Standard zombies/scissors deal 10 damage, so one normal hit removes one box and five normal hits are fatal from full health. The dog's existing 15 damage is preserved. Boxes follow actual health, rounding a partially occupied box up, and healing restores them.
- Affected files: Assets/_Scripts/Systems/PlayerInspection.cs, InspectionViewModel.cs, Editor/InspectionViewSetup.cs; Assets/_Scripts/Player/Health Manager.cs; Assets/Scenes/Prototyping/MainGame.unity; Assets/Resources/Inspection/Hands.prefab and regenerated original-hand meshes; new WatchStrap/Case/Screen/Red/Empty materials and metadata. Removed L/R-InspectionPalm meshes, Skin material/shader, Bandage/Blood materials and metadata. Updated INSPECTION.md and Logs/Inspection/manual-validation.txt; preview at Assets/Logs/Inspection/wrist-watch-preview.png.
- Verification: Unity compiled the final scripts and rebuilt the prefab; inspected the original hands, static pistol, ammo text and smaller five-box watch in Play mode. Verified magazine transforms remain unchanged, five-to-four boxes after 10 damage, restoration after healing, survival after four normal hits and death/clean view exit on the fifth. Inspected scene enemy damage values and verified removed assets were not prefab dependencies. Restored temporary background-run state and left MainGame open in Edit mode. Standalone build remains untested.

## 2026-11-04 — Restore shoulder-aim laser sight

- Enabled the existing red weapon beam and impact dot during active shoulder aiming as well as classic aiming. Shoulder mode points the beam from the muzzle toward the same mouse-controlled aim point used by projectiles and extends its trace to the shoulder aim distance.
- Laser stays hidden during equipment viewing, reloads, pause, death, blocking dialogue and story-camera shots. The original mesh guide remains hidden.
- Affected file: Assets/_Scripts/Gun/ClassicLaserSight.cs.
- Verification: Unity compiled the final script successfully; inspected shoulder-mode visibility, aim-point direction, range and hide conditions. A live aiming/impact visual check was not performed in this change.

## 2026-11-05 — First-person aiming with laser sight

- Replaced the shoulder aiming view with a centered, eye-level pistol view using the original hands and pistol from the inspection prefab. The camera zone and player dropdowns show **First Person Aim** and preserve existing selections.
- The red laser and projectiles share the visible muzzle position and mouse-controlled aim point. Nearby solid scenery limits the muzzle position, and the first-person beam and close-range impact dot are smaller for the tighter framing.
- Updated `Assets/_Scripts/Player/ShoulderAim.cs`, `FirstPersonAimModel.cs` and metadata, `ShootingMode.cs`, `Assets/_Scripts/Gun/GunController.cs` and `ClassicLaserSight.cs`, `Assets/_Scripts/Systems/CamSwitcher.cs` and `Editor/ShootingModeValidation.cs`, and `CAMERA_SHOTS.md`.
- Unity compilation and 42 controlled Play-mode checks passed, covering eye-level camera placement, model visibility, shared muzzle alignment, firing and switching back to Classic. Reviewed the MainGame render at `Logs/Combat/first-person-aim.png`. Standalone builds and a manual keyboard playthrough remain unverified.

## 2026-11-05 — Fix FPS aim with non-readable meshes

- Fixed the errors on entering FPS aim. Pistol placement now uses mesh bounds, which are available at runtime with Read/Write disabled. The setup also checks that both weapon meshes exist before creating the foreground camera.
- Updated `Assets/_Scripts/Player/FirstPersonAimModel.cs`. Unity compiled successfully and all 42 shooting checks passed in MainGame Play mode with both the barrel and slide reporting `isReadable == false`. Standalone builds were not tested.

## 2026-11-05 — Hide FPS hands on exit and widen aim

- Leaving FPS aim now deactivates the entire foreground model, preventing exploration and equipment inspection cameras from drawing leftover hands or a duplicate pistol. The model reactivates on the next aim.
- Widened the default FPS field of view from 50° to 58° for a less zoomed-in view.
- Updated `FirstPersonAimModel.cs`, `ShoulderAim.cs`, and `ShootingModeValidation.cs`. All 43 controlled MainGame Play-mode checks passed, including model deactivation on mode switch and focus loss. The live player reported a 58° aim setting. Manual visual inspection and standalone builds remain unverified.

## 2026-11-05 — Clearer FPS Glock and smaller bullets

- Added a dedicated low-poly Glock for first-person aiming with a dark beveled slide, rear plate, slide serrations and distinct iron sights. Adjusted the hand placement and aligned the laser and shot origin with the close-up muzzle.
- Scaled the gameplay projectile visual to 35% of its previous size. The root hit sphere, damage and speed retain their existing values.
- Updated `Assets/_Scripts/Player/FirstPersonAimModel.cs`, added `FirstPersonPistol.cs` and `Assets/Resources/FirstPersonPistol.shader` with metadata, and updated `Assets/Prefabs/projectile.prefab`. Unity compilation and all 43 MainGame Play-mode shooting checks passed. Inspected the final render at `Logs/Combat/detailed-glock.png`. Standalone builds were not tested.

## 2026-11-05 — Restore the original textured Glock in FPS aim

- Restored the game's original textured Glock meshes and materials for FPS aim and removed the procedural pistol script and shader. Lowered the pistol slightly, moved it farther from the camera, and brought the support hand closer to the grip. The laser uses the original barrel position, and bullets retain their smaller visual size.
- Updated `Assets/_Scripts/Player/FirstPersonAimModel.cs` and removed the procedural pistol files and their Unity metadata. Unity compilation and all 43 MainGame Play-mode shooting checks passed. The final pose was not visually reviewed.

## 2026-11-05 — Sharper FPS Glock texture and angled pose

- Applied the existing 256×256 Glock texture through a material used by the FPS weapon. Turned the hands and pistol 13° around the muzzle to show more of the slide while keeping the laser and shot origin aligned.
- Updated `Assets/_Scripts/Player/FirstPersonAimModel.cs` and added `Assets/Resources/FirstPersonGlock.mat` and its metadata. Unity compiled, all 43 MainGame shooting checks passed, and the rendered preview confirmed the 256×256 texture and angled pose. Standalone builds were not tested.

## 2026-11-05 — Straighten the FPS Glock

- Removed the 13° turn from the FPS pistol and hands in `Assets/_Scripts/Player/FirstPersonAimModel.cs`. The original Glock points straight ahead with the 256×256 texture.
- Verified the pose change in source. Unity Play mode was not rerun.

## 2026-11-05 — Restore the straight-on Glock silhouette

- Widened the FPS Glock by 20% around the muzzle and disabled retro vertex snapping on its close-up material. The full rear slide is visible in straight-on aim, with the laser still centered.
- Updated `FirstPersonAimModel.cs`, `FirstPersonGlock.mat`, and the PSX Lite Unlit shader and include. Unity compiled and all 43 Play-mode shooting checks passed. Visually verified the full slide in `Logs/Combat/wide-fps-glock.png`.

## 2026-11-05 — Animate the FPS reload

- Added a timed first-person reload pose that dips and tilts the Glock as the support hand lowers the magazine, replaces it, and brings the pistol back up. The existing weapon reload timer drives the motion.
- Updated `Assets/_Scripts/Gun/GunController.cs`, `Assets/_Scripts/Player/ShoulderAim.cs`, and `Assets/_Scripts/Player/FirstPersonAimModel.cs`. Unity compiled, all 43 shooting checks passed, and controlled Play-mode samples verified the dip, magazine removal, reinsertion, and return poses. Continuous visual playback was not reviewed.

## 2026-11-05 — Cinemachine FPS view of the original weapon animation

- FPS aim now selects an eye-level Cinemachine camera on the live player. The original character and Glock rigs provide the firing and reload motion. The laser and projectile start at the animated gun muzzle.
- Updated `ShoulderAim.cs`, `GunController.cs`, `ClassicLaserSight.cs`, `CameraObstacleAvoidance.cs`, `ShootingModeValidation.cs`, and `CAMERA_SHOTS.md`. Unity compiled and all 42 updated shooting checks passed. MainGame captures confirmed the existing reload moves the gun and magazine in FPS. Part of the pistol can leave the frame during the original reload. Full-speed manual playback and standalone builds were not tested.

## 2026-11-05 — Clean up the animated Glock shader in FPS aim

- The live Glock now uses its 256×256 close-up material while aiming in first person. The material disables vertex snapping, affine texture warping and per-object dithering. Leaving aim restores each gun part's original material.
- Updated `Assets/_Scripts/Player/ShoulderAim.cs`, `Assets/Resources/FirstPersonGlock.mat`, and the PSX Lite shader include. Unity compiled, all 42 shooting checks passed, and a MainGame probe verified material application and restoration on the animated slide. Full-speed reload visuals were not reviewed.

## 2026-11-05 — Bring the player’s hands into the FPS view

- Moved the first-person camera 8 cm back and widened its field of view from 58° to 74° in `Assets/_Scripts/Player/ShoulderAim.cs`.
- Confirmed in MainGame that the original hands and forearms are visible and the face stays out of frame in the held aiming pose. All 42 Play-mode shooting checks passed. The full reload animation was not visually reviewed with this framing.

## 2026-11-09 — Review the animation and FPS shooting additions

- Reviewed the live MainGame FPS/classic shooting modes and original character/Glock animations without changing gameplay scripts, animation assets or scene settings. The existing 42 mode assertions passed; timed playback confirmed an early reload unlock: a shot was accepted at 1.25 seconds while the character reload was only about 71% complete. Captures also show the weapon mostly outside the FPS frame during reloading.
- Identified a test-tool side effect: ShootingModeValidation's temporary rig resets real zone-camera priorities, allowing Alleyway FULL to override the selected exploration zone. A fresh Play session restored the correct priority-20 camera and kept the player in frame. The existing suite also calls Cinemachine ManualUpdate in automatic mode. These findings were recorded, not fixed.
- Saved detailed findings, timings and captures in Logs/Review/animation-shooting-review.md, reload-timing.txt and fps-*.png; retained the corrected temporary CombatReviewProbe.cs outside Assets. Existing Logs/Combat verification outputs were refreshed. Archived diagnostic errors and initial warnings in Logs/Review/diagnostic-console.json before clearing the Console; a fresh run had no runtime errors. Initial terrain shader warnings and the validation reference-comparison warning remain unresolved.
- Verification: Unity compiled successfully; confirmed advancing frames, 42 functional assertions and the reload timing on the real animators. The first playback helper's incorrect ManualUpdate call was removed before repeated timing/capture checks. Restored temporary controls/ammo/cursor, restored runInBackground=false and returned MainGame to Edit mode. Standalone builds, full-speed manual playback and all camera-zone combinations were not tested.

## 2026-11-09 — Fix FPS hand visibility across aiming angles

- Reframed the first-person camera so both original hands remain visible when aiming straight, upward and downward. The camera offset now follows pitch. FPS aim renders arm-only selections from the original skinned character meshes, with the existing materials, bones and animations; the head and torso are hidden while aiming and restored afterward. The actual animated Glock and muzzle remain in use. Firing and reload poses are better framed.
- Updated `Assets/_Scripts/Player/ShoulderAim.cs`; added `FirstPersonArmDisplay.cs`, `FirstPersonArmMeshes.cs`, `Assets/_Scripts/Systems/Editor/FirstPersonArmSetup.cs`, generated meshes/data in `Assets/Resources/FirstPersonArms`, and their Unity metadata. Updated `CAMERA_SHOTS.md` with the camera defaults and rebuild tool.
- Corrected `ShootingModeValidation.cs` so its temporary brain uses manual updating and it restores every existing camera priority. Also resolved its reference-comparison compiler warning. All 42 shooting checks passed, with an independent check confirming camera priorities were unchanged after validation.
- Verification: Unity compilation passed with no Console errors. Controlled MainGame captures verified straight aim, +/-25 degrees and +/-45 degrees, firing, and mid/late reload. Both wrist positions remained within the camera frame at all five held angles. The probe confirmed original head/body visibility restored and temporary FPS arm renderers disabled after exit. Evidence is in `Logs/FPSFraming` and `Logs/Combat/shooting-modes.txt`. Unity returned to Edit mode with MainGame clean and runInBackground=false.
- Standalone builds, full-speed manual playback and traversal near walls were not tested. The previously observed early reload unlock was outside this view fix and remains unchanged.

## 2026-11-09 — Add the approved white menu logo

- Replaced the main menu's Plane Crash text title with the approved transparent white Pixelta NO DAWN logo, including the small centered Japanese subtitle. Positioned it at the top left and excluded transparent export margins without changing the artwork. The logo does not intercept input.
- Affected files: Assets/_Scripts/Menu/GunMenu.cs, Assets/Resources/NoDawnLogo.png and its metadata, MAIN_MENU.md.
- Verification: Confirmed the imported PNG exactly matches the approved transparent export by SHA-256; inspected its alpha bounds and matched the display proportions. Targeted diff whitespace checks passed. Unity's editor connection reported Pipeline load pending, so compilation, live menu appearance, and standalone builds remain unverified.

## 2026-11-10 — Add item pickup confirmation and typewriter text

- Ammo and health items now offer an E interaction within reach, followed by a Silent Hill inspired confirmation over the paused scene. The screen shows the item's rotating model, a green item name, Japanese text matching the existing interface, and red Yes/No selection. Arrow keys or W/S select, E/Enter confirms, and Escape cancels. The question and description appear letter by letter using unscaled time. Confirming while text is typing reveals the sentence before a later press can collect the item.
- Confirmed ammo gives its existing configured amount. Health items heal by the configured amount (50 by default) and remain available when health is full. Declining leaves the item available. Nearby items are checked for distance and intervening walls. Closing or disabling the interaction restores the prior world speed and cursor. Dialogue and pause input respect the pickup screen.
- Added KeyPickup and KeyInventory for future key models, with an Inspector key ID, display name, description, interaction range, and optional preview model. Keys are stored on the current player and can be checked or consumed by ID. Door/puzzle integration and saving keys between recreated players/scenes have not been implemented.
- Affected files include Assets/AmmoPickup.cs, Assets/HealthPickup.cs, Assets/_Scripts/Systems/PickupItem.cs, PlayerItemInteraction.cs, PickupPreview.cs, KeyPickup.cs, KeyInventory.cs, DialogueSystem.cs, SurvivalHUD.cs, Assets/Resources/UI/PickupPreview.shader, and the new files' Unity metadata.
- Verification passed in the running MainGame Editor. Unity compiled successfully. All 19 pickup reward/cancel/cleanup checks and all 42 existing shooting checks passed. Additional probes passed for proximity discovery, distance rejection, wall occlusion, blocking shots during pickup, duplicate UI submissions, and disabling/re-enabling the interface. Live frames confirmed text advancing from zero to two visible characters while world time was paused. Visually checked the health bottle preview and partially revealed text in Logs/Combat/item-pickup.png. Unity returned to Edit mode. Physical keyboard/mouse interaction and standalone builds were not tested.

## 2026-11-10 — Recover the Animator window and verify pickup keyboard controls

- Investigated the reported errors and reproduced a Unity Editor NullReferenceException in UnityEditor.Graphs.Edge.WakeUp during reloads. Validated the project's Animator controller state, entry, any-state, and submachine transition destinations. Rebuilt the temporary Animator graph cache and reopened the Animator window. The exception stopped during subsequent script reloads and Play mode. This repairs the current Editor session's cache. Recurrence in later sessions remains unverified.
- Verified the health pickup using keyboard input through the actual Game window. E opened the screen, Down selected No, Enter declined while retaining the item, and Escape closed a reopened screen without opening pause. Gameplay resumed with world speed 1. The Console reported zero errors after these checks and another script reload.
- Updated PROJECT_REPORT.md. The repair affected temporary Editor objects. Unity returned to Edit mode with runInBackground restored to false. Other unspecified gameplay bugs and standalone builds remain unverified.

## 2026-11-12 — Fix the rising alley camera on return trips

- The rising camera now moves along the existing Player Path Start and End markers in both directions. Removed the extra position damping on this shot so its movement follows the player's progress through the existing easing curve. Increased its turn response and set its zone priority just above the overlapping fixed alley shot so the same zone wins on forward and return trips.
- Camera collision recovery now clears when Cinemachine actually changes its live camera. This prevents the new shot from easing back toward the previous view when the camera cut and zone change land on different frames. Near-plane collision protection still runs on the incoming view.
- Updated `Assets/Scenes/Prototyping/MainGame.unity` and `Assets/_Scripts/Systems/CameraObstacleAvoidance.cs`. Mirrored the patched camera settings in the open scene to preserve other unsaved edits.
- Unity compiled successfully. In scripted MainGame Play-mode traversals at 5 units per second, the original shot lagged its path by up to 5.74 units at sampled points and the rendered camera was 1.89 units from the active shot on reverse entry. After the fix, the rendered position matched the live shot to the precision of the probe across forward, reverse, and repeat passes without using FPS aim. Camera zone, obstacle, cinematic, and all 42 shooting validation checks passed. Physical keyboard traversal and standalone builds were not tested.

## 2026-11-17 — Import and playtest Blood Pool Location

- Converted the local Sketchfab GLB to FBX and imported it into Assets/SketchFabs/BloodPoolLocation with 116 Built-in Standard materials and the 110 embedded textures. Imported textures use mipmaps, compression, and a 1024px limit. The original download was not changed.
- Created Assets/SketchFabs/BloodPoolLocation/BloodPoolEnvironment.prefab with an entrance marker at its origin and 117 prototype static mesh colliders, and Assets/Scenes/Prototyping/BloodPoolTest.unity with the existing player prefab, a follow camera, test lighting, and a short indoor route. MainGame and its build settings were not modified.
- In Unity 6000.0.60f1 Play mode the frame counter advanced; scripted CharacterController movement covered 5.1 meters while grounded and stopped at an imported wall. The camera kept the player in frame, all 128 material slots were assigned supported Standard materials, and Game view showed the imported textures. No gameplay errors appeared in the captured console output. Full map traversal, navigation, standalone performance, physical input, and the transition from MainGame were not verified. Unity was left in Edit mode on BloodPoolTest.


## 2026-11-17 — Make Blood Pool hinged doors usable

- Added OpenableDoor with a per-door Player Can Open option, optional closing, and an adjustable hinge and swing. The existing interaction prompt offers E to open/close within reach, checks for intervening walls, and gives pickups priority. A swing pauses if the moving door overlaps a character controller or movable rigidbody.
- Configured the five hinged leaves in Assets/SketchFabs/BloodPoolLocation/BloodPoolEnvironment.prefab with box colliders and corrected the misaligned leaf on door1_SM2. Roll-up/elevator doors and MainGame's empty Door placeholder were left alone.
- Updated Assets/_Scripts/Systems/OpenableDoor.cs, PlayerItemInteraction.cs, and DialogueSystem.cs. Unity loaded the five prefab overrides in BloodPoolTest. Scripted Play-mode checks passed for all five: out-of-range and disabled attempts were rejected; closed leaf collision blocked the doorway; the doors opened, the player capsule crossed each doorway, and closing restored collision. The E prompt appeared in Game UI. Unity's simulated key did not reach legacy input, so physical E remains unverified. Unity returned to Edit mode.


## 2026-11-17 — Make the Blood Pool cage elevator work

- Added Assets/_Scripts/Systems/BloodPoolElevator.cs and wired it to the existing E interaction in PlayerItemInteraction.cs. The car starts upstairs. E at a landing opens or calls it, and E inside sends it to the other floor. The car carries the player and opens the docked gates on arrival.
- Updated Assets/SketchFabs/BloodPoolLocation/BloodPoolEnvironment.prefab to slide the original landing panels, move the original car, guard both openings during travel, and bridge the short upper threshold gap only while docked. Added Assets/Scenes/Prototyping/BloodPoolElevatorTest.unity with the player starting by the upper gate. MainGame and build settings were unchanged.
- Scripted Unity Play-mode checks passed for going down and up, crossing both thresholds, staying with the car, calling it empty, blocking the shaft during travel, and displaying the Japanese open/ride/call prompts. Visually verified the upper landing prompt and closed cage in Game view. Physical keyboard use and standalone build were not tested. Unity was left in Edit mode on BloodPoolElevatorTest.


## 2026-11-17 — Extract the Blood Pool front entrance

- Made Assets/SketchFabs/BloodPoolLocation/Entrance/BloodPoolFrontEntrance.prefab with the white door from the reference, its frame/arch and connected wall section. Cut the source wall surfaces into BloodPoolFrontWalls.asset and reused their original materials. Excluded the stairs, catwalk, pipes, and foreground. The prefab pivot is at the middle of the threshold and the Exterior Placement Marker identifies the outside.
- Kept the OpenableDoor interaction on the leaf with an inward swing and added fitted collision for the surrounding walls. Visually reviewed an isolated Unity render and verified configured materials, closed-door/wall collision, and a 0.6 m clear center strip when open with collider ray checks. MainGame, the full Blood Pool prefab, and existing scenes were not edited. A scene transition and placement in MainGame were not part of the extraction.


## 2026-11-17 — Split the black shell for a Blood Pool cutaway

- Added Assets/SketchFabs/BloodPoolLocation/Cutaway/BloodPoolEnvironment_Cutaway.prefab, a variant that splits the black exterior shell horizontally at mid-height. The lower half stays visible and the upper half starts hidden so the interior is exposed from above. Enable Black Shell - Upper Half (toggle roof) to restore its appearance.
- Added BlackShellLower.asset and BlackShellUpper.asset in the Cutaway folder. Verified the matching seam, original shell collider, and inherited elevator wiring in Unity. Compared before and after in a rendered Editor preview. The base prefab and scenes were unchanged; the cutaway is visual and does not alter collision.


## 2026-11-17 — Keep the front wall in a vertical Blood Pool cutaway

- Added Assets/SketchFabs/BloodPoolLocation/Cutaway/BloodPoolEnvironment_FrontWallCutaway.prefab and FrontWallCutMeshes.asset. This variant removes the black shell and the geometry behind the cut, keeping the rusty front wall, entrance, and approach in the annotated reference. The original environment, previous horizontal cutaway, and scenes were left unchanged.
- Visually verified two Unity views. Reloaded the saved variant and verified 30 trimmed meshes and 24 matching mesh colliders; geometry wholly behind the cut is inactive. The original shell remained enabled on the base prefab. The cut edge is open; runtime navigation and traversal were not tested.


## 2026-11-17 — Add the front-wall preview to the interactive Blood Pool prefab

- Added Front Wall Preview (Editor Only) to Assets/SketchFabs/BloodPoolLocation/BloodPoolEnvironment.prefab. Its Inspector button switches the Scene view between the same front-wall cut and the full layout. It references the existing cut meshes and leaves all objects, collision, doors, and elevator components active for the game.
- Added Assets/_Scripts/Systems/BloodPoolFrontWallPreview.cs and Editor/BloodPoolFrontWallPreviewEditor.cs. Unity renders the cut only in the Scene view and clears it on entering Play mode. Captured and visually checked both views in Prefab Mode and verified the preview did not dirty the prefab stage. Starting Play mode while the preview was on restored the shell, all five enabled doors with collision, and an active elevator. A standalone build and repeat door/elevator traversal were not run. MainGame was not edited.


## 2026-11-19 — Create a playable front-wall cutaway map

- Added Assets/Scenes/Prototyping/BloodPoolFrontWallMap.unity using BloodPoolEnvironment_FrontWallCutaway.prefab as the actual environment, with the existing player, follow camera, doorway/landing fill lighting, and an invisible barrier at the removed edge. The inherited editor-only preview marker is disabled on this instance. The full environment, other scenes, and build settings were not changed.
- Scripted Play-mode checks confirmed advancing frames, 5.1 meters of grounded traversal, wall blocking, supported material assignments, and player camera framing. Each of the three retained doors opened, allowed a capsule to cross, and closed with collision restored. Both elevator rides, boarding/exiting both thresholds, calling the empty car, and shaft protection passed on this scene. The cut-edge barrier stopped the player at Z -54.89. Visually reviewed the scene overview in Unity. Physical keyboard input, full-map traversal, enemy navigation, and a standalone build remain unverified. Left BloodPoolFrontWallMap open in Edit mode with runInBackground restored to false.


## 2026-11-30 — Add collision to Bridges_stairs_2 (1)

- Added an enabled, solid MeshCollider using the existing stair mesh on Bridges_stairs_2 (1) in Assets/Scenes/Prototyping/MainGame.unity and saved the scene. Kept an in-memory Undo step and a pre-change scene copy at the system temporary path NoDawn-MainGame-before-stair-collider-20261130.unity, including the edits already present when work began.
- Verified collider ray hits along the slope and landing. An Edit-mode walking probe using the player's CharacterController height, radius, skin width, step offset and slope limit climbed from terrain level to the top landing, ending at local (0.00, 3.31, 2.55). Removed all temporary probe objects afterward. Part of the lower staircase is below the existing terrain. Full gameplay input and a standalone build were not tested.
- Console check found no new errors after the initial cursor 45. One existing command-name error and 44 existing warnings were preserved.

## 2026-12-01 — Blood Pool practical lights in MainGame (Asia/Tokyo)

- Updated `Assets/Scenes/Prototyping/MainGame.unity`, on the existing `Final Stage/BloodPoolEnvironment_FrontWallCutaway` instance. Preserved the scene's previously saved user changes and the pre-existing Japanese font modification.
- Added 35 realtime lights under `Blood Pool Practical Lights`: 18 downward fluorescent spots and 17 point lights. Retuned and aligned two existing `LIghts` objects to their wall bulbs, covering 37 fixture locations in total. The existing elevator cabin light remains in place.
- Fixture meshes: `Bloodpool_complex_SM-53m` (18 fluorescent locations), `-71m` (9 wall bulbs, including the two reused lights), `-89m` (4 stair lamps), `-92m` (3 indicators), and `-light_m` (3 hanging bulbs). Split fixture locations using welded connected mesh components; deduplicated coincident panel surfaces.
- Muted green fluorescent light, warm amber bulbs/stair lamps, and restrained amber-red indicators. Short ranges, shadowed practicals, low-resolution soft shadow maps, no flicker scripts. Global fog, ambient settings, materials, and source prefabs were preserved. Uses the project's existing Built-in pipeline; URP-specific checks do not apply.
- Verified: Unity script execution succeeded; all 35 new lights are enabled with positive range/intensity; scene saved successfully. Reviewed matching before/after offscreen camera renders of the corridor, hanging-bulb room, and elevator landing. Improved local floor/wall illumination while retaining the existing dense fog and dark atmosphere. No new lighting/compile errors were reported. Console retains a Pipeline inspection timeout and CLI `editor status` compatibility error from setup; no console entries were cleared.
- Limits: no gameplay walkthrough, target-hardware profiling, light bake, or exhaustive inspection of all rooms. Existing quality settings use two pixel lights; automatic rendering may downgrade additional overlapping lights. Existing fog noticeably limits distant visibility.
- Restore point: saved scene copy before changes at `C:/Users/student/.codex/visualizations/2026/10/19/01a151ab-3faa-7731-88a4-a4e7237dee55/MainGame-before-BloodPoolLights-20261201.unity`. New additions and reused-light tuning were recorded through Unity Undo. Restore the backup scene to revert the full lighting pass without losing the scene changes that preceded it.
- Guidance read: `using-unity/SKILL.md`, `unity-cli.md`, `unity-pipeline.md`, `craft-game-floors.md`, `scene-lighting.md`, and installed Pipeline `authoring-commands.md` and `safety-and-mutations.md`.

## 2026-12-01 — Occasional Blood Pool flicker

MainGame.unity now uses OccasionalLightFlicker.cs on fluorescent fixtures 02, 08 and 16. Each independently dips to 58% and recovers over 0.65 seconds after a random 5–12 second pause. Verified three components and a successful scene save. An isolated Unity editor check measured intensity 2 to 1.16 and back to 2. The effect was not visually playtested.

## 2026-12-03 — Blood Pool front corridor camera

In Assets/Scenes/Prototyping/MainGame.unity, TriggerZone Front Area uses the exploration follow camera with a 1.5-second entry blend and priority 9. Authored room shots have priority 10. A Play mode test sampled the camera after moving the player along two corridor axes, into Morgue1 and back. Camera heading changed at the turn, Morgue1 selected its fixed shot, and corridor tracking resumed on return. Verification used scripted positions.

## 2026-12-03 — Front corridor corner framing

MainGame now uses CorridorCameraRoad on TriggerZone Front Area. CamSwitcher and ExplorationCameraRig integrate the shot with CameraObstacleAvoidance. The camera chooses a clear corridor axis, prefers its current side and checks the lens separately from the sightline through narrow doors. In a scripted Play mode route through opened door2_SM3 and back, the closest of 140 rendered-camera samples was 2.74 m from the player's framing point, and Morgue1 took over on room entry. The same route measured 0.14 m before the doorway clearance adjustment. Other corners and manual controller feel were not tested.

## 2026-12-03 — Rear camera in the Blood Pool corridors

Updated CorridorCameraRoad.cs to favour rear angles, ease shoulder changes and limit yaw and distance changes. Scripted Play mode testing traversed the opened doorway, turned and retraced the corridor. Across 140 movement samples the closest rendered camera distance was 2.61 m. Settled angles were within 11 degrees of directly behind, and the Morgue1 fixed camera took over. Manual feel and other routes remain unverified.

## 2026-12-03 — Reverted today's front corridor camera work

Restored TriggerZone Front Area's original Moving setup and CinemachineCamera reference in MainGame, priority 10, cut on entry and no blend override. Removed the corridor camera and script and restored the three existing camera scripts. Kept the existing trigger dimensions and independent room-camera edits.

## 2026-12-07 — Collectible player torch

MainGame has a torch on the walkway near the player start. The existing E inspection and Japanese Yes/No prompt show the player's Torch.glb model via TorchModel.fbx and TorchPickup.prefab in Assets/SketchFabs/Torch. Accepting equips the model on the chest, initially off. T toggles its forward-facing warm spotlight. Added TorchPickup.cs and PlayerTorch.cs under Assets/_Scripts/Systems. Play mode verified nearby discovery, decline and retry, acceptance, world pickup removal, initial off state, on/off calls, player attachment and beam alignment. Physical keyboard input and lighting appearance were not manually tested.

## 2026-12-07 — Equipped torch placement

PlayerTorch.cs mounts the equipped torch against the left jacket front on the animated upper spine. Used the jacket mesh to fit its height, depth and tilt. Play mode verified pickup, spine attachment, preserved model scale and forward illumination on toggle. Fit during individual animation clips was not visually reviewed.

## 2026-12-07 — Smaller equipped torch

PlayerTorch.cs reduces the worn torch by 15%. Verified a uniform 0.85 world scale on the upper-spine mount using a temporary player copy in Unity.

## 2026-12-07 — Selected alley CinemachineCamera wall clipping

Updated MainGame.unity and CameraObstacleAvoidance.cs. Fixed Camera Angles/CinemachineCamera uses a 4.8 m orbit looking along the alley and a Cinemachine Deoccluder. The output guard checks the final lens position when this specific camera is live, avoiding a second travel sweep pinning the output behind the wall. Reproduced a blocked view near (160.84, 1.60, 125.04) before the fix. A scripted Play mode traversal in both directions produced 80/80 live samples with clear Default-layer sightlines, minimum framing distance 4.10 m and 6.42 m of camera displacement. Other routes were not tested.

## 2026-12-07 — Side-on alley tracking shot

Framed MainGame's named CinemachineCamera across the interior alley with lateral tracking, a near-level view and a wide 74-degree lens. In a scripted return traversal the selected camera held profile framing, kept the estimated full character height in frame and had a clear wall sightline in 80 of 80 samples. Other stretches were not traversed.

## 2026-12-07 — Reference still framing for the alley

MainGame's selected CinemachineCamera now tracks laterally with the player on the right. Play mode measurements placed the player at 79.5–84.1% of frame width with clear sightlines and estimated full character height inside the frame in all 80 samples on the tested stretch. Saved the level orbit, rotation composer, 66-degree lens and zero lens shift.

## 2026-12-07 — Restored original long alley shot

MainGame uses the original 11.6 m orbit, 17.5-degree elevation, 17.244-degree lens, original physical shift, damping and Hard Look At. CameraObstacleAvoidance clips intervening foreground at render time for the designated shot. On the reported route the full player height measured 46–47% of the screen in 80 scripted samples; the minimum framing distance was 11.23 m. Inspected a rendered frame at the reported wall. Foreground props can disappear along with the wall.

## 2026-12-08 - Japanese CareerMap portfolio summary

Added `Portfolio/NO_DAWN_CareerMap_JP.md`, a short Japanese description of the solo project and recent camera, aiming, pickup UI, and underground level changes. Cross-checked against the previous portfolio, repository history, and recorded Unity checks. Unity checks were not rerun for this documentation update.

## 2026-12-15 — Control-panel garage door cinematic

- Added a red button to the selected Bloodpool_control Panel and connected it to Rollup_door_SM1 in MainGame. Pressing E nearby opens the existing Japanese confirmation UI with このボタンを押しますか？ and はい / いいえ. No or Escape leaves the shutter closed. Yes cuts to a fixed doorway camera while the shutter rises 2.9 metres over five seconds, then returns the camera and player control. Movement, aiming, inventory, interactions, torch input and pause are blocked during the opening sequence. The raised door stays open and its collider clears the passage.
- Added GarageDoorPanel.cs, extended PlayerItemInteraction.cs to reuse the pickup confirmation, and gated SurvivalHUD.cs pause input during this cinematic. Saved the Garage Door Control hierarchy, adjustable camera anchor/target and StoryFocusShot in Assets/Scenes/Prototyping/MainGame.unity. Added GarageControlButton.mat and GarageControlPlate.mat in Assets/Materials with Standard shaders matching the project's Built-in pipeline. The panel exposes On Door Fully Open and On Cinematic Finished events for the later enemy reveal and reaction.
- Verification passed compilation and 25 controlled live checks covering range, confirmation, No, interrupted opening and retry, gradual motion, fixed camera, control locking, full opening, one-time events, camera/control restoration and collision clearance. A separate pickup regression confirmed its model preview and ammo collection still work after panel use. Visually reviewed the confirmation and start/halfway/open frames, corrected the initial button shader mismatch, and reviewed a fresh final confirmation capture. Results and captures are in Temp/GarageDoorReview. No new Console errors appeared. Physical keyboard/mouse input and standalone builds were not tested.
- MainGame was saved with the user's existing scene edits and returned to Edit mode with the door closed. A pre-change scene copy and interaction-script copies are in Temp/restore/GarageDoor. Restored runInBackground=false after exiting Play mode.

## 2026-12-15 — Light the lower hanging-lamp corridor

- Added eight dim green-white point lights aligned with the existing hanging lamps in Bloodpool_complex_SM-96m, under a Lower Corridor Lighting group in MainGame. Added small emissive bulbs sharing Assets/Materials/LowerCorridorBulb.mat. The corridor floor, wall tiles and ladder are now visible while the distance and gaps retain the existing dark, foggy atmosphere. Each light uses a 6.5 m range, 1.65 intensity and no realtime shadows.
- Saved Assets/Scenes/Prototyping/MainGame.unity with the edits already present when work began. Preserved a pre-change scene copy in Temp/restore/LowerCorridorLighting/MainGame.unity. Visually compared same-camera before/after renders in Temp/LowerCorridorLighting and confirmed eight enabled lights with no shadow casters. No new Console errors appeared. Verification used Editor camera renders, without a Play-mode traversal or standalone performance test. Left MainGame in Edit mode.

## 2026-12-15 — Ladder descent confirmation and lower-floor arrival

- Added an E interaction at the upper ladder with 下に降りますか？ and はい / いいえ through the existing confirmation UI. No or Escape leaves the player upstairs. Yes places the player beside the lower ladder at (170.20, -7.195, 88.20), facing along the corridor. The CharacterController is temporarily disabled for the move and restored afterward. A blocked arrival is refused with 今は降りられない。
- Added Assets/_Scripts/Systems/LadderTransition.cs, extended PlayerItemInteraction.cs for ladder prompts, and added teleport camera refresh to ExplorationCameraRig.cs. Saved the Ladder Descent hierarchy with an editable Lower Floor Arrival marker, a dedicated upper-landing view and a moving lower-corridor camera zone in Assets/Scenes/Prototyping/MainGame.unity. The lower camera cuts across floors immediately and tracks subsequent walking. Existing authored cameras were preserved.
- Verification passed 24 controlled live checks covering range and E hint, Japanese question, paused confirmation, No, blocked arrival and retry, exact destination and facing, controller restoration, grounded arrival, immediate camera selection, full-character framing and 2.8 m of supported walking. Separate regressions confirmed ordinary pickup preview/collection and garage-panel confirmation still work after ladder use. Visually reviewed the lower arrival and walking captures, then corrected and reviewed the final upper prompt view. Results are in Temp/LadderReview. No new Console errors appeared. Physical keyboard/mouse input, the full lower-floor route and standalone builds were not tested.
- Saved the scene with the user's existing edits and left MainGame clean in Edit mode with runInBackground=false. Pre-change scene and script copies are in Temp/restore/LadderTransition.

## 2026-12-15 — Keep environment lighting visible with the flashlight

- Reproduced the reported darkening when the flashlight turns on. MainGame uses Built-in Forward rendering with a PC pixel-light budget of two. The Important flashlight displaced Auto environment lights on the large combined environment meshes. Raising the budget alone still caused dropped lighting in another tested view.
- Saved Render Mode = Important on the 36 fixtures under Blood Pool Practical Lights and the eight Lower Corridor Lighting lamps in Assets/Scenes/Prototyping/MainGame.unity. Their illumination now remains rendered alongside the flashlight. The final fix changes scene light priorities only. A pre-change scene copy is in Temp/restore/TorchLighting/MainGame.unity.
- Verification used fixed-camera off/on image comparisons at all three openable doors, then the actual TorchPickup equip and PlayerTorch.Toggle in Play mode at those doors and the lower ladder corridor. All four final comparisons recorded zero pixels with a luminance drop greater than 0.02 when the flashlight turned on, while pixels within its illumination became brighter. Reviewed the door and lower-corridor captures. The fluorescent fixtures retained their enabled states. Evidence is in Temp/TorchLightingReview, including live-verification.txt and live-*.png.
- An isolated GPU-synchronised lower-corridor render comparison at 960x540 averaged 2.18 ms with Auto priorities and 2.72 ms with Important priorities over 12 samples each. This measures local render cost rather than full-game FPS. Standalone builds, the complete level and every lighting condition were not tested. No new Console errors appeared. Left MainGame saved and clean in Edit mode with runInBackground=false.

## 2026-12-15 — Light the elevator cabin

- Added two warm, soft point-light fills under Elevator_SM / Elevator Interior Lighting and improved the existing Cabin Light from intensity 1.35 to 1.65. All three cabin lights use Important rendering priority to remain visible alongside the flashlight. The new lights use intensity 0.5, range 3.5 m and no shadows. They are children of the moving elevator car.
- Saved Assets/Scenes/Prototyping/MainGame.unity. Visually reviewed before/after cabin renders and a lower-landing render in Temp/ElevatorLightingReview. An Edit-mode movement check confirmed all three enabled lights moved by exactly the car's landing displacement, then restored the original car position. The floor, handrails and walls are visible with subdued warm lighting at both tested positions. A full Play-mode ride and a standalone build were not tested. No new Console errors appeared. Left MainGame saved in Edit mode. Pre-change scene copy is in Temp/restore/ElevatorLighting/MainGame.unity.

## 2026-12-15 — Carry the inside elevator trigger and camera with the cabin

- Reparented TriggerZone Inside the Elevator (its existing name includes a trailing space) and CC-FInalStage Elevator Inside to Elevator_SM, preserving the trigger's world bounds and the camera's world position, rotation and lens. Both now travel with the elevator car. Corrected the inside trigger's camera reference from the outside elevator view to the intended inside camera, and raised its zone priority from 10 to 20 so it stays selected during the ride.
- Saved Assets/Scenes/Prototyping/MainGame.unity. Live verification used the normal landing interaction, boarding and inside ride panel to complete a downward ride and an upward return. Across 2,941 sampled updates the camera offset, trigger offset, player containment and live inside camera remained correct. Exiting the cabin released the inside zone and selected the outside elevator view. Reviewed upper/lower landing captures in Temp/ElevatorCameraReview. Physical keyboard input and standalone builds were not tested. No new Console errors appeared.
- Left MainGame clean in Edit mode with runInBackground=false. Preserved a pre-change scene copy in Temp/restore/ElevatorCamera/MainGame.unity. Verification helpers and captures remain outside Assets.

## 2026-12-15 — Slow the elevator ride slightly

- Increased Blood Pool Elevator travel time from 6 to 8 seconds per floor in Assets/Scenes/Prototyping/MainGame.unity, reducing its average travel speed by 25%. Door timing remains 0.8 seconds.
- Verified the saved component values and clean Edit-mode scene. A new Play-mode ride was not run for this timing-only adjustment. Preserved a scene copy in Temp/restore/ElevatorSpeed/MainGame.unity and added an Undo step.

## 2026-12-15 — Remove the visible brick walls around the elevator cage

- Removed the 28 elevator-shaft wall triangles from MainGame's Bloodpool_complex_SM-84m renderer using Assets/Generated/ElevatorShaftCutaway.asset. Preserved the 32 unrelated triangles in that combined mesh. The derived mesh keeps the source materials and vertex data, with bounds fitted to its remaining visible geometry. The original shared model asset remains available to other instances.
- Saved Assets/Scenes/Prototyping/MainGame.unity with the scene-specific cutaway mesh. Retained the original 60-triangle MeshCollider as an invisible shaft barrier. Visually compared the same inside-camera position halfway through the ride before/after and reviewed both landing positions. The brick wall directly behind the cage is absent in the mid-ride result. Evidence is in Temp/ElevatorShaftReview. Restored the car after temporary Edit-mode positioning. A new Play-mode ride and a standalone build were not tested. No new Console errors appeared. Left MainGame saved and clean in Edit mode.
- Preserved a pre-change scene copy in Temp/restore/ElevatorShaftCutaway/MainGame.unity and an Undo step for the mesh assignment.

## 2026-12-16 — Correct elevator surround removal

- Corrected the previous wall-removal misunderstanding: restored the original 60-triangle brick shaft mesh on Bloodpool_complex_SM-84m. Removed the mottled concrete/plaster surround near the elevator cage from Bloodpool_complex_SM-17m instead. The scene-specific Assets/Generated/ElevatorGateSurroundCutaway.asset retains 704 of the original 1,053 triangles, preserving the other parts of the combined model and its material/vertex data.
- Saved Assets/Scenes/Prototyping/MainGame.unity. Original MeshColliders remain in place, and the metal cage doors, cabin, moving camera and trigger were preserved. The old brick-cutaway asset is now unused by SM-84m.
- Visually reviewed the corrected inside-camera renders at both landings and midway through the shaft in Temp/ElevatorSurroundReview. The mottled surround no longer blocks the cabin view; the brick wall is visible behind the cage midway through the ride. Verified the original brick mesh assignment, original 1,053-triangle surround collider, enabled renderer, restored upper car position and clean saved scene. No new Console errors appeared after the baseline cursor. Verification used temporary Edit-mode positioning; a new Play-mode ride and standalone build were not tested.
- Preserved a pre-correction scene copy in Temp/restore/ElevatorSurroundCorrection/MainGame.unity.

## 2026-12-21 — Replace the MainGame zombies with the PSX girl

- Swapped the visuals on the shared enemy prefab Assets/Prefabs/PS1_Zombie.prefab for the imported textured PSX girl. All four MainGame placements inherit the swap, including the placement that starts inactive. Their spawn positions, health values, player references, colliders, navigation and audio setup carried over.
- Added five animation clips fitted to the girl's rig and an animator override under Assets/SketchFabs/PSX_dead_girl/Enemy Animations. The enemy still uses its existing idle, pursuit, attack, hit and death states. The walk clip retains both footstep events, and the camera bundled in the model is inactive.
- Checked all four placements and previewed the model in its retargeted poses. A 260-frame MainGame Play-mode check confirmed idle motion, NavMesh pursuit, an attack that lowered player health from 50 to 40, a focused-hit reaction, and death with the collider disabled. No gameplay errors appeared in this check. The Unity CLI's legacy command-name lookup logged separate Editor errors. Standalone builds were not tested.
- Left Unity in Edit mode with the pre-existing unsaved scene edits still open. MainGame's scene file was unchanged by the swap. The pre-swap prefab copy and Play-mode results are in Temp/PSXGirlSwap.

## 2026-12-21 — Give the PSX girl her bundled attack and match player height

- The PSX girl now uses the Armature|attack clip from girl.fbx. Updated Assets/SketchFabs/PSX_dead_girl/Enemy Animations/Attack.anim to use the model's own skeleton curves, with floor alignment and the net forward travel removed so the attack stays with the enemy.
- Resized the model and hit capsule in Assets/Prefabs/PS1_Zombie.prefab to about 1.77 m, matching the MainGame player's standing height. Set the girl's damage delay to 0.98 seconds to line up with her forward swing. Assets/_Scripts/Zombie/ZombieAI.cs exposes this timing and defaults to the previous 0.50 seconds for existing enemies.
- Unity compiled successfully. Checked the sizing and timing on all four MainGame placements and compared the bundled clip's rig curves against the saved attack. A 380-frame Play-mode check measured the attack dealing 10 damage at 0.988 seconds and confirmed pursuit, hit reaction and death. The Unity CLI logged its legacy command-name lookup error. No gameplay errors appeared. Standalone builds were not tested.
- Left Unity in Edit mode with the existing unsaved scene edits open. MainGame.unity was unchanged on disk. The original prefab and attack clip copies, pose preview, and Play-mode results are in Temp/PSXGirlAttack.

## 2026-12-21 — Give the PSX girl an upright walk and slower attacks

- Replaced the zombie-derived walk in Assets/SketchFabs/PSX_dead_girl/Enemy Animations/Walk.anim with an upright walk adapted from the secretary's Walk Forwards clip. The loop has alternating strides, keeps the girl's arm pose, and triggers footsteps as her feet come down. MainGame's existing navigation speed still drives her movement.
- Slowed her bundled attack in Assets/SketchFabs/PSX_dead_girl/Enemy Animations/Attack.anim by 37.5%. The shared enemy prefab Assets/Prefabs/PS1_Zombie.prefab now applies damage after 1.57 seconds and waits another 1.80 seconds before the next attack can start.
- Reviewed four walk poses from front and side angles, checked both footstep events and verified the saved animation and timing on all four MainGame placements. A 1,146-frame Play-mode test confirmed pursuit, a first hit after 1.577 seconds, and a second hit 3.379 seconds later. Hit reaction and death also passed. The Unity CLI logged its legacy command-name lookup error. There were no gameplay errors during the test. Standalone builds were not tested.
- Returned to Edit mode with the existing unsaved scene edits open. The preview, Play-mode result and pre-change prefab and clip copies are in Temp/PSXGirlWalk.

## 2026-12-21 — Give the PSX girl a shuffling idle

- Replaced the idle in Assets/SketchFabs/PSX_dead_girl/Enemy Animations/Idle.anim with an original 7.2-second loop. The girl pauses, shifts her weight, snaps her head and shoulders, and takes short uneven steps before returning to her stance. The motion stays near the spawn point.
- Reviewed the poses from two angles and verified the start and end match across all 83 animation curves. All four MainGame placements inherit the new idle. A 2,550-frame Play-mode test completed a full idle loop with zero spawn drift and verified the transition to pursuit, both attack timings, hit reaction and death. The Unity CLI logged its legacy command-name lookup error. There were no gameplay errors during the test. Standalone builds were not tested.
- Left Unity in Edit mode with the existing unsaved scene edits open. The old idle clip, pose preview and Play-mode results are in Temp/PSXGirlIdle.

## 2026-12-21 — Add the PSX girl's twitchy patrol and fix melee feedback

- The PSX girl now alternates brief pauses with slow patrol steps within about 2.1 metres of her spawn. The patrol layers her idle head and shoulder twitches over the walking stride and switches to pursuit when she sees the player. Updated Assets/_Scripts/Zombie/ZombieAI.cs, Assets/Prefabs/PS1_Zombie.prefab, Assets/Art/Animations/Zombie/Mixamo/Zombie.controller and added Assets/SketchFabs/PSX_dead_girl/Enemy Animations/Wander.anim.
- The forward swing now sweeps the animated hand against the player's collider during a contact window in Attack.anim. A swing applies damage once, and stepping out of reach or putting a wall between the characters avoids the hit.
- Updated Assets/_Scripts/Player/Health Manager.cs, TankControls.cs, PlayerShove.cs and Assets/_Scripts/Gun/GunController.cs so a confirmed hit interrupts the player's current animation with a short flinch and brief input lock. Lethal hits go straight into the death animation. The blood effect starts at the impact on the visible side of the player. Both particle emitters in Assets/Art/VFX/VFX_Blood_01.prefab now face the camera, and their old mesh rotation no longer turns the effect edge-on.
- Unity compiled successfully and all four MainGame placements were checked. The final 3,753-frame Play-mode check covered unalerted patrol and head movement, two successful hits with blood and flinch, a dodged swing, a swing blocked by a wall, and lethal damage. The saved blood effect was also rendered from three angles and showed the same visible coverage in each. The Console recorded legacy Unity CLI command-name errors and no gameplay errors. Standalone builds were not tested.
- Left Unity in Edit mode with the existing unsaved scene edits open. The MainGame scene and Japanese font files are unchanged on disk from the start of this task. Verification and asset backups are in Temp/PSXGirlPatrol.

## 2026-12-24 — Add the uploaded adaptive horror audio

- Added the supplied Closing In, Last Pulse, Still Air and both Final Hallway recordings under Assets/Audio/NoDawnMusic. Kept all five original WAV files intact and imported them for streaming playback; added an eight-second room-tone crop from Still Air's existing 24–32-second section.
- Added Assets/_Scripts/Systems/HorrorAudioDirector.cs and connected it in Assets/Scenes/Prototyping/MainGame.unity. Exploration moves into proximity tension and combat, then into aftermath when the last engaged enemy is defeated. Other surviving enemies keep combat active; escaping a living enemy does not trigger the defeated-enemy aftermath. New threats interrupt aftermath. Different-floor enemies are filtered out.
- Connected all three Last Hallway camera zones, defaulting to Rusted Strings with Extended available in the Inspector. Playback continues across camera cuts, pauses with the game and softens during dialogue. Crossfaded playback ranges skip Last Pulse's baked proximity introduction. Disabled the previous looping background Audio source to prevent music stacking. Added AUDIO_IMPLEMENTATION.md with controls and playback ranges.
- Exposed read-only awareness in Assets/_Scripts/Zombie/ZombieAI.cs, Assets/EnemyTypes/Dog/Runtime/DogEnemyAI.cs and Assets/EnemyTypes/scissors/Animated/Runtime/ScissorsEnemyAI.cs. Recorded bullet-hit time for awareness without changing hit reactions, damage or movement. Unity also serialized its generated Japanese font glyph cache in Assets/Resources/Japanese/JapaneseFont.asset while saving assets, and refreshed the output camera's existing editor-driven pose/lens values when saving MainGame.
- Unity compilation succeeded. All 23 controlled Play-mode checks passed, covering exploration/proximity/combat, two enemies, one survivor, last-enemy aftermath, interruption, escape, floor filtering, hallway camera continuity, selected variant, pause/resume, loop overlap/wrap, bounded source count and stopping playback. Temp/AdaptiveAudioVerification.txt records the results. No new Console entries appeared during the checks. A standalone build and subjective sound balance were not verified.
- Returned Unity to Edit mode and restored the original background-running setting. Work was applied to the open project at C:/Users/snlsh/Documents/GitHub/NoDawn/NoDawnHorror; the separate D: checkout was unchanged.

## 2026-12-24 — Quieter footsteps and a heel sound for the enemy girl

- Added Assets/Audio/GirlHeel.wav and assigned it through Assets/Prefabs/PS1_Zombie.prefab. ZombieAI.cs uses this recording on the girl's existing footstep animation events at 24% gain. TankControls.cs plays player steps at 25%, and ScissorsEnemyAI.cs plays its metallic steps at 35% of their previous level. Attack and combat music levels were left intact.
- Unity compiled the change and verified that all four girl placements reference the 0.8-second recording. Final perceived balance during combat has not been auditioned.

## 2026-12-24 — Dog paw contacts and lighter girl heels

- Added Assets/Audio/DogPaw.wav and a positional source on DogEnemy.prefab. DogEnemyAI.cs spaces paw contacts by distance travelled during roaming and pursuit, with lower playback gain while alerted (0.065 versus 0.11).
- Replaced Assets/Audio/GirlHeel.wav with a new heel-tip recording, filtered out low frequencies and lowered signature footstep gain in ZombieAI.cs from 0.24 to 0.08.
- Unity verified the saved dog prefab audio links and all four girl placements using the revised clip. In-game cadence and perceived loudness during a fight were not auditioned.

## 2026-12-26 — Combat audio recovery and enemy tracking

- HorrorAudioDirector.cs scans the enemies registered by ZombieAI.cs on activation. DogEnemyAI.cs retains its bite cleanup and unregisters on disable. Reset the director's encounter state on disable so stopping it during aftermath cannot leave it waiting silently for that track to finish after reactivation.
- MainGame compiled. Four active enemies matched the scene query before and after disabling and re-enabling a girl. Re-enabling the director during aftermath correctly recovered to proximity. The Editor benchmark measured 14.08 ms for 1,000 old lookups versus 0.07 ms for 1,000 iterations over the active list. This measures lookup cost only. At frame 4,564 the live Console had zero errors and warnings. A full campaign playthrough and standalone performance were not tested.

## 2026-12-26 — Area ambience during normal fights and Blood Pool sound design

- ZombieAI.cs and HorrorAudioDirector.cs now reserve encounter cues for explicitly scored enemies. Ordinary enemies leave the area's ambience running through approach, attack and defeat. Added Assets/Resources/AreaAudio/BloodPoolAmbience.wav, a 36-second original industrial ambience with a crossfade at the Blood Pool map bounds. Final Hallway retains its own cue. Updated AUDIO_IMPLEMENTATION.md.
- Unity compiled the changes. In a controlled MainGame Play-mode test, an alerted girl one metre away inside the detected Blood Pool bounds left the director in Exploration. The Blood Pool source started alongside the fading room tone. The complete map boundary and subjective balance were not playtested.

## 2026-12-26 — Balance Blood Pool ambience against nearby enemy steps

- Set the Blood Pool ambience gain in Assets/Scenes/Prototyping/MainGame.unity to 0.025, down from 0.16. In a controlled MainGame stereo listener test, placed girl and dog prefabs one metre to either side and triggered their footstep cues at gameplay gains. Isolated peaks were -83.95 dBFS (heel) and -67.84 dBFS (paw). Ambience peaked at -77.50 dBFS before and -87.43 dBFS during the fade to the quieter setting; the combined mix peaked at -67.58 dBFS. Verified through listener metering; subjective playback on speakers and a free-roaming chase were not tested.

## 2026-12-26 — Girl enemy two-swipe contact and attack sound

- Added a left-hand contact window at 0.94–1.36 seconds in Attack.anim and retained the later right-hand window. ZombieAI.cs now sweeps the active hand and consumes contact once per swing. Assigned the left hand and a new positional GirlSwing.wav sound on PS1_Zombie.prefab. Each swing plays its cue when the window opens, including on a miss.
- A controlled MainGame Play-mode test advanced the actual attack animation against the player collider. At 0.85 m, 1.0 m and 0.85 m, the two swings each dealt 10 damage. At 3 m both missed. The attack clip reference was verified; subjective audio balance was not tested.

## 2026-12-26 — Darker girl attack swipe

- Reworked Assets/Audio/GirlSwing.wav with softer highs and a lower, saturated rasp derived from the existing swipe. Duration remains 0.7 seconds and measured RMS is 0.63 dB lower. Unity reimported the clip and verified the girl prefab references it. In-game listening balance was not auditioned.

## 2026-12-26 — Restore previous girl swipe

- Restored Assets/Audio/GirlSwing.wav from its original recording and verified identical file hashes. The gritty edit is a preview outside the Unity project.

## 2026-12-26 — Death, pause and options screens

- Added Assets/_Scripts/Menu/NoDawnMenuScreen.cs with Japanese menu text, dimmed in-game scenery, rust-red selection, keyboard and mouse navigation, volume adjustment and fullscreen selection using existing saved preferences. SurvivalHUD.cs routes pause, resume, options, retry and return to title. GunMenu.cs opens the shared options screen from its shootable Settings target.
- Controlled Editor Play-mode checks covered pause, options, back, resume, lethal damage, retry restoring the player, opening title options and restoring the three shootable targets. Captured all three screens. Standalone fullscreen switching and physical keyboard/mouse navigation were not independently tested.

## 2026-12-26 — Reframe the menus around the supplied visual references

- Updated Assets/_Scripts/Menu/NoDawnMenuScreen.cs with full-scene grain and edge shading, centered death and pause choices, outlined selection, a separate bottom control strip and a two-column options layout with a ten-segment volume meter. Verified the revised screens with the MainGame menu flow in Play mode and captured all three.

## 2026-12-29 — Add an offscreen scare at the Blood Pool shutter

- GarageDoorPanel.cs now plays one positional heel click beyond the door once the shutter is fully raised. The existing fixed shot holds briefly before returning control. MainGame.unity links Assets/Audio/GarageHeelCue.wav, derived from the girl's existing heel recording.
- Verified the clip's PCM data and matching scene reference, and checked the script and scene diff for whitespace errors. Unity was closed, so the shot and mix have not been verified in Play mode.

## 2026-12-29 — Player footsteps change with the ground

- Added grass, concrete and metal recordings under Assets/Resources/Footsteps. TankControls.cs uses PlayerFootstepSurfaces.cs to sample the ground on each existing player footstep event. Terrain, named or painted surfaces and Blood Pool geometry select the new sounds, with the previous footstep as a fallback when there is no valid floor hit or clip. Playback uses the existing 0.25 gain.
- All three WAVs decoded as 0.6-second PCM clips with matched 80 ms RMS levels. Unity batch compilation succeeded for the new code, including the garage cue. The outdoor surface transitions, metal floors and garage cue still need in-game listening verification.

## 2026-12-29 — Restore outdoor footsteps and add Blood Pool machinery sounds

- TankControls.cs now plays the player’s grass, concrete and metal steps through a dedicated source at 0.20 gain. MainGame’s shared player source previously reduced footsteps to 0.025 effective gain before master volume.
- Added quiet shutter, elevator gate and motor recordings in Assets/Resources/AreaAudio. Reused a short detail from BloodPoolAmbience.wav as a positional cue on the lower landing. MechanismAudio.cs configures distance falloff. GarageDoorPanel.cs follows the shutter motion, OpenableDoor.cs plays a soft hinge cue on movement, and BloodPoolElevator.cs plays gate opening and closing, fades its travel loop, and plays the gate again at arrival.
- Unity compiled. A controlled MainGame Play-mode test verified each surface selected and played its clip, shutter playback and cancellation, elevator opening/closing/travel/arrival cues, and lower landing pipe playback. Full route and subjective listening balance were not tested. Returned Unity to Edit mode.

## 2026-12-29 — Move Rusted Strings to door2_SM3

- OpenableDoor.cs signals when a door finishes opening. HorrorAudioDirector.cs starts the existing Rusted Strings cue when door2_SM3 opens, then crossfades into the new original Distant Current cue in the final hallway. The new 42-second track is Assets/Resources/AreaAudio/FinalHallway_DistantCurrent.wav and plays at 70% of the previous hallway gain.
- Verified compilation and the open-door and hallway transitions in a controlled MainGame Play-mode check. Both exact clip names and playback starts were verified. Returned Unity to Edit mode. Full route listening and loudness were not verified.

## 2026-12-29 — Add the final hallway shutter button

- HallwayShutterButton.cs builds an illuminated red control on the far side of Rollup_door_SM2. PlayerItemInteraction.cs offers a single E press after crossing. The shutter lowers with its existing solid collider and machinery sound while movement remains available. It waits if the player steps into its path. No chase or enemy changes.
- Verified in MainGame Play mode that the hallway side cannot operate the button, the far side can, and the collider lowers from Y -19.03 to Y -21.05 and blocks a ray through the opening. The floor mount and red indicator were added after that functional check.

## 2026-12-29 — Slow the last shutter and mount its button on the wall

- MainGame.unity now has an editable Final Hallway Close Button on the far-side wall, using the original garage control's plate and button materials. HallwayShutterButton.cs lowers Rollup_door_SM2 over 5.8 seconds with the machinery cue and pauses if the player is in the shutter's path.
- Verified the panel exists in Edit mode and can be pressed from the far side in Play mode. Measured the shutter lowering to the sill at Y -21.05 and checked that its collider blocks the passage.

## 2026-12-29 — Quieter player steps and Distant Current as the main theme

- Kept the existing concrete and grass recordings and reduced the player's footstep gain in TankControls.cs from 0.20 to 0.08. HorrorAudioDirector.cs plays Distant Current during regular exploration, at a quieter setting in Blood Pool and the final hallway. Rusted Strings takes over at door2_SM3 and gives way to Distant Current in the final hallway. Blood Pool's ambience still plays underneath in its normal areas.
- Confirmed the grass and concrete WAV files were unchanged. Unity compiled and a controlled MainGame Play-mode check confirmed Distant Current at the start, Rusted Strings on the door opening, and Distant Current in the final hallway. Final loudness was not auditioned.

## 2026-12-30 — Add controller support

- Added GamepadControls.cs and connected Unity Input System gamepads to tank movement, both aim modes, firing, reload, sprint, shove, quick turn, flashlight, inventory, dialogue and environmental interactions. GunMenu.cs supports a right-stick reticle and trigger shots. Pause, death, options and confirmation screens accept controller navigation and present controller prompts. Keyboard and mouse bindings remain available.
- Unity compiled successfully. A simulated gamepad in MainGame Play mode passed checks for analog sticks, held and pressed trigger/button mappings, and release. Physical hardware, a full route playthrough, and a standalone build were not tested. The temporary test and log were kept under Temp.

## 2026-12-30 — Replace the shootable title menu with an alley patrol

- MainMenu.unity removes the foreground officer and shooting controller. TitleMenu.cs shows normal Play, Settings and Quit choices for mouse, keyboard and gamepad. The existing Options screen still opens from Settings. GunMenu.cs and MenuSceneCleanup.cs recognize the new title menu so legacy setup does not recreate the targets.
- Added TitleGirlPatrol.cs and a title-only instance of the PSX girl. Her existing wander animation plays on a short editable route in the marked foggy alley. The title actor has no combat AI, collider or navigation agent.
- Unity compiled. Play-mode checks verified movement in the marked camera region, absence of the old shooting controller, opening and backing out of Settings, and loading MainGame with Play. Captured the title screen. Physical controller input and standalone Quit were not tested.

## 2026-12-30 — Place the morgue corpse on the open tray

- Added the existing Chapa-Giratoria model as Morgue Dead Man in MainGame.unity. Posed it flat, fitted it to the tray, and placed its head at the open end. The existing texture and morgue lighting are retained.
- Verified the 1.77 m pose fits inside Bloodpool_complex_SM-61m and reviewed an editor render from the inspection side. A separate preview uses temporary fill light for visibility. No gameplay or interaction steps tested because this pass was body placement only.

## 2026-12-30 — Place the morgue key inside the corpse’s head

- MainGame.unity now includes a hidden instance of Assets/SketchFabs/Key/Model/Key.fbx under the Morgue Dead Man armature’s Head bone. Verified the scaled model fits the measured head bounds. The placement does not add a pickup, search prompt, or door lock.

## 2026-12-30 — Add the morgue first-person inspection view

- MainGame.unity now has a Morgue Body Inspection at the open tray, with an authored diagonal camera, head hotspot and local fill during inspection. MorgueInspection.cs, StoryFocusShot.cs and StoryCameraDirector.cs hold the camera until the player exits. PlayerItemInteraction.cs shows the existing Japanese Yes/No UI when inspecting the head. Mouse and controller bindings are wired, and SurvivalHUD.cs defers pause while the inspection owns the view. Yes currently shows a brief observation. The key remains hidden for the separate extraction step.
- Unity compiled. Controlled MainGame Play-mode checks verified entry from floor level, authored camera position, movement lock, local fill on and off, both prompt choices, concealed key and return to movement. Captured the prompt after it finished typing. Physical mouse and controller input were not independently tested.

## 2026-12-30 — Retrieve the morgue key with a closer hand shot

- MorgueInspection.cs pushes the camera close to the corpse’s head as the officer reaches in, holds during the two-second search and key reveal, then restores the original inspection frame. MorgueSearchHand.cs uses the unmodified original hand and forearm mesh proportions. The linked key model from MainGame.unity appears in her grip and is awarded once to player inventory after withdrawal.
- Unity compiled. Controlled Play-mode checks verified camera placement, the concealed search phase, key withdrawal, inventory award, and cleanup with no duplicate pickup. Reviewed and saved in-game captures of both poses.

## 2026-12-30 — Add the morgue search sound and key clink

- Added Assets/Resources/AreaAudio/MorgueSearchFoley.wav as a faded, level-controlled two-second excerpt (0.42–2.42 s) of the supplied tanweraman-flesh-growing-horror-392360.mp3. Added the generated soft MorgueKeyClink.wav in the same folder. MorgueInspection.cs plays the positional search sound during the actual search and the clink from the hand when the key is obtained.
- Controlled MainGame Play-mode check verified both sound sources at their matching animation phases, inventory acquisition, and cleanup with no lingering playback or repeat pickup. Final balance was not auditioned by ear.

## 2026-12-30 — Lock door2_SM3 with the morgue key

- Configured only door2_SM3 in MainGame.unity to require the morgue key. OpenableDoor.cs checks the player's KeyInventory before opening and PlayerItemInteraction.cs displays the Japanese locked-door message. MorgueInspection.cs grants the shared key ID. The key remains in inventory and the door remains unlocked for the current run.
- Controlled MainGame Play-mode test confirmed the locked door stays shut and silent before acquiring the key, the real morgue search awards it, the door opens afterward, and the existing Rusted Strings track starts only when the opening finishes.

## 2026-12-30 — Add two walking cockroaches to the morgue tray

- MainGame.unity adds two scene instances of giant_cockroach.fbx on the tray, sized to 6.5 cm and 5.2 cm. MorgueTrayRoach.cs moves each along its own tray path using the asset's imported walking clip with offset timings.
- Unity compiled and a batch Play-mode check confirmed both roaches moved, their rig poses changed, and both projected inside the inspection camera frame. A rendered visual pass has not been done.

## 2026-12-30 — Right the morgue cockroaches and add two more

- MainGame.unity now contains four walking cockroaches. Corrected the original models' roll while aligning their forward axes, reseated them at tray height, and added two small roaches with their own paths and animation offsets.
- MainGame Play mode sampled 306 frames. All four moved and their wings stayed above their feet, with at least 5.1 mm of separation.

## 2026-12-30 — Require close range for interaction prompts

- InteractionReach.cs enforces a shared horizontal cap of 0.9 m, honors shorter object settings, and checks vertical separation. MorgueInspection.cs, OpenableDoor.cs, GarageDoorPanel.cs, HallwayShutterButton.cs, BloodPoolElevator.cs, LadderTransition.cs, DialogueSystem.cs and PlayerItemInteraction.cs use the same limit. PickupItem.cs and DialogueInteractable.cs show the reduced reach for new objects and in Scene view gizmos.
- Controlled MainGame Play-mode sampling found valid close positions and rejected 1.22 m positions at all three active hinged doors, the morgue, garage control, ladder, final shutter button, torch pickup, both elevator call panels and car dialogue. The sample did not include a complete walkthrough.

## 2026-12-31 — Furnish the Blood Pool morgue

- MainGame.unity now has an autopsy table with a drain and headrest, an instrument cart, an enamel scrub sink, and a rack with folded linen and bottles under Morgue Furnishings. Added low-resolution patina and materials in Assets/Art/MorgueProps, simple collision on the four furnishings, and a cool spot over the table.
- Reviewed editor renders from the authored room camera and a closer view. A 33-sample capsule check found no new prop blocking the direct route from the room entry to the corpse tray. Manual playthrough and navigation around the full room were not tested.

## 2027-01-01 — Dress Blood Pool as a hospital and detention wing

- Placed an abandoned wheelchair in the morgue, a concrete waiting bench and two lockers at the lower elevator landing, and a power cabinet in the service corridor. The props are grouped under Blood Pool - Ward and Detention Props in Assets/Scenes/Prototyping/MainGame.unity. Assets/Art/BloodPoolDressing contains Unity-ready models and textures derived from the supplied PSX sampler and materials for both supplied packs.
- Reviewed three Unity editor renders and confirmed the props render with the scene's existing lighting. Checked 33 capsule samples along each of the morgue approach, elevator landing crossing, and entrance to the final hallway. No new solid prop blocked those paths. A full Play Mode walkthrough and the authored camera transitions were not tested.

## 2027-01-02 — Furnish the first morgue room

- Added two surgical tables and two stocked book cabinets under Morgue - First Room in Assets/Scenes/Prototyping/MainGame.unity using the existing autopsy table and OFFICE models.
- Reviewed Unity renders and checked the central aisle at 51 points against the new colliders. The full route was not playtested.

## 2027-01-02 — Refit the first morgue room

- Replaced the wooden bookcases with enamel and glass medical cabinets, a lit steel worktop, stool, jars, case notes, gloves and instrument tray. Added tiled lower walls, linen shelving and a floor drain around the two surgical tables. Saved in Assets/Scenes/Prototyping/MainGame.unity with meshes and materials in Assets/Art/MorgueProps.
- Reviewed Unity editor previews, verified mesh and material references and checked 51 points down the central aisle against room colliders. No new console errors during this edit. Full gameplay and flashlight behavior remain untested.

## 2027-01-02 — Age the second morgue room

- Added stained tile, worn enamel, corroded pipes, reagent cupboards, a log sheet, drain and localized lighting in Assets/Scenes/Prototyping/MainGame.unity. Added room-specific materials, textures and meshes in Assets/Art/MorgueProps.
- Reviewed editor renders from the doorway, cabinet wall and inspection viewpoint. Checked 51 positions on the approach against the morgue furnishing colliders and validated the new meshes and materials. The key search and flashlight in Play Mode were not tested.

## 2027-01-02 — Match the first morgue room’s aged tiles

- Both tiled walls in the first morgue room now use the second room’s stained ceramic material in Assets/Scenes/Prototyping/MainGame.unity. Verified both material assignments in Unity and reviewed the doorway render in Edit Mode.

## 2027-01-02 — Final shutter and endless first-person spiral

- Once the last shutter fully closes, the officer reacts with the timed Japanese subtitle 「ここは……どこ？」. A 4.2-second overhead shot moves down the shaft before first-person walking begins. The lower landing returns the player one turn up at the same horizontal position and heading. Mouse and right-stick look, strafing, sprinting and inventory are available during the descent.
- Changed Assets/_Scripts/Systems/HallwayShutterButton.cs, SpiralDescent.cs and PlayerInspection.cs plus Assets/_Scripts/Player/TankControls.cs.
- Unity compiled successfully. A controlled Play Mode test activated the shutter, observed the overhead shot and first-person handoff, and simulated three laps using the character controller. Each wrap returned to the matching deck at Y -26.17. Manual input, subtitle appearance and the full playthrough remain unverified. The editor reported five duplicate serialized fields in DogEnemyAI and ScissorsEnemyAI.

## 2027-01-02 — Delay the spiral reveal and slow first-person sprint

- SpiralDescent.cs holds the authored final hallway camera after closure until the player clears the frame. The Japanese reaction now plays during the overhead shot. TankControls.cs uses 1.35 times walking speed for spiral sprinting, down from the player’s 2 times multiplier.
- Unity compiled successfully. In Play Mode the officer stayed in the gate shot until moved out. The overhead shot appeared at 0.10 seconds, dialogue ran from 0.55 to 3.16 seconds, and first person started at 4.20 seconds. Sprint tuning was checked in code only.

## 2027-01-02 — Highlight the chase shutter and fix close-range use

- MainGame.unity and Assets/Materials/FinalShutterButton.mat give the exit button a warm spotlight and glowing red cap. HallwayShutterButton.cs accepts presses within 2.15 metres on the exit side, including right against the panel. The obstruction check still waits for the player to clear the shutter.
- Reviewed a gate-camera render and verified the prompt at the panel and near the centre of the doorway, plus rejection outside range and on the approach side. Compiled successfully. With the Play Mode clock stalled, manually stepped the shutter update through closure and confirmed the prompt cleared. A real-time chase was not tested.
