"""Reduce and verify matched 80-founder 2,000-year native Hunter Expedition runs vs PR #64 control."""
import argparse
import csv
import json
from pathlib import Path


def locate_run_dir(root: Path, arm: str, seed: int) -> Path:
    candidates = [
        root / f"{arm}-{seed}",
        root / arm,
    ]
    for folder in candidates:
        if (folder / f"seed-{seed}-full-result.json").is_file() and (folder / "manifest.json").is_file():
            return folder
    raise FileNotFoundError(f"Could not find manifest + seed-{seed}-full-result.json for arm={arm} under {root}")


def main() -> None:
    parser = argparse.ArgumentParser(description="Reduce matched 80-founder 2,000-year Hunter Expeditions runs.")
    parser.add_argument("root", type=Path, help="Directory containing control-{seed} and expeditions-{seed} folders.")
    parser.add_argument("output", type=Path, help="Output base path (writes <output>.csv and <output>.json).")
    parser.add_argument(
        "--pr64-reference",
        type=Path,
        default=None,
        help="Optional PR #64 reference JSON (e.g. Docs/Experiments/LivestockTraction80-20261130.json) for exact disabled parity check.",
    )
    args = parser.parse_args()

    pr64_by_seed = {}
    if args.pr64_reference is not None:
        ref = json.loads(args.pr64_reference.read_text())
        for entry in ref["runs"]:
            m = entry["manifest"]
            r = entry["result"]
            if m.get("livestock") == "1" and m.get("expeditions", "0") == "0":
                pr64_by_seed[int(r["seed"])] = r
        for seed in (11, 47, 1729):
            assert seed in pr64_by_seed, f"PR #64 reference missing livestock seed {seed}"

    rows = []
    runs = []
    by_seed_arm = {}
    disabled_matches_pr64 = args.pr64_reference is not None

    for seed in (11, 47, 1729):
        checkpoint = None
        for arm in ("control", "expeditions"):
            folder = locate_run_dir(args.root, arm, seed)
            manifest = json.loads((folder / "manifest.json").read_text())
            result = json.loads((folder / f"seed-{seed}-full-result.json").read_text())
            totals = result["totals"]
            endpoint = result["endpoint"]

            assert manifest["freshTribes"] == 80, f"seed {seed} {arm}: freshTribes != 80"
            assert (
                manifest.get("kilns") == "1"
                and manifest.get("weirs") == "1"
                and manifest.get("sharedFood") == "1"
                and manifest.get("pastures") == "1"
                and manifest.get("livestock") == "1"
            ), f"seed {seed} {arm}: expected full PR #64 stack enabled"
            expected_exp = "1" if arm == "expeditions" else "0"
            assert manifest.get("expeditions", "0") == expected_exp, f"seed {seed} {arm}: expeditions flag mismatch"
            assert result["saveContinuation"] is True, f"seed {seed} {arm}: saveContinuation failed"
            assert result["workerContinuation"] is True, f"seed {seed} {arm}: workerContinuation failed"
            assert result["censusPure"] is True, f"seed {seed} {arm}: censusPure failed"
            assert totals["rejectedOrders"] == 0, f"seed {seed} {arm}: rejectedOrders={totals['rejectedOrders']}"
            assert endpoint["years"] >= 2000, f"seed {seed} {arm}: years={endpoint['years']} < 2000"
            assert result["initialCamps"] == 80, f"seed {seed} {arm}: initialCamps != 80"

            if checkpoint is None:
                checkpoint = result["checkpointSha256"]
            else:
                assert checkpoint == result["checkpointSha256"], (
                    f"seed {seed}: checkpointSha256 mismatch between control and expeditions"
                )

            if arm == "control" and seed in pr64_by_seed:
                ref_res = pr64_by_seed[seed]
                assert endpoint["population"] == ref_res["endpoint"]["population"], (
                    f"seed {seed}: control population diverged from PR #64 reference"
                )
                assert result["foundersSurviving"] == ref_res["foundersSurviving"], (
                    f"seed {seed}: control foundersSurviving diverged from PR #64 reference"
                )
                for key, ref_val in ref_res["totals"].items():
                    cur_val = totals[key]
                    assert cur_val == ref_val, (
                        f"seed {seed}: control totals['{key}'] diverged from PR #64 ({cur_val} != {ref_val})"
                    )

            row = {
                "seed": seed,
                "arm": arm,
                "turns": result["turns"],
                "years": endpoint["years"],
                "population": endpoint["population"],
                "villages": endpoint["villages"],
                "founders": result["foundersSurviving"],
                "personYears": totals["personYears"],
                "starvationDeaths": totals["starvationDeaths"],
                "starvationPer100kPersonYears": 1e5 * totals["starvationDeaths"] / totals["personYears"],
                "fissions": totals["fissions"],
                "migrants": totals["migrants"],
                "scoutsDispatched": totals.get("scoutsDispatched", 0),
                "activeScoutsEnd": endpoint.get("activeScouts", 0),
                "prospectOrders": totals.get("prospectOrders", 0),
                "tilesSurveyed": totals.get("tilesSurveyed", 0),
                "materialDiscoveries": totals.get("materialDiscoveries", 0),
                "distantDiscoveries": totals.get("distantDiscoveries", 0),
                "expeditionPlans": totals.get("expeditionPlans", 0),
                "expeditionCompleted": totals.get("expeditionCompleted", 0),
                "expeditionContested": totals.get("expeditionContested", 0),
                "expeditionExhausted": totals.get("expeditionExhausted", 0),
                "expeditionCancelled": totals.get("expeditionCancelled", 0),
                "expeditionCrewYears": totals.get("expeditionCrewYears", 0),
                "expeditionDelivered": totals.get("expeditionDelivered", 0),
                "expeditionStoneDelivered": totals.get("expeditionStoneDelivered", 0),
                "expeditionClayDelivered": totals.get("expeditionClayDelivered", 0),
                "expeditionWoodDelivered": totals.get("expeditionWoodDelivered", 0),
                "expeditionTransitLoss": totals.get("expeditionTransitLoss", 0),
                "expeditionProvisionFood": totals.get("expeditionProvisionFood", 0),
                "expeditionRefundedFood": totals.get("expeditionRefundedFood", 0),
                "expeditionNetFoodPaid": totals.get("expeditionNetFoodPaid", 0),
                "materialKnowledgeEnd": endpoint.get("materialKnowledgeEntries", 0),
                "distantMaterialKnowledgeEnd": endpoint.get("distantMaterialKnowledgeEntries", 0),
                "surveyMemoryEnd": endpoint.get("surveyMemoryEntries", 0),
                "maxSurveyMemoryPerSocietyEnd": endpoint.get("maxSurveyMemoryPerSociety", 0),
                "prepareSeconds": result["prepareSeconds"],
                "resolveSeconds": result["resolveSeconds"],
                "totalSeconds": result["seconds"],
                "peakWorkingSetBytes": result["peakWorkingSetBytes"],
            }
            rows.append(row)
            by_seed_arm[(seed, arm)] = row
            endpoint.pop("camps", None)
            runs.append({"arm": arm, "manifest": manifest, "result": result})

    comparisons = []
    for seed in (11, 47, 1729):
        c = by_seed_arm[(seed, "control")]
        e = by_seed_arm[(seed, "expeditions")]
        pop_delta = e["population"] - c["population"]
        pop_pct = 100.0 * pop_delta / c["population"] if c["population"] else 0.0
        comparisons.append({
            "seed": seed,
            "populationDelta": pop_delta,
            "populationPct": pop_pct,
            "starvationRateDelta": e["starvationPer100kPersonYears"] - c["starvationPer100kPersonYears"],
            "prepareSecondsDelta": e["prepareSeconds"] - c["prepareSeconds"],
            "resolveSecondsDelta": e["resolveSeconds"] - c["resolveSeconds"],
            "peakWorkingSetDeltaBytes": e["peakWorkingSetBytes"] - c["peakWorkingSetBytes"],
        })

    args.output.parent.mkdir(parents=True, exist_ok=True)
    csv_path = args.output.with_suffix(".csv")
    json_path = args.output.with_suffix(".json")

    with csv_path.open("w", newline="") as handle:
        writer = csv.DictWriter(handle, fieldnames=list(rows[0].keys()))
        writer.writeheader()
        writer.writerows(rows)

    summary = {
        "rows": rows,
        "comparisons": comparisons,
        "disabledMatchesPublishedPr64": disabled_matches_pr64,
        "runs": runs,
    }
    json_path.write_text(json.dumps(summary, indent=2) + "\n")

    print(f"Wrote {csv_path} and {json_path} (disabledMatchesPublishedPr64={disabled_matches_pr64})")
    print("| Seed | Arm | Pop | Villages | Starv/100kPY | Scouts | Prospects | DistDisc | ExpDone | Delivered | PeakGiB | PrepS | ResS |")
    print("| ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |")
    for r in rows:
        print(
            f"| {r['seed']} | {r['arm']} | {r['population']} | {r['villages']} | "
            f"{r['starvationPer100kPersonYears']:.2f} | {r['scoutsDispatched']:.0f} | "
            f"{r['prospectOrders']:.0f} | {r['distantDiscoveries']:.0f} | "
            f"{r['expeditionCompleted']:.0f} | {r['expeditionDelivered']:.1f} | "
            f"{r['peakWorkingSetBytes'] / (1024**3):.2f} | {r['prepareSeconds']:.1f} | {r['resolveSeconds']:.1f} |"
        )


if __name__ == "__main__":
    main()
