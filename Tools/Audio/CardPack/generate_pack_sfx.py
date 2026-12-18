#!/usr/bin/env python3
"""Synthesize 8 crisp stereo 48kHz 16-bit WAV sound effects for the Card Pack Opening scene.

Outputs directly to Assets/Project333/Resources/Project333/Audio/CardPack/ (or custom out_dir):
  - PackSelect.wav          (0.20s) foil pickup rustle + altar settle thud
  - PackTearTick.wav        (0.10s) crisp metallic foil tear tick during left-to-right drag
  - PackBurst.wav           (0.88s) final rip + harmonic shimmer burst + card launch whoosh
  - CardFlipNormal.wav      (0.26s) crisp flip swoosh + soft tap (Common / Uncommon)
  - CardFlipRare.wav        (0.62s) flip + luminous crystalline blue arpeggio (Rare)
  - CardFlipUnique.wav      (0.85s) dramatic swell + resonant crimson chord + sparkle (Unique)
  - CardFlipLegendary.wav   (1.40s) golden shimmer + triumphant major-9th fanfare (Legendary)
  - SurplusGoldConvert.wav  (0.45s) sparkling multi-coin chime for spare-copy gold conversion

All clips play through After333SoundEffects so Master & Effects volume sliders apply once.
"""
import os
import sys
import numpy as np
import soundfile as sf
from scipy.signal import butter, sosfilt

SR = 48000
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
DEFAULT_OUT = os.path.join(ROOT, "Assets", "Project333", "Resources", "Project333", "Audio", "CardPack")


def filt(x, lo=None, hi=None, order=2):
    if lo and hi:
        sos = butter(order, [lo, hi], btype="bandpass", fs=SR, output="sos")
    elif lo:
        sos = butter(order, lo, btype="highpass", fs=SR, output="sos")
    else:
        sos = butter(order, hi, btype="lowpass", fs=SR, output="sos")
    return sosfilt(sos, x)


def finalize(left, right, peak=0.82, fade_out=0.04):
    stereo = np.stack([left, right], axis=1)
    stereo = np.tanh(stereo * 1.15) / np.tanh(1.15)
    f = min(int(fade_out * SR), len(stereo) // 3)
    if f > 0:
        stereo[-f:] *= np.linspace(1.0, 0.0, f)[:, None] ** 1.6
    m = float(np.abs(stereo).max())
    if m > 1e-6:
        stereo = stereo / m * peak
    return stereo


def bell_tone(t, freq, decay, bright=0.35):
    return (
        np.sin(2 * np.pi * freq * t) * np.exp(-t / decay)
        + bright * np.sin(2 * np.pi * (freq * 2.0) * t) * np.exp(-t / (decay * 0.55))
        + (bright * 0.45) * np.sin(2 * np.pi * (freq * 3.01) * t) * np.exp(-t / (decay * 0.30))
    )


def synth_pack_select(rng):
    n = int(0.20 * SR)
    t = np.arange(n) / SR
    # Soft tactile foil crinkle + warm wooden altar thump
    crinkle = filt(rng.standard_normal(n), 2200, 9500) * np.exp(-t / 0.032) * 0.55
    thump_f = 135 * np.exp(-t / 0.04) + 58
    thump = np.sin(2 * np.pi * np.cumsum(thump_f) / SR) * np.exp(-t / 0.048) * 0.90
    ping = bell_tone(t, 660.0, 0.06, 0.25) * np.clip(t / 0.004, 0, 1) * 0.28
    L = crinkle + thump + ping
    R = filt(rng.standard_normal(n), 2400, 9200) * np.exp(-t / 0.030) * 0.50 + thump + ping * 0.95
    return finalize(L, R, peak=0.72, fade_out=0.03)


def synth_pack_tear_tick(rng):
    n = int(0.10 * SR)
    t = np.arange(n) / SR
    att = np.clip(t / 0.002, 0, 1)
    # Crisp serrated metallic-foil micro-rip
    rip1 = filt(rng.standard_normal(n), 3200, 13000) * np.exp(-t / 0.022) * att * 1.15
    rip2 = filt(rng.standard_normal(n), 1200, 3600) * np.exp(-t / 0.014) * att * 0.65
    spark = np.sin(2 * np.pi * (1480 + 520 * t / 0.10) * t) * np.exp(-t / 0.030) * att * 0.22
    L = rip1 + rip2 + spark
    R = filt(rng.standard_normal(n), 3400, 12800) * np.exp(-t / 0.021) * att * 1.10 + rip2 + spark
    return finalize(L, R, peak=0.68, fade_out=0.02)


def synth_pack_burst(rng):
    n = int(0.88 * SR)
    t = np.arange(n) / SR
    # 0.00-0.12s final sharp rip, 0.08s radiant energy burst + airy card ejection whoosh
    rip = filt(rng.standard_normal(n), 2400, 12000) * np.exp(-t / 0.055) * 0.95
    t_b = np.maximum(0.0, t - 0.04)
    b_mask = (t >= 0.04).astype(np.float32) * np.clip(t_b / 0.015, 0, 1)
    sub_f = 180 * np.exp(-t_b / 0.07) + 52
    sub = np.sin(2 * np.pi * np.cumsum(sub_f) / SR) * np.exp(-t_b / 0.18) * b_mask * 0.85
    whoosh = filt(rng.standard_normal(n), 600, 4800) * np.exp(-t_b / 0.22) * b_mask * 0.65
    # Bright open fifth shimmer chord (C5, G5, D6, E6)
    chord_L = np.zeros(n)
    chord_R = np.zeros(n)
    for idx, freq in enumerate((523.25, 783.99, 1046.50, 1318.51, 1567.98)):
        delay = 0.04 + idx * 0.022
        td = np.maximum(0.0, t - delay)
        m = (t >= delay).astype(np.float32) * np.clip(td / 0.008, 0, 1)
        tone = bell_tone(td, freq, 0.36 - idx * 0.03, 0.42) * m * 0.24
        pan = 0.35 + 0.30 * (idx / 4.0)
        chord_L += tone * (1.0 - pan * 0.4)
        chord_R += tone * (0.6 + pan * 0.4)
    L = rip + sub + whoosh + chord_L
    R = rip * 0.92 + sub + filt(rng.standard_normal(n), 700, 5000) * np.exp(-t_b / 0.21) * b_mask * 0.60 + chord_R
    return finalize(L, R, peak=0.84, fade_out=0.14)


def synth_card_flip_normal(rng):
    n = int(0.26 * SR)
    t = np.arange(n) / SR
    att = np.clip(t / 0.006, 0, 1)
    # Crisp paper/foil flick + clean harmonic chime
    swoosh = filt(rng.standard_normal(n), 900, 5200) * np.exp(-t / 0.035) * att * 0.72
    snap_t = np.maximum(0.0, t - 0.045)
    snap_m = (t >= 0.045).astype(np.float32) * np.clip(snap_t / 0.003, 0, 1)
    chime = (bell_tone(snap_t, 587.33, 0.11, 0.30) + 0.65 * bell_tone(snap_t, 880.0, 0.09, 0.25)) * snap_m * 0.50
    L = swoosh + chime
    R = swoosh * 0.90 + chime * 1.04
    return finalize(L, R, peak=0.72, fade_out=0.04)


def synth_card_flip_rare(rng):
    n = int(0.62 * SR)
    t = np.arange(n) / SR
    swoosh = filt(rng.standard_normal(n), 1200, 6800) * np.exp(-t / 0.045) * 0.55
    L = swoosh.copy()
    R = swoosh * 0.92
    # Luminous crystalline blue arpeggio (C5 -> E5 -> G5 -> B5 -> D6)
    notes = [(0.02, 523.25), (0.065, 659.25), (0.11, 783.99), (0.155, 987.77), (0.20, 1174.66)]
    for idx, (d, f) in enumerate(notes):
        td = np.maximum(0.0, t - d)
        m = (t >= d).astype(np.float32) * np.clip(td / 0.005, 0, 1)
        tone = bell_tone(td, f, 0.28, 0.45) * m * 0.34
        L += tone * (1.0 - idx * 0.08)
        R += tone * (0.68 + idx * 0.08)
    return finalize(L, R, peak=0.80, fade_out=0.10)


def synth_card_flip_unique(rng):
    n = int(0.85 * SR)
    t = np.arange(n) / SR
    # Brief dramatic tension rise (0..0.11s) -> crimson power chord hit at 0.11s
    rise = filt(rng.standard_normal(n), 400, 3200) * np.clip(t / 0.11, 0, 1) * (t < 0.13) * 0.35
    th = np.maximum(0.0, t - 0.11)
    hm = (t >= 0.11).astype(np.float32) * np.clip(th / 0.008, 0, 1)
    impact = np.sin(2 * np.pi * (95 * np.exp(-th / 0.08) + 55) * th) * np.exp(-th / 0.24) * hm * 0.78
    # Rich heroic crimson chord (A3, E4, A4, C#5, E5, B5)
    L = rise + impact
    R = rise * 0.95 + impact
    for idx, freq in enumerate((220.0, 329.63, 440.0, 554.37, 659.25, 987.77)):
        d = 0.11 + idx * 0.018
        td = np.maximum(0.0, t - d)
        m = (t >= d).astype(np.float32) * np.clip(td / 0.006, 0, 1)
        tone = bell_tone(td, freq, 0.42, 0.48) * m * 0.28
        L += tone * (1.0 - idx * 0.06)
        R += tone * (0.72 + idx * 0.06)
    shimmer = filt(rng.standard_normal(n), 4500, 12000) * np.exp(-th / 0.22) * hm * 0.24
    return finalize(L + shimmer, R + shimmer * 0.9, peak=0.85, fade_out=0.16)


def synth_card_flip_legendary(rng):
    n = int(1.40 * SR)
    t = np.arange(n) / SR
    # 0.00-0.20s golden anticipation shimmer swell
    swell_env = np.clip(t / 0.19, 0, 1) * np.where(t < 0.22, 1.0, np.exp(-(t - 0.22) / 0.15))
    swell = (
        filt(rng.standard_normal(n), 2800, 11000) * 0.32
        + np.sin(2 * np.pi * (440 + 440 * np.clip(t / 0.20, 0, 1)) * t) * 0.22
    ) * swell_env

    # 0.20s golden impact boom + triumphant major-9th royal fanfare (G4 -> C5+E5+G5+D6+G6)
    th = np.maximum(0.0, t - 0.20)
    hm = (t >= 0.20).astype(np.float32) * np.clip(th / 0.008, 0, 1)
    boom = np.sin(2 * np.pi * (120 * np.exp(-th / 0.09) + 52) * th) * np.exp(-th / 0.32) * hm * 0.85

    L = swell + boom
    R = swell * 0.95 + boom

    # Warm brassy fifth pickup + radiant golden chord burst
    fanfare = [
        (0.14, 392.00, 0.18, 0.24),  # G4 pickup
        (0.20, 261.63, 0.85, 0.32),  # C4 bass
        (0.20, 523.25, 0.80, 0.34),  # C5
        (0.22, 659.25, 0.78, 0.32),  # E5
        (0.24, 783.99, 0.76, 0.32),  # G5
        (0.28, 1046.50, 0.72, 0.28), # C6
        (0.32, 1174.66, 0.68, 0.25), # D6 (major 9th radiance!)
        (0.37, 1567.98, 0.62, 0.22), # G6 top sparkle
        (0.43, 2093.00, 0.52, 0.16), # C7 crystal star
    ]
    for idx, (d, freq, dec, amp) in enumerate(fanfare):
        td = np.maximum(0.0, t - d)
        m = (t >= d).astype(np.float32) * np.clip(td / 0.007, 0, 1)
        # Rich harmonic shimmer (subtle detuned chorus for epic stereo width)
        tL = bell_tone(td, freq * 0.9985, dec, 0.52) * m * amp
        tR = bell_tone(td, freq * 1.0015, dec, 0.52) * m * amp
        L += tL
        R += tR

    sparkle = filt(rng.standard_normal(n), 5500, 14000) * np.exp(-th / 0.45) * hm * 0.22
    return finalize(L + sparkle, R + sparkle * 0.92, peak=0.88, fade_out=0.22)


def synth_surplus_gold_convert(rng):
    n = int(0.45 * SR)
    t = np.arange(n) / SR
    L = np.zeros(n)
    R = np.zeros(n)
    # Bright 3-coin cascading metallic clink (E6 -> A6 -> C#7)
    coins = [(0.00, 1318.5, 0.16, 0.45), (0.065, 1760.0, 0.18, 0.48), (0.135, 2217.5, 0.22, 0.52)]
    for idx, (d, f, dec, amp) in enumerate(coins):
        td = np.maximum(0.0, t - d)
        m = (t >= d).astype(np.float32) * np.clip(td / 0.002, 0, 1)
        ping = (
            np.sin(2 * np.pi * f * td) * np.exp(-td / dec)
            + 0.55 * np.sin(2 * np.pi * (f * 2.41) * td) * np.exp(-td / (dec * 0.45))
        ) * m * amp
        L += ping * (1.0 - idx * 0.14)
        R += ping * (0.72 + idx * 0.14)
    return finalize(L, R, peak=0.76, fade_out=0.07)


def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    os.makedirs(out_dir, exist_ok=True)
    rng = np.random.default_rng(333)
    clips = [
        ("PackSelect.wav", synth_pack_select(rng)),
        ("PackTearTick.wav", synth_pack_tear_tick(rng)),
        ("PackBurst.wav", synth_pack_burst(rng)),
        ("CardFlipNormal.wav", synth_card_flip_normal(rng)),
        ("CardFlipRare.wav", synth_card_flip_rare(rng)),
        ("CardFlipUnique.wav", synth_card_flip_unique(rng)),
        ("CardFlipLegendary.wav", synth_card_flip_legendary(rng)),
        ("SurplusGoldConvert.wav", synth_surplus_gold_convert(rng)),
    ]
    for name, audio in clips:
        path = os.path.join(out_dir, name)
        sf.write(path, audio, SR, subtype="PCM_16")
        print(f"Wrote {name} ({len(audio)/SR:.2f}s, peak={np.abs(audio).max():.2f})")


if __name__ == "__main__":
    main()
