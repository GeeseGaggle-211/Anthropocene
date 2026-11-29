#!/usr/bin/env python3
"""Summarize completed native camp-growth playthroughs; refuses partial evidence."""
import argparse
import csv
import hashlib
import json
from pathlib import Path


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def distance(a, b, width=1024):
    dr, dq = b // width - a // width, b % width - a % width
    return min((abs(dq + k * width) + abs(dr) + abs(dq + k * width + dr)) // 2
               for k in (-1, 0, 1))


def snapshot(census):
    camps = census["camps"]
    villages = [c for c in camps if c["IsVillage"]]
    mobile = [c for c in camps if not c["IsVillage"]]
    population = sum(c["Population"] for c in camps)
    return {
        "years": census["years"], "population": census["population"],
        "villages": len(villages), "mobile": len(mobile),
        "mobileNearVillage": sum(any(distance(c["Tile"], v["Tile"]) < 3 for v in villages) for c in mobile),
        "mobileWithHerds": sum(c["animals"] > 0 for c in mobile),
        "foodCoverage": sum(c["FoodNeedsMetRatio"] * c["Population"] for c in camps) / max(1, population),
        "villageSpacingViolations": census["closeVillagePairs"],
    }


def load_run(directory, seed, arm, replay_dir, fresh=True):
    stem = directory / f"seed-{seed}-full"
    result_path = Path(str(stem) + "-result.json")
    result = json.loads(result_path.read_text())
    manifest = json.loads((directory / "manifest.json").read_text())
    censuses = [json.loads(line) for line in Path(str(stem) + "-census.jsonl").read_text().splitlines()]
    turns = [json.loads(line) for line in Path(str(stem) + "-turns.jsonl").read_text().splitlines()]
    assert result["censusPure"] and result["saveContinuation"]
    assert result["totals"]["rejectedOrders"] == 0
    assert len(turns) == result["turns"]
    assert all(c["closeVillagePairs"] == 0 for c in censuses)
    if fresh:
        assert result["freshTribes"] == result["initialCamps"] == 80
        assert censuses[0]["population"] == 1920 and len(censuses[0]["camps"]) == 80
    for key, total in result["totals"].items():
        measured = sum(t["stats"].get(key, 0) for t in turns)
        assert abs(measured - total) <= 1e-8 * max(1, abs(total)), (seed, arm, key)
    replay = json.loads((replay_dir / f"{arm}-{seed}.json").read_text())
    assert replay["inputSha256"] == result["finalSha256"]
    assert replay["nextFingerprint"] == result["liveNextFingerprint"], (seed, arm, "final-source replay differs")
    assert replay["preparePure"] and replay["invariants"] and replay["rejectedOrders"] == 0
    audit = replay["settlementAudit"]
    assert audit["movementChainVerified"] and audit["reconstructedFounders"] == 80
    mobile = [c for c in audit["camps"] if not c["IsVillage"]]
    row = {
        "seed": seed, "arm": arm, "turns": result["turns"], **snapshot(result["endpoint"]),
        "survivingStartingSocieties": result["foundersSurviving"],
        "fissions": result["totals"]["fissions"], "mobileMoves": result["totals"]["mobileMoves"],
        "growthMoveChoices": result["totals"]["growthMoveChoices"],
        "twoStepChoices": result["totals"]["growthTwoStepChoices"],
        "lifetimeImmediateReturns": audit["immediateReturns"],
        "neverMovedMobile": sum(c["Moves"] == 0 for c in mobile),
        "fieldQualifiedBlockedMobile": sum(c["intensity"] >= .25 - 1e-10 and c["withinVillageExclusion"] for c in mobile),
        "residentFish": result["totals"]["residentFish"], "dairyFood": result["totals"]["dairyFood"],
        "starvationDeaths": result["totals"]["starvationDeaths"], "personYears": result["totals"]["personYears"],
        "planningSecondsPerTurn": result["prepareSeconds"] / result["turns"],
        "resolutionSecondsPerTurn": result["resolveSeconds"] / result["turns"],
        "peakGiB": result["peakWorkingSetBytes"] / 1024**3,
        "checkpointSha256": result["checkpointSha256"], "finalSha256": result["finalSha256"],
        "simulationBinarySha256": manifest["binarySha256"],
        "finalSourceReplayBinarySha256": replay["simulationAssemblySha256"],
        "resultSha256": digest(result_path), "nextTurnReplayMatchesFinalSource": True,
    }
    trajectory = [{"seed": seed, "arm": arm, **snapshot(c)} for c in censuses]
    return row, trajectory, turns


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", type=Path, default=Path("TestResults/CampGrowthMobility"))
    parser.add_argument("--output", type=Path, default=Path("Docs/Experiments/CampGrowthMobility-20261129"))
    parser.add_argument("--plot", action="store_true")
    args = parser.parse_args()
    rows, trajectories = [], []
    old_names = {11: "seed-11-revised-early", 47: "seed-47-revised-parallel", 1729: "seed-1729-revised-parallel"}
    for seed in (11, 47, 1729):
        pair = []
        for arm, directory in (("control", args.root / "control"), ("candidate", args.root / "candidate" / f"seed-{seed}")):
            row, trajectory, turns = load_run(directory, seed, arm, args.root / "replays")
            if arm == "control":
                old = Path("TestResults/Subsistence80") / old_names[seed] / f"seed-{seed}-full-turns.jsonl"
                prior = [json.loads(line) for line in old.read_text().splitlines()]
                assert len(prior) == len(turns)
                for a, b in zip(prior, turns):
                    assert a["turn"] == b["turn"] and a["years"] == b["years"]
                    assert all(b["stats"][k] == value for k, value in a["stats"].items()), (seed, a["turn"], "prior-control mismatch")
                row["allPriorNativeEconomicTurnsReproduced"] = True
            rows.append(row); trajectories.extend(trajectory); pair.append(row)
        assert pair[0]["checkpointSha256"] == pair[1]["checkpointSha256"]
        assert pair[0]["turns"] == pair[1]["turns"] and pair[0]["years"] == pair[1]["years"]
    mature = []
    for arm in ("control", "candidate"):
        row, _, _ = load_run(args.root / f"mature-{arm}", 11, f"mature-{arm}", args.root / "replays", fresh=False)
        mature.append(row)
    assert mature[0]["checkpointSha256"] == mature[1]["checkpointSha256"]
    summary = {
        "method": "Three matched 80-founder, 1920-person Standard Continents native AI/Prepare/Resolve pairs for 2000 years, plus a matched 200-year continuation of the stalled seed-11 world. No grants or policy overrides.",
        "validation": "All endpoints pass save continuation, invariants, zero order rejections and final-source next-turn replay. Control economic statistics reproduce every turn of the prior native spacing-revised histories exactly.",
        "builds": "Control simulations used the initial build with GrowthAwareCampMobility disabled. Candidate simulations used the final frozen policy build. Both arms are independently replayed by final source; their next-turn fingerprints match their recorded live comparators. Hashes are retained rather than claiming identical executables.",
        "limits": "Three seeds; conservative resource/cost/uncertainty estimates, not calibrated demographic probabilities. Timings share a four-CPU environment and are not isolated performance comparisons. Immediate-return counts include all historical camp moves and are not automatically evidence of harmful oscillation.",
        "runs": rows, "matureContinuation": mature,
    }
    args.output.parent.mkdir(parents=True, exist_ok=True)
    Path(str(args.output) + "-summary.json").write_text(json.dumps(summary, indent=2) + "\n")
    for suffix, data in (("runs", rows), ("trajectories", trajectories), ("mature", mature)):
        with Path(str(args.output) + f"-{suffix}.csv").open("w", newline="") as stream:
            keys = list(dict.fromkeys(key for row in data for key in row))
            writer = csv.DictWriter(stream, keys); writer.writeheader(); writer.writerows(data)
    if args.plot:
        import os
        os.environ.setdefault("MPLCONFIGDIR", "/tmp/camp-growth-matplotlib")
        import matplotlib
        matplotlib.use("Agg")
        import matplotlib.pyplot as plt
        plt.rcParams["svg.hashsalt"] = "camp-growth-mobility"
        fig, axes = plt.subplots(2, 3, figsize=(12, 6.6), sharex=True)
        for column, seed in enumerate((11, 47, 1729)):
            for arm, color, label in (("control", "#757b87", "Spacing revision (control)"), ("candidate", "#12806a", "Camp growth planning")):
                points = [r for r in trajectories if r["seed"] == seed and r["arm"] == arm]
                years = [r["years"] for r in points]
                axes[0, column].plot(years, [r["population"] / 1000 for r in points], color=color, label=label, linewidth=2)
                axes[1, column].plot(years, [100 * r["mobileNearVillage"] / max(1, r["mobile"]) for r in points], color=color, linewidth=2)
            axes[0, column].set_title(f"Seed {seed}")
            axes[1, column].set_xlabel("Simulated years")
            axes[1, column].set_ylim(0, 100)
            for row in (0, 1):
                axes[row, column].grid(alpha=.2)
                axes[row, column].set_xlim(0, 2050)
        axes[0, 0].set_ylabel("People (thousands)")
        axes[1, 0].set_ylabel("Mobile camps within two tiles\nof a village (%)")
        fig.legend(*axes[0, 0].get_legend_handles_labels(), loc="upper center", ncol=2, bbox_to_anchor=(.5, .95), frameon=False)
        fig.suptitle("Native playthroughs: 80 tribes, 2,000 years", y=.99)
        fig.tight_layout(rect=(0, 0, 1, .89))
        path = Path(str(args.output) + "-trajectories.svg")
        fig.savefig(path, metadata={"Date": None})
        path.write_text("\n".join(line.rstrip() for line in path.read_text().splitlines()) + "\n")
        fig.savefig(args.root / "trajectories.png", dpi=140)
        plt.close(fig)
    print(json.dumps([{k: r[k] for k in ("seed", "arm", "population", "villages", "mobile", "mobileNearVillage", "mobileMoves", "twoStepChoices")} for r in rows + mature], indent=2))


if __name__ == "__main__":
    main()
