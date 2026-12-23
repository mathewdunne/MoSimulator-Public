# Review — pharaoh-reel

`check`: passes. Two notes are kept on purpose:
- `timeline_track_too_dense` on index.html: 22 cuts on one lane is what a fast montage looks like.
- `text_over_face`: a false positive on the "PHARAOH" slam, because there are no faces in the footage.

## Frames looked at
1.0, 2.6, 3.5, 4.3, 5.5, 8.6, 10.0, 10.9, 12.0, 13.2, 14.4, 15.2, 18.5, 20.0, 20.5, 21.2, 22.8, 25.0/25.5, 26.25

## Fixed after the first look
- The end-card lines sat on the bumper's "5885" lettering. The lockup moved up about 120 px and the scrim got darker.
- "INTAKE + SHOOT ON THE MOVE" covered the robot, which is in the bottom-left of the TA shots. The label moved to the top-left.
- The closing lines were under the 2 s read floor. The film went from 26.0 to 26.5 s, and the end-card lines now stagger 0.07 / 0.3 / 0.6 s after the cut.

## Known compromises
- "LIVE STATUS LEDS" (21.7–23.7 s) plays over the dark beauty orbit, where the LEDs are only a soft glow.
- 15.2 s (punch-in): the top-left label crosses the hub's thin frame lines. It still reads.

## Second cut (v2): changes from your feedback
- All feature labels are gone. The intro line now holds through the whole intro. PHARAOH and "5885 WIREDCATS" cut in together and stay up 2 s. The end card starts 1 s earlier and runs about 3.8 s.
- Cut the roller macro (T3_c2). It was a second intake shot and came from the beached take.
- Reshot the agitation shot on bare floor (`TR_c0`): the robot sits flat (tilt 0°) and the intake bounces up and down.
- New LED shots (`TL_c2`, `TL_c0`): robot disabled (rainbow LEDs), high cameras angled down, the room darkened with a temporary exposure drop, and vanity bumpers.
- Audio gain 0.78 brings the render to -13.8 LUFS integrated, with true peak at -1.2 dBFS.
