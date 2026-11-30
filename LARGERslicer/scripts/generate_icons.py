#!/usr/bin/env python3
"""
One icon set for the whole plug-in.

Style: as Grasshopper draws its own icons - light bodies and one accent colour per group, each
with a dark edge and a faint shadow, and no ground of their own. Grasshopper 1 has one icon per
component and shows it on very different grounds: a light or a dark toolbar, the grey capsule on
the canvas, green when selected. The light body carries on the dark ones, the dark edge on the
light ones, so one file reads everywhere. (Until 1.2 the glyphs sat on a dark chip.)
The glyphs are drawn at 16x in a 24 x 24 field with dark ink; finish() turns the ink light, adds
the edge and the shadow and scales to 24 px.

Run from anywhere:  python3 scripts/generate_icons.py
Writes Resources/*.png, icon.png (256 px logo for Yak/GitHub) and the 24 px tab icon.

Grasshopper 2 draws icons larger and on high-resolution screens. For it the same drawings are
finished at a larger size, with the edge and the shadow scaled along, and nothing else written:
    ICON_SIZE=48 ICON_OUT=../LARGERslicer.GH2/Icons/48 python3 scripts/generate_icons.py   (from LARGERslicer/)
"""
import math, os
from PIL import Image, ImageDraw, ImageFilter

S = 16
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.environ.get('ICON_OUT') or os.path.join(HERE, '..', 'Resources')
SIZE = int(os.environ.get('ICON_SIZE') or 24)   # final size of the component icons in px

INK = (38, 44, 58, 255)        # dark slate, not black
SOFT = (38, 44, 58, 90)        # same ink, light: secondary lines
BLUE = (10, 132, 255, 255)     # slicer
TEAL = (48, 176, 199, 255)     # toolpaths
ORANGE = (255, 149, 0, 255)    # DXR / export / machine
GREEN = (40, 190, 90, 255)     # CNC
PURPLE = (175, 82, 222, 255)   # utilities


class G:
    def __init__(self):
        self.img = Image.new('RGBA', (24 * S, 24 * S), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.img)

    def line(self, pts, col=INK, w=2.0, closed=False):
        p = [(x * S, y * S) for x, y in pts]
        if closed: p = p + [p[0], p[1]]
        self.d.line(p, fill=col, width=int(round(w * S)), joint='curve')
        r = w * S / 2
        for x, y in (p if not closed else []):
            pass
        for x, y in [p[0], p[-1]] if not closed else []:
            self.d.ellipse([x - r, y - r, x + r, y + r], fill=col)   # round caps
        return self

    def rrect(self, x0, y0, x1, y1, r, col=INK, w=2.0, fill=None):
        self.d.rounded_rectangle([x0 * S, y0 * S, x1 * S, y1 * S], radius=r * S, outline=col, width=int(round(w * S)), fill=fill)
        return self

    def circle(self, cx, cy, r, col=INK, w=2.0, fill=None):
        self.d.ellipse([(cx - r) * S, (cy - r) * S, (cx + r) * S, (cy + r) * S], outline=None if fill and w == 0 else col, width=int(round(w * S)), fill=fill)
        return self

    def dot(self, cx, cy, r=1.6, col=INK):
        self.d.ellipse([(cx - r) * S, (cy - r) * S, (cx + r) * S, (cy + r) * S], fill=col)
        return self

    def poly(self, pts, col=INK):
        self.d.polygon([(x * S, y * S) for x, y in pts], fill=col)
        return self

    def save(self, name):
        finish(self.img).save(os.path.join(OUT, name))


# the accent colours a little brighter, so they carry on the dark chip
BRIGHT = {BLUE[:3]: (64, 160, 255), TEAL[:3]: (70, 205, 225), ORANGE[:3]: (255, 170, 40), GREEN[:3]: (70, 215, 115), PURPLE[:3]: (200, 120, 240)}


def chip_ground():
    n = 24 * S
    img = Image.new('RGBA', (n, n), (0, 0, 0, 0))
    grad = Image.new('RGBA', (n, n)); gd = ImageDraw.Draw(grad)
    top, bottom = (40, 49, 70), (20, 25, 40)
    for y in range(n):
        t = y / (n - 1)
        gd.line([(0, y), (n, y)], fill=tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)) + (255,))
    mask = Image.new('L', (n, n), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, n - 1, n - 1], radius=int(5.5 * S), fill=255)
    img.paste(grad, (0, 0), mask)
    # a hairline of light around it, so the chip keeps its edge on a dark toolbar
    ImageDraw.Draw(img).rounded_rectangle([S * 0.25, S * 0.25, n - 1 - S * 0.25, n - 1 - S * 0.25], radius=int(5.3 * S), outline=(255, 255, 255, 46), width=int(S * 0.5))
    return img


def chip(src, scale=0.78, bolder=3):
    """The drawing in white on the dark chip, 24 x 24."""
    n = 24 * S
    px = src.copy(); data = px.load()
    for y in range(px.height):
        for x in range(px.width):
            r, g, b, a = data[x, y]
            if not a: continue
            if (r, g, b) == INK[:3]: data[x, y] = (246, 248, 252, 255 if a > 200 else 150)   # ink white, soft lines half
            elif (r, g, b) in BRIGHT: data[x, y] = BRIGHT[(r, g, b)] + (a,)
    m = int(n * scale)
    small = px.resize((m, m), Image.LANCZOS)
    if bolder:
        r_, g_, b_, a_ = small.split()
        small = Image.merge('RGBA', (r_.filter(ImageFilter.MaxFilter(bolder)), g_.filter(ImageFilter.MaxFilter(bolder)), b_.filter(ImageFilter.MaxFilter(bolder)), a_.filter(ImageFilter.MaxFilter(bolder))))
    out = chip_ground()
    out.alpha_composite(small, ((n - m) // 2, (n - m) // 2))
    return out.resize((24, 24), Image.LANCZOS)


LIGHT = (250, 251, 253)        # ink becomes a light body ...
MID = (168, 175, 188)          # ... secondary lines a quiet grey ...
EDGE = (30, 34, 43)            # ... and everything gets a dark edge, as Grasshopper draws its objects


def finish(src, scale=0.92):
    """The Grasshopper way, no ground of its own: light bodies and coloured accents with a dark
    edge and a faint shadow. The light body carries on a dark toolbar, the dark edge on a light
    one and on the grey and green capsules of the canvas. 24 x 24."""
    n = 24 * S
    px = src.copy(); data = px.load()
    for y in range(px.height):
        for x in range(px.width):
            r, g, b, a = data[x, y]
            if not a: continue
            if (r, g, b) == INK[:3]:
                data[x, y] = (LIGHT + (255,)) if a > 160 else (MID + (min(255, a * 3),))   # soft ink = quiet grey
    m = int(n * scale)
    small = px.resize((m, m), Image.LANCZOS)
    canvas = Image.new('RGBA', (n, n), (0, 0, 0, 0))
    canvas.alpha_composite(small, ((n - m) // 2, (n - m) // 2))
    f = SIZE / 24.0                                # edge, shadow and offset scale with the size
    k = int(96 * f)                                # work at 4x for a clean edge
    fill = canvas.resize((k, k), Image.LANCZOS)
    a = fill.split()[3].point(lambda v: 255 if v > 50 else 0)
    edge_a = a.filter(ImageFilter.MaxFilter(2 * int(round(3 * f)) + 1)).filter(ImageFilter.GaussianBlur(0.7 * f))
    shadow_a = edge_a.point(lambda v: v * 30 // 100).filter(ImageFilter.GaussianBlur(2.5 * f))
    out = Image.new('RGBA', (k, k), (0, 0, 0, 0))
    sh = Image.new('RGBA', (k, k), (0, 0, 0, 255)); sh.putalpha(shadow_a)
    out.alpha_composite(sh, (0, int(round(3 * f))))
    ed = Image.new('RGBA', (k, k), EDGE + (255,)); ed.putalpha(edge_a)
    out.alpha_composite(ed)
    out.alpha_composite(fill)
    return out.resize((SIZE, SIZE), Image.LANCZOS)


def arc(cx, cy, r, a0, a1, n=28, ry=None):
    ry = r if ry is None else ry
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + ry * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]


def zigzag(x0, x1, ys):
    p = []
    for i, y in enumerate(ys):
        p += [(x0, y), (x1, y)] if i % 2 == 0 else [(x1, y), (x0, y)]
    return p


def arrow(g, x0, y0, x1, y1, col, w=2.0, head=3.2):
    g.line([(x0, y0), (x1, y1)], col, w)
    a = math.atan2(y1 - y0, x1 - x0)
    for s in (2.5, -2.5):
        g.line([(x1, y1), (x1 - head * math.cos(a + s * 0.25), y1 - head * math.sin(a + s * 0.25))], col, w)


def doc(g, col=INK):
    """Sheet of paper with folded corner, x 5..17, y 3..21."""
    g.line([(13, 3), (6.5, 3), (5, 4.5), (5, 19.5), (6.5, 21), (15.5, 21), (17, 19.5), (17, 7), (13, 3), (13, 7), (17, 7)], col, 1.8)


def frame(g, col=INK):
    g.rrect(3, 3, 21, 21, 4.5, col, 2)


ICONS = {}
def icon(name):
    def deco(fn):
        ICONS[name] = fn
        return fn
    return deco

# ---------------------------------------------------------------- slicer (blue)
@icon('SlicerBedIcon')
def _(g):
    g.line([(3.5, 17.5), (8, 7), (20.5, 7), (16, 17.5)], INK, 2, closed=True)
    g.line([(7.6, 12.2), (18.2, 12.2)], SOFT, 1.4); g.line([(11.8, 7), (9.4, 17.5)], SOFT, 1.4)
    g.dot(3.9, 17.4, 2.3, BLUE)


@icon('SlicerQuickStartIcon')
def _(g): g.circle(12, 12, 9, INK, 2); g.poly([(10, 7.8), (10, 16.2), (16.8, 12)], BLUE)

@icon('SlicerSettingsIcon')
def _(g):
    for y, k in ((7, 15), (12, 9), (17, 13)):
        g.line([(3.5, y), (20.5, y)], INK, 2); g.circle(k, y, 2.3, BLUE, 0, BLUE)

@icon('ComponentLabelsIcon')
def _(g):
    # a component with its name written above it
    g.rrect(4, 11.5, 20, 20.5, 2.2, INK, 2)
    g.line([(4, 14.5), (2.4, 14.5)], INK, 1.8); g.line([(20, 16), (21.6, 16)], INK, 1.8)
    g.line([(6, 6.2), (18, 6.2)], PURPLE, 2.6)

@icon('LanguageIcon')
def _(g):
    # two speech bubbles: the texts in one language and in the other
    g.rrect(3, 3.5, 14.5, 12, 2.2, INK, 2); g.line([(6, 12), (5.2, 15.4), (9.4, 12)], INK, 1.8)
    g.rrect(9.5, 10, 21, 18.5, 2.2, PURPLE, 2); g.line([(18, 18.5), (18.8, 21.6), (14.6, 18.5)], PURPLE, 1.8)

@icon('SlicerTuningIcon')
def _(g):
    # a gauge over a bead that stops early: speed by line type, coasting and prime
    g.line(arc(12, 13, 8, 200, 340, 24), INK, 2)
    g.line([(12, 13), (16.6, 8.6)], BLUE, 2.1); g.dot(12, 13, 1.7, INK)
    g.line([(3.5, 19), (14.5, 19)], INK, 2.2); g.line([(16.5, 19), (20.5, 19)], SOFT, 1.6)

@icon('SlicerMachineIcon')
def _(g):
    g.line([(5, 6), (13, 6), (13, 10)], INK, 2)
    g.rrect(9, 10, 17, 15, 1.4, INK, 2)
    g.poly([(11, 15), (15, 15), (13, 19)], BLUE)
    g.line([(5, 20.5), (20, 20.5)], BLUE, 2)

@icon('SlicerSliceIcon')
def _(g):
    for i, y in enumerate((6, 10.5, 15, 19.5)):
        half = (6, 8.5, 8.5, 6)[i]
        g.line([(12 - half, y), (12 + half, y)], BLUE if i == 1 else INK, 2)

@icon('SlicerWallsIcon')
def _(g): frame(g); g.rrect(7.5, 7.5, 16.5, 16.5, 2.2, BLUE, 2)

@icon('SlicerBottomIcon')
def _(g): frame(g); g.line(zigzag(7.5, 16.5, (8, 12, 16)), BLUE, 2)

@icon('SlicerRibsIcon')
def _(g):
    frame(g)
    g.line([(10.6, 3.6), (10.6, 9.8)] + arc(12, 9.8, 1.4, 180, 0, 10) + [(13.4, 3.6)], BLUE, 1.8)
    g.line([(10.6, 20.4), (10.6, 14.2)] + arc(12, 14.2, 1.4, 180, 360, 10) + [(13.4, 20.4)], BLUE, 1.8)

def hexagon(cx, cy, r):
    return [(cx + r * math.cos(math.radians(60 * k)), cy + r * math.sin(math.radians(60 * k))) for k in range(6)]

@icon('SlicerCellsIcon')
def _(g):
    frame(g)
    for cx, cy in ((9.2, 9.4), (14.8, 12.6), (9.2, 15.8)):
        g.line(hexagon(cx, cy, 3.0), BLUE, 1.6, closed=True)

@icon('InfillCellsIcon')
def _(g):
    frame(g)
    for cx, cy in ((9.2, 9.4), (14.8, 12.6), (9.2, 15.8)):
        g.line(hexagon(cx, cy, 3.0), TEAL, 1.6, closed=True)


@icon('SlicerWaveIcon')
def _(g):
    frame(g)
    g.line([(6 + i * 0.25, 12 - 3.4 * math.sin(i * 0.25 / 12 * 2 * math.pi * 2.5)) for i in range(49)], BLUE, 1.9)

@icon('SlicerSketchIcon')
def _(g):
    frame(g)
    pts = [(8 + 8 * (i / 30) + 2.2 * math.sin(i / 30 * 2 * math.pi), 20.2 - 16.4 * (i / 30)) for i in range(31)]
    g.line(pts, BLUE, 2.2)
    g.dot(pts[-1][0], pts[-1][1], 1.9, INK)

@icon('SlicerDesktopIcon')
def _(g):
    g.rrect(4, 4, 20, 20, 2.5, INK, 2)
    g.line([(8, 16.5), (16, 16.5)], BLUE, 2)
    g.line([(9, 13.5), (15, 13.5)], BLUE, 2)
    g.poly([(10.4, 7), (13.6, 7), (12, 10.4)], INK)

@icon('SlicerChambersIcon')
def _(g):
    frame(g)
    g.rrect(7.2, 7.2, 16.8, 16.8, 1.2, BLUE, 1.6)
    for a, b in (((12, 3.5), (12, 7.2)), ((12, 16.8), (12, 20.5)), ((3.5, 12), (7.2, 12)), ((16.8, 12), (20.5, 12))):
        g.line([a, b], BLUE, 1.6)

@icon('SlicerPathIcon')
def _(g):
    pts = [(12 + 7.5 * math.cos(t * 5 * math.pi), 19.5 - t * 14 + 1.6 * math.sin(t * 5 * math.pi)) for t in [i / 150 for i in range(151)]]
    g.line(pts[:70], INK, 2); g.line(pts[69:], BLUE, 2)

@icon('SlicerRoundIcon')
def _(g):
    g.line([(5, 20), (5, 5), (20, 5)], SOFT, 1.6)
    g.line([(9, 20), (9, 15)] + arc(15, 15, 6, 180, 270) + [(20, 9)], BLUE, 2.2)

@icon('SlicerPatternIcon')
def _(g):
    # a wall seen from the side: layers pulled out in a rhythm that moves on every row (knit)
    for k, y in enumerate((5.5, 12, 18.5)):
        x0 = 3.5 + (2.8 if k % 2 else 0)
        pts = [(x0 + 5.6 * i, y + (-1.8 if i % 2 == 0 else 1.8)) for i in range(4) if x0 + 5.6 * i < 21]
        if k % 2: pts = [(3.5, y + 0.0)] + pts + [(20.5, y)]
        g.line(pts, BLUE if k == 1 else INK, 2)

@icon('SlicerFinsIcon')
def _(g):
    # an overhanging wall and thin fins under it that break off at a narrow neck
    g.line([(3.5, 20.5), (20.5, 20.5)], SOFT, 1.5)
    g.line([(5, 20.5), (5, 10), (8.5, 5.5), (20.5, 5.5)], INK, 2.2)
    for x in (10.5, 14.5, 18.5):
        g.line([(x, 20.5), (x, 9.2)], BLUE, 1.5)
        g.dot(x, 8.0, 0.75, BLUE)

@icon('SlicerStartEndIcon')
def _(g):
    g.line(arc(11, 13, 8, 60, 335, 40), SOFT, 1.8)
    g.rrect(7.5, 9.5, 14.5, 16.5, 2.2, INK, 2)
    arrow(g, 15.5, 8.5, 20.5, 3.5, BLUE, 2)

@icon('SlicerExtrusionIcon')
def _(g):
    for i, h in enumerate((6, 10, 15, 9)):
        x = 4.6 + i * 4.6
        g.line([(x, 20), (x, 20 - h)], BLUE if i == 2 else INK, 2.6)

@icon('SlicerCheckIcon')
def _(g): g.circle(12, 12, 9, INK, 2); g.line([(7.8, 12.4), (10.8, 15.4), (16.4, 8.8)], BLUE, 2.3)

@icon('SlicerOpenIcon')
def _(g):
    for y in (6.5, 12, 17.5): g.line([(3.5, y), (12.5, y)], INK, 2)
    arrow(g, 15.5, 12, 21, 12, BLUE, 2)

# ---- slicer: one icon per component (1.2.2)
@icon('SlicerCurvesToLayersIcon')
def _(g):
    # loose curves come in from the left and are stacked into layers
    arrow(g, 3, 12, 9, 12, BLUE, 2)
    g.line([(20.5, 6.5), (12.5, 6.5), (12.5, 17.5), (20.5, 17.5)], INK, 2); g.line([(12.5, 12), (20.5, 12)], INK, 2)

@icon('SlicerRobotLinesIcon')
def _(g):
    # the path as straight moves from point to point, as the robot drives it
    p = [(4.5, 18.5), (8.5, 9), (14, 15), (19.5, 5.5)]
    g.line(p, INK, 1.9)
    for x, y in p: g.dot(x, y, 2.0, BLUE)

def portal(g, col=INK):
    """Gantry: two uprights and the beam, x 4..20."""
    g.line([(4, 20.5), (4, 4.5), (20, 4.5), (20, 20.5)], col, 2)

@icon('SlicerGantryIcon')
def _(g):
    portal(g)
    g.line([(12, 4.5), (12, 8)], INK, 2)
    g.rrect(9.3, 8, 14.7, 12.6, 1.3, INK, 2)
    g.poly([(10.6, 12.6), (13.4, 12.6), (12, 15.8)], BLUE)
    g.line([(7.5, 18.5), (16.5, 18.5)], BLUE, 2)

@icon('SlicerGingerIcon')
def _(g):
    # the Ginger One: a tall pellet hopper on the head
    g.line([(3.5, 12.5), (20.5, 12.5)], SOFT, 1.6)
    g.line([(7.5, 3.5), (16.5, 3.5), (14, 9.6), (10, 9.6)], INK, 1.9, closed=True)
    g.rrect(9.4, 9.6, 14.6, 15, 1.3, INK, 2)
    g.poly([(10.7, 15), (13.3, 15), (12, 18)], BLUE)
    g.line([(5, 20.5), (19, 20.5)], BLUE, 2)

@icon('SlicerMachineGCodeIcon')
def _(g):
    doc(g)
    g.line([(7.8, 9.5), (11.5, 9.5)], SOFT, 1.5); g.line([(7.8, 12.5), (14.2, 12.5)], SOFT, 1.5)
    g.poly([(9.4, 15), (14.6, 15), (12, 18.8)], BLUE)

@icon('SlicerPrinterSimulationIcon')
def _(g):
    portal(g)
    g.poly([(9.6, 8.6), (9.6, 17.4), (16.6, 13)], BLUE)

@icon('SlicerImportGCodeIcon')
def _(g):
    g.line([(13, 3), (8.5, 3), (7, 4.5), (7, 19.5), (8.5, 21), (17.5, 21), (19, 19.5), (19, 7), (15, 3), (15, 7), (19, 7)], INK, 1.8)
    g.line([(12.5, 11), (16, 11)], SOFT, 1.5); g.line([(12.5, 17), (16, 17)], SOFT, 1.5)
    arrow(g, 2.5, 14, 12.5, 14, BLUE, 2, 2.8)

@icon('SlicerMaterialIcon')
def _(g):
    # a heap of pellets
    for x, y in ((6.6, 17.6), (12, 17.6), (17.4, 17.6), (9.3, 12.6), (14.7, 12.6)):
        g.circle(x, y, 2.4, INK, 1.8)
    g.dot(12, 7.6, 2.6, BLUE)

@icon('SlicerMaterialFactorIcon')
def _(g):
    # a bead, its width taken with callipers
    g.line([(3.5, 5), (20.5, 5)], INK, 2)
    g.line([(5.5, 5), (5.5, 12.5)], INK, 2); g.line([(18.5, 5), (18.5, 12.5)], INK, 2)
    g.rrect(5.5, 12, 18.5, 19, 3.5, None, 0, BLUE)

@icon('SlicerMaterialFieldIcon')
def _(g):
    # the bead direction at every sample point of the part
    for i, y in enumerate((5.5, 12, 18.5)):
        for j, x in enumerate((5.5, 12, 18.5)):
            a = math.radians(-60 + 30 * (i + j))
            dx, dy = 1.4 * math.cos(a), 1.4 * math.sin(a)
            g.line([(x - dx, y - dy), (x + dx, y + dy)], BLUE if (i, j) == (1, 1) else INK, 2)

@icon('SlicerNonPlanarCheckIcon')
def _(g):
    # curved layers and the cone of the nozzle above them
    g.line(arc(12, 21, 8.5, 180, 360, 28, 3.6), SOFT, 1.8)
    g.line(arc(12, 17, 8.5, 180, 360, 28, 3.6), INK, 2)
    g.poly([(8.2, 3.5), (15.8, 3.5), (12, 11)], BLUE)

@icon('SlicerSelfSupportCheckIcon')
def _(g):
    # a wall leaning out, and the angle it may lean
    g.line([(3.5, 20.5), (20.5, 20.5)], INK, 2)
    g.line([(6, 18.5), (6, 3.5)], SOFT, 1.5)
    g.line([(6, 20.5), (17.5, 4)], INK, 2.2)
    g.line(arc(6, 20.5, 11, -90, -60, 12), BLUE, 2.2)

@icon('SlicerEnvelopeIcon')
def _(g):
    # an overhang, and the material added under it so it holds itself
    g.line([(4, 4), (20, 4), (20, 9), (13.5, 9), (13.5, 20.5), (10.5, 20.5), (10.5, 9), (4, 9)], INK, 2, closed=True)
    g.line([(4, 9), (8, 20.5)], BLUE, 2); g.line([(20, 9), (16, 20.5)], BLUE, 2)
    g.line([(8, 20.5), (10.5, 20.5)], BLUE, 2); g.line([(13.5, 20.5), (16, 20.5)], BLUE, 2)

@icon('SlicerBestAngleIcon')
def _(g):
    # tilted layers and the angle they are tilted by
    a = math.radians(-32); d = (math.cos(a), math.sin(a)); nrm = (d[1], -d[0])
    x0, y0 = 3.5, 19.5
    g.line([(x0, y0), (20.5, y0)], SOFT, 1.5)
    for k, (s0, s1) in enumerate(((0, 17.5), (5, 16.5))):
        ox, oy = x0 + nrm[0] * 6 * k, y0 + nrm[1] * 6 * k
        g.line([(ox + d[0] * s0, oy + d[1] * s0), (ox + d[0] * s1, oy + d[1] * s1)], INK, 2)
    g.line(arc(x0, y0, 12.5, -32, 0, 14), BLUE, 2.2)

@icon('SlicerDesignRulesIcon')
def _(g):
    # a ruler over the bead section
    g.rrect(3.5, 3.5, 9, 20.5, 1.5, INK, 1.9)
    for y, w in ((7.5, 2.4), (12, 3.2), (16.5, 2.4)): g.line([(3.5, y), (3.5 + w, y)], INK, 1.5)
    g.rrect(12, 4, 20, 8.6, 2.2, None, 0, BLUE)
    g.rrect(12, 10, 20, 14.6, 2.2, INK, 1.7); g.rrect(12, 16, 20, 20.6, 2.2, INK, 1.7)

# ---------------------------------------------------------------- older toolpath tools (teal)
@icon('AlignCurvesIcon')
def _(g):
    g.line([(4.5, 3.5), (4.5, 20.5)], TEAL, 2)
    for y, x in ((7, 19), (12, 14), (17, 17)): g.line([(8, y), (x, y)], INK, 2)

@icon('AlternateCurvesIcon')
def _(g): arrow(g, 4, 8.5, 20, 8.5, INK, 2); arrow(g, 20, 15.5, 4, 15.5, TEAL, 2)

@icon('BridgeCurvesIcon')
def _(g):
    g.line([(3.5, 17), (8, 17)], INK, 2); g.line([(16, 17), (20.5, 17)], INK, 2)
    g.line(arc(12, 17, 4, 180, 360, 20), TEAL, 2)

@icon('ContinuousInfillIcon')
def _(g): frame(g); g.line([(7.5, 8), (16.5, 8), (16.5, 12), (7.5, 12), (7.5, 16), (16.5, 16)], TEAL, 2)

@icon('ContinuousPathFromCurvesIcon')
def _(g): g.line(arc(12, 12, 8, -60, 250, 40), INK, 2); g.dot(16, 5.1, 2.2, TEAL)

@icon('ContinuousToolpathIcon')
def _(g):
    pts = [(4 + 14 * t, 12 - 5.5 * math.sin(2 * math.pi * t)) for t in [i / 40 for i in range(41)]]
    g.line(pts, INK, 2); g.dot(4, 12, 2.2, TEAL)
    g.line([(18, 12), (20.6, 9.6)], INK, 2); g.line([(18, 12), (21, 13.4)], INK, 2)

@icon('OptimizedToolpathIcon')
def _(g):
    p = [(5, 17.5), (10, 7), (15, 15), (19.5, 6)]
    g.line(p, INK, 2)
    for x, y in p: g.dot(x, y, 2.2, TEAL)

@icon('JoinOpenContoursIcon')
def _(g): g.line(arc(8.5, 12, 5, 90, 270, 20), INK, 2); g.line(arc(15.5, 12, 5, -90, 90, 20), INK, 2); g.line([(8.5, 7), (15.5, 7)], TEAL, 2); g.line([(8.5, 17), (15.5, 17)], TEAL, 2)

@icon('SuppressSelfIntersectionsIcon')
def _(g):
    g.line([(4, 6), (20, 18)], INK, 2); g.line([(4, 18), (9.6, 13.8)], INK, 2); g.line([(14.4, 10.2), (20, 6)], INK, 2)
    g.circle(12, 12, 3.2, TEAL, 1.8)

@icon('InfillContourIcon')
def _(g): frame(g); g.rrect(7, 7, 17, 17, 2.5, TEAL, 1.8); g.dot(12, 12, 1.7, TEAL)

@icon('CurveBoundaryInfillIcon')
def _(g):
    # any boundary curve, filled with cross lines in one go
    blob = [(12 + 8.6 * math.cos(t) + 0.9 * math.cos(3 * t), 12 + 8.2 * math.sin(t) + 0.7 * math.sin(2 * t)) for t in [2 * math.pi * i / 60 for i in range(60)]]
    g.line(blob, INK, 1.9, closed=True)
    g.line([(9.5, 6.8), (6.8, 9.5), (8.4, 15.6), (15.6, 8.4), (17.2, 14.5), (14.5, 17.2)], TEAL, 1.8)

@icon('InfillEulerTransformationIcon')
def _(g):
    frame(g)
    g.line([(7.5, 16.5), (7.5, 7.5), (12, 12), (16.5, 7.5), (16.5, 16.5), (12, 12)], TEAL, 1.8)

@icon('InfillLinesIcon')
def _(g):
    frame(g)
    for x in (8, 12, 16): g.line([(x, 7.5), (x, 16.5)], TEAL, 2)

@icon('CurvePatternSplitIcon')
def _(g):
    g.line([(3.5, 12), (8, 12)], INK, 2.2); g.line([(10.5, 12), (13.5, 12)], TEAL, 2.2); g.line([(16, 12), (20.5, 12)], INK, 2.2)
    for x in (9.25, 14.75): g.line([(x, 8.5), (x, 15.5)], SOFT, 1.4)

# ---------------------------------------------------------------- DXR, export, machine (orange)
@icon('DXRGeneratorIcon')
def _(g): doc(g); arrow(g, 11, 10, 11, 17, ORANGE, 2, 2.8)

@icon('DXRPostprocessorIcon')
def _(g): doc(g); g.line([(9.6, 11), (7.6, 13.5), (9.6, 16)], ORANGE, 1.8); g.line([(12.4, 11), (14.4, 13.5), (12.4, 16)], ORANGE, 1.8)

@icon('DXRFileHealthCheckIcon')
def _(g): doc(g); g.line([(8, 13.6), (10.4, 16), (14.2, 11)], ORANGE, 2)

@icon('DXRVariableWidthIcon')
def _(g): g.poly([(3.5, 11.2), (20.5, 7), (20.5, 17), (3.5, 12.8)], ORANGE); g.line([(3.5, 12), (20.5, 12)], INK, 1.4)

@icon('MachineSettingsIcon')
def _(g):
    for x, k in ((7, 15), (12, 8.5), (17, 13)):
        g.line([(x, 3.5), (x, 20.5)], INK, 2); g.circle(x, k, 2.3, ORANGE, 0, ORANGE)

@icon('MachineSettingsExtendedIcon')
def _(g):
    for x, k in ((6, 14), (11, 8.5)):
        g.line([(x, 3.5), (x, 20.5)], INK, 2); g.circle(x, k, 2.3, ORANGE, 0, ORANGE)
    g.line([(14.5, 12), (20.5, 12)], ORANGE, 2); g.line([(17.5, 9), (17.5, 15)], ORANGE, 2)

@icon('CadPackageExportIcon')
def _(g): g.line([(4, 13), (4, 19.5), (20, 19.5), (20, 13)], INK, 2); arrow(g, 12, 15.5, 12, 4, ORANGE, 2)

@icon('SafeIcon')
def _(g): g.line([(4, 13), (4, 19.5), (20, 19.5), (20, 13)], INK, 2); arrow(g, 12, 4, 12, 15, ORANGE, 2)

@icon('GCodeDiffCheckIcon')
def _(g):
    g.rrect(3.5, 4, 10.5, 20, 2, INK, 1.8); g.rrect(13.5, 4, 20.5, 20, 2, INK, 1.8)
    g.line([(5.8, 9), (8.2, 9)], SOFT, 1.5); g.line([(5.8, 12), (8.2, 12)], ORANGE, 1.8); g.line([(15.8, 12), (18.2, 12)], ORANGE, 1.8); g.line([(15.8, 15), (18.2, 15)], SOFT, 1.5)

@icon('GCodeERemapMultiPartIcon')
def _(g):
    g.line([(9.5, 5), (4.5, 5), (4.5, 19), (9.5, 19)], INK, 2); g.line([(4.5, 12), (8.5, 12)], INK, 2)
    arrow(g, 12.5, 12, 20.5, 12, ORANGE, 2)

@icon('FastGCodeDxrPreviewIcon')
def _(g): g.line(arc(12, 12, 9, 200, 340, 24, 7) + arc(12, 12, 9, 20, 160, 24, 7), INK, 1.9, closed=True); g.dot(12, 12, 2.8, ORANGE)

@icon('SuperPrintpathPreviewIcon')
def _(g):
    g.line(arc(12, 9.5, 8.5, 200, 340, 24, 6) + arc(12, 9.5, 8.5, 20, 160, 24, 6), INK, 1.9, closed=True); g.dot(12, 9.5, 2.4, ORANGE)
    g.line([(6, 17.5), (18, 17.5)], SOFT, 1.6); g.line([(8, 20.5), (16, 20.5)], SOFT, 1.6)

@icon('CustomPreviewLineweightsIcon')
def _(g): g.line([(4, 6), (20, 6)], INK, 1.2); g.line([(4, 11.5), (20, 11.5)], INK, 2.4); g.line([(4.6, 18), (19.4, 18)], ORANGE, 3.8)

@icon('OverlapTesterVariableWidthIcon')
def _(g): g.rrect(3, 5.5, 16, 13.5, 4, INK, 1.9); g.rrect(8, 10.5, 21, 18.5, 4, ORANGE, 1.9)

@icon('SurfaceThicknessHeatmapIcon')
def _(g):
    for i, a in enumerate((70, 130, 190, 255)):
        g.rrect(3.5 + i * 4.4, 6 + (3 - i) * 2.2, 6.9 + i * 4.4, 20, 1.2, None, 0, ORANGE[:3] + (a,))

@icon('FeedrateIcon')
def _(g): g.line(arc(12, 15, 9, 180, 360, 30), INK, 2); g.line([(12, 15), (16.8, 8.6)], ORANGE, 2.2); g.dot(12, 15, 1.9, INK)

# ---------------------------------------------------------------- CNC (green)
@icon('CNCProgramIcon')
def _(g): g.line([(12, 3.5), (12, 9)], INK, 3.2); g.poly([(9.4, 9), (14.6, 9), (12, 13)], INK); g.line(zigzag(4.5, 19.5, (16, 20)), GREEN, 2)

@icon('CNCCutterSelectorIcon')
def _(g):
    # three end mills side by side, the picked one green: flat, ball, V
    for x, col in ((6, INK), (12, GREEN), (18, INK)): g.line([(x, 3.5), (x, 9)], col, 2.2)
    g.rrect(4.4, 9, 7.6, 19.5, 0.6, None, 0, INK)
    g.rrect(10.4, 9, 13.6, 20.5, 1.6, None, 0, GREEN)
    g.poly([(16.4, 9), (19.6, 9), (19.6, 16), (18, 20), (16.4, 16)], INK)

@icon('CNCCutterIcon')
def _(g):
    # one ball cutter
    g.line([(12, 3), (12, 8.5)], INK, 3.4)
    g.rrect(8.6, 8.5, 15.4, 21, 3.4, None, 0, GREEN)

@icon('CNCRoughFinishIcon')
def _(g):
    # the terraces of the thick cutter, the smooth line of the fine one
    g.line([(3, 8), (7, 8), (7, 12.4), (11.4, 12.4), (11.4, 16.6), (16, 16.6), (16, 12.4), (21, 12.4)], INK, 1.9)
    g.line([(3, 13.6), (5.4, 14.2), (7.6, 16.4), (10.4, 20), (13.6, 21), (16.6, 20), (18.8, 17.4), (21, 16.8)], GREEN, 2.1)
    g.line([(13.8, 3), (13.8, 11)], GREEN, 3)

@icon('CNCReliefIcon')
def _(g):
    # scales on a plate
    g.poly([(2.5, 13), (12, 7.5), (21.5, 13), (12, 18.5)], INK)
    g.line([(2.5, 16.4), (12, 21.6), (21.5, 16.4)], INK, 1.8)
    for x, y in ((12, 9.8), (8, 12.2), (16, 12.2), (12, 14.6)):
        g.d.pieslice([(x - 2.4) * S, (y - 2.2) * S, (x + 2.4) * S, (y + 2.2) * S], 180, 360, fill=GREEN)

# ---- weaving
def _pair(g, a, col, phase=0, w=2.0, k=1.0):
    for q, off in ((INK, -2.6), (col, 2.6)):
        g.line([(3 + i * 0.5, 12 + off + a * math.sin(i * 0.5 / 18 * 2 * math.pi * k + phase)) for i in range(37)], q, w)

@icon('SlicerWeaveZonesIcon')
def _(g):
    # two beads that come together, the place marked
    for m in (-1, 1):
        g.line([(3 + i * 0.5, 12 + m * (2.0 + 5.4 * ((i * 0.5 - 9) / 9) ** 2)) for i in range(37)], INK, 2.1)
    g.circle(12, 12, 5.2, BLUE, 1.9)

@icon('SlicerWeaveIcon')
def _(g):
    # two lines that cross like a braid
    for q, ph in ((INK, 0), (BLUE, math.pi)):
        g.line([(3 + i * 0.5, 12 + 5 * math.sin(i * 0.5 / 18 * 2 * math.pi * 1.5 + ph)) for i in range(37)], q, 2.4)

@icon('SlicerWeaveVariantsIcon')
def _(g):
    # three seams one above the other: straight, wave, teeth
    g.line([(3.5, 5), (20.5, 5)], INK, 2)
    g.line([(3.5 + i * 0.5, 12 + 2.2 * math.sin(i * 0.5 / 17 * 2 * math.pi * 2)) for i in range(35)], BLUE, 2)
    g.line([(3.5, 20), (8, 20), (9.5, 17), (11, 20), (14, 20), (15.5, 17), (17, 20), (20.5, 20)], INK, 2)

@icon('SlicerWeaveTestIcon')
def _(g):
    # a coupon pulled apart across the seam
    g.rrect(7, 5, 11.4, 19, 1.4, INK, 1.9); g.rrect(12.6, 5, 17, 19, 1.4, INK, 1.9)
    g.line([(5.4, 12), (2, 12)], BLUE, 2.2); g.line([(18.6, 12), (22, 12)], BLUE, 2.2)
    g.poly([(0.6, 12), (4, 9.4), (4, 14.6)], BLUE); g.poly([(23.4, 12), (20, 9.4), (20, 14.6)], BLUE)

@icon('SlicerJointIcon')
def _(g):
    # two surfaces and the springs between them
    g.line([(5, 3.5), (5, 20.5)], INK, 2.4); g.line([(19, 3.5), (19, 20.5)], INK, 2.4)
    for y in (7, 12, 17):
        g.line([(5, y), (8, y), (9.5, y - 2), (12, y + 2), (14.5, y - 2), (16, y), (19, y)], BLUE, 1.6)

# ---- reshaping
@icon('SlicerShapeFieldIcon')
def _(g):
    # a wanted top over the plan
    g.line([(3, 20), (21, 20)], SOFT, 1.6)
    for i, h in enumerate((5, 9, 13, 9, 5)):
        x = 4 + 4 * i; g.line([(x, 20), (x, 20 - h)], INK, 1.8); g.dot(x, 20 - h, 1.7, BLUE)

@icon('SlicerReshapeIcon')
def _(g):
    # laps that fan out
    for k in range(5):
        y0 = 20 - k * 3.9; y1 = 20 - k * 1.5
        g.line([(3 + i, y0 + (y1 - y0) * (i / 18) ** 0.8) for i in range(19)], BLUE if k == 4 else INK, 1.9)

@icon('SlicerCompareIcon')
def _(g):
    # two shapes side by side, one better
    g.poly([(2.5, 20), (2.5, 12), (10.5, 12), (10.5, 20)], INK)
    g.poly([(13.5, 20), (13.5, 6), (21.5, 15), (21.5, 20)], BLUE)

@icon('SlicerReshapeCodeIcon')
def _(g):
    doc(g)
    for k in range(3):
        g.line([(8, 17.4 - k * 3.4), (16, 17.4 - k * 1.4)], BLUE if k == 2 else SOFT, 1.7)

@icon('SlicerMultiAxisIcon')
def _(g):
    # a tilted nozzle square to a slope, and a tick
    g.line([(3, 20), (20, 13)], INK, 2)
    g.poly([(12.2, 15), (6.6, 8.8), (11.8, 6.6)], BLUE)
    g.line([(14.2, 6.4), (16.6, 8.8), (21.4, 3.4)], INK, 2)

# ---- analysis
@icon('SlicerShellsIcon')
def _(g):
    # a bead section and the surface through its middle
    for y in (6, 12, 18): g.rrect(4, y - 2.4, 13, y + 2.4, 2.4, INK, 1.7)
    g.line([(8.5, 2.5), (8.5, 21.5)], BLUE, 2.2)
    g.line([(16, 12), (21, 12)], BLUE, 2); g.poly([(22.5, 12), (19, 9.6), (19, 14.4)], BLUE)

@icon('SlicerResultFieldIcon')
def _(g):
    # a strip with its weak place
    g.rrect(8, 2.5, 16, 21.5, 2.2, INK, 2)
    g.poly([(8.8, 20.7), (15.2, 20.7), (15.2, 14.5), (8.8, 16.5)], BLUE)
    g.line([(8.8, 11), (15.2, 9.4)], SOFT, 1.5)

@icon('SlicerRecordIcon')
def _(g):
    doc(g)
    g.line([(8, 16), (10, 13.4), (12.4, 15), (16, 10.4)], BLUE, 1.9)
    g.dot(16, 10.4, 1.4, BLUE)

@icon('CNCPlateIcon')
def _(g):
    # a plate in perspective, the model in its middle
    g.poly([(2.5, 13), (12, 7.5), (21.5, 13), (12, 18.5)], INK)
    g.line([(2.5, 16.4), (12, 21.6), (21.5, 16.4)], INK, 1.8)
    g.poly([(7.6, 13), (12, 10.4), (16.4, 13), (12, 15.6)], GREEN)

@icon('CNCQuickStartIcon')
def _(g):
    # the cutter, and a play sign
    g.line([(8, 3), (8, 9)], INK, 3.2); g.rrect(5.4, 9, 10.6, 20, 2.6, None, 0, INK)
    g.poly([(13.4, 8), (21.5, 13.5), (13.4, 19)], GREEN)

@icon('CncUtilityOrientIcon')
def _(g):
    g.rrect(8, 8, 16, 16, 1.8, INK, 2); g.line(arc(12, 12, 9, 200, 320, 20), GREEN, 2)
    g.line([(18.9, 6.2), (19.2, 2.8)], GREEN, 2); g.line([(18.9, 6.2), (15.6, 6.4)], GREEN, 2)

@icon('CncUtilityBBoxIcon')
def _(g):
    g.rrect(7, 7, 17, 17, 1.5, INK, 2)
    for (x, y, dx, dy) in ((3.5, 3.5, 1, 1), (20.5, 3.5, -1, 1), (3.5, 20.5, 1, -1), (20.5, 20.5, -1, -1)):
        g.line([(x + 3 * dx, y), (x, y), (x, y + 3 * dy)], GREEN, 1.8)

@icon('CncUtilitySliceIcon')
def _(g):
    g.rrect(4, 5, 20, 19, 2, INK, 2)
    for y in (9.7, 14.3): g.line([(4.5, y), (19.5, y)], GREEN, 1.8)

@icon('CncUtilitySplitIcon')
def _(g): g.rrect(3.5, 6, 10.5, 18, 2, INK, 2); g.rrect(13.5, 6, 20.5, 18, 2, INK, 2); g.line([(12, 3.5), (12, 20.5)], GREEN, 1.6)

@icon('CncUtilityDepthIcon')
def _(g): g.line([(3.5, 8), (9, 8), (9, 18), (20.5, 18)], INK, 2); arrow(g, 15, 5, 15, 14, GREEN, 2, 2.8)

@icon('CncUtilityBlockIcon')
def _(g):
    g.line([(12, 3.5), (20, 8), (20, 16.5), (12, 21), (4, 16.5), (4, 8)], INK, 2, closed=True)
    g.line([(4, 8), (12, 12.5), (20, 8)], GREEN, 1.8); g.line([(12, 12.5), (12, 21)], GREEN, 1.8)

@icon('CncUtilityFixtureIcon')
def _(g):
    g.rrect(7.5, 9, 16.5, 17, 1.5, INK, 2)
    g.line([(3.5, 6), (3.5, 20), (6.5, 20)], GREEN, 2); g.line([(20.5, 6), (20.5, 20), (17.5, 20)], GREEN, 2)
    g.line([(3.5, 6), (9, 6)], GREEN, 2); g.line([(20.5, 6), (15, 6)], GREEN, 2)

@icon('CncUtilityBomIcon')
def _(g):
    for y in (6.5, 12, 17.5): g.dot(5, y, 1.5, GREEN); g.line([(9, y), (20, y)], INK, 2)

@icon('CncUtilityExportIcon')
def _(g): g.line([(4, 13), (4, 19.5), (20, 19.5), (20, 13)], INK, 2); arrow(g, 12, 15.5, 12, 4, GREEN, 2)

# ---------------------------------------------------------------- one icon per component (2026-11-30)
# the panel and the result of a group: before, hand-drawn on a dark chip
@icon('ControlPanelIcon')
def _(g):
    # a panel with its settings: three short sliders in a frame
    g.rrect(3, 3, 21, 21, 3.2, INK, 2)
    for y, k in ((8, 13.8), (12, 9.4), (16, 15.4)):
        g.line([(6.5, y), (17.5, y)], SOFT, 1.6); g.circle(k, y, 1.9, BLUE, 0, BLUE)

@icon('ResultIcon')
def _(g):
    # what the group gives: a check and the lines of the report
    g.rrect(3, 3, 21, 21, 3.2, INK, 2)
    g.line([(6.4, 9.6), (8.4, 11.6), (11.8, 7.2)], BLUE, 2.1)
    g.line([(13.6, 9.4), (17.6, 9.4)], INK, 1.8)
    g.line([(6.6, 15.4), (17.6, 15.4)], SOFT, 1.6)

@icon('SlicerPathHeatIcon')
def _(g):
    # a path coloured by a value, and its colour bar
    g.line([(3.5, 18), (7, 9), (10.5, 15), (14, 6)], INK, 2)
    g.line([(14, 6), (15.4, 9.6)], BLUE, 2)
    g.rrect(18, 3.5, 21, 20.5, 1.2, INK, 1.6)
    g.rrect(18.8, 4.3, 20.2, 10.5, 0.4, None, 0, BLUE)

@icon('SlicerResultViewIcon')
def _(g):
    # the part as it was (faint) and as it bends under load
    g.rrect(3, 9, 21, 15, 1.5, SOFT, 1.6)
    g.line(arc(12, 4, 13.5, 132, 48, 28, 10.5), INK, 2)
    g.line(arc(12, 10, 13.5, 132, 48, 28, 10.5), BLUE, 2)

def play_badge(g):
    """The small play sign of the Quick Start examples, bottom right."""
    g.poly([(15.4, 13.6), (22, 17.6), (15.4, 21.6)], BLUE)

@icon('QuickStartExample1Icon')
def _(g):
    # flat layers
    for y, half in ((5.5, 6), (9.5, 7.5), (13.5, 7.5), (17.5, 6)): g.line([(9.5 - half, y), (9.5 + half, y)], INK, 2)
    play_badge(g)

@icon('QuickStartExample2Icon')
def _(g):
    # layers that bend along a guide surface
    for cy, col in ((6.5, INK), (11, INK), (15.5, SOFT)): g.line(arc(9.5, cy + 4, 7.5, 200, 340, 20, 4), col, 2)
    play_badge(g)

@icon('QuickStartExample3Icon')
def _(g):
    # a part that grows along a bent axis, its layers square to the axis
    g.line(arc(2.5, 22, 7, 272, 335, 16), INK, 2); g.line(arc(2.5, 22, 15, 272, 335, 16), INK, 2)
    for t in (284, 303, 322): g.line([(2.5 + 7 * math.cos(math.radians(t)), 22 + 7 * math.sin(math.radians(t))), (2.5 + 15 * math.cos(math.radians(t)), 22 + 15 * math.sin(math.radians(t)))], BLUE if t == 303 else SOFT, 1.7)
    play_badge(g)

@icon('QuickStartExample4Icon')
def _(g):
    # a plate with an opening, and the wave between them
    g.rrect(2.5, 3, 16.5, 17, 3, INK, 2)
    g.circle(9.5, 10, 2.4, INK, 1.8)
    g.line([(5.5 + i * 0.2, 10 + 4.2 * math.sin(i * 0.2 / 8 * 2 * math.pi)) for i in range(41)], BLUE, 1.6)
    play_badge(g)

@icon('QuickStartExample5Icon')
def _(g):
    # a block that leans, cut in layers that lean with it
    g.line([(3, 18), (9, 4), (16, 4), (10, 18)], INK, 2, closed=True)
    for y in (8.5, 13): g.line([(3 + (18 - y) * 6 / 14 + 0.6, y), (10 + (18 - y) * 6 / 14 - 0.6, y)], SOFT, 1.5)
    play_badge(g)

@icon('QuickStartExample6Icon')
def _(g):
    # one block, model in and path out
    g.rrect(3, 3, 16, 16, 2.8, INK, 2)
    g.line([(6.2, 9.6), (8.6, 12), (12.8, 6.8)], BLUE, 2.1)
    play_badge(g)

@icon('QuickStartExample7Icon')
def _(g):
    # a head with rings that follow its surface
    g.line(arc(9.5, 9.5, 6.5, 0, 360, 40, 7), INK, 2, closed=True)
    for cy, rx in ((5.5, 4.6), (9.5, 6.4), (13.5, 4.8)): g.line(arc(9.5, cy, rx, 0, 180, 16, 1.4), SOFT, 1.4)
    g.line([(7.5, 16.5), (7.5, 19.5), (11.5, 19.5), (11.5, 16.5)], INK, 1.8)
    play_badge(g)

@icon('QuickStartExample8Icon')
def _(g):
    # a vase with waves in its wall
    left = [(5 + 1.2 * math.sin(i / 20 * 4 * math.pi), 3 + 16 * i / 20) for i in range(21)]
    right = [(14 - 1.2 * math.sin(i / 20 * 4 * math.pi), 3 + 16 * i / 20) for i in range(21)]
    g.line(left, INK, 2); g.line(right, INK, 2); g.line([(5, 19), (14, 19)], INK, 2)
    g.line(arc(9.5, 3, 4.5, 0, 180, 12, 1.2), SOFT, 1.4)
    play_badge(g)

@icon('FanScheduleIcon')
def _(g):
    # a fan, and the steps of its speed over the layers
    for a in (90, 210, 330):
        r = math.radians(a)
        g.line([(8 + 1.6 * math.cos(r), 9 + 1.6 * math.sin(r)), (8 + 5.4 * math.cos(r + 0.5), 9 + 5.4 * math.sin(r + 0.5))], INK, 2.6)
    g.dot(8, 9, 1.8, INK)
    g.line([(3.5, 20.5), (9, 20.5), (9, 17), (14.5, 17), (14.5, 13.5), (20.5, 13.5)], ORANGE, 2)

@icon('CNCToolMagazineIcon')
def _(g):
    # the magazine: a rail with its places, cutters hanging in them, one marked
    g.line([(2.5, 6), (21.5, 6)], INK, 2.2)
    for x, col in ((5.5, INK), (12, GREEN), (18.5, INK)):
        g.line([(x, 6), (x, 9.5)], col, 2.4)
        g.rrect(x - 2, 9.5, x + 2, 19.5 if col == GREEN else 17.5, 1.8, None, 0, col)

@icon('CNCCutterLibraryIcon')
def _(g):
    # a shelf of cutters: flat, ball and V
    g.line([(2.5, 20.5), (21.5, 20.5)], INK, 2)
    g.line([(6, 4), (6, 8)], INK, 2.4); g.rrect(4, 8, 8, 18.5, 0.6, None, 0, INK)
    g.line([(12, 4), (12, 8)], INK, 2.4); g.rrect(10, 8, 14, 18.5, 2, None, 0, GREEN)
    g.line([(18, 4), (18, 8)], INK, 2.4); g.poly([(16, 8), (20, 8), (20, 13), (18, 18.5), (16, 13)], INK)

@icon('CNCSaveCutterIcon')
def _(g):
    # a cutter of one's own, saved into the library
    g.line([(8, 2.5), (8, 6.5)], INK, 2.4); g.rrect(6, 6.5, 10, 14.5, 2, None, 0, INK)
    g.line([(16, 4), (16, 13.5)], GREEN, 2.2); g.line([(12.8, 10.5), (16, 13.8), (19.2, 10.5)], GREEN, 2.2)
    g.line([(3.5, 15), (3.5, 20.5), (20.5, 20.5), (20.5, 15)], INK, 2)

# ---------------------------------------------------------------- utilities (purple)
@icon('DateTimestampIcon')
def _(g): g.circle(12, 12, 9, INK, 2); g.line([(12, 7), (12, 12), (15.6, 14.2)], PURPLE, 2)

@icon('DesktopPathIcon')
def _(g): g.rrect(3, 4.5, 21, 16, 2.2, INK, 2); g.line([(12, 16), (12, 20)], INK, 2); g.line([(8, 20), (16, 20)], PURPLE, 2)

@icon('FastDeconstructPointIcon')
def _(g): g.line([(12, 13), (12, 3.5)], INK, 2); g.line([(12, 13), (4, 18.5)], INK, 2); g.line([(12, 13), (20, 18.5)], INK, 2); g.dot(12, 13, 2.6, PURPLE)

@icon('RTreeClosestPointIcon')
def _(g):
    for x, y in ((5, 6), (19, 7), (17, 18), (6, 18.5)): g.dot(x, y, 1.6, INK)
    g.line([(9, 12), (14.5, 10.5)], PURPLE, 1.8); g.dot(9, 12, 2.3, PURPLE); g.dot(14.5, 10.5, 1.6, INK)

@icon('RTreeSortIcon')
def _(g):
    p = [(5, 18), (8.5, 8), (13, 15), (18.5, 6)]
    g.line(p, PURPLE, 1.6)
    for i, (x, y) in enumerate(p): g.dot(x, y, 1.4 + i * 0.45, INK)

@icon('StreamFreezeIcon')
def _(g):
    g.circle(12, 12, 9, INK, 2); g.line([(9.6, 8), (9.6, 16)], PURPLE, 2.4); g.line([(14.4, 8), (14.4, 16)], PURPLE, 2.4)


@icon('SlicerEasyIcon')
def _(g):
    g.rrect(3.5, 3.5, 20.5, 20.5, 4.5, INK, 2)
    g.line([(8, 12.4), (11, 15.4), (16.4, 8.6)], BLUE, 2.4)


@icon('SlicerPlannerIcon')
def _(g):
    # one start, three ways to go on, the chosen one in blue: the planner compares paths and takes the best
    g.line([(8.6, 12), (12.6, 6.2), (20, 6.2)], SOFT, 1.7)
    g.line([(8.6, 12), (12.6, 17.8), (20, 17.8)], SOFT, 1.7)
    g.line([(4, 12), (8.6, 12)], INK, 2.1)
    g.line([(8.6, 12), (19.2, 12)], BLUE, 2.3)
    g.dot(4, 12, 1.9, INK); g.dot(20, 12, 2.0, BLUE)


# ---- robot
@icon('RobotArmIcon')
def _(g):
    g.line([(5, 20), (11, 20)], INK, 2.4); g.line([(8, 20), (8, 14.5), (14, 7), (19, 10)], INK, 2)
    g.dot(8, 14.5, 2.0, ORANGE); g.dot(14, 7, 2.0, ORANGE); g.dot(19, 10, 1.6, INK)


@icon('RobotToolIcon')
def _(g):
    g.rrect(7, 3.5, 17, 9.5, 1.6, INK, 2); g.line([(12, 9.5), (12, 14)], INK, 3); g.poly([(9.2, 14), (14.8, 14), (12, 18.2)], INK)
    g.line([(6, 20.5), (18, 20.5)], ORANGE, 2); g.dot(12, 20.5, 1.7, ORANGE)


@icon('RobotCellIcon')
def _(g):
    g.rrect(3, 3, 21, 21, 3, SOFT, 1.6)
    g.line([(7, 17.5), (7, 13), (11.5, 8.5), (15, 11)], INK, 2); g.dot(7, 13, 1.7, ORANGE)
    g.line([(13, 17.5), (19, 17.5)], ORANGE, 2.2)


@icon('RobotProgramIcon')
def _(g):
    doc(g); g.line([(8, 16.5), (8, 13.5), (10.8, 10.8), (13.4, 12.6)], ORANGE, 1.8); g.dot(8, 13.5, 1.3, ORANGE)


@icon('RobotSimulationIcon')
def _(g):
    # the arm, played
    g.line([(3.5, 20), (9.5, 20)], INK, 2.4); g.line([(6.5, 20), (6.5, 14), (11, 7.5), (15.5, 9.5)], INK, 2)
    g.dot(6.5, 14, 1.7, INK); g.dot(11, 7.5, 1.7, INK)
    g.poly([(13.4, 12.6), (13.4, 20.4), (20.4, 16.5)], ORANGE)


@icon('RobotCellGeometryIcon')
def _(g):
    # the cell: floor and fence, the robot's pedestal in it
    g.line([(3.5, 20.5), (7.5, 13.5), (20.5, 13.5), (16.5, 20.5)], INK, 1.8, closed=True)
    for x in (7.5, 14, 20.5): g.line([(x, 13.5), (x, 4)], SOFT, 1.5)
    g.line([(7.5, 4), (20.5, 4)], SOFT, 1.5)
    g.rrect(10, 11.5, 14.5, 17.5, 1, None, 0, ORANGE)


@icon('RobotExternalAxisIcon')
def _(g):
    # a turntable above, a rail with its carriage below
    g.line(arc(12, 7.5, 7.5, 0, 360, 40, 3), INK, 1.9, closed=True); g.dot(12, 7.5, 1.6, ORANGE)
    g.line([(3.5, 17), (20.5, 17)], INK, 1.8); g.line([(3.5, 20.5), (20.5, 20.5)], INK, 1.8)
    g.rrect(6.5, 14, 12.5, 18.5, 1.2, None, 0, ORANGE)


def helix(n, turns=3.0, steps=720):
    """One continuous line climbing in loops: a print in vase mode. Returns (x, y, depth) in pixels."""
    pts = []
    for i in range(steps + 1):
        t = i / steps
        a = 2 * math.pi * turns * t - math.pi * 0.25
        pts.append((n * (0.5 + 0.30 * math.cos(a)), n * (0.735 - 0.40 * t + 0.085 * math.sin(a)), math.sin(a)))
    return pts


def logo(size):
    """Dark rounded square with ONE continuous line that climbs in loops and ends at the nozzle:
    the single-line print path this slicer is about. The newest loop is blue."""
    k = 4
    n = size * k
    img = Image.new('RGBA', (n, n), (0, 0, 0, 0))
    grad = Image.new('RGBA', (n, n))
    gd = ImageDraw.Draw(grad)
    top, bottom = (28, 36, 54), (10, 14, 24)
    for y in range(n):
        t = y / (n - 1)
        gd.line([(0, y), (n, y)], fill=tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)) + (255,))
    mask = Image.new('L', (n, n), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, n - 1, n - 1], radius=int(n * 0.225), fill=255)
    img.paste(grad, (0, 0), mask)
    d = ImageDraw.Draw(img)
    w = n * 0.052
    pts = helix(n)
    last = len(pts) - 1
    # back halves first (dimmer), then the front halves on top, so the loops read as a coil
    for front in (False, True):
        for i, (x, y, depth) in enumerate(pts):
            if (depth >= 0) != front: continue
            t = i / last
            if t > 2.0 / 3.0: col = (10, 132, 255, 255) if front else (8, 92, 190, 255)
            else:
                v = int(150 + 105 * t * 1.5) if front else int(88 + 50 * t * 1.5)
                col = (v, v, min(255, v + 6), 255)
            d.ellipse([x - w / 2, y - w / 2, x + w / 2, y + w / 2], fill=col)
    # nozzle: a white dot where the line ends
    x, y, _ = pts[-1]
    r = n * 0.045
    d.ellipse([x - r, y - r, x + r, y + r], fill=(255, 255, 255, 255))
    return img.resize((size, size), Image.LANCZOS)


def tab_icon():
    """24 px version for the Grasshopper tab: the three loops without the dark ground."""
    g = G()
    for cy, col in ((17.2, SOFT), (12.6, INK), (8, BLUE)):
        g.line(arc(12, cy, 8.4, 0, 360, 48, 3.1), col, 2, closed=True)
    return g.img


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for name, fn in ICONS.items():
        g = G(); fn(g); g.save(name + '.png')
    if SIZE != 24:
        print(len(ICONS), f'icons written at {SIZE} px')   # Grasshopper 2 sizes: no logo, no tab icon
        raise SystemExit
    logo(256).save(os.path.join(HERE, '..', 'icon.png'))
    logo(256).save(os.path.join(OUT, 'plugin-icon.png'))
    logo(1024).save(os.path.join(HERE, '..', '..', 'docs', 'logo-1024.png'))
    finish(tab_icon()).save(os.path.join(OUT, 'LARGERslicer_24x24.png'))
    print(len(ICONS), 'icons, logo and tab icon written')
