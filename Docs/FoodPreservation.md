# Food preservation

Food preservation follows the Sailing/Archipelagos investigation on PR59. Known
upwelling grounds often lost to adjacent fishing because the existing catch per
Fisher ceiling made extra stocks less valuable than shorter trips. This change
implements the requested preservation technology; it does not raise that labor
ceiling or alter aquatic stocks, discovery visibility, range or ground limits.

## State and turn contract

`SimulationConfig.Preservation` is a nullable `FoodPreservationSettings` object.
Absent settings keep the previous economy, including in older saves. The native
playthrough harness enables it with `--preservation`. Society knowledge and
partial progress reuse `NeolithicTechnologies` / `CraftExperience`, including
their existing save and daughter-society inheritance. No new food pool exists.

Discovery commits in Close after completed production, needs, storage and
demography, alongside the other second-tier acquisitions. It cannot improve
the fishing claims or storage cutoff already resolved in that turn. The next
Prepare reads the learned state and current pottery inventory. Fishing plans
retain their immutable opening distance factors throughout resolution.

Progress is receipt-based food handling in a surviving village that knows
Pottery. Food pressure and harvest surplus are alternative motives, rather than
requiring simultaneous hunger and abundance. For each completed demographic
receipt:

- `coverage = clamp(Pots / (residents × PotsPerResident), 0, 1)`.
- `pressure` is the larger fractional shortfall in meals or the desired reserve.
- `surplus` is new received food, including net trade, minus food consumed,
  manufacturing and separately paid growth food, divided by required food and
  clamped to [0, 1]. Opening inventory is not new harvest surplus; discarded
  food is not added again.
- `handling = clamp(FoodReceived / FoodRequired, 0, 1)`.
- Practice added is `years × PracticePerYear × coverage × handling ×
  max(pressure, surplus)`; zero required/received food grants nothing.

Practice reaches the shared `CraftMasteryThreshold` (400 by default). At full
coverage, handling and motive, the default rate is one point per year. This
uses actual food handling with existing pots, not idle pot ownership or a
requirement to continually manufacture unnecessary pots. Shortening a turn does
not itself multiply practice; changed realized outcomes may change it.

## Benefits and starting calibration

| Setting | Default | Meaning |
| --- | ---: | --- |
| `StorageMultiplier` | 2 | Food capacity per pot after learning |
| `DistancePenaltyReduction` | 0.5 | Fraction of each extra fishing step's loss avoided at full pottery coverage |
| `PotsPerResident` | 0.1 | One pot per ten residents gives full village coverage |
| `PracticePerYear` | 1 | Maximum practice per village-year at full coverage and motive |

Learned food capacity is 160 per pot at the existing base of 80. Natural storage
is unchanged. Pot demand, depreciation-aware food acceptance, reserve valuation,
actual storage, civic storage evidence and the inspector use the same capacity.
Food and goods still share pots: preservation changes food density, not the
volume of tools or clothing. Goods occupancy is deducted in physical pot space;
food reserve protection converts through the learned density.

The fishing benefit requires a village with learned preservation and scales
continuously with available pots. Per-extra-step retention is
`base + (1 − base) × DistancePenaltyReduction × coverage`: 0.875 without
Sailing and 0.95 with Sailing at full coverage, versus 0.75 and 0.90 before
preservation. Multiple steps still compound that retention. No pots means no
distance improvement; adjacent fishing remains unchanged. The learned storage
technique can travel with a mobile successor, but the fishing logistics benefit
requires village status.

Extra reserve capacity can reduce overflow waste and buffer subsequent food
shortfalls. There is no separate nutrition, fertility, mortality, transport or
trade bonus. These are starting coefficients, not a claim of historical calibration.

## Scaling, observation and validation

The Close pass builds one camp index and visits completed demographic receipts
in canonical order: O(camps + reports log reports), O(camps) transient memory.
Benefit queries are O(1). There is no map scan, time subdivision or population-
sized iteration; mature settlement count remains the cost driver. Existing
owner-only technology arrays expose learned status; no action or reward changes
and no RL branch/checkpoint changes. The village inspector shows progress,
effective food per pot and pottery coverage/retention.

Focused `--preservation-only` checks cover pressure/surplus routes, pottery and
village prerequisites, no idle-stock progress, exposure scaling, thresholds,
save/config persistence, Sailing composition, partial/absent pottery, unchanged
range, storage/demand/depreciation agreement, shared goods space, pure reads,
real Prepare/Resolve discovery and scalar/four-worker saved continuation.
Native matched Archipelagos playthrough measurements are recorded below when
complete. The comparison keeps Sailing enabled in both arms and changes only
preservation; no food, pottery, workforce or technologies are granted.
