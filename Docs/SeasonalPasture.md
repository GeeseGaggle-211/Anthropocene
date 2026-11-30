# Seasonal herding and negotiated pasture (#55)

Implemented on the shared-food relocation fix (#62). Experimental opening
profiles enable the optional `Pastures` settings; old saves and the general
opening retain home-only behavior. Observation schema 30 carries owner controls,
bilateral agreements and receipts. See [validation](SeasonalPasturePlaythroughs.md).

## Boundary state and time

One optional saved pasture policy per camp selects home, a known reachable
pasture, or automatic selection. One sparse agreement per guest camp records
host, destination, opening/expiry days, cumulative forage allowance, food price
and realized use/payment. A refusal is an outcome, never a granted right.
No new animal stocks or population entities are created. Domestic herd groups
remain owned by their village and return home at each authoritative boundary.

The first implementation moves the village's managed herd groups together for a
recurring fraction of the year. Assigned Herders accompany them; Farmers and
craftspeople remain at home. The existing workforce ledger already excludes
Herders from those home jobs. Annual outward/return travel consumes Herder time,
reducing husbandry and milking service, and is reported separately. The away
fraction splits the same adult animals' forage/water and crew drinking needs
between home and destination. Village food needs include the crew once; food is
provisioned from that one connected budget. There are no per-year journeys.
Expiry inside a horizon analytically limits the away exposure and allowance;
remaining exposure returns to home pasture.

## Prepare, trade and physical settlement

The handshake uses committed policies and known local geography, consistent with
existing trade's committed-boundary contract. A newly submitted policy applies
from the next preparation boundary. The planner's private camp view includes the
accepted pasture plan and reserved food payment before staffing and needs lock.
Automatic offers compare known home/open/negotiated forage and animal-food value
with travel, lost management service and the requested payment. A host can
refuse; its response uses its own subsistence pressure and civic disposition.
Hidden host inventory or ecology is not an input to the visitor's decision.

Payment uses the trade path: reserve food once, expose the debit to preparation,
then release payment only in proportion to realized contracted forage. Unused
escrow returns to its original owner. Future periods are not prepaid. A failed
payment cannot activate the reserved right. Agreement records and cumulative
realized use persist; transient offers and escrow do not survive the turn.

Contracted visitors draw a bounded allowance from the host's home reservation.
Home consumers, contracted visitors and ordinary visitors still share the same
physical tiles and the existing carried home/common pools. Contract delivery is
recorded separately from common access, so common forage cannot trigger payment.
Observed-breach rules continue to compare actual removal with lawful allowance.
No extra stock or regeneration credit is created by the contract.

## Scaling, observations and validation

Work scales with active camps/herd groups, bounded local candidate paths and
existing territory claims. Index counterparties and agreements once per pass;
no full-map scan per camp or work proportional to population, individual animals
or elapsed years. Parallel preparation stays pure; settlement is canonical.
Owner-filtered policy/agreement/receipt fields must use the same validated
controls for players, native AI and RL. No reward or demographic-law changes.

Required checks: matched home/open/negotiated pasture, unchanged home Farmer and
craft assignments, charged travel and crew water, bounded husbandry, realized
forage and food payments, refusal/expiry/partial delivery, concurrent offers,
conserved territorial pools, observed excess, save/replay, elapsed-time
subdivision and active-state scaling. Follow with matched native 80-founder runs
using the preceding branch as control. The separate shared-human-food migration
forecast defect remains documented in KilnStarvationDiagnosis.md.

## Calibration and controls

Known traversable destinations are bounded to four hexes (and current vision).
Automatic choice evaluates at most four destinations, each as open and paid
access, using the existing managed-herd forecast. No foreign staffing or stores
enter the visitor valuation. A recurring round trip costs four days per hex in
each direction; default away allocation is half the year, including travel.
Agreements last 40 physical years and price home-reservation forage at 0.01 food
per unit before the host civic adjustment. These are engineering calibrations.

The village inspector offers Home, Elder chooses and a known destination, plus
away fraction, maximum price and paid-access consent. Submitted changes take
effect at the following preparation boundary. A missing herding crew, changed
village location or failed payment prevents activation. Receipts distinguish
actual total forage from the contracted part that earned payment. Counterparties
see terms and settlement, while only the owner sees staffing and crew water.

No annual trip loop is introduced. Work follows indexed camps, owned herds,
claims and bounded visible footprints, plus up to nine local herd forecasts per
eligible village. Agreements reserve rights, never future ecological stock.
