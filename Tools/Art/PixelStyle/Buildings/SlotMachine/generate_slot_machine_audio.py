#!/usr/bin/env python3
"""Synthesize Slot Machine SFX (spin & jackpot win) for After333.

Deterministic DSP (NumPy + stdlib wave), 44,100 Hz, mono PCM16 WAV,
zero clipping, DC removed, zero-padded boundaries, peak normalized around -4 dBFS
to match existing After333 presentation SFX (WaterCannon/CrossSlash/Dash).

Outputs (default: TempBuild/SlotMachineAudio):
  - SlotMachineSpin.wav       (0.720s): lever pull clack + accelerating/spinning reel clicks
  - SlotMachineSpin_Loop.wav  (0.500s): seamless loopable 3-reel spinning click track
  - SlotMachineJackpot.wav    (0.880s): 3-reel sequential lock (C5-E5-G5) + bright jackpot chime & coin shimmer

  py Tools/Art/PixelStyle/Buildings/SlotMachine/generate_slot_machine_audio.py [out_dir]

Never writes into Assets/.
"""
import math
import os
import sys
import wave

import numpy as np

SR = 44100


def _add(buf, start_sec, sig):
    i0 = int(round(start_sec * SR))
    if i0 >= len(buf) or i0 + len(sig) <= 0:
        return
    src0 = max(0, -i0)
    dst0 = max(0, i0)
    n = min(len(sig) - src0, len(buf) - dst0)
    buf[dst0:dst0 + n] += sig[src0:src0 + n]


def _add_wrap(buf, start_sec, sig):
    """Add signal with wrap-around for seamless looping."""
    L = len(buf)
    i0 = int(round(start_sec * SR)) % L
    n = len(sig)
    if i0 + n <= L:
        buf[i0:i0 + n] += sig
    else:
        first = L - i0
        buf[i0:] += sig[:first]
        rem = n - first
        buf[:min(rem, L)] += sig[first:first + min(rem, L)]


def lever_clack(rng):
    """Crisp metallic/spring lever pull clack (~0.085s)."""
    n = int(0.085 * SR)
    t = np.arange(n) / SR
    # Mechanical latch click + spring body thump + metallic release ping
    thump = np.sin(2 * np.pi * (190 * np.exp(-t * 18) + 95) * t) * np.exp(-t * 55) * 0.65
    latch = np.sin(2 * np.pi * 1650 * t) * np.exp(-t * 140) * 0.45
    metal = (np.sin(2 * np.pi * 3400 * t) + 0.5 * np.sin(2 * np.pi * 5120 * t)) * np.exp(-t * 180) * 0.25
    noise = rng.normal(0, 1, n)
    # Simple 1-pole high-pass feel via diff
    hp = np.concatenate([[0.0], np.diff(noise)]) * np.exp(-t * 210) * 0.14
    # Second small click at 45ms when lever hits bottom stop
    t2 = np.maximum(0.0, t - 0.044)
    gate2 = (t >= 0.044).astype(np.float64)
    stop2 = gate2 * (np.sin(2 * np.pi * 1220 * t2) * np.exp(-t2 * 130) * 0.55 +
                     np.sin(2 * np.pi * 240 * t2) * np.exp(-t2 * 80) * 0.45)
    sig = thump + latch + metal + hp + stop2
    sig *= np.minimum(1.0, t / 0.002)
    return sig


def reel_tick(freq_base, amp, rng):
    """Single crisp mechanical slot-reel ratchet click (~0.016s, woody/metallic, non-beepy)."""
    n = int(0.016 * SR)
    t = np.arange(n) / SR
    # Very fast damped woody/plastic impulse + crisp mechanical ratchet noise burst
    thump = np.sin(2 * np.pi * (freq_base * 0.42 * np.exp(-t * 90) + 180) * t) * np.exp(-t * 360) * 0.80
    click = np.sin(2 * np.pi * (freq_base * 1.65) * t) * np.exp(-t * 580) * 0.55
    metal = np.sin(2 * np.pi * (freq_base * 3.15) * t) * np.exp(-t * 720) * 0.30
    raw_n = rng.normal(0, 1, n)
    # Band-shaped mechanical transient via 2-step difference
    hp = np.concatenate([[0.0], np.diff(raw_n)])
    ratchet = hp * np.exp(-t * 520) * 0.28
    env = np.minimum(1.0, t / 0.0007)
    return (thump + click + metal + ratchet) * env * amp


def lock_clunk_bell(freq, amp, rng):
    """Reel lock stop: tactile thunk + clear bright bell note (~0.16s)."""
    n = int(0.16 * SR)
    t = np.arange(n) / SR
    thunk = (np.sin(2 * np.pi * (160 * np.exp(-t * 22) + 85) * t) * np.exp(-t * 95) * 0.55 +
             np.sin(2 * np.pi * 1380 * t) * np.exp(-t * 220) * 0.35)
    bell = (np.sin(2 * np.pi * freq * t) * np.exp(-t * 16) +
            0.42 * np.sin(2 * np.pi * freq * 2.0 * t) * np.exp(-t * 24) +
            0.18 * np.sin(2 * np.pi * freq * 3.01 * t) * np.exp(-t * 38)) * 0.72
    click = np.concatenate([[0.0], np.diff(rng.normal(0, 1, n))]) * np.exp(-t * 420) * 0.08
    env = np.minimum(1.0, t / 0.0018)
    return (thunk + bell + click) * env * amp


def chime_note(freq, dur, amp):
    """Bright sparkling arcade bell/chime note with warm harmonic shimmer."""
    n = int(dur * SR)
    t = np.arange(n) / SR
    # Slight bell vibrato shimmer
    vib = 1.0 + 0.0022 * np.sin(2 * np.pi * 6.5 * t)
    f1 = np.sin(2 * np.pi * freq * vib * t) * np.exp(-t * 5.2)
    f2 = 0.45 * np.sin(2 * np.pi * freq * 2.0 * t) * np.exp(-t * 8.5)
    f3 = 0.22 * np.sin(2 * np.pi * freq * 3.0 * t) * np.exp(-t * 13.0)
    f4 = 0.10 * np.sin(2 * np.pi * freq * 4.02 * t) * np.exp(-t * 19.0)
    attack = np.minimum(1.0, t / 0.003)
    release = np.minimum(1.0, (dur - t) / 0.025)
    return (f1 + f2 + f3 + f4) * attack * np.maximum(0.0, release) * amp


def coin_clink(freq, amp):
    """Delicate metallic coin chime partial (~0.14s)."""
    n = int(0.14 * SR)
    t = np.arange(n) / SR
    # Classic inharmonic coin ratios
    sig = (np.sin(2 * np.pi * freq * t) * np.exp(-t * 22) +
           0.55 * np.sin(2 * np.pi * freq * 1.48 * t) * np.exp(-t * 30) +
           0.28 * np.sin(2 * np.pi * freq * 2.27 * t) * np.exp(-t * 44))
    env = np.minimum(1.0, t / 0.0012)
    return sig * env * amp


def build_spin_oneshot():
    rng = np.random.default_rng(33301)
    dur = 0.720
    buf = np.zeros(int(dur * SR), dtype=np.float64)

    # 0.015s: tactile lever pull
    _add(buf, 0.015, lever_clack(rng) * 0.95)

    # 0.085s -> 0.650s: 3 staggered spinning reels ("드르르르륵")
    # Starts brisk (34ms interval) and gently relaxes near end (52ms)
    t_cur = 0.088
    idx = 0
    pitch_cycle = [1080.0, 1260.0, 1160.0, 1340.0, 1120.0, 1290.0]
    while t_cur < 0.645:
        progress = (t_cur - 0.088) / (0.645 - 0.088)
        f = pitch_cycle[idx % len(pitch_cycle)] * (1.03 - 0.08 * progress)
        amp = 0.72 * (0.85 + 0.15 * math.sin(idx * 1.1)) * (1.0 - 0.35 * max(0.0, (progress - 0.65) / 0.35))
        _add(buf, t_cur, reel_tick(f, amp, rng))
        # Subtle secondary reel ghost tick 14ms later
        if idx % 2 == 0 and t_cur + 0.015 < 0.640:
            _add(buf, t_cur + 0.015, reel_tick(f * 1.19, amp * 0.42, rng))
        interval = 0.036 + 0.020 * (progress ** 1.6)
        t_cur += interval
        idx += 1

    # Soft mechanical wheel bed during spin
    t = np.arange(len(buf)) / SR
    spin_env = np.clip((t - 0.07) / 0.05, 0, 1) * np.clip((0.68 - t) / 0.08, 0, 1)
    hum = (np.sin(2 * np.pi * 165 * t) * 0.05 + np.sin(2 * np.pi * 330 * t) * 0.025) * spin_env
    buf += hum
    return finalize(buf, target_peak_db=-4.5, pad_edges=True)


def build_spin_loop():
    rng = np.random.default_rng(33302)
    dur = 0.500  # matches 6 frames @ 12fps exactly!
    buf = np.zeros(int(dur * SR), dtype=np.float64)

    # 12 evenly spaced primary reel ticks + 6 staggered secondary ticks over 0.500s (seamless wrap!)
    pitch_cycle = [1100.0, 1240.0, 1160.0, 1320.0, 1130.0, 1280.0]
    steps = 12
    for i in range(steps):
        ts = i * (dur / steps)
        f = pitch_cycle[i % len(pitch_cycle)]
        _add_wrap(buf, ts, reel_tick(f, 0.72, rng))
        if i % 2 == 0:
            _add_wrap(buf, ts + (dur / steps) * 0.45, reel_tick(f * 1.18, 0.40, rng))

    # Seamless integer-cycle mechanical hum (160 Hz = 80 cycles in 0.5s, 320 Hz = 160 cycles)
    t = np.arange(len(buf)) / SR
    buf += (np.sin(2 * np.pi * 160.0 * t) * 0.045 + np.sin(2 * np.pi * 320.0 * t) * 0.020)
    return finalize(buf, target_peak_db=-5.5, pad_edges=False)


def build_jackpot():
    rng = np.random.default_rng(33303)
    dur = 0.880
    buf = np.zeros(int(dur * SR), dtype=np.float64)

    # 3-reel sequential lock stops (matching Win_* frames 1, 2, 3 at ~85ms spacing): C5 -> E5 -> G5
    _add(buf, 0.018, lock_clunk_bell(523.25, 0.68, rng))   # Reel 1: C5
    _add(buf, 0.105, lock_clunk_bell(659.25, 0.74, rng))   # Reel 2: E5
    _add(buf, 0.192, lock_clunk_bell(783.99, 0.84, rng))   # Reel 3: G5

    # Sparkling major-chord jackpot arpeggio fanfare (C6 -> E6 -> G6 -> C7)
    _add(buf, 0.255, chime_note(1046.50, 0.48, 0.68))  # C6
    _add(buf, 0.310, chime_note(1318.51, 0.46, 0.66))  # E6
    _add(buf, 0.365, chime_note(1567.98, 0.44, 0.68))  # G6
    _add(buf, 0.420, chime_note(2093.00, 0.42, 0.62))  # C7 sparkle top
    # Warm supporting octave chord bloom under the top C7
    _add(buf, 0.420, chime_note(1046.50, 0.40, 0.32))
    _add(buf, 0.420, chime_note(1318.51, 0.40, 0.28))

    # Light celebratory coin-drop shimmer cascade
    _add(buf, 0.350, coin_clink(3520.0, 0.16))
    _add(buf, 0.435, coin_clink(4186.0, 0.18))
    _add(buf, 0.515, coin_clink(3951.0, 0.15))
    _add(buf, 0.595, coin_clink(4698.6, 0.13))

    return finalize(buf, target_peak_db=-3.8, pad_edges=True)


def finalize(buf, target_peak_db=-4.0, pad_edges=True):
    # Remove DC offset
    buf = buf - np.mean(buf)
    if pad_edges:
        # Clean 64-sample zero boundary + short fade-in/out to prevent clicks
        fade_in = min(128, len(buf) // 10)
        fade_out = min(1320, len(buf) // 4)
        buf[:64] = 0.0
        buf[-64:] = 0.0
        buf[64:64 + fade_in] *= np.linspace(0.0, 1.0, fade_in)
        buf[-64 - fade_out:-64] *= np.linspace(1.0, 0.0, fade_out)
    peak = np.max(np.abs(buf))
    if peak > 1e-9:
        target_amp = 10.0 ** (target_peak_db / 20.0)
        buf = buf * (target_amp / peak)
    buf = np.clip(buf, -0.999, 0.999)
    return (buf * 32767.0).astype(np.int16)


def save_wav(path, pcm):
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    arr = pcm.astype(np.float64) / 32768.0
    peak_db = 20.0 * math.log10(max(1e-9, float(np.max(np.abs(arr)))))
    rms_db = 20.0 * math.log10(max(1e-9, float(np.sqrt(np.mean(arr ** 2)))))
    dc = abs(float(np.mean(arr)))
    clipped = int(np.sum(np.abs(pcm) >= 32767))
    print(f"wrote {path} | {len(pcm)/SR:.3f}s | peak={peak_db:.2f}dBFS | rms={rms_db:.2f}dBFS | dc={dc:.6f} | clipped={clipped}")


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "SlotMachineAudio")
    os.makedirs(out, exist_ok=True)
    save_wav(os.path.join(out, "SlotMachineSpin.wav"), build_spin_oneshot())
    save_wav(os.path.join(out, "SlotMachineSpin_Loop.wav"), build_spin_loop())
    save_wav(os.path.join(out, "SlotMachineJackpot.wav"), build_jackpot())


if __name__ == "__main__":
    main()
