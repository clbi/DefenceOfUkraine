"""What is rendered for Defence of Ukraine. The ids match game/data."""
import air
import armor
import buildings as b
import wheeled

# id -> (body, turret or None, pivot x in tiles, width of the build-menu picture in tiles)
VEHICLES = {
    "t64bv": (armor.t64bv_body, armor.t64bv_turret, 0, 1.75),
    "t72b3": (armor.t72b3_body, armor.t72b3_turret, 0, 1.75),
    "t90m": (armor.t90m_body, armor.t90m_turret, 0, 1.75),
    "leopard_2a6": (armor.leopard_2a6_body, armor.leopard_2a6_turret, 0, 1.95),
    "m2a2_bradley": (armor.m2a2_bradley_body, armor.m2a2_bradley_turret, 0, 1.55),
    "bmp2": (armor.bmp2_body, armor.bmp2_turret, 0, 1.6),
    "cv90": (armor.cv90_body, armor.cv90_turret, 0, 1.65),
    "gepard": (armor.gepard_body, armor.gepard_turret, 0, 1.75),
    "msta_s": (armor.msta_s_body, armor.msta_s_turret, -0.05, 2.0),
    "tos1a": (armor.tos1a_body, armor.tos1a_turret, 0, 1.65),
    "btr4": (wheeled.btr4_body, wheeled.btr4_turret, 0.02, 1.7),
    "kozak_2m": (wheeled.kozak_2m_body, wheeled.kozak_2m_turret, -0.05, 1.5),
    "tigr_m": (wheeled.tigr_m_body, wheeled.tigr_m_turret, -0.03, 1.5),
    "bohdana": (wheeled.bohdana_body, None, 0, 1.9),
    "archer": (wheeled.archer_body, None, 0, 1.9),
    "m142_himars": (wheeled.m142_himars_body, wheeled.m142_himars_turret, -0.26, 1.7),
    "bm21_grad": (wheeled.bm21_grad_body, wheeled.bm21_grad_turret, -0.32, 1.7),
    "command_vehicle": (wheeled.command_vehicle_body, None, 0, 2.2),
    "combine_harvester": (wheeled.combine_harvester_body, None, 0, 1.95),
    "mi8": (air.mi8_body, None, 0, 3.0),
    "il76": (air.il76_body, None, 0, 6.2),
    "bayraktar_tb2": (air.bayraktar_tb2_body, None, 0, 1.95),
    "fpv_drone": (air.fpv_drone_body, None, 0, 1.0),
    "lancet": (air.lancet_body, None, 0, 1.15),
}
AIRCRAFT = {"mi8", "il76", "bayraktar_tb2", "fpv_drone", "lancet"}
WIDE = {"mi8": 208, "il76": 536, "fpv_drone": 80, "lancet": 96, "kozak_2m": 128, "tigr_m": 128}  # Cells that are not 176 pixels
DENSITY = {"il76": 0.625}  # At full size its 32 directions would take a third of the texture that holds all art
# id -> (side, kind), see soldiers.py
INFANTRY = {
    "ua_rifleman": ("ukraine", "rifleman"),
    "ru_rifleman": ("russia", "rifleman"),
    "javelin_team": ("ukraine", "missile"),
    "nlaw_team": ("ukraine", "nlaw"),
    "kornet_team": ("russia", "missile"),
    "combat_engineer": ("ukraine", "engineer"),
}
# id -> (body, turret or None, footprint in tiles)
BUILDINGS = {
    "command_post": (b.command_post, None, (3, 3)),
    "generator_station": (b.generator_station, None, (2, 2)),
    "grain_elevator": (b.grain_elevator, None, (3, 2)),
    "grain_silo": (b.grain_silo, None, (2, 2)),
    "barracks": (b.barracks, None, (2, 2)),
    "motor_pool": (b.motor_pool, None, (2, 2)),
    "tank_plant": (b.tank_plant, None, (3, 2)),
    "radar_station": (b.radar_station, None, (2, 2)),
    "repair_workshop": (b.repair_workshop, None, (3, 3)),
    "mt12_rapira": (b.mt12_rapira_body, b.mt12_rapira_turret, (1, 1)),
    "skynex": (b.skynex_body, b.skynex_turret, (1, 1)),
    "pantsir_s1": (b.pantsir_s1_body, b.pantsir_s1_turret, (1, 1)),
    "design_bureau": (b.design_bureau, None, (2, 2)),
    "rail_terminal": (b.rail_terminal, None, (3, 3)),
    "general_staff": (b.general_staff, None, (3, 3)),
}
EMPLACEMENTS = {"mt12_rapira", "skynex", "pantsir_s1"}  # Dug into the ground, without a concrete pad
RADAR_TOWER = 0.36  # Tiles north of the middle of the radar station
MISSILES = {"ukraine": "flamingo", "russia": "iskander"}  # Strike of the General Staff, see air.py


def _looks(projectile, muzzle, impact, *weapons):
    return {w: {"projectile": projectile, "muzzle": muzzle, "impact": impact} for w in weapons}


# Weapons that look different from what they stand for in Sandbreaker
WEAPON_LOOKS = {
    **_looks("rocket", "smoke", "explosion_medium", "gmlrs", "thermobaric_rockets"),
    **_looks(None, None, "explosion_medium", "fpv_warhead", "lancet_warhead"),
    **_looks("flamingo", None, "explosion_large", "flamingo_warhead"),
    **_looks("iskander", None, "explosion_large", "iskander_warhead"),
}
