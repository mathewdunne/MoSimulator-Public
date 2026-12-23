# Poseidon (5885, 2025 Reefscape): behaviour spec extracted from robot code

Source: `D:\Documents\GitHub\2025-Poseidon`, `main` @ `c43046b` (2025-05-29). Paths are relative to `src/main/java/frc/robot/`.
WPILib frame: +X forward, +Y left, +Z up, yaw CCW+. Robot origin is the drivetrain centre at floor level.

Items marked **(calc)** are not in the code. They are computed here from code constants, using an ideal trapezoid profile where
a time is given. Items marked **(GLB)** were measured from the vertices in the AdvantageScope model files. Everything else is a direct reading.

**Key facts**
- Two degrees of freedom: a 0-0.78 m elevator and an arm on the carriage (-90° to +120°, normally pointing down at rest).
- Coral enters from the **back** of the robot and is scored from the **front**. The net is scored **backwards**, over the back of the robot.
- One roller motor in the claw handles coral and algae. It is never switched off while holding.
- No climber on `main` (an unmerged `origin/climb` branch adds climb states).
- Setpoints are `TunableDouble`s with `kTuning = true` (`Constants.java:27`), so a dashboard could override them live under
  `/Tuning/Elevator/*` and `/Tuning/Arm/*`. The values here are the code defaults.

## Drivetrain (`subsystems/drive/DriveConstants.java`)
| Item | Value |
|---|---|
| Modules | SDS MK4i L2, 6.75:1 drive, 150/7:1 steer, NEO drive + NEO steer (1 each) |
| Wheel | radius 1.944 in (dia 3.888 in, 0.0988 m), colson, COF 0.899 |
| Trackwidth / wheelbase | 24.25 in / 24.25 in (0.616 m). Drive base radius 0.4355 m (calc) |
| Max linear speed | 3.6 m/s |
| Max angular speed | 3.6 / 0.4355 = 8.27 rad/s, 474°/s (calc from the code's formula) |
| Max linear accel | 5.4 m/s² (auto-align and paths only, see below) |
| Max angular accel | 8.0 rad/s² (same) |
| Module steer limits | 24 rad/s, 160 rad/s² |
| Current limits | drive 35 A, steer 25 A |
| Mass / MOI | 130 lb (58.97 kg) / 4.2 kg·m² |
| Bumper outline | 37.5 x 37.5 in (0.9525 m), from `kMapleSimConfig`. The chassis GLB is also 0.952 m square (GLB) |
| Frame size | **not in the code** |

Teleop drive (`commands/DriveCommands.java:101-153`):
- Field-relative, flipped 180° for red. Left stick translates, right stick X rotates.
- Deadband 0.1 on stick magnitude, then squared. Full stick = 3.6 m/s and 8.27 rad/s.
- **No accel limit or slew rate in teleop.** The setpoint generator is commented out (`Drive.java:251-255`).
- **No elevator-height slow-down.** `runVelocity` supports one (`speed *= 1 - 0.3 * height/0.78`), but the line that connects the elevator is
  commented out (`RobotContainer.java:247`), so the factor is always 0.

## Elevator (`subsystems/SuperStructure/SuperStructureConstants.java:10-58`, `Elevator/Elevator.java`)
- Travel 0 to 0.78 m. Position is carriage height above its lowest point.
- Max velocity 1.02 m/s, max accel 3.62 m/s² (trapezoid profile). Tolerance ±0.015 m, position only.
- 2 NEOs, 86 motor rotations per metre, 30 A each.
- Powers on at 0 and immediately rises to IDLE (0.1 m) when enabled (`Elevator.java:53-57`).
- Stage count is not in the code. The model has one moving elevator part. At h = 0 that carriage spans z 0.123-1.063 m, x 0.128-0.288 m,
  y ±0.181 m (GLB).

| Setpoint | STOW | IDLE | L2 | ALGAE_L3 | AFTER_ALGAE_L2 | AFTER_ALGAE_L3 | L4 | NET |
|---|---|---|---|---|---|---|---|---|
| metres | 0.0 | 0.1 | 0.28 | 0.3 | 0.1 | 0.4 | 0.65 | 0.78 |

## Arm (`SuperStructureConstants.java:60-109`, `Arm/Arm.java`)
- **Sign:** degrees from horizontal. 0 = horizontal forward (+X), -90 = straight down, + = up, 90 = straight up, >90 leans over the back.
  It always swings through the front. The WPILib pitch is the negative of this angle.
- Range -90° to +120°. Only the physics sim enforces it; closed-loop control does not clamp.
- Max velocity 7.0 rad/s (401°/s), max accel 35 rad/s² (2005°/s²). Tolerance ±5°, position only.
- Length 0.58 m, pivot to end-effector point. 1 NEO, 83.88:1 (calc), 30 A.
- **Pivot in the robot frame:** x = 9.5 in = 0.2413 m, y = 0, z = 0.15 + 35 in + h = **1.039 + h** m (`SuperStructure.java:255-257, 286-290`).
  It moves straight up with the carriage, 1:1 with elevator height h.
- **End-effector point:** x = 0.2413 + 0.58·cos(a), z = 1.039 + h + 0.58·sin(a) (`SuperStructure.java:294-303`).

| Setpoint | deg | Setpoint | deg |
|---|---|---|---|
| IDLE | -90 | CORAL_L2 | -70 |
| IDLE_ALGAE | 60 | SCORED_CORAL_L2 | -35 |
| ALGAE_L2 | -10 | CORAL_REEF_HIGH (L3, L4) | 50 |
| ALGAE_L3 | 0 | SCORED_REEF_HIGH (L3, L4) | -10 |
| CORAL_L1 | -45 | NET | 108 |
| PROCESSOR | -55 | ALGAE_LOLLIPOP | -50 |

## Superstructure states (`SuperStructureState.java`)
End-effector x/z are (calc) from the formula above, in the robot frame.

| State | Elevator m | Arm deg | EE x m | EE z m |
|---|---|---|---|---|
| IDLE | 0.10 | -90 | 0.241 | 0.559 |
| INTAKE_CORAL (handoff grab) | 0.00 | -90 | 0.241 | 0.459 |
| IDLE_ALGAE | 0.00 | 60 | 0.531 | 1.541 |
| SCORE_CORAL_L1 | 0.10 | -45 | 0.651 | 0.729 |
| SCORE_CORAL_L2 | 0.28 | -70 | 0.440 | 0.774 |
| SCORED_CORAL_L2 | 0.28 | -35 | 0.716 | 0.986 |
| SCORE_CORAL_L3 | 0.00 | 50 | 0.614 | 1.483 |
| SCORED_CORAL_L3 | 0.00 | -10 | 0.812 | 0.938 |
| SCORE_CORAL_L4 | 0.65 | 50 | 0.614 | 2.133 |
| SCORED_CORAL_L4 | 0.65 | -10 | 0.812 | 1.588 |
| INTAKE_ALGAE_L2 | 0.00 | -10 | 0.812 | 0.938 |
| AFTER_ALGAE_L2 | 0.10 | -10 | 0.812 | 1.038 |
| INTAKE_ALGAE_L3 | 0.30 | 0 | 0.821 | 1.339 |
| AFTER_ALGAE_L3 | 0.40 | 0 | 0.821 | 1.439 |
| INTAKE_LOLLIPOP | 0.00 | -50 | 0.614 | 0.595 |
| SCORE_ALGAE_PROCESSOR | 0.00 | -55 | 0.574 | 0.564 |
| BEFORE_NET | 0.78 | 60 | 0.531 | 2.321 |
| SCORE_ALGAE_NET | 0.78 | 108 | 0.062 | 2.371 |
| BEFORE_L3 | 0.10 | -90 | 0.241 | 0.559 |

L2 moves **up** when placing (-70 to -35). L3 and L4 slam **down** (50 to -10).

### Transitions (`StateGraph.java`)
Edges are one-way. A request runs a breadth-first search from the current state and visits every state on the shortest path
(`SuperStructure.java:102-183`). Within one step the elevator and arm move **at the same time**. The next step starts once both are in tolerance.

| From | Legal next states |
|---|---|
| IDLE | INTAKE_CORAL, INTAKE_ALGAE_L2, INTAKE_ALGAE_L3, SCORE_L1, SCORE_L2, BEFORE_L3, SCORE_L4, INTAKE_LOLLIPOP |
| INTAKE_CORAL | IDLE |
| BEFORE_L3 | IDLE, SCORE_L3 |
| SCORE_L1 | IDLE, INTAKE_ALGAE_L2, INTAKE_ALGAE_L3, SCORE_L2, SCORE_L3, SCORE_L4 |
| SCORE_L2 | IDLE, SCORE_L1, SCORE_L3, SCORE_L4, SCORED_L2 |
| SCORE_L3 | IDLE, BEFORE_L3, SCORE_L1, SCORE_L2, SCORE_L4, SCORED_L3 |
| SCORE_L4 | IDLE, SCORE_L1, SCORE_L2, SCORE_L3, SCORED_L4 |
| SCORED_L2, SCORED_L3, SCORED_L4 | IDLE, INTAKE_ALGAE_L2, INTAKE_ALGAE_L3 |
| INTAKE_ALGAE_L2 | AFTER_ALGAE_L2 |
| INTAKE_ALGAE_L3 | AFTER_ALGAE_L3 |
| AFTER_ALGAE_L2, AFTER_ALGAE_L3 | IDLE_ALGAE, INTAKE_ALGAE_L2, INTAKE_ALGAE_L3, BEFORE_NET |
| INTAKE_LOLLIPOP | IDLE_ALGAE |
| IDLE_ALGAE | IDLE, INTAKE_ALGAE_L2, INTAKE_ALGAE_L3, BEFORE_NET, INTAKE_LOLLIPOP, SCORE_ALGAE_PROCESSOR |
| BEFORE_NET | SCORE_ALGAE_NET, SCORE_ALGAE_PROCESSOR |
| SCORE_ALGAE_NET | IDLE, IDLE_ALGAE, INTAKE_ALGAE_L2, INTAKE_ALGAE_L3 |
| SCORE_ALGAE_PROCESSOR | IDLE, BEFORE_NET |

Paths that matter, found by running the same search (same edge order) on the parsed graph:

| Request | Actual path |
|---|---|
| IDLE to L3 | IDLE > **SCORE_L1** > SCORE_L3. BEFORE_L3 is never used: L1 is listed first and the paths are the same length |
| IDLE to L1, L2, L4 | direct |
| Any SCORED to IDLE | direct |
| INTAKE_CORAL to anything | via IDLE |
| Reef algae to IDLE_ALGAE | INTAKE_ALGAE_Lx > AFTER_ALGAE_Lx > IDLE_ALGAE |
| IDLE_ALGAE to net | IDLE_ALGAE > BEFORE_NET > SCORE_ALGAE_NET |
| **BEFORE_NET to IDLE** (net cancelled early) | BEFORE_NET > **SCORE_ALGAE_NET** > IDLE, so the arm flicks back to 108° first |
| IDLE to IDLE_ALGAE | IDLE > INTAKE_LOLLIPOP > IDLE_ALGAE |
| IDLE to processor | IDLE > INTAKE_LOLLIPOP > IDLE_ALGAE > PROCESSOR |
| IDLE to BEFORE_NET | IDLE > INTAKE_ALGAE_L2 > AFTER_ALGAE_L2 > BEFORE_NET |

**Why these intermediates exist.** The code gives almost no reasons: only "transition for between idle and L3" (`SuperStructureState.java:29`) and "Modified to only go to AFTER_ALGAE_x"
(`StateGraph.java:133,148`). The following is interpretation: INTAKE_CORAL exits only through IDLE so the claw lifts 0.1 m clear of the
hopper before swinging; AFTER_ALGAE lifts the algae 0.1 m off the reef before moving; BEFORE_NET reaches full height before the arm passes vertical.

**Interrupt quirk:** when a move is interrupted, the state it was heading for is recorded as the current state even if it was not reached
(`SuperStructure.java:182`). The next path starts from there, so interrupted moves can skip a protective step.

### Move times (calc, ideal profile, start to within tolerance)
| Move | Time |
|---|---|
| Elevator 0.1 m (handoff leg) | 0.24 s |
| Elevator 0.1 to 0.65 (IDLE to L4) | 0.73 s |
| Elevator 0 to 0.78 (IDLE_ALGAE to BEFORE_NET) | 0.96 s |
| Arm -90 to 50 (IDLE to L4) | 0.48 s |
| Arm 50 to -10 (L3/L4 place) | 0.28 s |
| Arm -70 to -35 (L2 place) | 0.19 s |
| Arm 60 to 108 (net throw) | 0.24 s |

## AdvantageScope components (`.advantagescope/userAssets/Robot_Poseidon/config.json`)
**model_0 = elevator carriage. model_1 = arm (with claw).** Confirmed by the log keys and by the geometry (GLB).

Logged poses (`SuperStructure.java:281-290`), h = elevator m, a = arm rad:
- `SuperStructure/Mechanism3d/0-ElevatorCarriage` = translation (0, 0, h), no rotation.
- `SuperStructure/Mechanism3d/1-Arm` = translation (0.2413, 0, 1.039 + h), rotation (roll 0, **pitch -a**, yaw 0).

Zeroing from the config. Rotations are applied in order about fixed axes, then the position is added:

| File | Rotations | Position m | Result (GLB) |
|---|---|---|---|
| `model.glb` chassis | x +90, z +90 | (0, 0, 0) | x, y ±0.476, z 0-1.069. Includes bumpers |
| `model_0.glb` carriage | x +180, z +90 | (0.238, 0, 0.58) | x 0.128-0.288, y ±0.181, z 0.123-1.063 at h = 0 |
| `model_1.glb` arm | x -90, y +180 | empty, treated as 0 | x -0.084 to 0.579, y ±0.098, z ±0.084. Pivot at origin, pointing +X at a = 0 |

Robot-frame point = loggedPose ∘ (zeroedPosition + zeroedRotation · meshVertex):
- `carriage(v) = (0.238, 0, 0.58 + h) + Rz(90)·Rx(180)·v`
- `arm(v) = (0.2413, 0, 1.039 + h) + Ry(-a)·Ry(180)·Rx(-90)·v`

The carriage uses 0.238 and the arm pivot 0.2413, a 3 mm mismatch in the source. The Mechanism2d drawing adds another 0.05 m in x; ignore it.

Held-piece poses, visualiser only (`util/GamePieces/GamePieceVisualizer.java:153-173`), relative to the end-effector point in the arm frame:
- Coral: 0.05 m back toward the pivot, long axis **perpendicular to the arm** in the X-Z plane. It is horizontal fore-aft at -90° and nearly vertical at -10°.
- Algae: centre 0.1 m beyond the end-effector point, along the arm.

## Feeder and beam break (`subsystems/Feeder/`, `io/beambreak/`)
- 2 motors (second follows, reversed), modelled as NEO 550s in sim, 20 A. Feed **8 V**, slow feed **6 V**. No rpm target.
- One beam break (DIO 0), true when the digital input reads low. Two rising-edge debounces in series, 0.10 s and 0.12 s, so
  detection takes about 0.22 s (calc). Clearing is not debounced.
- The exact beam position is not in the code. Coral must fully pass it before the handoff.

### Handoff, step by step
1. Driver taps RB (0.1 s debounce). Feeder runs at 8 V. **It latches**; RB does not have to be held (`Feeder.java:105-142`).
2. Coral breaks the beam (after debounce): feeder drops to 6 V.
3. Beam clears: feeder stops, "handoff ready" is set. LEDs go to IDLE.
4. In teleop that flag starts `CoralHandoffCommand` automatically (`RobotContainer.java:402-404`):
   1. Superstructure to IDLE (0.1 m, -90°). Instant if already there.
   2. Claw intake on at +12 V.
   3. INTAKE_CORAL: carriage drops 0.1 m to 0 (0.24 s calc).
   4. Back to IDLE, up 0.1 m (0.24 s calc).
   5. Clear the flag, stop the feeder, LEDs green.
5. The claw **stays at +12 V** until something scores or ejects.

About 0.5 s from beam clear to finished (calc). There is **no check that the claw got the coral**, and no check that the claw is empty first.
In the team's own sim, the beam breaks 1.0 s after feeding starts near a station and clears 0.25 s later (`Feeder.java:99`).

## End effector (`subsystems/EndEffector/EndEffector.java`)
| Action | Volts |
|---|---|
| Intake (coral or algae) | +12 |
| Hold algae | +12 (same as intake) |
| Coral outtake | -10 |
| Algae eject | -12 |

- 1 motor (NEO 550 in sim), 1:1 in the constants, 10 A limit, coast mode. No surface speed is given.
- Holding algae = filtered velocity < 2000 rpm **and** filtered current > 8 A. Filter time constants 0.05 s and 0.3 s. No debounce.
- `isHoldingCoral()` (>10 A and >800 rpm) exists but nothing uses it.

## Auto-align (`DriveCommands.java:51-97, 321-411`, `util/ChassisTrapezoidalController.java`)
- Straight line to the target: a trapezoid profile on the remaining distance, plus a separate one for heading.
- Limits 3.6 m/s, 5.4 m/s², 8.27 rad/s, 8 rad/s².
- Translation PD: kP 4.5, kD 0.7. Rotation PD: kP 5.0, kD 0.3. No velocity feedforward.
- Done when within **0.02 m and 1.5°** for 0.1 s. "Loose" version (algae, net): **0.06 m and 4.5°**.
- Driver sticks are **ignored** while it runs. A version that adds joystick input (`adjustablePidToPose`) exists but is unused.
- Bug: if a loose align is interrupted, the loose tolerance stays active until a later loose align completes.

## Reef targets (`util/FieldConstants.java:102-284`)
Blue-origin field, 17.548 x 8.052 m (welded). Reef centre (4.489, 4.026) m. Red is the blue pose rotated 180° about the field centre.

| Face index | 0 | 1 | 2 | 3 | 4 | 5 |
|---|---|---|---|---|---|---|
| Direction from reef centre | 180° | 120° | 60° | 0° | -60° | -120° |
| Tag, blue / red | 18 / 7 | 19 / 6 | 20 / 11 | 21 / 10 | 22 / 9 | 17 / 8 |
| Algae | **L3** | L2 | **L3** | L2 | **L3** | L2 |

Branch ID = face x 2 + (0 = right, 1 = left). **Right and left are as seen by the robot facing the reef.**

The align pose is the **robot centre**, front facing the reef, square to the face (`rotationOffset` is 0 for every level).
Code: distance from reef centre = 30.738 in - xOffset (xOffset is negative); lateral = ±(6.0 in - yOffset).

| Level | xOffset m | Centre to reef centre m | Centre to face (tag) plane m (calc) | Bumper gap to face m (calc) | Lateral from face centreline m |
|---|---|---|---|---|---|
| L1 | -0.53 | 1.311 | 0.479 | 0.003 | ±**0.2794** (11 in) |
| L2 | -0.54 | 1.321 | 0.489 | 0.013 | ±0.1524 (6 in) |
| L3 | -0.75 | 1.531 | 0.699 | 0.223 | ±0.1524 |
| L4 | -0.78 | 1.561 | 0.729 | 0.253 | ±0.1524 |

End-effector point relative to the face plane (calc, + = past the plane):

| Level | Before placing | After placing |
|---|---|---|
| L1 | +0.172 | does not move |
| L2 | -0.049 | +0.227 |
| L3 | -0.085 | +0.113 |
| L4 | -0.115 | +0.083 |

The 6.0 in lateral offset is the code's number. Measure the sim reef's pipe spacing before relying on it.

## Scoring coral (`AutoCommands/AutoScoreCoralAtBranchCommand.java`, `commands/PlaceCoralCommand.java`)
Hold RT:
1. Lock the level from the panel. Lock the branch: the nearest one **on the panel's chosen side** (`util/PoseUtil.java:11-27`). LEDs solid blue.
2. **At the same time**: raise to SCORE_Lx and drive to the align pose. There is no "wait until close" before raising.
3. When both are done, place immediately, with no driver confirmation:
   - **L1**: outtake -10 V for 0.5 s. The arm does not move.
   - **L2, L3, L4**: move to SCORED_Lx, and 0.1 s later start -10 V. Ends when the arm is in tolerance (0.28 s for L3/L4, 0.19 s for L2, calc).
     Timeout 5.0 s teleop, 0.3 s auto.
4. Claw off. The superstructure stays in SCORED_Lx.

Release RT at any time: cancel, then reset.

### Reset (`commands/ResetSuperStructureCommand.java`)
1. LEDs breathing red.
2. Wait until the robot is **0.5 m from where it was when the button was released** (straight-line, any direction). This is not distance from the reef.
3. Go to IDLE, or IDLE_ALGAE for the reef algae button.
4. LEDs to IDLE.

Consequences: backing off while still holding RT does not count toward the 0.5 m. Releasing mid-approach leaves the arm raised until the robot moves another 0.5 m.
X skips the wait. Reset does not touch the claw motor.

## Algae
### Reef pickup (`commands/AutoIntakeAlgaeReefCommand.java`), LB with panel button 2 on
1. Pick the nearest face. L2 or L3 comes from the table above. LEDs cyan.
2. Together: superstructure to INTAKE_ALGAE_Lx, and loose align to the face centre at **0.95 m** from the tag plane (0.65 + 0.3).
3. Drive straight in, robot-relative, at **1.0 m/s** with the claw at +12 V, until algae is detected or **2.0 s** pass. There is no position target; the reef stops the robot.
   Bumper contact is 0.474 m of travel (calc).
4. Raise to AFTER_ALGAE_Lx (+0.1 m), 0.5 s limit.
5. Back out at **1.0 m/s for 1.0 s** (about 1 m).
6. On release: reset to IDLE_ALGAE, with the 0.5 m wait. It goes there **whether or not algae was caught**.

### Lollipop, LB with panel button 2 off (`RobotContainer.java:452-462`)
INTAKE_LOLLIPOP plus claw +12 V while held, driver steering freely. On release go straight to IDLE_ALGAE if algae is detected, otherwise IDLE, with no 0.5 m wait.
The claw stays at +12 V either way. The code calls this "floor", but it is the only non-reef pickup and uses the lollipop pose.

### Net (`commands/ScoreAlgaeNetCommand.java`), LT with panel button 1 on
1. Together: BEFORE_NET, and loose align to **x = 8.3 m (blue), 9.248 m (red)**, keeping the current Y.
   Heading is **180° on blue, 0° on red: the robot's back faces the barge**.
2. Arm to 108° (SCORE_ALGAE_NET), 0.7 s limit in case it hits the barge.
3. Eject at -12 V until release (30 s limit). **Automatic on arrival.**
4. On release: claw off, reset to IDLE after 0.5 m.

### Processor (`commands/AlgaeProcessorCommand.java`), LT with panel button 1 off
1. Arm lowers open-loop at **-4 V** until ≤ -55°, about 3 rad/s (calc from the feedforward constants) instead of 7. Then it holds SCORE_ALGAE_PROCESSOR.
2. Heading is held at **270° on blue, 90° on red** (rotation PD 5.0 / 0.3) while the driver translates. No position align.
3. **Nothing ejects the algae, and releasing LT does nothing** except return heading control. The release action is commented out (`RobotContainer.java:475-478`).
   Reset is not called, so the arm stays at the processor pose. The driver has to eject with another button (B or A, see Ambiguous).

## Driver controls (`RobotContainer.java:347-514`, Xbox on port 0)
| Input | Action |
|---|---|
| Left stick / right stick X | Field-relative drive / rotate |
| RT (>0.1) hold | Auto-score coral; release resets |
| RB tap | Start feeder, then automatic handoff |
| LB hold | Reef algae (panel 2 on) or lollipop (panel 2 off) |
| LT (>0.1) hold | Net (panel 1 on) or processor (panel 1 off) |
| A | Manual place at the panel's level, no align. Release resets |
| B hold | Force eject: moves to **SCORE_CORAL_L1** and runs -10 V at once. Release: claw off, reset to IDLE |
| X | Superstructure to IDLE now, no 0.5 m wait |
| Y | Force the handoff sequence |
| Start hold | Force feed at 8 V, no automatic handoff |
| Right stick click | Face the reef centre while driving. Cancel with right stick X > 0.75 |

Left stick click, Back and the dpad are unbound.

## Operator panel (`io/operatorPanel/OperatorPanel.java`, joystick port 1 plus NetworkTables table `ReefPanel`)
- `ReefTargetsLevel`: 1-4, default 1.
- `ReefTargets`: documented as branch 0-11, default 0. RT only uses it as a **side**: 0 = right, anything else = left (`FieldConstants.java:358`).

| Button (index) | Function |
|---|---|
| 1 (0) | On = net, off = processor |
| 2 (1) | On = reef algae, off = lollipop |
| 4 (3) | Manual mode: RT only raises the superstructure (no drive, no place; use A to place). LB sets the height only, no driving |
| 5 (4) | Superstructure coast mode and closed loop off, also works while disabled |
| 8 (7) | "Bogus call" LEDs |

Buttons 3, 6 and 7 are unused.

## LEDs (`subsystems/LEDS/LEDSubsystem.java`)
79 LEDs: 0-32 "Poseidon" (33), 33-78 "square" (46). Both show the same pattern except in auto. "Blink t" means t on, t off.

| State | Pattern | When |
|---|---|---|
| IDLE | White, half the strip lit, scrolling 25 %/s | Teleop start, after reset, feeder done |
| DISABLED | Rainbow scrolling 25 %/s | Disabled |
| INTAKE_RUNNING | Yellow blink 0.1 s | Feeder running, algae intake running |
| HOLDING_PIECE | Solid green | Handoff finished |
| SCORING_LINE_UP | Solid blue | RT align, net, processor |
| ALGAE_INTAKE_LINE_UP | Solid cyan | Reef algae approach |
| SCORED | Blue blink 0.05 s | Placing. Visible for only one loop, see below |
| RESETTING_SUPERSTRUCTURE | Red, breathing, 2 s period | After placing, and during reset |
| BOGUS_CALL | Red/blue alternating every 0.1 s | Panel button 8 |
| AUTO | Red-yellow-green blocks, shrinking over 15 s | Auto, Poseidon strip only |
| Square strip in auto | Solid red, green for 0.5 s | Green within 1.5 m of the station pose |

- `SCORED` is replaced by RESETTING on the next loop, because its condition is always true (`LEDSubsystem.java:100-102`). In practice placing looks breathing red.
- Never shown: PHOTON_DIED, CORAL_IN_FEEDER, INTAKE_RUNNING_SEES_PIECE (nothing sets them).
- The LEDs do not show the selected level.

## Coral station pose (auto only, `FieldConstants.java:412-427`)
Blue right (1.25, 1.0) m at 54.5°, blue left (1.25, 7.0) at -54.5°. Red right (16.30, 7.0) at -125.5°, red left (16.30, 1.0) at 125.5°.
The robot faces **away** from the station, so coral drops in over the **back**. Teleop has no station align.

## Autos (`RobotContainer.java:258-269`)
- Right 3 Piece: branches 9, 10, 11 at L4. Left 3 Piece: 4, 3, 2 at L4. Middle Barge: branch 6 at L4, then algae to net twice.
- Between corals the robot waits 0.5 m back from the branch pose, up to 3 s, for the handoff, and skips the branch if none happened.

## Dead code that could mislead
- `StateGraph` has many commented-out edges; use the table above. The comment over the BEFORE_NET block wrongly says INTAKE_LOLLIPOP.
- `STOWED`, `IDLE_CORAL` and `ArmGoals.STOW` are commented out. `ElevatorLevel.STOW` (0 m) is live.
- "Setpoints MUST be in radians when declared" (`SuperStructureConstants.java:91`) is wrong: the values are degrees.
- Unused: `ManualIntakeAlgaeReefCommand` (0.4 m standoff), `AfterAlgaeReefCommand`, `DriveToPoseCommand`, `OptimalPIDToReef`, `bestPIDPathToReef`,
  `FlashGreenCommand`, `MichaelCommand`, `grabPose` in the reef algae command, `Processor.centerFace`, `kFeederCurrentThreshold`, the claw beam break ID, `m_stateChooser`.
- The LED `coralHeld` / `algaeHeld` / `seesGamePiece` flags are never set.
- `pathplanner/settings.json` (0.9 m robot, 25 kg, 4.8 m/s, Vortex) does not match `DriveConstants`. Ignore it.
- `BuildConstants.java` names branch `ai-test`; it is a stale generated file.

## Ambiguous or unknown
- **How algae was scored in the processor.** No binding does it cleanly. B sends the arm via IDLE (-90°) to the L1 pose while ejecting at -10 V.
  A with the panel on L1 ejects at -10 V for 0.5 s without moving the arm. Ask the team.
- **What the panel sends for `ReefTargets`.** The accessor says 0-11, RT treats it as 0 / non-zero. The panel software is not in the repo.
- **A pressed from IDLE** (not already raised) starts outtaking after 0.1 s, before the arm arrives. It is only useful after RT in manual mode.
- **Net eject time limit** is chosen when the robot boots, so in auto it may be 30 s instead of the intended 0.5 s.
- Not in the code: frame size without bumpers, elevator stage count, claw roller size and speed, hopper geometry, beam position.
- Whether dashboard overrides changed any setpoint at events. `origin/provincials` has the same superstructure constants and graph as `main`.
