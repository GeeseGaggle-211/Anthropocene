# Kiln capital (#57)

Approved direction: Builders manufacture fixed kiln capital; Potters operate it.
Knowledge belongs to the Society, while a sparse tile-keyed kiln record owns
capacity, builder investment and its last physical update day. Moving leaves
the structure behind. No portable kiln stock or free technology bonus exists.

Turn boundaries remain authoritative. Capacity is measured in supported Pots
per year; exponential deterioration and its integrated service are analytical.
Builder additions/repairs commit after production and start service next turn.
Fractional completed capacity represents an aggregate installation, so partial
construction is conserved without a minimum-size threshold. Ordinary firing
continues alongside the kiln. Both routes produce the existing Pots inventory:
80 food capacity per Pot and 10% loss per 20 reference years remain unchanged.

Initial experimental calibration: twice the Potter output per labor interval,
0.1 Wood fuel per kiln-fired Pot, half a Builder-year and 0.25 Housing Materials
per added Pot/year capacity; repair uses the same real recipe. Capacity has an
80-year half-life. These are explicit aggregate game units, not archaeological
measurements. The planner compares labor saved over a 40-year horizon against
construction, replacement and fuel extraction, and sizes installations to useful
replacement demand rather than an unlimited stockpile. Full material/tool
bundles still compete with housing and other work in DemandControl.

Only useful Potter firing after Pottery knowledge advances Kiln Firing. Unlocks
commit at Close and apply next turn. Idle staffing, generalist production and
output beyond useful demand earn no kiln progress. Old saves without settings
remain feature-off; experimental opening profiles enable the system.

Preparation uses O(1) lookup per active settlement/recipe; commit and save use
O(K log K) canonical work for K installed sites. There is no population, animal,
map-area, elapsed-year or historical-record loop. Mature-game and RL validation
must include sparse-site scale probes, filtered owner observations and identical
player/AI production rules. No new RL reward is introduced.

Validation: useful/idle discovery, builder and fuel conservation, finite service,
ordinary fallback, same storage-demand cost comparison, deterioration subdivision,
site retention on departure, partial investment/progress persistence, deterministic
continuation and native 80-founder AI adoption. Results will be recorded after
execution; this document is the implementation contract, not a test claim.

## Initial validation

The focused suite passes 42 assertions, including useful Potter discovery,
zero/idle/excess work, partial progress, fixed-target output/storage equality,
clay/fuel/tool debits, capacity exhaustion, ordinary fallback, analytical service
subdivision, lazy deterioration, departure, saved sites, automatic Builder
staffing, executable construction grants, manual generalist fallback, scalar/reversed-worker agreement and exact next-turn save continuation.
All 76 registered headless suites pass on the implementation source; the seeded
benchmark retains 80/80 societies with zero illegal orders. Contract and whitespace
checks pass. Unity compilation and native mouse interaction are not verified.

The first calibration considered two Housing Materials per Pot/year capacity.
Each material itself costs four ordinary Builder-years at reference productivity;
that investment exceeded the 40-year Potter labor saving. The selected 0.25
Housing Materials plus 0.5 direct Builder-years gives an explicit repayable
installation while charging fuel and deterioration. This is provisional balance,
not a measured historical construction cost. Native AI behavior is measured
in paired Standard/Continents/80-founder runs, seeds 11/47/1729, 2,000 elapsed years,
with growth-aware mobility disabled and no grants.

The sparse service probe performs 100,000 queries per case with 80/1,000/10,000
installed sites, 80,000/1 million/10 million resident population fields and
0.25/20/2,000-year horizons. All nine cases return the same analytical result per
query with zero managed allocation; measured times were 7.1–20.6 ms while native
runs were active. This isolates the added lookup/integration cost; it is not a
whole-simulation mature-empire or RL-throughput benchmark.
