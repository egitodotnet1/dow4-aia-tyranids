# Copyright 2026 Demeisen | SPDX-License-Identifier: LicenseRef-Demeisen-AIA-NoClaude-1.0
"""Costs from compiled v1 attributes. A data row describes the source, never a host unlock."""
from __future__ import annotations

from pathlib import Path

import rgd
from library import member, read, require

RESOURCES = ("requisition", "power", "faith", "souls", "population")
TABLES = ("producers", "entities", "squads", "weapons", "research", "addons", "abilities")
LABELS = RESOURCES + ("$REF", "cost", "cost_ext", "time_cost", "fire_cost", "time_seconds", "squad_loadout_ext",
                     "unit_min", "squad_reinforce_ext", "squad_leader_ext", "cost_time",
                     "leader_1", "leader_2", "leader_3", "leader_4", "leader_5")
NAMES = {rgd.field_id(key): key for key in LABELS}


def charge(row: dict, count: int = 1) -> dict:
    return {key: count * row.get(key, 0.0) for key in RESOURCES}


def purchase(record: dict, count: int = 1) -> dict:
    return dict(cost=charge(record["cost"], count), build_time=record["time_seconds"] * count)


def take(table: str, source: dict) -> dict:
    if table == "abilities":
        return dict(fire_cost=charge(source["fire_cost"])) if "fire_cost" in source else {}
    if table in ("entities", "producers"):
        return purchase(source["cost_ext"]["time_cost"])
    if table == "weapons":
        return purchase(source["cost"])
    if table in ("research", "addons"):
        return purchase(source["time_cost"])
    raise ValueError(table)


def refresh(data: dict, attrib: Path, check: bool = True) -> int:
    """Regenerate the price fields using a supplied attrib directory. Validate each input before reading it."""
    rows = {record["id"]: record for table in TABLES for record in data[table]}
    require(len(rows) == sum(len(data[table]) for table in TABLES), "Duplicate order ID")
    verified = 0
    for table in TABLES:
        for record in data[table]:
            src = member(attrib, record["source"], record["source_sha256"])
            raw = rgd.load(src.read_bytes(), NAMES)
            if table == "squads":
                entity, = record["entities"]
                parent = rows[entity]
                count = raw["squad_loadout_ext"]["unit_min"]
                require(count == record["unit_min"], "Initial size")
                cost = purchase(dict(cost=parent["cost"], time_seconds=parent["build_time"]), count)
                if record["reinforce"] is not None:
                    reinforce = raw["squad_reinforce_ext"]["cost"]
                    apply(record["reinforce"], purchase(reinforce), check)
                for entry in record["leaders"]:
                    leader = raw["squad_leader_ext"][entry["slot"]]["cost_time"]
                    apply(entry, purchase(leader), check)
            else:
                cost = take(table, raw)
            apply(record, cost, check)
            verified += 1
    return verified


def apply(record: dict, fresh: dict, check: bool):
    for key, value in fresh.items():
        if key in record and isinstance(record[key], dict):
            for name, n in record[key].items():
                require(value[name] == n, "Cost changed " + name)
        if check:
            require(record[key] == value, "Price mismatch " + key)
        elif key == "build_time" and key in record:
            require(record[key] == value, "Build time")
        record[key] = value


def validate(data: dict) -> dict:
    require(data["schema"] == 1 and data["faction"].lower() == "tyranids", "Faction data schema")
    rows = {row["id"]: row for table in TABLES for row in data[table]}
    require(len(rows) == sum(len(data[t]) for t in TABLES), "Duplicate order")
    for row in rows.values():
        if "cost" in row:
            require(tuple(row["cost"]) == RESOURCES and row["build_time"] >= 0, row["id"])
        if "fire_cost" in row:
            require(tuple(row["fire_cost"]) == RESOURCES, row["id"])
    for squad in data["squads"]:
        entity, = squad["entities"]
        parent = rows[entity]
        count = squad["unit_min"]
        require(charge(parent["cost"], count) == squad["cost"]
                and parent["build_time"] * count == squad["build_time"], "Initial purchase " + entity)
    for row in data["producers"]:
        require(all(target in rows for target in row["source_slots"].values()), "Missing squad " + row["id"])
    for row in data["entities"]:
        require(all(weapon in rows for weapon in row["weapons"]), "Missing weapon " + row["id"])
    for key, faith in (("gaunt_won", 60), ("xeno_upgrade_research_1", 25), ("xeno_upgrade_research_2", 45)):
        price = rows["research/tyranids_" + key + ".lua"]["cost"]
        require(price["faith"] == faith and (key != "gaunt_won" or price["requisition"] == 75), "Faith " + key)
    study = rows["research/tyranids_gaunt_devourer_research.lua"]
    weapon = rows["weapon/tyranids_devourer_gaunt.lua"]
    squad = rows["sbps/races/tyranids/tyranids_squad_termagant.lua"]
    gaunt = rows[squad["entities"][0]]
    require(not squad["can_upgrade"] and squad["max_upgrades"] == 0 and study["cost"]["power"] == 100
            and study["build_time"] == 45 and weapon["cost"]["requisition"] == 10 and weapon["build_time"] == 1
            and weapon["requirements"][0]["research_name"] == study["id"], "Devourer access")
    m = [x for x in study["modifiers"] if x["kind"].endswith("default_weapon_modifier_hardpoint1.lua")]
    require({x["target"] for x in m} == {"tyranids_termagant", "tyranids_gargoyle"}
            and all(x["value"] == 1 and x["usage"].endswith("addition.lua") for x in m), "Issued slot modifier")
    arms = {x["slot"]: x["id"] for x in gaunt["mounts"] if x["hardpoint"] == "hardpoint_01"}
    require(arms == {"weapon_01": "weapon/tyranids_fleshborer_gaunt.lua", "weapon_02": weapon["id"]}, "Issued weapon")
    for key, req, pop in (("trygon", 1000, 200), ("carnifex_uber", 1250, 300), ("carnifex_tervigon", 1100, 200)):
        price = rows["sbps/races/tyranids/tyranids_squad_" + key + ".lua"]["cost"]
        require((price["requisition"], price["population"]) == (req, pop), "Relic costs")
    return rows


def orders(root: Path) -> dict:
    data = read(member(root, "Source/Data/Mechanics.json"))
    validate(data)
    return data
