# Poseidon model

Made 2026-12-22 from the AdvantageScope GLBs in `2025-Poseidon/.advantagescope/userAssets/Robot_Poseidon`.

- Blender source: `ModSource/5885-poseidon/Poseidon_2025.blend` (robot frame: +X forward, +Y left, +Z up, metres)
- Game model: `Assets/Prefabs/Games/Reefscape/Robots/Mods/Team5885Reefscape/Poseidon/Model/Poseidon.fbx`
- The export script's default output is `ModSource/5885-poseidon/Poseidon.fbx`. Copy it over the game model (keep the `.meta`), then check material slots and rebuild the menu and spawn prefabs.
- Renders: `docs/5885-poseidon/renders/` (`led_*` are lit with a test rainbow)

**All coordinates below are the Unity robot frame**: x right, y up, z forward, metres, origin on the floor at robot centre.
From Blender (X, Y, Z): Unity = (-Y, Z, X). `_L` is the robot's left, so Unity -x.
Names, pivots and material slots were checked in Unity after import.

## Source assembly
- `model.glb` = chassis, fixed elevator tubes, feeder, hopper and bumpers.
- `model_0.glb` = component 0, the moving elevator stage. `model_1.glb` = component 1, the arm and claw.
- `config.json`'s zeroed poses and the `SuperStructure.java` component poses assemble correctly as they are.
- **The elevator has one moving stage.** The inner frame carries the arm axle, so there is no intermediate stage to animate.
  Travel ratio 1:1, 0 to 0.78 m.
- The CAD axle is at (0, 1.0373, 0.238). The robot code's logged arm root is (0, 1.039, 0.2413). The model uses the CAD axle, 2-3 mm off the code.

## Objects
Total before the battery: **95,295 triangles** (Pharaoh's blend is about 72k plus its RSL). The source GLBs were 3.64 M.

| Object | Parent | Pivot (world, rest) | Motion | Tris |
|---|---|---|---|---|
| `Chassis` | - | (0, 0, 0) | static: frame, modules, outer tubes, chain, feeder plates, hopper | 47,497 |
| `Bumpers` | - | (0, 0, 0) | static, one material slot for alliance colour | 1,300 |
| `BumperNumbers` | - | (0, 0, 0) | static, stays white | 3,004 |
| `Wheel_FL` / `FR` / `BL` / `BR` | - | (∓0.308, 0.0498, ±0.308) | steer about Y, roll about X, rest pointing forward | 1,020 each |
| `Carriage` | - | (0, 1.0373, 0.238) | slides +Y by the elevator height | 13,676 |
| `Arm` | `Carriage` | (0, 1.0373, 0.238), local (0, 0, 0) | hinge about local X, see below | 12,587 |
| `ClawRoller_L` / `_R` | `Arm` | (∓0.0762, 0.4785, 0.238), local (∓0.0762, -0.5588, 0) | spin about local Z | 1,793 / 1,712 |
| `Feeder` | - | (0, 0.3416, 0) | empty. **Rotated X = -15°** (nose up) | 0 |
| `FeederRoller_Rear_L` / `_R` | `Feeder` | local (∓0.108, 0.049, -0.1841) | spin about local Y (star wheels) | 1,179 / 1,180 |
| `FeederRoller_Mid_L` / `_R` | `Feeder` | local (∓0.108, 0.049, -0.0315) | spin about local Y (star wheels) | 1,439 / 1,438 |
| `FeederRoller_Front_L` / `_R` | `Feeder` | local (∓0.1026, 0.0426, 0.1211) | spin about local Y (4 in compliant wheels) | 1,440 each |

Every object except `Feeder` has identity local rotation at rest. `Feeder` holds the 15° tilt so the rollers under it can stay at identity
and spin about their own Y.

Signs (derived from Unity's axis convention, check once in the editor):
- **Arm**: `localRotation X = -(codeAngle + 90)`. Code -90 = 0, 0 = -90, 50 = -140, 108 = -198, limit 120 = -210.
- **Elevator**: `Carriage.localPosition.y = 1.0373 + codeMetres`.
- **Claw intake** (pulls the piece toward the axle): `ClawRoller_L` +Z, `ClawRoller_R` -Z. Eject is the reverse.
- **Feeder forward**: `_L` rollers -Y, `_R` rollers +Y.

## LEDs
The real robot has four LED sections: the trident, the back X and the two POSEIDON panels. The glow on the uprights in photos is spill light.
All four objects are static, have their origin at (0, 0, 0), and use one emissive material slot, `LED`.

| Object | What it is | UV |
|---|---|---|
| `LED_Trident` | diffuser behind the front panel's cut-outs | U once round the perimeter, clockwise seen from the front, 0 at the bottom corner on the robot's right. V inward from the edge |
| `LED_Back` | diffuser behind the rear X window | U once round the perimeter, clockwise seen from behind, 0 at the bottom corner on the robot's left. V inward from the edge |
| `LED_Letters_L` / `_R` | diffuser behind POSEIDON on the robot's left / right side plate | U from P to N on each |

The real strips run round the edge of the trident and back X, so only the border lights up and the glow fades toward the middle. A pattern along U spins like a loading circle. V is the distance in from the edge of the
visible window (1 = 0.1 m), and `PoseidonLEDs.GlowFade` sets how far the glow reaches. Their texture must wrap in U (`Repeat`) and clamp in V. Wiring: hue = `U * k + time` gives a scrolling rainbow. The `led_*` renders predate the perimeter UVs.
The LEDs do not show the scoring level.
The diffusers are white on the real robot. `LEDPoseidon.mat` uses grey (`_BaseColor` 0.5) because at 0.8 the white idle chase, the trident and the letters
blend into the aluminium. `PoseidonLEDs` darkens the grey under lit LEDs so the colours don't wash out.

## Cable chain
The chain hangs beside the robot's right upright. The front run is fixed at the top of the upright, the rear run hangs from the carriage,
and the bend between them travels at half speed. The front run shortens by nesting three pieces inside each other. Only positions change.
With `h` = elevator height in metres (0 to 0.78):

| Object | Parent | Rest position | Motion |
|---|---|---|---|
| `CableChain_Moving` | `Carriage` | local (0, 0, 0) | none of its own, rides the carriage |
| `CableChain_Bend` | - | (0.2325, 0.4545, 0.1905) | y = 0.4545 + 0.5h |
| `CableChain_Low_1` | - | (0.2325, 0.5845, 0.231) | y = 0.5845 + max(0, 0.5h - 0.13) |
| `CableChain_Low_2` | - | (0.2325, 0.7145, 0.231) | y = 0.7145 + max(0, 0.5h - 0.26) |
| `CableChain_Fixed` | - | (0, 0, 0) | static |

The bottom of the bend goes from y 0.405 to 0.795. Checked every 0.02 m from 0 to 0.78: no gaps, and nothing hangs below the bend.

## RSL
`RSL` is static at (-0.248, 0.0991, 0.188), on the belly pan at the robot's left, between the front swerve module and the battery. Slots: `RSLLens`, `RSLBase`.
It is not in the CAD. The place is estimated from two photos, then moved forward so the battery does not hide it.

## Battery
`Battery` is Pharaoh's battery, cut from the `Drive` mesh in `ModSource/5885/5885_2026.blend` (642 faces, slot `MotorBlack`). It is static, stands in the tray
on the robot's left, and is centred at (-0.310, 0.038) in x and z, y 0.019 to 0.186. It touches no other part and has no collider.
The menu and spawn prefabs hold unpacked copies of the model, so new objects and moved pivots must be added to them by hand.

## Drive and frame
- Wheel radius 0.0498 in the model. The robot code uses 0.0494 (1.944 in). Module centres ±0.308 (24.25 in track and wheelbase).
- Frame 0.749 × 0.749 (±0.375). Belly pan top y 0.099.
- Bumpers: outer 0.953 × 0.953 (±0.476), y 0.029 to 0.146, inner opening ±0.381.
- Height at rest: 1.12 (top of the arm gear). The chain rocker top is 1.069.
- Stock drivetrains have no wheel visuals and Pharaoh bakes its wheels into `Drive`. These four are separate, so they can be steered or left static.

## Hopper and feeder
Panels are 3 mm sheets. Corner points for colliders:

| Panel | Corners (x, y, z) |
|---|---|
| Side (left, mirror x for right) | (-0.366, 0.608, -0.369), (-0.298, 0.635, -0.008), (-0.078, 0.423, 0.049), (-0.078, 0.331, -0.294) |
| Back (robot rear) | (±0.364, 0.611, -0.372), (±0.07, 0.270, -0.280), with the lower part vertical at x ±0.07 up to y 0.325 |
| Backboard (front) | spans x ±0.280, y 0.472 to 0.654, z -0.013 to 0.066, normal (0, 0.43, -0.90) toward the rear |

- **Opening**: about 0.73 wide at the rear rim and 0.60 at the front, z -0.372 to about 0. Rim y 0.61 (rear) to 0.635 (front).
- **Throat**: side panels end at x ±0.078, just above the feeder guide plates.
- Two printed fins on the back panel at x ±0.163 to ±0.237, y 0.449 to 0.490 (they turn a coral lengthways).

In `Feeder` local space (x right, y up from the plate, z along the feed direction):
- Plate top is y = 0, from z -0.290 to 0.222. Width ±0.157 at the rear, narrowing to the V guides at the front.
- Guide plates sit at y 0.057 to 0.062, inner edges x ±0.076 (±0.059 at the closest point).
- Star wheels reach in to x ±0.045. The 4 in wheels reach in to x ±0.052, so they squeeze a coral (radius 0.057) by 5 mm a side.
- V guides hold the coral axis at y 0.057 to 0.060 from z 0.087 onward.
- The backboard's bottom edge is at y 0.117, exactly the top of a coral lying in the V. Give that collider a few mm of clearance.

**Coral positions**
- Just dropped, lying lengthways against the back panel: local (0, 0.057, -0.136), world about (0, 0.365, -0.146).
- **Ready for handoff: world centre (0, 0.460, 0.238), length along the feed axis, nose up 15°** (Euler X -15).
  The CAD has no hard stop here. `coral_end_stop` is a second V cradle at about 20°. The position is inferred: it is under the claw,
  and the coral's tail leaves the front 4 in wheels at about this point. Accuracy is roughly ±10 mm in z and ±5 mm in y.

## Claw
In `Arm` local space (at rest, -y points along the arm to the claw):
- Four 41 mm flex wheels on two shafts at (±0.0762, -0.5588, 0), at z ±0.0385. Gap between left and right wheels 0.111.
- **Coral centre (0, -0.546, 0), long axis along local Z** (perpendicular to the arm).
  It is seated against the claw arc (apex at -0.489, radius 0.055, 2 mm tighter than the coral). `GamePieceVisualizer` uses -0.53.
- **Algae centre (0, -0.770, 0)**, ball just touching all four wheels. Use about -0.76 for a squeezed look. The code's visualizer uses -0.68, which would overlap the claw.
- At elevator 0 and arm -90 the claw's coral seat is at y 0.491, 31 mm above the coral in the feeder, so the rollers lift it that far and level it.

Held piece centre at each robot-code setpoint:

| State | Elevator, arm | Piece | y | z |
|---|---|---|---|---|
| IDLE | 0.10, -90 | coral | 0.591 | 0.238 |
| L1 | 0.10, -45 | coral | 0.751 | 0.624 |
| L2 | 0.28, -70 | coral | 0.804 | 0.425 |
| L3 | 0, 50 | coral | 1.456 | 0.589 |
| L4 | 0.65, 50 | coral | 2.106 | 0.589 |
| Reef algae low | 0, -10 | algae | 0.904 | 0.996 |
| Reef algae high | 0.30, 0 | algae | 1.337 | 1.008 |
| Net | 0.78, 108 | algae | 2.550 | 0.000 |

### Interference (mesh overlap test)
- LEDs, RSL and cable chain: the arm, claw and held pieces clear them at every setpoint. The empty arm also clears them from -90 to 120 in 5° steps
  at elevator 0, 0.1, 0.3, 0.65 and 0.78. The carriage clears them over the full travel. Held pieces were not swept against them.
- Arm and claw against chassis and bumpers: clear at every setpoint, and for arm -90 to 120 in 3° steps at elevator 0, 0.1 and 0.3.
- **Held coral with the arm at -90 hits the top cross brace from elevator 0.16 to 0.38.** At -80 or higher it is clear at every height.
  Swing the arm out before or while passing 0.16 on the way to L2 and back.
- Held coral at elevator 0 also touches the front cradle at about -66°. At 0.1 the whole arm sweep is clear, which fits the code's `BEFORE_L3` state.
- Held algae hits the chassis or bumper below about -63° at elevator 0 and 0.1. The code's lowest algae angle is -55°.

## Materials
Same names and values as Pharaoh where they exist:
`Aluminum`, `AluminumDark`, `Steel`, `PrintedPlastic`, `MotorBlack`, `WheelTread`, `RollerBlue`, `Polycarb`, `BumperFabric`, `BumperNumbers`.
New: `PanelDark` (belly pan), `CompliantBlue` (star wheels), `PrintedTan` (hopper fins), `PrintedBlue` (hopper brackets), `HoleDark` (hole dots).
- From the photos: `LED`, `AluminumBrushed` (claw plates, front panel), `CompliantGreen` (front feeder wheels), `PrintedBlack` (hopper brackets, replaces `PrintedBlue`),
  `CableChain`, `CableChainLine`, `CableRed`, `RSLLens`, `RSLBase`.
- Slot order. `Chassis`: AluminumDark, Steel, Aluminum, MotorBlack, PrintedPlastic, **Polycarb (5)**, PrintedTan, PanelDark, PrintedBlack (8), HoleDark, AluminumBrushed (10).
  `Arm`: MotorBlack, AluminumDark, AluminumBrushed (2), Aluminum, Steel.
  `FeederRoller_Front_L/R`: AluminumDark, Steel, PrintedPlastic, CompliantGreen (3).
- `PolycarbTintPoseidon.mat` is Pharaoh's tint with the colour 30% darker, (0.406, 0.42, 0.434) alpha 0.64. With Pharaoh's exact values the sloped hopper panels
  catch the overhead lights and look whiter than Pharaoh's upright walls (`renders/polycarb_vs_pharaoh.png`).
- `Polycarb` is the near-white alpha 0.35 that looked milky for Pharaoh. Put the tinted material on `Chassis` slot 5 only.
  **`Arm` slot 2 is bare aluminium in the photos, so it must not be tinted.**
- Sponsor stickers are left off on purpose. The claw wheels are black as in the reference photo, though a later photo shows blue ones.
- The bumper digits lean about 10 degrees, as they do in the photos.

## How it was simplified
- Removed: fasteners, small bearings and spacers, gearbox internals.
- Every round hole under 9 mm was filled, then flat areas were merged and heavy parts decimated to a per-part target.
- Rebuilt from primitives: swerve wheels (turned from the CAD's 45° X-lock to straight ahead), NEO motors, drive rails and outer elevator tubes
  (tube holes are flat dark dots).
- Front, side and top silhouettes match the full CAD at 0.981, 0.984 and 0.989 IoU, measured before a final change that only touched normals.
- Not separable or not animated: the chain is a plain loop, there are no belts in the CAD, and the claw's four idler gears are part of `Arm`.

## Export
```
blender -b --factory-startup -P ModSource/5885-poseidon/export_fbx.py -- <output path>
```
Without a path it writes `ModSource/5885-poseidon/Poseidon.fbx`.

It rotates everything -90° about Blender Z on the loaded copy, then exports with `FBX_SCALE_ALL`, `bake_space_transform=True`, forward -Z, up Y.
This is the `Drive5885.fbx` recipe. The script also patches a Blender exporter bug for that run: with `bake_space_transform` on,
objects three levels deep (`Carriage/Arm/ClawRoller`) get a stray 90° rotation. **Don't export from the File menu**, or the claw rollers will be wrong.
