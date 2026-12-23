# FRC 5885 Wiredcats MoSim mods
Drive the Wiredcats' robots in [MoSim](https://mosimulator.com/), the FRC robot simulator. Both models come from the real robots, and
the controls and automation are based on their competition code.

| [Pharaoh](#pharaoh-2026-rebuilt) | [Poseidon](#poseidon-2025-reefscape) |
|---|---|
| [<img src="docs/pharaoh/renders/thumbnail.png" alt="Pharaoh, 2026 Rebuilt">](#pharaoh-2026-rebuilt) | [<img src="docs/poseidon/renders/thumbnail.jpg" alt="Poseidon, 2025 Reefscape">](#poseidon-2025-reefscape) |
| 2026 Rebuilt | 2025 Reefscape |
| Turret that shoots on the move | One-button coral scoring on the closest branch |
| **[Get it on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3860723535)** | Not yet public on the Steam Workshop |

To play, subscribe to a robot on the Workshop, then start MoSim and pick it in that robot's game.

## Pharaoh (2026 Rebuilt)
https://github.com/user-attachments/assets/19da52d0-50bb-43cd-98a2-98c6321c89dd

[Watch on YouTube](https://www.youtube.com/watch?v=IbjINBiA9js)

- Aims the turret and hood by itself and shoots while driving. Past the hub it passes instead.
- Four-bar intake that reaches over the bumper, with a cloth curtain that holds the fuel in.

<p>
  <img src="docs/pharaoh/renders/workshop_front_intake_blue.jpg" width="49%" alt="Pharaoh with its intake down">
  <img src="docs/pharaoh/renders/workshop_shooting_red.jpg" width="49%" alt="Pharaoh shooting into the red hub">
</p>

### Pharaoh controls
| Action | Controller | Keyboard |
|---|---|---|
| Shoot / pass (hold) | RT | K |
| Intake (hold) | LT | Shift |
| Stow intake | LB | Q |
| Outtake (hold) | B | O |
| Sprint (drive assist off) | RB | E |

## Poseidon (2025 Reefscape)

https://github.com/user-attachments/assets/4efcec22-b96d-417c-9905-4d261416c58c

- Hold one button to line up on the closest branch, raise and score on L1 to L4.
- Lines up by itself to take algae off the reef and score it in the net.
- The coral station drops a coral once the robot's back faces it.

<p>
  <img src="docs/poseidon/renders/workshop_L4_blue.jpg" width="49%" alt="Poseidon scoring coral on L4">
  <img src="docs/poseidon/renders/workshop_net_red.jpg" width="49%" alt="Poseidon putting algae in the net">
</p>

### Poseidon controls
| Action | Controller | Keyboard |
|---|---|---|
| Pick L1 / L2 / L3 / L4 | D-pad down / left / right / up | Z / ' / V / ; |
| Score coral on the closest branch (hold) | RT | K |
| Load coral at the station (tap) | RB | E |
| Take reef algae (hold) | LB | Q |
| Score algae in the net (hold) | LT | Shift |
| Place now / eject / cancel / hand off | A / B / X / Y | U / I / O / P |

Algae left on the reef can block L2 and L3, so take it off first. L4 always works.

## Working on the mods
| | Pharaoh | Poseidon |
|---|---|---|
| Mod | [`Wiredcats5885Pharaoh`](Assets/Prefabs/Games/Rebuilt/Robots/Mods/Wiredcats5885Pharaoh) | [`Wiredcats5885Poseidon`](Assets/Prefabs/Games/Reefscape/Robots/Mods/Wiredcats5885Poseidon) |
| Notes | [`docs/pharaoh`](docs/pharaoh/NOTES.md) | [`docs/poseidon`](docs/poseidon/NOTES.md) |

All docs are listed in [`docs/README.md`](docs/README.md). Building and releasing is in [`docs/RELEASING.md`](docs/RELEASING.md).

## Credits
- Pharaoh video music: "Machine Paradigm" by DEgITx, [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/), shortened.
- Poseidon video music: ["Qvimera ft BXe - BreakBeat"](https://www.jamendo.com/track/19869) by BrunoXe, [CC BY 2.5](https://creativecommons.org/licenses/by/2.5/), shortened.

---

# MoSimulator Public Repository
Welcome to the official repository for the public release of the MoSimulator source code. This source code will allow you to get started on building your first robot mod. For more information, please visit the [MoSim Website](https://mosimulator.com/).

## Modding Documentation
All of the modding documentation is located on the website here: [Modding Documentation](https://docs.mosimulator.com/).

<br>
Note: MoSimulator's source code is protected by a custom proprietary license. By downloading or interacting with this repository, you agree to the terms outlined in the LICENSE file.
