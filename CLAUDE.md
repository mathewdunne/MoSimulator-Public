# CLAUDE.md — MoSimulator-Public (FRC 5885 mod work)

This checkout of the MoSimulator public repo is being used to build a **robot mod for FRC team 5885's
2026 "Rebuilt" robot**. Work happens on branch `mod/5885`.

## Where things are
| What | Path |
|---|---|
| Modpack (everything that ships) | `Assets/Prefabs/Games/Rebuilt/Robots/Mods/Team5885/` |
| Robot prefab / script / metadata | `.../Team5885/Robot5885/` (`Robot5885.prefab`, `Robot5885.cs`, `Robot5885.asset`) |
| Menu + spawn-select prefabs | `.../Robot5885/Robot5885MainMenu.prefab`, `Robot5885SpawnSelect.prefab` |
| Imported robot model (FBX) | `.../Robot5885/Model/5885(2026).fbx` |
| Blender source (simplified) | `ModSource/5885/5885_2026.blend` |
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
- Commit often on `mod/5885`; never commit the user's unrelated local changes (.vscode, Packages, ProjectSettings).
