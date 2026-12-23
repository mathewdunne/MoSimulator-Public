# Poseidon — working notes

How the mod is built and why. Object names, pivots, panel corners and piece positions are in [MODEL.md](MODEL.md),
play-mode results and known problems in [TESTING.md](TESTING.md), and the real robot's behaviour in
[behaviour-spec.md](behaviour-spec.md). Values marked (118), (9496) or (2910) were read from those stock prefabs.

Paths are relative to `Assets/Prefabs/Games/Reefscape/Robots/Mods/Wiredcats5885Poseidon/`.

| File | What |
|---|---|
| `Poseidon/Poseidon.cs` | Robot: controls, sequences, superstructure, game pieces |
| `Poseidon/PoseidonAutoAlign.cs` | `AutoAlign` that drives to any pose, plus branch and face picking |
| `Poseidon/PoseidonLEDs.cs` | The real robot's LED patterns on its four panels |
| `Poseidon/PoseidonSetpoint.cs`, `PoseidonCoralLevel.cs` | ScriptableObjects; assets in `Poseidon/Setpoints/` |

**Never define a `[Serializable]` struct or class in the mod** and serialize it on the robot. `Assets/Editor/RobotTemplates/README.md`
says nested structs don't survive the mod build. Use a ScriptableObject in its own file, as here. Framework types (`GamePieceState`,
`PidConstants`) are fine.

## Decisions
- **No climber** (none in the robot code).
- **Game pieces:** station coral drops physically into the hopper, then an intake trigger captures it and
  framework `GamePieceState`s move it hopper -> feeder -> claw (the handoff). Same approach as the stock Reefscape robots.
  Coral and algae share the claw, so only one of them can be in the claw. A coral may wait in the hopper.
- **Setpoints** come from `SuperStructureConstants.java` / `SuperStructureState.java`: elevator metres, arm degrees
  (0 = horizontal forward, -90 = straight down, + = up). Retune in sim only where the sim reef needs it, and record each change.

## Controls (framework actions, default pad binding in brackets)
The real robot had a second driver on a touch panel choosing the branch and level, and the driver held RT to do the whole score.
| Action | Behaviour |
|---|---|
| Dpad down / left / right / up (framework Stow, IntakeModeToggle, RobotSpecial, RobotModeToggle) | **Select** L1 / L2 / L3 / L4. It latches like the operator panel and moves nothing. Default L4. Ignored while the right stick is pressed (camera). `PoseidonLevelHud` shows it in the bottom corner of the screen. MoSim's docs don't cover on-screen UI and tell modders to assume anything undocumented is unsupported, so **ask the MoSim team before publishing with it** (to drop it, remove the component from the prefab) |
| Place, hold (RT) | Auto-score coral at the **closest branch**, left or right: lock the target on press, align, raise, place on arrival. Release cancels |
| AutoAlignRight, tap (RB) | Start the feeder. It latches until a coral has gone in. The station drops once the robot's back faces it; handoff to the claw is automatic |
| Intake, hold (LT) | Score algae in the net: align, raise, throw |
| AutoAlignLeft, hold (LB) | Reef algae at the nearest face, from any distance (L2/L3 height chosen by face): line up, drive in, back out, lift |
| L1, hold (A) | Place now, without aligning. Only while the arm is at or moving to a scoring pose. Takes over from RT |
| L2, hold (B) | Force eject the claw from the L1 pose. Takes over from anything |
| L3 (X) | Cancel to idle at once, and stop the feeder (the stop is ours; the real feeder has no stop button) |
| L4 (Y) | Hand off a waiting coral without backing away first |
The framework names A/B/X/Y after levels, so its controls menu shows those names. Not included: Start (force feed; the game restarts the match),
right stick click (face the reef; the game swaps cameras) and the operator panel switches.
RT, RB, LT and LB match the real driver controller. The operator switches are left out: LT is always the net (no processor) and LB always the
reef (no lollipop), so there is no Coral / Algae mode. The operator's left / right choice is replaced by the closest-branch pick.
After scoring, the superstructure stays up until the robot is 0.5 m clear, as `ResetSuperStructureCommand` does.
Any driver stick input during alignment should not fight the auto-align (match what stock auto-align does).

## Prefab root
`ModpackFolderSetup` builds Reefscape robots from a template wired for **Rebuilt** (its game piece controller, aim controller and input
actions). On `Poseidon.prefab` those were replaced. The root has, in this order:

`Rigidbody, DriveController, PlayerInput, BoxCollider, GenericElevator, Poseidon, ReefscapeRobotGamePieceController, PoseidonAutoAlign, PoseidonLEDs`

- **Keep `Poseidon` above `ReefscapeRobotGamePieceController`.** Poseidon's `Start` fills the node states; the controller's `Start`
  reads them. All three stock robots have this order.
- Leave the controller's node list empty. It creates "Coral" and "Algae" itself.
- `PlayerInput` is copied from 118 (`Assets/Controls/Reefscape.inputactions`).
- `PoseidonAutoAlign` has 118's gains (Hybrid position, Predictive aim). 9496 uses Profiled for both, if 118's gains don't suit.

## Hierarchy
Names in **MODEL.md** are kept; `*` marks objects from `Model/Poseidon.fbx`.
```
Poseidon                 tag BlueRobot, layer Robot (every child too)
  Drivetrain             template prefab instance, DriveController.drivetrainParent
  Chassis*, Wheel_*      visuals, plus colliders for the frame and the hopper panels
  Bumpers*, BumperNumbers*   four box colliders on Bumpers, not triggers, y 0.029 to 0.146
  Hopper                 CoralIntake (BoxCollider trigger + ReefscapeGamePieceIntake), HopperTarget, FeederTarget
  Feeder*                FeederRoller_*. Keep its X = -15 deg
  Carriage*              local position (0, 1.0373, 0.238). Rigidbody + ConfigurableJoint + GenericJoint, connected to the root Rigidbody
    Arm*                 local position 0. Same three components, connected to the Carriage Rigidbody
      ClawRoller_L/R*, CoralTarget, AlgaeTarget, AlgaeIntake
```
`GenericElevator` reads the stage's local position as its height, so `Carriage` uses the starting offset (`useStartingOffset` in `setStageOverrides`).
`SetPid` clears that flag and the first `SetTarget` puts it back; until then the height reads 1.0373 m too high. `Poseidon.cs` therefore calls
`SetTarget` once before its first reading, in the first `FixedUpdate`, because the order of the two `Start` methods varies.

Layers: `Robot` is 6, `Coral` 7, `Algae` 8. Colliders on the robot are `Robot` and **untagged**, except the root (118, 2910, 9496).
`RobotBase` adds the interpolation, joint stabiliser and RSL components itself, and `ReefscapeRobotBase` adds the push-penalty scorer. Bumper colliders are
the only penalty setup Reefscape needs (docs). There is no climber, so no `ClimbScorer`.

### Moving bodies (118)
- `Rigidbody`: mass 1, drag 0, angular drag 0.05, gravity on, centre of mass 0, **Exclude Layers = Robot**.
- `ConfigurableJoint`: every axis Locked except the moving one, which is Free. `Enable Collision` on.
- Arm: axis (1,0,0), Angular X Free, Angular X Drive spring 9e12, damper 9e15.
- Carriage: Y Motion Free, Y Drive spring 1e5, damper 2e4.
- Both joint objects need **local rotation (0,0,0)**, and the carriage local position (0,0,0), at rest with the elevator at 0.
  Unity's import already gives both identity rotation.

### Root physics
118: mass 98, drag 1.8, angular drag 0.5, centre of mass (0, 0.152, 0). The template left drag 0.85, angular drag 0.2, centre of mass 0.

### Drivetrain (set)
3.6 m/s, NEO, 6.75:1, 3.888 in wheels, 35 A, 130 lb, bite 0 (docs: colson), friction 1.3 (docs: always). The velocity gains
(kP 0.5, kV 0.136) are 118's Kraken values and need checking with the NEO. `maxVelocity` is an encrypted `SecureFloat`:
edit it in the Inspector or through `.Value`, never the raw YAML.

## Units and signs
- **`GenericElevator`** takes and returns **inches**, read from the stage's local position. `Poseidon.cs` works in metres and converts.
  Set to Continuous, axis Y, and 9496's PID (kP 15, kD 0.1, Max 3 m/s). With a single stage only `pidConstants` matters. 118 has kP 10, Max 2.9.
  A newly added component defaults to Cascade, axis X and zero gains.
- **`GenericJoint` angular**: degrees in, PID output **Max in rad/s**. Keep Max at 15 or below. `armPid` is kP 2, Max 8 (the real arm does 7 rad/s).
- Pitching up is a **negative** Unity X rotation. `Poseidon.cs` handles this with `flipDirection()`; setpoints stay in the robot code's
  convention (0 forward, +up).
- The joints follow a trapezoid profile with the real limits, so the PID only has to track it. If the arm lags, raise kP before touching the limits.
- `AtSetpoint()` uses **measured** positions (0.015 m, 5 deg). A joint that can't settle inside that will hang every sequence, so check it first.
- Joints ignore targets while the match is disabled. The profile then follows the measured position, so there is no jump on enable.

## Game pieces
**Capture.** The station drops a physical coral, `coralIntake` pulls it to its target, and from then on states move it:
hopper (1) → feeder (2) → claw (3). Algae has one state.
- Stock intake values:

| | speed in/s | force | accuracy in | max distance | trigger box m |
|---|---|---|---|---|---|
| 9496 coral (station) | 180 | 80 | 2 | 10 | 0.254 x 0.203 x 0.229 |
| 9496 algae | 60 | 30 | 0.75 | 5 | 0.254 x 0.203 x 0.229 |
| 118 algae | 39 | 157 | 1 (planar 5x2x3) | 3 | 0.2 x 0.2 x 0.4 |

- The overlap test is centred on the collider's **transform**, not on `BoxCollider.center`. Leave the centre at 0.
- On capture the node takes the state name at once but the piece is still at the intake target, which is why target and first state must match.
- `smoothHandoff` is on for hopper and feeder, off for the final states. State names must be lowercase copies of the field names.
- `Coral.prefab` is 0.302 m long along its **local Z**, 1.5 kg. Algae is also 1.5 kg.
- One coral node means one tracked coral. A second one that falls in is loose. The script stops the station (`DropDistance` 0) once a coral is
  held, while the feeder is off, or while the robot's back is over 30 deg (`stationAngle`) from facing the station. It drops every 1 s, so capture has to be faster than that.
- Station mode (9496): type Station, distance 1.45, strength 10, no variance, Vertical. `RequireIntaking` is off on Poseidon,
  because that check reads the Intake action (LT) and our feeder is a latch on RB. `Poseidon.cs` gates the drop through `DropDistance` instead.
  `TargetTransform` can point at the hopper to aim the drop.

**Claw targets**, in `Arm` local space (at rest the claw is towards -Y):

| Target | Local position | Local Euler | Result |
|---|---|---|---|
| Coral | (0, -0.546, 0) | (180, 0, 0) | +Z along the coral, pointing down when the arm is at 0 deg; +Y outward along the arm |
| Algae | (0, -0.770, 0) | (90, 0, 0) | +Z outward along the arm |

With these, a +Z release slides coral down onto a branch and pushes algae out of the claw. The Euler angles are derived, so check them with the gizmos.

**Release.** Forces are impulses in the holding target's local axes.
- Coral uses `ReleaseGamePieceWithContinuedForce(force, time, maxSpeed)`: a push each step until `time`, only below `maxSpeed`. Time 0 just lets go.
- Algae uses `ReleaseGamePieceWithForce`, a single impulse. The net uses 1, just enough to roll it out of the claw.
  The arm has to be at rest for `netSettleTime` (0.1 s) first. A held piece trails a moving arm by up to a rendered frame and is let go at zero
  speed, so a release mid-swing leaves the algae on the front edge of the claw, where it can roll off forwards.

| Stock coral release | L1 | L2 | L3 | L4 |
|---|---|---|---|---|
| 118 (force, s, m/s) | 0.25, 0.15, 0.01 | 6, 0.15, 0.6 | 6, 0.15, 0.4 | 6, 0.5, 0.5 |
| 9496 | 2 (single) | 6 (single) | 6 (single) | 5.5, 1, 0.5 |

Poseidon starts at 6 / 0.15 / 0.6 along +Z for L2-L4, and 0.5 / 0.15 / 0.5 along +Y for L1. **These are guesses**; tune them in the `LevelL*` assets.
A branch doesn't count while the coral touches anything on the Robot or Algae layers, so it scores only once the claw has backed clear.
L1 counts any coral inside the trough trigger.

## Behaviour to expect
- One sequence runs per held button and stays current until release. Release always cancels.
- After a sequence the pose holds until the robot is 0.5 m from where it was **at release**, then goes to Idle (or IdleAlgae with algae).
  Handoff skips the wait. X skips it, and blocks held buttons until they are let go.
- Interlocks replace the robot's state graph (MODEL.md "Interference"). They always apply, whether or not a piece is held:
  - Arm below -60 deg (`hopperClearAngle`): it only swings with the carriage at idle height or above. So Handoff leaves through Idle, and Idle to L3 passes the
    L1 pose at 0.1 m without stopping there. This also clears the front cradle.
  - Carriage above 0.15 m (`braceHeight`): the arm stays at or above -78 deg (`braceClearAngle`), going up and coming down. This clears the top cross brace.
  - Held algae is never sent to Idle (-90), only to IdleAlgae. Every other algae pose is -55 or higher.
- Disabling the match cancels the sequence and holds the pose. A reset respawns the robot, so all state starts fresh (level 4, feeder off, coral in claw).
- The disabled stock state machine also handled intake mode, `FacingReef`, climb and `CurrentSetpoint`. None are needed. **`CurrentSetpoint` stays at Stow**,
  so the stock `LedStripController` would not show Poseidon's state properly. Don't add it.
- Auto-align overrides the sticks completely, as in the stock component.

### Differences from the robot code
| Change | Why |
|---|---|
| L2-L4 lateral 0.164 m, not 0.1524 | Measured pipe spacing on the sim reef |
| Net z kept within 0.5 m of the ends of our own net | The sim only scores our half |
| Reef algae with nothing caught goes to Idle, not IdleAlgae | Leaves the claw free for a handoff |
| Force eject waits for the L1 pose before releasing | At -90 the piece would be fired into the hopper |
| Station waits for the hopper to face it | With a latched feeder the sim station throws coral every second at a robot facing any way |
| No processor, no lollipop, closest branch on either side | There is no operator panel. LT is always the net, LB always the reef |
| Net cancelled early goes straight to idle | The real one flicks to 108 deg first, a side effect of the graph search |

## Menu, spawn and release
Same recipe as Pharaoh ("Release prep" in `docs/pharaoh/NOTES.md`). Rebuild both prefabs whenever the hierarchy changes.
- Menu: `Animator` on the root, components stripped.
- Spawn: `Rigidbody` 98 / 4 / 5 with centre of mass 0, stripped with colliders kept, bumper colliders tagged `Bumpers`, bumper meshes in `SpawnpointSelectionSettings`.
- 9496 tags both roots `BlueRobot`; ours are untagged. Check whether that matters.
- `PoseidonModpack_WorkshopMetadata.asset` holds Workshop item 3861746469, uploaded and made Public on 2026-12-23. See `docs/RELEASING.md`.
- Workshop page images: `renders/workshop_L4_blue` (scoring on L4) and `renders/workshop_net_red` (algae rolling out of the claw into the net), as 1920x1080 PNG and JPG.
  The pack's `WorkshopPreview.jpg` is the first one. Both are frozen play-mode frames from a temporary camera, as for Pharaoh.
  The LEDs were set back to the line-up pattern, because the state changes at the moment of release.

## Play-mode test recipe
Differences from the Rebuilt recipe in `CLAUDE.md`:
1. Open `Assets/Scenes/Reefscape/Reefscape.unity`, then `EditorApplication.isPlaying = true`.
2. Spawn with `RobotSpawnController.EditorTrySwitchRobot(Poseidon.asset, 0, out err)`, or Tools > Modding > Robot Variant Switcher. It needs a singleplayer match
   whose first spawn has finished, and it resets the match.
3. Controls are `InputAction` properties on **`ReefscapeRobotBase`**, not `MoSimInput`. Reflect the property on that type (private setter) and assign an enabled
   `InputAction` bound to `pad.<control>.path`. Do it a moment after spawning: `DelayedStart` looks the actions up again.
   - Place = `OuttakeAction`, RT. RB (`AutoAlignRightAction`) feeder, LT (`IntakeAction`) net, LB (`AutoAlignLeftAction`) reef algae, A/B/X/Y (`L1Action`-`L4Action`) = place now, eject, idle, handoff. Dpad picks the level.
   - The game's first spawn can come from an installed build of the pack, not the project prefab. Always do step 2, or prefab changes are missing.
   - `triggered` lasts one frame. Queue a release between presses, and re-queue held state every frame.
   - Remove old test pads first.
4. Check `BaseGameManager.Instance.RobotState` is `Enabled`. Nothing moves otherwise.
5. Read `SelectedLevel`, `Status` and `AtSetpoint()` from the robot, and `currentStateNum` / `atTarget` from the "Coral" and "Algae" nodes.
   `Reef.Scored()` gives `[pipe][L4, L3, L2]`.

Suggested order: elevator and arm settle at every setpoint, handoff, station load, align error at each level, L1-L4 release, algae low and high, net, then
cancel, stow and disable part way through each.

Field, Unity coordinates (blue is +X, red mirrors through the origin):
| | |
|---|---|
| Blue reef centre | (4.299, 0, 0). Faces are 0.832 m out |
| Reef algae height | L2 0.933 m, L3 1.319 m (`AlignNode.LowAlgae` = L2) |
| Blue net volume | centre (0, 2.183, -1.987), size 1.0 x 0.565 x 3.668 |
| Blue processor | opening at (2.787, 0, 4.037). The score trigger is well inside, at (2.20, 0.30, 4.34), so the algae has to be pushed right in |
| Blue coral spawn | (8.10, 1.23, ±3.62) |
| Lollipops | (7.555, 0.502, 0 and ±1.83) |

## Not implemented
The model's separate claw rollers, feeder rollers and wheels don't spin or steer. Stock robots spin rollers with `GenericAnimationJoint.VelocityRoller`.
MODEL.md has the axes and directions.
