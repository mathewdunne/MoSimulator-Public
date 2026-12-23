# Poseidon: framework build guide

For whoever builds `Poseidon.prefab`. Values marked (118), (9496) or (2910) were read from those prefabs.
**Nothing here has been run in play mode yet.** The scripts compile, and the superstructure path and reef targeting maths were checked in
edit mode (see "What was checked"). Object names, pivots, panel corners and piece positions are in [MODEL.md](MODEL.md).

Paths are relative to `Assets/Prefabs/Games/Reefscape/Robots/Mods/Team5885Reefscape/`.

| File | What |
|---|---|
| `Poseidon/Poseidon.cs` | Robot: controls, sequences, superstructure, game pieces |
| `Poseidon/PoseidonAutoAlign.cs` | `AutoAlign` that drives to any pose, plus branch and face picking |
| `Poseidon/PoseidonLEDs.cs` | The real robot's LED patterns on its four panels |
| `Poseidon/PoseidonSetpoint.cs`, `PoseidonCoralLevel.cs` | ScriptableObjects; assets in `Poseidon/Setpoints/` |

**Never define a `[Serializable]` struct or class in the mod** and serialize it on the robot. `Assets/Editor/RobotTemplates/README.md`
says nested structs don't survive the mod build. Use a ScriptableObject in its own file, as here. Framework types (`GamePieceState`,
`PidConstants`) are fine.

## Already done on the prefab
`ModpackFolderSetup` builds Reefscape robots from a template wired for **Rebuilt** (its game piece controller, aim controller and input
actions). On `Poseidon.prefab` those were replaced. The root now has, in this order:

`Rigidbody, DriveController, PlayerInput, BoxCollider, GenericElevator, Poseidon, ReefscapeRobotGamePieceController, PoseidonAutoAlign, PoseidonLEDs`

- **Keep `Poseidon` above `ReefscapeRobotGamePieceController`.** Poseidon's `Start` fills the node states; the controller's `Start`
  reads them. All three stock robots have this order.
- Leave the controller's node list empty. It creates "Coral" and "Algae" itself.
- Setpoints, coral levels, state names and numbers, station mode, bumper materials and drive values are filled in.
- `PlayerInput` is copied from 118 (`Assets/Controls/Reefscape.inputactions`).
- `PoseidonAutoAlign` has 118's gains (Hybrid position, Predictive aim). 9496 uses Profiled for both, if 118's gains don't suit.
- Metadata: team name, preload (`Coral.prefab`) and prefabs are set. Still needed: `robotImage`, modpack `thumbnail` and `description`.
- The generated `PoseidonSpawnSelect` and `PoseidonMainMenu` are empty shells.

## Still to wire
| Field on `Poseidon` | Wire to |
|---|---|
| `arm` | `GenericJoint` on `Arm` |
| `armZeroAngle` | Real arm angle when the arm joint's local rotation is identity. **-90, already set**: the model's `Arm` hangs down at rest |
| `coralIntake` | `ReefscapeGamePieceIntake` in the hopper |
| `algaeIntake` | `ReefscapeGamePieceIntake` on the claw |
| `coralHopperState.stateTarget` | **Same transform as `coralIntake.target`** |
| `coralFeederState.stateTarget` | Handoff pose in MODEL.md: robot space (0, 0.460, 0.238), Euler X -15. The claw seat is 31 mm above it at Handoff; the state move covers that gap |
| `coralClawState.stateTarget` | Child of `Arm`, see "Claw targets" |
| `algaeClawState.stateTarget` | Child of `Arm`. **Same transform as `algaeIntake.target`** |
| `rollerAudio` | Looping `AudioSource`, Play On Awake off (118 clip `1986Rollers`). Optional |
| `bumpers.bumperMeshes` | Bumper fabric renderers, and `materialIndex` |

| Elsewhere | Wire to |
|---|---|
| `GenericElevator.stages` | The `Carriage` joint only |
| `PoseidonLEDs.poseidonPanels`, `squarePanels` | `LED_Letters_L/R`, and `LED_Trident` + `LED_Back`. Material `LEDPoseidon` (grey, emission on); the script supplies the base and emission maps |
| `Poseidon.cableChain` | `CableChain_Bend`, `CableChain_Low_1`, `CableChain_Low_2`, in that order |
| `Carriage` joint `lockJointOnDisable` | On, or the elevator sinks through its bottom stop while disabled |
| Root `BoxCollider` (trigger) | Bumper outline, 0.9525 x 0.9525 m. Used by the push-penalty scorer |
| `Drivetrain/Wheels/*` | ±0.308 m in x and z (24.25 in track) |

Until `arm`, the intakes and `stages` are wired, spawning the robot throws null references.

## Hierarchy
Names in **MODEL.md** are kept; `*` marks objects from `Model/Poseidon.fbx`.
```
Poseidon                 tag BlueRobot, layer Robot (every child too)
  Drivetrain             template prefab instance, DriveController.drivetrainParent
  Chassis*, Wheel_*      visuals, plus colliders for the frame and the hopper panels
  Bumpers*, BumperNumbers*   four box colliders on Bumpers, not triggers, y 0.029 to 0.146
  Hopper                 CoralIntake (BoxCollider trigger + ReefscapeGamePieceIntake), HopperTarget, FeederTarget
  Feeder*                FeederRoller_*. Keep its X = -15 deg
  Elevator               empty offset parent at (0, 1.0373, 0.238)
    Carriage*            local position 0. Rigidbody + ConfigurableJoint + GenericJoint, connected to the root Rigidbody
      Arm*               local position 0. Same three components, connected to the Carriage Rigidbody
        ClawRoller_L/R*, CoralTarget, AlgaeTarget, AlgaeIntake
```
The `Elevator` parent matters: `GenericElevator` reads the stage's local position as its height, and in the FBX `Carriage` sits at y 1.0373, which would
read as 40.8 in. `Arm` needs no offset parent, because its pivot is the `Carriage` origin.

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
Same recipe as Pharaoh ("Release prep" in `docs/5885-mod/NOTES.md`). Rebuild both prefabs whenever the hierarchy changes.
- Menu: `Animator` on the root, components stripped.
- Spawn: `Rigidbody` 98 / 4 / 5 with centre of mass 0, stripped with colliders kept, bumper colliders tagged `Bumpers`, bumper meshes in `SpawnpointSelectionSettings`.
- 9496 tags both roots `BlueRobot`; ours are untagged. Check whether that matters.
- Three tutorial cards exist as template copies. They need images and text.
- `Team5885Reefscape_WorkshopMetadata.asset` is ready for a first, Private upload. `publishedFileId` stays 0 until Steam sets it. See `docs/RELEASING.md`.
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

## What was checked
- **Compile**: no errors.
- **FBX import**: scale, axes, bounds, pivots and rest rotations match MODEL.md. Triangle counts differ by a few dozen in total. Material colours were not checked.
- **Motion profile**, stepped at the project's 4.5 ms: every single-axis move time is within 0.01 s of the spec's table.
- **Superstructure path**, profiles only: 323 pose-to-pose moves with a 5-tick feedback lag all finish and none enter the brace or cradle zones. Nor do 4000 moves
  interrupted at random. Idle to L4 takes 0.74 s. Real joint lag may differ.
- **Reef targeting** on the real field, 12 approach angles per reef: each picked a pipe on the near side and lined up with it exactly. The L4 target is 36-39 mm from the
  stock align nodes, which is the difference in stand-off.
- **Not checked**: everything else, including sequences, joints, game pieces, "already scored" switching, left/right in perspective mode, net, processor and LEDs.

## Not implemented
The model's separate claw rollers, feeder rollers and wheels don't spin or steer. Stock robots spin rollers with `GenericAnimationJoint.VelocityRoller`.
MODEL.md has the axes and directions.
