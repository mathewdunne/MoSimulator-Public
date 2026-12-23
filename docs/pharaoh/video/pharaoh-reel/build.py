"""Generates index.html and compositions/titles.html from the shot table.
Edit SHOTS / LABELS below and re-run:  python build.py
Times are on the music's beat grid: beat n = HIT + n * BEAT (rounded to 30 fps frames)."""
import json, os

FPS = 30
HIT = 4.04          # drop in the music excerpt (film seconds)
BEAT = 60 / 122.0   # 122 BPM
TOTAL = 26.5

def t(n):
    return round((HIT + n * BEAT) * FPS) / FPS

def f(x):
    return f"{x:.3f}".rstrip("0").rstrip(".")

# (start beat, end beat, footage file, seconds into the file)   start/end may be literal seconds via ("s", x)
SHOTS = [
    (("s", 0), -4, "TV_c1", 0.0),     # LED macro slide
    (-4, -2, "TV_c0", 2.0),           # orbit, intake deploying
    (-2, 0, "TV_c2", 2.2),            # low push-in, intake drops toward lens
    (0, 2, "T1c_c0", 1.4),            # DROP: head-on intake charge + PHARAOH
    (2, 4, "T1c_c2", 2.2),            # overhead hopper filling (PHARAOH holds)
    (4, 6, "T1c_c1", 2.0),            # side tracking, full hopper
    (6, 9, "T1c_c0", 3.35),           # stow, curtain bulging
    (9, 11, "T2_c2", 3.3),            # spindexer draining
    (11, 13, "TR_c0", 5.3),           # intake agitating while shooting (flat floor reshoot)
    (13, 15, "TA_c2", 2.7),           # turret close-up
    (15, 18, "TA_c1", 2.7),           # over-shoulder: intake + shoot on the move
    (18, 22, "TA_c0", 3.2),           # wide, charging at camera (punch-in on beat 20)
    (22, 24, "TA_c2", 7.7),           # turret tracking while strafing back
    (24, 26, "TA_c1", 8.0),           # over-shoulder strafing back
    (26, 29, "TB_c2", 1.0),           # trench chase
    (29, 30, "TB_c0", 1.33),          # pass-by
    (30, 31, "TS_c0", 0.3),           # blue
    (31, 32, "TS_c0", 1.5),           # red
    (32, 34, "TS_c0", 2.5),           # vanity black
    (34, 36, "TL_c2", 1.5),           # disabled rainbow LEDs, dark room, high crane
    (36, 38, "TL_c0", 2.5),           # disabled rainbow LEDs, high orbit
    (38, ("s", TOTAL), "TV_c2", 3.7),  # end card plate (intake stows under the card)
]
PUNCH = {11: (20, "55% 78%", 1.3)}   # shot index -> (beat, transform-origin, scale)
END_BEAT = 38                        # end card starts here
WHOOSH_BEAT = 29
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
      <audio id="music" class="clip" src="assets/audio/machine-paradigm-degitx.m4a" data-start="0" data-duration="{f(TOTAL)}"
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

ps, pe = t(0), t(4)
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
    #t-pharaoh {{ position: absolute; left: 96px; top: 330px; font-family: "League Gothic"; font-size: 430px; line-height: .86;
      letter-spacing: 0.01em; color: #fff; text-shadow: 0 6px 30px rgba(0,0,0,.45); white-space: nowrap; }}
    #t-pharaoh-sub {{ position: absolute; left: 112px; top: 268px; font-family: "Oswald"; font-weight: 500; font-size: 38px;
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
    <div id="q2" class="clip quiet q2" data-start="{f(t(-4) + 0.1)}" data-duration="{f(t(0) - t(-4) - 0.1)}"><span class="w">2026</span> <span class="w">REBUILT</span> <span class="w">·</span> <span class="w">MOSIM</span> <span class="w">MOD</span></div>
    <div id="t-pharaoh" class="clip" data-start="{f(ps)}" data-duration="{f(pe - ps)}" data-layout-allow-overflow>PHARAOH</div>
    <div id="t-pharaoh-sub" class="clip" data-start="{f(ps)}" data-duration="{f(pe - ps)}"><span class="red">5885</span> WIREDCATS</div>
{chr(10).join(lab_html)}
    <div id="end-scrim" class="clip" data-start="{f(es)}" data-duration="{f(TOTAL - es)}" data-layout-ignore></div>
    <img id="end-logo" class="clip" src="assets/img/WiredcatsLogo.png" data-start="{f(es)}" data-duration="{f(TOTAL - es)}" alt="Wiredcats 5885 logo" />
    <div id="end-name" class="clip" data-start="{f(es + 0.067)}" data-duration="{f(TOTAL - es - 0.067)}">PHARAOH</div>
    <div id="end-line1" class="clip" data-start="{f(es + 0.3)}" data-duration="{f(TOTAL - es - 0.3)}"><span class="w">FRC</span> <span class="w red">5885</span> <span class="w">WIREDCATS</span> <span class="w">·</span> <span class="w">2026</span> <span class="w">REBUILT</span></div>
    <div id="end-line2" class="clip" data-start="{f(es + 0.6)}" data-duration="{f(TOTAL - es - 0.6)}"><span class="w">Wiredcats5885</span> <span class="w">mod</span> <span class="w">for</span> <span class="w">MoSim</span></div>
  </div>
  <script>
    const tl = gsap.timeline({{ paused: true }});
    tl.fromTo("#q1 .w", {{ opacity: 0, filter: "blur(8px)" }}, {{ opacity: 1, filter: "blur(0px)", duration: 0.13, stagger: 0.067, ease: "power3.out" }}, 0.33);
    tl.fromTo("#q2 .w", {{ opacity: 0, filter: "blur(8px)" }}, {{ opacity: 1, filter: "blur(0px)", duration: 0.13, stagger: 0.067, ease: "power3.out" }}, {f(t(-4) + 0.13)});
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
