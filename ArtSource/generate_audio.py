"""Synthesizes all music, stingers and sound effects for Table Tennis Choppers (numpy/scipy)."""
import os
import math
import subprocess
import numpy as np
import wave
from scipy import signal

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "TableTennisHigh", "Resources", "Audio")
os.makedirs(OUT, exist_ok=True)
SR = 44100
rng = np.random.default_rng(1234)


# ----------------------------------------------------------------------------
# IO / basic helpers
# ----------------------------------------------------------------------------
def write_wav(name, data, stereo=True, sr=SR):
    path = os.path.join(OUT, name)
    x = np.asarray(data, dtype=np.float64)
    if x.ndim == 1:
        x = np.stack([x, x], axis=1) if stereo else x[:, None]
    if x.shape[1] == 1 and stereo:
        x = np.repeat(x, 2, axis=1)
    peak = np.max(np.abs(x)) + 1e-9
    if peak > 0.97:
        x = x / peak * 0.97
    pcm = np.int16(np.clip(x, -1, 1) * 32767)
    with wave.open(path, "wb") as w:
        w.setnchannels(2 if stereo else 1)
        w.setsampwidth(2)
        w.setframerate(sr)
        w.writeframes(pcm.tobytes())
    return path


def wav_to_ogg(wav_path, ogg_path, q=5):
    # ffmpeg build on this machine lacks libvorbis; MP3 (LAME) is supported by Unity and sounds excellent.
    mp3_path = ogg_path[:-4] + ".mp3"
    br = f"{min(320, int(q) * 40 + 40)}k"
    subprocess.run(["ffmpeg", "-y", "-hide_banner", "-loglevel", "error", "-i", wav_path, "-c:a", "libmp3lame", "-b:a", br, mp3_path], check=True)
    os.remove(wav_path)


def midi(n):
    return 440.0 * (2.0 ** ((n - 69) / 12.0))


def t_axis(dur):
    return np.arange(int(dur * SR), dtype=np.float64) / SR


def env_adsr(n, a, d, s, r):
    a_n, d_n, r_n = int(a * SR), int(d * SR), int(r * SR)
    a_n = max(1, min(a_n, n)); d_n = max(1, min(d_n, n - a_n)); r_n = max(1, min(r_n, n - a_n - d_n))
    s_n = max(0, n - a_n - d_n - r_n)
    env = np.concatenate([
        np.linspace(0, 1, a_n, endpoint=False),
        np.linspace(1, s, d_n, endpoint=False),
        np.full(s_n, s),
        np.linspace(s, 0, r_n),
    ])
    if len(env) < n:
        env = np.pad(env, (0, n - len(env)))
    return env[:n]


def exp_env(n, tau, attack=0.002):
    t = np.arange(n) / SR
    e = np.exp(-t / tau)
    a_n = max(1, int(attack * SR))
    e[:a_n] *= np.linspace(0, 1, a_n)
    return e


def saw(freq, n, phase=0.0):
    t = (np.arange(n) * freq / SR + phase) % 1.0
    return 2.0 * t - 1.0


def square(freq, n, phase=0.0, duty=0.5):
    t = (np.arange(n) * freq / SR + phase) % 1.0
    return np.where(t < duty, 1.0, -1.0)


def tri(freq, n, phase=0.0):
    t = (np.arange(n) * freq / SR + phase) % 1.0
    return 4.0 * np.abs(t - 0.5) - 1.0


def sine(freq, n, phase=0.0):
    return np.sin(2 * np.pi * (np.arange(n) * freq / SR + phase))


def supersaw(freq, n, voices=5, detune=0.12, stereo=True):
    out = np.zeros((n, 2)) if stereo else np.zeros(n)
    for i in range(voices):
        d = detune * (i - (voices - 1) / 2) / max(1, (voices - 1) / 2) if voices > 1 else 0.0
        f = freq * (2 ** (d * 0.5 / 12.0))
        s = saw(f, n, phase=np.random.rand())
        if stereo:
            pan = 0.5 + 0.35 * (i - (voices - 1) / 2) / max(1, (voices - 1) / 2 + 0.001)
            out[:, 0] += s * (1 - pan) * 0.7
            out[:, 1] += s * pan * 0.7
        else:
            out += s
    return out / (voices ** 0.6)


def lp(x, cutoff, order=2):
    sos = signal.butter(order, min(cutoff, SR * 0.45), btype='low', fs=SR, output='sos')
    return signal.sosfilt(sos, x, axis=0)


def hp(x, cutoff, order=2):
    sos = signal.butter(order, cutoff, btype='high', fs=SR, output='sos')
    return signal.sosfilt(sos, x, axis=0)


def bp(x, lo, hi, order=2):
    sos = signal.butter(order, [lo, hi], btype='band', fs=SR, output='sos')
    return signal.sosfilt(sos, x, axis=0)


def make_reverb_ir(dur=2.2, decay=3.2, stereo=True, predelay=0.02):
    n = int(dur * SR)
    t = np.arange(n) / SR
    chans = []
    for c in range(2 if stereo else 1):
        noise = rng.standard_normal(n) * np.exp(-t * decay)
        noise = lp(noise, 5500)
        noise = hp(noise, 180)
        npre = int(predelay * SR)
        noise = np.concatenate([np.zeros(npre), noise])[:n]
        noise /= np.sqrt(np.sum(noise ** 2)) + 1e-9
        chans.append(noise)
    return np.stack(chans, axis=1) if stereo else chans[0]


VERB_IR = make_reverb_ir(2.4, 3.0)


def reverb(st, wet=0.25):
    if st.ndim == 1:
        st = np.stack([st, st], axis=1)
    out = np.zeros((len(st) + len(VERB_IR) - 1, 2))
    for c in range(2):
        out[:, c] = signal.fftconvolve(st[:, c], VERB_IR[:, c], mode='full')
    dry = np.zeros_like(out)
    dry[:len(st)] = st
    return dry + out * wet


def add(buf, block, start, gain=1.0):
    """Add mono or stereo block into stereo buffer at sample start (clipped)."""
    if block.ndim == 1:
        block = np.stack([block, block], axis=1)
    s = int(start)
    if s >= len(buf):
        return
    e = min(len(buf), s + len(block))
    if e - s <= 0:
        return
    buf[s:e] += block[: e - s] * gain


def loop_fold(buf, loop_len):
    """Fold everything after loop_len back to the beginning for a seamless loop."""
    out = buf[:loop_len].copy()
    tail = buf[loop_len:]
    if len(tail) > 0:
        # fold in chunks
        pos = 0
        while pos < len(tail):
            n = min(loop_len, len(tail) - pos)
            out[:n] += tail[pos:pos + n]
            pos += n
    return out


# ----------------------------------------------------------------------------
# DRUM & SYNTH ONE-SHOTS
# ----------------------------------------------------------------------------
def kick(dur=0.42, f0=165, f1=46, punch=0.9, click=0.35):
    n = int(dur * SR); t = np.arange(n) / SR
    f = f1 + (f0 - f1) * np.exp(-t * 34)
    phase = 2 * np.pi * np.cumsum(f) / SR
    amp = np.exp(-t * 8.5)
    body = np.sin(phase) * amp
    body = np.tanh(body * 1.6)
    c = bp(rng.standard_normal(n), 1500, 6000) * np.exp(-t * 260) * click
    return np.tanh((body * punch + c) * 1.2)


def snare(dur=0.3):
    n = int(dur * SR); t = np.arange(n) / SR
    noise = rng.standard_normal(n)
    noise = bp(noise, 900, 4800) * np.exp(-t * 17)
    tone = np.sin(2 * np.pi * (185 * t + 35 * (1 - np.exp(-t * 40)) / 40)) * np.exp(-t * 24)
    return np.tanh((noise * 0.8 + tone * 0.5) * 1.5)


def clap(dur=0.32):
    n = int(dur * SR); t = np.arange(n) / SR
    env = np.zeros(n)
    for d in (0.0, 0.012, 0.026):
        k = int(d * SR)
        env[k:] += np.exp(-(t[: n - k]) * 55) * 0.55
    env += np.exp(-t * 16) * 0.5
    noise = bp(rng.standard_normal(n), 1000, 3600)
    return np.tanh(noise * env * 1.1)


def hat(dur=0.07, open_=False, tone=0.0):
    n = int((0.28 if open_ else dur) * SR); t = np.arange(n) / SR
    noise = rng.standard_normal(n)
    noise = hp(noise, 7500, 3)
    env = np.exp(-t * (13 if open_ else 70))
    return noise * env * 0.7


def impact(dur=1.6):
    n = int(dur * SR); t = np.arange(n) / SR
    boom = np.sin(2 * np.pi * (55 * t + 60 * (1 - np.exp(-t * 18)) / 18)) * np.exp(-t * 3.4)
    noise = lp(rng.standard_normal(n), 2400) * np.exp(-t * 4.5) * 0.25
    return np.tanh((boom + noise) * 1.4)


def pluck(freq, dur, kind="saw", cutoff=3200, decay=8.0, resonance_amt=0.0):
    n = int(dur * SR)
    if kind == "saw":
        x = saw(freq, n) * 0.6 + square(freq * 1.003, n, duty=0.4) * 0.35
    elif kind == "square":
        x = square(freq, n, duty=0.45) * 0.8
    else:
        x = tri(freq, n)
    x = lp(x, cutoff, 2)
    x *= exp_env(n, 1.0 / max(decay, 0.5), attack=0.003)
    return x


def pad_chord(notes, dur, cutoff=1800, attack=0.35, release=0.5, voices=5):
    total = dur + release
    n = int(total * SR)
    env = env_adsr(n, attack, 0.5, 0.82, release)
    out = np.zeros((n, 2))
    for note in notes:
        out += supersaw(midi(note), n, voices=voices, detune=0.16) * 0.25
    out = lp(out, cutoff, 2)
    out += lp(out, 700, 1) * 0.4
    return out * env[:, None]


def bass_note(note, dur, cutoff=260, drive=1.5, sub=0.8):
    n = int(dur * SR); t = np.arange(n) / SR
    f = midi(note)
    x = saw(f, n) * 0.55 + square(f, n, duty=0.42) * 0.35 + np.sin(2 * np.pi * f * t) * sub
    x = lp(x, cutoff, 2)
    env = np.minimum(1.0, t / 0.004) * np.exp(-t * 3.2 / max(0.1, dur))
    # subtle filter envelope via blend
    x2 = lp(x, cutoff * 2.6, 2)
    x = x * (1 - np.exp(-t * 14)) + x2 * np.exp(-t * 14) * 0.6
    return np.tanh(x * env * drive)


# ----------------------------------------------------------------------------
# MUSIC TRACKS
# ----------------------------------------------------------------------------
def render_music_neon():
    """Menu theme — 104 BPM, A minor, warm synthwave / future-pop."""
    bpm = 104.0
    beat = 60.0 / bpm
    bars = 32
    loop_s = bars * 4 * beat
    loop_len = int(loop_s * SR)
    total = loop_len + int(5 * SR)
    mix = np.zeros((total, 2))
    chords = [
        ("Am", [57, 60, 64, 67], 33), ("F", [53, 57, 60, 64], 29), ("C", [48, 52, 55, 62], 36), ("G", [55, 59, 62, 67], 31),
        ("Am", [57, 60, 64, 67], 33), ("F", [53, 57, 60, 64], 29), ("Dm", [50, 53, 57, 62], 38), ("E", [52, 56, 59, 64], 40),
    ]
    # sections (bar ranges): intro 0-7, groove 8-15, main 16-23, lift 24-31
    for b in range(bars):
        t0 = b * 4 * beat
        name, notes, root = chords[b % 8]
        sec = b // 8
        # ---- pad
        cutoff = [1300, 1700, 2200, 2600][sec]
        pad = pad_chord(notes, 4 * beat, cutoff=cutoff, attack=0.25 if sec < 3 else 0.12, release=0.7)
        add(mix, pad, t0 * SR, 0.35 if sec > 0 else 0.42)
        # ---- kick & percussion
        if sec >= 1:
            for k in range(4):
                add(mix, kick(punch=0.8, click=0.25), (t0 + k * beat) * SR, 0.68 if k == 0 else 0.6)
            if sec >= 2:
                add(mix, snare(), (t0 + 1 * beat) * SR, 0.36)
                add(mix, clap(), (t0 + 3 * beat) * SR, 0.33)
            # hats: 8ths with offbeat open hats
            for k in range(8):
                if k % 2 == 1 and sec >= 2:
                    add(mix, hat(open_=True), (t0 + k * 0.5 * beat) * SR, 0.22)
                else:
                    add(mix, hat(), (t0 + k * 0.5 * beat) * SR, 0.16)
            if sec == 3:
                for k in range(16):
                    add(mix, hat(dur=0.03), (t0 + k * 0.25 * beat) * SR, 0.07 if k % 2 == 0 else 0.10)
        # ---- bass
        if sec >= 1:
            pattern = [(0, 1.5, 0), (1.5, 0.5, 0), (2, 1.0, 7), (3, 0.5, 0), (3.5, 0.5, 12)]
            for (st, du, iv) in pattern:
                if sec == 1 and st in (2, 3, 3.5):
                    continue
                bn = bass_note(root + iv, du * beat * 0.95, cutoff=220 if sec < 3 else 320, drive=1.4)
                add(mix, bn, (t0 + st * beat) * SR, 0.42)
            if sec == 3:
                add(mix, bass_note(root + 12, 0.45 * beat, cutoff=380, drive=1.2), (t0 + 3.5 * beat) * SR, 0.28)
        # ---- arpeggio
        arp_notes = [notes[0] + 12, notes[1] + 12, notes[2] + 12, notes[3] + 12, notes[2] + 12, notes[1] + 12, notes[3] + 12, notes[2] + 12]
        for k in range(16):
            if sec == 0 and k % 2 == 1 and b < 4:
                continue
            note = arp_notes[k % len(arp_notes)] + (12 if (k % 8) in (3, 7) and sec >= 2 else 0)
            vel = 0.6 + 0.4 * ((k % 4) == 0)
            g = [0.14, 0.20, 0.18, 0.17][sec]
            add(mix, pluck(midi(note), 0.22, "square", cutoff=3000, decay=12), (t0 + k * 0.25 * beat) * SR, g * vel)
        # ---- lead melody (sections 2 & 3)
        if sec >= 2:
            # 4-bar melodic phrase mapped across 2 bars; simple memorable motif
            phrase_bar = b % 4
            motifs = {
                0: [(0, 1.5, 76), (1.5, 0.5, 74), (2, 1.0, 72), (3, 1.0, 74)],
                1: [(0, 1.0, 72), (1, 0.5, 69), (1.5, 0.5, 72), (2, 1.5, 76), (3.5, 0.5, 79)],
                2: [(0, 1.5, 79), (1.5, 0.5, 76), (2, 1.0, 74), (3, 1.0, 76)],
                3: [(0, 1.0, 74), (1, 1.0, 72), (2, 1.5, 69), (3.5, 0.5, 67)],
            }
            if sec == 3 or b >= 18:
                for (st, du, mn) in motifs[phrase_bar]:
                    # transpose melody to current chord root context loosely — keep in A minor scale, shift roots
                    shift = [0, 0, 0, 0, 0, 0, 0, 0][b % 8]
                    n = int(du * beat * SR)
                    env = env_adsr(n, 0.01, 0.12, 0.65, 0.1)
                    f = midi(mn + shift)
                    lead = supersaw(f, n, voices=5, detune=0.11) * 0.5
                    lead = lp(lead, 3200, 2)
                    add(mix, lead * env[:, None], (t0 + st * beat) * SR, 0.38 if sec == 3 else 0.30)
        # ---- fill at section boundaries
        if b in (7, 15, 23, 31):
            for i in range(8):
                add(mix, snare(0.14), (t0 + 4 * beat - 0.6 + i * 0.075) * SR, 0.12 + i * 0.03)
    # add filtered reverb & delay bus (send)
    wet = reverb(mix, 0.20)
    mix = wet[:total]
    # intro swell
    swell = bp(rng.standard_normal(int(4 * beat * SR)), 600, 5000) * np.linspace(0, 1, int(4 * beat * SR)) ** 2 * 0.10
    add(mix, swell, 0, 1.0)
    # fold loop
    out = loop_fold(mix, loop_len)
    # apply gentle sidechain-ish master EQ
    out = hp(out, 28)
    out = out / (np.max(np.abs(out)) + 1e-9) * 0.92
    return out


def render_music_high_voltage():
    """Main match theme — 126 BPM, E minor, driving electro-house."""
    bpm = 126.0
    beat = 60.0 / bpm
    bars = 32
    loop_len = int(bars * 4 * beat * SR)
    total = loop_len + int(5 * SR)
    mix = np.zeros((total, 2))
    # Em | C | G | D  (voicings)
    chords = [
        ("Em", [52, 55, 59, 64], 40), ("C", [48, 52, 55, 60], 36), ("G", [55, 59, 62, 67], 31), ("D", [50, 54, 57, 62], 38),
    ]
    for b in range(bars):
        t0 = b * 4 * beat
        name, notes, root = chords[b % 4]
        sec = b // 8
        # pad / supersaw chords
        cutoff = [1500, 2000, 2800, 3400][sec]
        pad = pad_chord(notes + [notes[0] + 12], 4 * beat, cutoff=cutoff, attack=0.06, release=0.25, voices=5)
        add(mix, pad, t0 * SR, 0.34)
        # sidechain-style pumping: multiply pad? We add pads through a gate-like pumping effect by simple envelope approximation on 8th grid — bake per-eighth pads instead
        # (skip; handled by mix balance)
        # ---- drums
        if sec >= 1:
            for k in range(4):
                add(mix, kick(punch=0.95, click=0.3), (t0 + k * beat) * SR, 0.70)
            if sec >= 2:
                add(mix, clap(), (t0 + 1 * beat) * SR, 0.34)
                add(mix, clap(), (t0 + 3 * beat) * SR, 0.34)
        if sec >= 2:
            for k in range(16):
                pos = k * 0.25 * beat
                if k % 4 == 2:
                    add(mix, hat(open_=True), (t0 + pos) * SR, 0.22)
                elif k % 2 == 1:
                    add(mix, hat(dur=0.045), (t0 + pos) * SR, 0.12)
                else:
                    add(mix, hat(dur=0.035), (t0 + pos) * SR, 0.07)
        elif sec == 1:
            for k in range(8):
                add(mix, hat(), (t0 + k * 0.5 * beat) * SR, 0.13)
        # ---- driving 16th bass (offbeat bass in sec1)
        if sec >= 1:
            rootm = root
            for k in range(16):
                pos = k * 0.25 * beat
                if sec == 1 and k % 2 == 0:
                    continue
                oct_ = 12 if (k % 8 == 6) else 0
                dur = beat * 0.23
                bn = bass_note(rootm + oct_, dur, cutoff=330 + sec * 40, drive=1.7, sub=0.75)
                add(mix, bn, (t0 + pos) * SR, 0.38 if k % 2 else 0.30)
        # ---- offbeat chord stabs
        if sec >= 2:
            for k in range(4):
                stab = pad_chord(notes, beat * 0.28, cutoff=3600, attack=0.004, release=0.12, voices=4)
                add(mix, stab, (t0 + (k + 0.5) * beat) * SR, 0.24)
        # ---- arpeggio 16ths (sections 0,2,3)
        arp_notes = [notes[0] + 12, notes[1] + 12, notes[2] + 12, notes[0] + 24, notes[3] + 12, notes[2] + 12, notes[1] + 24, notes[2] + 12]
        if sec != 1:
            for k in range(16):
                if sec == 0 and k % 2 == 1:
                    continue
                mn = arp_notes[k % 8] + (12 if k % 16 in (7, 15) else 0)
                g = 0.16 if sec == 0 else 0.16
                add(mix, pluck(midi(mn), 0.18, "saw", cutoff=4200, decay=15), (t0 + k * 0.25 * beat) * SR, g)
        # ---- lead melody (sections 2 & 3)
        if sec >= 2:
            # 4-bar phrase: E minor: E5 G5 A5 B5 | A5 G5 E5 D5 | ...
            mel = {
                0: [(0, 0.5, 76), (0.5, 0.5, 79), (1, 1.0, 81), (2, 0.5, 83), (2.5, 0.5, 81), (3, 1.0, 79)],
                1: [(0, 0.75, 76), (0.75, 0.25, 76), (1, 1.0, 79), (2, 0.5, 81), (2.5, 0.5, 83), (3, 1.0, 86)],
                2: [(0, 0.5, 86), (0.5, 0.5, 83), (1, 1.0, 81), (2, 0.5, 79), (2.5, 0.5, 81), (3, 1.0, 83)],
                3: [(0, 0.5, 81), (0.5, 0.5, 79), (1, 0.5, 78), (1.5, 0.5, 76), (2, 1.5, 74), (3.5, 0.5, 76)],
            }[b % 4]
            for (st, du, mn) in mel:
                n = int(du * beat * SR)
                env = env_adsr(n, 0.008, 0.09, 0.7, 0.12)
                lead = supersaw(midi(mn), n, voices=7, detune=0.14) * 0.45
                lead = lp(lead, 4200, 2)
                add(mix, lead * env[:, None], (t0 + st * beat) * SR, 0.34 if sec == 3 else 0.28)
                # octave layer
                add(mix, square(midi(mn - 12), n, duty=0.45) * env * 0.15, (t0 + st * beat) * SR, 0.22)
        # ---- build fills
        if b in (7, 15, 23, 31):
            for i in range(8):
                add(mix, snare(0.14), (t0 + 4 * beat - 0.62 + i * 0.075) * SR, 0.12 + i * 0.035)
    mix = reverb(mix, 0.16)[:total]
    # riser into main sections
    for b in (8, 16, 24):
        n = int(4 * beat * SR)
        riser = hp(rng.standard_normal(n), 700) * np.linspace(0, 1, n) ** 2.5 * 0.16
        add(mix, riser, (b * 4 * beat - 4 * beat) * SR, 1.0)
    for b in (8, 16, 24):
        add(mix, impact(1.3), b * 4 * beat * SR, 0.55)
    out = loop_fold(mix, loop_len)
    out = hp(out, 30)
    out = out / (np.max(np.abs(out)) + 1e-9) * 0.94
    return out


def render_music_final():
    """Finals theme — 132 BPM, D minor, darker electro / arena energy."""
    bpm = 132.0
    beat = 60.0 / bpm
    bars = 32
    loop_len = int(bars * 4 * beat * SR)
    total = loop_len + int(5 * SR)
    mix = np.zeros((total, 2))
    chords = [
        ("Dm", [50, 53, 57, 62], 38), ("Bb", [46, 50, 53, 58], 34), ("F", [53, 57, 60, 65], 41), ("C", [48, 52, 55, 60], 36),
    ]
    for b in range(bars):
        t0 = b * 4 * beat
        name, notes, root = chords[b % 4]
        sec = b // 8
        # dark pad + brass stabs
        pad = pad_chord(notes + [notes[0] + 12], 4 * beat, cutoff=[1400, 1800, 2400, 3000][sec], attack=0.08, release=0.3, voices=7)
        add(mix, pad, t0 * SR, 0.33)
        # kick pattern: four on floor with extra syncopation in sec 3
        if sec >= 1:
            for k in range(4):
                add(mix, kick(punch=1.0, click=0.32, f0=150, f1=44), (t0 + k * beat) * SR, 0.72)
            if sec == 3:
                add(mix, kick(punch=0.8, click=0.25), (t0 + 3.75 * beat) * SR, 0.45)
            if sec >= 2:
                add(mix, snare(), (t0 + 1 * beat) * SR, 0.38)
                add(mix, clap(), (t0 + 3 * beat) * SR, 0.36)
            # hats with 16th drive
            for k in range(8 if sec < 2 else 16):
                step = 0.5 if sec < 2 else 0.25
                pos = k * step * beat
                if sec >= 2 and k % 4 == 2:
                    add(mix, hat(open_=True), (t0 + pos) * SR, 0.21)
                else:
                    add(mix, hat(dur=0.04), (t0 + pos) * SR, 0.10)
        # bass: galloping pattern (8th + two 16ths)
        if sec >= 1:
            steps = [0, 0.5, 0.75, 1.0, 1.5, 1.75, 2.0, 2.5, 2.75, 3.0, 3.5, 3.75]
            for i, st in enumerate(steps):
                oct_ = 12 if st in (2.75, 3.75) else 0
                add(mix, bass_note(root + oct_, beat * 0.22, cutoff=360, drive=1.8, sub=0.85), (t0 + st * beat) * SR, 0.36 if i % 2 == 0 else 0.28)
            if sec == 1:
                add(mix, bass_note(root, beat * 3.7, cutoff=180, drive=1.2), t0 * SR, 0.28)
        # brass stabs on syncopated hits
        if sec >= 2:
            stab_ts = [0.0, 0.75, 1.5, 2.5, 3.0] if sec == 3 else [0.0, 1.5, 2.5]
            for st in stab_ts:
                stab = np.zeros((int(beat * 0.45 * SR), 2))
                n = len(stab)
                for nn in notes + [notes[0] + 12]:
                    stab += supersaw(midi(nn), n, voices=5, detune=0.18) * 0.22
                stab = lp(stab, 3200, 2) + lp(stab, 900, 2) * 0.5
                stab *= exp_env(n, 0.11, attack=0.005)[:, None]
                add(mix, stab, (t0 + st * beat) * SR, 0.42)
        # arpeggio (16th) in all sections with filter opening
        arp_notes = [notes[0] + 12, notes[1] + 12, notes[2] + 12, notes[3] + 12, notes[0] + 24, notes[3] + 12, notes[2] + 12, notes[1] + 12]
        for k in range(16):
            mn = arp_notes[k % 8]
            cutoff = 1800 + 180 * (b % 8) + sec * 250
            add(mix, pluck(midi(mn), 0.16, "saw", cutoff=cutoff, decay=18), (t0 + k * 0.25 * beat) * SR, 0.17)
        # lead motif section 3 and half of 2
        if sec >= 2 and (sec == 3 or b % 8 >= 4):
            mel = {
                0: [(0, 0.75, 74), (0.75, 0.25, 74), (1, 0.5, 77), (1.5, 0.5, 79), (2, 1.0, 81), (3, 0.5, 79), (3.5, 0.5, 77)],
                1: [(0, 0.75, 77), (0.75, 0.25, 77), (1, 0.5, 74), (1.5, 0.5, 72), (2, 1.0, 74), (3, 1.0, 77)],
                2: [(0, 0.5, 81), (0.5, 0.5, 84), (1, 1.0, 81), (2, 0.5, 79), (2.5, 0.5, 77), (3, 1.0, 79)],
                3: [(0, 0.5, 76), (0.5, 0.5, 79), (1, 1.0, 84), (2, 0.5, 81), (2.5, 0.5, 79), (3, 0.5, 76), (3.5, 0.5, 72)],
            }[b % 4]
            for (st, du, mn) in mel:
                n = int(du * beat * SR)
                env = env_adsr(n, 0.006, 0.08, 0.72, 0.1)
                lead = supersaw(midi(mn), n, voices=7, detune=0.15) * 0.45
                lead = lp(lead, 4800, 2)
                add(mix, lead * env[:, None], (t0 + st * beat) * SR, 0.33)
                add(mix, square(midi(mn - 12), n, duty=0.4) * env * 0.5, (t0 + st * beat) * SR, 0.12)
        if b in (7, 15, 23, 31):
            for i in range(12):
                add(mix, snare(0.12), (t0 + 4 * beat - 0.7 + i * 0.058) * SR, 0.10 + i * 0.028)
    mix = reverb(mix, 0.18)[:total]
    for b in (8, 16, 24):
        n = int(4 * beat * SR)
        riser = hp(rng.standard_normal(n), 600) * np.linspace(0, 1, n) ** 2.6 * 0.17
        add(mix, riser, (b * 4 * beat - 4 * beat) * SR, 1.0)
        add(mix, impact(1.4), b * 4 * beat * SR, 0.55)
    out = loop_fold(mix, loop_len)
    out = hp(out, 30)
    out = out / (np.max(np.abs(out)) + 1e-9) * 0.94
    return out


def render_stingers():
    # victory fanfare
    dur = 5.5
    n = int(dur * SR)
    mix = np.zeros((n, 2))
    notes = [(0.0, 0.18, 62), (0.16, 0.18, 66), (0.32, 0.18, 69), (0.48, 0.5, 74), (1.0, 0.22, 69), (1.22, 0.22, 74), (1.45, 1.8, 78)]
    for (st, du, mn) in notes:
        nn = int(du * SR)
        env = env_adsr(nn, 0.008, 0.15, 0.75, min(0.25, du * 0.5))
        br = supersaw(midi(mn), nn, voices=5, detune=0.14) * 0.4 + supersaw(midi(mn - 12), nn, voices=2, detune=0.05) * 0.2
        br = lp(br, 4200, 2)
        add(mix, br * env[:, None], st * SR, 0.8)
    # final chord
    ch = pad_chord([62, 66, 69, 74, 78], 1.6, cutoff=3800, attack=0.02, release=0.8, voices=5) * 0.5
    add(mix, ch, 1.45 * SR, 0.9)
    for k, st in enumerate([0.0, 0.16, 0.32, 0.48, 1.0, 1.22, 1.45]):
        add(mix, kick(0.35, 150, 50), st * SR, 0.5)
        add(mix, clap(), st * SR, 0.25)
    add(mix, impact(1.8), 1.45 * SR, 0.7)
    mix = reverb(mix, 0.25)[:n]
    mix = hp(mix, 30)
    return mix / (np.max(np.abs(mix)) + 1e-9) * 0.92


def render_defeat():
    dur = 4.5
    n = int(dur * SR)
    mix = np.zeros((n, 2))
    for i, (st, du, mn) in enumerate([(0.0, 0.5, 69), (0.45, 0.5, 65), (0.9, 0.5, 62), (1.35, 2.2, 57)]):
        nn = int(du * SR)
        env = env_adsr(nn, 0.02, 0.2, 0.6, 0.4)
        x = lp(supersaw(midi(mn), nn, voices=5, detune=0.15) * 0.5, 1400 + i * 200, 2)
        add(mix, x * env[:, None], st * SR, 0.8)
    add(mix, impact(1.5), 0.0, 0.35)
    mix = reverb(mix, 0.28)[:n]
    return mix / (np.max(np.abs(mix)) + 1e-9) * 0.85


# ----------------------------------------------------------------------------
# SFX
# ----------------------------------------------------------------------------
def sfx_paddle(seed=0, strength=1.0):
    r = np.random.default_rng(100 + seed)
    dur = 0.22; n = int(dur * SR); t = np.arange(n) / SR
    f0 = 1180 * (1 + 0.06 * seed)
    body = np.sin(2 * np.pi * (f0 * t - 2600 * t * t)) * np.exp(-t * 95)
    body2 = np.sin(2 * np.pi * (f0 * 2.02 * t)) * np.exp(-t * 160) * 0.45
    thump = np.sin(2 * np.pi * (220 * t - 300 * t * t)) * np.exp(-t * 55) * 0.6
    click = hp(r.standard_normal(n), 2800) * np.exp(-t * 520) * 0.55
    x = body + body2 + thump + click
    x = np.tanh(x * 1.3) * np.exp(-t * 14)
    return x * strength


def sfx_table(seed=0):
    r = np.random.default_rng(200 + seed)
    dur = 0.26; n = int(dur * SR); t = np.arange(n) / SR
    f0 = 640 * (1 + 0.05 * seed)
    body = np.sin(2 * np.pi * (f0 * t - 900 * t * t)) * np.exp(-t * 62)
    body2 = np.sin(2 * np.pi * (f0 * 2.45 * t)) * np.exp(-t * 130) * 0.35
    lowth = np.sin(2 * np.pi * (150 * t - 150 * t * t)) * np.exp(-t * 48) * 0.45
    click = bp(r.standard_normal(n), 1500, 4500) * np.exp(-t * 400) * 0.5
    x = body + body2 + lowth + click
    x = np.tanh(x * 1.25) * np.exp(-t * 12)
    return x


def sfx_smash():
    dur = 0.7; n = int(dur * SR); t = np.arange(n) / SR
    r = np.random.default_rng(303)
    p = np.zeros(n); p[: int(0.22 * SR)] += sfx_paddle(1, 1.3)
    boom = np.sin(2 * np.pi * (72 * t + 110 * (1 - np.exp(-t * 30)) / 30)) * np.exp(-t * 9) * 1.2
    crack = bp(r.standard_normal(n), 900, 6000) * np.exp(-t * 34) * 0.7
    x = p * 1.1 + boom + crack
    x = np.tanh(x * 1.4)
    return x


def sfx_whoosh(seed=0, dur=0.32, lo=350, hi=2600, strength=1.0):
    r = np.random.default_rng(400 + seed)
    n = int(dur * SR); t = np.arange(n) / SR
    noise = r.standard_normal(n)
    env = np.sin(np.pi * np.clip(t / dur, 0, 1)) ** 1.8
    # sweep approximated by mixing 3 bandpasses weighted over time
    a = bp(noise, lo, lo * 3) * np.clip(1 - t / dur * 1.4, 0, 1)
    b = bp(noise, lo * 2, hi) * np.exp(-((t / dur - 0.55) ** 2) / 0.035)
    c = bp(noise, hi, hi * 2.2) * np.clip((t / dur - 0.35) * 1.8, 0, 1) * np.clip(1.2 - t / dur, 0, 1)
    x = (a * 0.7 + b * 1.0 + c * 0.6) * env
    return x / (np.max(np.abs(x)) + 1e-9) * 0.75 * strength


def sfx_net():
    dur = 0.35; n = int(dur * SR); t = np.arange(n) / SR
    r = np.random.default_rng(410)
    nz = bp(r.standard_normal(n), 300, 1900) * np.exp(-t * 13) * 0.8
    thud = np.sin(2 * np.pi * (140 * t - 140 * t * t)) * np.exp(-t * 24) * 0.8
    click = bp(r.standard_normal(n), 1800, 5000) * np.exp(-t * 220) * 0.3
    return np.tanh((nz + thud + click) * 1.2)


def sfx_floor():
    dur = 0.2; n = int(dur * SR); t = np.arange(n) / SR
    r = np.random.default_rng(420)
    body = np.sin(2 * np.pi * (260 * t - 300 * t * t)) * np.exp(-t * 42)
    click = bp(r.standard_normal(n), 500, 2500) * np.exp(-t * 160) * 0.4
    return np.tanh((body + click) * 1.2)


def sfx_ui(kind="click"):
    if kind == "hover":
        n = int(0.06 * SR); t = np.arange(n) / SR
        return np.sin(2 * np.pi * 1400 * t) * np.exp(-t * 90) * 0.4
    if kind == "click":
        n = int(0.12 * SR); t = np.arange(n) / SR
        x = np.sin(2 * np.pi * (900 * t + 500 * t * t)) * np.exp(-t * 90) + np.sin(2 * np.pi * 2100 * t) * np.exp(-t * 180) * 0.35
        return np.tanh(x * 1.4) * 0.7
    if kind == "back":
        n = int(0.16 * SR); t = np.arange(n) / SR
        f = 760 - 380 * t / 0.16
        x = np.sin(2 * np.pi * np.cumsum(np.maximum(f, 100)) / SR) * np.exp(-t * 28)
        return x * 0.65
    if kind == "confirm":
        mix = np.zeros(int(0.5 * SR)); t = np.arange(len(mix)) / SR
        for i, (st, mn) in enumerate([(0.0, 76), (0.07, 81), (0.14, 88)]):
            n = int(0.35 * SR); tt = np.arange(n) / SR
            s = (np.sin(2 * np.pi * midi(mn) * tt) + 0.4 * np.sin(2 * np.pi * midi(mn + 12) * tt)) * np.exp(-tt * 16) * 0.5
            k = int(st * SR)
            mix[k:k + n] += s
        return np.tanh(mix * 1.1) * 0.75
    if kind == "coin":
        mix = np.zeros(int(0.5 * SR))
        for st, mn in [(0.0, 88), (0.06, 93)]:
            n = int(0.4 * SR); tt = np.arange(n) / SR
            s = (np.sin(2 * np.pi * midi(mn) * tt) + 0.3 * np.sin(2 * np.pi * midi(mn + 7) * tt)) * np.exp(-tt * 14) * 0.5
            k = int(st * SR); mix[k:k + n] += s
        return mix * 0.8
    if kind == "powerup":
        n = int(1.1 * SR); t = np.arange(n) / SR
        f = 180 * 2 ** (t * 2.4)
        x = (tri(1.0, n) * 0)  # placeholder for shape
        ph = 2 * np.pi * np.cumsum(f) / SR
        x = np.sin(ph) * 0.5 + saw(1, n) * 0
        sw = saw(220 * 2 ** (t * 2.2), n) * 0.25
        sw = lp(sw, 4200)
        env = np.clip(t / 0.8, 0, 1) ** 1.6 * np.clip((1.1 - t) / 0.2, 0, 1)
        nz = hp(rng.standard_normal(n), 1000) * env * 0.25
        return np.tanh((x * 0.5 + sw + nz) * env * 1.2)
    return np.zeros(100)


def sfx_point(win=True):
    dur = 1.4; n = int(dur * SR)
    mix = np.zeros(n); t = np.arange(n) / SR
    notes = [76, 81, 88] if win else [72, 68, 64]
    for i, mn in enumerate(notes):
        st = int(i * 0.09 * SR); nn = int(0.6 * SR); tt = np.arange(nn) / SR
        s = (tri(midi(mn), nn) * 0.55 + np.sin(2 * np.pi * midi(mn) * tt) * 0.45) * np.exp(-tt * 8)
        k = st; e = min(n, k + nn); mix[k:e] += s[: e - k]
    if win:
        # sparkle
        for i in range(6):
            st = int((0.25 + i * 0.045) * SR); nn = int(0.2 * SR); tt = np.arange(nn) / SR
            mn = [88, 93, 95, 100, 95, 105][i]
            mix[st:st + nn] += np.sin(2 * np.pi * midi(mn) * tt) * np.exp(-tt * 25) * 0.22
    mix = reverb(np.stack([mix, mix], axis=1), 0.2)[:n]
    return mix / (np.max(np.abs(mix)) + 1e-9) * 0.8


def sfx_crowd_cheer(dur=3.2, intensity=1.0, seed=7):
    r = np.random.default_rng(seed)
    n = int(dur * SR); t = np.arange(n) / SR
    # layered noise bands for roar
    out = np.zeros((n, 2))
    for c in range(2):
        nz = r.standard_normal(n)
        roar = bp(nz, 350, 3200, 2)
        hi_n = bp(r.standard_normal(n), 2500, 6500, 2)
        env = np.clip(t / 0.25, 0, 1) * np.exp(-np.maximum(0, t - 0.9) * 1.35)
        wobble = 0.78 + 0.22 * np.sin(2 * np.pi * (1.7 + 0.5 * c) * t + 0.4) * np.sin(2 * np.pi * 0.6 * t)
        out[:, c] = (roar * 0.8 + hi_n * 0.35) * env * wobble
        # claps
        claps = np.zeros(n)
        for k in range(int(dur * 26 * intensity)):
            pos = int(r.uniform(0.1, dur * 0.82) * SR)
            cl = int(0.02 * SR)
            if pos + cl < n:
                claps[pos:pos + cl] += bp(r.standard_normal(cl), 900, 4000) * np.exp(-np.arange(cl) / SR * 180) * r.uniform(0.2, 1.0)
        out[:, c] += claps * 0.5
        # whistles
        for k in range(int(1 + 2 * intensity)):
            pos = r.uniform(0.2, dur * 0.5)
            wl = r.uniform(0.25, 0.5); wn = int(wl * SR); tt = np.arange(wn) / SR
            fw = r.uniform(1900, 2700) * (1 + 0.25 * np.sin(np.pi * tt / wl))
            wh = np.sin(2 * np.pi * np.cumsum(fw) / SR) * np.sin(np.pi * tt / wl) ** 2 * 0.10
            k0 = int(pos * SR)
            if k0 + wn < n:
                out[k0:k0 + wn, c] += wh
    out = reverb(out, 0.18)[:n]
    out *= intensity
    return out / (np.max(np.abs(out)) + 1e-9) * 0.85


def sfx_crowd_bed(dur=16.0, seed=11):
    r = np.random.default_rng(seed)
    n = int(dur * SR)
    out = np.zeros((n, 2))
    for c in range(2):
        nz = bp(r.standard_normal(n), 250, 2400, 2)
        slow = 0.6 + 0.25 * np.sin(2 * np.pi * 0.11 * np.arange(n) / SR + c) + 0.15 * np.sin(2 * np.pi * 0.31 * np.arange(n) / SR + 1.3 * c)
        out[:, c] = nz * slow
    # smooth loop crossfade edges
    fade = int(0.6 * SR)
    out[:fade] *= np.linspace(0, 1, fade)[:, None]
    out[-fade:] *= np.linspace(1, 0, fade)[:, None]
    out = lp(out, 4000)
    return out / (np.max(np.abs(out)) + 1e-9) * 0.45


def sfx_city_bed(dur=16.0, seed=21):
    r = np.random.default_rng(seed)
    n = int(dur * SR); t = np.arange(n) / SR
    out = np.zeros((n, 2))
    for c in range(2):
        hum = bp(r.standard_normal(n), 40, 320, 2) * 0.7
        air = bp(r.standard_normal(n), 500, 2400, 1) * (0.25 + 0.1 * np.sin(2 * np.pi * 0.07 * t + c))
        pad = (np.sin(2 * np.pi * 55 * t) + 0.5 * np.sin(2 * np.pi * 82.4 * t)) * 0.12 * (0.7 + 0.3 * np.sin(2 * np.pi * 0.09 * t + c))
        out[:, c] = hum + air + pad
    fade = int(0.6 * SR)
    out[:fade] *= np.linspace(0, 1, fade)[:, None]
    out[-fade:] *= np.linspace(1, 0, fade)[:, None]
    out = lp(out, 3200)
    return out / (np.max(np.abs(out)) + 1e-9) * 0.45


def sfx_ocean_bed(dur=16.0, seed=31):
    r = np.random.default_rng(seed)
    n = int(dur * SR); t = np.arange(n) / SR
    out = np.zeros((n, 2))
    # 2 wave cycles per 16s loop
    wave = (0.5 - 0.5 * np.cos(2 * np.pi * (t / 8.0))) ** 1.6
    wave2 = (0.5 - 0.5 * np.cos(2 * np.pi * (t / 8.0 + 0.28))) ** 2.2
    for c in range(2):
        nz = r.standard_normal(n)
        surf = bp(nz, 180, 2400 + c * 400, 2) * wave * 0.75 + bp(r.standard_normal(n), 2500, 6500, 1) * wave2 * 0.35
        out[:, c] = surf + bp(r.standard_normal(n), 60, 400, 1) * 0.2
    fade = int(0.5 * SR)
    out[:fade] *= np.linspace(0, 1, fade)[:, None]
    out[-fade:] *= np.linspace(1, 0, fade)[:, None]
    out = lp(out, 7000)
    return out / (np.max(np.abs(out)) + 1e-9) * 0.5


def sfx_arena_hum(dur=16.0, seed=41):
    r = np.random.default_rng(seed)
    n = int(dur * SR); t = np.arange(n) / SR
    out = np.zeros((n, 2))
    for c in range(2):
        x = bp(r.standard_normal(n), 120, 900, 1) * 0.5 + np.sin(2 * np.pi * 60 * t + c * 0.3) * 0.25 + np.sin(2 * np.pi * 120 * t) * 0.1
        x *= 0.8 + 0.2 * np.sin(2 * np.pi * 0.13 * t + c)
        out[:, c] = x
    fade = int(0.5 * SR)
    out[:fade] *= np.linspace(0, 1, fade)[:, None]
    out[-fade:] *= np.linspace(1, 0, fade)[:, None]
    out = lp(out, 2400)
    return out / (np.max(np.abs(out)) + 1e-9) * 0.42


def main():
    def save_music(name, data):
        wav = write_wav(name + ".wav", data, stereo=True)
        wav_to_ogg(wav, os.path.join(OUT, name + ".ogg"), q=5)
        print("MUSIC", name, round(len(data) / SR, 1), "s")

    print("Rendering music...")
    save_music("music_menu", render_music_neon())
    save_music("music_match_a", render_music_high_voltage())
    save_music("music_match_b", render_music_final())
    save_music("music_victory", render_stingers())
    save_music("music_defeat", render_defeat())

    print("Rendering SFX...")
    for i in range(4):
        write_wav(f"paddle_{i}.wav", sfx_paddle(i), stereo=False)
        write_wav(f"table_{i}.wav", sfx_table(i), stereo=False)
    write_wav("smash.wav", sfx_smash(), stereo=False)
    for i in range(3):
        write_wav(f"swing_{i}.wav", sfx_whoosh(i), stereo=False)
    write_wav("swing_serve.wav", sfx_whoosh(9, dur=0.26, lo=500, hi=3200, strength=0.7), stereo=False)
    write_wav("net_hit.wav", sfx_net(), stereo=False)
    write_wav("floor_bounce.wav", sfx_floor(), stereo=False)
    for k in ("hover", "click", "back", "confirm", "coin", "powerup"):
        write_wav(f"ui_{k}.wav", sfx_ui(k), stereo=False)
    write_wav("point_win.wav", sfx_point(True), stereo=True)
    write_wav("point_lose.wav", sfx_point(False), stereo=True)
    write_wav("crowd_cheer.wav", sfx_crowd_cheer(3.2, 1.0, 7), stereo=True)
    write_wav("crowd_cheer_big.wav", sfx_crowd_cheer(5.0, 1.35, 9), stereo=True)
    write_wav("crowd_aww.wav", sfx_crowd_cheer(1.8, 0.35, 15).mean(axis=1, keepdims=True), stereo=False)

    for name, fn in [("amb_city", sfx_city_bed), ("amb_ocean", sfx_ocean_bed), ("amb_arena", sfx_arena_hum)]:
        wav = write_wav(name + ".wav", fn(), stereo=True)
        wav_to_ogg(wav, os.path.join(OUT, name + ".ogg"), q=4)
        print("AMB", name)


if __name__ == "__main__":
    main()
