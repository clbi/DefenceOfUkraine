"""English lines with a Ukrainian or Russian accent, for Defence of Ukraine.

A Ukrainian and a Russian synthetic voice each read the English words spelled the way
their own language would sound them out, so the accent comes from the voices' native
sounds and rhythm. An acute accent marks the stressed vowel.

Piper varies each reading a little, so a line is read a few times and the first take that a
speech recogniser for English understands is kept. Rebuilding gives slightly different files.

Only voices trained on CC0 recordings are used. Check the MODEL_CARD of a voice before
adding it: some of Piper's Russian voices do not allow commercial use.
"""

import functools
import os
import re
import urllib.request
from pathlib import Path

import numpy as np
from piper_tts import PiperVoice, SynthesisConfig
from pocketsphinx import Decoder
from scipy.signal import resample_poly

from synth import level, trim
from voices import finish_announcer, finish_radio, prepare

MODELS = "https://huggingface.co/rhasspy/piper-voices/resolve/97f2183611472245675bc257b5849a85ad0e853e"
CACHE = Path(os.environ.get("XDG_CACHE_HOME", Path.home() / ".cache")) / "sandbreaker-voices"
TAKES = 8

FACTIONS = ("ukraine", "russia")

# id: (English, Ukrainian spelling, Russian spelling)
ANNOUNCER = {
    "base_under_attack": ("Base under attack.", "Бейз а́ндер ете́к.", "Бэйз а́ндэр этэ́к."),
    "harvester_under_attack": ("Harvester under attack.", "Га́рвестер а́ндер ете́к.", "Ха́рвэстэр а́ндэр этэ́к."),
    "ally_under_attack": ("Our ally is under attack.", "А́уер е́лай із а́ндер ете́к.", "А́уэр э́лай из а́ндэр этэ́к."),
    "low_power": ("Low power.", "Ло́у па́уер.", "Ло́у па́уэр."),
    "power_restored": ("Power restored.", "Па́уер рісто́рд.", "Па́уэр ристо́рд."),
    "construction_complete": ("Construction complete.", "Констра́кшен комплі́т.", "Констра́кшэн компли́т."),
    "building_placement_blocked": ("Cannot build there.", "Ке́нот білд зе́ер.", "Кэ́ннот билд зэ́эр."),
    "building_lost": ("Building lost.", "Бі́лдінґ лост.", "Би́лдинг лост."),
    "building_captured": ("Building captured.", "Бі́лдінґ ке́пчерд.", "Би́лдинг кэ́пчэрд."),
    "building_sold": ("Building sold.", "Бі́лдінґ со́улд.", "Би́лдинг со́улд."),
    "unit_ready": ("Unit ready.", "Ю́ніт ре́ді.", "Ю́нит рэ́ди."),
    "unit_lost": ("Unit lost.", "Ю́ніт лост.", "Ю́нит лост."),
    "harvester_lost": ("Harvester lost.", "Га́рвестер лост.", "Ха́рвэстэр лост."),
    "reinforcements_arrived": ("Reinforcements have arrived.", "Реінфо́рсментс гев ера́йвд.", "Реинфо́рсмэнтс хэв эра́йвд."),
    "spaceport_delivery": ("The supply train has arrived.", "Зе сапла́й трейн гез ера́йвд.", "Зэ сапла́й трэйн хэз эра́йвд."),
    "insufficient_credits": ("Insufficient credits.", "Інсафі́шент кре́дітс.", "Инсафи́шэнт крэ́дитс."),
    "storage_full": ("Storage full. Build more silos.", "Сто́редж фул. Білд мор са́йлоуз.", "Сто́рэдж фул. Билд мор са́йлоуз."),
    "radar_online": ("Radar online.", "Ре́йдар онла́йн.", "Рэ́йдар онла́йн."),
    "radar_offline": ("Radar offline.", "Ре́йдар офла́йн.", "Рэ́йдар офла́йн."),
    "palace_ready": ("Missile strike ready.", "Мі́сайл страйк ре́ді.", "Ми́сайл страйк рэ́ди."),
    "hammerfall_launched": ("Warning. Missile launch detected.", "Во́рнінґ. Мі́сайл лонч діте́ктед.", "Во́рнинг. Ми́сайл лонч дитэ́ктэд."),
    "player_defeated": ("A commander has been defeated.", "Е кома́ндер гез бін діфі́тед.", "Э кома́ндэр хэз бин дифи́тэд."),
    "computer_takeover": ("Computer control engaged.", "Комп'ю́тер контро́ул енґе́йджд.", "Компью́тэр контро́ул энгэ́йджд."),
    "game_paused": ("Game paused.", "Ґейм позд.", "Гэйм позд."),
    "game_resumed": ("Game resumed.", "Ґейм різу́мд.", "Гэйм ризу́мд."),
    "victory": ("Victory is ours.", "Ві́кторі із а́уерз.", "Ви́ктори из а́уэрз."),
    "defeat": ("We have been defeated.", "Ві гев бін діфі́тед.", "Ви хэв бин дифи́тэд."),
}

CREWS = {
    "infantry_select": [
        ("Squad ready.", "Сквод ре́ді.", "Сквод рэ́ди."),
        ("Standing by.", "Сте́ндінґ бай.", "Стэ́ндинг бай."),
        ("Yes, commander?", "Єс, кома́ндер?", "Йес, кома́ндэр?"),
    ],
    "infantry_move": [
        ("Moving out.", "Му́вінґ а́ут.", "Му́винг а́ут."),
        ("On our way.", "Он а́уер вей.", "Он а́уэр вэй."),
        ("Understood.", "Андерсту́д.", "Андэрсту́д."),
    ],
    "infantry_attack": [
        ("Opening fire.", "О́упенінґ фа́єр.", "О́упэнинг фа́йэр."),
        ("Engaging.", "Енґе́йджінґ.", "Энгэ́йджинг."),
        ("Take them down.", "Тейк зем да́ун.", "Тэйк зэм да́ун."),
    ],
    "vehicle_select": [
        ("Crew ready.", "Кру ре́ді.", "Кру рэ́ди."),
        ("Engine running.", "Е́нджин ра́нінґ.", "Э́нджин ра́нинг."),
        ("Awaiting orders.", "Еве́йтінґ о́рдерз.", "Эвэ́йтинг о́рдэрз."),
    ],
    "vehicle_move": [
        ("On the move.", "Он зе мув.", "Он зэ мув."),
        ("Changing course.", "Че́йнджінґ корс.", "Чэ́йнджинг корс."),
        ("Orders received.", "О́рдерз рісі́вд.", "О́рдэрз риси́вд."),
    ],
    "vehicle_attack": [
        ("Target locked.", "Та́рґет лакт.", "Та́ргэт лакт."),
        ("Guns ready.", "Ґанз ре́ді.", "Ганз рэ́ди."),
        ("Firing now.", "Фа́єрінґ на́у.", "Фа́йэринг на́у."),
    ],
    "engineer_select": [
        ("Engineer here.", "Енджині́р гі́ер.", "Энджини́р хи́эр."),
        ("Tools ready.", "Тулз ре́ді.", "Тулз рэ́ди."),
    ],
    "engineer_move": [
        ("Right away.", "Райт еве́й.", "Райт эвэ́й."),
        ("Keep me covered.", "Кіп мі ка́верд.", "Кип ми ка́вэрд."),
    ],
    "engineer_attack": [("I will take that building.", "Ай віл тейк зет бі́лдінґ.", "Ай вил тэйк зэт би́лдинг.")],
    "harvester_select": [
        ("Harvester ready.", "Га́рвестер ре́ді.", "Ха́рвэстэр рэ́ди."),
        ("Ready to collect.", "Ре́ді ту коле́кт.", "Рэ́ди ту коле́кт."),
    ],
    "harvester_move": [
        ("Heading there.", "Ге́дінґ зе́ер.", "Хэ́динг зэ́эр."),
        ("Keep us safe.", "Кіп ас сейф.", "Кип ас сэйф."),
    ],
    "harvester_harvest": [
        ("Starting collection.", "Ста́ртінґ коле́кшен.", "Ста́ртинг коле́кшэн."),
        ("Back to the field.", "Бек ту зе філд.", "Бэк ту зэ филд."),
    ],
    "skylift_select": [("In the air.", "Ін зі е́йр.", "Ин зи э́йр.")],
    "skylift_move": [("Changing heading.", "Че́йнджінґ ге́дінґ.", "Чэ́йнджинг хэ́динг.")],
}

UKRAINIAN = "uk/uk_UA/ukrainian_tts/medium/uk_UA-ukrainian_tts-medium"
DMITRI = "ru/ru_RU/dmitri/medium/ru_RU-dmitri-medium"
DENIS = "ru/ru_RU/denis/medium/ru_RU-denis-medium"

# Piper model, speaker in it, playback speed-up (raises pitch), length of the speech
CAST = {
    "ukraine": {
        "announcer": (UKRAINIAN, "tetiana", 1.0, 1.05),
        "infantry": (UKRAINIAN, "mykyta", 1.04, 1.05),
        "vehicle": (UKRAINIAN, "mykyta", 0.92, 0.95),
        "engineer": (UKRAINIAN, "mykyta", 1.1, 1.12),
        "harvester": (UKRAINIAN, "mykyta", 0.97, 1.05),
        "skylift": (UKRAINIAN, "lada", 1.0, 1.05),
    },
    "russia": {
        "announcer": (DMITRI, None, 0.97, 1.05),
        "infantry": (DENIS, None, 1.03, 1.05),
        "vehicle": (DMITRI, None, 0.9, 0.95),
        "engineer": (DENIS, None, 1.1, 1.12),
        "harvester": (DENIS, None, 0.94, 1.0),
        "skylift": (DMITRI, None, 1.05, 1.05),
    },
}


def fetch():
    """Download the voice models once. Call before rendering in several processes."""
    CACHE.mkdir(parents=True, exist_ok=True)
    for model in (UKRAINIAN, DMITRI, DENIS):
        for suffix in (".onnx.json", ".onnx"):
            path = CACHE / (Path(model).name + suffix)
            if not path.exists():
                part = path.with_suffix(".part")
                urllib.request.urlretrieve(f"{MODELS}/{model}{suffix}", part)
                part.rename(path)


@functools.lru_cache(maxsize=None)
def load(model):
    return PiperVoice.load(CACHE / f"{Path(model).name}.onnx")


def speak(spelling, model, speaker, speed, length):
    voice = load(model)
    config = SynthesisConfig(speaker_id=voice.config.speaker_id_map.get(speaker), length_scale=length)
    chunks = list(voice.synthesize(spelling.lower(), config))
    return prepare(chunks[0].sample_rate, np.concatenate([chunk.audio_int16_array for chunk in chunks]), speed)


def plain(text):
    return re.sub("[^a-z ]", "", text.lower())


@functools.lru_cache(maxsize=None)
def recogniser():
    decoder = Decoder(lm=None, loglevel="FATAL")
    known = {plain(line[2]) for line in lines()}
    known = sorted(text for text in known if all(decoder.lookup_word(word) for word in text.split()))
    decoder.add_jsgf_string("lines", f"#JSGF V1.0; grammar lines; public <line> = {' | '.join(known)};")
    decoder.activate_search("lines")
    return decoder


def understood(x, text):
    """Whether a listener that knows every line would pick the right one."""
    y = resample_poly(level(trim(x)), 160, 441)
    silence = np.zeros(4000)
    decoder = recogniser()
    decoder.start_utt()
    decoder.process_raw((np.concatenate((silence, y, silence)) * 32767).astype("<i2").tobytes(), full_utt=True)
    decoder.end_utt()
    return decoder.hyp() is not None and decoder.hyp().hypstr == plain(text)


def record(spelling, faction, role, text):
    finish = finish_announcer if role == "announcer" else finish_radio
    first = None
    for _ in range(TAKES):
        take = finish(speak(spelling, *CAST[faction][role]), faction + role + spelling)
        if understood(take, text):
            return take
        first = take if first is None else first
    print(f"Not recognised in {TAKES} takes: {faction} {role}: {text}")
    return first


def lines():
    """Yield (faction, id without 'voice_', English text, spelling, role) for every recording."""
    for i, faction in enumerate(FACTIONS, start=1):
        for name, line in ANNOUNCER.items():
            yield faction, name, line[0], line[i], "announcer"
        for name, takes in CREWS.items():
            for line in takes:
                yield faction, name, line[0], line[i], name.split("_")[0]
