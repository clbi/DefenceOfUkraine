"""Every sound effect, synthesised from scratch.

Each function receives a seeded generator and returns one mono take. Unit,
building and weapon ids match the ids in the balance data.
"""

import numpy as np

from synth import (
    bandpass, brown, decay, drive, glide, highpass, hump, lowpass, make_loop,
    mix, noise, osc, room, samples, sweep_lowpass, times,
)

EFFECTS = {}


def effect(name, takes=1, bus="Sfx", volume=0.0, jitter=0.0, instances=4, cooldown=0,
           loudness=-16.0, loop=False, positional=None):
    def register(function):
        EFFECTS[name] = dict(
            function=function, takes=takes, bus=bus, volume=volume, jitter=jitter,
            instances=instances, cooldown=cooldown, loudness=loudness, loop=loop,
            positional=(bus == "Sfx") if positional is None else positional,
        )
        return function
    return register


# --- Interface -------------------------------------------------------------

def blip(freq, seconds, tau, shape="tri"):
    return lowpass(osc(freq, seconds, shape), 5000) * decay(seconds, tau, 0.002)


def tones(sequence, tau=0.09, shape="tri"):
    """Play (offset, frequency) pairs as soft blips."""
    return mix(*[(at, blip(freq, tau * 5, tau, shape)) for at, freq in sequence])


@effect("ui_hover", bus="Ui", volume=-14, instances=2, cooldown=40)
def ui_hover(rng):
    return blip(1250, 0.05, 0.012, "sine")


@effect("ui_click", bus="Ui", volume=-6, instances=3)
def ui_click(rng):
    tick = bandpass(noise(rng, 0.02), 1800, 6000) * decay(0.02, 0.004)
    return mix(tick * 0.8, blip(740, 0.07, 0.018), (0.012, blip(1110, 0.06, 0.014) * 0.6))


@effect("ui_back", bus="Ui", volume=-6, instances=2)
def ui_back(rng):
    return tones([(0, 740), (0.045, 494)], 0.03)


@effect("ui_error", bus="Ui", volume=-5, instances=1, cooldown=150)
def ui_error(rng):
    buzz = lowpass(osc(155, 0.11, "square") + osc(164, 0.11, "square"), 1500) * hump(0.11, 0.004, 0.03)
    return mix(buzz, (0.14, buzz))


@effect("ui_toggle", bus="Ui", volume=-8, instances=2)
def ui_toggle(rng):
    return mix(bandpass(noise(rng, 0.03), 900, 3500) * decay(0.03, 0.006), (0.02, blip(980, 0.06, 0.015)))


@effect("ui_ready", bus="Ui", volume=-5, instances=2)
def ui_ready(rng):
    return tones([(0, 440), (0.08, 659), (0.16, 880)], 0.09)


@effect("ui_player_joined", bus="Ui", volume=-6, instances=2)
def ui_player_joined(rng):
    return tones([(0, 523), (0.1, 784)], 0.1, "sine")


@effect("ui_player_left", bus="Ui", volume=-6, instances=2)
def ui_player_left(rng):
    return tones([(0, 784), (0.1, 523)], 0.1, "sine")


@effect("ui_chat", bus="Ui", volume=-8, instances=1, cooldown=100)
def ui_chat(rng):
    return tones([(0, 1175), (0.06, 1397)], 0.04, "sine")


@effect("ui_map_ping", bus="Ui", volume=-3, instances=3)
def ui_map_ping(rng):
    ping = osc(1480, 0.7) * decay(0.7, 0.16) + 0.3 * osc(2960, 0.7) * decay(0.7, 0.07)
    return mix(ping, (0.17, ping * 0.45), (0.34, ping * 0.2))


@effect("ui_countdown", bus="Ui", volume=-4, instances=1)
def ui_countdown(rng):
    return blip(660, 0.25, 0.06, "square")


@effect("ui_match_start", bus="Ui", volume=-2, instances=1)
def ui_match_start(rng):
    gong = sum(osc(f, 1.8) * decay(1.8, tau) * a for f, tau, a in
               [(147, 0.7, 1), (220, 0.6, 0.7), (331, 0.4, 0.5), (587, 0.25, 0.35), (893, 0.12, 0.2)])
    return room(mix(gong, bandpass(noise(rng, 0.1), 400, 3000) * decay(0.1, 0.02)), rng, 1.0, 0.3)


# --- Commands: instant feedback, played before the lockstep delay has passed ---

@effect("command_select", takes=2, bus="Ui", volume=-9, instances=2, cooldown=50)
def command_select(rng):
    base = rng.uniform(560, 620)
    return tones([(0, base), (0.03, base * 1.5)], 0.02)


@effect("command_move", takes=3, bus="Ui", volume=-7, instances=2, cooldown=50)
def command_move(rng):
    base = rng.uniform(420, 470)
    sweep = osc(glide(base, base * 1.6, 0.08), shape="tri") * hump(0.08, 0.005, 0.04)
    return mix(sweep, bandpass(noise(rng, 0.03), 1200, 4000) * decay(0.03, 0.006) * 0.5)


@effect("command_attack", takes=3, bus="Ui", volume=-5, instances=2, cooldown=50)
def command_attack(rng):
    base = rng.uniform(300, 330)
    stab = lowpass(osc(glide(base * 1.5, base, 0.09), shape="saw"), 2600) * decay(0.09, 0.035)
    return mix(stab, (0.085, stab * 0.8))


@effect("command_harvest", takes=2, bus="Ui", volume=-7, instances=2, cooldown=50)
def command_harvest(rng):
    base = rng.uniform(1300, 1500)
    return tones([(0, base), (0.05, base * 1.26), (0.1, base * 1.68)], 0.035, "sine")


@effect("command_stop", bus="Ui", volume=-7, instances=1, cooldown=50)
def command_stop(rng):
    return osc(glide(440, 220, 0.12), shape="tri") * hump(0.12, 0.003, 0.05)


@effect("command_group_assign", bus="Ui", volume=-8, instances=1)
def command_group_assign(rng):
    return mix(ui_toggle(rng), (0.07, blip(1320, 0.1, 0.025)))


# --- Weapons ----------------------------------------------------------------

def crack(rng, seconds, tau, low, high):
    return bandpass(noise(rng, seconds), low, high) * decay(seconds, tau, 0.0004)


def boom(rng, seconds, start, end, tau, bright, body=1.0):
    """The shared core of guns and explosions: a falling thump under darkening noise."""
    thump = osc(glide(start, end, seconds, 0.35)) * decay(seconds, tau * 0.8, 0.002)
    blast = sweep_lowpass(noise(rng, seconds), bright, max(90, bright * 0.03), 0.45) * decay(seconds, tau, 0.001)
    return drive(thump * body + blast * 1.6, 2.2)


def rounds(rng, count, gap, shot):
    return mix(*[(i * gap + rng.uniform(0, gap * 0.08), shot() * rng.uniform(0.85, 1.0)) for i in range(count)])


@effect("weapon_rifle", takes=4, volume=-9, jitter=0.06, instances=6, cooldown=35)
def weapon_rifle(rng):
    shot = lambda: mix(crack(rng, 0.09, 0.012, 900, 7000), boom(rng, 0.12, 240, 90, 0.025, 3500) * 0.6)
    return room(rounds(rng, 3, 0.075, shot), rng, 0.35, 0.12)


@effect("weapon_oathguard_rifle", takes=3, volume=-7, jitter=0.04, instances=5, cooldown=35)
def weapon_oathguard_rifle(rng):
    shot = lambda: mix(crack(rng, 0.12, 0.018, 600, 9000), boom(rng, 0.18, 300, 80, 0.04, 4500),
                       osc(glide(2600, 700, 0.12, 0.5)) * decay(0.12, 0.03) * 0.35)
    return room(rounds(rng, 2, 0.12, shot), rng, 0.45, 0.16)


@effect("weapon_scout_gun", takes=3, volume=-9, jitter=0.06, instances=5, cooldown=35)
def weapon_scout_gun(rng):
    shot = lambda: mix(crack(rng, 0.06, 0.009, 1300, 8000), boom(rng, 0.09, 300, 120, 0.018, 4500) * 0.5)
    return room(rounds(rng, 4, 0.055, shot), rng, 0.3, 0.1)


@effect("weapon_twin_autocannon", takes=3, volume=-6, jitter=0.05, instances=5, cooldown=40)
def weapon_twin_autocannon(rng):
    shot = lambda: mix(crack(rng, 0.1, 0.014, 500, 5500), boom(rng, 0.16, 200, 65, 0.035, 3000))
    return room(rounds(rng, 4, 0.085, shot), rng, 0.4, 0.13)


def cannon(rng, start, end, tau, bright, seconds):
    clank = sum(osc(f * rng.uniform(0.97, 1.03), 0.25) * decay(0.25, 0.04) for f in (410, 655, 1130)) * 0.06
    shot = mix(boom(rng, seconds, start, end, tau, bright, 1.3), crack(rng, 0.05, 0.008, 700, 9000) * 0.7,
               (0.09, clank))
    return room(shot, rng, 0.8, 0.2, 2500)


@effect("weapon_tank_cannon", takes=4, volume=-3, jitter=0.05, instances=5, cooldown=40)
def weapon_tank_cannon(rng):
    return cannon(rng, 170, 42, 0.13, 5000, 0.8)


@effect("weapon_colossus_cannon", takes=3, volume=0, jitter=0.04, instances=4, cooldown=50)
def weapon_colossus_cannon(rng):
    first = cannon(rng, 130, 32, 0.22, 4200, 1.2)
    return mix(first, (0.13, cannon(rng, 120, 30, 0.22, 3800, 1.2) * 0.85))


@effect("weapon_turret_cannon", takes=3, volume=-3, jitter=0.05, instances=4, cooldown=40)
def weapon_turret_cannon(rng):
    ring = sum(osc(f, 0.5) * decay(0.5, 0.09) for f in (320, 512, 860)) * 0.1
    return mix(cannon(rng, 200, 55, 0.1, 6500, 0.7), (0.02, ring))


@effect("weapon_siege_shell", takes=3, volume=-1, jitter=0.04, instances=4, cooldown=50)
def weapon_siege_shell(rng):
    whistle = osc(glide(900, 1700, 0.5)) * hump(0.5, 0.2, 0.3) * 0.06
    return mix(cannon(rng, 110, 34, 0.26, 2600, 1.3), (0.18, whistle))


def rocket(rng, seconds, low, high, pop=1.0):
    ignite = boom(rng, 0.2, 190, 60, 0.04, 3500) * pop
    hiss = bandpass(noise(rng, seconds), low, high) * hump(seconds, 0.03, seconds * 0.75)
    roar = lowpass(noise(rng, seconds), 500) * hump(seconds, 0.02, seconds * 0.7) * 1.2
    flutter = 1 + 0.25 * osc(38, seconds)
    return mix(ignite, (0.02, sweep_lowpass((hiss + roar) * flutter, 7000, 900) * 1.3))


@effect("weapon_shoulder_rocket", takes=3, volume=-6, jitter=0.05, instances=5, cooldown=40)
def weapon_shoulder_rocket(rng):
    return room(rocket(rng, 0.65, 900, 6000), rng, 0.4, 0.12)


@effect("weapon_turret_rockets", takes=3, volume=-4, jitter=0.05, instances=4, cooldown=40)
def weapon_turret_rockets(rng):
    return room(mix(rocket(rng, 0.75, 600, 5000), (0.16, rocket(rng, 0.7, 700, 5500) * 0.9)), rng, 0.5, 0.15)


@effect("weapon_hailstorm_rockets", takes=3, volume=-3, jitter=0.04, instances=4, cooldown=50)
def weapon_hailstorm_rockets(rng):
    salvo = [(i * 0.13 + rng.uniform(0, 0.02), rocket(rng, 0.8, 500, 5000, 0.8) * rng.uniform(0.8, 1)) for i in range(4)]
    return room(mix(*salvo), rng, 0.6, 0.16)


@effect("weapon_resonance_wave", takes=2, volume=-2, jitter=0.03, instances=4, cooldown=80)
def weapon_resonance_wave(rng):
    seconds = 1.1
    sweep = glide(95, 62, seconds)
    tone = sum(osc(sweep * k, phase=rng.uniform()) / k for k in (1, 2.01, 3.03, 5.02, 8.05))
    pulse = 0.55 + 0.45 * osc(glide(34, 13, seconds))
    charge = osc(glide(180, 900, 0.16)) * hump(0.16, 0.1, 0.03) * 0.5
    return room(mix(charge, (0.14, drive(tone * pulse, 1.6) * hump(seconds, 0.01, 0.8))), rng, 0.9, 0.3, 2500)


@effect("weapon_turncoat_gas", takes=2, volume=-5, jitter=0.05, instances=4, cooldown=80)
def weapon_turncoat_gas(rng):
    seconds = 1.0
    hiss = bandpass(noise(rng, seconds), 1500, 9000) * hump(seconds, 0.05, 0.7)
    gurgle = bandpass(noise(rng, seconds), 250, 700) * (0.5 + 0.5 * osc(glide(17, 9, seconds))) * hump(seconds, 0.1, 0.5)
    valve = mix(crack(rng, 0.05, 0.01, 500, 3000), (0.0, osc(glide(500, 260, 0.08)) * decay(0.08, 0.03)))
    return mix(valve, (0.03, hiss * 0.8 + gurgle * 1.2))


@effect("weapon_shade_charge", volume=-4, instances=2)
def weapon_shade_charge(rng):
    beeps = [(at, blip(1900, 0.07, 0.03, "square") * 0.5) for at in (0, 0.2, 0.36, 0.48, 0.56, 0.62, 0.66, 0.7)]
    return mix(crack(rng, 0.05, 0.01, 700, 4000), *beeps)


@effect("weapon_hammerfall_warhead", volume=2, instances=2)
def weapon_hammerfall_warhead(rng):
    seconds = 3.4
    roar = sweep_lowpass(brown(rng, seconds) * 2 + noise(rng, seconds) * 0.6, 500, 3500, 0.7)
    crackle = bandpass(noise(rng, seconds) ** 5, 800, 5000) * 1.5
    rise = osc(glide(38, 75, seconds)) * 0.5
    launch = drive((roar + crackle + rise) * hump(seconds, 0.5, 1.8), 1.8)
    return room(mix(boom(rng, 0.8, 120, 30, 0.2, 2500), (0.1, launch)), rng, 1.5, 0.3, 2000)


# --- Impacts and explosions -------------------------------------------------

def debris(rng, seconds, count, low=700, high=4500):
    """Bits of metal and stone landing after a blast."""
    parts = []
    for _ in range(count):
        size = rng.uniform(0.02, 0.07)
        ring = osc(rng.uniform(500, 2600), size) * decay(size, size * 0.25) * 0.4
        parts.append((seconds * rng.beta(1.4, 2.5), (crack(rng, size, size * 0.2, low, high) + ring) * rng.uniform(0.1, 0.5)))
    return mix(*parts)


@effect("impact_bullet", takes=4, volume=-13, jitter=0.1, instances=5, cooldown=40)
def impact_bullet(rng):
    ping = osc(glide(rng.uniform(1900, 3200), rng.uniform(900, 1500), 0.14)) * decay(0.14, 0.035)
    return mix(crack(rng, 0.06, 0.01, 800, 6000), ping * 0.35)


@effect("impact_shell", takes=3, volume=-6, jitter=0.07, instances=5, cooldown=40)
def impact_shell(rng):
    return room(mix(boom(rng, 0.45, 150, 45, 0.08, 4000), (0.04, debris(rng, 0.35, 8))), rng, 0.5, 0.15)


@effect("impact_sand", takes=3, volume=-8, jitter=0.07, instances=5, cooldown=40)
def impact_sand(rng):
    spray = bandpass(noise(rng, 0.6), 1200, 7000) * hump(0.6, 0.06, 0.5) * 0.35
    return mix(boom(rng, 0.4, 120, 40, 0.09, 1200), (0.03, spray))


@effect("explosion_infantry", takes=2, volume=-7, jitter=0.07, instances=4, cooldown=40)
def explosion_infantry(rng):
    return room(boom(rng, 0.4, 170, 50, 0.08, 3000), rng, 0.4, 0.12)


@effect("explosion_vehicle_light", takes=3, volume=-3, jitter=0.06, instances=4, cooldown=50)
def explosion_vehicle_light(rng):
    return room(mix(boom(rng, 0.9, 140, 36, 0.18, 5000), (0.08, debris(rng, 0.8, 16))), rng, 0.8, 0.2, 3000)


@effect("explosion_vehicle_heavy", takes=3, volume=0, jitter=0.05, instances=4, cooldown=50)
def explosion_vehicle_heavy(rng):
    second = boom(rng, 1.0, 100, 30, 0.22, 3200) * 0.8
    return room(mix(boom(rng, 1.4, 115, 28, 0.3, 4500), (0.17, second), (0.15, debris(rng, 1.2, 26))), rng, 1.1, 0.25, 2500)


@effect("explosion_building", takes=3, volume=2, jitter=0.04, instances=3, cooldown=80)
def explosion_building(rng):
    seconds = 2.4
    blasts = [(at, boom(rng, 1.3, rng.uniform(85, 120), 26, 0.3, rng.uniform(2500, 5000)) * a)
              for at, a in ((0, 1.0), (0.28, 0.7), (0.62, 0.85))]
    rubble = lowpass(noise(rng, seconds) * brown(rng, seconds), 900) * hump(seconds, 0.4, 1.6) * 3
    return room(mix(*blasts, (0.2, rubble), (0.3, debris(rng, 2.0, 50, 300, 2500))), rng, 1.4, 0.25, 2200)


@effect("explosion_hammerfall_warhead", volume=5, instances=2, loudness=-14)
def explosion_hammerfall_warhead(rng):
    seconds = 4.5
    rumble = lowpass(brown(rng, seconds), 220) * hump(seconds, 0.05, 3.8) * 1.8
    shock = boom(rng, 3.0, 90, 20, 0.8, 7000, 1.5)
    return room(drive(mix(shock, (0.12, boom(rng, 2.4, 70, 22, 0.6, 2500)), rumble, (0.5, debris(rng, 2.8, 60, 250, 2500))), 1.3),
                rng, 2.4, 0.35, 1800)


@effect("infantry_death", takes=4, volume=-9, jitter=0.08, instances=4, cooldown=60)
def infantry_death(rng):
    """A short voiced cry: a falling glottal buzz through two vowel resonances."""
    seconds = rng.uniform(0.28, 0.42)
    start = rng.uniform(170, 240)
    buzz = osc(glide(start, start * 0.55, seconds) * (1 + 0.03 * osc(23, seconds)), shape="saw") + noise(rng, seconds) * 0.35
    open_vowel = bandpass(buzz, 560, 900) + 0.7 * bandpass(buzz, 1050, 1400) + 0.25 * bandpass(buzz, 2300, 2900)
    thud = boom(rng, 0.2, 130, 50, 0.04, 900) * 0.4
    return mix(open_vowel * hump(seconds, 0.02, seconds * 0.6), (seconds * 0.85, thud))


@effect("infantry_crushed", takes=2, volume=-8, jitter=0.08, instances=3, cooldown=60)
def infantry_crushed(rng):
    snaps = [(rng.uniform(0, 0.16), crack(rng, 0.04, 0.007, 500, 3500) * rng.uniform(0.4, 1)) for _ in range(9)]
    return mix(boom(rng, 0.25, 110, 45, 0.06, 700), *snaps)


# --- Construction and buildings ---------------------------------------------

def clang(rng, base, seconds=0.5, tau=0.1):
    partials = ((1, 1), (1.51, 0.7), (2.32, 0.55), (3.17, 0.35), (4.63, 0.25))
    ring = sum(osc(base * r * rng.uniform(0.995, 1.005), seconds) * decay(seconds, tau / r ** 0.5) * a for r, a in partials)
    return mix(ring * 0.5, crack(rng, 0.03, 0.005, 1000, 7000) * 0.6)


@effect("build_place", takes=2, volume=-3, jitter=0.03, instances=2)
def build_place(rng):
    dust = bandpass(noise(rng, 0.7), 300, 2200) * hump(0.7, 0.05, 0.6) * 0.4
    return room(mix(boom(rng, 0.5, 105, 38, 0.12, 1500), (0.03, clang(rng, 210) * 0.5), (0.05, dust)), rng, 0.6, 0.18)


@effect("build_slab", takes=2, volume=-6, jitter=0.05, instances=2)
def build_slab(rng):
    scrape = bandpass(noise(rng, 0.22), 400, 2500) * hump(0.22, 0.05, 0.1) * 0.6
    return mix(scrape, (0.17, boom(rng, 0.3, 120, 48, 0.06, 1100)))


@effect("build_construct_loop", volume=-14, instances=2, loop=True)
def build_construct_loop(rng):
    seconds = 4.0
    motor = lowpass(osc(58, seconds, "saw") + osc(87.25, seconds, "saw"), 420) * 0.35
    hits = [(at, clang(rng, rng.uniform(280, 520), 0.35, 0.06) * rng.uniform(0.4, 0.9))
            for at in (0.35, 0.85, 1.35, 1.95, 2.2, 2.7, 3.2)]
    drill = bandpass(osc(172, 0.6, "saw") * osc(41, 0.6, "square"), 500, 3500) * hump(0.6, 0.05, 0.1) * 0.35
    return make_loop(mix(motor, *hits, (1.45, drill))[:samples(seconds)], 0.25)


@effect("build_complete", bus="Ui", volume=-5, instances=1)
def build_complete(rng):
    return room(mix(clang(rng, 392, 0.8, 0.16), (0.12, clang(rng, 587, 0.9, 0.2))), rng, 0.6, 0.2)


@effect("build_cancel", bus="Ui", volume=-6, instances=1)
def build_cancel(rng):
    return mix(tones([(0, 494), (0.07, 392), (0.14, 294)], 0.05), crack(rng, 0.04, 0.01, 600, 3000) * 0.4)


@effect("unit_ready", bus="Ui", volume=-6, instances=1, cooldown=100)
def unit_ready(rng):
    horn = lowpass(osc(294, 0.22, "saw") + osc(441, 0.22, "saw"), 1900) * hump(0.22, 0.015, 0.1)
    return mix(horn * 0.7, (0.13, lowpass(osc(588, 0.28, "saw"), 2200) * hump(0.28, 0.015, 0.2)))


@effect("building_sold", bus="Ui", volume=-4, instances=1)
def building_sold(rng):
    coins = [(i * 0.055, blip(rng.uniform(1900, 3100), 0.14, 0.035, "sine") * 0.7) for i in range(7)]
    return mix(boom(rng, 0.3, 90, 45, 0.07, 900) * 0.6, *coins)


@effect("building_captured", bus="Sfx", volume=-2, instances=1)
def building_captured(rng):
    door = mix(clang(rng, 150, 0.6, 0.12), boom(rng, 0.3, 90, 40, 0.07, 900))
    return room(mix(door, (0.25, tones([(0, 392), (0.09, 523), (0.18, 784)], 0.08, "square") * 0.35)), rng, 0.6, 0.2)


@effect("building_decay", takes=2, volume=-12, jitter=0.08, instances=2, cooldown=1500)
def building_decay(rng):
    """Played while a building without a foundation slab is wearing down."""
    creak = osc(glide(95, 70, 0.6) * (1 + 0.2 * osc(7, 0.6)), shape="saw")
    return mix(bandpass(creak, 400, 1600) * hump(0.6, 0.2, 0.3), (0.2, debris(rng, 0.8, 12, 500, 2500) * 1.2))


@effect("repair_loop", volume=-13, instances=3, loop=True)
def repair_loop(rng):
    seconds = 2.6
    gate = lowpass((noise(rng, seconds) > 0.0).astype(float), 14) * 2 - 1
    arc = bandpass(noise(rng, seconds) + osc(100, seconds, "square") * 0.6, 1800, 7500) * np.clip(0.4 + gate * 6, 0, 1)
    return make_loop(arc + lowpass(osc(100, seconds, "saw"), 300) * 0.15, 0.25)


@effect("power_down", bus="Ui", volume=-3, instances=1)
def power_down(rng):
    seconds = 1.5
    hum = osc(glide(210, 28, seconds, 0.8), shape="saw") + osc(glide(316, 42, seconds, 0.8), shape="saw") * 0.5
    return mix(sweep_lowpass(hum, 2600, 120) * hump(seconds, 0.01, 0.7), clang(rng, 130, 0.4, 0.06) * 0.6)


@effect("power_up", bus="Ui", volume=-4, instances=1)
def power_up(rng):
    seconds = 1.1
    hum = osc(glide(40, 220, seconds, 0.7), shape="saw") + osc(glide(60, 331, seconds, 0.7), shape="saw") * 0.5
    return sweep_lowpass(hum, 200, 2600) * hump(seconds, 0.2, 0.35)


@effect("radar_online", bus="Ui", volume=-5, instances=1)
def radar_online(rng):
    static = bandpass(noise(rng, 0.35), 1500, 6000) * hump(0.35, 0.02, 0.3) * 0.35
    return mix(static, (0.2, tones([(0, 988), (0.12, 988), (0.24, 1319)], 0.07, "sine")))


@effect("radar_offline", bus="Ui", volume=-5, instances=1)
def radar_offline(rng):
    static = bandpass(noise(rng, 0.7), 900, 6000) * hump(0.7, 0.01, 0.6) * 0.6
    return mix(tones([(0, 988), (0.1, 659)], 0.06, "sine"), (0.12, static))


@effect("spaceport_delivery", volume=0, instances=2)
def spaceport_delivery(rng):
    seconds = 3.2
    jet = sweep_lowpass(noise(rng, seconds), 600, 4200, 1.4) * hump(seconds, 1.4, 1.0)
    whine = osc(glide(1500, 420, seconds)) * hump(seconds, 1.0, 1.4) * 0.12
    return room(mix(jet + whine, (2.75, boom(rng, 0.7, 90, 34, 0.15, 1400))), rng, 1.0, 0.2, 2500)


@effect("turret_rotate", volume=-17, jitter=0.05, instances=3, cooldown=200)
def turret_rotate(rng):
    servo = osc(glide(330, 390, 0.35), shape="saw") * (0.7 + 0.3 * osc(52, 0.35))
    return bandpass(servo, 500, 3000) * hump(0.35, 0.04, 0.08)


# --- Economy ------------------------------------------------------------------

def crystal_chime(rng, base, seconds=0.5):
    return sum(osc(base * r, seconds) * decay(seconds, 0.12 / r) * a for r, a in ((1, 1), (2.76, 0.5), (5.4, 0.25)))


@effect("harvester_harvest_loop", volume=-11, instances=3, loop=True)
def harvester_harvest_loop(rng):
    seconds = 3.2
    grind = bandpass(noise(rng, seconds), 200, 1500) * (0.6 + 0.4 * osc(11, seconds))
    auger = lowpass(osc(46, seconds, "saw"), 380) * 0.5
    chips = [(rng.uniform(0.05, 2.6), crystal_chime(rng, rng.uniform(1300, 2900)) * rng.uniform(0.04, 0.13)) for _ in range(22)]
    return make_loop(mix(grind + auger, *chips)[:samples(seconds)], 0.3)


@effect("harvester_unload", takes=2, volume=-8, jitter=0.03, instances=3)
def harvester_unload(rng):
    seconds = 1.8
    pour = bandpass(noise(rng, seconds), 700, 5000) * hump(seconds, 0.3, 0.8) * 0.5
    chips = [(0.15 + rng.uniform(0, 1.4), crystal_chime(rng, rng.uniform(1100, 3200)) * rng.uniform(0.1, 0.3)) for _ in range(34)]
    return mix(clang(rng, 170, 0.5, 0.08) * 0.6, (0.1, pour), *chips)


@effect("credits_up", takes=2, bus="Ui", volume=-18, jitter=0.03, instances=1, cooldown=60)
def credits_up(rng):
    return blip(rng.uniform(2300, 2500), 0.05, 0.012, "sine")


@effect("credits_down", takes=2, bus="Ui", volume=-20, jitter=0.03, instances=1, cooldown=60)
def credits_down(rng):
    return blip(rng.uniform(1150, 1250), 0.05, 0.01, "sine")


# --- Movement -----------------------------------------------------------------

def engine(rng, base, seconds, tone, rattle, treads=0.0):
    """Cylinder pulses at a whole number of cycles, so the loop keeps its beat."""
    wobble = 1 + 0.015 * osc(2 / seconds * 2, seconds)
    firing = osc(np.full(samples(seconds), base) * wobble, shape="saw") + 0.6 * osc(base / 2, seconds, "square")
    body = lowpass(firing + noise(rng, seconds) * rattle, tone)
    if treads:
        rate = round(9 * seconds) / seconds
        clack = np.clip(osc(rate, seconds), 0, 1) ** 6
        body = body + bandpass(noise(rng, seconds), 600, 2600) * clack * treads
    return make_loop(drive(body, 1.4), 0.3)


@effect("engine_scout_loop", volume=-19, instances=3, loop=True)
def engine_scout_loop(rng):
    return engine(rng, 92, 2.3, 1500, 0.35)


@effect("engine_light_loop", volume=-18, instances=3, loop=True)
def engine_light_loop(rng):
    return engine(rng, 66, 2.3, 1000, 0.4)


@effect("engine_tank_loop", volume=-16, instances=3, loop=True)
def engine_tank_loop(rng):
    return engine(rng, 44, 2.5, 700, 0.5, 0.7)


@effect("engine_heavy_loop", volume=-15, instances=3, loop=True)
def engine_heavy_loop(rng):
    return engine(rng, 31, 2.8, 520, 0.7, 1.0)


@effect("engine_skylift_loop", volume=-14, instances=3, loop=True)
def engine_skylift_loop(rng):
    seconds = 2.4
    chop = 0.5 + 0.5 * osc(12.5, seconds)
    wash = bandpass(noise(rng, seconds), 150, 1600) * (0.35 + 0.65 * chop ** 2)
    turbine = (osc(612, seconds) + 0.5 * osc(918, seconds)) * 0.05
    return make_loop(wash + turbine + osc(50, seconds) * chop * 0.4, 0.3)


@effect("skylift_pickup", volume=-9, instances=2)
def skylift_pickup(rng):
    winch = bandpass(osc(glide(140, 260, 0.6), shape="saw"), 300, 2200) * hump(0.6, 0.05, 0.1) * 0.5
    return mix(clang(rng, 240, 0.4, 0.07), (0.1, winch), (0.68, clang(rng, 300, 0.4, 0.07) * 0.7))


@effect("base_crawler_deploy", volume=-2, instances=2)
def base_crawler_deploy(rng):
    hydraulics = bandpass(noise(rng, 1.4), 900, 5000) * hump(1.4, 0.2, 0.7) * 0.4
    servo = lowpass(osc(glide(70, 130, 1.4), shape="saw"), 700) * hump(1.4, 0.1, 0.3) * 0.7
    return room(mix(hydraulics + servo, (0.5, clang(rng, 190) * 0.6), (1.35, boom(rng, 0.7, 95, 34, 0.16, 1500)),
                    (1.38, clang(rng, 140) * 0.6)), rng, 0.8, 0.2)


# --- Palace powers ----------------------------------------------------------------

@effect("power_oathguard_call", volume=-1, instances=1)
def power_oathguard_call(rng):
    def brass(freq, seconds):
        tone = sum(osc(freq * k * d, seconds) / k for k in range(1, 9) for d in (0.997, 1.003))
        return sweep_lowpass(tone, 700, 2600, 0.4) * hump(seconds, 0.05, 0.25)
    return room(mix(brass(196, 0.35), (0.3, brass(294, 0.35)), (0.6, brass(392, 1.0)), (0.6, brass(294, 1.0) * 0.7)), rng, 1.6, 0.35)


@effect("power_shade_infiltration", volume=-3, instances=1)
def power_shade_infiltration(rng):
    seconds = 1.7
    shimmer = sum(osc(glide(f, f * 0.4, seconds) * (1 + 0.01 * osc(6 + i, seconds))) for i, f in enumerate((880, 1174, 1661, 2093)))
    breath = bandpass(noise(rng, seconds), 2500, 9000) * 0.8
    return room((shimmer * 0.3 + breath) * hump(seconds, 0.7, 0.9), rng, 1.2, 0.4)


@effect("power_hammerfall_siren", volume=0, instances=1, positional=False)
def power_hammerfall_siren(rng):
    seconds = 4.0
    pitch = 330 + 190 * (0.5 - 0.5 * np.cos(2 * np.pi * times(seconds) / 2.0))
    siren = lowpass(osc(pitch, shape="saw") + osc(pitch * 1.01, shape="saw"), 1700) * hump(seconds, 0.2, 0.8)
    return room(siren, rng, 1.8, 0.4, 2500)


# --- The Maw --------------------------------------------------------------------------

@effect("sand_beast_rumble_loop", volume=-7, instances=2, loop=True)
def sand_beast_rumble_loop(rng):
    seconds = 6.0
    ground = lowpass(brown(rng, seconds), 260) * (0.7 + 0.3 * osc(0.75, seconds)) * 1.6
    hiss = bandpass(noise(rng, seconds), 1800, 6500) * (0.45 + 0.35 * osc(0.5, seconds)) * 0.14
    groan = lowpass(osc(41 * (1 + 0.06 * osc(0.5, seconds)), shape="saw"), 260) * 0.35
    return make_loop(ground + hiss + groan, 0.8)


def beast_voice(rng, start, end, seconds):
    pitch = glide(start, end, seconds) * (1 + 0.09 * lowpass(noise(rng, seconds), 18) * 8)
    throat = osc(pitch, shape="saw") + 0.8 * osc(pitch * 0.503, shape="saw") + noise(rng, seconds) * 0.7
    rasp = 0.55 + 0.45 * osc(glide(31, 17, seconds), shape="tri")
    formed = bandpass(throat, 140, 420) * 1.4 + bandpass(throat, 620, 980) * 0.7 + bandpass(throat, 1700, 2600) * 0.3
    return drive(formed * rasp, 2.5)


@effect("sand_beast_emerge", takes=2, volume=3, instances=2, loudness=-14)
def sand_beast_emerge(rng):
    spray = bandpass(noise(rng, 1.6), 700, 7000) * hump(1.6, 0.25, 1.2) * 0.6
    roar = beast_voice(rng, 120, 58, 1.7) * hump(1.7, 0.18, 0.9)
    return room(mix(boom(rng, 1.4, 70, 24, 0.35, 1200), spray, (0.12, roar)), rng, 1.6, 0.3, 2200)


@effect("sand_beast_swallow", takes=2, volume=1, instances=2)
def sand_beast_swallow(rng):
    gulp = osc(glide(190, 48, 0.4, 0.6)) * hump(0.4, 0.03, 0.2)
    crunch = mix(*[(rng.uniform(0, 0.4), crack(rng, 0.09, 0.02, 250, 2500) * rng.uniform(0.4, 1)) for _ in range(10)])
    sink = sweep_lowpass(noise(rng, 1.4), 4000, 250) * hump(1.4, 0.2, 1.1) * 0.5
    return room(mix(boom(rng, 0.5, 100, 35, 0.12, 1200), crunch, (0.35, gulp), (0.5, sink), (0.95, gulp * 0.5)), rng, 0.9, 0.2, 2000)


@effect("sand_beast_dive", volume=-3, instances=2)
def sand_beast_dive(rng):
    sand = sweep_lowpass(noise(rng, 2.0), 5000, 200) * hump(2.0, 0.15, 1.7)
    return mix(sand, (0.1, beast_voice(rng, 80, 40, 1.0) * hump(1.0, 0.2, 0.7) * 0.6))


# --- Alert stings: played just before the matching voice line ----------------------------

@effect("alert_attack", bus="Ui", volume=-3, instances=1, cooldown=3000)
def alert_attack(rng):
    pulse = lowpass(osc(587, 0.12, "square") + osc(622, 0.12, "square") * 0.7, 2600) * hump(0.12, 0.005, 0.04)
    return room(mix(pulse, (0.16, pulse), (0.32, pulse)), rng, 0.4, 0.15)


@effect("alert_low_power", bus="Ui", volume=-4, instances=1, cooldown=3000)
def alert_low_power(rng):
    sag = lambda: lowpass(osc(glide(330, 247, 0.28), shape="square"), 1500) * hump(0.28, 0.01, 0.08)
    return mix(sag(), (0.34, sag()))


@effect("alert_sand_beast", bus="Ui", volume=-1, instances=1, cooldown=3000)
def alert_sand_beast(rng):
    drum = lambda: boom(rng, 0.5, 95, 40, 0.12, 700)
    moan = lowpass(osc(glide(98, 147, 0.9), shape="saw") + osc(glide(104, 156, 0.9), shape="saw"), 900) * hump(0.9, 0.3, 0.4)
    return room(mix(drum(), (0.22, drum()), (0.3, moan * 0.6)), rng, 1.0, 0.3)


@effect("alert_info", bus="Ui", volume=-7, instances=1, cooldown=300)
def alert_info(rng):
    return tones([(0, 659), (0.09, 880)], 0.08, "sine")


@effect("alert_objective", bus="Ui", volume=-4, instances=1)
def alert_objective(rng):
    return room(tones([(0, 440), (0.13, 587), (0.26, 880), (0.26, 660)], 0.16), rng, 0.8, 0.25)
