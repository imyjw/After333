#!/usr/bin/env python3
"""A-413 rifle burst sound candidates timed to the original bullet VFX (6 rounds, 1/24 s apart).

The first round leaves the muzzle on Attack frame 1 (1/12 s), so every candidate puts its first gunshot
at 1/12 s and the next five 1/24 s apart (last at ~0.29 s), matching the 5-frame Attack clip.

  synth      procedural: per shot a band-passed noise crack, short pitch-dropping thump, low-passed body,
             bolt click, short room tail. Small per-shot variation. (A casing tinkle after the burst was
             removed on user request, 2026-11-23.)
  resampled  the user's recording (TempBuild/A413Audio/A-413_recording_trimmed.wav): its first shot repeated at the
             faster interval, the last shot keeps the recording's natural tail.

  py Tools/Audio/A413RifleBurst/a413_rifle_burst.py [out_dir]

Default out_dir: TempBuild/A413Audio (48 kHz stereo 16-bit WAV). Never writes into Assets/.
The game uses RifleBurst_synth.wav, copied to Resources/Project333/Units/A-413/Audio/RifleBurst.wav.
"""
import os
import sys

import numpy as np
import soundfile as sf
from scipy.signal import butter, sosfilt

SR = 48000
FIRST = 1 / 12
INTERVAL = 1 / 24
ROUNDS = 6
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
# The user's recording, trimmed (first shot at 1/12 s). Resources/.../A413/Audio/RifleBurst.wav now holds the
# chosen synth candidate (2026-11-23), so the recording is kept beside the outputs.
RECORDING = os.path.join(ROOT, "TempBuild", "A413Audio", "A-413_recording_trimmed.wav")


def band(x, lo=None, hi=None, order=2):
    if lo and hi:
        sos = butter(order, [lo, hi], btype="bandpass", fs=SR, output="sos")
    elif lo:
        sos = butter(order, lo, btype="highpass", fs=SR, output="sos")
    else:
        sos = butter(order, hi, btype="lowpass", fs=SR, output="sos")
    return sosfilt(sos, x)


def shot(rng, gain=1.0, pitch=1.0):
    n = int(.42 * SR)
    t = np.arange(n) / SR
    attack = np.clip(t / .0008, 0, 1)
    noise = rng.standard_normal(n)
    crack = band(noise, 1400, 7500) * np.exp(-t / .006) * 2.2
    body = band(noise, hi=1100) * np.exp(-t / .014) * .9
    f = (70 + 110 * np.exp(-t / .012)) * pitch
    thump = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / .020) * .8
    click = np.zeros(n)
    c0 = int(.013 * SR)
    click[c0:c0 + int(.002 * SR)] = band(rng.standard_normal(int(.002 * SR)), lo=2500) * .5
    tail = band(rng.standard_normal(n), hi=2200) * np.exp(-t / .09) * .10
    return (crack + body + thump + click + tail) * attack * gain, tail * attack * gain


def master(left, right, length):
    stereo = np.stack([left[:length], right[:length]], axis=1)
    stereo = np.tanh(stereo * .8) / np.tanh(.8)
    fade = int(.04 * SR)
    stereo[-fade:] *= np.linspace(1, 0, fade)[:, None]
    return stereo / np.abs(stereo).max() * .89


def synth():
    rng = np.random.default_rng(413)
    length = int(.80 * SR)
    left, right = np.zeros(length + SR), np.zeros(length + SR)
    for i in range(ROUNDS):
        s, tail = shot(rng, gain=rng.uniform(.86, 1.0), pitch=rng.uniform(.94, 1.06))
        i0 = int(round((FIRST + i * INTERVAL) * SR))
        left[i0:i0 + len(s)] += s
        right[i0:i0 + len(s)] += s - tail + np.roll(tail, int(.007 * SR))   # slightly wider room tail
    return master(left, right, length)


def resampled():
    rec, sr = sf.read(RECORDING)
    assert sr == SR, sr
    if rec.ndim == 1:
        rec = np.stack([rec, rec], axis=1)
    # RifleBurst.wav: shot onsets at 0.084, 0.167, 0.260, 0.358, 0.458, 0.541 s
    one = rec[int(.078 * SR):int(.160 * SR)].copy()
    fade = int(.025 * SR)
    one[-fade:] *= np.linspace(1, 0, fade)[:, None]
    last = rec[int(.535 * SR):].copy()
    length = int(.80 * SR)
    out = np.zeros((length + SR, 2))
    rng = np.random.default_rng(7)
    for i in range(ROUNDS):
        i0 = int(round((FIRST + i * INTERVAL - .006) * SR))
        piece = last if i == ROUNDS - 1 else one * rng.uniform(.85, 1.0)
        out[i0:i0 + len(piece)] += piece[:len(out) - i0]
    return master(out[:, 0], out[:, 1], length)


def onsets(x):
    m = np.abs(x).max(axis=1)
    w = int(SR * .003)
    env = np.convolve(m, np.ones(w) / w, mode="same")
    thr = .3 * env.max()
    found, last = [], -SR
    for i in range(1, len(env)):
        if env[i] > thr >= env[i - 1] and i - last > SR * .025:
            found.append(round(i / SR, 3))
            last = i
    return found


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "TempBuild", "A413Audio")
    os.makedirs(dst, exist_ok=True)
    for name, audio in (("RifleBurst_synth", synth()), ("RifleBurst_resampled", resampled())):
        path = os.path.join(dst, name + ".wav")
        sf.write(path, audio, SR, subtype="PCM_16")
        print(name, round(len(audio) / SR, 3), "s, onsets", onsets(audio))
    print("target onsets", [round(FIRST + i * INTERVAL, 3) for i in range(ROUNDS)])


if __name__ == "__main__":
    main()
