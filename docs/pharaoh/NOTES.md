# Pharaoh — working notes

Dated entries use the names of their time: before the 2026-12-23 rename the pack was `Team5885` and the robot files `Robot5885*`.

## Status
- [x] Docs read (summary below), behaviour spec extracted (`behaviour-spec.md`)
- [x] Modpack scaffolded via `Tools/Modding/Create Modpack Folder` logic: mod `Team5885`, robot `5885` (id `Robot5885`), turret template
- [x] `Pharaoh.cs` written (compiles)
- [x] Model: AdvantageScope GLBs → assembled, simplified FBX (Blender)
- [x] Prefab: model, colliders, joints, rollers, drivetrain, bumpers, preloads, four-bar, curtain (now a stock XPBD net, see "Curtain net")
- [x] Tuning: intake, feed path, hub shot table (sim-calibrated, see "Shooter rework")
- [x] Long passes: shooter rework reaches the full sim field (~14.5 m), ±1 m spread (2026-12-21, see "Shooter rework" and "Pass hood floor")
- [x] Release prep: bumpers (alliance + vanity), LEDs, tutorial cards, menu + spawn prefabs, penalty setup, metadata (2026-12-20, see "Release prep" below)
- [x] Modpack builds: `Build Selected Modpack (Assets + Code)` → `BuiltMods/rebuilt_team5885/standalonewindows64/`
- [x] Windows hopper test build installed locally (2026-12-21, Team5885 1.0.0). See "Local test build" below.
- [x] Steam Workshop upload (2026-12-21): item 3860723535, https://steamcommunity.com/sharedfiles/filedetails/?id=3860723535. See "Workshop upload" under Decisions

## Hopper guides and agitation

This supersedes the gate, floor and corner fill described in the older notes below.

- `Physics/IntakeFloor` replaces the snap-shut `HopperFrontGate`. Its hinge is over the drum lip at (0, 0.19, 0.351) (it was at z 0.317 until 2026-12-22, see "Spindexer jam and throughput"). Its outer edge follows the four-bar near the lower roller until the support stands vertical. It opens below 34.4° during pickup and ejection. It stays under the pile through idle, agitation and stow. The curtain, arm targets and roller speeds are unchanged.
- `Physics/DrumFill/FrontFoamL` and `FrontFoamR` cover the front modules. The right inner edge must clear a ball carried by a flap. Extending it into the drum locked the rotor in testing. Shorter mouth deflectors and longer fuel-only side walls guide fuel over the bumper.
- The three `RearRamp` boxes form one inclined surface. Removed `NookFillR` and narrowed the two stationary hopper guides `Physics/TopHood` and `Physics/HoodRoof` at their outer ends to allow fuel into the rear corner. No change under `Turret` or to the kicker or shot tables.
- `Body/HopperGuides` uses the separate `ModSource/pharaoh/HopperGuidesPharaoh.blend` export in all three prefabs. Apply the bevels on copies, rotate mesh data −90° around Blender Z, join with FoamL active and use the Drive FBX recipe. Slot 0 is FoamPharaoh, slot 1 is DuctTapePharaoh. Two sloping sections of tape meet at the bend in the drum wall and cover the gap up to the turret guard. The tested ramp colliders still use the earlier footprint and slope. The deployed and top inspection renders hide the curtain for visibility.
- Play mode in Rebuilt, using the project prefab. All six single-ball drops from the rear corner and front blocks rolled into the drum. With 8 preloads and 24 more rolled in at 3 m/s in waves of four, the final geometry held 31 and 32 in two runs. Both registered 31 launches and no drops. One ball remained in the drum in the second run. A 16-ball test held the remaining nine through a mid-feed stow and launched all nine when shooting resumed. These count launches, not hub scores.

### Turret-side gap

The gap between the turret guard and front foam on the robot's left (Unity −X) has three invisible 20° guides, `Wedge-112`, `Wedge-96` and `Wedge-80`. Leave `NookFillL` in place. A temporary 31° bevel there did not improve feeding. Nine drops from y = 0.434 m cleared this area within 0.8 s in each configuration. During the loaded comparison the longest continuous stay was 2.2 s with the existing guides and 4.0 s with the bevel. Both cleared the area as the pile drained. Each run held 31, registered 30 launches and lost one ball elsewhere. Drops from above the hopper rim can still perch on the turret shield beside the lid. The bevel was discarded.

### Collision checks (2026-12-21)

The gameplay and spawn-select prefabs have the same changes. The menu has no physics. The hood, shot tables, roller settings and drive code are unchanged.

- Back into the perimeter wall at 1.2 m/s from (−5.65, −2.60), yaw 0°. `ChannelSideB` used to extend 19 mm behind the bumper. The robot stopped 1.95° crooked. Each channel side now uses two boxes to keep the inside face and fill the outside corner within the walls. The backstop ends are shorter. The bumper now seats squarely at 0.00°.
- Sweep a fuel-sized sphere toward each wall at y = 0.28 m, 53 positions per face. The channel, backstop and six drum wedges made contact up to 120 mm early at the rear and 80 mm early at the sides relative to the 350 mm chassis half-width. Trimming the backs and outer ends of the wedges preserves the sloping surfaces inside. The largest remaining offsets are 5 mm on the left and 12 mm on the right from the hopper wall and front foam. No rear contacts exceeded 2 mm early. A grid of 273,263 fuel centres inside the hopper found no newly accessible positions in the tested pose.
- With drive assist disabled for the test, park at (−3.45, −3.395), yaw 270°, deploy and stow. The rectangular intake side plates swept to 569 mm, above the 564 mm bar. The mesh vertices stayed below it. Contact moved the robot about 9 cm. Splitting each plate into a full lower section and shorter upper strip removes the empty corner while keeping the ground clearance. Peak height was 554 mm with no measurable shift in the installed build.
- Pickup and feed check at (−5.6, −1.55), yaw 270°. Start with eight preloads and roll in two groups of four at 3 m/s. Initial old and new runs each launched 16. In three further alternating pairs the old runs launched 16 each and the revised runs launched 16, 16 and 8. The cause of the short run is unknown. Four pickup-only repeats per version with LT and arm position logged held 63/64 total balls after stow with the revised boxes and 64/64 before. On a fresh start with the installed build, all 16 launched and crossed hub height on descent within 0.45 m of centre. Check pickup consistency again during driver testing.

### Local test build

1. Select `PharaohModpack.asset` with the Windows x64 target active and run `Tools/Modding/Build Selected Modpack (Assets + Code)`. A code-only build skips the prefab, mesh and material changes.
2. Copy the six files in `BuiltMods/rebuilt_team5885/standalonewindows64/` to `%USERPROFILE%\AppData\LocalLow\CascadeStudios\MoSim\Mods\rebuilt_team5885\standalonewindows64\`. Keep the platform folder. Back up the old files outside Mods to avoid duplicate mod discovery.
3. For the 2026-12-21 build all six SHA-256 hashes matched after copying. Rebuilt in Unity loaded the installed mod on startup without a robot override. The active robot had both new materials, the rear ramp and the Slick intake floor. The menu prefab has no physics and the spawn-select copy uses the same guide colliders as the stowed robot.
4. Test LT pickup, release to idle, then hold RT through the 2 s delay. Release RT partway through feeding and check that balls above the bumper tip inward as the intake stows. Resume shooting to drain the drum. Watch for a ball perching high on the shield or escaping when overfilled.

**Installed-build smoke test in the Unity editor.** The first 16-ball run stalled at the feed path. The rotor and kickers reached speed on a retry, but two balls sat by the kickers and only one launched. The cause is unresolved. On fresh starts, the eight preloads all launched, and a repeat of the 16-ball test launched ten, retained six through stow and launched those six on restart with no drops. Check for recurrence in the standalone game before release. The shooter and kicker geometry were left unchanged.

## Spindexer jam and throughput (2026-12-22)

With about 38 or more balls held, the spindexer stopped for 1-5 s at a time while shooting. Two causes:

- **Pinch at the front pocket.** Two parts reached inside the drum wall there: `Physics/IntakeFloor` (hinge z 0.317) and the solid core of `Physics/MouthRoller` (z 0.33). They held the pocket ball 0.139 m from the hub. A ball only fits between two flaps from about 0.14 m out, so it wedged between both flaps and the plate. Fix: hinge z 0.317 -> 0.351, MouthRoller z 0.33 -> 0.346. Moving only the plate made the ball wedge on the roller core instead. Keep anything at the front of the drum outside z ~0.345.
- **Torque.** With the pinch gone, a packed pile squeezed by the agitating intake could still add up to more than the rotor joint's 20 N m limit. Fix: `Spindexer/Rotor` angular YZ drive max force 20 -> 50.

A/B over the same 16 overfilled runs (first 6 s of shooting), runs with more than 0.3 s of rotor stall: original 13, both parts moved 11 (shorter stalls), torque only 2, both 2 (least total stall).

**Throughput** (stationary at the hub, field fuel rolled into the intake at 3 m/s in waves of 4, LT released, RT held until empty; 4-8 runs per row). "First 6 s" counts launches from the start of feeding. "Stalled" is runs with more than 0.3 s of rotor stall in total.

| Balls held | First 6 s before | First 6 s after | Best 3 s after | Stalled before | Stalled after |
|---|---|---|---|---|---|
| 7-8 | 1.2 | 1.3 | 2.1 | 0/4 | 0/4 |
| 15-16 | 2.5 | 2.5 | 3.5 | 0/4 | 0/4 |
| 23-24 | 2.8 | 3.0 | 3.9 | 0/4 | 0/4 |
| 31-32 | 3.0 | 3.2 | 4.1 | 0/4 | 0/4 |
| 37-38 | 2.1 | 3.2 | 4.2 | 8/8 | 0/5 |
| 41 | 2.0 | 3.1 | 4.3 | 7/7 | 1/5 (0.31 s) |

- In balls/s. The 7-8 row is low because the hopper is empty before 6 s.
- The ceiling was 5 balls/s: five pockets at 60 rpm, one ball each. The last few balls come out slowly because they ride on the flap tops before dropping into a pocket.
- Hub accuracy didn't change (97-98% within 0.45 m at full loads, 94-98% before). Stowing first, or holding LT while shooting, didn't jam either (12 runs).
- Overfilled, 4-5 balls still roll out of the front per run (6-9 before).
- One ball sometimes stayed perched at (0, 0.54, -0.24), between `RearRampInner` and the turret shield. Fixed, see the next section.
- Test trap: the match disables the robot for about 3 s between auto and teleop. That looks like a jam (hood off target, feed stopped). Discard runs that overlap it.
- Built and installed locally on 2026-12-22 (before the next section's changes).

### Gentler spindexer (2026-12-22)

The driver saw balls ping-pong off the flaps. Logging every sudden velocity change of each ball in the hopper showed the flaps' rounded top edges were the largest direct striker; in fuller loads most hits are ball on ball. Changes:

- `spindexerSpinRpm` 60 -> 50 (ceiling 4.2 balls/s). Tried at 60 again the same day, then **settled on 50** after the retest below.
- `Spindexer/Rotor` angular YZ drive max force 50 -> 120. Stowing on a full hopper and then shooting stalled the rotor at 60 rpm too (3 of 8 runs over 0.3 s, worst 1.0 s), and longer at 50 rpm (up to 4.6 s). At 50 rpm and 120: 0 of 48 stow runs (all ramp lengths).
- `Physics/DrumFill/RearRampInner` extended 4 cm towards the turret (size x 0.162, center x -0.02). At 50 rpm the perched ball stayed in 29 of 56 full runs (2 of 19 at 60, where harder hits shook it loose). With the longer ramp: 0 of 30. 2 cm still left one. The hood clears it over its whole 45-80 deg range at every turret yaw.

Hard hits (over 1 m/s change in one physics step) per ball per second, 60 -> 50 rpm: 8 balls 1.9 -> 1.2, 16 balls 2.1 -> 1.6, 24 balls 2.0 -> 1.7, 38+ balls unchanged (the packed pile jostles itself). First-6 s fire rate: about the same up to 24 balls, 3.1-3.4 -> 2.8-2.9 balls/s when full. Hub accuracy 95-100% in normal shooting. After stowing it was 92% over 16 runs against 97% over 8 with the short ramp.

Tried and rejected: 45 rpm (14% slower when full), lower flap tops (a ball gets stuck on the ledge by `FrontFoamR` at (0.187, 0.28, 0.337)), rounder flap tops (locks the rotor), flap friction and drag in the drum (little effect), dragging balls round with the rotor (strands balls).

**Retest at 60 rpm with the 120 N m limit and the longer ramp** (same loads for both speeds at 38 and 46 sent, 6 runs each):

| Sent | First 6 s, 60 / 50 rpm (balls/s) | Hard hits, 60 / 50 rpm |
|---|---|---|
| 38 | 3.2 / 3.0 | 3.1 / 2.2 |
| 46 | 3.1 / 3.1 | 2.8 / 2.6 |

- So the full-hopper fire rate loss at 50 rpm reported above did not hold up. Run-to-run scatter is about that size.
- At 60 rpm: no stall over 0.3 s in 24 normal runs, 1 in 16 after stowing (0.40 s). Hard hits at 8, 16 and 24 balls: 1.9, 2.5, 2.6. Hub accuracy 91-98%, 92% after stowing.
- The turret-side perch did not come back at either speed. A different, rare one showed up at (-0.053, 0.607, 0.046): 1 of 28 full runs at 60 rpm, 1 of 12 at 50. Not fixed.

- The 50 rpm version was built, installed locally and driven on 2026-12-22 ("feels fine"). Published to the Workshop the same day as modpack 26.0.1, with the item now Public.

## Decisions
- **Names**: modpack `Wiredcats5885 Pharaoh` (renamed from `Wiredcats5885` on 2026-12-23, see `docs/RELEASING.md`), asset `PharaohModpack`, author `FRC 5885 Wiredcats`, team name `Wiredcats`, robot display name `Pharaoh` (stock convention: `teamName` = team, `mainRobot.displayName` = robot name). Set in `PharaohModpack.asset` / `Pharaoh.asset`.
- **Model source**: AdvantageScope GLBs, not CAD (Inventor licence gone). Fasteners/bearings stripped, decimated.
- **Rest pose** of the prefab: intake stowed (116°), hood 80°, turret 0°. Joint targets are offsets from that.
- **Controls mapping** (real driver, `RobotContainer.configureButtonBindings` → MoSim Rebuilt input). The mod can't rebind the game's input map, so it reads whichever action sits on the real button. Operator controller, operator panel and manual mode are left out on purpose.
  | Real | MoSim action (pad / keyboard) | Behaviour |
  |---|---|---|
  | RT shoot | `AutoShoot` (RT / K) | track, spin up, hood, feed when ready; passes once past the hub centre; agitates the intake |
  | LT intake | `Intake` (LT / Shift) | deploy to 7°, rollers on; release → stays deployed |
  | LB stow | `ManualShoot` (LB / Q) | stow intake (116°), overrides LT |
  | B outtake | `RobotSpecial3` (B / O) | intake extends, intake/spindexer/kicker at −4 V |
  | Left-stick click (sprint) | `AutoPass` (RB / E) | drive assist off until the drive stick returns to centre. The map has no left-stick click, so it sits on a spare button |
  - Unused: `Stow` (D-pad down), `RobotSpecial1` (Y), `RobotSpecial2` (X). The POV-left LED test pattern is not ported.
  - RT and B are WPILib commands that both require the hopper: the one pressed last interrupts the other, which stays off until re-pressed (`Pharaoh.UpdateCommands()`). B also requires the intake, so while it runs LT/LB/RT don't move the intake. On release the intake's default command restarts in INITIAL: the intake stays extended, rollers off, and RT then agitates at once (no 2 s wait, unlike DEPLOYED).
  - The shoot drive multiplier (0.20 shoot / 0.33 pass) is picked once when RT is pressed, like `SlowDriveSpeedCommand.initialize()`.
- No climber (the real robot has none).
- Turret feed-forward uses chassis yaw rate (mod asmdef can't reference InputSystem).
- Shot tables are indexed by **2D distance** from the SWM lookahead point (like the real LaunchCalculator).
  Real tables are the starting point; sim RPMs will need recalibration because sim flywheel physics differ.

## Docs digest (things that bit or matter)
- Rebuilt drivetrain: use `Drivetrain Variant.prefab` (fuel won't phase through wheels). DriveController: motor `Neo1_1` (no FOC), gear 6.75, wheel 3.888 in (colson → bite 0), weight incl. bumpers+battery, friction 1.3, mech loss 1.5–3.5.
- Fuel layer = `GamePiece1` (inner `GamePieceAlt`). Penalty setup for Rebuilt: bumper colliders (tag `Bumpers`) + `FlywheelPenaltyTagger` (layer GamePiece1) on main flywheel.
- Interaction rollers: `Guess Interaction Roller` from a selected roller mesh; motor enum sets torque/rpm cap.
- Spindexer physics: many small, non-squat rollers work better than a few big plate rollers.
- Bumpers: robot script `bumpers` dropdown → Bumper Meshes + Material Index + red/blue materials; same on spawn prefab's `SpawnpointSelectionSettings`. Vanity: Allow Vanity, Disable/Enable On Vanity.
- Menu prefab: Animator root, unpack game prefab, **Strip Components**. Spawn prefab: Rigidbody mass 98 / drag 4 / angular drag 5 / COM 0, **Strip Components (Keep Colliders)**, bumper meshes, bumper tag on bumper colliders.
- Local test: `Tools/Modding/Robot Variant Switcher`; build: select modpack asset → `Tools/Modding/Build Selected Modpack (Assets + Code)` → `BuiltMods/`.
- Upload: `Tools/Modding/Steam Workshop Uploader` (needs Steam) — **left for the team to do**.
- **Workshop upload** (metadata added 2026-12-21): `PharaohModpack_WorkshopMetadata.asset` beside the modpack. Title and description are copied from the modpack. The preview is `WorkshopPreview.jpg`, a copy of `renders/workshop_shooting_red.jpg` (it was `WiredcatsLogo.png` up to 26.0.1; Workshop mods show their Workshop preview there). Visibility is Private for the first upload, and the only tag is the automatic `Rebuilt`.
  - **Build All Platforms + Stage** needs the Mac and Linux Build Support (Mono) modules for Unity 2023.2.22f1. Only Windows was installed on 2026-12-21. Staging refuses to stage without all three builds. The build goes to `BuiltMods/rebuilt_wiredcats5885_pharaoh/` since the 2026-12-23 rename (older builds: `rebuilt_wiredcats5885`, `rebuilt_team5885`).
  - The first upload saves `publishedFileId` (now 3860723535) into the metadata asset, so commit it after uploading. Without that id the next upload creates a duplicate item. Only the uploading Steam account can update the item.
  - Every upload also sends the asset's visibility. Once the item is public on Steam, set the asset to Public too. Otherwise the next update hides the item again.
  - Workshop page images (2026-12-21): `renders/workshop_front_intake_blue` (neutral zone, intake down) and `renders/workshop_shooting_red` (red zone, shot frozen mid-air, fuel in the hopper). Each is saved as a 1920×1080 PNG and a JPG under 1 MB, so either JPG also works as the main preview. They were rendered in play mode with a temporary URP camera copied from `BlueMainCamera`, post-processing on.
    - For red bumpers in play mode, call `RobotBase.SetAlliance(Red)` and then the private `ApplyAllianceVisuals()`. Also null the turret's private `defaultMap`. Otherwise the turret keeps the blue hub it cached at spawn, and from the red zone `UpdateTarget()` treats the shot as a pass.
    - To move fuel by hand, set `transform.position`. `Physics.SyncTransforms()` overwrites a bare `rb.position` with the old transform.
  - Every build stamps `assetBundleName: rebuilt_wiredcats5885_pharaoh_assets` into about 50 `.meta` files, some of them shared assets that belong to other mods' bundles. Don't commit them. `git restore` them after building, since the build sets the names again each time.
  - After subscribing on Steam, remove the hand-installed copy from `LocalLow\CascadeStudios\MoSim\Mods`. Otherwise the game finds the mod twice.

## Four-bar intake (added 2026-12-20)
- The FBX splits the intake into `IntakeArm` (pin A, the driven link), `IntakeCoupler` (pin B, which carries the rollers) and `IntakeFollower` (pin D).
- In the prefab, `Intake` is the arm joint at A. `Intake/IntakeCoupler` holds the side-plate colliders and the roller group. `IntakeFollower` sits at the root and is visual only.
- `Pharaoh.UpdateFourBar()` solves the linkage from the arm's simulated angle and sets the coupler and follower rotations. It runs in FixedUpdate and again in LateUpdate.
  - Driven-link angle = code + 7.426°. Link lengths: AB 0.20319 m, BC 0.12508 m, CD 0.20320 m.
  - Open branch: C = B + a·u + h·n.
- Verified in play mode at code 7: coupler 53.97° (analytic 53.91°), follower 122.15° (analytic 122.07°). Pin C agrees from both links to within 0.1 mm, and the rollers are at (0.157, 0.595) and (0.223, 0.574).
- The side-plate boxes are trimmed so they clear the floor by 2.3 cm when fully deployed. Their front ends follow the plate mesh and they use SlickPharaoh (see "Pile beaching").
- Pickup works (2026-12-20). What it took:
  - **Grip bumper on the intake side**, copied from CC.
    - `Bumper3` (front) uses NoFricBounce and excludes GamePiece1 (mask 4096).
    - A duplicate, `Bumper3Grip`, uses the Grip material, excludeLayers 28671 and includeLayers 4096, so it collides only with fuel.
    - Fuel's own material has friction 0.1. Against a plain bumper the ball just spins in place under the rollers.
  - Intake rollers: radius 2.4 in, squish 2.2 in, stiffness 500, at **+2400 rpm**. Positive rpm = pull in.
    - Behaviour is bimodal: a ball either pins or gets launched up at ~5.7 m/s. At 1200–1700 rpm some balls pin; at 2400 all get through.
  - Launched balls are caught by the curtain net and, above it, `Physics/IntakeLid` (see "Spindexer and hopper rework" and "Curtain net").
  - Tried and dropped: a hidden ramp in front of the bumper, a belt-mode lift roller, and reversing the roller direction (reversed kicks balls out at first contact).
- Fuel collider facts:
  - `Sphere`: GamePiece1, r = 0.075, excludes GamePiece1 (no ball-ball contact on this layer).
  - `Fuel Sphere`: GamePieceAlt, r = 0.070, handles ball-ball contact.

## Pile beaching (2026-12-21)
In driver testing the robot beached in fuel clusters only when driving intake-first. The sides and back don't beach. The real robot beaches too, but needs a bigger pile.
- Cause: in the deployed pose (coupler 54°), the `IntakeCoupler/Physics/SideL`/`SideR` boxes slant forward like a ski tip. Their leading edge rises from (y 0.023, z 0.518) to (0.139, 0.678) in the robot frame. Balls that straddle a plate go under that edge and lift the nose. After 2–3 cm of lift, balls slide under the 57 mm bumper gap and the `Physics/Chassis` belly lands on them (robot y 0.065, flat).
  - The plate mesh slants too, but its top-front corner is chamfered (plate-local outline (51,110) → (77,89) → (99,12) mm, y up, z front). The upper strip stuck out about 5 cm past it at ball-top height (0.12–0.14 m).
  - The boxes had no PhysicMaterial (friction 0.6).
- Fix (gameplay and spawn-select prefabs): both plate boxes use SlickPharaoh. The lower box ends at z 0.120 (was 0.1365): center z −0.00825, size 0.2565. The upper strip ends at z 0.089 (was 0.1365): center z 0.01925, size 0.1395. Only the front ends moved, so the stowed height and trench clearance can't increase.
- Test: a hex-packed single-layer block of fuel 2.4 m wide, 0.6/1.0/1.4 m deep, starting at x −1.0. Robot at (−1.95, z ∈ {−0.3, 0, 0.3}), full stick for 2.5 s, intake deployed with rollers off, and with LT held. "Stuck" = didn't get through (max x < 2.2; the drive assist stops it at ~2.6 near the bump).
  - Before (two batches): 27/35 stuck. Furthest x in 1.4 m piles averaged 0.6–1.1. 33–39 balls held after the LT runs.
  - After (live test and installed prefab): 18/36 stuck. Furthest x in 1.4 m piles was 1.5–1.8. 69 balls held in each batch. 0.6 m piles mostly get through, and 1.4 m piles still beach.
  - Sides and back, stowed: 0/18 stuck before and 0/10 after (some end tilted on one ball after crossing). The plates are stowed in those runs.
- A second round ended the lower box at z 0.080, 4 cm inside the mesh (3/18 stuck, 72 balls held). The driver asked to go back to the first round, so it was reverted.
- Tried and dropped:
  - Two-noodle bumper colliders and frictionless side bumpers. They fixed side beaching in this dense test, but driver testing shows the sides don't beach, so the bumpers are unchanged.
  - Shortening `Bumper3Grip` to the mouth width. It didn't reduce beaching beyond the plate change and roughly halved pickup.
  - Turning `Bumper3Grip` off. Pickup stopped and beaching barely changed.

## Hopper dead-zone fill (from the director)
The real robot has foam and tape filling dead zones, which the CAD doesn't show. Balls may only be in the round spindexer drum or above it.
- Drum: centre (x 0.045, z 0.115) in the robot frame, radius ~0.175.
- `Physics/DrumFill/Wedge*` are tilted boxes around the outside of the drum wall, sloping down into the drum (20°; the front corners `Wedge±58`, `Wedge±68/70`, `Wedge-80`, `WedgeCornerFL` 35°, so balls can't arch-jam on them). Inner edges sit at ~0.305 m, just above the drum wall.
- The preloads were moved to positions where balls settle in this layout.

## Feed path learnings
- `RollerGroup.Stop()` is a one-frame override, so calling it in Shooting() blocked the base class's Feed() in the same tick. StopFeed now uses SetRpm(0).
- The 5885 robot scores its preloads from the spawn position: 5 of 8 in about 6 s, with blue auto fuel score at +16.
- `RollerGroup.GetAverage*Rpm` returns the multiplier (a framework bug), so the at-speed check reads `InteractionRoller.realRpm` instead.
- PID Max on a GenericJoint is in rad/s; keep it at 2–15.

## Release prep (2026-12-20)
- **Bumpers**: robot script `bumpers` → `Body/Bumpers` (material index 0), blue `DarkBlue.mat`, red `DarkRed.mat` (the pair most stock Rebuilt robots use). `BumperNumbers` is not listed, so it stays white.
  - Vanity: allowed, type CustomMaterial with `Black.mat` (the FBX's default `BumperFabric` is light blue and would read as blue alliance). Nothing is enabled/disabled on vanity.
  - Spawn prefab: `SpawnpointSelectionSettings` → the spawn copy of `Body/Bumpers`, index 0.
- **LEDs**: one run along the inside of the hopper and turret walls at y 0.50 (the green line in the team's photo), not a ring on the turret. 14 strips (`LEDStrip_0_LeftWall` … `LEDStrip_13_RightWall`): left wall, ten segments around the front of the turret, the turret's right side, back wall, right wall.
  - `LEDStripController` strips only lay LEDs in a straight line along the container's +X, hence the many short strips around the turret. Containers stay on the root (the default).
  - Strip `localScale` (2.6, 1, 2) with `ledSpacing` 0.0060 makes each 5 mm LED 13 × 10 mm at 15.6 mm pitch, so the run reads as continuous.
  - `PharaohLEDs` indexes LEDs continuously across all strips, so rainbow/scroll patterns run all the way round.
  - The turret strips (1–11, the arc plus `TurretSide`) sit at y 0.465 against the outer face of the turret-ring polycarb, whose rim is at y 0.4714. The ring is shorter than the hopper walls, so these strips are 35 mm lower than the wall strips (2026-12-21). Their position comes from the controller's `strips[].localPosition` (it overwrites the container transform), so edit that, not only the transform.
- **RSL** (added 2026-12-21): from an STL the team supplied (`RSL` object in the blend), on a small bracket off the back wall, right of the turret ring above the battery. Dome up, bulb centre about (0.085, 0.52, −0.31) in robot space, bracket top at y 0.513, just above the LED line. It clears the turret's swing by ~7 cm.
  - Exported on its own as `Model/RSLPharaoh.fbx`, so the main FBX is untouched. That export rotates the mesh −90° about Z first, because default FBX axes come out 90° off from the main FBX (whose export settings aren't recorded).
  - Decimated to ~2.8k tris and split by position: in Unity the bulb is material slot 0 (`RSLLens`) and the stem and bracket are slot 1 (`RSLBase`).
  - In the prefab `Body/RSL` is visual only (no collider). The lens slot uses stock `RSLOn.mat`, and the robot's RSL settings point at it: index 0, on/off = `RSLOn`/`RSLOff`. `RSLController` blinks it at 0.4 s while enabled. The menu and spawn prefabs got the same `Body/RSL` child.
  - In play mode, the default 5885 spawn uses the installed mod. A stale installation previously logged "RSL Mesh is not set". Use the Robot Variant Switcher for testing project prefab edits directly.
- **Polycarb tint** (2026-12-21): the FBX's embedded `Polycarb` (near-white, alpha 0.35) read as a milky haze in game. `PolycarbTintPharaoh.mat` (a copy, URP Lit transparent premultiply, base (0.58, 0.60, 0.62) alpha 0.64) replaces it on `Body/Drive` slot 4 (hopper walls, turret and spindexer guards) and `IntakeCoupler` slot 6 (intake side plates), in the robot, menu and spawn prefabs. The team picked 64% from a 40/52/64% comparison (`renders/polycarb_compare_opacity.png`). If the main FBX is re-exported, re-check that these two slots still point at the tint material.
- **Menu / spawn prefabs**: rebuilt from the robot's children (minus `Drivetrain`, `Preloads`, `SwmAnchor`) under the template roots.
  - Each child was put through `Editor.ComponentStrip.Strip` (menu: plain, spawn: keep colliders). The root is not stripped, so the menu keeps its Animator and the spawn keeps its Rigidbody (98 / 4 / 5, COM 0) and `SpawnpointSelectionSettings`.
  - Bumper colliders keep the `Bumpers` tag. The robot root's BoxCollider is a trigger and was not copied.
  - If the robot changes, rebuild these the same way.
- **Metadata**: `robotImage` and modpack `thumbnail` = `WiredcatsLogo.png` (team's vector logo rendered with headless Chrome, trimmed onto a transparent 512² canvas). Preload = `Fuel.prefab`. Three tutorial cards with rendered images and control text (≤ 145 px of text at the template's 28 pt). Modpack description filled in.
  - The earlier robot render was moved to `docs/pharaoh/renders/robot_render_512.png`.
- **Build side-effect**: the build stamps `assetBundleName: rebuilt_team5885_assets` into dependency `.meta` files, including stock assets with other bundle names. Snapshot the affected metadata before building and restore only the build's bundle-name changes afterward. Keep new asset GUIDs and any pre-existing edits.

## Intake curtain (added 2026-12-20)
- The real robot has a fabric curtain on a spring roller. It runs from a roller on the hopper to the intake's upper roller. Fully retracted when stowed (the two rollers end up side by side), fully extended over the front of the hopper when deployed.
- Sim version: `IntakeCurtain`, a unit cube (MeshRenderer only; its collider was removed, `IntakeLid` does its job) under the root.
  - `Pharaoh.UpdateCurtain()` stretches it every tick between `curtainHopperAnchor` (root-local (0, 0.524, 0.14)) and `curtainIntakeAnchor` (IntakeCoupler-local (0, 0.168, 0.1207), the top of the upper intake roller).
  - Length is ~0.06 m stowed and 0.54 m deployed. It is called at the end of `UpdateFourBar()`.
  - As a collider it hung too low: launched balls stalled under it on the bumper top (1 in 6 got in).
  - Superseded by "Curtain net" below. The rigid sheet is now hidden in the robot (it's still the curtain in the menu and spawn prefabs).

## Curtain net (2026-12-21)
The curtain is now a net that fuel pushes out and that holds a pile of fuel over the bumper, the way 4414's robot does it.
- **Stock component**: `MoSimLib.NetSolver` (+ `NetParentFollower`), the XPBD cloth that 1706's robot uses (`RatchetRockers.prefab`, `NetParent/Net`). It is a particle grid pinned to anchor transforms. It collides with `SphereCollider`s on `collisionLayers` (GamePiece1 = 4096 only) and pushes fuel back with impulses, with the reaction going to the robot's Rigidbody. Unity's own Cloth can't push rigidbodies, so it can't hold fuel.
- **Prefab**: `CurtainNet` (root child, active, mesh made at runtime, material `CurtainNetPharaoh.mat`: opaque, double-sided, untextured near-black (0.035) URP Lit, smoothness 0.12, so it reads as a solid black curtain; it started as a copy of CC's hex `Net 2.mat`). Anchor transforms `CurtainNetAnchors/Hopper_0..11` (root, (x, 0.524, 0.14)) and `Intake/IntakeCoupler/CurtainNetAnchors/Intake_0..11` (coupler, (x, 0.168, 0.1207)), x = −0.33..0.33. The sides are free, as on the real curtain.
- **Settings**: 12 × 14 grid. `useAuthoredRestShape` off, so the rest grid is `netWidth` 0.66 × `netHeight` 0.52 × `restLengthScale` 1, whatever pose the net is built in. Stretch compliance 0.0002, shear 1e-4, bend 0.01, damping 0.25, 12 substeps, collision radius 0.02, particle mass 0.01, smoothing 0.5.
  - **Tightened (2026-12-21)** from height 0.54 × scale 1.05, compliance 0.2 (soft, as on 1706) and 4 substeps. That version sagged 13 cm below the roller-to-roller line when deployed and empty, crumpled into folds. Measured max sag, deployed, empty: compliance 0.02 → 9.4 cm; + scale 0.98 → 5 cm in the middle but 10 cm at the free edges (the scale also narrows the net, so the sides curl in); compliance 0.002 with height 0.52 and scale 1 → 4.5–7 cm; 12 substeps → an even 4.5 cm (the Jacobi solve needs the iterations to converge along 13 links); compliance 0.0002 → **3.5 cm**. Lower compliance gains little after that. The remainder is the net's weight (1.7 kg).
  - The fabric (0.52 m) is now shorter than the deployed span (0.537 m), so the net is under tension and bulges less over held fuel. With 24 balls rolled in at 3 m/s in waves of 4, no preloads, the old and new settings both held 23 (new: 15 hopper + 8 under the net; old: 13 + 10). The new settings fired all of them in 10 s of RT and survived stow and redeploy with no solver blow-up. These are single runs.
- **Spring roller** (`Pharaoh.SetUpCurtainNet()` / `UpdateCurtainRoller()`): the net's fabric length is fixed, but the curtain runs 0.06–0.54 m. At runtime every row from 1 to 12 gets an extra anchor on the hopper roller. Rows still "on the roller" are pinned there, and they are released (`isReleased`) as the curtain pays out: just enough rows for the curtain's length × `curtainNetSlack` (1.0). Reeling back in waits for `curtainNetReelLag` (1.3) rows of slack, so a row doesn't flicker. NetSolver re-pins when the count of active anchors changes. Stowed, the net is a thin band between the two rollers.
  - First version switched the net on/off by curtain length instead. That broke during agitation (curtain 0.32–0.41 m): the net went off and everything it held fell out.
- **`Physics/IntakeFloor`**: a fuel-only, Slick plate from the front bumper's top edge (0, 0.17, 0.43) to the upper intake roller's axis (coupler (0, 0.143, 0.121)), restretched every tick and **on only while agitating**. Lifting the intake to agitate opens a gap under the rollers, and the fuel the net held fell straight out through it (13 of 24 in one run). On the real robot the inward-spinning rollers stop that.
- **Measured** (play mode, 24 balls rolled in at 3 m/s in waves of 4, 8 preloads):
  - Holds 26: 12–13 in the hopper + 13–14 under the net (previously ~10 + 0–7).
  - RT: 23 shot in 14 s, 0 dropped, 1 left on the floor in front after stowing.
  - Stowing with an over-full hopper drops what the net held (6 in one run), since the hopper has no room left. That matches the real geometry.
  - Abuse: instant 3.5 m/s shoves both ways plus 1.2 s at 6 rad/s, deployed idle: kept 21/26, net stable.
- Not done: the menu and spawn prefabs still show the rigid sheet (stowed, it looks nearly the same as the rolled-up net).

## Shot calibration (2026-12-20, superseded by "Shooter rework" below)
The robot code's shot tables assume the real hood and ball drag. Copied as-is, every shot overshot the hub by ~1–3 m. The hood tables are kept as in the robot code; the **rpm and time-of-flight tables are re-solved for the sim**.
- Measured with a temporary probe (since deleted) that logged launch speed, elevation and the crossing point at hub height:
  - Sim launch elevation vs hood code angle: 62 → 49°, 70 → 62.8°, 78 → 74.7°, 80 → 76° (lower at high rpm).
  - Exit speed ≈ 2.37 + 0.00271·rpm m/s for hood ≥ 62. At low hood it's ~15% lower (hood 54: 7.4 m/s at 2304 rpm; hood 51: 8.4 m/s at 3659).
  - Sim fuel has no drag, so the table rpm comes from plain ballistics to the hub target (3.66, 1.94) from a 0.57 m launch height.
  - Shot rpm (distance 1.142 → 6.317 m): 1286, 1500, 1565, 1680, 1700, 1841, 1890, 1967, 2044, 2125, 2221, 2294, 2346. Real-robot values were 1763 → 2663.
- **Shooter `scrubForces` 1 → 100** on `Shooter`, `HoodWheel1` and `HoodWheel2` (CC uses 100).
  - Fuel rises vertically through the turret pinched between the flywheel and hood wheels. With low scrub it kept its sideways velocity from the spindexer, which became up to 45° of aim error on steep shots.
  - With 100, aim error is within a few degrees.
- Hit rate by robot-reported shot distance (8 balls each, counted by hub entry):

  | Distance | Hits |
  |---|---|
  | 1.2 m | 4/7 |
  | 1.8 m | 7/8 |
  | 3.3 m | 7/8 |
  | 4.7 m | 6/7 |

  Close shots scatter most, because the steep lob (~76°) makes small elevation changes matter.
- The alliance zone tops out at ~5.5 m from the hub (wall at x ≈ 8.3), so the table past that is only reachable from odd angles.
- **Passing**: the pass rpm table was re-solved the same way (to the floor), but it's only partly validated.
  - The sim flywheel tops out at ~8.5 m/s at low hood, so passes beyond ~7 m fall short.
  - Fixing that means retuning the shooter contact (stiffness/friction), then redoing the hub table.
- Kicker stays at 3000 rpm. 1000 rpm (closer to the real 6 V on 3:1) made shots less consistent.

## Spindexer and hopper rework (2026-12-20, after the first in-game test)
The team's first test found the spindexer orbiting the robot centre, flaps and the drum wall without solid collision, and fuel rolling out of the front. Fixes:
- **The orbit**: the `Floor0` InteractionRoller had `models[0] = Spindexer` (the whole group) with multiplier 0.25, so it spun the group about the robot centre. Its models list is now empty.
- **Rotor**: `Spindexer/Rotor` (Rigidbody 2 kg + ConfigurableJoint, velocity drive, max force 20) turns about the hub at (0.045, 0.15, 0.12). Hub capsule r 0.055, top at 0.27 (level with the flap tops, so the flaps sweep a ball off it); five flaps (boxes + a capsule `Top`). `Pharaoh.SpinSpindexer(rpm)` sets the joint's target velocity: 60 rpm while feeding, −0.36× while ejecting, 0 otherwise. 60 rpm is slow enough for balls to drop into the pockets.
- **Frictionless guides**: colliders with no material use Unity's default 0.6 friction (~0.35 against fuel), which made balls stick. `SlickPharaoh.physicMaterial` (friction 0, Minimum combine, bounce 0) is on the drum wall, wedges, hood, roof, nook fills, deflectors, hopper walls, lid and the rotor.
- **Drum wall** (`Physics/DrumWall/Seg*`, `Ext*`): raised to y 0.154–0.30, above the flap tops. Lower, balls rode the flap tops and got pinched at the rim.
- **Turret-ceiling approach**: `TopHood`, one inclined plate over the sector 95–150° (about the pivot) that presses balls riding on the flap tops down and back before they reach the turret ceiling (150–260°). `HoodRoof` covers the hood's top so balls can't park under the turret. `NookFillL/R` fill the traps either side at the curtain's rear edge.
- **Intake path**: `Physics/IntakeLid`, a fuel-only plate from (y 0.50, z 0.62) up to (0.62, 0.12), on only while the intake is down. The rollers launch balls up at ~6 m/s; the lid turns them into the hopper, where they hit the turret shield/hood roof and drop. (At 0.80 high the lid fed them clean over the robot.) Also `MouthDeflectorL/R` (funnel the corners), `Physics/MouthRoller` (a 1.6 in radius, 24 in long InteractionRoller at (0.045, 0.17, 0.33), entry 2 of the intake RollerGroup, multiplier 0.25, flipped), and the front wedges (±38°, ±48°) removed.
- **Containment**:
  - `HopperSideL/R`: fuel-only walls at x ±0.345 up to 0.54 (the model's hopper walls; the old colliders stopped at ~0.35).
  - `HopperFrontGate` (full width, y 0.15–0.54, z 0.34) is closed unless the intake is `Intaking` or `Agitating`, i.e. stowed or deployed-idle. The drum wall's mouth segments used to toggle with it (`intakeMouthWall`); since the spindexer wall cut (below) they are fixed low colliders instead.
- **Measured** (play mode, 18 field balls rolled in at 3 m/s in waves of 6): ~12 collected (hopper holds ~9–11 plus the mouth), all fed and shot in ~4 s. 8 hard kicks (2.5 m/s front/sides/back), deployed-idle then stowed: no ball left the hopper.
- Root Rigidbody inertia is frozen at (10.142, 13.227, 9.590), rot (13.4, 16.4, 351.5), so adding colliders doesn't change how the robot drives.
- Rare: a ball bounced from high can come to rest on the turret shield's top edge.
- Menu and spawn prefabs were rebuilt (now including the curtain and LED strips).
- **`FlywheelPenaltyTagger` NRE in the game's Player.log** (9 times in one match of the first test, none in other sessions): `OnTriggerEnter` sets `parentBody` on the result of `Utils.FindParentObjectComponent<RebuiltGamePieceController>`, which starts at the collider's *parent* and has no null check. Some GamePiece1 collider with no controller above it entered the shooter's trigger. Not reproducible in the editor. Nothing on GamePiece1 in the mod's prefabs (old or new), the stock prefabs or the editor scene lacks a controller, and the preloads don't touch the trigger at spawn. It's game code (can't be patched from the mod), and only skips penalty-tagging that one contact. Worth reporting upstream with the one-line fix (`if (obj == null) return;`).

## Spindexer wall cut (2026-12-21)
The real robot has a large smooth scoop cut out of the front of the spindexer (drum) wall so fuel from the intake rolls in more easily. The model and the colliders now match.
- **Shape**: centred on robot forward about the wall's centre (Blender (0.0924, −0.0475), Unity (0.0475, 0.0924)), spanning ±57°. New top edge z(t) = 0.272 − 0.093 · sin(πt)^0.7 with t = (angle + 57°) / 114°: the full 0.268 m wall at the ends, down to 0.179 m (a 25 mm lip above the 0.154 m bottom) across the middle. The team approved the centred shape, then asked for it ~20% wider (was ±47.5°).
- **Model**: cut in `ModSource/pharaoh/Pharaoh_2026.blend` with an exact boolean on the wall's polycarb (the cut faces were set back to `Polycarb`).
- **Unity**: `Body/Drive` in the robot, menu and spawn prefabs now uses `Model/DrivePharaoh.fbx` (only the Drive mesh), so the main FBX is untouched. Same 7 submeshes in the same order, and every submesh's bounds match the original exactly, so the material slots (including the polycarb tint) carry over.
  - Export recipe: rotate a copy's mesh data −90° about Blender Z, then FBX export selected with `apply_scale_options='FBX_SCALE_ALL'`, `bake_space_transform=True`, forward −Z, up Y. Without the rotation it comes out 90° off; without the bake the root gets a 270° X rotation and ×100 scale.
- **Colliders**: `Physics/DrumWall/Seg04`–`Seg12` became thirds (`Cut04a`…`Cut12c`), each topped at the profile height at its centre (0.30 outside the cut, as before). They're always on. `Pharaoh`'s `intakeMouthWall` toggle was removed; `HopperFrontGate` still closes the front when the intake isn't pulling fuel in.
- **Measured** (play mode, 24 field balls rolled in on top of the 8 preloads): before the cut, 26 held and 23 shot in 14 s with none dropped. With the ±57° cut, 28 held (15 in the drum, 13 in the mouth) and 25 shot in 14 s with 1 dropped. The ±47.5° version gave 28 / 26 / 0, within run-to-run noise. Stowed with the preloads, 8 hard shoves (3 m/s and 5 rad/s) kept all 8.

## Binds audit against the robot code (2026-12-21, code at 8716290)
- Intake state machine matches `IntakeControlCommand` transition for transition, verified in play mode with a virtual pad: intake overrides shoot, stow overrides all, RT from DEPLOYED waits 2 s, from anything else agitates at once, release after agitating stows, a short RT tap after intaking stows the intake too.
- Agitate: 6 V (1800 rpm), 0.95 rad (54.4°) ↔ 0.6 rad (34.4°), 0.5 s each, starting at the top.
- Known differences, left as is:
  - `intakeExtendedAngle` is now −10° in the code ("elastics added more tension"). The sim has no elastics, so it keeps 7°, the physical deployed angle.
  - The operator shot presets are not ported. Assisted drive: trench and bump locks are ported (see "Drive assist"); tower and hub locks are not.
- **Trench duck, ported exactly** (`Pharaoh.WillBeInTrenchDuckZone()` / `UpdateTrenchDuck()`):
  - Four zones: ±0.3556 m (half the 4 in bar + 12 in `extraDuckDistance`) along the field around each trench bar at x = ±3.645 (robot code hubCenter; the game's bar spans 3.59..3.70), from the side wall to 1.2786 m in (|z| ≥ 4.0345 − 1.2786).
  - Tested on the turret position. It also counts if the turret's field-x speed × 0.5 s reaches the zone (`PredictiveXBaseZone`). 0.1 s rising debounce.
  - RT schedules the shoot command only outside the zone. Entering cancels it (flywheel 0, hood 80°, no feed, full drive speed). Leaving with RT held restarts it, which also cancels a held B. The intake still reads raw RT and keeps agitating.
  - Play mode at 0.75 m/s: cancelled at turret x −4.20 (zone edge −4.0). Backing out restarted it at −4.05, 0 → 1445 rpm in 0.13 s, feeding again right after.
  - The autonomous/test-mode exemption isn't ported (RT isn't used in auto).
- **Trench clearance (2026-12-21).** Measure after the wheels settle on the carpet. The root sits at y ≈ 0.0002 m, the walls reach 0.530 m and the stowed hood mesh reaches 0.559 m. The overhead starts at 0.564 m. The two internal fuel guides `Turret/Physics/GuideL` and `GuideR` reached 0.580 m and caught the bar. At 1.5 m/s the right guide stopped the robot and turned it about 24°. Both guides now exclude just the Field layer (bit 3, mask 8) in the gameplay and spawn-select prefabs. Their fuel contact surfaces are unchanged. `HoodRamp` already interacts only with fuel. No hood, drive, aiming or duck logic changes.

**Installed Windows build, Unity play mode.** Drive along field X at z = ±3.38 m, starting 1.5 m from each bar. Test both directions, including sideways travel, at commanded speeds of 1.5 or 4 m/s. One initial strafe stopped just beyond the bar at (4.07, −3.44) for an unknown reason. The direct retry, a full repeat of all eight crossings with eight preloads, and six more empty sideways runs at that opening all passed. With LT held, the deployed intake cleared the bar. In a separate run with RT held through the crossing, shooting stayed off under the bar and resumed on exit. All eight preloads launched and seven passed within 0.45 m of the hub centre at hub height on descent.

## Drive assist (2026-12-21)
Ports `AssistedDriveCommand`'s trench and bump locks (`Pharaoh.UpdateDriveAssist()`). The tower lock is commented out in the robot code and the hub lock never worked well, so neither is ported. The bump lock no longer has the robot code's hub-area exclusion.
- **Zones** (`Zones.trenchZones` / `bumpZones`, `PredictiveXBaseZone`) are tested on the robot centre and centred on the trench bar lines x = ±3.645. Along the field each zone covers half the element's depth plus half the robot's 33.5 in bumper length: trench ±1.022 m, bump ±0.989 m. Across the field, the trench runs from the wall to 1.2786 m in. The bump runs from 1.583 m to 3.438 m in, which matches the field's bump colliders (|z| 0.598..2.448). A zone also counts if field-x speed times 0.5 s (trench) or 0.6 s (bump) reaches it. Each has a 0.1 s rising debounce.
- **Trench lock.** The heading goes to the nearer of 0°/180° along the field. The driver's speed across the field is replaced by P = 6 (m/s)/m toward the opening's centre line (|z| = 3.395), with a 4 in deadband. The driver keeps the speed along the field.
- **Bump lock.** The heading goes to the nearest diagonal. With the intake stowed, any of ±45°/±135° is allowed. With the intake down (code angle < 45°, `isExtensionDown`), only headings where the intake trails the travel along the field are allowed. With field-x speed under 0.05 m/s any diagonal is allowed (the robot code uses exactly 0; the deadband stops the target flipping while the robot stands on the bump). The driver keeps all translation.
- Heading P = 6 (deg/s)/deg with a 5° deadband. Like the robot code, the lock replaces the driver's turning. While shooting or passing, the speed limits shrink by the slow-drive multiplier, as `getMaxLinearSpeed` / `getMaxAngularSpeed` do.
- **Execution order.** The bump lock and the trench heading use `DriveController.TurnAssist(omega, true)`. The trench centring uses `OverrideInput`, built from `GetTargetWorldVelocity()`. That call only previews the driver's input if the drive hasn't run yet this physics step. In the editor the DriveController ran first, so `Pharaoh` has `[DefaultExecutionOrder(-10)]`. `DriveTicksAfterRobot()` checks the order once per spawn. If the drive still runs first (for example if a built mod ignores the attribute), it logs a warning and the trench lock holds only the heading. The trench lock must never feed a stale target back as driver input: the robot would keep its last speed.
- **Sprint override** (`ControllerUtil.sprintToggle`, `Pharaoh.UpdateSprint()`), on RB / E (`AutoPass`), since the Rebuilt map has no left-stick click. A press starts a sprint, which turns the assist off. It lasts until the drive stick is back within 0.2 of centre. The mod can't read the raw stick, so "centre" means the driver's commanded speed (`GetTargetWorldVelocity`) is below 0.2^`MoveSpeedExponent` × max speed × the slow-drive and `MoveSpeedMultiplier` multipliers. Differences: it's a magnitude check where the robot code checks each axis, the brake ramp keeps the sprint on a little longer after the stick is released, and the action-key speed multiplier isn't counted. The zones keep debouncing during a sprint, so a lock comes straight back if the sprint ends in a zone, as in the robot code. Manual mode isn't ported. `enableDriveAssist` turns the whole feature off in the inspector.
  - Play mode: an RB tap at 0.8 s, with the stick held at 0.6, kept the assist off across the whole bump (heading stayed about 20°; the bump nudged it to 32°). Releasing the stick ended it. In a second run the stick was released with the robot on the bump. The sprint ended and the bump lock turned the robot from 20° to 42° with no new debounce wait.
- **Play mode** (virtual pad, red side, z = −1.5 for bumps and z = −3.0 for the trench, starting heading 20° or 160°):
  - Intake stowed, +x at 0.9 m/s: locked to 44° and crossed.
  - Intake down, +x: turned 20° → 135° (intake trailing) and crossed.
  - Intake down, −x, starting at 160°: turned to 45°, passing over the closer 135°. At 0.9 m/s it stalled on the bump's leading edge; at full stick it crossed.
  - Trench, full speed, 0.4 m off the centre line: without the order fix the robot hit the trench block. With it, z −3.00 → −3.38 and the heading 20° → 1° before the bar, at a steady 4 m/s. The driver releasing the stick inside the trench zone stopped the robot normally.
  - After the order change, all 8 preloads still launched from the spawn point and the red auto fuel score registered.

## Shooter rework and pose-based passing (2026-12-21)
**One button, like the robot code.** `Pharaoh.UpdateTarget()` replaces the zone-based choice. It uses LaunchCalculator's rule.
- Look 0.03 s ahead on the pose. If the robot is on our side of the hub centre (our hub's x in the field frame), shoot at the hub.
- Otherwise pass to (L/2 − L/8, ±W/4) = (6.2025, ±2.017) m from field centre, on the robot's half (`turret.SetCustomTarget`). The stock pass nodes were at (5.91, ±1.675) and at hub height.
- `ShooterHandler` is overridden so only the scheduled RT command shoots (see Controls mapping). `ManualShoot` and `AutoPass` were removed on 2026-12-21.

**Why the old shooter fell short and scattered.** Measured with a temporary probe (since deleted) that logged exit velocity, launch point, crossing at hub height and landing.
- Only two hood wheels, at 1.25 in, ran at the flywheel's rpm (ratio 1), so their surface moved at 0.62 × the flywheel's.
  - Exit speed topped out at ~8.3 m/s whatever the rpm.
  - Elevation came out at about 46° or about 63° at the same hood angle, depending on which wheel touched last.
- Traces show the kicker throws the ball straight up at ~6 m/s, and it crosses the flywheel/hood zone in **1–2 physics steps** (4.5 ms).
  - A curved hood can't steer a ball in that time: adding a curved plate changed nothing.
  - Exit speed is set by how much impulse the motors can give per step. Shooter motor ≈ 1 m/s per step on the flywheel, ≈ 1.6 m/s per step per hood wheel.

**What changed in the prefab (all under `Turret/Hood`, rotating with the hood):**
- `DynamicPhysics/HoodWheel1–4`: four hood wheels on an arc of radius 0.2118 m about the hood pivot (= flywheel axis).
  - Hood-local angles 168.7°, 177.2°, 185.7°, 194.2° at rest (code 80).
  - Shooter motor, `motorSlipResponse` 0.2, all in the hood RollerGroup.
- `hoodRollerRatio` 1 → **1.6**, so hood wheel and flywheel surface speeds match and the ball leaves without spin. The flywheel (`Shooter`) also has slip 0.2.
- `Physics/HoodPlate/Seg0–3`: Slick, fuel-only plate on the arc (r 0.192, 170–192°). Helps a little.
- `Physics/HoodRamp`: Slick, fuel-only, straight, 0.16 m long, starting at hood-local 170° and pointing along the launch line.
  - At rest it points at 80°, so at any hood angle it points along the code angle.
  - A ball heading steeper than the hood angle hits it and is turned onto that line over several steps.
  - **Launch elevation now equals the hood code angle** (measured: code − 0.4°, scatter ±0.1–0.5° for hood ≥ 55).
- Tried and dropped:
  - `Unstable` motors (reach surface speed, but overshoot past it at low hood).
  - Slip 0.05.
  - Fixed entry wheels on the turret (more escapes, no gain).
  - Kicker 1800 rpm (worse).

**Measured exit speed** (m/s, hood ≥ 62: scatter ±0.1–0.5):

| rpm | 1000 | 1300 | 1600 | 2000 | 2500 | 3000 | 3500 |
|---|---|---|---|---|---|---|---|
| hood 49 | 5.4 | 6.9 | 8.0 | 9.9 | 11.4 | 12.9 | 13.3 |
| hood 62 | 5.2 | 7.0 | 8.5 | 10.8 | 11.8 | 12.2 | 13.2 |
| hood 70 | 5.4 | 6.8 | 8.8 | 10.4 | 11.6 | 12.2 | 12.8 |
| hood 80 | 5.4 | 7.0 | 8.3 | 9.7 | 10.7 | 10.9 | 11.7 |

Up to ~1600 rpm the exit speed is the flywheel surface speed (0.0053 m/s per rpm). The ball leaves at 0.70 m above the floor, 0.05 m (hood 80) to 0.19 m (hood 49) ahead of the turret axis.

**Tables.**
- Hood: the robot code's hub table, as is (it now means what it says: launch elevation). For passes, the robot code's formula `0.178(d − 13.34)² + 49`.
- Rpm and time of flight are drag-free ballistics from the measured launch point, through the speed table above.
  - Hub target: hub centre at 1.94 m, descending.
  - Pass target: floor.
- Hub rpm 1151 → 1695 over 1.142 → 6.317 m. Pass rpm 987 → 2966 over 2 → 17 m.
- Manual preset: 1297 rpm, hood 80 (the 1.532 m entry).

**Validation** (auto shoot on RT, 8 balls per spot, counted at hub height within 0.45 m of hub centre):
- Stationary hub shots from 1.2–5.4 m at mixed headings: **37/40**, mean miss 0.12–0.34 m.
- Strafing toward the hub at 0.8 m/s: 7/8.
- Passes: 4 m and 7 m land within 0.3 ± 0.2 m of the pass point. 12.7 m and 13.9 m land on target on average, but scatter ±2–3 m.
  - At hood 49–55 the ball turns 35–45° on the ramp, and the speed that costs varies from shot to shot (±1–1.5 m/s).
  - Superseded by "Pass hood floor" below.
- Still open: ~1 ball per shooting sequence rolls out of the hopper front when the intake drops to agitate. This predates the rework.
- Menu/spawn prefabs not rebuilt: only invisible fuel-only colliders and roller triggers were added under the hood.

## Pass hood floor (2026-12-21)
Long passes scattered ±2–3 m at hood 49–55. The pass hood is now **clamped to ≥ 62°**: the robot code's formula `0.178(d − 13.34)² + 49` applies up to ~4.8 m, then 62° is held. The rpm table was re-solved for it. Shots now fly a higher arc than the real robot's.
- Bigger samples (8 balls, 2–3 repeats, manual shots from (2, −2)) changed the earlier picture:
  - Above ~2500 rpm the ball never reaches the wheels' surface speed (15.9 m/s at 3000 rpm), whatever the hood.
  - Exit speed is limited by grip, depends on how many physics steps the ball touches a wheel, and scatters ±0.3–0.9 m/s at hood 62–66, against ±1–1.5 at hood 49–55. Elevation stays within ±0.1–0.3°.
- `Unstable` motors on the flywheel and hood wheels (runtime test, not saved) gave the same speed scatter, so the Shooter motor stays.
- RT passes left ~0.4–0.5 m/s slower than the manual-shot curve, so the hood-62 curve in the solver is calibrated to the RT passes: rpm 2000/2500/3000/3500/4000/4500 → 10.6/11.45/12.05/12.85/13.6/14.5 m/s.
- Pass tables (d = 2..17 m, step 1):
  - hood: 71.9, 68.0, 64.5, then 62.
  - rpm: 987, 1154, 1259, 1359, 1518, 1657, 1777, 1890, 1996, 2306, 2654, 3049, 3345, 3639, 3933, 4182.
  - ToF: 1.138, 1.251, 1.327, 1.402, 1.531, 1.649, 1.760, 1.864, 1.962, 2.056, 2.146, 2.232, 2.315, 2.395, 2.472, 2.548.
- The longest pass possible on the sim field is ~14.5 m (wall at 8.27, pass point at 6.20). Entries past 15 m are extrapolated and unused.
- Validation (RT, 8 balls per spot; red robot, pass points (−6.20, ±2.02)):
  - 7.2 m: landing error 0.35 ± 0.16 m.
  - 8.8 m: 0.86 ± 0.52 m.
  - 11.2 m: 1.3 ± 0.7 m.
  - 12.7 m and 13.9 m (6 runs): mean landing distance within ~0.3 m of target, spread ±0.4–1.6 m (about ±1.1 m typical), mean landing error 0.5–1.4 m. Before the floor: ±2–3 m.
  - Hub check from (−5.8, 0.5): 6/6.
- (7.7, 0.5) is not a usable test spot: shots there hit field structure.
- What's left is the grip-limited speed scatter. Fixing it would need the ball to stay on the wheels for more physics steps (geometry), not table changes.
