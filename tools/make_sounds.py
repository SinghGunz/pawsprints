"""Generate simple chiptune sound effects + background music (no external assets).

Usage: python make_sounds.py <out_dir>
"""
import math, os, random, struct, sys, wave

RATE = 22050


def tone(freq, dur, vol=0.3, shape='square', slide=0.0):
    out = []
    n = int(RATE * dur)
    phase = 0.0
    for i in range(n):
        f = freq + slide * i / n
        phase += f / RATE
        p = phase % 1.0
        if shape == 'square':
            v = 1.0 if p < 0.5 else -1.0
        elif shape == 'triangle':
            v = 4 * abs(p - 0.5) - 1
        else:  # noise
            v = random.uniform(-1, 1)
        env = min(1.0, i / 200) * (1 - i / n) ** 1.5  # quick attack, fade out
        out.append(v * vol * env)
    return out


def rest(dur):
    return [0.0] * int(RATE * dur)


def mix(a, b):
    n = max(len(a), len(b))
    a, b = a + [0.0] * (n - len(a)), b + [0.0] * (n - len(b))
    return [x + y for x, y in zip(a, b)]


def save(path, samples):
    with wave.open(path, 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b''.join(struct.pack('<h', int(max(-1, min(1, s)) * 32000)) for s in samples))


def note(n):  # midi note -> Hz
    return 440 * 2 ** ((n - 69) / 12)


def melody(notes, step, shape, vol):
    out = []
    for n in notes:
        out += rest(step) if n is None else tone(note(n), step, vol, shape)
    return out


def music():
    # 4 bars C - Am - F - G, played twice
    lead = [72, 76, 79, 76, 74, 72, None, 67,  69, 72, 76, 72, 74, None, 72, None,
            65, 69, 72, 69, 70, 69, 67, None,  67, 71, 74, 71, 72, None, None, None]
    bass = [48, None, 55, None, 45, None, 52, None, 41, None, 48, None, 43, None, 50, None]
    step = 0.18
    a = melody(lead, step, 'square', 0.07)
    b = melody(bass, step * 2, 'triangle', 0.16)
    one = mix(a, b)
    return one + one


def build(out):
    random.seed(1)
    os.makedirs(out, exist_ok=True)
    save(os.path.join(out, 'step.wav'), tone(180, 0.05, 0.12, 'noise'))
    save(os.path.join(out, 'click.wav'), tone(880, 0.05, 0.2))
    save(os.path.join(out, 'pop.wav'), tone(300, 0.12, 0.25, 'square', 500))
    save(os.path.join(out, 'talk.wav'), tone(520, 0.04, 0.12) + tone(660, 0.04, 0.12))
    save(os.path.join(out, 'correct.wav'), melody([72, 76, 79, 84], 0.08, 'square', 0.25))
    save(os.path.join(out, 'wrong.wav'), tone(200, 0.18, 0.3, 'square', -60) + tone(140, 0.3, 0.3, 'square', -60))
    save(os.path.join(out, 'door.wav'), tone(220, 0.06, 0.3, 'noise') + rest(0.05) + tone(220, 0.06, 0.3, 'noise') + melody([79, 84], 0.1, 'triangle', 0.35))
    save(os.path.join(out, 'win.wav'), melody([72, 72, 72, 76, None, 74, 77, 79, 84, 84], 0.11, 'square', 0.25))
    save(os.path.join(out, 'quest.wav'), melody([76, 79, 84], 0.07, 'triangle', 0.3))
    save(os.path.join(out, 'compass.wav'), melody([69, 76], 0.08, 'triangle', 0.25))
    save(os.path.join(out, 'music.wav'), music())
    print('sounds ->', out)


if __name__ == '__main__':
    build(sys.argv[1])
