#!/usr/bin/env python3
"""Tank main-gun firing sound, timed to the Tank Attack animation.

The shell leaves the muzzle on Attack frame 1 (1/12 s), so the blast transient sits at 1/12 s and the clip is
played when the Attack animation starts. Layers: band-passed noise crack, low-passed blast body, a deep
pitch-dropping boom, a long low rumble, and two soft late echoes for an open-field feel. No impact/explosion
layer: impacts use the shared UnitHit sound (AGENTS.md), so this is the firing sound only.

  py Tools/Audio/TankCannon/tank_cannon_sound.py [out_dir]

Default out_dir: TempBuild/TankAudio (48 kHz stereo 16-bit WAV). Never writes into Assets/.
The game uses CannonFire.wav, copied to Resources/Project333/Units/Tank/Audio/CannonFire.wav.
"""
import os
import sys

import numpy as np
import soundfile as sf
from scipy.signal import butter, sosfilt

SR = 48000
BLAST_AT = 1 / 12
LENGTH = 1.4
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))


def band(x, lo=None, hi=None, order=2):
    if lo and hi:
        sos = butter(order, [lo, hi], btype="bandpass", fs=SR, output="sos")
    elif lo:
        sos = butter(order, lo, btype="highpass", fs=SR, output="sos")
    else:
        sos = butter(order, hi, btype="lowpass", fs=SR, output="sos")
    return sosfilt(sos, x)


def cannon(rng):
    n = int((LENGTH - BLAST_AT) * SR)
    t = np.arange(n) / SR
    attack = np.clip(t / .0015, 0, 1)
    noise = rng.standard_normal(n)
    crack = band(noise, 700, 6000) * np.exp(-t / .010) * 2.2
    body = band(noise, hi=650) * np.exp(-t / .05) * 1.6
    f = 36 + 70 * np.exp(-t / .05)
    boom = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / .15) * 1.1
    rumble = band(rng.standard_normal(n), hi=260) * np.exp(-t / .40) * .45
    dry = (crack + body + boom + rumble) * attack
    wet = band(dry, hi=900)
    out = dry.copy()
    for delay, gain in ((.19, .22), (.41, .10)):
        d = int(delay * SR)
        out[d:] += wet[:n - d] * gain
    return out, rumble * attack


def render():
    rng = np.random.default_rng(80)
    mono, rumble = cannon(rng)
    left = mono
    right = mono - rumble + np.roll(rumble, int(.011 * SR))   # wider rumble tail
    pad = int(BLAST_AT * SR)
    stereo = np.zeros((int(LENGTH * SR), 2))
    stereo[pad:pad + len(left), 0] = left[:len(stereo) - pad]
    stereo[pad:pad + len(right), 1] = right[:len(stereo) - pad]
    stereo = np.tanh(stereo * 1.1) / np.tanh(1.1)
    fade = int(.15 * SR)
    stereo[-fade:] *= np.linspace(1, 0, fade)[:, None] ** 2
    return stereo / np.abs(stereo).max() * .89


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "TempBuild", "TankAudio")
    os.makedirs(dst, exist_ok=True)
    audio = render()
    path = os.path.join(dst, "CannonFire.wav")
    sf.write(path, audio, SR, subtype="PCM_16")
    m = np.abs(audio).max(axis=1)
    onset = int(np.argmax(m > .3 * m.max()))
    print("CannonFire", round(len(audio) / SR, 3), "s, blast onset", round(onset / SR, 3), "s (target", round(BLAST_AT, 3), ")")


if __name__ == "__main__":
    main()
