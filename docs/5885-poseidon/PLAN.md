# Poseidon (FRC 5885, 2025 Reefscape) mod: design and plan

Goal: a playable Poseidon in MoSimulator, built the way Pharaoh was (Blender model first, then Unity).
Done for this pass = the driver can load coral at the station, score L1-L4, take reef algae and score it, in play mode.
Polish comes after the driver has tested it.

## Decisions
- **Separate modpack.** A modpack belongs to one game (`BaseModpackSO.GameOption`), so Poseidon can't join Pharaoh's
  Rebuilt pack. It gets a sibling Reefscape pack.
- **Paths**
  | What | Path |
  |---|---|
  | Modpack | `Assets/Prefabs/Games/Reefscape/Robots/Mods/Team5885Reefscape/` (asmdef `Team5885Reefscape`) |
  | Robot | `.../Team5885Reefscape/Poseidon/` (`Poseidon.prefab`, `Poseidon.cs`, `Poseidon.asset`, `Model/Poseidon.fbx`) |
  | Blender source | `ModSource/5885-poseidon/Poseidon_2025.blend` |
  | Docs, renders | `docs/5885-poseidon/` |
- **Robot code (read-only):** `D:\Documents\GitHub\2025-Poseidon`, GLBs in `.advantagescope/userAssets/Robot_Poseidon/`.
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
| Dpad down / right / left / up (framework Stow, RobotSpecial, IntakeModeToggle, RobotModeToggle) | **Select** L1 / L2 / L3 / L4. It latches like the operator panel and moves nothing. Default L4. Ignored while the right stick is pressed (camera). `PoseidonLevelHud` shows it in the bottom corner of the screen. MoSim's docs don't cover on-screen UI and tell modders to assume anything undocumented is unsupported, so **ask the MoSim team before publishing with it** (to drop it, remove the component from the prefab) |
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

## Rules for everyone
- Read `CLAUDE.md` (repo root) and the relevant parts of `docs/5885-mod/NOTES.md` first. Official docs: https://docs.mosimulator.com/modding/
- Don't edit Pharaoh's files, framework code (`Assets/Scripts`), field, input assets, ProjectSettings or Packages.
- Don't run any git command that changes state. The lead commits. Don't touch the font `.asset` / ShaderGraphSettings changes.
- One agent at a time owns Unity, and one owns Blender. Stay in the tool you were given.
- Settle questions from the robot code, the stock Reefscape robots, or Pharaoh. Record the call in your notes file.
  Escalate to the lead only when none of those answer it.
- Report what you verified and how, and what you didn't. Never report untested behaviour as working.

## Phases
1. Behaviour spec from the robot code -> `robot-behaviour-spec.md`
2. Model: GLBs -> simplified, articulated FBX -> `MODEL.md`, `renders/`
3. Pack scaffold and scripts compile -> `FRAMEWORK.md`
4. Prefab: colliders, joints, elevator, game piece states, station mode, drivetrain, bumpers, LEDs
5. Play-mode tests: station load, L1-L4 on both sides, reef algae low/high, net, processor -> `TESTING.md`
6. Menu and spawn prefabs, metadata, tutorial cards, CLAUDE.md, notes
