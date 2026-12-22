"""English lines with a Ukrainian or Russian accent, for Defence of Ukraine.

A Ukrainian and a Russian synthetic voice each read the English words spelled the way
their own language would sound them out, so the accent comes from the voices' native
sounds and rhythm. An acute accent marks the stressed vowel.

Only the RHVoice voices licensed LGPL-2.1+ are used. Several others in the same packages
forbid commercial use or changes, so check a voice's licence before adding it.
"""

import subprocess
import tempfile
from pathlib import Path

from scipy.io import wavfile

from voices import finish_announcer, finish_radio, prepare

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
        ("Rolling.", "Ро́улінґ.", "Ро́улинг."),
        ("Changing course.", "Че́йнджінґ корс.", "Чэ́йнджинг корс."),
        ("Copy that.", "Ка́пі зет.", "Ка́пи зэт."),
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

# RHVoice voice, playback speed-up (raises pitch), speech rate in percent
CAST = {
    "ukraine": {
        "announcer": ("natalia", 1.0, 92),
        "infantry": ("anatol", 1.05, 98),
        "vehicle": ("anatol", 0.90, 100),
        "engineer": ("anatol", 1.12, 90),
        "harvester": ("anatol", 0.96, 95),
        "skylift": ("natalia", 1.05, 98),
    },
    "russia": {
        "announcer": ("irina", 1.0, 92),
        "infantry": ("aleksandr", 1.04, 98),
        "vehicle": ("aleksandr", 0.88, 100),
        "engineer": ("aleksandr", 1.12, 90),
        "harvester": ("aleksandr", 0.95, 95),
        "skylift": ("elena", 1.0, 98),
    },
}


def speak(text, voice, speed, rate):
    with tempfile.TemporaryDirectory() as folder:
        path = Path(folder) / "line.wav"
        subprocess.run(["RHVoice-test", "-p", voice, "-r", str(rate), "-o", str(path)],
                       input=text.encode(), check=True, capture_output=True)
        return prepare(*wavfile.read(path), speed)


def record(spelling, faction, role):
    x = speak(spelling, *CAST[faction][role])
    seed = faction + role + spelling
    return finish_announcer(x, seed) if role == "announcer" else finish_radio(x, seed)


def lines():
    """Yield (faction, id without 'voice_', English text, spelling, role) for every recording."""
    for i, faction in enumerate(FACTIONS, start=1):
        for name, line in ANNOUNCER.items():
            yield faction, name, line[0], line[i], "announcer"
        for name, takes in CREWS.items():
            for line in takes:
                yield faction, name, line[0], line[i], name.split("_")[0]
