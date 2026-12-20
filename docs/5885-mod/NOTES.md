# 5885 MoSim mod — working notes

## Status
- [x] Docs read (summary below), behaviour spec extracted (`robot-behaviour-spec.md`)
- [x] Modpack scaffolded via `Tools/Modding/Create Modpack Folder` logic: mod `Team5885`, robot `5885` (id `Robot5885`), turret template
- [x] `Robot5885.cs` written (compiles)
- [ ] Model: AdvantageScope GLBs → assembled, simplified FBX (Blender)
- [ ] Prefab: model, colliders, joints, rollers, drivetrain, bumpers, preloads
- [ ] Tuning: drive, intake, feed path, shot tables
- [ ] Release prep: bumpers (alliance + vanity), LEDs, tutorial cards, menu + spawn prefabs, penalty setup, metadata

## Decisions
- **Names**: modpack `Team5885`, author `FRC 5885`, robot display name `5885`. (Team name/robot name unknown; easy to change in `Team5885.asset` / `Robot5885.asset`.)
- **Model source**: AdvantageScope GLBs, not CAD (Inventor licence gone). Fasteners/bearings stripped, decimated.
- **Rest pose** of the prefab: intake stowed (116°), hood 80°, turret 0°. Joint targets are offsets from that.
- **Controls mapping** (real driver → MoSim Rebuilt input):
  | Real | MoSim input | Behaviour |
  |---|---|---|
  | LT intake | `Intake` | deploy to 7°, rollers on; release → stays deployed |
  | LB stow | `Stow` | stow intake (116°) |
  | RT shoot | `AutoShoot` (OuttakeAction) | track, spin up, hood, feed when ready; agitate intake |
  | (auto when past hub) | `AutoPass` / neutral zone | pass to nearest pass node, looser tolerances |
  | operator preset shot | `ManualShoot` | fixed RPM/hood |
  | B outtake | `RobotSpecial1` | intake down, all rollers reverse |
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

## Four-bar intake (added 2026-12-20)
- The FBX splits the intake into `IntakeArm` (pin A, the driven link), `IntakeCoupler` (pin B, which carries the rollers) and `IntakeFollower` (pin D).
- In the prefab, `Intake` is the arm joint at A. `Intake/IntakeCoupler` holds the side-plate colliders and the roller group. `IntakeFollower` sits at the root and is visual only.
- `Robot5885.UpdateFourBar()` solves the linkage from the arm's simulated angle and sets the coupler and follower rotations. It runs in FixedUpdate and again in LateUpdate.
  - Driven-link angle = code + 7.426°. Link lengths: AB 0.20319 m, BC 0.12508 m, CD 0.20320 m.
  - Open branch: C = B + a·u + h·n.
- Verified in play mode at code 7: coupler 53.97° (analytic 53.91°), follower 122.15° (analytic 122.07°). Pin C agrees from both links to within 0.1 mm, and the rollers are at (0.157, 0.595) and (0.223, 0.574).
- The side-plate boxes are trimmed so they clear the floor by 2.3 cm when fully deployed.
- Pickup works (2026-12-20). What it took:
  - **Grip bumper on the intake side**, copied from CC.
    - `Bumper3` (front) uses NoFricBounce and excludes GamePiece1 (mask 4096).
    - A duplicate, `Bumper3Grip`, uses the Grip material, excludeLayers 28671 and includeLayers 4096, so it collides only with fuel.
    - Fuel's own material has friction 0.1. Against a plain bumper the ball just spins in place under the rollers.
  - Intake rollers: radius 2.4 in, squish 2.2 in, stiffness 500, at **+2400 rpm**. Positive rpm = pull in.
    - Behaviour is bimodal: a ball either pins or gets launched up at ~5.7 m/s. At 1200–1700 rpm some balls pin; at 2400 all get through.
  - **Hopper lid** (`Physics/LidFront`, `LidRight`, y 0.535). It catches the launched balls. The turret quadrant (x<0.03, z<0) is left open so shots aren't blocked.
  - Tried and dropped: a hidden ramp in front of the bumper, a belt-mode lift roller, and reversing the roller direction (reversed kicks balls out at first contact).
- Fuel collider facts:
  - `Sphere`: GamePiece1, r = 0.075, excludes GamePiece1 (no ball-ball contact on this layer).
  - `Fuel Sphere`: GamePieceAlt, r = 0.070, handles ball-ball contact.

## Hopper dead-zone fill (from the director)
The real robot has foam and tape filling dead zones, which the CAD doesn't show. Balls may only be in the round spindexer drum or above it.
- Drum: centre (x 0.045, z 0.115) in the robot frame, radius ~0.175.
- `Physics/FillFrontLeft`, `FillFrontRight` and `FillBackRight` are sloped wedges over the swerve corners. Each runs from 0.33 m high at the outer edge down to 0.15 m, 0.19 m from the drum centre, so balls roll into the drum.
- The wedges overhang the frame by up to ~10 cm, but only at 0.26 m and above (above the bumpers).
- The preloads were moved to positions where balls settle in this layout.

## Feed path learnings
- `RollerGroup.Stop()` is a one-frame override, so calling it in Shooting() blocked the base class's Feed() in the same tick. StopFeed now uses SetRpm(0).
- The 5885 robot scores its preloads from the spawn position: 5 of 8 in about 6 s, with blue auto fuel score at +16.
- `RollerGroup.GetAverage*Rpm` returns the multiplier (a framework bug), so the at-speed check reads `InteractionRoller.realRpm` instead.
- PID Max on a GenericJoint is in rad/s; keep it at 2–15.
