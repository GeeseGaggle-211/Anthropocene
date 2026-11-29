# River-connected lake weirs: native 80-tribe playthroughs

Implementation: [PR #61](https://github.com/GeeseGaggle-211/Anthropocene/pull/61),
stacked on the kiln PR #60. Simulation source: `d58adec`.
The [mechanics and fixed-catch witness](WeirCapital.md) describe the construction,
repair and tending costs separately from existing fishery capital.

## Method

Matched Standard 1024×512 Continents worlds use seeds 11, 47 and 1729, each with
80 independent founding societies and normal AI → Prepare → Resolve for at least
2,000 years. Each pair loads identical initial save bytes. No technology,
workforce, resource or location grants are made. Both arms retain the revised
#54 subsistence rules, annual land food, full civics and Builder-made kilns.
Growth-aware mobility remains disabled. Only the optional `Weirs` block differs.

The final weir candidate includes the full replacement-tool cost in AI payback.
The seed-11 control predates that addition, which is unreachable with Weirs off;
all other final runs use the final frozen binary. The earlier exploratory weir-11
run is excluded. Binary and checkpoint hashes accompany the results.

Every run passes census/Prepare purity, invariants, zero rejected orders and
exact next-turn save/load continuation. Full regression: all 77 registered
headless suites, including 56 focused weir assertions, plus the contract and
whitespace checks. Unity compilation and interactive UI checks were unavailable.
Overlapping native timings are descriptive, not controlled speed measurements.

## Results

All **80 founding societies survive in every arm**. The weir and kiln-only
control arms have identical measured cumulative receipts and endpoint populations.
Their controls also reproduce the preceding kiln report's populations exactly.
All construction, weir-supported catch and weir discovery counters remain zero.

| Seed | Population, both arms | Starvation, both arms | River-connected lake tiles | Eligible resident-fishing receipts in saved history | Weirs built |
|---|---:|---:|---:|---:|---:|
| 11 | 377,193 | 5,164.40 | 22 | 0 | 0 |
| 47 | 555,052 | 4,328.18 | 5 | 0 | 0 |
| 1729 | 877,365 | 6,811.01 | 67 | 0 | 0 |

Starvation values are the demographic model's continuous cause-attribution totals.
The runs end at normal boundaries after 2,003.72 / 2,003.72 / 2,004.32 years and
172 / 172 / 174 resolved turns. The 1,809,610 combined endpoint population includes
residents and hunter groups; both components are retained in the summary.

The geographic audit finds 389 / 29 / 616 lake tiles, but only 22 / 5 / 67 meet
the approved river-mouth condition. At each endpoint, **no surviving camp lies
within three tiles of an eligible lake**. More decisively, the complete saved
history contains **zero positive resident-fishing receipts at eligible sites**.
Consequently there is no qualifying practice from which Fish Weirs could unlock.
This is an absence of used eligible habitat, not evidence that a knowledgeable
village rejected a profitable offer.

The [machine-readable summary](Experiments/WeirCapital80-20261129.json),
[comparison table](Experiments/WeirCapital80-20261129.csv) and
[complete endpoint population/weir census](Experiments/WeirCapital80-20261129-camps.csv)
retain the measurements and provenance. Read-only developer geographic/history
audits are included for [11](Experiments/WeirOpportunity-11-20261129.json),
[47](Experiments/WeirOpportunity-47-20261129.json) and
[1729](Experiments/WeirOpportunity-1729-20261129.json). They reveal global geography
for diagnosis only; these data are not player or AI inputs.

Native zero adoption does not establish that construction is uneconomic. The
controlled fixture demonstrates a productive site's payoff and rejection of a
marginal site, including actual paid AI construction through Prepare/Resolve.
These naturally generated worlds test a different limitation: access to the
narrow river-mouth lake habitat. They provide no organic construction, repair
or tending-labor comparison. No generated habitat or founding location was
changed to make adoption happen.

The [kiln starvation diagnosis](KilnStarvationDiagnosis.md) remains applicable.
The weir change does not repair the shared-food migration forecast, and these
runs must not be described as a test of a starvation fix.

## Reproduction

```sh
dotnet build -c Release Tools/CivicGovernanceSweep
# Freeze this build; run each seed/arm into its own fresh output directory.
dotnet Tools/CivicGovernanceSweep/bin/Release/net8.0/Anthropocene.CivicGovernanceSweep.dll \
  --subsistence-playthrough --fresh-tribes=80 --seeds=11 --arms=full \
  --revision=revised --years=2000 --kilns=1 --weirs=1 \
  --baseline=TestResults/KilnCapital/checkpoints \
  --output=TestResults/WeirCapital/final-weir-11 --progress-every=20
# Repeat with --weirs=0 and control-11; repeat both for seeds 47 and 1729.
python Tools/CivicGovernanceSweep/SummarizeWeirs.py TestResults/WeirCapital \
  Docs/Experiments/WeirCapital80-20261129
dotnet Tools/CivicGovernanceSweep/bin/Release/net8.0/Anthropocene.CivicGovernanceSweep.dll \
  --weir-opportunity-audit \
  --input=TestResults/WeirCapital/final-weir-11/seed-11-full-final.anthro \
  --output=Docs/Experiments/WeirOpportunity-11-20261129.json
# Repeat the read-only geographic/history audit for seeds 47 and 1729.
```
