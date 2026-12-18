"""Reconstruct observed campaign visits from a PoeScope manual telemetry run."""

import argparse
from collections import Counter
from datetime import datetime, timezone
import json
from pathlib import Path
import re


GENERATION = re.compile(
    r'^(?P<time>\d{4}/\d\d/\d\d \d\d:\d\d:\d\d).*?'
    r'\[DEBUG Client (?P<pid>\d+)\] Generating level \d+ '
    r'area "(?P<area>[^"]+)" with seed (?P<seed>\d+)'
)


def records(path):
    with path.open(encoding="utf-8-sig") as file:
        for line in file:
            if line.endswith("\n") and line.strip():
                yield json.loads(line)


def read_generations(path, target_pid, log_zone):
    with path.open(encoding="utf-8-sig", errors="replace") as file:
        for line in file:
            match = GENERATION.match(line)
            if match is None or int(match["pid"]) != target_pid:
                continue
            timestamp = datetime.strptime(match["time"], "%Y/%m/%d %H:%M:%S")
            yield (timestamp.replace(tzinfo=log_zone).astimezone(timezone.utc),
                   match["area"], int(match["seed"]))


def replay(run, client_log, log_zone):
    session = json.loads((run / "session.json").read_text(encoding="utf-8-sig"))
    timelines = list(run.glob("*/timeline.jsonl"))
    if len(timelines) != 1:
        raise ValueError(f"Expected one telemetry timeline, found {len(timelines)}")
    client_rows = list(read_generations(client_log, session["TargetPid"], log_zone))
    visits = {}
    counts = Counter()
    errors = Counter()
    trace = []
    for event in records(timelines[0]):
        kind = event["kind"]
        counts[kind] += 1
        if kind.endswith("-error"):
            errors[event["error"]] += 1
        if kind == "visit-start":
            visit = {
                "visit_id": event["visitId"], "scope": event["areaScope"],
                "area_id": event["areaId"], "name": event["areaName"],
                "entered_at": event["utc"], "first_sequence": event["sequence"],
                "tiles": {}, "points": {}, "zero_life_entities": {},
            }
            visits[event["visitId"]] = visit
            trace.append(visit)
        visit = visits.get(event.get("visitId"))
        if visit is None:
            continue
        if kind == "visit-stop":
            visit["ended_at"] = event["utc"]
        elif kind == "tiles":
            visit["tile_hash"] = event["tileHash"]
            for landmark in event.get("terrainLandmarks", []):
                key = (landmark["TilePath"], landmark["Label"])
                tile = visit["tiles"].setdefault(key, {
                    "label": landmark["Label"], "path": landmark["TilePath"], "cells": [],
                })
                cell = landmark["Tile"]
                tile["cells"].append([cell["Col"], cell["Row"]])
        elif kind == "observation":
            visit.setdefault("first_grid", [event["x"], event["y"]])
            visit["last_grid"] = [event["x"], event["y"]]
            for point in event.get("pointsOfInterest", []):
                entity_id = point["EntityId"]
                receipt = visit["points"].setdefault(entity_id, {
                    "metadata": point["Metadata"], "first_sequence": event["sequence"],
                })
                receipt["last_observed"] = point
            for obj in event.get("objects", []):
                if obj["kind"] == "Monster" and obj.get("life") == 0:
                    visit["zero_life_entities"].setdefault(obj["entityId"], {
                        "metadata": obj["metadata"], "sequence": event["sequence"],
                        "grid": [obj["x"], obj["y"]],
                    })
        elif kind in ("campaign-quests", "campaign-quest-items"):
            visit.setdefault("campaign_samples", []).append(event)

    scopes = {visit["scope"]: visit for visit in trace}
    tracker = Counter()
    sidecar = run / "quest-timeline.jsonl"
    if sidecar.exists():
        for event in records(sidecar):
            observed = event["tracker"]
            tracker[event["kind"]] += 1
            if observed["ok"] and (visit := scopes.get(observed.get("scope"))) is not None:
                visit.setdefault("quest_tracker_samples", []).append(event)

    for visit in trace:
        entered = datetime.fromisoformat(visit["entered_at"])
        candidates = [
            (abs((entered - time).total_seconds()), time, seed)
            for time, area, seed in client_rows
            if area == visit["area_id"] and -1 <= (entered - time).total_seconds() <= 15
        ]
        if len(candidates) == 1:
            delay, time, seed = candidates[0]
            visit["client_generation_candidate"] = {
                "seed": seed, "logged_at": time.isoformat(), "difference_seconds": round(delay, 3),
            }
        visit["tiles"] = list(visit["tiles"].values())
    return {
        "target_pid": session["TargetPid"],
        "counts": dict(counts), "errors": dict(errors), "tracker_counts": dict(tracker),
        "visits": trace,
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("run", type=Path)
    parser.add_argument("client_log", type=Path)
    parser.add_argument("--log-offset", required=True, help="UTC offset of the capture, e.g. +02:00")
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    log_zone = datetime.fromisoformat("2000-01-01T00:00:00" + args.log_offset).tzinfo
    if log_zone is None:
        parser.error("--log-offset must include a UTC offset")
    report = replay(args.run, args.client_log, log_zone)
    args.output.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
