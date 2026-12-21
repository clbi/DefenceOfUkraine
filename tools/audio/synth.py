"""DSP building blocks shared by every Sandbreaker sound. All output is mono float64."""

import functools
import zlib

import numpy as np
from scipy.signal import butter, fftconvolve, lfilter, sosfilt

SR = 44100


def rng_for(name):
    """A generator seeded from a name, so each sound is stable no matter what else is built."""
    return np.random.default_rng(zlib.crc32(name.encode()))


def samples(seconds):
    return int(round(seconds * SR))


def times(seconds):
    return np.arange(samples(seconds)) / SR


def noise(rng, seconds):
    return rng.uniform(-1.0, 1.0, samples(seconds))


def brown(rng, seconds):
    x = lfilter([1.0], [1.0, -0.995], noise(rng, seconds))
    return x / (np.abs(x).max() + 1e-9)


def glide(start, end, seconds, curve=1.0):
    """Exponential frequency glide. A curve below 1 moves most of the way early."""
    u = np.linspace(0.0, 1.0, samples(seconds)) ** curve
    return start * (end / start) ** u


def osc(freq, seconds=None, shape="sine", phase=0.0):
    if np.isscalar(freq):
        freq = np.full(samples(seconds), float(freq))
    cycles = phase + np.cumsum(freq) / SR
    if shape == "sine":
        return np.sin(2 * np.pi * cycles)
    frac = cycles % 1.0
    if shape == "saw":
        return 2 * frac - 1
    if shape == "square":
        return np.where(frac < 0.5, 1.0, -1.0)
    if shape == "tri":
        return 4 * np.abs(frac - 0.5) - 1
    raise ValueError(shape)


def decay(seconds, tau, attack=0.001):
    t = times(seconds)
    return np.exp(-t / tau) * np.minimum(1.0, t / max(attack, 1e-5))


def hump(seconds, attack, release):
    """Raised-cosine attack and release around a flat middle."""
    n = samples(seconds)
    env = np.ones(n)
    a, r = min(n, samples(attack)), min(n, samples(release))
    if a:
        env[:a] *= 0.5 - 0.5 * np.cos(np.pi * np.arange(a) / a)
    if r:
        env[n - r:] *= 0.5 + 0.5 * np.cos(np.pi * np.arange(r) / r)
    return env


@functools.lru_cache(maxsize=None)
def _sos(kind, cutoff, order):
    return butter(order, cutoff, kind, fs=SR, output="sos")


def lowpass(x, cutoff, order=2):
    return sosfilt(_sos("lowpass", min(float(cutoff), SR * 0.45), order), x)


def highpass(x, cutoff, order=2):
    return sosfilt(_sos("highpass", float(cutoff), order), x)


def bandpass(x, low, high, order=2):
    return sosfilt(_sos("bandpass", (float(low), min(float(high), SR * 0.45)), order), x)


def sweep_lowpass(x, start, end, curve=1.0, steps=9):
    """Lowpass with a moving cutoff, blended from a bank of fixed filters."""
    position = np.linspace(0.0, 1.0, len(x)) ** curve * (steps - 1)
    out = np.zeros(len(x))
    for i, cutoff in enumerate(np.geomspace(start, end, steps)):
        weight = np.clip(1.0 - np.abs(position - i), 0.0, 1.0)
        if weight.any():
            out += weight * lowpass(x, cutoff)
    return out


def drive(x, amount):
    return np.tanh(x * amount) / np.tanh(amount)


def mix(*layers):
    """Sum (offset_seconds, signal) pairs, or bare signals starting at zero."""
    placed = [layer if isinstance(layer, tuple) else (0.0, layer) for layer in layers]
    out = np.zeros(max(samples(at) + len(x) for at, x in placed))
    for at, x in placed:
        start = samples(at)
        out[start:start + len(x)] += x
    return out


def impulse(rng, seconds, tone):
    t = times(seconds)
    ir = lowpass(rng.standard_normal(len(t)), tone) * np.exp(-6.9 * t / seconds)
    ir[:samples(0.004)] = 0.0
    return ir / np.sqrt((ir ** 2).sum())


def room(x, rng, seconds=0.5, wet=0.2, tone=4000):
    tail = fftconvolve(x, impulse(rng, seconds, tone))
    return mix(x, tail * wet)


def make_loop(x, overlap):
    """Fold the last `overlap` seconds into the start so the end meets the beginning."""
    n = samples(overlap)
    body = x[:-n].copy()
    u = np.linspace(0.0, np.pi / 2, n)
    body[:n] = body[:n] * np.sin(u) + x[-n:] * np.cos(u)
    return body


def trim(x, floor_db=-58.0, fade=0.015):
    loud = np.nonzero(np.abs(x) > np.abs(x).max() * 10 ** (floor_db / 20))[0]
    x = x[:min(len(x), loud[-1] + samples(fade))].copy()
    n = min(len(x), samples(fade))
    x[len(x) - n:] *= np.linspace(1.0, 0.0, n)
    return x


def loudest_rms_db(x):
    """Loudest 100 ms, ignoring sub-bass that small speakers cannot play."""
    y = highpass(x, 120) ** 2
    window = min(len(y), samples(0.1))
    total = np.concatenate(([0.0], np.cumsum(y)))
    peak = (total[window:] - total[:-window]).max() / window
    return 10 * np.log10(peak + 1e-12)


def level(x, target_db=-16.0, ceiling_db=-1.0):
    """Match perceived level, then round off peaks that would pass the ceiling."""
    x = x - x.mean()
    x = x * 10 ** ((target_db - loudest_rms_db(x)) / 20)
    ceiling = 10 ** (ceiling_db / 20)
    knee = ceiling * 0.7
    size = np.abs(x)
    over = size > knee
    x[over] = np.sign(x[over]) * (knee + (ceiling - knee) * np.tanh((size[over] - knee) / (ceiling - knee)))
    return x
