# CLAUDE.md — MoSimulator-Public (FRC 5885 mod work)

This fork of the MoSimulator public repo holds **FRC team 5885's robot mods**, one modpack per game, all on `main`:
**Pharaoh** (2026 Rebuilt) and **Poseidon** (2025 Reefscape). Neither is the default: say which one you mean.
Branching, naming, versions and Steam releases are in `docs/RELEASING.md`. Read it before renaming, building or publishing a pack.

## Where things are
Both mods are laid out the same way.

| What | Pharaoh | Poseidon |
|---|---|---|
| Modpack (everything that ships) | `Assets/Prefabs/Games/Rebuilt/Robots/Mods/Wiredcats5885Pharaoh/` | `Assets/Prefabs/Games/Reefscape/Robots/Mods/Wiredcats5885Poseidon/` |
| Robot folder (prefabs, scripts, `Model/`) | `.../Wiredcats5885Pharaoh/Pharaoh/` | `.../Wiredcats5885Poseidon/Poseidon/` |
| Model source | `ModSource/pharaoh/` | `ModSource/poseidon/` |
| Notes, decisions, status | `docs/pharaoh/NOTES.md` | `docs/poseidon/NOTES.md` |
| Behaviour spec from robot code | `docs/pharaoh/behaviour-spec.md` | `docs/poseidon/behaviour-spec.md` |
| Renders | `docs/pharaoh/renders/` | `docs/poseidon/renders/` |
| Robot code (read-only) | `D:\Documents\GitHub\2026-RobotCode` | `D:\Documents\GitHub\2025-Poseidon` |
| Play-mode scene | `Assets/Scenes/Rebuilt/Rebuilt.unity` | `Assets/Scenes/Reefscape/Reefscape.unity` |

Poseidon also has `docs/poseidon/MODEL.md` (model build and export) and `TESTING.md` (results and known problems).
Both robot code folders have AdvantageScope GLBs under `.advantagescope/userAssets/`. The CAD in
`D:\Documents\GitHub\2026-Robot-Mechanical` (Inventor) is unusable.

## Rules of the road
- Follow the official docs: https://docs.mosimulator.com/modding/ (summaries in `docs/pharaoh/NOTES.md`).
  Anything undocumented is unsupported by the modding license — don't add custom game pieces/fields/rules.
- The mod assemblies (`Wiredcats5885Pharaoh.asmdef`, `Wiredcats5885Poseidon.asmdef`) are separate, one per pack. Shared framework code is not ours to edit.
- Robot scripts must not add Unity `Update/FixedUpdate`; register work with `Scheduler` in `Init()`.
- `GenericJoint` angles are the joint object's **localRotation** about its axis → a joint object must have
  identity local rotation in its rest pose.
- Frame mapping robot code → Unity: robot +X fwd = Unity +Z, robot +Y left = Unity −X, robot +Z up = Unity +Y.
  Robot-code yaw is CCW+, Unity yaw is CW+.
- Unity MCP: Unity is 2023.2.22f1; the MCP-for-Unity bridge sometimes needs "Start Session" pressed in
  Window > MCP for Unity. `execute_code` uses CodeDom (C# 6: no switch expressions, no `?.` on Unity objects).
- Commit often; never commit the user's unrelated local changes (.vscode, Packages, ProjectSettings).
  `.vscode/settings.json`, `Packages/manifest.json` and `packages-lock.json` are hidden locally with
  `git update-index --skip-worktree` (local solution name, Unity MCP package). After a modpack build, `git restore`
  the `.meta` files the build stamps with `assetBundleName` instead of committing them.

## Framework gotchas (learned the hard way)
- `GenericJoint` / turret PID output (Max) is a target angular velocity in **rad/s**: keep it at 2–15.
  Larger values make the robot explode.
- `RollerGroup.Stop()` is a one-frame override. Calling it in a tick where the base class later calls
  `Feed()` blocks the feed. Use `SetRpm(0)` instead.
- `RollerGroup.GetAverage*Rpm()` returns the multiplier (framework bug), so read `InteractionRoller.realRpm`.
- A FlywheelBehaviour roller-group entry must reference the Flywheel with IntRoller left null.
- A collider with no PhysicMaterial gets Unity's default friction 0.6, and fuel sticks to it. Put
  the pack's Slick material (`SlickPharaoh`, `SlickPoseidon`) on every
  game-piece guide (walls, wedges, hood, rotor).
- An InteractionRoller's `models` entries are spun by the roller. A wrong reference spins the whole group
  (this was the spindexer "orbit" bug).
- After changing the robot hierarchy, rebuild the menu and spawn-select prefabs ("Release prep" in `docs/pharaoh/NOTES.md`).
- Play-mode tests: deactivate spare fuel. Parking it kinematic in one spot stacks hundreds of overlapping
  colliders and runs physics at ~1/7 real time. Re-queue virtual-pad state every frame, because the
  input state can drop held buttons.

## Pharaoh
- `Wiredcats5885Pharaoh.asmdef` does **not** reference Unity.InputSystem: use the `MoSimInput`
  properties from `RebuiltRobotBase`, never `InputAction` directly.
- Rest pose = intake stowed (code 116°), hood 80°, turret 0°. Turret limits are negated (yaw direction).
- Fuel has friction 0.1. Getting it over a bumper needs a game-piece-only **Grip** bumper collider,
  the way the stock CC robot does it (see NOTES.md "Four-bar intake").
- Shots cross the shooter in 1–2 physics steps, so curved guides can't steer them. Launch elevation comes from
  the straight `Turret/Hood/Physics/HoodRamp` (elevation = hood code angle), so don't move it without re-measuring.
  The hood wheels must match flywheel surface speed (`hoodRollerRatio` 1.6). See `docs/pharaoh/NOTES.md` "Shooter rework".
- The curtain is the stock `MoSimLib.NetSolver` (XPBD cloth). Its fabric length is fixed, so `Pharaoh`
  pins the rolled-up rows to the hopper roller at runtime. Don't hand-edit its `customAnchors` beyond the two
  roller rows. `Physics/IntakeFloor` follows the four-bar from the bumper to a vertical stowed wall.
  It opens for pickup and ejection. See "Hopper guides and agitation" in `docs/pharaoh/NOTES.md`.
- `Body/Drive`'s mesh comes from `Model/DrivePharaoh.fbx` (the Drive mesh alone, with the spindexer wall cut), not the main FBX.
  Re-export it with the recipe in `docs/pharaoh/NOTES.md` "Spindexer wall cut" and check each submesh's bounds against the old one.
- Deployed, the intake side-plate colliders slant forward. Anything sticking out ahead of the plate mesh rides up on
  fuel and beaches the robot intake-first (`docs/pharaoh/NOTES.md` "Pile beaching"). Keep them inside the mesh outline and Slick.
- The intake is a four-bar. `Intake` is the driven link (the joint), and `Pharaoh.UpdateFourBar()`
  poses `IntakeCoupler` and `IntakeFollower` from it.

## Poseidon
- Read "Units and signs" and "Hierarchy" in `docs/poseidon/NOTES.md` before touching the elevator or arm.
- Never serialize a mod-defined `[Serializable]` struct or class on the robot: use a ScriptableObject in its own file.
- `Poseidon` must stay above `ReefscapeRobotGamePieceController` on the prefab root.

## Testing in play mode (via Unity MCP `execute_code`)
These steps are for Pharaoh. Poseidon differs: see "Play-mode test recipe" in `docs/poseidon/NOTES.md`.
1. Open `Assets/Scenes/Rebuilt/Rebuilt.unity`, then set `EditorApplication.isPlaying = true`. Wait ~25 s;
   the bridge reconnects by itself, or use `refresh_unity`.
2. Spawn the robot: reflect `RobotSpawnController.EditorTrySwitchRobot(Pharaoh.asset, 0, out err)`.
3. Drive the controls with a virtual pad: `InputSystem.AddDevice<Gamepad>("TestPad5885")`. Replace the robot's
   `MoSimInput` properties through their private setters with actions bound to `/TestPad5885/<control>`
   (IntakeAction = leftTrigger, OuttakeAction = rightTrigger, …). Press controls with `QueueStateEvent`.
4. Inspect fuel in the robot frame (`InverseTransformPoint`). Use `Time.timeScale` for slow motion.
   For pictures, render a temporary Camera into a RenderTexture.
5. Exit with `EditorApplication.isPlaying = false` (`ExitPlaymode` is blocked).
