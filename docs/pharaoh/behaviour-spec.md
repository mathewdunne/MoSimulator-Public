# 5885 (2026 Rebuilt) — behaviour spec extracted from robot code

Source: `D:\Documents\GitHub\2026-RobotCode` @ `8716290`. Paths relative to `src/main/java/frc/robot/`.
WPILib frame: +X forward, +Y left, +Z up. Angles in code are radians unless noted.

**Key facts:** no climber. Intake "extended" is clamped to 7°. Turret has hard limits (no continuous wrap).

## Drivetrain (`subsystems/drive/DriveConstants.java`)
- Swerve, SDS MK4i L2, NEO drive + NEO steer on SparkMax (no FOC). NavX.
- Drive ratio 6.75:1, wheel dia 3.888 in (colson). Track/wheelbase 24.25 in.
- Max linear 4.1 m/s (turbo); teleop cap 3.0 m/s. Max omega ≈ 9.41 rad/s (539°/s). Accel slew 10 m/s².
- Shooting drive multiplier 0.20, passing 0.33 (of 4.1 m/s).
- Mass 130 lb. Frame 27.5 in square, 3 in bumpers → 33.5 in overall.
- Drive current 40 A, steer 20 A.

## Turret (`subsystems/turret/`)
- 1 TalonFX, 62.14:1. Mount robot→turret (-0.16, +0.16, 0.38) m (i.e. back-left), yaw about Z, 0 = robot front, CCW+.
- Range while launching −228°…+195°; while tracking −206.5°…+173.5°. Picks goal+2πk closest to last goal, then clamps (it "unwinds" the long way when needed).
- Profile 9.8 rad/s, 70 rad/s². At-goal 6° (8° passing).
- Always tracks the target (hub or pass point) in teleop, even when not shooting.

## Hood (`subsystems/shooter/hood/`)
- 462.5:1. Range 45°–80° (launch elevation above horizontal). Idle/stow 80°.
- Pivot in turret frame: 0.12 m forward of turret axis, 0.065 m above turret origin (height 0.445 m).

## Flywheel
- 2× NEO Vortex, 1:1. Never reverses. At-speed tol 30 RPM (60 passing). 0 when not shooting.

## Intake pivot (`subsystems/intake/extension/`)
- 2× NEO, 60:1. Angle convention: 90° = linkage perpendicular to chassis, larger = more stowed.
- Clamp 7°…117.17°. Stowed 116°, deployed 7°, agitate toggles 54.4° ↔ 34.4° every 0.5 s.
- Profile 5.3 rad/s, 80 rad/s². Over-the-bumper, front, width 0.6985 m, reach 12 in.
- Pivot at robot (0.32, 0, 0.18) m, pitch about Y (AdvantageScope logs rotation (0, −angle, 0)).

## Intake rollers: intake 8 V, agitate 6 V, outtake −4 V.

## Hopper
- Spindexer (20:1, yaw about vertical axis, bowl centre (0.12, −0.045, 0.15) m) and kicker (3:1).
- Feeding: spindexer 11 V, kicker 6 V. Outtake both −4 V. Capacity 22 fuel.

## Shooting (`subsystems/turret/LaunchCalculator.java`)
- Alliance-relative X ≤ hub X → SHOOTING at hub; else PASSING to (L/8, W/4) or (L/8, 3W/4) by which half you're in.
- Shooting table (distance from turret, m → hood °, RPM):
  1.142→80,1763 · 1.532→80,2019 · 1.835→78,2019 · 2.506→75,2063 · 3.299→70,2163 · 3.716→70,2313 ·
  4.100→68,2363 · 4.484→67,2363 · 4.906→65,2463 · 5.269→65,2513 · 5.706→65,2613 · 6.085→64,2638 · 6.317→62,2663
- TOF: 1.364→1.042 · 2.288→1.096 · 3.362→1.143 · 4.210→1.233 · 5.016→1.292 · 5.997→1.439 s
- Valid shooting range 1.142–6.317 m.
- Passing: hood° = 0.178(d−13.34)²+49 clamped 45–80; RPM = (0.903d²+10.68d+194)·0.9·9.549; TOF = 0.043856d+0.93.
- SWM: 20-iteration lookahead using TOF; 0.03 s phase delay.
- Fire gating: turret at goal AND flywheel reached setpoint (latched) AND hood at goal AND shot valid.
- Sim exit speed ≈ RPM × 0.0036 m/s, ~6 balls/s.
- After a shot: hood → 80°, flywheel → 0.
- Trench duck: shooting blocked if turret predicted under trench within 0.5 s.

## Controls (driver)
- RT: shoot (slow drive, aim, spin up, feed when ready). LT: intake. LB: stow intake. B: outtake (all −4 V).
- Intake state machine: INTAKING (7°, 8 V) → release → DEPLOYED (stays at 7°, rollers off).
  Shoot held → AGITATING (6 V, arm 54.4°↔34.4°), from DEPLOYED after a 2 s delay.
  Releasing shoot after agitating → STOWED (116°) automatically.

## LEDs (60 LEDs: 27 hopper long side, 32 on turret, 1 hopper short side)
- Disabled: rainbow. Idle: red/magenta "fireball". Intake: cyan blink 0.2 s. Aiming: red. Shooting: green.
  Shift change: yellow fast blink at T−5…T−0.

## AdvantageScope components (`.advantagescope/userAssets/Robot_2026/config.json`)
- model.glb chassis: rotations x+90, z−90.
- model_0 spindexer: zeroed x+90; pose trans (0.12,−0.045,0.15), yaw.
- model_1 intake: zeroed z−90, y+20; pose trans (0.32,0,0.18), pitch −angle.
- model_2 turret: zeroed x+180, z+69; pose trans (−0.16,0.16,0.38), yaw.
- model_3 hood: zeroed z+90, y−90, pos (−0.07,0,0.12); pose = turret pose ∘ (0.12,0,0.065) pitch −hoodAngle.
