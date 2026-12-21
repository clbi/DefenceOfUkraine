"""Interface art: icons, symbols, cursors, markers, emblems, app icon, menu picture."""
import math

import numpy as np
from PIL import Image

import palette as P
import terrain
from canvas import Sprite, darken, mix, polar

W = (255, 255, 255)
DARK = P.OUTLINE
GOOD = (92, 214, 255)
BAD = (255, 92, 60)


# Player symbols -------------------------------------------------------------

def _symbol(name):
    s = Sprite(24, 24, True)
    if name == "triangle":
        s.poly([(0, -9.5), (10, 8), (-10, 8)], W)
    elif name == "square":
        s.rect(-8, -8, 8, 8, W)
    elif name == "ring":
        s.ring(0, 0, 9.5, 4.4, W)
    elif name == "cross":
        s.rect(-9.5, -3.2, 9.5, 3.2, W)
        s.rect(-3.2, -9.5, 3.2, 9.5, W)
    return s


# Icons: white shapes on 32x32, tinted by the interface theme ----------------

def _arrow(s, x0, y0, x1, y1, width=3, head=6):
    a = math.degrees(math.atan2(y1 - y0, x1 - x0))
    s.line([(x0, y0), polar(x1, y1, -head * 0.8, a)], width, W)
    s.poly([(x1, y1), polar(x1, y1, head * 1.35, a + 145), polar(x1, y1, head * 1.35, a - 145)], W)


def _bubble(s, dots):
    s.rect(-12, -10, 12, 6, W, r=4)
    s.poly([(-7, 5), (-7, 12), (1, 5)], W)
    for x in dots:
        s.ellipse(x, -2, 1.8, color=DARK)


def _person(s, x, y, k=1.0):
    s.ellipse(x, y - 5 * k, 4.6 * k, color=W)
    s.ellipse(x, y + 7 * k, 8 * k, 6.5 * k, W)


def _speaker(s):
    s.poly([(-12, -4), (-7, -4), (-1, -10), (-1, 10), (-7, 4), (-12, 4)], W)


def _bolt(s, color=W):
    s.poly([(3, -13), (-8, 2), (-1, 2), (-4, 13), (8, -3), (1, -3)], color)


def _credits(s):
    s.poly([(0, -13), (9, -4), (5, 12), (-5, 12), (-9, -4)], P.CRYSTAL)
    s.poly([(0, -13), (-9, -4), (-2, -2)], P.CRYSTAL_LIGHT)
    s.poly([(-9, -4), (-2, -2), (-5, 12)], mix(P.CRYSTAL, P.CRYSTAL_LIGHT, 0.5))
    s.poly([(9, -4), (-2, -2), (5, 12)], P.CRYSTAL_DARK)


def _warning(s):
    s.poly([(0, -13), (14, 11), (-14, 11)], P.HAZARD)
    s.rect(-1.6, -5, 1.6, 4, DARK)
    s.ellipse(0, 7.4, 1.8, color=DARK)


def _shield(s):
    s.poly([(0, -13), (11, -9), (10, 3), (0, 13), (-10, 3), (-11, -9)], W)


def _wrench(s):
    s.line([(-9, 9), (4, -4)], 5, W)
    s.ellipse(6, -6, 7, color=W)
    s.poly([(5, -5), (8, -15), (15, -8)], (0, 0, 0, 0))
    s.poly([(6, -6), (9, -14), (14, -9)], DARK)


def _gear(s):
    for a in range(0, 360, 45):
        s.line([polar(0, 0, 7, a), polar(0, 0, 11, a)], 4.4, W)
    s.ellipse(0, 0, 9, color=W)
    s.ellipse(0, 0, 4, color=DARK)


def _crosshair(s, color=W):
    s.ring(0, 0, 9, 2.4, color)
    for a in range(0, 360, 90):
        s.line([polar(0, 0, 5, a), polar(0, 0, 13, a)], 2.2, color)


def _hourglass(s):
    s.poly([(-8, -12), (8, -12), (0, 0)], W)
    s.poly([(-8, 12), (8, 12), (0, 0)], W)
    s.rect(-10, -13.5, 10, -10.5, W)
    s.rect(-10, 10.5, 10, 13.5, W)


def _bars(s, lit):
    for i in range(4):
        x = -13 + i * 7
        s.rect(x, 9 - i * 6, x + 5, 12, W if i < lit else (255, 255, 255, 80))


def _eye(s):
    s.poly([polar(0, 6, 14.5, a) for a in range(205, 340, 9)] + [polar(0, -6, 14.5, a) for a in range(25, 160, 9)], W)
    s.ellipse(0, 0, 4.6, color=DARK)
    s.ellipse(0, 0, 2, color=W)


def _skull(s):
    s.ellipse(0, -3, 10.5, 9.5, W)
    s.rect(-5.5, 3, 5.5, 11, W, r=1)
    for x in (-4.2, 4.2):
        s.ellipse(x, -2, 2.8, color=DARK)
    for x in (-2, 2):
        s.rect(x - 0.6, 6, x + 0.6, 11, DARK)


def _crown(s):
    s.poly([(-12, -7), (-5.5, 0), (0, -11), (5.5, 0), (12, -7), (10, 9), (-10, 9)], W)


def _icon_drawers():
    def bubble_team(s):
        _bubble(s, ())
        for x in (-5, 5):
            s.ellipse(x, -4.5, 2, color=DARK)
            s.ellipse(x, 1, 3.4, 2.6, DARK)

    def sound_on(s):
        _speaker(s)
        for r in (6, 11):
            s.ring(0, 0, r, 2.2, W, start=-45, end=45)

    def sound_off(s):
        _speaker(s)
        s.line([(3, -5), (12, 5)], 2.4, W)
        s.line([(12, -5), (3, 5)], 2.4, W)

    def power_low(s):
        _bolt(s, P.HAZARD)
        s.line([(-11, -11), (11, 11)], 3, BAD)

    def under_attack(s):
        _shield(s)
        s.poly([(2, -8), (-5, 1), (-1, 1), (-3, 8), (5, -2), (1, -2)], BAD)

    def move(s):
        _arrow(s, -11, 0, 13, 0, 4, 9)

    def attack_move(s):
        s.ring(4, 0, 7.4, 2.2, W)
        for a in range(0, 360, 90):
            s.line([polar(4, 0, 4.5, a), polar(4, 0, 10.4, a)], 1.8, W)
        s.line([(-13, 0), (-6, 0)], 3, W)

    def stop(s):
        s.poly([polar(0, 0, 12.5, a) for a in range(22, 382, 45)], W)
        s.rect(-5, -5, 5, 5, DARK)

    def sell(s):
        s.ring(0, 0, 12, 2.6, W)
        s.line([(4.5, -5), (0, -7), (-4, -4), (4, 3.5), (0, 7), (-4.5, 5)], 2.4, W)
        s.line([(0, -9), (0, 9)], 1.6, W)

    def harvest(s):
        for x, h in ((-7, 13), (0, 20), (7, 15)):
            s.poly([(x, 10 - h), (x + 4, 10 - h * 0.55), (x + 2.4, 11), (x - 2.4, 11), (x - 4, 10 - h * 0.55)], W)
            s.line([(x, 11 - h), (x, 10)], 0.7, DARK)

    def deploy(s):
        s.rect(-12, 6, 12, 11, W, r=1)
        _arrow(s, 0, -13, 0, 4, 3.6, 7)

    def rally(s):
        s.rect(-8, -13, -5.4, 13, W)
        s.poly([(-5, -12), (11, -6.5), (-5, -1)], W)

    def pause(s):
        s.rect(-8, -10, -2.5, 10, W)
        s.rect(2.5, -10, 8, 10, W)

    def play(s):
        s.poly([(-7, -11), (11, 0), (-7, 11)], W)

    def fast_forward(s):
        s.poly([(-12, -10), (0, 0), (-12, 10)], W)
        s.poly([(0, -10), (12, 0), (0, 10)], W)

    def ready(s):
        s.line([(-10, 1), (-3, 8), (10, -8)], 4.4, W)

    def disconnected(s):
        _bars(s, 0)
        s.line([(-11, -11), (11, 11)], 3, BAD)

    def human(s):
        _person(s, 0, 0)

    def computer(s):
        s.rect(-9, -8, 9, 7, W, r=2)
        s.rect(-0.8, -13, 0.8, -8, W)
        s.ellipse(0, -13, 1.8, color=W)
        for x in (-4, 4):
            s.ellipse(x, -2, 2, color=DARK)
        s.rect(-4, 3, 4, 4.6, DARK)
        s.rect(-6, 8, 6, 12, W, r=1)

    def team(s):
        _person(s, -6, 1, 0.78)
        _person(s, 7, 1, 0.78)

    def lock(s):
        s.ring(0, -4, 7, 2.8, W, start=180, end=360)
        s.rect(-7, -4, -4.2, 1, W)
        s.rect(4.2, -4, 7, 1, W)
        s.rect(-10, -1, 10, 12, W, r=2)
        s.ellipse(0, 5, 2.2, color=DARK)

    def ping(s):
        s.ring(0, 0, 12, 2, W)
        s.ring(0, 0, 7, 2, W)
        s.ellipse(0, 0, 2.6, color=W)

    def storage(s):
        s.rect(-9, -8, 9, 9, W)
        s.ellipse(0, 9, 9, 3.6, W)
        s.ellipse(0, -8, 9, 3.6, W)
        s.ellipse(0, -8, 6.8, 2.2, DARK)

    def save(s):
        s.rect(-11, -11, 11, 11, W, r=1.5)
        s.rect(-6, -11, 6, -4, DARK)
        s.rect(-7, 1, 7, 11, DARK)
        s.rect(-5, 3, 5, 11, W)

    def cancel(s):
        s.line([(-8, -8), (8, 8)], 4, W)
        s.line([(8, -8), (-8, 8)], 4, W)

    return {
        "credits": _credits, "power": _bolt, "power_low": power_low, "storage": storage,
        "warning": _warning, "under_attack": under_attack, "move": move, "attack": _crosshair,
        "attack_move": attack_move, "stop": stop, "harvest": harvest, "deploy": deploy,
        "rally": rally, "repair": _wrench, "sell": sell, "capture": lambda s: (rally(s), s.rect(-13, 10, 2, 13, W)),
        "guard": _shield, "ping": ping, "chat": lambda s: _bubble(s, (-5, 0, 5)), "chat_team": bubble_team,
        "pause": pause, "play": play, "fast_forward": fast_forward, "settings": _gear,
        "sound_on": sound_on, "sound_off": sound_off, "save": save, "ready": ready, "cancel": cancel,
        "waiting": _hourglass, "host": _crown, "human": human, "computer": computer, "team": team,
        "spectator": _eye, "eliminated": _skull, "locked": lock, "disconnected": disconnected,
        "latency_good": lambda s: _bars(s, 4), "latency_fair": lambda s: _bars(s, 2),
        "latency_poor": lambda s: _bars(s, 1),
    }


# Cursors: 32x32 -------------------------------------------------------------

def _pointer(s, color=W):
    pts = [(-14, -14), (-14, 5), (-9.6, 1), (-6.4, 8.4), (-3, 7), (-6.2, 0), (0, -0.6)]
    s.poly(pts, color)


def _cursor_drawers():
    def chevrons(color):
        def draw(s):
            for a in range(45, 405, 90):
                p = polar(0, 0, 4, a)
                s.poly([p, polar(*p, 9, a + 24), polar(*p, 9, a - 24)], color)
        return draw

    def badge(icon, color):
        def draw(s):
            _pointer(s)
            big = Sprite(32, 32, True)
            _icon_drawers()[icon](big)
            small = big.image.resize([round(v * 0.56) for v in big.image.size], Image.BOX)
            a = np.asarray(small).astype(float)
            a[..., :3] *= np.array(color) / 255
            s.image.alpha_composite(Image.fromarray(a.astype(np.uint8), "RGBA"),
                                    (s.image.width - small.width, s.image.height - small.height))
        return draw

    def select(s):
        for a in range(0, 360, 90):
            x, y = polar(0, 0, 14, a + 45)
            s.line([(x, y - math.copysign(6, y)), (x, y), (x - math.copysign(6, x), y)], 2.4, GOOD)

    def forbidden(s):
        s.ring(0, 0, 12, 3.4, BAD)
        s.line([(-7.4, -7.4), (7.4, 7.4)], 3.4, BAD)

    def scroll(angle):
        def draw(s):
            c = polar(0, 0, 11, angle)
            s.poly([c, polar(*c, 20, angle + 145), polar(*c, 11, angle + 180), polar(*c, 20, angle - 145)], W)
        return draw

    # name -> (draw, hotspot)
    out = {
        "default": (_pointer, (2, 2)), "select": (select, (16, 16)), "move": (chevrons(GOOD), (16, 16)),
        "attack": (lambda s: _crosshair(s, BAD), (16, 16)), "attack_move": (chevrons(BAD), (16, 16)),
        "forbidden": (forbidden, (16, 16)), "harvest": (badge("harvest", P.CRYSTAL_LIGHT), (2, 2)),
        "repair": (badge("repair", P.HAZARD), (2, 2)), "sell": (badge("sell", P.HAZARD), (2, 2)),
        "capture": (badge("capture", GOOD), (2, 2)), "deploy": (badge("deploy", GOOD), (2, 2)),
        "ping": (badge("ping", P.HAZARD), (2, 2)),
    }
    for i, name in enumerate(("e", "se", "s", "sw", "w", "nw", "n", "ne")):
        x, y = polar(16, 16, 11, i * 45)
        out[f"scroll_{name}"] = (scroll(i * 45), (round(x), round(y)))
    return out


# World markers --------------------------------------------------------------

def _order_marker(color, inward):
    frames = []
    for i in range(6):
        t = i / 5
        s = Sprite(32, 32, True)
        alpha = round(255 * (1 - t * 0.8))
        r = 13 - 9 * t if inward else 4 + 10 * t
        for a in range(45, 405, 90):
            p = polar(0, 0, r - 3, a)
            s.poly([p, polar(*p, 6, a + 32), polar(*p, 6, a - 32)], (*color, alpha))
        frames.append(s)
    return frames


def _ping_marker():
    frames = []
    for i in range(8):
        s = Sprite(64, 64, True)
        for k in range(2):
            r = 4 + ((i / 8 + k / 2) % 1) * 26
            s.ring(0, 0, r, 2.6, (255, 255, 255, round(255 * (1 - r / 31))))
        s.ellipse(0, 0, 4, color=W)
        frames.append(s)
    return frames


def markers():
    out = {
        "order_move": (_order_marker(GOOD, True), 18, False),
        "order_attack": (_order_marker(BAD, True), 18, False),
        "order_harvest": (_order_marker(P.CRYSTAL_LIGHT, True), 18, False),
        "ping": (_ping_marker(), 12, True),
    }
    s = Sprite(12, 12)  # Top-left corner; rotate it for the other three
    s.line([(1.6, 10), (1.6, 1.6), (10, 1.6)], 2, W)
    out["selection_corner"] = ([s], 0, False)
    for name, color, blocked in (("placement_valid", GOOD, False), ("placement_invalid", BAD, True)):
        s = Sprite(32, 32)
        s.rect(1, 1, 31, 31, (*color, 90))
        for a, b in (((1.5, 1.5), (30.5, 1.5)), ((30.5, 1.5), (30.5, 30.5)),
                     ((30.5, 30.5), (1.5, 30.5)), ((1.5, 30.5), (1.5, 1.5))):
            s.line([a, b], 1, color)
        if blocked:  # Not told apart by color alone
            s.line([(8, 8), (24, 24)], 2.4, color)
            s.line([(24, 8), (8, 24)], 2.4, color)
        out[name] = ([s], 0, False)
    return out


def rally_flag():
    s = Sprite(32, 32)
    s.ellipse(9, 29, 5, 2, (0, 0, 0, 90))
    s.rect(8, 3, 10, 29, P.METAL_LIGHT)
    s.poly([(10, 4), (27, 9), (10, 15)], P.TEAM, True)
    s.poly([(10, 9.5), (27, 9), (10, 15)], P.TEAM_DARK, True)
    return s


# Faction emblems ------------------------------------------------------------

def _shield_plate(color):
    s = Sprite(96, 96, True)
    outer = [(0, -44), (38, -30), (36, 8), (0, 44), (-36, 8), (-38, -30)]
    s.poly(outer, darken(color, 0.5))
    s.poly([(x * 0.92, y * 0.92) for x, y in outer], darken(color, 1.3))
    s.poly([(x * 0.84, y * 0.84) for x, y in outer], color)
    return s


def halcyon():
    """Winged sun."""
    s = _shield_plate((44, 74, 124))
    gold = (240, 204, 104)
    for sign in (-1, 1):
        for k in range(4):
            s.poly([(sign * 7, 2 + k * 4), (sign * (29 - k * 5), -16 + k * 8), (sign * (25 - k * 5), -6 + k * 8)], gold)
    s.ellipse(0, -4, 11, color=darken(gold, 0.6))
    s.ellipse(0, -4, 9.4, color=(255, 238, 178))
    s.poly([(-3, 9), (3, 9), (0, 30)], gold)
    return s


def sirocco():
    """Three wind curls around a hidden eye."""
    s = _shield_plate((40, 96, 88))
    pale = (226, 236, 206)
    for k in range(3):
        a = k * 120 - 90
        c = polar(0, -4, 13, a)
        s.ring(*c, 12, 4, pale, start=a - 150, end=a + 80)
    s.ellipse(0, -4, 6, color=(24, 48, 46))
    s.ellipse(0, -4, 3, color=P.HAZARD)
    return s


def korrath():
    """Hammer over a gear."""
    s = _shield_plate((112, 40, 36))
    iron = (206, 200, 192)
    for a in range(0, 360, 45):
        s.line([polar(0, -4, 17, a), polar(0, -4, 23, a)], 7, darken(iron, 0.6))
    s.ring(0, -4, 21, 6, darken(iron, 0.6))
    s.rect(-3, -14, 3, 28, darken(iron, 0.85), r=1)
    s.plate(-16, -22, 16, -8, iron, r=2)
    return s


# Whole pictures -------------------------------------------------------------

def app_icon():
    """The Maw's jaws closing around a crystal."""
    s = Sprite(64, 64, True)
    s.rect(-31, -31, 31, 31, (72, 38, 30), r=12)
    s.rect(-29.5, -29.5, 29.5, 29.5, (226, 150, 74), r=11)
    s.ellipse(0, 0, 25, color=(150, 84, 48))
    s.ellipse(0, 0, 21, color=(48, 18, 26))
    for k in range(5):
        a = k * 72 - 54
        for w, tone in ((25, 0.55), (21, 1.15)):
            s.poly([polar(0, 0, 28, a - w), polar(0, 0, 29.5, a), polar(0, 0, 28, a + w), polar(0, 0, 13, a)],
                   darken((150, 78, 58), tone))
    s.poly([(0, -15), (8, -4), (4.5, 13), (-4.5, 13), (-8, -4)], P.CRYSTAL)
    s.poly([(0, -15), (-8, -4), (-1.5, -2)], (255, 240, 255))
    s.poly([(-8, -4), (-1.5, -2), (-4.5, 13)], P.CRYSTAL_LIGHT)
    s.poly([(8, -4), (-1.5, -2), (4.5, 13)], P.CRYSTAL_DARK)
    return s


def menu_background(width=1920, height=1080):
    """Layered dunes at dusk, with calm space for a menu on the left."""
    y, x = np.mgrid[0:height, 0:width].astype(np.float32)
    t = np.clip(y / (height * 0.62), 0, 1)[..., None]
    sky = np.array([52, 30, 66], np.float32) * (1 - t) + np.array([246, 150, 84], np.float32) * t
    sun = np.hypot(x - width * 0.72, y - height * 0.43)
    sky += np.array([90, 70, 40], np.float32) * np.exp(-(sun / 330) ** 2)[..., None]
    image = np.where((sun < 92)[..., None], np.array([255, 226, 160], np.float32), sky)
    moon = np.hypot(x - width * 0.87, y - height * 0.16) < 34
    image[moon] = image[moon] * 0.35 + np.array([214, 190, 200]) * 0.65
    px = np.arange(width)
    for i, (base, amp, tone) in enumerate(((0.56, 26, (176, 92, 74)), (0.63, 44, (146, 72, 62)),
                                           (0.73, 60, (108, 52, 52)), (0.86, 70, (62, 32, 40)))):
        rng = np.random.default_rng(900 + i)
        crest = np.full(width, base * height)
        for k in range(1, 5):  # Sharp-topped sums make wind-cut crests
            wave = np.abs(np.sin(px / width * np.pi * (k * 1.3 + 0.4 + i * 0.3) + rng.uniform(0, 6)))
            crest -= amp * wave / k
        depth = y - crest[None, :]
        cover = np.clip(depth, 0, 1)[..., None]
        light = 1 + 0.38 * np.exp(-np.clip(depth, 0, None) / 26) * np.exp(-((px - width * 0.72) / 620) ** 2)
        light *= 1 - 0.25 * np.clip(depth / 300, 0, 1)
        image = image * (1 - cover) + np.array(tone, np.float32) * light[..., None] * cover
    image += np.random.default_rng(7).normal(0, 1.4, (height, width, 1))
    return Image.fromarray(np.clip(image, 0, 255).astype(np.uint8))


def cameo(images, size=(96, 72)):
    """Build-menu picture: unit or building on a sand card."""
    w, h = size
    sand = terrain.sand_texture()[:h, :w] * np.linspace(0.98, 0.62, h)[:, None, None]
    card = Image.fromarray(np.clip(sand, 0, 255).astype(np.uint8)).convert("RGBA")
    for image, (x, y) in images:
        spot = (round(w / 2 + x - image.width / 2), round(h / 2 + y - image.height / 2))
        layer = Image.new("RGBA", card.size)
        layer.paste(image, spot)
        card.alpha_composite(layer)
    a = np.asarray(card).copy()
    a[[0, -1], :, :3] = P.OUTLINE
    a[:, [0, -1], :3] = P.OUTLINE
    return Image.fromarray(a, "RGBA")


FACTIONS = {"halcyon": halcyon, "sirocco": sirocco, "korrath": korrath}
SYMBOLS = {symbol: _symbol(symbol) for _, _, symbol in P.PLAYERS}


def icons():
    out = {}
    for name, draw in _icon_drawers().items():
        out[name] = Sprite(32, 32, True)
        draw(out[name])
    return out


def cursors():
    out = {}
    for name, (draw, hotspot) in _cursor_drawers().items():
        s = Sprite(32, 32, True)
        draw(s)
        out[name] = (s, hotspot)
    return out
