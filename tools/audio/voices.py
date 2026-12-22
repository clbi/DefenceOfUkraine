"""Spoken lines, read by the free CMU ARCTIC voices in Flite and treated as radio traffic."""

import subprocess
import tempfile
from pathlib import Path

import numpy as np
from scipy.io import wavfile
from scipy.signal import resample_poly

from synth import SR, bandpass, decay, drive, highpass, hump, lowpass, mix, noise, room, rng_for

# Command announcer: heard over everything else, so lines are short and calm.
ANNOUNCER = {
    "base_under_attack": "Base under attack.",
    "harvester_under_attack": "Harvester under attack.",
    "ally_under_attack": "Our ally is under attack.",
    "low_power": "Low power.",
    "power_restored": "Power restored.",
    "construction_complete": "Construction complete.",
    "building_placement_blocked": "Cannot build there.",
    "building_lost": "Building lost.",
    "building_captured": "Building captured.",
    "building_sold": "Building sold.",
    "building_decaying": "Building needs a foundation.",
    "unit_ready": "Unit ready.",
    "unit_lost": "Unit lost.",
    "harvester_lost": "Harvester lost.",
    "reinforcements_arrived": "Reinforcements have arrived.",
    "spaceport_delivery": "Spaceport delivery has landed.",
    "insufficient_credits": "Insufficient credits.",
    "storage_full": "Storage full. Build more silos.",
    "field_depleted": "Crystal field depleted.",
    "new_technology": "New technology available.",
    "radar_online": "Radar online.",
    "radar_offline": "Radar offline.",
    "sand_beast_detected": "Warning. The Maw is near.",
    "sand_beast_attack": "The Maw has taken a unit.",
    "palace_ready": "Palace weapon ready.",
    "hammerfall_launched": "Warning. Missile launch detected.",
    "shade_detected": "Saboteur detected.",
    "enemy_sighted": "Enemy sighted.",
    "player_defeated": "A commander has been defeated.",
    "player_disconnected": "Connection to a commander lost.",
    "player_reconnected": "Commander reconnected.",
    "computer_takeover": "Computer control engaged.",
    "game_paused": "Game paused.",
    "game_resumed": "Game resumed.",
    "match_start": "Commander, the desert is yours.",
    "victory": "Victory is ours.",
    "defeat": "We have been defeated.",
    "mission_accomplished": "Mission accomplished.",
    "mission_failed": "Mission failed.",
    "objective_updated": "Objective updated.",
    "game_saved": "Game saved.",
}

# Unit crews answer a selection or an order. Each list is one id with several takes.
CREWS = {
    "infantry": {
        "select": ["Squad ready.", "Standing by.", "Yes, commander?"],
        "move": ["Moving out.", "On our way.", "Understood."],
        "attack": ["Opening fire.", "Engaging.", "Take them down."],
    },
    "vehicle": {
        "select": ["Crew ready.", "Engine running.", "Awaiting orders."],
        "move": ["Rolling.", "Changing course.", "Copy that."],
        "attack": ["Target locked.", "Guns ready.", "Firing now."],
    },
    "engineer": {
        "select": ["Engineer here.", "Tools ready."],
        "move": ["Right away.", "Keep me covered."],
        "attack": ["I will take that building."],
    },
    "harvester": {
        "select": ["Harvester ready.", "Ready to collect."],
        "move": ["Heading there.", "Watch the sand."],
        "harvest": ["Starting collection.", "Back to the field."],
    },
    "skylift": {
        "select": ["Skylift in the air."],
        "move": ["Changing heading."],
    },
}

# voice name, playback speed-up (raises pitch), Flite duration stretch
ANNOUNCER_CAST = ("slt", 0.96, 1.0)
CREW_CAST = {
    "infantry": ("rms", 1.05, 1.05),
    "vehicle": ("rms", 0.88, 0.92),
    "engineer": ("awb", 1.05, 1.08),
    "harvester": ("awb", 0.88, 0.95),
    "skylift": ("slt", 1.06, 1.05),
}


def prepare(rate, data, speed):
    """Bring a synthesised line to our sample rate and cut the silence around it."""
    x = data / 32768.0
    x = resample_poly(x, SR // 100, int(round(rate * speed)) // 100)
    loud = np.nonzero(np.abs(x) > 0.02 * np.abs(x).max())[0]
    return x[max(0, loud[0] - 600):loud[-1] + 2500]


def speak(text, voice, speed, stretch):
    with tempfile.TemporaryDirectory() as folder:
        path = Path(folder) / "line.wav"
        subprocess.run(["flite", "-voice", voice, "--setf", f"duration_stretch={stretch}", "-t", text, "-o", str(path)],
                       check=True, capture_output=True)
        return prepare(*wavfile.read(path), speed)


def compress(x, strength=0.5):
    envelope = np.sqrt(lowpass(x ** 2, 12, 1).clip(1e-7))
    return x * (envelope / envelope.max() + 0.04) ** -strength


def finish_announcer(x, seed):
    """Clear and close, with a little of the command room around it."""
    x = highpass(compress(x), 170)
    x = x / np.abs(x).max()
    presence = bandpass(x, 2200, 5200) * 0.7
    doubled = mix(x + presence, (0.011, x * 0.28))
    return room(doubled, rng_for(seed), 0.45, 0.10, 3500)


def finish_radio(x, seed):
    """Narrow and driven, between two clicks of the transmit key."""
    rng = rng_for(seed)
    x = compress(x, 0.6)
    x = bandpass(x / np.abs(x).max(), 330, 3600, 2)
    x = drive(x / np.abs(x).max(), 1.8)
    hiss = bandpass(noise(rng, len(x) / SR + 0.1), 900, 4200) * hump(len(x) / SR + 0.1, 0.01, 0.03) * 0.035
    click = bandpass(noise(rng, 0.03), 900, 4000) * decay(0.03, 0.006) * 0.35
    return mix(click, hiss, (0.05, x), (len(x) / SR + 0.08, click * 0.7))


def announcer(text):
    return finish_announcer(speak(text, *ANNOUNCER_CAST), "announcer" + text)


def radio(text, crew):
    return finish_radio(speak(text, *CREW_CAST[crew]), crew + text)


def lines():
    """Yield (id, take text, role) for every recording."""
    for name, text in ANNOUNCER.items():
        yield f"voice_{name}", text, "announcer"
    for crew, orders in CREWS.items():
        for order, texts in orders.items():
            for text in texts:
                yield f"voice_{crew}_{order}", text, crew
