#!/usr/bin/env python3
"""Phoenix (불사조) flame-breath VFX sheet in the After333 pixel style.

A horizontal flame stream authored from the beak (left, native x=2 = inlet) to the target
(right, native x=45 = outlet). The battle code stretches each frame between the beak and
the target's hit point (same contract as RedDragonFireBreath). Native 48x16 per frame,
x8 nearest -> 384x128 cells, ENDESGA 64 fire colours, alpha 0/255, no outline (fire).

  frame 0  burst at the beak
  frame 1  stream reaches halfway
  frame 2  full stream, impact bloom on the target
  frame 3  full stream (flicker variant), bigger bloom
  frame 4  tail detaches from the beak, bloom peaks
  frame 5  embers fade around the target

  py Tools/Art/PixelStyle/Vfx/PhoenixFlame/phoenix_flame_vfx.py [out_dir]

Default out_dir: TempBuild/PhoenixFlameVfx. Never writes into Assets/.
"""
import math
import os
import sys

from PIL import Image

W, H, SCALE = 48, 16, 8
CY = 7.5
INLET, OUTLET = 2, 45
WHITE = (0xff, 0xff, 0xff)
CORE = (0xff, 0xeb, 0x57)
YELLOW = (0xff, 0xc8, 0x25)
ORANGE = (0xff, 0xa2, 0x14)
DEEP = (0xed, 0x76, 0x14)
RED = (0xff, 0x50, 0x00)
EMBER = (0xc6, 0x45, 0x24)


def ramp(r):
    """r = distance from the stream axis relative to the local half-height (0 centre .. 1 edge)."""
    if r < .22:
        return WHITE
    if r < .42:
        return CORE
    if r < .62:
        return YELLOW
    if r < .8:
        return ORANGE
    if r < .93:
        return DEEP
    return RED


def frame(head, tail, bloom, phase, embers=0):
    """head: how far the stream reaches (native x); tail: where it starts (detaching);
    bloom: impact ball radius at the outlet; phase: flicker phase."""
    px = {}
    for x in range(W):
        if x < tail or x > head:
            continue
        t = (x - INLET) / (OUTLET - INLET)
        half = 1.2 + 4.2 * max(0.0, t) ** .75                      # cone widens toward the target
        half += .9 * math.sin(2 * math.pi * (x / 7.0 + phase))       # licking edges
        if x - tail < 3 and tail > INLET:                            # ragged detached tail
            half *= (x - tail + 1) / 4
        if head - x < 3:                                             # rounded front
            half *= (head - x + 1) / 4 + .25
        cy = CY + .8 * math.sin(2 * math.pi * (x / 11.0 + phase * .7))
        for y in range(H):
            r = abs(y + .5 - cy) / max(half, .01)
            if r <= 1:
                px[(x, y)] = ramp(r)
    if bloom > 0:
        bx = OUTLET - 1
        for y in range(H):
            for x in range(W):
                d = math.hypot((x + .5 - bx) / 1.1, y + .5 - CY)
                wob = .8 * math.sin(math.atan2(y - CY, x - bx) * 5 + phase * 6)
                if d <= bloom + wob:
                    r = d / (bloom + 1)
                    c = ramp(r * .95)
                    if (x, y) not in px or ramp_rank(c) < ramp_rank(px[(x, y)]):
                        px[(x, y)] = c
    for k in range(embers):
        ang = phase * 9 + k * 2.399
        dist = 4 + (k * 37 % 5) + embers * .6
        x = int(OUTLET - 2 + math.cos(ang) * dist * 1.2)
        y = int(CY + math.sin(ang) * dist * .7)
        if 0 <= x < W and 0 <= y < H:
            px[(x, y)] = ORANGE if k % 3 else EMBER
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for (x, y), c in px.items():
        img.putpixel((x, y), c + (255,))
    return img.resize((W * SCALE, H * SCALE), Image.NEAREST)


ORDER = [WHITE, CORE, YELLOW, ORANGE, DEEP, RED, EMBER]


def ramp_rank(c):
    return ORDER.index(c) if c in ORDER else len(ORDER)


def frames():
    return [
        frame(head=11, tail=INLET, bloom=0, phase=.0),
        frame(head=28, tail=INLET, bloom=0, phase=.25),
        frame(head=OUTLET, tail=INLET, bloom=3.5, phase=.5),
        frame(head=OUTLET, tail=INLET, bloom=4.5, phase=.8),
        frame(head=OUTLET, tail=18, bloom=5.5, phase=1.1, embers=4),
        frame(head=OUTLET - 3, tail=36, bloom=3.0, phase=1.4, embers=7),
    ]


def main():
    dst = sys.argv[1] if len(sys.argv) > 1 else os.path.join("TempBuild", "PhoenixFlameVfx")
    os.makedirs(dst, exist_ok=True)
    fs = frames()
    sheet = Image.new("RGBA", (W * SCALE * len(fs), H * SCALE), (0, 0, 0, 0))
    for i, f in enumerate(fs):
        sheet.alpha_composite(f, (i * W * SCALE, 0))
    path = os.path.join(dst, "PhoenixFlameSheet.png")
    sheet.save(path)
    print("wrote", path, sheet.size, len(fs))


if __name__ == "__main__":
    main()
