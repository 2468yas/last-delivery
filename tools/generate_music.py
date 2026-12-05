# Last Delivery soundtrack (round 3).
# Demo II testers said the old music was generic (two 8-bar chiptune loops), so this makes a
# real soundtrack around ONE theme that slowly falls apart over the week, like her memory:
#   title      music box version of the theme
#   monday     warm lo-fi, e-piano + glockenspiel, vinyl crackle
#   tuesday    same theme, a bit slower, tape starts to wobble, a few notes go missing
#   wednesday  the theme in minor, rain, more wobble
#   thursday   heavy rain, detuned lead, half the melody is just echoes
#   friday     neon storm: synthwave, detuned saws, glitches, thunder
#   shop       cozy bossa in Sal's back room
#   late       the tutorial night: rain and a broken music box
# Run from the repo root:  python tools/generate_music.py   (needs numpy, scipy and ffmpeg for .ogg)
import os, subprocess, sys, wave
import numpy as np
from scipy.signal import butter, sosfilt, fftconvolve

OUT = sys.argv[1] if len(sys.argv) > 1 else "LastDelivery/Assets/Resources/Audio"
os.makedirs(OUT, exist_ok=True)
SR = 32000

def hz(m): return 440.0 * 2 ** ((m - 69) / 12)
def secs(n): return np.arange(int(SR * n)) / SR

# ---------------- filters / fx ----------------
def lp(x, f, order=2): return sosfilt(butter(order, min(f, SR / 2 - 100), "low", fs=SR, output="sos"), x)
def hp(x, f, order=2): return sosfilt(butter(order, f, "high", fs=SR, output="sos"), x)
def bp(x, lo, hi): return sosfilt(butter(2, [lo, hi], "band", fs=SR, output="sos"), x)

def reverb(x, seconds=1.8, wet=0.25, tone=5000, seed=1):
    r = np.random.default_rng(seed)
    n = int(SR * seconds)
    ir = r.standard_normal(n) * np.exp(-6.0 * np.arange(n) / n)
    ir = lp(ir, tone)
    ir /= np.sqrt(np.sum(ir ** 2))
    return x * (1 - wet) + fftconvolve(x, ir)[:len(x)] * wet

def echo(x, delay, feedback=0.35, taps=4, tone=3000):
    y = x.copy()
    d = int(SR * delay)
    tap = x
    for i in range(1, taps + 1):
        tap = lp(tap, tone) * feedback
        if d * i >= len(x): break
        y[d * i:] += tap[:len(x) - d * i]
    return y

def wobble(x, depth_ms, rate=0.55, seed=0):
    """tape wobble: slowly speeds up / slows down the audio (pitch drifts a little)"""
    if depth_ms <= 0: return x
    r = np.random.default_rng(seed)
    t = np.arange(len(x)) / SR
    drift = np.sin(2 * np.pi * rate * t) + 0.5 * np.sin(2 * np.pi * rate * 2.37 * t + r.uniform(0, 6))
    idx = np.arange(len(x)) + drift * depth_ms * SR / 1000
    return np.interp(np.clip(idx, 0, len(x) - 1), np.arange(len(x)), x)

# ---------------- instruments ----------------
def env(n, a=0.005, r=0.05):
    e = np.ones(n)
    na, nr = max(1, int(SR * a)), max(1, int(SR * r))
    e[:na] = np.linspace(0, 1, na)
    e[-nr:] *= np.linspace(1, 0, nr)
    return e

def epiano(m, dur, vel=1.0):
    t = secs(dur + 0.6); f = hz(m)
    idx = 1.6 * np.exp(-t * 5)
    x = np.sin(2 * np.pi * f * t + idx * np.sin(2 * np.pi * f * t))
    tine = np.sin(2 * np.pi * f * 14 * t) * np.exp(-t * 60) * 0.25           # the little "tink" at the start
    x = (x * np.exp(-t * 1.6) + tine) * env(len(t), 0.002, 0.25)
    x[int(SR * dur):] *= np.exp(-np.arange(len(x) - int(SR * dur)) / (SR * 0.12))   # release
    return x * vel * 0.5

def bell(m, dur, vel=1.0, ratio=3.5, bright=2.2):
    t = secs(dur + 1.2); f = hz(m)
    x = np.sin(2 * np.pi * f * t + bright * np.exp(-t * 3) * np.sin(2 * np.pi * f * ratio * t))
    return x * np.exp(-t * 2.4) * env(len(t), 0.001, 0.3) * vel * 0.5

def musicbox(m, dur, vel=1.0):
    t = secs(1.6); f = hz(m)
    x = np.sin(2 * np.pi * f * t) + 0.35 * np.sin(2 * np.pi * f * 4.02 * t) * np.exp(-t * 6)
    return x * np.exp(-t * 3.2) * env(len(t), 0.001, 0.2) * vel * 0.45

def pulse(m, dur, vel=1.0, duty=0.3, vib=0.004, detune=0.0):
    t = secs(dur + 0.08); f = hz(m) * (1 + detune)
    ph = np.cumsum(f * (1 + vib * np.sin(2 * np.pi * 5.2 * t) * np.clip(t * 3, 0, 1))) / SR
    x = np.where((ph % 1) < duty, 1.0, -1.0)
    x = lp(x, 2600) * env(len(t), 0.01, 0.08)
    return x * vel * 0.28

def saw(m, dur, vel=1.0, voices=3, spread=0.008, cutoff=2400, a=0.01, r=0.1):
    t = secs(dur + r); f = hz(m)
    x = np.zeros(len(t))
    for v in range(voices):
        d = (v - (voices - 1) / 2) * spread
        x += 2 * ((t * f * (1 + d) + v * 0.31) % 1) - 1
    x = lp(x / voices, cutoff) * env(len(t), a, r)
    return x * vel * 0.3

def bass_note(m, dur, vel=1.0):
    t = secs(dur + 0.05); f = hz(m)
    x = np.sin(2 * np.pi * f * t) + 0.25 * np.sin(4 * np.pi * f * t)
    x = np.tanh(1.6 * x) * env(len(t), 0.004, 0.06) * (0.6 + 0.4 * np.exp(-t * 3))
    return x * vel * 0.55

def kick(vel=1.0):
    t = secs(0.35)
    f = 45 + 80 * np.exp(-t * 30)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 9) * vel * 0.9

def snare(vel=1.0, rng=None):
    t = secs(0.25)
    n = bp(rng.standard_normal(len(t)), 1200, 6000) * np.exp(-t * 18)
    tone = np.sin(2 * np.pi * 185 * t) * np.exp(-t * 25)
    return (n * 0.8 + tone * 0.5) * vel * 0.6

def hat(vel=1.0, rng=None, open_=False):
    t = secs(0.25 if open_ else 0.06)
    return hp(rng.standard_normal(len(t)), 7000) * np.exp(-t * (12 if open_ else 70)) * vel * 0.22

def rim(vel=1.0):
    t = secs(0.05)
    return (np.sin(2 * np.pi * 1700 * t) + 0.5 * np.sin(2 * np.pi * 820 * t)) * np.exp(-t * 90) * vel * 0.3

# ---------------- the theme ----------------
# scale degrees of C major (0 = C4). Minor days shift everything down 2 degrees (C major -> A minor).
SCALE = [0, 2, 4, 5, 7, 9, 11]
def deg(d, shift=0):
    d += shift
    return 60 + 12 * (d // 7) + SCALE[d % 7]

# (degree or None, length in eighths). 8 eighths per bar.
THEME_A = [(9,2),(11,2),(12,3),(11,1),  (9,2),(8,2),(7,4),  (8,2),(9,2),(11,2),(9,2),  (8,6),(None,2),
           (9,2),(11,2),(12,2),(14,2),  (13,2),(12,2),(11,4),  (12,2),(11,2),(9,2),(8,2),  (7,6),(None,2)]
THEME_B = [(12,4),(11,2),(12,2),  (13,4),(11,4),  (11,2),(9,2),(11,2),(13,2),  (12,6),(None,2),
           (10,2),(12,2),(14,4),  (13,2),(11,2),(13,4),  (12,2),(14,2),(16,2),(14,2),  (13,6),(None,2)]
# chords: root degree per half bar (two per bar), 7 = add a seventh
CHORDS_A = [0,0, 5,5, 2,2, 4,4,  0,0, 2,2, 3,4, 0,0]
CHORDS_B = [3,3, 4,4, 2,2, 5,5,  3,3, 4,4, 5,5, 4,4]

def chord_notes(root, shift, sevenths, octave=-7):
    ds = [root, root + 2, root + 4] + ([root + 6] if sevenths else [])
    return [deg(d + octave, shift) for d in ds]

def section(name):
    if name == "A":     return THEME_A, CHORDS_A, 8
    if name == "B":     return THEME_B, CHORDS_B, 8
    if name == "A2":    return THEME_A, CHORDS_A, 8
    if name == "intro": return [], CHORDS_A[:8], 4
    if name == "outro": return [], CHORDS_A[8:], 4
    if name == "half":  return THEME_A[:13], CHORDS_A[:8], 4

# ---------------- arranger ----------------
def render(cfg, seed):
    rng = np.random.default_rng(seed)
    bpm, shift = cfg["bpm"], cfg.get("shift", 0)
    eighth = 60 / bpm / 2
    swing = cfg.get("swing", 0.0)
    parts = cfg["form"]
    bars = sum(section(p)[2] for p in parts)
    L = int(SR * eighth * 8 * bars)
    tail = int(SR * 4)
    stems = {k: np.zeros(L + tail) for k in ("keys", "lead", "bass", "drums", "pad")}

    def at(e):                       # eighth index -> seconds (with swing on the off-beats)
        return e * eighth + (swing * eighth if e % 2 == 1 else 0)

    def put(stem, x, t0):
        s = int(SR * t0); e = min(len(stems[stem]), s + len(x))
        if s < len(stems[stem]): stems[stem][s:e] += x[:e - s]

    bar0 = 0
    prev_note = None
    for p in parts:
        mel, chords, nbars = section(p)
        base = bar0 * 8
        # ---- harmony ----
        for h, root in enumerate(chords):
            e0 = base + h * 4
            notes = chord_notes(root, shift, cfg.get("sevenths", True))
            keys = cfg.get("keys")
            if keys == "epiano":         # lo-fi comp: on the beat, then a push on the "and" of 2
                for k, (off, v) in enumerate(((0, 0.9), (3, 0.55))):
                    for n in notes: put("keys", epiano(n + 12, eighth * (3 if off == 0 else 1), v * (0.9 + 0.2 * rng.random())), at(e0 + off) + 0.008 * rng.random())
            elif keys == "bossa":
                for off in (0, 3):
                    for n in notes: put("keys", epiano(n + 12, eighth * 1.2, 0.6), at(e0 + off))
            elif keys == "arp":         # 16th arpeggio up and down the chord (Friday)
                seq = notes + [notes[1] + 12, notes[2] + 12] + notes[::-1][1:]
                for s16 in range(8):
                    n = seq[s16 % len(seq)] + 12
                    put("keys", saw(n, eighth * 0.45, 0.5, voices=2, cutoff=3200, a=0.002, r=0.05), (e0 + s16 / 2) * eighth)
            elif keys == "box":
                for k, n in enumerate(notes[:3]):
                    put("keys", musicbox(n + 12, eighth, 0.35), at(e0 + k))
            if cfg.get("pad"):
                for n in notes:
                    put("pad", saw(n, eighth * 4 + 0.15, 0.35, voices=3, spread=0.006, cutoff=cfg.get("pad_cut", 1400), a=0.35, r=0.4), at(e0))
            # bass
            b = cfg.get("bass")
            root_m = deg(root - 14, shift)
            if b == "walk":
                put("bass", bass_note(root_m, eighth * 2.5), at(e0)); put("bass", bass_note(root_m + 7, eighth * 1.2, 0.7), at(e0 + 3))
            elif b == "pulse8":
                for k in range(4): put("bass", bass_note(root_m, eighth * 0.8, 0.8 if k % 2 else 1.0), at(e0 + k))
            elif b == "bossa":
                put("bass", bass_note(root_m, eighth * 1.5), at(e0)); put("bass", bass_note(root_m + 7, eighth * 1.5, 0.8), at(e0 + 3))
            elif b == "drone" and h % 4 == 0:
                put("bass", bass_note(root_m, eighth * 15, 0.5), at(e0))
        # ---- drums ----
        d = cfg.get("drums")
        if d and p not in cfg.get("no_drums_in", ()):
            for bar in range(nbars):
                e0 = base + bar * 8
                for e in range(8):
                    t0 = at(e0 + e)
                    if d == "lofi":
                        if e in (0, 5): put("drums", kick(0.9 if e == 0 else 0.6), t0)
                        if e in (2, 6): put("drums", snare(0.7, rng), t0 + 0.01)
                        put("drums", hat(0.6 if e % 2 == 0 else 0.35, rng), t0)
                    elif d == "sparse":
                        if e == 0: put("drums", kick(0.7), t0)
                        if e == 6: put("drums", snare(0.4, rng), t0)
                        if e % 2 == 0: put("drums", hat(0.3, rng), t0)
                    elif d == "bossa":
                        if e in (0, 3, 4, 7): put("drums", kick(0.5), t0)
                        if e in (0, 3, 6) or (bar % 2 and e in (2, 5)): put("drums", rim(0.8), t0)
                        put("drums", hat(0.25, rng), t0)
                    elif d == "synth":
                        if e % 2 == 0: put("drums", kick(1.0), t0)
                        if e in (2, 6): put("drums", snare(0.9, rng), t0)
                        put("drums", hat(0.35, rng), t0); put("drums", hat(0.2, rng), t0 + eighth / 2)
                        if e == 7 and bar % 4 == 3: put("drums", hat(0.4, rng, open_=True), t0)
        # ---- melody ----
        if mel and cfg.get("lead"):
            e = base
            for d_, ln in mel:
                if d_ is not None:
                    m = deg(d_, shift) + cfg.get("lead_oct", 0)
                    dur = ln * eighth
                    if rng.random() < cfg.get("dropout", 0) and prev_note is not None:
                        # the note is missing: only a faint echo of the last one
                        put("lead", lead(cfg, prev_note, dur, 0.25), at(e))
                    else:
                        put("lead", lead(cfg, m, dur, 0.9 + 0.15 * rng.random()), at(e))
                        if p == "A2" and cfg.get("harmony"):
                            put("lead", lead(cfg, deg(d_ - 2, shift) + cfg.get("lead_oct", 0), dur, 0.45), at(e))
                        prev_note = m
                e += ln
        bar0 += nbars

    # ---- mix ----
    g = cfg.get("gains", {})
    lead_stem = stems["lead"]
    if cfg.get("lead_echo"): lead_stem = echo(lead_stem, eighth * 3, cfg["lead_echo"], 4, 2500)
    mix = (stems["keys"] * g.get("keys", 0.8) + lead_stem * g.get("lead", 0.9) + stems["bass"] * g.get("bass", 0.8)
           + stems["drums"] * g.get("drums", 0.7) + stems["pad"] * g.get("pad", 0.5))
    mix = reverb(mix, cfg.get("verb_len", 1.8), cfg.get("verb", 0.22), seed=seed)
    mix = wobble(mix, cfg.get("wobble", 0), seed=seed)
    if cfg.get("lofi_cut"): mix = lp(mix, cfg["lofi_cut"], 1)
    if cfg.get("glitch"):         # Friday: a few stutters, like the memory skipping
        for _ in range(int(cfg["glitch"] * bars)):
            s = rng.integers(SR, L - SR); ln = int(SR * eighth / 2)
            chunk = mix[s:s + ln].copy()
            for k in range(1, 4): mix[s + k * ln:s + (k + 1) * ln] = chunk * (0.8 ** k)
    # fold the reverb tail back onto the start so the loop is seamless
    mix[:tail] += mix[L:L + tail]
    mix = mix[:L]
    # ambience (already loops fine because it's noise)
    if cfg.get("crackle"): mix += crackle(L, cfg["crackle"], rng)
    if cfg.get("rain"): mix += rain(L, cfg["rain"], rng)
    if cfg.get("thunder"): mix += thunder(L, rng)
    mix = np.tanh(mix * 1.2)
    # same loudness as the old tracks / the SFX mix (about 0.11 RMS), peaks kept under 0.95
    mix *= 0.11 / (np.sqrt(np.mean(mix ** 2)) + 1e-9)
    return np.clip(mix, -0.95, 0.95)

def lead(cfg, m, dur, vel):
    kind = cfg["lead"]
    if kind == "glock": return bell(m, dur, vel * 0.8, ratio=3.5, bright=1.6)
    if kind == "pulse": return pulse(m, dur, vel, duty=0.3, vib=0.005, detune=cfg.get("detune", 0))
    if kind == "saw":   return saw(m, dur, vel * 1.2, voices=3, spread=cfg.get("detune", 0.012) + 0.006, cutoff=3000, a=0.01, r=0.12)
    if kind == "vibes": return bell(m, dur, vel * 0.9, ratio=4.0, bright=0.7)
    if kind == "box":   return musicbox(m, dur, vel)

def crackle(n, amount, rng):
    x = hp(rng.standard_normal(n), 3000) * 0.004 * amount
    pops = rng.random(n) < 0.0004 * amount
    x[pops] += rng.uniform(-0.25, 0.25, pops.sum()) * amount
    return lp(x, 9000)

def rain(n, amount, rng):
    x = bp(rng.standard_normal(n), 400, 7000)
    gust = 0.75 + 0.25 * np.sin(2 * np.pi * np.arange(n) / SR / 7.3)
    drops = np.zeros(n)
    idx = rng.integers(0, n, int(n / SR * 40 * amount))
    drops[idx] = rng.uniform(0.2, 1, len(idx))
    drops = bp(drops, 2000, 9000) * 3
    return (x * gust * 0.05 + drops * 0.04) * amount

def thunder(n, rng):
    x = np.zeros(n)
    for _ in range(2):
        s = rng.integers(0, n - SR * 5)
        t = secs(4.5)
        r = lp(rng.standard_normal(len(t)), 180) * np.exp(-t * 0.9) * (1 - np.exp(-t * 8)) * 2.5
        x[s:s + len(r)] += r
    return x

def save(name, x):
    wav = os.path.join(OUT, name + ".wav")
    with wave.open(wav, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())
    ogg = os.path.join(OUT, name + ".ogg")
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-c:a", "libvorbis", "-q:a", "4", ogg], check=True)
    os.remove(wav)
    print(name, f"{len(x) / SR:.0f}s")

TRACKS = {
    "music_title": dict(bpm=72, form=["intro", "A", "outro"], keys="box", lead="box", lead_oct=12, pad=True, pad_cut=900,
                        gains=dict(pad=0.6, keys=0.7), verb=0.35, verb_len=2.6, crackle=0.6),
    "music_monday": dict(bpm=88, swing=0.18, form=["intro", "A", "B", "A2", "outro"], keys="epiano", lead="glock", lead_oct=12,
                         bass="walk", drums="lofi", harmony=True, crackle=1.0, lofi_cut=7000, no_drums_in=("intro",)),
    "music_tuesday": dict(bpm=84, swing=0.18, form=["intro", "A", "B", "A2", "outro"], keys="epiano", lead="pulse",
                          bass="walk", drums="lofi", crackle=1.2, lofi_cut=5500, wobble=1.5, dropout=0.08, lead_echo=0.25,
                          no_drums_in=("intro",)),
    "music_wednesday": dict(bpm=80, swing=0.15, shift=-2, form=["intro", "A", "B", "A2", "outro"], keys="epiano", lead="pulse",
                            bass="walk", drums="sparse", pad=True, pad_cut=900, crackle=1.0, lofi_cut=4500, wobble=3,
                            dropout=0.18, lead_echo=0.35, rain=0.45, gains=dict(pad=0.3)),
    "music_thursday": dict(bpm=76, shift=-2, form=["intro", "A", "B", "A", "outro"], keys="epiano", lead="pulse", detune=0.015,
                           bass="drone", drums="sparse", pad=True, pad_cut=700, lofi_cut=3500, wobble=5, dropout=0.4,
                           lead_echo=0.45, rain=1.0, crackle=0.6, verb=0.32, gains=dict(pad=0.4, drums=0.45)),
    "music_friday": dict(bpm=104, shift=-2, form=["intro", "A", "B", "A2", "outro"], keys="arp", lead="saw", detune=0.02,
                         bass="pulse8", drums="synth", pad=True, pad_cut=1800, harmony=True, wobble=2, glitch=0.25,
                         rain=0.6, thunder=True, verb=0.28, gains=dict(keys=0.35, pad=0.35, lead=0.8), no_drums_in=("intro",)),
    "music_shop": dict(bpm=100, form=["intro", "A", "B", "outro"], keys="bossa", lead="vibes", lead_oct=12, bass="bossa",
                       drums="bossa", crackle=0.5, lofi_cut=8000, gains=dict(keys=0.6)),
    "music_late": dict(bpm=60, shift=-2, form=["intro", "half", "outro", "half"], keys="box", lead="box", lead_oct=12,
                       bass="drone", pad=True, pad_cut=600, dropout=0.45, lead_echo=0.5, wobble=4, rain=1.2,
                       verb=0.4, verb_len=3.0, gains=dict(keys=0.3, pad=0.45)),
}

if __name__ == "__main__":
    only = sys.argv[2:]
    for i, (name, cfg) in enumerate(TRACKS.items()):
        if only and name not in only: continue
        save(name, render(cfg, 100 + i))
