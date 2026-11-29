"""Summarize saved-history mortality attribution without replaying or modifying worlds."""
import argparse
import collections
import json
from pathlib import Path

p = argparse.ArgumentParser()
p.add_argument("root", type=Path)
p.add_argument("output", type=Path)
a = p.parse_args()
runs, lineages, witnesses = [], [], []
for seed in (11, 47, 1729):
    for arm in ("control", "final-kiln"):
        path = a.root / f"{arm}-{seed}.jsonl"
        meta = json.loads(Path(str(path) + ".meta.json").read_text())
        parent = {f["DaughterCamp"]: f["ParentCamp"] for f in meta["fissions"]}
        def root(camp):
            seen = set()
            while camp in parent:
                assert camp not in seen
                seen.add(camp)
                camp = parent[camp]
            return camp
        by_camp = collections.defaultdict(lambda: collections.defaultdict(float))
        by_root = collections.defaultdict(float)
        total = collections.defaultdict(float)
        for line in path.open():
            r = json.loads(line)
            by_root[root(r["Camp"])] += r["StarvationDeaths"]
            for key in ("StarvationDeaths", "PersonYears", "kilnBuild", "kilnPots", "Immigrated", "Emigrated"):
                total[key] += r[key]
                by_camp[r["Camp"]][key] += r[key]
            if r["kilnBuild"] > 0:
                total["starvationDuringConstruction"] += r["StarvationDeaths"]
            if r["kilnPots"] > 0:
                total["starvationDuringFiring"] += r["StarvationDeaths"]
            if r["Nutrition"] < .5:
                by_camp[r["Camp"]]["yearsBelowHalfNutrition"] += r["Years"]
        assert abs(total["StarvationDeaths"]-meta["starvation"]) < 1e-7
        never_kiln = sum(v["StarvationDeaths"] for v in by_camp.values() if v["kilnBuild"] == 0 and v["kilnPots"] == 0)
        runs.append(dict(seed=seed, arm=arm, **total, starvationInNeverKilnCamps=never_kiln,
                         starvationPer100kPersonYears=100000*total["StarvationDeaths"]/total["PersonYears"]))
        lineages.extend(dict(seed=seed, arm=arm, founderCamp=k, starvation=v) for k, v in sorted(by_root.items()) if v > 1e-8)
        if seed == 47:
            witnesses.extend(dict(seed=seed, arm=arm, camp=k, **by_camp[k]) for k in (1830, 1919, 1908))
details = []
for arm in ("control", "final-kiln"):
    path = a.root / f"detail-{arm}-47-1830.jsonl"
    rows = [json.loads(line) for line in path.open()]
    details.append(dict(seed=47, arm=arm, camp=1830, finalTwoTurns=rows[-2:]))
a.output.parent.mkdir(parents=True, exist_ok=True)
a.output.write_text(json.dumps(dict(runs=runs, lineages=lineages, witnesses=witnesses, details=details), indent=2)+"\n")
print(json.dumps(runs, indent=2))
