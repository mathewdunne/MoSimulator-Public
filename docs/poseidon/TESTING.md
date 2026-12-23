# Poseidon play-mode tests

Run in `Assets/Scenes/Reefscape/Reefscape.unity` with a virtual gamepad on the robot's normal input actions.
The robot was teleported to each start pose, then driven with sticks and buttons. A place, net or processor shot
passes only if the game's own scoring counts it. The match timer was held for most tests.

Counts are for arm torque limit 50 N m unless a row says otherwise, on the model before the LED panels were added.

## Recheck after the controls were matched to the real robot
Blue only, on the default gamepad bindings, robot teleported to each start. RT coral, RB feeder latch, LT net, LB reef algae. The older sections
below used the old buttons, and their processor, lollipop and LB/RB line-up rows no longer apply.

| Test | Result |
|---|---|
| RB tapped once on the way, then drive to the station | 8/8 loaded, no coral dropped early. Both stations, one of them with algae held |
| Feeder on, nose towards the station | no drops in 3 s (before the facing check it threw coral until the pile tipped the robot) |
| LB on each of the six faces, starts facing the reef, sideways and backwards, 1.4 to 3.4 m from the reef centre | 6/6, right height every time |
| LT net after those | 6/6 |
| Coral loaded while holding algae | waits in the feeder, handed off after the net shot |
| RT with algae held; LB, LT and dpad up with coral held | nothing happens |
| RT released early, then pressed again | cancels, then scores |
| L2 / L4 with RT | two L2 and four L4 counted. L1 and L3 not rerun |

Attempts on a face with no algae, or with two, are not counted.

## Gentler net release
`netForce` went from 5.25 to 1, so the algae rolls out of the claw into the net instead of being lobbed. Peak rise is measured from the
algae centre at release. "Scored" means the game's own net scorer holds the algae 2.3 s later.

| `netForce` | Peak height | Rise | Scored |
|---|---|---|---|
| 5.25 (before) | 3.09 m | 0.50 to 0.52 m | 4/4 |
| 1 (now), Blue | 2.59 m | 0.02 m | 6/6 |
| 1 (now), Red | 2.59 m | 0.02 m | 12/12 |

Shots were spread along both nets, 0.66 to 3.33 m from the field centre. None fell back on the robot. In a separate sweep on Blue, every value from
0 to 3.5 scored, and 1 also scored with the robot 6 cm too close and 10 cm too far. Not counted: three tries where the robot jammed before
releasing (problem 7), two that followed a jam and tracked the wrong algae, and one where the tester failed to load an algae.

## Net release after the arm stops
The algae sometimes rolled forwards out of the claw. It was let go as soon as the arm was within 5 deg of the net angle, still swinging, and
the held algae trails the arm by up to a frame. "Ahead" is the algae centre in front of the robot centre at release.
Blue only, random starts, stick neutral or held towards, away from or along the net.

| | Ahead | Stick towards the net | Other sticks |
|---|---|---|---|
| Released mid-swing (before) | 57 to 129 mm | 1/4 | 12/12 |
| Arm at rest for 0.1 s (now) | 0 to 5 mm | 18/18 | 14/14 |

Eight of the 32 were at 20 fps, the rest at about 32.

## Face buttons and dpad
Blue, virtual gamepad, one run each. All passed: dpad down/right/left/up picks L1 to L4 (L2 and L3 have since been swapped: left is L2, right is L3; not rerun) and is ignored with the right stick pressed; A does nothing with
the arm down and places after RT is let go short of the target; B ejects while RT is still held; X cancels RT and stops the feeder; Y hands off a coral
that was waiting for the robot to back away. On the installed build: A places while RT is still held, and B ejects held algae.

## Level readout
The text matched the selected level for all four dpad presses and sits clear of the scoreboard and FPS counter at 1193x729. The split-screen corner choice
was checked by calling it with a second robot spawned; a real two-player match was not played.

## Recheck on the final model
Run after the new model, real LED patterns, cable chain and elevator lock went in. Physics colliders did not change.

| Test | Blue | Red |
|---|---|---|
| L1 / L2 / L3 / L4, algae removed | 3/3, 4/4, 4/4, 4/4 | - , 1/1, 1/1, 1/1 |
| Station load, up to 0.2 m off centre | 5/5 | 1/1 |
| Reef algae low / high, net, processor | 2/2, 1/1, 2/2, 1/1 | not run |
| Disabled mid-score, then enabled | not run | 1/1 |

Largest lift 0.1 mm, pitch 0.04 deg. The elevator now holds still while disabled (0 mm, before up to 295 mm, which took it below its bottom stop).
LED patterns seen in play mode: disabled, auto countdown, idle, holding, line-up, placing. Not looked at: intake blink, algae line-up cyan, station green flash.

## Results

| Test | Blue | Red | Notes |
|---|---|---|---|
| L1, hold RT | 8/8 | 3/3 | reef algae removed first |
| L2, hold RT | 18/18 | 7/7 | same |
| L3, hold RT | 18/18 | 7/7 | same |
| L4, hold RT | 18/18 | 7/7 | same |
| LB/RB then RT, live L4 to L2, cancel by release, Stow with RT held, force eject | 6/6 | 6/6 | one run of each per alliance |
| Station load, up to 0.3 m off centre, up to 15 deg | 25/25 | 18/18 | one coral each, about 0.75 s from hopper to claw |
| Station load, 0.55 m off centre | 8/12 | 2/2 | see problem 2 |
| Reef algae | 12/12 | 18/18 | low and high faces, tilt 0.9 deg or less |
| Processor | 6/6 | 9/9 | plus one failure on Red, see problem 5 |
| Net | 11/13 | 22/22 | final net code, see problem 4 |
| Lollipop | 5/5 | 7/7 | valid attempts only, see "Discarded results" |
| Load and score, 5 in a row | 5/5, 4/5 | 5/5 | see problem 6 |
| Full-speed retreat and spin from the L4 pose | 2/2 | 1/1 | no tilt |
| Match reset | 1/1 | 3/3 | preload back in the claw; the Blue run was before the torque limit |
| Disabled at the end of auto mid-score, then enabled | 1/1 | 1/1 | scores L4 after enabling |

Every setpoint settles within 1.05 s. After settling, the largest drift was 0.8 mm (elevator) and 1.9 deg (arm,
while pushing on algae).

## Coral placement lifting the robot

The held coral's colliders belong to the arm, so a coral pushed onto a branch by an arm of unlimited strength levers
up the chassis. Lift and pitch are measured every physics step.

| Case | Lift | Pitch |
|---|---|---|
| Before, L3, release 0.17 s / 0.21 s after the slam starts | 17 / 218 mm | 3.2 / 24.9 deg |
| Before, L4, release 0.28 s | 136 mm | 10.3 deg |
| Before, L2 or L3 blocked by reef algae | 32 to 54 mm | 3.7 to 10 deg |
| Now, L2, L3 and L4 (9 measured places each on Blue, both sides) | 0.2 mm or less | 0.04 deg or less |
| Now, L2 or L3 blocked by reef algae (3 places) | 1.7 mm or less | 0.16 deg or less |

The "before" L3 and L4 rows come from a sweep of the release time, not from one fixed old setting. The fix is earlier
release plus an arm torque limit. The arm speed and acceleration limits are unchanged.

## Changed values

| Value | Old | New | Why |
|---|---|---|---|
| Score L2 / Scored L2 elevator | 0.28 m (real) | 0.366 m | coral lines up with the branch |
| Score L2 / Scored L2 arm | -70 / -35 deg (real) | -71.5 / -50 deg | same |
| L2 coral pitch in the claw | none | 53 deg | a held coral is rigid here; on the robot the branch turns it |
| L2 release | 0.1 s, +6 | 0 s, -2, 1.5 m/s cap, 0.3 s | the old push flung the coral |
| L3 / L4 release delay | 0.1 s | 0.13 / 0.18 s | 0.1 s often missed, later lifts the robot |
| L1 distance / lateral offset | 1.311 / 0.279 m | 1.321 / 0.30 m | claw caught on a branch |
| Arm torque limit | none | 50 N m | stops the arm lifting the robot |
| Net release | 8 | 1 | 8 threw over the net. 5.25 scored but lobbed the algae; at 1 it rolls out like on the real robot, see "Gentler net release" |
| Coral and algae intake pull | strong | weak, larger reach | the reaction force tipped the robot |

All other setpoints match the robot code. Script changes: the robot backs off before a large arm swing, squares up
before the last 8 cm, backs out before lifting reef algae, and turns clear of the barge before raising for the
net.

## Known problems

1. **L3 fails while the face still has its algae.** L2 fails too on low-algae faces. The arm stops against the algae,
   or the game rejects a coral that touches it. The robot waits until RT is released. L4 works on every face, and L2
   works on high-algae faces.
2. **Far off centre at the station.** Four of 12 Blue loads at 0.55 m failed: one got no coral, and three tipped the
   robot 10 to 13.5 deg (coral still loaded). In the attempt that was traced, it had driven onto a loose coral.
3. Fixed: the elevator sagged while disabled.
   Also fixed: it shot up 0.8 m and came back down when the robot was first enabled. Now 3/3 spawns (one enabled, two match resets) only rise the 0.1 m to idle.
4. Probably fixed: two of 13 Blue net shots missed. See "Net release after the arm stops".
5. **One Red processor attempt got stuck**, tilted 14 deg, after starting 1.3 m from the processor. Starts at 1.5 to
   1.7 m all worked. Cause not confirmed.
6. **One L4 in a Blue 5-in-a-row did not count.** Earlier tests had probably filled both L4 branches on that face.
   Not confirmed.
7. **Net line-up can jam on the centre post.** Three of four LT presses with the robot almost level with the centre post (x 2.3, z 0.3) wedged a
   bumper corner on the barge's centre post, about 14 deg off square in the one that was measured. The robot never releases, and waits until LT is
   let go. Starts at 0.7 m or more worked.

## Discarded results

These are tester faults, not counted above:

- Seven Blue loads (and what followed them) after the game's 60 coral per alliance ran out.
- Red runs where the game had only built Blue coral.
- Two Red 5-in-a-row runs where the tester drove straight into the reef on the way to a station.
- Lollipop attempts after the tester had knocked that algae away, and pickups that started with algae already held.

## Not tested

- A person driving with a real controller.
- A full match, including the end of the match.
- Reef algae still in place for most L2 and L3 tests (it was removed first), and for any Red coral test.
- Other robots on the field, multiplayer, and the built modpack.
- Menu, spawn-select and tutorial prefabs inside the game's own menus.

Pictures of the final model are in `screenshots/`.
