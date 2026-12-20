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
