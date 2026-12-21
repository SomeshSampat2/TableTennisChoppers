"""Wind-free natural ambience loops: meadow birdsong, coastal surf with gulls, alpine brook with birds.
No music, no crowd, and no wind/breeze noise beds."""
import os
import numpy as np
from scipy import signal
import subprocess
import wave

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "TableTennisHigh", "Resources", "Audio")
os.makedirs(OUT, exist_ok=True)
SR = 44100
DUR = 24.0
N = int(SR * DUR)


def bp(x, lo, hi, order=2):
    sos = signal.butter(order, [lo / (SR / 2), hi / (SR / 2)], btype="band", output="sos")
    return signal.sosfilt(sos, x)


def lp(x, cutoff, order=2):
    sos = signal.butter(order, cutoff / (SR / 2), btype="low", output="sos")
    return signal.sosfilt(sos, x)


def add_wrap(buf, start, block, gain=1.0):
    n = len(buf); m = len(block)
    idx = (start + np.arange(m)) % n
    for c in range(buf.shape[1]):
        # wrap into loop seamlessly
        for k in range(0, m):
            pass
    # vectorised wrap
    pos = start % n
    first = min(m, n - pos)
    buf[pos:pos + first] += block[:first] * gain
    if m > first:
        buf[:m - first] += block[first:] * gain


def ambient_noise(seed, lo, hi, order=1):
    r = np.random.default_rng(seed)
    return bp(r.standard_normal(N), lo, hi, order)


def loop_fade(x, fade=1.2):
    f = int(fade * SR)
    x[:f] *= np.linspace(0, 1, f)[:, None]
    x[-f:] *= np.linspace(1, 0, f)[:, None]
    return x


def bird_chirp(f0, f1, dur, repeat=2, gap=0.06, seed=1):
    r = np.random.default_rng(seed)
    pieces = []
    for k in range(repeat):
        m = int(dur * SR)
        t = np.arange(m) / SR
        # FM sweep + vibrato
        freq = f0 + (f1 - f0) * (t / dur) ** 0.7 + np.sin(2 * np.pi * 42 * t) * 70
        phase = 2 * np.pi * np.cumsum(freq) / SR
        env = np.sin(np.clip(t / dur, 0, 1) * np.pi) ** 1.6 * (0.65 + 0.35 * np.sin(2 * np.pi * 28 * t + k) ** 2)
        sig = np.sin(phase) * env
        # a touch of second harmonic for brightness
        sig += 0.22 * np.sin(phase * 2.01) * env
        pieces.append(sig.astype(np.float32))
        pieces.append(np.zeros(int(gap * SR), dtype=np.float32))
    out = np.concatenate(pieces)
    out = lp(out, 9000)
    return out


def add_birds(buf, seed, events=26, f_range=(2300, 4400), gain=0.055):
    r = np.random.default_rng(seed)
    for i in range(events):
        f0 = r.uniform(*f_range)
        f1 = f0 * r.uniform(0.72, 1.25)
        dur = r.uniform(0.06, 0.16)
        rep = int(r.integers(1, 4))
        chirp = bird_chirp(f0, f1, dur, repeat=rep, gap=r.uniform(0.045, 0.085), seed=seed + i)
        # slight echo for depth
        start = int(r.uniform(0.5, DUR - 1.5) * SR)
        pan = r.uniform(0.25, 0.75)
        block = np.stack([chirp * (1 - pan) * 0.85, chirp * pan * 0.85], axis=1)
        g = gain * r.uniform(0.35, 1.0) * (0.7 if f0 > 3400 else 1.0)
        add_wrap(buf, start, block, g)
        add_wrap(buf, start + int(0.11 * SR), block, g * 0.22)
        add_wrap(buf, start + int(0.24 * SR), block, g * 0.08)


def gull_call(buf, start, gain=0.07, seed=1):
    r = np.random.default_rng(seed)
    for rep in range(3):
        dur = r.uniform(0.28, 0.42)
        m = int(dur * SR); t = np.arange(m) / SR
        f = 1650 - 620 * (t / dur) ** 0.8 + np.sin(2 * np.pi * 15 * t) * 22
        ph = 2 * np.pi * np.cumsum(f) / SR
        env = np.sin(np.clip(t / dur, 0, 1) * np.pi) ** 0.8
        sig = (np.sin(ph) + 0.35 * np.sin(ph * 2.0 + 0.3) + 0.12 * np.sin(ph * 3.0)) * env
        sig = lp(sig, 5200)
        block = np.stack([sig * 0.42, sig * 0.58], axis=1)
        add_wrap(buf, start + int(rep * 0.42 * SR), block, gain * (1.0 - 0.16 * rep))


def make_meadow():
    """Meadow birdsong only — warm layered songbirds, no breeze/wind noise bed."""
    out = np.zeros((N, 2))
    add_birds(out, 101, events=30, f_range=(2400, 4600), gain=0.060)
    add_birds(out, 202, events=14, f_range=(1700, 2600), gain=0.040)
    add_birds(out, 303, events=8, f_range=(3200, 5200), gain=0.030)
    out = lp(out, 9500)
    return loop_fade(out / (np.max(np.abs(out)) + 1e-9) * 0.62, 1.0)


def make_coast():
    """Low, rolling surf and distant gulls. No high hiss or sea-breeze noise bed."""
    out = np.zeros((N, 2))
    t = np.arange(N) / SR
    # two overlapping wave cycles with different periods for natural surf
    w1 = (0.5 - 0.5 * np.cos(2 * np.pi * (t / 8.0))) ** 1.7
    w2 = (0.5 - 0.5 * np.cos(2 * np.pi * (t / 8.0 + 0.36))) ** 2.2
    w3 = (0.5 - 0.5 * np.cos(2 * np.pi * (t / 12.0 + 0.15))) ** 1.5
    for c in range(2):
        rumble = ambient_noise(30 + c, 45, 260, 1) * (0.30 + 0.14 * w1)
        # each wave swells up and washes out instead of a constant noise bed
        wash = ambient_noise(40 + c, 140, 1150 + c * 120, 1) * (0.035 + 0.88 * w2 + 0.22 * w3)
        foam = ambient_noise(60 + c, 420, 1550, 1) * np.roll(w2, int(0.24 * SR)) * 0.20
        out[:, c] = rumble * 0.44 + wash + foam
    out = lp(out, 2600)
    out = out / (np.max(np.abs(out)) + 1e-9) * 0.64
    # distant gulls
    f = out.astype(np.float32).copy()
    gull_call(f, int(6.5 * SR), 0.060, 71)
    gull_call(f, int(17.8 * SR), 0.048, 72)
    return loop_fade(f, 1.0)


def make_alpine():
    """Alpine birds with a gentle, pulsing brook. No wind or pine whoosh."""
    out = np.zeros((N, 2))
    t = np.arange(N) / SR
    for c in range(2):
        # burbling brook: band-limited water with fast bubbly modulation, no steady low whoosh
        pulse = (0.5 + 0.5 * np.sin(2 * np.pi * 2.1 * t + c * 1.4)) ** 2 * (0.55 + 0.45 * np.sin(2 * np.pi * 3.7 * t + 0.8 + c * 1.1) ** 2)
        brook = ambient_noise(90 + c, 650, 2300, 1) * pulse * 0.24
        trickle = ambient_noise(95 + c, 1900, 3800, 1) * (0.5 + 0.5 * np.sin(2 * np.pi * 1.3 * t + c)) ** 2 * 0.045
        out[:, c] = brook + trickle
    brook_norm = out / (np.max(np.abs(out)) + 1e-9) * 0.30
    out = brook_norm.copy()
    add_birds(out, 303, events=20, f_range=(2100, 3800), gain=0.060)
    add_birds(out, 404, events=9, f_range=(1400, 2100), gain=0.042)
    out = lp(out, 9000)
    return loop_fade(out / (np.max(np.abs(out)) + 1e-9) * 0.58, 1.0)


def write_mp3(name, data, bitrate="160k"):
    wav = os.path.join(OUT, name + ".wav")
    x = np.asarray(data, dtype=np.float64)
    peak = np.max(np.abs(x)) + 1e-9
    if peak > 0.97: x = x / peak * 0.97
    pcm = np.int16(np.clip(x, -1, 1) * 32767)
    with wave.open(wav, "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
    subprocess.run(["ffmpeg", "-y", "-hide_banner", "-loglevel", "error", "-i", wav, "-c:a", "libmp3lame", "-b:a", bitrate, os.path.join(OUT, name + ".mp3")], check=True)
    os.remove(wav)
    print("AMB", name, os.path.getsize(os.path.join(OUT, name + ".mp3")) // 1024, "KB")


if __name__ == "__main__":
    write_mp3("amb_meadow", make_meadow())
    write_mp3("amb_coast", make_coast())
    write_mp3("amb_alpine", make_alpine())
    print("NATURAL AMBIENCE DONE")
