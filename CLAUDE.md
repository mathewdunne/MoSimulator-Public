# CLAUDE.md — MoSimulator-Public (FRC 5885 mod work)

This fork of the MoSimulator public repo holds **FRC team 5885's robot mods**, one modpack per game, all on `main`.
Branching, naming, versions and Steam releases are in `docs/RELEASING.md`. Read it before renaming, building or publishing a pack.

The first mod is the 2026 Rebuilt robot, Pharaoh. There is also a mod of 5885's **2025 Reefscape robot, Poseidon**. It is a separate modpack
because a pack belongs to one game: `Assets/Prefabs/Games/Reefscape/Robots/Mods/Team5885Reefscape/`. Its docs are in
`docs/5885-poseidon/` (start with `PLAN.md`; `FRAMEWORK.md` has the play-test recipe, `TESTING.md` the known problems) and its
model source in `ModSource/5885-poseidon/`. Everything below is about the 2026 robot unless it says otherwise.

## Where things are
| What | Path |
|---|---|
| Modpack (everything that ships) | `Assets/Prefabs/Games/Rebuilt/Robots/Mods/Team5885/` |
| Robot prefab / script / metadata | `.../Team5885/Robot5885/` (`Robot5885.prefab`, `Robot5885.cs`, `Robot5885.asset`) |
| Menu + spawn-select prefabs | `.../Robot5885/Robot5885MainMenu.prefab`, `Robot5885SpawnSelect.prefab` |
| Imported robot model (FBX) | `.../Robot5885/Model/5885(2026).fbx` |
| Blender source (simplified) | `ModSource/5885/5885_2026.blend` |
| Foam blocks and tape ramp | `ModSource/5885/HopperGuides5885.blend` → `Model/HopperGuides5885.fbx` |
| Notes, decisions, status | `docs/5885-mod/NOTES.md` |
| Behaviour spec from robot code | `docs/5885-mod/robot-behaviour-spec.md` |
| Model renders | `docs/5885-mod/renders/` |

External sources (read-only): robot code `D:\Documents\GitHub\2026-RobotCode` (AdvantageScope GLBs in
`.advantagescope/userAssets/Robot_2026/`), CAD `D:\Documents\GitHub\2026-Robot-Mechanical` (Inventor, unusable).

## Rules of the road
- Follow the official docs: https://docs.mosimulator.com/modding/ (summaries in `docs/5885-mod/NOTES.md`).
  Anything undocumented is unsupported by the modding license — don't add custom game pieces/fields/rules.
- The mod assembly (`Team5885.asmdef`) does **not** reference Unity.InputSystem: use the `MoSimInput`
  properties from `RebuiltRobotBase`, never `InputAction` directly.
- Robot scripts must not add Unity `Update/FixedUpdate`; register work with `Scheduler` in `Init()`.
- `GenericJoint` angles are the joint object's **localRotation** about its axis → a joint object must have
  identity local rotation in its rest pose. Rest pose = intake stowed (code 116°), hood 80°, turret 0°.
- Frame mapping robot code → Unity: robot +X fwd = Unity +Z, robot +Y left = Unity −X, robot +Z up = Unity +Y.
  Robot-code yaw is CCW+, Unity yaw is CW+ (so turret limits are negated).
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
  `Slick5885.physicMaterial` on every fuel guide (walls, wedges, hood, rotor).
- An InteractionRoller's `models` entries are spun by the roller. A wrong reference spins the whole group
  (this was the spindexer "orbit" bug).
- After changing the robot hierarchy, rebuild the menu and spawn-select prefabs (NOTES.md "Release prep").
- Fuel has friction 0.1. Getting it over a bumper needs a game-piece-only **Grip** bumper collider,
  the way the stock CC robot does it (see NOTES.md "Four-bar intake").
- Shots cross the shooter in 1–2 physics steps, so curved guides can't steer them. Launch elevation comes from
  the straight `Turret/Hood/Physics/HoodRamp` (elevation = hood code angle), so don't move it without re-measuring.
  The hood wheels must match flywheel surface speed (`hoodRollerRatio` 1.6). See NOTES.md "Shooter rework".
- Play-mode tests: deactivate spare fuel. Parking it kinematic in one spot stacks hundreds of overlapping
  colliders and runs physics at ~1/7 real time. Re-queue virtual-pad state every frame, because the
  input state can drop held buttons.
- The curtain is the stock `MoSimLib.NetSolver` (XPBD cloth). Its fabric length is fixed, so `Robot5885`
  pins the rolled-up rows to the hopper roller at runtime. Don't hand-edit its `customAnchors` beyond the two
  roller rows. `Physics/IntakeFloor` follows the four-bar from the bumper to a vertical stowed wall.
  It opens for pickup and ejection. See "Hopper guides and agitation" in NOTES.md.
- `Body/Drive`'s mesh comes from `Model/Drive5885.fbx` (the Drive mesh alone, with the spindexer wall cut), not the main FBX.
  Re-export it with the recipe in NOTES.md "Spindexer wall cut" and check each submesh's bounds against the old one.
- Deployed, the intake side-plate colliders slant forward. Anything sticking out ahead of the plate mesh rides up on
  fuel and beaches the robot intake-first (NOTES.md "Pile beaching"). Keep them inside the mesh outline and Slick.
- The intake is a four-bar. `Intake` is the driven link (the joint), and `Robot5885.UpdateFourBar()`
  poses `IntakeCoupler` and `IntakeFollower` from it.

## Testing in play mode (via Unity MCP `execute_code`)
1. Open `Assets/Scenes/Rebuilt/Rebuilt.unity`, then set `EditorApplication.isPlaying = true`. Wait ~25 s;
   the bridge reconnects by itself, or use `refresh_unity`.
2. Spawn the robot: reflect `RobotSpawnController.EditorTrySwitchRobot(Robot5885.asset, 0, out err)`.
3. Drive the controls with a virtual pad: `InputSystem.AddDevice<Gamepad>("TestPad5885")`. Replace the robot's
   `MoSimInput` properties through their private setters with actions bound to `/TestPad5885/<control>`
   (IntakeAction = leftTrigger, OuttakeAction = rightTrigger, …). Press controls with `QueueStateEvent`.
4. Inspect fuel in the robot frame (`InverseTransformPoint`). Use `Time.timeScale` for slow motion.
   For pictures, render a temporary Camera into a RenderTexture.
5. Exit with `EditorApplication.isPlaying = false` (`ExitPlaymode` is blocked).
