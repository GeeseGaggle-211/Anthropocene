"""Reduce paired native 80-founder kiln runs; reject incomplete/unmatched evidence."""
import argparse
import csv
import json
from pathlib import Path

p = argparse.ArgumentParser()
p.add_argument("root", type=Path)
p.add_argument("output", type=Path)
a = p.parse_args()
rows, runs, camps = [], [], []
for seed in (11, 47, 1729):
    checkpoint = None
    for directory, arm, enabled in (("control", "control", "0"), ("final-kiln", "kiln", "1")):
        folder = a.root / f"{directory}-{seed}"
        manifest = json.loads((folder / "manifest.json").read_text())
        d = json.loads((folder / f"seed-{seed}-full-result.json").read_text())
        assert manifest["kilns"] == enabled and manifest["freshTribes"] == 80
        assert not manifest["growthAwareMobility"] and not manifest["policyTechniques"]
        assert d["censusPure"] and d["saveContinuation"] and d["totals"]["rejectedOrders"] == 0
        if checkpoint is None:
            checkpoint = d["checkpointSha256"]
        assert checkpoint == d["checkpointSha256"], "paired initial bytes differ"
        e, t = d["endpoint"], d["totals"]
        pots = t["ordinaryPots"] + t["kilnPots"]
        row = dict(seed=seed, arm=arm, years=e["years"], turns=d["turns"],
                   population=e["population"], founders=d["foundersSurviving"], villages=e["villages"],
                   residentPopulation=sum(c["Population"] for c in e["camps"]),
                   hunterGroupPopulation=e["population"]-sum(c["Population"] for c in e["camps"]),
                   firstKilnYear=d["first"].get("KilnFiring"),
                   campsWithKnowledge=sum(c["kilnFiring"] for c in e["camps"]),
                   campsWithKilns=sum(c["kilnCapacity"] > 1e-9 for c in e["camps"]),
                   retainedCapacity=sum(c["kilnCapacity"] for c in e["camps"]),
                   pots=pots, kilnPots=t["kilnPots"], potteryWorkerYears=t["potteryWorkerYears"],
                   potsPerPotteryYear=pots/t["potteryWorkerYears"],
                   capacityBuilt=t["kilnCapacityBuilt"], directBuilderYears=t["kilnBuilderYears"],
                   housingMaterials=t["kilnHousingMaterials"], fuel=t["kilnFuel"], clay=t["potteryClay"],
                   starvationDeaths=t["starvationDeaths"], prepareSeconds=d["prepareSeconds"],
                   resolveSeconds=d["resolveSeconds"], peakWorkingSetBytes=d["peakWorkingSetBytes"])
        rows.append(row)
        camps.extend(dict(seed=seed, arm=arm, **c) for c in e.pop("camps"))
        runs.append(dict(arm=arm, manifest=manifest, result=d))
a.output.parent.mkdir(parents=True, exist_ok=True)
with a.output.with_suffix(".csv").open("w", newline="") as f:
    w = csv.DictWriter(f, fieldnames=rows[0].keys(), lineterminator="\n")
    w.writeheader()
    w.writerows(rows)
census = a.output.with_name(a.output.name + "-camps").with_suffix(".csv")
with census.open("w", newline="") as f:
    w = csv.DictWriter(f, fieldnames=camps[0].keys(), lineterminator="\n")
    w.writeheader()
    w.writerows(camps)
a.output.with_suffix(".json").write_text(json.dumps(dict(
    baseline="44eac4129c39964bdac4f7f88c619762bae57442",
    implementation="a6fd2db", censusFile=census.name, rows=rows, runs=runs), indent=2) + "\n")
print(json.dumps(rows, indent=2))
