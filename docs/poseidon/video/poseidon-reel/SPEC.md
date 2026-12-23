# Poseidon reel

27.2 s, 1920x1080, 30 fps. Same structure and titles as `docs/pharaoh/video/pharaoh-reel`, with its own song.

- `build.py` holds the shot table (beats, clip, start time) and writes `index.html` and `compositions/titles.html`.
  Edit it, run `python build.py`, then `npm run check` and `npm run render`.
- Order: LED letters, trident, elevator up | title over backing into the coral station | hopper drop, claw handoff, L1, L2, L3, L4 |
  low algae, high algae, net | driving, blue/red bumpers, orbit, dark-room LEDs | end card.
- Footage was captured in play mode in `Reefscape.unity` with temporary cameras. It is git-ignored, like the renders and audio.
- Film moving shots at a whole number of physics steps per frame (`Time.captureDeltaTime = 7 * Time.fixedDeltaTime`).
  `captureFramerate = 30` alternates 7 and 8 steps, which stutters when the robot drives.
- `H3_c2` and `H3_c0` have a slow push-in baked into the clip. `VE2_c1` (end card) plays in reverse.
- Music: "Qvimera ft BXe - BreakBeat" by BrunoXe, CC BY 2.5, https://www.jamendo.com/track/19869.
  Credit it wherever the video is posted. Excerpt 0:23.49-0:50.69, 138 BPM, drop at film 4.34 s.
  The kick and snare sit about 0.12 s after the loudest hi-hats, so line cuts up with the drums, not the hats.
