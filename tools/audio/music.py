"""The original Sandbreaker score, written as notes and played by small synthesised instruments.

Looping tracks are rendered on a circular timeline: a note or echo that passes the
end carries on at the beginning, so the loop has no seam.
"""

import functools

import numpy as np
from scipy.signal import lfilter

from synth import SR, bandpass, decay, drive, glide, highpass, hump, impulse, lowpass, noise, osc, rng_for, samples, sweep_lowpass, times

# Semitones of the scales, one octave each.
HIJAZ = (0, 1, 4, 5, 7, 8, 10)
MINOR = (0, 2, 3, 5, 7, 8, 10)
DORIAN = (0, 2, 3, 5, 7, 9, 10)


def hz(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


def note_in(scale, root, degree):
    return root + 12 * (degree // len(scale)) + scale[degree % len(scale)]


# --- Instruments: (midi, seconds) -> mono signal ---------------------------------

@functools.lru_cache(maxsize=None)
def pluck(midi, seconds, bright=0.5):
    """Oud-like plucked string (Karplus-Strong with a fractional delay)."""
    rng = rng_for(f"pluck{midi}")
    period = SR / hz(midi) - 0.5
    whole = int(period)
    part = period - whole
    feedback = np.convolve([0.5, 0.5], [1 - part, part]) * 0.9965
    n = samples(seconds + 0.5)
    burst = np.zeros(n)
    burst[:whole] = lowpass(rng.uniform(-1, 1, whole), 1500 + 6000 * bright)
    pick = whole // 5
    burst[pick:whole + pick] -= burst[:whole].copy() * 0.7
    x = lfilter([1.0], np.concatenate(([1.0], np.zeros(whole - 1), -feedback)), burst)
    body = x + 0.5 * bandpass(x, 180, 420)
    return body / np.abs(body).max() * hump(n / SR, 0.001, 0.35)[:n]


@functools.lru_cache(maxsize=None)
def pad(midi, seconds, tone=1100):
    f = hz(midi)
    total = seconds + 0.8
    x = sum(osc(f * d, total, "saw", p) for d, p in ((0.994, 0.1), (1.0, 0.45), (1.006, 0.8)))
    return lowpass(lowpass(x, tone), tone * 1.6) * hump(total, min(0.9, seconds * 0.4), 0.9) / 3


@functools.lru_cache(maxsize=None)
def bass(midi, seconds, bite=900):
    f = hz(midi)
    x = osc(f, seconds, "saw") * 0.6 + osc(f, seconds) * 0.8 + osc(f * 1.004, seconds, "square") * 0.25
    return drive(sweep_lowpass(x, bite, 180, 0.6), 1.5) * hump(seconds, 0.005, min(0.06, seconds / 3))


@functools.lru_cache(maxsize=None)
def reed(midi, seconds):
    """Breathy flute with late vibrato, for the long desert melodies."""
    rng = rng_for(f"reed{midi}{seconds:.3f}")
    total = seconds + 0.12
    t = times(total)
    vibrato = 1 + 0.007 * np.sin(2 * np.pi * 5.1 * t) * np.clip((t - 0.25) / 0.5, 0, 1)
    scoop = 1 - 0.03 * np.exp(-t / 0.05)
    f = hz(midi) * vibrato * scoop
    x = osc(f) + 0.42 * osc(f * 2) + 0.2 * osc(f * 3) + 0.07 * osc(f * 4)
    breath = bandpass(noise(rng, total), hz(midi) * 0.9, min(9000, hz(midi) * 5)) * 0.22
    return (x + breath) * hump(total, 0.07, 0.16) * 0.6


@functools.lru_cache(maxsize=None)
def horn(midi, seconds):
    f = hz(midi)
    total = seconds + 0.1
    x = sum(osc(f * d, total, "saw") for d in (0.997, 1.003))
    swell = min(0.05, seconds / 4)
    return sweep_lowpass(x, 500, 2300, 0.35) * hump(total, swell, 0.14) * 0.5


@functools.lru_cache(maxsize=None)
def guitar(midi, seconds, muted=False):
    """Overdriven fifth through a speaker-like filter."""
    f = hz(midi)
    x = sum(osc(f * r * d, seconds, "saw") for r in (1, 1.4983, 2) for d in (0.998, 1.002))
    env = decay(seconds, 0.07 if muted else 1.6, 0.003) * hump(seconds, 0.002, min(0.05, seconds / 3))
    x = np.tanh(x * env * (1.6 if muted else 2.6))
    return lowpass(lowpass(highpass(x, 95), 1500 if muted else 3000), 4200) * 0.7


@functools.lru_cache(maxsize=None)
def bell(midi, seconds):
    f = hz(midi)
    total = seconds + 1.0
    modulator = osc(f * 3.51, total) * decay(total, 0.35) * 2.2
    return np.sin(2 * np.pi * f * times(total) + modulator) * decay(total, 0.7, 0.002) * 0.6


@functools.lru_cache(maxsize=None)
def drum(kind, take=0):
    rng = rng_for(f"drum{kind}{take}")
    if kind == "kick":
        return drive(osc(glide(150, 44, 0.35, 0.3)) * decay(0.35, 0.1), 1.8) + 0.15 * highpass(noise(rng, 0.35), 2000) * decay(0.35, 0.004)
    if kind == "doum":
        return osc(glide(120, 68, 0.6, 0.3)) * decay(0.6, 0.17) + lowpass(noise(rng, 0.6), 700) * decay(0.6, 0.03) * 0.8
    if kind == "tek":
        return bandpass(noise(rng, 0.14), 1100, 5200) * decay(0.14, 0.022) + osc(410, 0.14) * decay(0.14, 0.03) * 0.4
    if kind == "ka":
        return bandpass(noise(rng, 0.08), 2200, 7000) * decay(0.08, 0.012) * 0.6
    if kind == "snare":
        return bandpass(noise(rng, 0.3), 700, 8000) * decay(0.3, 0.065) + osc(glide(230, 170, 0.3)) * decay(0.3, 0.05) * 0.7
    if kind == "hat":
        return highpass(noise(rng, 0.07), 7000) * decay(0.07, 0.014) * 0.7
    if kind == "shaker":
        return bandpass(noise(rng, 0.11), 4500, 11000) * hump(0.11, 0.035, 0.07) * 0.5
    if kind == "taiko":
        return drive(osc(glide(105, 48, 1.0, 0.3)) * decay(1.0, 0.24) + lowpass(noise(rng, 1.0), 900) * decay(1.0, 0.03), 1.6)
    if kind == "anvil":
        ring = sum(osc(f, 0.7) * decay(0.7, tau) for f, tau in ((523, 0.12), (811, 0.1), (1377, 0.07), (2210, 0.05)))
        return ring * 0.25 + highpass(noise(rng, 0.7), 2500) * decay(0.7, 0.006) * 0.6
    if kind == "crash":
        return highpass(noise(rng, 2.2), 3500) * decay(2.2, 0.55) * 0.6
    raise ValueError(kind)


# --- Timeline -----------------------------------------------------------------------

class Track:
    def __init__(self, name, bpm, bars, tail=0.0, room_seconds=2.0):
        self.name, self.beat, self.bars, self.loop = name, 60.0 / bpm, bars, tail == 0
        self.length = samples(bars * 4 * self.beat + tail)
        self.dry = np.zeros((self.length, 2))
        self.send = np.zeros((self.length, 2))
        self.room_seconds = room_seconds
        self.rng = rng_for(name)

    def add(self, beat, signal, gain=1.0, pan=0.0, wet=0.25):
        """Place a mono signal; pan runs from -1 (left) to 1 (right)."""
        angle = (pan + 1) * np.pi / 4
        stereo = signal[:, None] * gain * np.array([np.cos(angle), np.sin(angle)]) * 1.414
        start = samples(beat * self.beat)
        if self.loop:
            start %= self.length
        first = min(len(stereo), self.length - start)
        for bus, amount in ((self.dry, 1.0), (self.send, wet)):
            bus[start:start + first] += stereo[:first] * amount
            if self.loop and first < len(stereo):
                bus[:len(stereo) - first] += stereo[first:] * amount

    def melody(self, beat, phrase, instrument, scale, root, gain, pan=0.0, wet=0.4):
        """A phrase is 'degree:beats' tokens; '-' rests."""
        for token in phrase.split():
            degree, length = token.split(":")
            length = float(length)
            if degree != "-":
                self.add(beat, instrument(note_in(scale, root, int(degree)), round(length * self.beat, 4)), gain, pan, wet)
            beat += length

    def rhythm(self, beat, pattern, kind, gain, pan=0.0, wet=0.12, step=0.25):
        """x is a hit, o a soft hit; anything else rests."""
        for i, mark in enumerate(pattern):
            if mark in "xo":
                feel = self.rng.uniform(0.88, 1.0) * (0.45 if mark == "o" else 1.0)
                self.add(beat + i * step + self.rng.uniform(0, 0.012), drum(kind, int(self.rng.integers(3))), gain * feel, pan, wet)

    def filtered(self, x, function, cutoff):
        """Filter a channel; loops start with the filter settled on the end of the track."""
        lead = SR if self.loop else 0
        return function(np.concatenate((x[len(x) - lead:], x)), cutoff)[lead:]

    def render(self):
        out = self.dry
        for side in range(2):
            ir = impulse(rng_for(f"{self.name}{side}"), self.room_seconds, 4200)
            size = self.length if self.loop else self.length + len(ir)
            wet = np.fft.irfft(np.fft.rfft(self.filtered(self.send[:, side], highpass, 160), size) * np.fft.rfft(ir, size), size)
            out[:, side] += wet[:self.length]
            # Master tilt: less sub-bass, more air.
            out[:, side] += 1.1 * self.filtered(out[:, side], highpass, 1400) - 0.35 * self.filtered(out[:, side], lowpass, 110)
        if not self.loop:
            fade = samples(0.6)
            out[-fade:] *= np.linspace(1, 0, fade)[:, None]
        rms = np.sqrt((out ** 2).mean())
        out = np.tanh(out * (0.17 / rms) * 1.1) / 1.1
        return out * min(1.0, 0.89 / np.abs(out).max())


# --- Looping tracks ----------------------------------------------------------------------

def main_theme():
    """Menu: a slow caravan rhythm that grows from a lone pluck to the full theme."""
    t = Track("main_theme", 84, 40, room_seconds=2.8)
    root = 50
    chords = [(0, 2, 4), (0, 2, 4), (1, 3, 5), (0, 2, 4), (3, 5, 7), (1, 3, 5), (6, 8, 10), (0, 2, 4)]
    theme = ["4:1.5 5:.5 4:1 3:1", "2:3 -:1", "1:1.5 2:.5 3:1 5:1", "4:4",
             "7:1.5 8:.5 7:1 5:1", "5:1 4:.5 3:.5 5:2", "3:1.5 2:.5 1:1 -1:1", "0:4"]
    answer = ["7:2 9:1 8:1", "7:3 5:1", "8:1.5 7:.5 5:2", "4:4",
              "5:1 7:1 8:1 10:1", "9:.5 8:.5 7:1 5:2", "6:1 5:1 3:1 1:1", "0:4"]
    ostinato = [0, 4, 7, 4, 2, 4, 7, 9]
    for bar in range(40):
        b, chord = bar * 4, chords[bar % 8]
        section = bar // 8
        shift = chord[0]
        for i, step in enumerate(ostinato):
            if section or i % 2 == 0:
                degree = shift + step if step % 7 in (0, 2, 4) else step
                t.add(b + i * 0.5, pluck(note_in(HIJAZ, root, degree), 0.9), 0.30 if i % 4 else 0.42, -0.35, 0.35)
        for i, degree in enumerate(chord):
            t.add(b, pad(note_in(HIJAZ, root, degree), 4 * t.beat), 0.20, (-0.6, 0, 0.6)[i], 0.5)
        t.add(b, bass(note_in(HIJAZ, root - 24, shift), 3.6 * t.beat, 500), 0.34, 0, 0.05)
        if section in (1, 2, 3):
            t.rhythm(b, "x..o..x...x.o...", "doum", 0.55)
            t.rhythm(b, "...x..o.x..o..xo", "tek", 0.22, 0.3, 0.3)
        if section >= 2 and section < 4:
            t.rhythm(b, "o.x.o.x.o.x.o.x.", "shaker", 0.13, -0.4)
        if section in (1, 3):
            t.melody(b, theme[bar % 8], reed, HIJAZ, root + 12, 0.34, 0.1, 0.6)
        if section in (2, 3):
            t.melody(b, answer[bar % 8] if section == 2 else theme[bar % 8], horn, HIJAZ, root + (12 if section == 2 else 0), 0.30, 0.25, 0.5)
        if section == 3 and bar % 4 == 0:
            t.add(b, drum("taiko"), 0.6, 0, 0.4)
    return t


def open_dunes():
    """Calm play: wide pads, sparse bells and a patient hand drum."""
    t = Track("open_dunes", 92, 48, room_seconds=3.2)
    root = 45
    chords = [(0, 4, 9), (0, 4, 9), (3, 7, 12), (3, 7, 12), (6, 10, 15), (6, 10, 15), (4, 8, 13), (0, 4, 9)]
    lines = ["-:2 9:2", "8:1.5 7:.5 4:2", "7:3 5:1", "3:4", "-:1 6:1 8:1 9:1", "10:2.5 9:.5 8:1", "8:2 6:1 5:1", "4:4"]
    for bar in range(48):
        b, chord, section = bar * 4, chords[bar % 8], bar // 8
        for i, degree in enumerate(chord):
            t.add(b, pad(note_in(DORIAN, root, degree), 4 * t.beat, 850), 0.26, (-0.7, 0.0, 0.7)[i], 0.6)
        t.add(b, bass(note_in(DORIAN, root - 12, chord[0]), 1.8 * t.beat, 420), 0.34, 0, 0.05)
        t.add(b + 2.5, bass(note_in(DORIAN, root - 12, chord[0]), 1.2 * t.beat, 420), 0.26, 0, 0.05)
        for beat in (0.5, 1.75, 3.0):
            if t.rng.random() < 0.55:
                degree = int(t.rng.choice(chord)) + 7
                t.add(b + beat, bell(note_in(DORIAN, root + 12, degree), 0.6), 0.10, t.rng.uniform(-0.8, 0.8), 0.9)
        if section not in (0, 3):
            t.rhythm(b, "x.....o...x.....", "doum", 0.42, 0, 0.25)
            t.rhythm(b, "....x..o....x.o.", "tek", 0.15, 0.35, 0.4)
            t.rhythm(b, "o.o.x.o.o.o.x.o.", "shaker", 0.10, -0.3)
        if section in (1, 2, 4):
            for i, step in enumerate((0, 2, 1, 2, 0, 2, 1, 2)):
                t.add(b + i * 0.5, pluck(note_in(DORIAN, root + 12, chord[step]), 0.7, 0.3), 0.20, 0.45, 0.4)
        if section in (2, 4):
            t.melody(b, lines[bar % 8], reed, DORIAN, root + 12, 0.27, -0.15, 0.8)
    return t


def supply_lines():
    """Base building: a steady sequenced groove with machinery in the backbeat."""
    t = Track("supply_lines", 106, 56, room_seconds=1.6)
    root = 40
    roots = [0, 0, 5, 5, 3, 3, 6, 4]
    riff = [0, None, 0, 7, None, 0, 4, None, 0, None, 0, 6, None, 7, 4, 2]
    hook = ["7:.75 6:.25 4:1 -:2", "7:.75 8:.25 9:1 7:2", "9:.75 8:.25 7:1 5:2", "-:4",
            "7:.75 6:.25 4:1 2:2", "4:1 5:1 6:1 7:1", "8:2 6:2", "4:4"]
    for bar in range(56):
        b, base, section = bar * 4, roots[bar % 8], bar // 8
        for i, step in enumerate(riff):
            if step is not None and (section or i % 4 == 0):
                t.add(b + i * 0.25, bass(note_in(MINOR, root - 12, base) + (note_in(MINOR, 0, step)), 0.22 * t.beat, 1500), 0.36, 0, 0.05)
        for i, degree in enumerate((base, base + 2, base + 4)):
            t.add(b, pad(note_in(MINOR, root + 12, degree), 4 * t.beat, 1200), 0.15, (-0.6, 0.1, 0.6)[i], 0.4)
        if section:
            t.rhythm(b, "x.....x.x.......", "kick", 0.55, 0, 0.05)
            t.rhythm(b, "..x...x...x...x.", "hat", 0.16, 0.3)
        if section not in (0, 4):
            t.rhythm(b, "....x.......x..o", "snare", 0.26, 0, 0.25)
            t.rhythm(b, "...........x....", "anvil", 0.20, -0.5, 0.5)
        if section in (2, 3, 5):
            t.melody(b, hook[bar % 8], pluck, MINOR, root + 12, 0.42, 0.25, 0.4)
        if section in (3, 5):
            t.melody(b, hook[bar % 8], horn, MINOR, root + 12, 0.20, -0.3, 0.5)
        if section in (4, 6):
            for i, step in enumerate((0, 2, 4, 7, 4, 2, 4, 2)):
                t.add(b + i * 0.5, bell(note_in(MINOR, root + 24, base + step), 0.2), 0.07, (-1) ** i * 0.5, 0.6)
    return t


def shellfire():
    """Battle: palm-muted guitars and horns over a driving kit."""
    t = Track("shellfire", 132, 64, room_seconds=1.3)
    root = 40
    roots = [0, 0, 1, 0, 5, 5, 3, 1]
    chug = "x.xxx.xxx.xxx.x."
    theme = ["7:1.5 8:.5 9:1 8:1", "7:3 4:1", "8:1.5 9:.5 10:2", "9:1 8:1 7:2",
             "12:1.5 11:.5 9:2", "8:1 9:1 11:2", "10:1.5 9:.5 7:2", "8:4"]
    for bar in range(64):
        b, base, section = bar * 4, roots[bar % 8], bar // 8
        low = note_in(HIJAZ, root, base)
        breakdown = section == 4
        if not breakdown:
            for i, mark in enumerate(chug):
                if mark == "x":
                    t.add(b + i * 0.25, guitar(low, 0.22 * t.beat, True), 0.40, -0.45, 0.08)
                    t.add(b + i * 0.25 + 0.012, guitar(low, 0.23 * t.beat, True), 0.40, 0.45, 0.08)
        if section in (2, 3, 6, 7):
            for pan in (-0.8, 0.8):
                t.add(b + (0.01 if pan > 0 else 0), guitar(low, 3.9 * t.beat), 0.24, pan, 0.2)
        for i in range(8):
            t.add(b + i * 0.5, bass(low - 12, 0.45 * t.beat, 1100), 0.30, 0, 0.03)
        if breakdown:
            t.rhythm(b, "x..x..x...x.x...", "taiko", 0.6, 0, 0.4)
            t.melody(b, theme[bar % 8], reed, HIJAZ, root + 12, 0.32, 0, 0.7)
            for i, degree in enumerate((base, base + 2, base + 4)):
                t.add(b, pad(note_in(HIJAZ, root + 12, degree), 4 * t.beat), 0.2, (-0.6, 0, 0.6)[i], 0.5)
        elif section:
            t.rhythm(b, "x..x..x.x.x...x.", "kick", 0.58, 0, 0.03)
            t.rhythm(b, "....x.......x..." if bar % 8 != 7 else "....x..xx.xxxxxx", "snare", 0.42, 0, 0.2)
            t.rhythm(b, "x.x.x.x.x.x.x.x.", "hat", 0.17, 0.35)
        if section in (2, 3, 6, 7):
            t.melody(b, theme[bar % 8], horn, HIJAZ, root + 12, 0.36, 0, 0.4)
        if section == 7:
            t.melody(b, theme[bar % 8], horn, HIJAZ, root + 24, 0.16, 0.3, 0.5)
        if bar % 8 == 0 and section:
            t.add(b, drum("crash"), 0.28, -0.2, 0.3)
    return t


def iron_storm():
    """Battle: heavy war drums and anvils under a rising synth ostinato."""
    t = Track("iron_storm", 144, 72, room_seconds=1.8)
    root = 38
    roots = [0, 0, 0, 0, 5, 5, 6, 6]
    run = [0, 4, 7, 4, 8, 7, 4, 2]
    call = ["0:3 2:1", "4:3 3:1", "2:2 3:1 4:1", "0:4", "5:3 7:1", "9:3 8:1", "8:2 7:1 6:1", "6:2 8:2"]
    for bar in range(72):
        b, base, section = bar * 4, roots[bar % 8], bar // 8
        rest = section == 5
        for i in range(16):
            step = run[i % 8]
            if rest and i % 2:
                continue
            tone = note_in(MINOR, root + 12, base + step)
            t.add(b + i * 0.25, bass(tone, 0.21 * t.beat, 1000 + 250 * min(section, 6)), 0.17, 0.4 if i % 2 else -0.4, 0.25)
        t.add(b, bass(note_in(MINOR, root - 12, base), 1.9 * t.beat, 700), 0.36, 0, 0.04)
        t.add(b + 2, bass(note_in(MINOR, root - 12, base), 1.9 * t.beat, 700), 0.36, 0, 0.04)
        if section:
            t.rhythm(b, "x..x..x.x..x..x." if bar % 2 else "x..x..x.x.x.xxx.", "taiko", 0.52, -0.15, 0.25)
        if section >= 2 and not rest:
            t.rhythm(b, "x...x...x...x...", "kick", 0.5, 0, 0.03)
            t.rhythm(b, "....x.......x...", "anvil", 0.36, 0.3, 0.4)
            t.rhythm(b, "....x.......x.oo", "snare", 0.30, 0, 0.2)
            t.rhythm(b, "..x...x...x...x.", "hat", 0.17, -0.3)
        if section in (3, 4, 6, 7, 8):
            for i, degree in enumerate((0, 4)):
                t.melody(b, call[bar % 8], horn, MINOR, root + 12 + 12 * (i == 1 and section >= 7), 0.30 - 0.1 * i, (-0.3, 0.3)[i], 0.4)
        if section in (4, 7, 8):
            low = note_in(MINOR, root, base)
            for beat in (0, 1.5, 3):
                t.add(b + beat, guitar(low, (1.4 if beat < 3 else 0.9) * t.beat), 0.32, -0.5 if beat == 1.5 else 0.5, 0.15)
        if rest:
            t.melody(b, call[bar % 8], reed, MINOR, root + 24, 0.28, 0, 0.8)
        if bar % 8 == 0 and section > 1:
            t.add(b, drum("crash"), 0.25, 0.2, 0.3)
    return t


def war_table():
    """Briefing and planet map: a low pulse with unresolved chords, quiet under speech."""
    t = Track("war_table", 72, 24, room_seconds=3.0)
    root = 43
    chords = [(0, 4, 8), (0, 3, 7), (5, 9, 11), (3, 7, 9), (0, 4, 8), (1, 4, 8), (6, 8, 10), (4, 6, 8)]
    for bar in range(24):
        b, chord, section = bar * 4, chords[bar % 8], bar // 8
        for i, degree in enumerate(chord):
            t.add(b, pad(note_in(MINOR, root, degree), 4 * t.beat, 700), 0.30, (-0.6, 0, 0.6)[i], 0.6)
        for i in range(8):
            t.add(b + i * 0.5, bass(note_in(MINOR, root - 12, chord[0]), 0.3 * t.beat, 450), 0.30 if i % 4 == 0 else 0.18, 0, 0.1)
        t.rhythm(b, "x.........o.....", "taiko", 0.30, 0, 0.5)
        if section:
            t.rhythm(b, "....o.......o..o", "tek", 0.14, 0.4, 0.5)
        if section == 2 or bar % 4 == 3:
            t.add(b + 1, bell(note_in(MINOR, root + 12, chord[1]), 1.0), 0.12, 0.4, 0.8)
            t.add(b + 2.5, bell(note_in(MINOR, root + 12, chord[2]), 1.0), 0.10, -0.4, 0.8)
    return t


# --- End of match ----------------------------------------------------------------------------

def victory():
    t = Track("victory", 100, 5, tail=2.0, room_seconds=2.4)
    root = 50
    for beat, degrees in ((0, (0, 4, 7)), (4, (5, 7, 9)), (8, (6, 8, 10))):
        for i, degree in enumerate(degrees):
            t.add(beat, pad(note_in(MINOR, root, degree), 4 * t.beat, 1500), 0.22, (-0.5, 0, 0.5)[i], 0.4)
    major = (0, 2, 4, 5, 7, 9, 11)
    for i, degree in enumerate((0, 2, 4, 7)):
        t.add(12, pad(note_in(major, root, degree), 7 * t.beat, 1800), 0.22, i * 0.3 - 0.45, 0.4)
        t.add(12, horn(note_in(major, root, degree), 6 * t.beat), 0.2, 0.45 - i * 0.3, 0.4)
    t.melody(0, "4:1 4:.5 5:.5 7:2 9:1.5 8:.5 7:2 8:1 9:1 10:2", horn, MINOR, root + 12, 0.42)
    t.melody(12, "7:6", horn, major, root + 12, 0.42)
    for bar in range(3):
        t.rhythm(bar * 4, "x..x..x.x..x..xx", "taiko", 0.5, 0, 0.3)
        t.rhythm(bar * 4, "x...x.xxx...x.xx", "snare", 0.22, 0, 0.3)
    t.add(12, drum("taiko"), 0.9, 0, 0.5)
    t.add(12, drum("crash"), 0.45, 0, 0.4)
    return t


def defeat():
    t = Track("defeat", 66, 4, tail=2.5, room_seconds=3.2)
    root = 45
    for bar, degrees in enumerate(((0, 4, 9), (5, 9, 11), (3, 7, 9), (0, 4, 7))):
        for i, degree in enumerate(degrees):
            t.add(bar * 4, pad(note_in(MINOR, root, degree), 4 * t.beat, 750), 0.3, (-0.5, 0, 0.5)[i], 0.6)
        t.add(bar * 4, drum("taiko"), 0.45, 0, 0.6)
        t.add(bar * 4, bass(note_in(MINOR, root - 12, degrees[0]), 3.5 * t.beat, 350), 0.35, 0, 0.1)
    t.melody(0, "9:2 8:1 7:1 5:3 4:1 5:1.5 4:.5 3:1 2:1 0:4", reed, MINOR, root + 12, 0.36, 0, 0.8)
    return t


# id: (composer, manifest volume)
TRACKS = {
    "music_main_theme": (main_theme, -6),
    "music_open_dunes": (open_dunes, -9),
    "music_supply_lines": (supply_lines, -9),
    "music_shellfire": (shellfire, -8),
    "music_iron_storm": (iron_storm, -8),
    "music_war_table": (war_table, -12),
    "music_victory": (victory, -5),
    "music_defeat": (defeat, -5),
}


def desert_wind(seconds=48.0):
    """Ambience: slow gusts of filtered noise, different on each side."""
    n = samples(seconds)
    sides = []
    for side in range(2):
        rng = rng_for(f"wind{side}")
        spectrum = np.fft.rfft(rng.standard_normal(n))
        freqs = np.fft.rfftfreq(n, 1 / SR)
        t = np.arange(n) / n
        out = np.zeros(n)
        for centre, gain in ((140, 1.0), (330, 0.6), (720, 0.28), (1500, 0.12), (4200, 0.035)):
            shape = np.exp(-0.5 * (np.log2(np.maximum(freqs, 1) / centre) / 0.45) ** 2)
            band = np.fft.irfft(spectrum * shape, n)
            gust = sum(np.sin(2 * np.pi * (k * t + rng.uniform())) / k ** 0.5 for k in (1, 2, 3, 5, 8))
            out += band / band.std() * gain * np.exp(0.45 * gust)
        sides.append(out)
    x = np.stack(sides, axis=1)
    return x / np.abs(x).max() * 0.6
