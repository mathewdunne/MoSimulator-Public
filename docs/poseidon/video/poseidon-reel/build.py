"""Generates index.html and compositions/titles.html from the shot table.
Edit SHOTS / LABELS below and re-run:  python build.py
Times are on the music's beat grid: beat n = HIT + n * BEAT (rounded to 30 fps frames)."""
import json, os

FPS = 30
HIT = 4.348         # drop in the music excerpt (film seconds)
BEAT = 60 / 138.0   # 138 BPM
TOTAL = 27.2

def t(n):
    return round((HIT + n * BEAT) * FPS) / FPS

def f(x):
    return f"{x:.3f}".rstrip("0").rstrip(".")

# (start beat, end beat, footage file, seconds into the file)   start/end may be literal seconds via ("s", x)
SHOTS = [
    (("s", 0), -6, "V1_c0", 0.9),     # macro down the POSEIDON letters, rainbow LEDs
    (-6, -3, "V1_c2", 1.2),           # trident panel
    (-3, 0, "V2b_c1", 0.65),          # low push-in, elevator and arm shoot up
    (0, 5, "H3_c2", 0),               # DROP: backing up to the coral station + POSEIDON
    (5, 7, "H4_c0", 1.35),            # coral drops into the hopper
    (7, 11, "H3_c0", 0),             # handoff: coral rolls to the feeder, claw goes down, grabs it, comes up
    (11, 13, "L1_c1", 0.95),          # L1
    (13, 15, "L2_c1", 0.95),          # L2
    (15, 17, "L3_c1", 1.05),          # L3
    (17, 19, "L4b_c0", 0.95),         # L4 wide
    (19, 21, "L4b_c1", 1.4),          # L4 close, coral drops on the branch
    (21, 23, "AL_c1", 1.0),           # low algae off the reef, robot's view
    (23, 26, "AH_c0", 0.95),          # high algae off the reef
    (26, 31, "NT3_c0", 0.9),          # net: turn, raise, roll it in
    (31, 33, "NT3_c1", 1.9),          # net from above
    (33, 34, "DR5_c0", 1.2),          # chase at full speed
    (34, 35, "VS_c0", 0.9),           # blue
    (35, 36, "VS_c0", 1.6),           # red
    (36, 38, "V2_c2", 1.4),           # rear orbit, elevator going up
    (38, 41, "VL_c2", 1.0),           # disabled rainbow LEDs, dark room, trident
    (41, 44, "VL_c0", 1.6),           # disabled rainbow LEDs, dark room, orbit
    (44, ("s", TOTAL), "VE2_c1", 0),  # end card plate (played in reverse), robot on the right
]
PUNCH = {}                           # shot index -> (beat, transform-origin, scale)
END_BEAT = 44                        # end card starts here
WHOOSH_BEAT = 33
VOL = 0.78                           # overall audio gain (mix measured -12.1 LUFS at 1.0; target -14)

# Feature labels were removed in the second cut; add (start beat, end beat, text, accent indexes) to bring one back.
LABELS = []

def tt(x):
    return x[1] if isinstance(x, tuple) else t(x)

vids, sets = [], []
for i, (a, b, src, ms) in enumerate(SHOTS):
    s, e = tt(a), tt(b)
    vid = (f'<video id="v{i+1}" class="clip" src="assets/footage/{src}.mp4" data-start="{f(s)}" '
           f'data-duration="{f(e - s)}" data-media-start="{f(ms)}" data-track-index="1" muted playsinline '
           f'style="position:absolute;left:0;top:0;width:1920px;height:1080px;object-fit:cover;z-index:1"></video>')
    if i in PUNCH:
        beat, origin, sc = PUNCH[i]
        vid = (f'<div id="w{i+1}" style="position:absolute;inset:0;overflow:hidden;z-index:1;transform-origin:{origin}">'
               f'{vid}</div>')
        sets.append(f'tl.set("#w{i+1}", {{ scale: 1 }}, 0);')
        sets.append(f'tl.set("#w{i+1}", {{ scale: {sc} }}, {f(t(beat))});')
    vids.append("      " + vid)

index = f"""<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=1920, height=1080" />
    <script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script>
    <style>
      * {{ margin: 0; padding: 0; box-sizing: border-box; }}
      html, body {{ margin: 0; width: 1920px; height: 1080px; overflow: hidden; background: #000; }}
      #root {{ position: relative; width: 100%; height: 100%; }}
    </style>
  </head>
  <body>
    <div id="root" data-composition-id="main" data-start="0" data-duration="{f(TOTAL)}" data-width="1920" data-height="1080">
{chr(10).join(vids)}
      <div id="titles" data-composition-id="titles" data-composition-src="compositions/titles.html" data-start="0"
        data-duration="{f(TOTAL)}" data-track-index="2" data-track-kind="graphics" data-width="1920" data-height="1080"
        style="z-index:5"></div>
      <audio id="music" class="clip" src="assets/audio/breakbeat-brunoxe.m4a" data-start="0" data-duration="{f(TOTAL)}"
        data-track-index="3" data-volume="{VOL}" data-fade-out="1.6"></audio>
      <audio id="sfx-impact" class="clip" src="assets/sfx/impact.mp3" data-start="{f(HIT - 1.986)}" data-duration="2.6"
        data-track-index="4" data-volume="{round(0.8 * VOL, 3)}"></audio>
      <audio id="sfx-whoosh" class="clip" src="assets/sfx/whoosh.mp3" data-start="{f(t(WHOOSH_BEAT) - 0.03)}" data-duration="0.6"
        data-track-index="4" data-volume="{round(0.9 * VOL, 3)}"></audio>
    </div>
    <script>
      const tl = gsap.timeline({{ paused: true }});
      {(chr(10) + '      ').join(sets)}
      window.__timelines["main"] = tl;
    </script>
  </body>
</html>
"""

# ---------- titles ----------
lab_html, lab_js = [], []
for k, (a, b, text, acc, *pos) in enumerate(LABELS):
    s, e = t(a), t(b)
    words = text.split(" ")
    spans = " ".join(f'<span class="w{" acc" if j in acc else ""}">{w}</span>' for j, w in enumerate(words))
    lab_html.append(f'    <div id="lab{k+1}" class="clip label{" top" if pos else ""}" data-start="{f(s)}" data-duration="{f(e - s)}">{spans}</div>')
    lab_js.append(f'    tl.fromTo("#lab{k+1} .w", {{ opacity: 0, filter: "blur(8px)" }}, '
                  f'{{ opacity: 1, filter: "blur(0px)", duration: 0.13, stagger: 0.067, ease: "power3.out" }}, {f(s + 0.03)});')

ps, pe = t(0), t(5)
es = t(END_BEAT)
titles = f"""<template>
  <style>
    #root {{ position: absolute; inset: 0; }}
    .label {{ position: absolute; left: 112px; bottom: 104px; font-family: "League Gothic"; font-size: 88px;
      line-height: 1; letter-spacing: 0.02em; color: #fff; text-shadow: 0 2px 14px rgba(0,0,0,.55); white-space: nowrap; }}
    .label .w {{ display: inline-block; }}
    .label.top {{ bottom: auto; top: 96px; }}
    .acc {{ color: #29A8E0; }}
    .red {{ color: #E31E24; }}
    .quiet {{ position: absolute; left: 116px; bottom: 112px; font-family: "Oswald"; font-weight: 500; font-size: 34px;
      letter-spacing: 0.12em; color: #fff; text-shadow: 0 2px 12px rgba(0,0,0,.6); white-space: nowrap; }}
    .quiet .w {{ display: inline-block; }}
    .quiet.q2 {{ bottom: 64px; color: rgba(255,255,255,.8); }}
    #t-poseidon {{ position: absolute; left: 96px; top: 330px; font-family: "League Gothic"; font-size: 430px; line-height: .86;
      letter-spacing: 0.01em; color: #fff; text-shadow: 0 6px 30px rgba(0,0,0,.45); white-space: nowrap; }}
    #t-poseidon-sub {{ position: absolute; left: 112px; top: 268px; font-family: "Oswald"; font-weight: 500; font-size: 38px;
      letter-spacing: 0.14em; color: #fff; text-shadow: 0 2px 12px rgba(0,0,0,.6); white-space: nowrap; }}
    #end-scrim {{ position: absolute; inset: 0; background: linear-gradient(90deg, rgba(0,0,0,.85) 0%, rgba(0,0,0,.6) 40%, rgba(0,0,0,0) 70%); }}
    #end-logo {{ position: absolute; left: 104px; top: 80px; width: 270px; height: 270px; }}
    #end-name {{ position: absolute; left: 112px; top: 360px; font-family: "League Gothic"; font-size: 220px; line-height: .9;
      letter-spacing: 0.01em; color: #fff; white-space: nowrap; }}
    #end-line1 {{ position: absolute; left: 116px; top: 572px; font-family: "Oswald"; font-weight: 500; font-size: 40px;
      letter-spacing: 0.12em; color: #fff; white-space: nowrap; }}
    #end-line2 {{ position: absolute; left: 116px; top: 630px; font-family: "Oswald"; font-weight: 400; font-size: 34px;
      letter-spacing: 0.06em; color: rgba(255,255,255,.82); white-space: nowrap; }}
    #end-line1 .w, #end-line2 .w {{ display: inline-block; }}
  </style>
  <div id="root" data-composition-id="titles" data-width="1920" data-height="1080">
    <div id="q1" class="clip quiet" data-start="0.3" data-duration="{f(t(0) - 0.3)}"><span class="w">FRC</span> <span class="w">TEAM</span> <span class="w red">5885</span> <span class="w">·</span> <span class="w">WIREDCATS</span></div>
    <div id="q2" class="clip quiet q2" data-start="{f(t(-6) + 0.1)}" data-duration="{f(t(0) - t(-6) - 0.1)}"><span class="w">2025</span> <span class="w">REEFSCAPE</span> <span class="w">·</span> <span class="w">MOSIM</span> <span class="w">MOD</span></div>
    <div id="t-poseidon" class="clip" data-start="{f(ps)}" data-duration="{f(pe - ps)}" data-layout-allow-overflow>POSEIDON</div>
    <div id="t-poseidon-sub" class="clip" data-start="{f(ps)}" data-duration="{f(pe - ps)}"><span class="red">5885</span> WIREDCATS</div>
{chr(10).join(lab_html)}
    <div id="end-scrim" class="clip" data-start="{f(es)}" data-duration="{f(TOTAL - es)}" data-layout-ignore></div>
    <img id="end-logo" class="clip" src="assets/img/WiredcatsLogo.png" data-start="{f(es)}" data-duration="{f(TOTAL - es)}" alt="Wiredcats 5885 logo" />
    <div id="end-name" class="clip" data-start="{f(es + 0.067)}" data-duration="{f(TOTAL - es - 0.067)}">POSEIDON</div>
    <div id="end-line1" class="clip" data-start="{f(es + 0.3)}" data-duration="{f(TOTAL - es - 0.3)}"><span class="w">FRC</span> <span class="w red">5885</span> <span class="w">WIREDCATS</span> <span class="w">·</span> <span class="w">2025</span> <span class="w">REEFSCAPE</span></div>
    <div id="end-line2" class="clip" data-start="{f(es + 0.6)}" data-duration="{f(TOTAL - es - 0.6)}"><span class="w">Wiredcats5885</span> <span class="w">mod</span> <span class="w">for</span> <span class="w">MoSim</span></div>
  </div>
  <script>
    const tl = gsap.timeline({{ paused: true }});
    tl.fromTo("#q1 .w", {{ opacity: 0, filter: "blur(8px)" }}, {{ opacity: 1, filter: "blur(0px)", duration: 0.13, stagger: 0.067, ease: "power3.out" }}, 0.33);
    tl.fromTo("#q2 .w", {{ opacity: 0, filter: "blur(8px)" }}, {{ opacity: 1, filter: "blur(0px)", duration: 0.13, stagger: 0.067, ease: "power3.out" }}, {f(t(-6) + 0.13)});
    {chr(10).join(lab_js)}
    tl.fromTo("#end-name", {{ opacity: 0, filter: "blur(10px)" }}, {{ opacity: 1, filter: "blur(0px)", duration: 0.18, ease: "power4.out" }}, {f(es + 0.067)});
    tl.fromTo("#end-line1 .w", {{ opacity: 0, filter: "blur(8px)" }}, {{ opacity: 1, filter: "blur(0px)", duration: 0.13, stagger: 0.067, ease: "power3.out" }}, {f(es + 0.3)});
    tl.fromTo("#end-line2 .w", {{ opacity: 0, filter: "blur(8px)" }}, {{ opacity: 1, filter: "blur(0px)", duration: 0.13, stagger: 0.067, ease: "power3.out" }}, {f(es + 0.6)});
    window.__timelines["titles"] = tl;
  </script>
</template>
"""

here = os.path.dirname(os.path.abspath(__file__))
os.makedirs(os.path.join(here, "compositions"), exist_ok=True)
open(os.path.join(here, "index.html"), "w", encoding="utf-8").write(index)
open(os.path.join(here, "compositions", "titles.html"), "w", encoding="utf-8").write(titles)
print("shots:", [(f(tt(a)), f(tt(b)), s) for a, b, s, _ in SHOTS])
