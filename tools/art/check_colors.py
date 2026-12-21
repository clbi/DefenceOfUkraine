"""Check that the player colors stay apart for color-blind players.

Simulates full color blindness types (Machado et al. 2009) and measures CIEDE76
distance in Lab between every pair of players, and to the ground colors.
"""
import itertools
import sys

import numpy as np

import palette as P

VISION = {
    "normal": np.eye(3),
    "protanopia": np.array([[0.152286, 1.052583, -0.204868], [0.114503, 0.786281, 0.099216], [-0.003882, -0.048116, 1.051998]]),
    "deuteranopia": np.array([[0.367322, 0.860646, -0.227968], [0.280085, 0.672501, 0.047413], [-0.011820, 0.042940, 0.968881]]),
    "tritanopia": np.array([[1.255528, -0.076749, -0.178779], [-0.078411, 0.930809, 0.147602], [0.004733, 0.691367, 0.303900]]),
}
MIN_PLAYERS, MIN_GROUND = 25, 20


def lab(rgb, matrix):
    c = np.array(rgb) / 255
    c = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    c = np.clip(matrix @ c, 0, 1)
    xyz = np.array([[0.4124, 0.3576, 0.1805], [0.2126, 0.7152, 0.0722], [0.0193, 0.1192, 0.9505]]) @ c
    f = xyz / [0.9505, 1, 1.089]
    f = np.where(f > 0.008856, np.cbrt(f), 7.787 * f + 16 / 116)
    return np.array([116 * f[1] - 16, 500 * (f[0] - f[1]), 200 * (f[1] - f[2])])


def main():
    ok = True
    for vision, m in VISION.items():
        dist = lambda a, b: float(np.linalg.norm(lab(a, m) - lab(b, m)))
        d, a, b = min((dist(p[1], q[1]), p[0], q[0]) for p, q in itertools.combinations(P.PLAYERS, 2))
        g, c, ground = min((dist(p[1], rgb), p[0], name) for p in P.PLAYERS
                           for name, rgb in (("sand", P.SAND), ("rock", P.ROCK), ("concrete", P.CONCRETE)))
        passed = d >= MIN_PLAYERS and g >= MIN_GROUND
        ok &= passed
        print(f"{'ok  ' if passed else 'FAIL'} {vision:13} closest players {d:5.1f} ({a}/{b})   "
              f"closest ground {g:5.1f} ({c}/{ground})")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
