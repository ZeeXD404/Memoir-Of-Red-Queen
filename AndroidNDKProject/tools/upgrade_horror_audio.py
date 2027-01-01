#!/usr/bin/env python3
"""
Upgrades horror audio SFX & Sintya vocalizations using Rosenberg glottal pulse synthesis,
cascade 4-formant vocal tract biquad filters, friction stick-slip physics, and Schroeder corridor reverb.
"""
import math
import os
import random
import struct
import wave

SR = 44100


def biquad_bandpass(samples, freq, q):
    w0 = 2.0 * math.pi * freq / SR
    alpha = math.sin(w0) / (2.0 * max(q, 0.5))
    b0 = alpha
    b1 = 0.0
    b2 = -alpha
    a0 = 1.0 + alpha
    a1 = -2.0 * math.cos(w0)
    a2 = 1.0 - alpha

    nb0, nb1, nb2 = b0 / a0, b1 / a0, b2 / a0
    na1, na2 = a1 / a0, a2 / a0

    x1 = x2 = y1 = y2 = 0.0
    out = [0.0] * len(samples)
    for i, x in enumerate(samples):
        y = nb0 * x + nb1 * x1 + nb2 * x2 - na1 * y1 - na2 * y2
        x2, x1 = x1, x
        y2, y1 = y1, y
        out[i] = y
    return out


def schroeder_reverb(samples, wet=0.38):
    comb_delays = [int(SR * d) for d in (0.043, 0.059, 0.073, 0.089)]
    comb_gains = [0.76, 0.72, 0.69, 0.64]
    n = len(samples)
    tail = [0.0] * n
    for d, g in zip(comb_delays, comb_gains):
        buf = [0.0] * d
        lp = 0.0
        idx = 0
        for i in range(n):
            y = buf[idx]
            lp = 0.65 * y + 0.35 * lp  # Air damping
            buf[idx] = samples[i] + lp * g
            tail[i] += y * 0.28
            idx = (idx + 1) % d

    # Two series allpass diffusers
    for d in (int(SR * 0.0051), int(SR * 0.0017)):
        buf = [0.0] * d
        idx = 0
        g = 0.5
        for i in range(n):
            v = buf[idx]
            inp = tail[i]
            out = -g * inp + v
            buf[idx] = inp + g * out
            tail[i] = out
            idx = (idx + 1) % d

    return [samples[i] * (1.0 - wet) + tail[i] * wet for i in range(n)]


def write_wav(path, samples):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    peak = max((abs(s) for s in samples), default=1.0)
    scale = 0.88 / max(peak, 1e-5)
    pcm = bytearray()
    for s in samples:
        v = max(-32767, min(32767, int(s * scale * 32767.0)))
        pcm.extend(struct.pack("<h", v))
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(bytes(pcm))


def rosenberg_glottal(phase):
    tp = 0.40
    tn = 0.16
    if phase < tp:
        return 0.5 * (1.0 - math.cos(math.pi * phase / tp))
    if phase < tp + tn:
        return math.cos(math.pi * (phase - tp) / (2.0 * tn))
    return 0.0


def build_sintya_laugh(path):
    dur = 2.6
    n = int(SR * dur)
    rng = random.Random(42)
    raw = [0.0] * n
    # 5 uneven haunting laugh syllables ("ha.. ha. ha.. ha-ha")
    bursts = [(0.10, 0.24, 385.0), (0.48, 0.20, 355.0), (0.82, 0.19, 325.0), (1.14, 0.17, 290.0), (1.42, 0.28, 250.0)]
    phase = 0.0
    for start_t, length_t, f0_base in bursts:
        i0 = int(start_t * SR)
        ilen = int(length_t * SR)
        for k in range(ilen):
            i = i0 + k
            if i >= n:
                break
            u = k / float(ilen)
            env = math.sin(math.pi * u) ** 0.85
            vib = 1.0 + 0.03 * math.sin(2.0 * math.pi * 6.5 * (k / float(SR)))
            f0 = f0_base * (1.06 - 0.18 * u) * vib
            phase = (phase + f0 / SR) % 1.0
            gl = rosenberg_glottal(phase) - rosenberg_glottal((phase - 0.02) % 1.0)
            aspiration = (rng.random() * 2.0 - 1.0) * 0.22
            raw[i] += (gl * 1.15 + aspiration) * env

    # Female vocal /a/ formants + eerie corridor resonance
    f1 = biquad_bandpass(raw, 780.0, 7.5)
    f2 = biquad_bandpass(raw, 1280.0, 10.0)
    f3 = biquad_bandpass(raw, 2750.0, 14.0)
    mixed = [f1[i] * 0.55 + f2[i] * 0.35 + f3[i] * 0.18 for i in range(n)]
    wet = schroeder_reverb(mixed, wet=0.48)
    write_wav(path, wet)


def build_sintya_breath(path):
    dur = 1.5
    n = int(SR * dur)
    rng = random.Random(108)
    raw = [0.0] * n
    for i in range(n):
        t = i / float(SR)
        # Sharp gasp intake -> strained exhale snarl
        env = math.sin(math.pi * min(1.0, t / 0.35)) * 0.65 if t < 0.35 else math.sin(math.pi * (t - 0.35) / 1.15)
        rasp = math.sin(2.0 * math.pi * 138.0 * t + 1.8 * math.sin(2.0 * math.pi * 31.0 * t)) * 0.28
        air = (rng.random() * 2.0 - 1.0)
        raw[i] = (air * 0.85 + rasp) * max(0.0, env)

    f1 = biquad_bandpass(raw, 620.0, 4.0)
    f2 = biquad_bandpass(raw, 1650.0, 5.5)
    f3 = biquad_bandpass(raw, 3400.0, 6.0)
    mixed = [f1[i] * 0.45 + f2[i] * 0.42 + f3[i] * 0.28 for i in range(n)]
    write_wav(path, schroeder_reverb(mixed, wet=0.30))


def build_door_creak(path):
    dur = 1.35
    n = int(SR * dur)
    rng = random.Random(7)
    raw = [0.0] * n
    # Stick-slip hinge friction pulses slowing down
    t = 0.05
    while t < dur - 0.15:
        rate = 28.0 + 22.0 * math.sin(t * 4.5)
        idx = int(t * SR)
        for k in range(min(320, n - idx)):
            decay = math.exp(-k / 95.0)
            raw[idx + k] += (math.sin(k * 0.22) + 0.5 * math.sin(k * 0.57) + (rng.random() - 0.5) * 0.4) * decay
        t += 1.0 / max(rate, 12.0)

    r1 = biquad_bandpass(raw, 340.0, 8.0)
    r2 = biquad_bandpass(raw, 890.0, 12.0)
    r3 = biquad_bandpass(raw, 1740.0, 10.0)
    mixed = [r1[i] * 0.5 + r2[i] * 0.45 + r3[i] * 0.22 for i in range(n)]
    write_wav(path, schroeder_reverb(mixed, wet=0.34))


def main():
    base = "AndroidNDKProject/app/src/main/assets/Audio"
    build_sintya_laugh(os.path.join(base, "Voice/sintya_laugh_echo.wav"))
    build_sintya_breath(os.path.join(base, "Voice/sintya_aggressive_breath.wav"))
    build_door_creak(os.path.join(base, "SFX/door_creak.wav"))
    print("Upgraded physical-modeling horror audio assets cleanly.")


if __name__ == "__main__":
    main()
