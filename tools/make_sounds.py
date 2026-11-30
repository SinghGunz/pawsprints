"""Generate warm, cozy, gentle music-box / flute-style BGM & soft SFX for pawsprints 2.0.

Uses soft sine/triangle harmonics with gentle ADSR envelopes (no harsh piercing square waves).
Usage: python make_sounds.py <out_dir>
"""
import math
import os
import random
import struct
import sys
import wave

RATE = 22050


def note(midi):
    return 440.0 * (2.0 ** ((midi - 69) / 12.0))


def soft_tone(freq, dur, vol=0.22, timbre="musicbox", slide=0.0):
    out = []
    n = int(RATE * dur)
    phase = 0.0
    for i in range(n):
        t = i / max(1, n)
        f = freq + slide * t
        phase += f / RATE
        p = phase % 1.0
        if timbre == "musicbox":
            # Warm fundamental sine + gentle octave shimmer
            v = 0.78 * math.sin(2 * math.pi * p) + 0.18 * math.sin(4 * math.pi * p) + 0.04 * math.sin(6 * math.pi * p)
            env = min(1.0, i / 180.0) * ((1.0 - t) ** 1.8)
        elif timbre == "flute":
            # Soft rounded triangle + subtle breath vibrato
            tri = 4.0 * abs(p - 0.5) - 1.0
            sin = math.sin(2 * math.pi * p)
            v = 0.65 * sin + 0.35 * tri
            env = min(1.0, i / 450.0) * min(1.0, (n - i) / 500.0)
        elif timbre == "bass":
            v = 0.85 * math.sin(2 * math.pi * p) + 0.15 * (4.0 * abs(p - 0.5) - 1.0)
            env = min(1.0, i / 300.0) * ((1.0 - t) ** 1.1)
        elif timbre == "pluck":
            v = 0.7 * math.sin(2 * math.pi * p) + 0.3 * (4.0 * abs(p - 0.5) - 1.0)
            env = min(1.0, i / 90.0) * ((1.0 - t) ** 2.4)
        else:  # soft grass footstep rustle
            v = random.uniform(-1.0, 1.0)
            env = min(1.0, i / 80.0) * ((1.0 - t) ** 2.6)
        out.append(v * vol * env)
    return out


def rest(dur):
    return [0.0] * int(RATE * dur)


def mix(a, b):
    n = max(len(a), len(b))
    a = a + [0.0] * (n - len(a))
    b = b + [0.0] * (n - len(b))
    return [x + y for x, y in zip(a, b)]


def lowpass(samples, alpha=0.25):
    """Simple 1-pole lowpass filter to make footsteps & clicks soft and warm."""
    out = []
    prev = 0.0
    for s in samples:
        prev = prev + alpha * (s - prev)
        out.append(prev)
    return out


def save(path, samples):
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(max(-0.95, min(0.95, s)) * 30000)) for s in samples))


def melody(notes, step, timbre, vol):
    out = []
    for n in notes:
        if n is None:
            out += rest(step)
        else:
            out += soft_tone(note(n), step * 1.15, vol, timbre)[: int(RATE * step)]
    return out


def music():
    """Cozy pastel village waltz/lullaby (C -> G -> Am -> F -> C -> F -> G -> C)."""
    step = 0.24
    lead = [
        72, 76, 79, 84, 79, 76, 74, None,
        71, 74, 79, 83, 79, 74, 72, None,
        69, 72, 76, 81, 76, 72, 74, None,
        72, 76, 79, 76, 74, 72, None, None,
        76, 79, 84, 83, 81, 79, 76, None,
        77, 81, 84, 81, 79, 76, 74, None,
        74, 76, 79, 74, 72, 74, 76, None,
        72, None, 79, None, 72, None, None, None,
    ]
    arp = [
        60, 64, 67, 64, 60, 64, 67, 64,
        59, 62, 67, 62, 59, 62, 67, 62,
        57, 60, 64, 60, 57, 60, 64, 60,
        53, 57, 60, 57, 55, 59, 62, 59,
        60, 64, 67, 64, 60, 64, 67, 64,
        53, 57, 60, 57, 53, 57, 60, 57,
        55, 59, 62, 59, 55, 59, 62, 59,
        60, 64, 67, 64, 60, None, None, None,
    ]
    bass = [
        48, None, None, None, 48, None, None, None,
        43, None, None, None, 43, None, None, None,
        45, None, None, None, 45, None, None, None,
        41, None, None, None, 43, None, None, None,
        48, None, None, None, 52, None, None, None,
        41, None, None, None, 45, None, None, None,
        43, None, None, None, 47, None, None, None,
        48, None, None, None, 48, None, None, None,
    ]
    m1 = melody(lead, step, "musicbox", 0.17)
    m2 = melody(arp, step, "pluck", 0.08)
    m3 = melody(bass, step, "bass", 0.14)
    return mix(mix(m1, m2), m3)


def build(out):
    random.seed(7)
    os.makedirs(out, exist_ok=True)
    save(os.path.join(out, "step.wav"), lowpass(soft_tone(180, 0.055, 0.14, "noise"), 0.22))
    save(os.path.join(out, "click.wav"), soft_tone(780, 0.045, 0.18, "pluck", 120))
    save(os.path.join(out, "pop.wav"), soft_tone(360, 0.11, 0.22, "musicbox", 340))
    save(os.path.join(out, "talk.wav"), soft_tone(540, 0.045, 0.16, "pluck") + soft_tone(680, 0.05, 0.16, "pluck"))
    save(os.path.join(out, "correct.wav"), melody([72, 76, 79, 84], 0.075, "musicbox", 0.26))
    save(os.path.join(out, "wrong.wav"), soft_tone(240, 0.16, 0.24, "flute", -55) + soft_tone(180, 0.26, 0.24, "flute", -50))
    save(os.path.join(out, "door.wav"), lowpass(soft_tone(190, 0.05, 0.2, "noise"), 0.2) + rest(0.04) + melody([72, 79, 84], 0.08, "musicbox", 0.26))
    save(os.path.join(out, "quest.wav"), melody([76, 79, 84, 88], 0.065, "musicbox", 0.26))
    save(os.path.join(out, "compass.wav"), melody([67, 74, 79], 0.07, "musicbox", 0.22))
    save(os.path.join(out, "dash.wav"), lowpass(soft_tone(420, 0.09, 0.22, "noise"), 0.35) + soft_tone(620, 0.08, 0.20, "pluck", 260))
    save(os.path.join(out, "hit.wav"), soft_tone(190, 0.14, 0.28, "flute", -80) + lowpass(soft_tone(140, 0.12, 0.22, "noise"), 0.25))
    save(os.path.join(out, "tick.wav"), soft_tone(920, 0.035, 0.16, "pluck"))
    save(os.path.join(out, "flee.wav"), soft_tone(440, 0.06, 0.20, "musicbox", 280) + soft_tone(660, 0.07, 0.20, "musicbox", 180))
    save(os.path.join(out, "win.wav"), melody([72, 76, 79, 84, None, 79, 81, 83, 84, 84], 0.11, "musicbox", 0.28))
    save(os.path.join(out, "music.wav"), music())
    print("cozy sounds ->", out)


if __name__ == "__main__":
    build(sys.argv[1])
