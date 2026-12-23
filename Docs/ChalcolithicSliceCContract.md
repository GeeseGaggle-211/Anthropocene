# Anthropocene — Chalcolithic Slice C Technical Contract
**Coercive Tribute, Ad-Hoc Confederacies, Patron-Client Obligations & Dubious Vassals**

**Status:** Normative technical contract for Slice C implementation (branch `features/chalcolithic-copper-polities`, building on Slice A [`ChalcolithicSliceAContract.md`](ChalcolithicSliceAContract.md) and Slice B [`ChalcolithicSliceBContract.md`](ChalcolithicSliceBContract.md)).
**Conceptual parent:** [`ChalcolithicConceptualPlan.md`](ChalcolithicConceptualPlan.md) (§2, §4, §5, §6).
**Scope:** Opt-in `ChalcolithicSettings.PolitiesEnabled`, sparse bounded-degree directed political graph (`WorldState.Polities`), peer Greek-style `Confederacy` leagues (mutual deterrence, safe trade, crisis aid, dissolution, corporate endurance, and Delian-League hegemonic drift), voluntary `PatronClient` bargains with patron-failure defection, coerced `CoercedVassal` subjects with `dt`-invariant Stein distance-parity loyalty decay, same-turn coercive tribute handshake ("Pay or Be Raided" -> Submit / Resist / Exit with strict conservation), unified Human Player 0 / Native AI / RL standing postures and bilateral diplomatic orders, observation-safe fog-of-war intelligence, broad-spectrum heuristic AI polity behavior, and zero-refactor forward seam to Slice D (Steward bandwidth, Direct Directives & civic-gated Annexation).
**Language constraint:** `Tools/Headless/Anthropocene.Headless.csproj` targets `net8.0` with `<LangVersion>9</LangVersion>` and `<EnableDefaultCompileItems>false</EnableDefaultCompileItems>`. All simulation code under `Assets/_Anthropocene/Simulation/*.cs` and checks under `Tools/Headless/` MUST use valid C# 9 syntax (block-scoped namespaces, no collection expressions, no primary constructors).

---

## 1. Engineering Doctrine Compliance Header

| Doctrine Dimension | Slice C Commitment |
| --- | --- |
| **Authoritative State** | 1. `ChalcolithicSettings.PolitiesEnabled` (`[OptionalField] bool`, default `false`) plus all validated Slice C levers on `ChalcolithicSettings` (`CopperEconomy.cs`), with `[OnDeserializing]` defaults so Slice A/B saves load cleanly.<br>2. `WorldState.Polities` (`[OptionalField] PolityGraph`, default `null` when `!PolitiesEnabled`): sparse canonical container holding `NextPolityId`, `Confederacies` (ascending `Id`), `Pacts` (ascending `Id`, unique `SubordinateCamp`), `Truces` (ascending `(CampA, CampB)`), and 1-turn `Offers` (capped at `<= 4` per target camp). **NEVER on `CampInventory`** (so `Fission.Found`'s reflection split never clones political ties onto daughters).<br>3. On `Camp` (`Model.cs`): `[OptionalField]` `TributePosture` (`TributeResponsePosture`, default `Auto = 0`), `RequireMutualPolityConsent` (`bool`, default `false`), `NegotiateTributeCap` (`double`, default `0.15`).<br>4. On `SettlementContact` (`ContactKnowledge.cs`): reuses Slice B's `PolityId`, `PatronBand`, `PredatorBand`, `MilitaryBand`, `FortificationBand`, `SizeBand`, `RiverCorridor`, `SailingCorridor` and adds `[OptionalField]` `ObservedOverlordCamp` and `ObservedConfederacySizeBand`, refreshed strictly on real contact/trade/raid/diplomacy events.<br>5. On `TurnRecord` / `DemographicReport`: `[OptionalField]` `List<PolityReport> PolityReports` and `DemographicReport.TributeFood` (`double`, keeping the food ledger exact). |
| **Transient (Non-Authoritative) State** | `PreparedTurn.Polities` / `PlanningDraft.Polities` (`PolityPlan`), `PolitySettlement` (resolver escrow), `Camp.TributeExports` (`double[]`, mirrors `Camp.TradeExports`), `Camp.PolityObligation` (`PolityTurnObligation`), `Camp.CorveeBuilderYears` (`double`), `Camp.EmergencyExitFission` (`bool`), and `DraftIntent.PolityStamp` (`ulong`). Never saved or fingerprinted. |
| **Temporal Abstraction (`SmoothCalendar` Safety)** | **Strictly `O(1)` in turn duration `dt`.** Vassal `Loyalty`, `PatronCredibility`, Confederacy `SharedThreatMemory`, `Cohesion`, and `HegemonicDrift` all evolve via exact closed-form exponential relaxation (`CivicGovernance.Relax(..., dt)` — semigroup-exact across `1x20 yr`, `2x10 yr`, `4x5 yr` turns). Non-aggression, truce, and pact terms are stored in **physical days** (`EndDays = w.Days + years * cfg.DaysPerYear`, matching `PastureAgreement.EndDays`). Tribute quantities scale linearly with physical `horizonYears` and are capped by finite post-meal stocks/herds/cohorts. Zero per-year or sub-turn loops. |
| **Computational Scaling (Current, 3,000+ Camps, RL)** | Let $C$ = live camps ($C = 3{,}000+$ at mature-empire scale), $K_{\text{conf}} = 8$ = `MaxConfederacyMembers`, $D_{\text{pat}} = 12$ = `MaxTributariesPerOverlord`, $K_{\text{c}}$ = remembered non-moved contacts per camp within polity range (typically $2\text{--}12$).<br>- **Single-tier vertical hierarchy invariant:** Every camp has at most `1` overlord (`|Pacts| <= C`) and belongs to at most `1` Confederacy (`|Confederacies| <= C/2`), forming a strict depth-$\le 1$ forest with zero cycles and $O(1)$ ally/overlord lookup.<br>- `PolityEconomy.Plan`: $O(C + |P| + |L| \cdot K_{\text{conf}})$ — indexes active graph once, processes at most 1 bilateral diplomatic order per camp using $O(1)$ `TradeCorridorIndex` corridor queries and $O(K_{\text{conf}})$ ally defense sums.<br>- `PolityEconomy.Open`, `SettleAfterProduction`, `Close`: strictly $O(C + |P| + |L| \cdot K_{\text{conf}}^2)$ ($\le 64$ ops per league for pairwise kin average; $< 0.3\text{ ms}$ at 3,000 camps).<br>- `HeuristicTribePolicy` & `LegalActions.Build`: $O(K_{\text{c}})$ per camp, scanning ONLY `o.KnownSettlements` within range.<br>**ZERO $O(C^2)$ global scans. ZERO recursive graph searches. ZERO global diplomacy loops.** |
| **RL & Observation Safety** | **`AgentObservation.SchemaVersion` remains `32`** (additive fields on `ObservationDto`, `ObservedSettlementDto`, `ObservedContactDto`, mirroring Slice A/B so all 86 prior fixed suites stay untouched). Unified action/observation boundary shared identically by Human Player 0, Native AI, and RL. Overlords observe only a coarse qualitative `LoyaltyBand` (`0..4`) on subordinates (never private foreign stocks, exact troop counts, exact continuous loyalty thresholds, or unsubmitted orders). Mirrors Slice B's `RaidTargetCamps` pattern: pre-validated compact target arrays (`PolityConfederacyTargets`, `PolityPatronageTargets`, `PolityTributeTargets`) live on `SettlementObservation` even when `forValidation == true`, keeping `BuildForValidation.KnownSettlements` empty (`AgentContractChecks.cs:258`) in every mode! |
| **Rejected Architectures** | 1. **Medieval subinfeudation / multi-tier vassal chains** (`A -> B -> C` -> cycle risk, recursive defense scans, anachronistic for Chalcolithic).<br>2. **All-pairs global diplomacy or threat-matrix scans** ($O(C^2)$ blowup at 3,000+ camps).<br>3. **Storing pacts, confederacies, or tribute obligations on `CampInventory`** (corrupts fission proportional splits).<br>4. **Multi-turn stalled coercion** (waiting 20–40 years to reply to a raid threat breaks multi-year WEGO semantics; coercive tribute resolves as a same-turn handshake mirroring `Trade.Plan`).<br>5. **Destroying food/goods in transit during tribute transfer** (breaks exact world conservation; transport distance instead caps eligible range and transfer willingness, matching `Trade.SettleLegs`).<br>6. **Magic/unconserved corvée labor or starvation-inducing tribute** (essential meals remain sacred ahead of tribute; corvée deducts real subordinate worker-years before crediting discounted Overlord Builder-years).<br>7. **Hoarded abstract political mana** (deferred to physical Steward administrative bandwidth in Slice D).<br>8. **Encoding diplomatic parameters in `Order.Destination`** (`CampPlacement.Resolve` at `TurnPlanning.cs:84` and `ActionContract.cs:36` treat any `Destination >= 0` as camp movement!). |
| **Validation Strategy** | 1. Legacy (`Chalcolithic == null`), Slice A-only (`!WarfareEnabled`), and Slice B-only (`!PolitiesEnabled`) bit-exactness across all 86 prior fixed suites.<br>2. Dedicated deterministic fixed suite `Tools/Headless/ChalcolithicSliceCChecks.cs` (`--chalcolithic-c-only`, fixed suite #87 in `Program.cs` & `Anthropocene.Headless.csproj`) covering all 16 contract categories (§10.1): conservation ($\le 10^{-9}$), `SmoothCalendar` `dt`-invariance, distance-parity staple vs wealth ranges, Submit/Resist/Exit decision tree, blocked-exit distress fission, Confederacy deterrence/trade/aid/dissolution/endurance/Delian-League drift, Patron-Client defense & failure defection, Vassal loyalty decay & quiet non-compliance, unified Player 0/AI/RL orders & fog-of-war privacy, SaveCodec roundtrip, and parallel determinism.<br>3. Multi-seed `Continents` + `Archipelagos` native heuristic sweep on `ChalcolithicOpeningConfig.json` confirming coexistence of all 5 polity trajectories + 3,000-camp performance benchmark (`< 5%` incremental turn-time overhead over Slice B). |

---

## 2. Opt-In Gating & `ChalcolithicSettings` Schema

### 2.1 Gate Hierarchy & Deserialization Safety
- **File:** `Assets/_Anthropocene/Simulation/CopperEconomy.cs` (`ChalcolithicSettings`).
- Append `[System.Runtime.Serialization.OptionalField] public bool PolitiesEnabled = false;` alongside Slice A's `Enabled` and Slice B's `WarfareEnabled`.
- **CRITICAL `DataContractSerializer` catch (`Model.cs:50`):** Deserializers do NOT run C# field initializers when loading older saves that already contain a serialized `ChalcolithicSettings` object (e.g., Slice A or Slice B saves). Therefore `ChalcolithicSettings` MUST define:
  ```csharp
  [System.Runtime.Serialization.OnDeserializing]
  private void InitializeSliceDefaults(System.Runtime.Serialization.StreamingContext context)
  {
      var d = new ChalcolithicSettings();
      // Preserve Slice B defaults if absent, and set all Slice C defaults before XML overwrites present fields:
      PolitiesEnabled = false;
      MaxConfederacyMembers = d.MaxConfederacyMembers;
      MaxTributariesPerOverlord = d.MaxTributariesPerOverlord;
      // ... every Slice C numeric lever initialized from d ...
  }
  ```
- **Helper gates (in `Assets/_Anthropocene/Simulation/PolityEconomy.cs`):**
  ```csharp
  public static bool Enabled(SimulationConfig cfg)
      => cfg?.Chalcolithic != null
         && cfg.Chalcolithic.Enabled
         && cfg.Chalcolithic.WarfareEnabled
         && cfg.Chalcolithic.PolitiesEnabled;
  public static bool Enabled(WorldState w) => w != null && Enabled(w.Config);
  ```
- **Bit-exactness guarantee:** Whenever `!PolityEconomy.Enabled(config)`:
  - `WorldState.Polities` remains `null`.
  - `TurnPlanner.Prepare` sets `prepared.Polities = PolityPlan.Empty` and skips `PolityEconomy.Plan`.
  - `TurnResolver.Resolve` skips `PolityEconomy.Open`, `SettleAfterProduction`, and `Close`.
  - `OrderRules.Validate` rejects all Slice C `OrderKind`s; `LegalActions.Build` emits zero Slice C actions; `BuildForValidation` does not change legacy `KnownSettlements` handling.
  - `Trade.cs`, `DemandControl.cs`, `NeolithicProduction.cs`, `Fission.cs`, `Immigration.cs`, `Agents.cs`, `ContactKnowledge.cs`, and `SaveCodec.cs` execute their exact pre-Slice-C code paths bit-identically.

### 2.2 Slice C Tuning Levers on `ChalcolithicSettings`
All fields below carry `[System.Runtime.Serialization.OptionalField]`, initialized in `InitializeSliceDefaults`, and validated inside `ChalcolithicSettings.Validate(SimulationConfig cfg)`:

| Field | Default | Units / Semantics | `Validate()` Bounds |
| --- | --- | --- | --- |
| `PolitiesEnabled` | `false` | Master Slice C opt-in flag (`true` in `ChalcolithicOpeningConfig.json` once Slice C lands). | bool |
| **Graph & Range Bounds** | | | |
| `MaxConfederacyMembers` | `12` | Hard degree cap on settlements per peer `Confederacy`. | `2..16` |
| `MaxTributariesPerOverlord` | `12` | Structural degree cap on vertical subordinates per overlord (Slice D Steward bandwidth operates beneath this cap). | `1..32` |
| `MaxIncomingPolityOffers` | `4` | Per-camp cap on 1-turn stored incoming voluntary proposals. | `1..12` |
| `ConfederacyBaseRange` | `9` | Base overland hex reinforcement/founding range between adjacent Confederacy peers (boosted by `RiverTradeRangeBonus`/`SailingTradeRangeBonus`). | `2..16` |
| `ConfederacyMaxSpan` | `22` | Max hex span from a Confederacy's anchor member to prevent continent-wide daisy-chains. | `ConfederacyBaseRange..32` |
| `StapleTributeOverlandRange` | `3` | Max overland hex distance (~1 day's walk) for bulky `StapleFood` tribute. | `1..10` |
| `StapleTributeRiverBonus` | `5` | Extra hex range for `StapleFood` tribute along a shared river basin (`3 -> 8`). | `0..16` |
| `StapleTributeSailingBonus` | `6` | Extra hex range for `StapleFood` tribute across a shared Sailing sea component (`3 -> 9`). | `0..16` |
| `CorveeOverlandRange` | `2` | Max overland hex distance for `CorveeLabor` commute tribute. | `1..8` |
| `CorveeRiverBonus` | `3` | Extra hex range for `CorveeLabor` along a shared river basin (`2 -> 5`). | `0..10` |
| `WealthTributeOverlandRange` | `11` | Base overland hex range for portable `PortableWealth`, `Livestock`, `Captives` tribute & Patron-Client ties (also lifted by `RiverTradeRangeBonus`/`SailingTradeRangeBonus`). | `StapleTributeOverlandRange..20` |
| **Tribute Tiers & Physical Limits** | | | |
| `TributeTierModest` | `0.08` | Modest annual surplus burden share (also default Voluntary Patron-Client rate). | `(0, 0.25]` |
| `TributeTierStandard` | `0.15` | Standard coercive tribute annual burden share (also default `NegotiateTributeCap`). | `> Modest, <= 0.35` |
| `TributeTierHeavy` | `0.24` | Heavy coercive tribute annual burden share. | `> Standard, <= 0.45` |
| `MaxCorveeWorkforceShare` | `0.15` | Hard cap on fraction of subordinate's workforce diverted to `CorveeLabor`. | `(0, 0.30]` |
| `CorveeDistanceEfficiencyLoss` | `0.12` | Per-effective-hex commute overhead deducted from delivered `CorveeBuilderYears` (floored at `0.25`). | `[0, 0.40]` |
| `MaxCaptiveTributeResidentShare` | `0.05` | Max fraction of subordinate free residents transferable as `Captives` tribute per turn (always preserving `MinimumCamp`). | `[0, 0.15]` |
| `MinCoercionProjectionPower` | `4.0` | Minimum `WarfareSeam.ProjectOffense(A, B)` required to issue a backed `DemandTribute`. | `> 0`, finite |
| `VassalSubjugationBreachThreshold` | `0.55` | Minimum Slice B raid breach/victory ratio on a resisted `BackedRaid` to impose a `CoercedVassal` pact. | `[0.25, 1.0]` |
| `TributeTruceYears` | `20.0` | Physical years of post-repel / post-secession / post-submission non-aggression truce. | `> 0`, finite |
| **Confederacy Dynamics & Delian-League Drift** | | | |
| `ConfederacyReinforcementShare` | `0.45` | Share of an allied confederate's projected defense contributed to a threatened member. | `[0, 1.0]` |
| `ConfederacyMaxDefenseMultiplier` | `2.50` | Cap on total allied reinforcement as a multiple of total allied base projection (anti-overflow guard). | `[1.0, 5.0]` |
| `ConfederacyTradeMarginReduction` | `0.35` | Max bilateral trade margin reduction at `Cohesion = 1.0` between fellow confederates. | `[0, 0.80]` |
| `ConfederacyTradeRangeBonus` | `2` | Extra trade range between fellow confederates. | `0..8` |
| `ConfederacyCrisisAidMaxShare` | `0.10` | Max share of a surplus confederate's safe post-reserve food shared with a starving peer. | `[0, 0.30]` |
| `ConfederacyThreatDecayRate` | `0.035` | Annual relaxation rate $\lambda_{\text{threat}}$ of `SharedThreatMemory` (half-life ~20 yr). | `> 0`, finite |
| `ConfederacyCohesionRelaxRate` | `0.030` | Annual relaxation rate $\lambda_{\text{coh}}$ of league `Cohesion`. | `> 0`, finite |
| `ConfederacyDissolutionThreshold` | `0.22` | `Cohesion` floor below which an ad-hoc Confederacy peacefully dissolves. | `(0, 0.50]` |
| `HegemonicPowerShareThreshold` | `0.55` | Minimum composite power share $w^*$ of leading member to initiate Delian-League drift. | `[0.40, 0.90]` |
| `HegemonicDominanceRatio` | `2.0` | Minimum ratio $w^* / w_{(2)}$ over second-largest member to initiate Delian-League drift. | `[1.25, 5.0]` |
| `HegemonicDriftRatePerYear` | `0.045` | Base annual Delian-League drift rate when hegemonic thresholds hold. | `[0, 0.25]` |
| **Patron-Client & Vassal Loyalty Dynamics** | | | |
| `PatronDefenseShare` | `0.65` | Share of Patron's projected defense committed to a raided Client. | `[0, 1.0]` |
| `PatronTradeMarginReduction` | `0.40` | Bilateral trade margin reduction between active Patron and Client. | `[0, 0.80]` |
| `PatronTradeRangeBonus` | `2` | Extra trade range between Patron and Client. | `0..8` |
| `PatronFamineReliefMaxShare` | `0.12` | Max share of Patron's safe post-reserve food sent when `FamineReliefPromised` triggers. | `[0, 0.30]` |
| `PatronGiftIngotsPerYear` | `0.15` | Target annual `CopperIngots` wealth-finance patronage gift when `WealthPatronageActive` (capped at 20% of Patron surplus above floor). | `[0, 2.0]` |
| `PatronFailureCredibilityShock` | `0.35` | Immediate `PatronCredibility` drop when Patron fails to defend a raided Client or breaks famine relief. | `[0, 1.0]` |
| `PatronFailureLoyaltyShock` | `0.30` | Immediate `Loyalty` drop on a Client after Patron protection failure. | `[0, 1.0]` |
| `VassalLoyaltyRelaxRate` | `0.045` | Annual relaxation rate $\lambda_{\text{loy}}$ toward distance-parity equilibrium $L_{\text{eq}}$ (half-life ~15.4 yr). | `> 0`, finite |
| `VassalOverlordDefeatShock` | `0.25` | Immediate `Loyalty` drop across an overlord's subordinates when the overlord suffers a raid defeat. | `[0, 1.0]` |
| `VassalDubiousThreshold` | `0.50` | Loyalty below which a subordinate enters Dubious compliance scaling (`[0.40, 1.0]`). | `(0.25, 0.80]` |
| `VassalRebellionThreshold` | `0.25` | Loyalty below which a subordinate defects / stops complying / secedes when deterrence fades. | `(0, VassalDubiousThreshold)` |
| `PolityProposalCooldownTurns` | `2` | Minimum turns before re-proposing the same rejected voluntary pact to the same partner (anti-oscillation). | `0..10` |

---

## 3. Sparse Directed Political Graph & Persistence (`Polities.cs`, `Model.cs`, `SaveCodec.cs`)

### 3.1 Authoritative Graph Data Structures (`Assets/_Anthropocene/Simulation/Polities.cs`)

```csharp
namespace Anthropocene.Simulation
{
    public enum PactKind
    {
        PatronClient = 0,     // Voluntary negotiated mutual bargain
        HegemonicClient = 1,  // Converted from peer Confederacy via Delian-League drift
        CoercedVassal = 2     // Imposed via backed coercive threat or raid defeat
        // Reserved for Slice D: DirectAnnexed = 3
    }

    public enum TributeForm
    {
        StapleFood = 0,       // Short-range bulky food (<= StapleTributeRange)
        CorveeLabor = 1,      // Short-range conserved Builder worker-years (<= CorveeRange)
        PortableWealth = 2,   // Longer-range CopperIngots / Cloth / AnimalFabric / Pots / CopperTools
        Livestock = 3,        // Longer-range conserved domestic Herd transfer
        Captives = 4          // Longer-range conserved Captives / resident transfer
    }

    public enum TributeResponsePosture
    {
        Auto = 0,               // Physical utility comparison (Submit vs Resist vs Exit)
        Resist = 1,             // Always refuse & mobilize defenders
        NegotiateUpToShare = 2, // Submit iff burden <= NegotiateTributeCap & survival meals safe
        CallConfederacy = 3,    // Mobilize Confederacy/Patron defense; fall back to Auto if isolated
        Exit = 4                // Emergency camp relocation / distress fission away from aggressor
    }

    public enum CoercionOutcome
    {
        None = 0,
        Submitted = 1,
        Resisted = 2,
        TargetExited = 3,
        BlockedExitFission = 4,
        InvalidOrCancelled = 5
    }

    public enum PolityOfferKind
    {
        ConfederacyInvite = 0,
        PatronOffer = 1,
        ClientRequest = 2
    }

    [Serializable]
    public sealed class Confederacy
    {
        public int Id;
        public int FoundedTurn;
        public double FoundedDays;
        public int AnchorCamp;                    // Stable regional anchor camp (lowest/founding member, reassigned if anchor exits)
        public List<int> Members = new List<int>(); // Sorted ascending Camp.Id; 2 <= Count <= MaxConfederacyMembers
        public double Cohesion;                   // [0, 1]
        public double SharedThreatMemory;         // [0, 1]
        public int LeadingMemberCamp = -1;        // Camp with highest composite power share (-1 if balanced)
        public double HegemonicDrift;             // [0, 1]; >= 1.0 triggers Delian-League conversion
        public bool CrisisAidEnabled = true;
        public Confederacy Copy()
        {
            var c = (Confederacy)MemberwiseClone();
            c.Members = Members == null ? new List<int>() : new List<int>(Members);
            return c;
        }
    }

    [Serializable]
    public sealed class TributePact
    {
        public int Id;
        public int OverlordCamp;                  // Patron / Hegemon / Suzerain Camp.Id
        public int SubordinateCamp;               // Client / Vassal Camp.Id (UNIQUE across all active Pacts)
        public PactKind Kind;
        public TributeForm Form;
        public double AnnualBurdenShare;          // [0.02, 0.45]
        public double Loyalty;                    // [0, 1]
        public double PatronCredibility;          // [0, 1]
        public double FoundedDays;
        public double LastUpdatedDays;
        public double NonAggressionUntilDays;
        public int ConsecutiveDefaults;
        public bool DefensiveLevyOwed;
        public bool FamineReliefPromised;
        public bool WealthPatronageActive;
        // --- Inert Slice D Forward Seam Slots (0 / false in Slice C) ---
        [System.Runtime.Serialization.OptionalField] public int DirectiveKind;
        [System.Runtime.Serialization.OptionalField] public double BandwidthCost;
        [System.Runtime.Serialization.OptionalField] public bool DirectlyIntegrated;
        public TributePact Copy() => (TributePact)MemberwiseClone();
    }

    [Serializable]
    public sealed class DiplomaticTruce
    {
        public int CampA, CampB;                  // Canonical invariant: CampA < CampB
        public double EndDays;
        public string Reason;                     // "Submission", "RepelledRaid", "Secession", "ProposalCooldown"
        public DiplomaticTruce Copy() => (DiplomaticTruce)MemberwiseClone();
    }

    [Serializable]
    public sealed class PolityOffer
    {
        public int FromCamp, ToCamp;
        public PolityOfferKind Kind;
        public bool Flag;                         // CrisisAid (Confederacy) or WealthPatronage (PatronOffer)
        public int CreatedTurn;
        public double ExpiresDays;
        public PolityOffer Copy() => (PolityOffer)MemberwiseClone();
    }

    [Serializable]
    public sealed class PolityGraph
    {
        public int NextPolityId = 1;
        public List<Confederacy> Confederacies = new List<Confederacy>();
        public List<TributePact> Pacts = new List<TributePact>();
        public List<DiplomaticTruce> Truces = new List<DiplomaticTruce>();
        public List<PolityOffer> Offers = new List<PolityOffer>();
        // --- Inert Slice D Forward Seam Slot (null in Slice C) ---
        [System.Runtime.Serialization.OptionalField] public List<PolityCapitalState> CapitalStates;

        public PolityGraph CanonicalCopy() => new PolityGraph
        {
            NextPolityId = NextPolityId,
            Confederacies = Confederacies == null ? new List<Confederacy>()
                : Confederacies.Where(l => l != null).OrderBy(l => l.Id).Select(l => { var c = l.Copy(); c.Members.Sort(); return c; }).ToList(),
            Pacts = Pacts == null ? new List<TributePact>()
                : Pacts.Where(p => p != null).OrderBy(p => p.Id).ToList(),
            Truces = Truces == null ? new List<DiplomaticTruce>()
                : Truces.Where(t => t != null).OrderBy(t => t.CampA).ThenBy(t => t.CampB).ThenBy(t => t.Reason, StringComparer.Ordinal).Select(t => t.Copy()).ToList(),
            Offers = Offers == null ? new List<PolityOffer>()
                : Offers.Where(o => o != null).OrderBy(o => o.ToCamp).ThenBy(o => o.FromCamp).ThenBy(o => (int)o.Kind).Select(o => o.Copy()).ToList(),
            CapitalStates = CapitalStates == null ? null : CapitalStates.OrderBy(s => s.Camp).Select(s => s.Copy()).ToList()
        };
    }

    // Inert stub persisted only when Slice D activates.
    [Serializable]
    public sealed class PolityCapitalState
    {
        public int Camp;
        public double BandwidthCapacity, BandwidthLoad, OverextensionRatio;
        public PolityCapitalState Copy() => (PolityCapitalState)MemberwiseClone();
    }
}
```

### 3.2 Graph Structural Invariants (`PolityEconomy.Validate(WorldState w)`)
Checked at both `SaveCodec.MigrateGenerationalDefaults` and `TurnResolver.Invariants`:
1. If `w.Polities == null`: valid (required when `!PolityEconomy.Enabled(w)`).
2. `NextPolityId >= 1` and strictly greater than all existing `Confederacy.Id` and `TributePact.Id`.
3. **Confederacies:**
   - Unique positive `Id`, ascending order.
   - `2 <= Members.Count <= cfg.Chalcolithic.MaxConfederacyMembers`; members sorted ascending, distinct, every member exists in `w.Camps` with `Population > 0`.
   - Every camp appears in **at most ONE** Confederacy.
   - `Cohesion`, `SharedThreatMemory`, `HegemonicDrift` all finite in `[0, 1]`.
4. **TributePacts (Single-Tier Vertical Hierarchy Invariant):**
   - Unique positive `Id`, ascending order; `OverlordCamp != SubordinateCamp`; both camps exist in `w.Camps` with `Population > 0`.
   - Every `SubordinateCamp` is **unique** across `Pacts` (at most 1 overlord per settlement).
   - **No subinfeudation / zero cycles:** No `OverlordCamp` may also appear as a `SubordinateCamp` in `Pacts`.
   - **No overlord-subordinate Confederacy overlap:** A `SubordinateCamp` cannot belong to a `Confederacy` (and an Overlord and its Subordinate cannot share a Confederacy).
   - Each `OverlordCamp` holds `<= cfg.Chalcolithic.MaxTributariesPerOverlord` pacts.
   - `AnnualBurdenShare` finite in `(0, 0.50]`; `Loyalty`, `PatronCredibility` finite in `[0, 1]`; `ConsecutiveDefaults >= 0`; `FoundedDays <= w.Days + 1e-6`, `LastUpdatedDays <= w.Days + 1e-6`.
5. **Truces & Offers:**
   - Every `DiplomaticTruce` has `CampA < CampB` and finite `EndDays`.
   - Every `PolityOffer` has `FromCamp != ToCamp`, `<= MaxIncomingPolityOffers` per `ToCamp`.
6. **Camp Polity Fields:**
   - `Enum.IsDefined(typeof(TributeResponsePosture), c.TributePosture)` and `NegotiateTributeCap` finite in `[0.02, 0.45]`.

### 3.3 `WorldState`, `Camp`, `TurnRecord` & `SaveCodec` Integration
- **`Model.cs`:**
  - `WorldState` (`Model.cs:965`): add `[OptionalField] public PolityGraph Polities;`.
  - `Camp` (`Model.cs:617`): add:
    - `[OptionalField] public TributeResponsePosture TributePosture;`
    - `[OptionalField] public bool RequireMutualPolityConsent;`
    - `[OptionalField] public double NegotiateTributeCap = 0.15;` (initialized to `0.15` in `Camp.InitializeEconomicDefaults` at `Model.cs:530`!).
    - `[NonSerialized] internal double[] TributeExports;` (indexed by `(int)CraftGood`, mirrors `Camp.TradeExports`).
    - `[NonSerialized] internal double[] TributeOwed;` (mirrors `Camp.TradeOwed`).
    - `[NonSerialized] internal PolityTurnObligation PolityObligation;` (cleared at end of turn and reset/copied cleanly in `Camp.WithPrivateInventory()`).
    - `[NonSerialized] internal double CorveeBuilderYears;` (Overlord's received conserved corvée credit for current turn, reset to `0` in `WithPrivateInventory` and end of turn).
    - `[NonSerialized] internal bool EmergencyExitFission;` (transient flag for Close-phase `Fission.Resolve` when an Exit move was spacing-blocked).
  - `TurnRecord` (`Model.cs:824`): add `[OptionalField] public List<PolityReport> PolityReports;`.
  - `DemographicReport` (`GenerationEconomy.cs`): add `[OptionalField] public double TributeFood;`.
- **`SaveCodec.cs`:**
  - Envelope magic (`ANTHROPOCENE-11`/`12`) and versions (`Version = 7`, `GeneratorVersion = 16`) remain **unchanged**.
  - `CopyWithoutTiles` (`SaveCodec.cs:351`) & `Fingerprint` (`SaveCodec.cs:364`): add `Polities = w.Polities?.CanonicalCopy(),`.
  - `MigrateGenerationalDefaults` (`SaveCodec.cs:277`): call `PolityEconomy.Validate(world);` and default `camp.NegotiateTributeCap` if `<= 0` when absent in legacy saves.
  - `Fission.Found` (`Fission.cs:1119`): daughters start **politically independent** (`camp.TributePosture = TributeResponsePosture.Auto`, `RequireMutualPolityConsent = false`, `NegotiateTributeCap = 0.15`, zero inherited `TributePact` or `Confederacy` seat).

---

## 4. Analytical Institutional Mechanics (`PolityEconomy.cs`)

### 4.1 Corridor-Aware Polity Ranges ($O(1)$ via `TradeCorridorIndex`)
Given `corridors = TradeCorridorIndex.For(w)` (`CopperEconomy.cs:345`) and two camps `a`, `b` at hex distance $d = \text{Map.Distance}(a.\text{Tile}, b.\text{Tile})$:
- `sameRiver = corridors.SameRiverBasin(a.Tile, b.Tile)`
- `sameSea = (FishingEconomy.SailingEnabled(w, a) || FishingEconomy.SailingEnabled(w, b)) && corridors.SharesSeaComponent(a.Tile, b.Tile)`
- Effective ranges:
  - **Staple Food Tribute Range:**
    $$R_{\text{staple}}(a, b) = \text{StapleTributeOverlandRange} + \max\!\big(\text{sameRiver} ? \text{StapleTributeRiverBonus} : 0, \; \text{sameSea} ? \text{StapleTributeSailingBonus} : 0\big)$$
    *(Defaults: `3` overland, `8` along navigable rivers, `9` across Sailing coasts — enforcing steep overland grain decay while matching Mesopotamian/Nile riverine staple finance!)*
  - **Corvée Labor Range:**
    $$R_{\text{corvee}}(a, b) = \text{CorveeOverlandRange} + (\text{sameRiver} ? \text{CorveeRiverBonus} : 0)$$
    *(Defaults: `2` overland, `5` along a shared river.)*
  - **Portable Wealth / Livestock / Captives / Patron-Client Range:**
    $$R_{\text{wealth}}(a, b) = \text{WealthTributeOverlandRange} + \max\!\big(\text{sameRiver} ? \text{RiverTradeRangeBonus} : 0, \; \text{sameSea} ? \text{SailingTradeRangeBonus} : 0\big)$$
    *(Defaults: `8` overland, `12` along rivers, `14` along Sailing coasts.)*
  - **Confederacy Reinforcement Range:**
    $$R_{\text{conf}}(a, b) = \text{ConfederacyBaseRange} + \max\!\big(\text{sameRiver} ? \text{RiverTradeRangeBonus} : 0, \; \text{sameSea} ? \text{SailingTradeRangeBonus} : 0\big)$$
    *(Defaults: `6` overland, `10` along rivers, `12` along Sailing coasts.)*
- **Effective corridor transport discount factor** (used for corvée commute efficiency & crisis-aid willingness — NEVER destroys transferred goods!):
  $$\eta_{\text{corr}}(a, b) = \text{Clamp}\!\left(1.0 - \text{distCost}(a, b), \; 0.25, \; 1.0\right), \quad d_{\text{eff}} = d \cdot \min\!\big(1, \; \text{sameRiver} ? 0.50 : 1, \; \text{sameSea} ? 0.45 : 1\big)$$

### 4.2 Confederacy: Peer League Mechanics, Endurance, Dissolution & Delian-League Drift
1. **Mutual Defensive Deterrence & Reinforcement:**
   - When member $v \in L$ faces an external `DemandTribute` or Slice B raid from $a \notin L$, every other member $m \in L \setminus \{v\}$ with $d(m, v) \le R_{\text{conf}}(m, v)$, `m.Population > 0`, `m.FoodNeedsMetRatio >= 0.70`, and not itself under attack this turn contributes:
     $$D_{\text{ally}}(m \to v) = \text{ConfederacyReinforcementShare} \cdot L.\text{Cohesion} \cdot \text{PolityWarfareSeam.ProjectDefense}(w, m, v)$$
   - Summed in ascending `m.Id` order and passed via `AlliedDefenseBundle` into Slice B's battle resolver (if a battle occurs, participating allies pay proportional battle mobilization friction and small conserved combat casualties via Slice B's warfare resolver!).
2. **Safe Lower-Friction Trade (`Trade.cs` Seam):**
   - When `Trade.PlanOrdinary` pairs two members of the same `Confederacy` $L$:
     - Effective `allowedRange` adds `+ch.ConfederacyTradeRangeBonus` (`+2`),
     - In `Trade.Respond` (`Trade.cs:876`), `margin` multiplies by `(1.0 - ch.ConfederacyTradeMarginReduction * L.Cohesion)` (up to `-35%` margin at full cohesion).
3. **Optional Crisis / Famine Aid (`PolityEconomy.Open`):**
   - If `L.CrisisAidEnabled`, any member $v \in L$ with `v.Food < v.Population * cfg.Consumption * horizon.ReferenceIntervals * 1.15` or `v.DeficitTurns > 0` receives conserved food donations from peers $m \in L \setminus \{v\}$ within $R_{\text{conf}}(m, v)$ holding spare food above `ConsumptionRequired + ReserveTarget`:
     $$\text{donation}(m \to v) = \min\!\big(\text{shortfall}_v, \; \text{spareFood}_m \cdot \text{ConfederacyCrisisAidMaxShare} \cdot \eta_{\text{corr}}(m, v)\big)$$
   - Transferred 1-for-1 in $m$'s typed `(Plant, Animal, Aquatic)` proportions at `PolityEconomy.Open`, logged in `PolityReport`, and recorded in `DemographicReport.TributeFood` (`-amount` on $m$, `+amount` on $v$, exact sum `0`).
4. **Catalysis & Cultural Drivers (Voluntary Formation Acceptance):**
   - When camp $A$ proposes founding or joining a Confederacy with $B$ (and $B$ did not simultaneously submit a reciprocal order, and `!B.RequireMutualPolityConsent`), $B$ evaluates a deterministic observation-safe acceptance score:
     - Let $T_{\text{shared}} \in [0, 1]$ = `1.0` if $B$ knows a non-allied threatening neighbor (`PredatorBand >= 2` or `MilBand >= OwnMilBand + 1`) within $R_{\text{wealth}}$, else `0.0`.
     - Let $\kappa = \text{Kinship.Affinity}(A.\text{People}, B.\text{People}) \in [0, 1]$, and $\tau = \text{BilateralTradeSignal}(B, A) \in [0, 1]$ (from `B.CivicSocialMemory.Partners`).
     - Cultural affinity using `B.CivicStratification` ($P_B$) and Slice B's `PolityWarfareSeam.MartialEthos(B)` ($M_B$):
       $$\Phi_{\text{cult}}(B) = 0.20 \cdot \max(0, -P_B) + 0.18 \cdot \max(0, -M_B) + 0.22 \cdot \mathbb{1}[P_B < 0 \land M_B > 0] - 0.35 \cdot \max(0, P_B) \cdot \max(0, M_B)$$
       *(Egalitarian + Warlike Greek-hoplite clusters get $+0.22$ + egalitarian bonus; Pacifistic clusters get $+0.18$; Stratified + Warlike warlords get $-0.35$ peer-cooperation penalty unless facing acute external threat!)*
     - Asymmetry veto: if $B$'s perceived power is $> 2.5\times$ $A$'s and $P_B > 0.20$, $B$ declines peer equality (prefers Patronage instead!).
     - Accepts iff $0.45 \cdot T_{\text{shared}} + 0.30 \cdot \kappa + 0.25 \cdot \tau + \Phi_{\text{cult}}(B) \ge 0.42$.
5. **Three Analytical Close-Phase Trajectories (`PolityEconomy.Close`, $O(K_{\text{conf}}^2)$ per league, `O(1)` in `dt`):**
   - **Step A — Shared Threat Memory:**
     $T_{\text{now}} = 1.0$ if any member $m \in L$ was raided or received a `DemandTribute` this turn; else $0.5 \cdot (\text{fraction of members with a known external predator/stronger neighbor within } R_{\text{wealth}})$.
     $$L.\text{SharedThreatMemory} \leftarrow \text{CivicGovernance.Relax}(L.\text{SharedThreatMemory}, \; T_{\text{now}}, \; \lambda_{\text{threat}}, \; dt)$$
   - **Step B — Cohesion & Natural Dissolution vs Corporate Endurance:**
     Compute intra-league normalized trade $\bar{\tau}_{\text{intra}}$, mean pairwise kinship $\bar{\kappa}_{\text{kin}}$, mean $\bar{P}$, mean $\bar{M}$, and power-asymmetry penalty $A_L = \max(0, w^* - 0.50)$ where $w^*$ is the leading member's composite power share:
     $$I_L = \text{Clamp}\!\left(0.45 \bar{\tau}_{\text{intra}} + 0.25 \bar{\kappa}_{\text{kin}} + 0.20 \max(0, -\bar{P}) + 0.15 \max(0, -\bar{M}) + 0.15 \cdot \mathbb{1}[\bar{P} < 0 \land \bar{M} > 0], \; 0, \; 1\right)$$
     $$C_{\text{eq}} = \text{Clamp}\!\left(0.75 \cdot L.\text{SharedThreatMemory} + 0.65 \cdot I_L - 0.35 \cdot A_L, \; 0, \; 1\right)$$
     $$L.\text{Cohesion} \leftarrow \text{CivicGovernance.Relax}(L.\text{Cohesion}, \; C_{\text{eq}}, \; \lambda_{\text{coh}}, \; dt)$$
     - **(a) Natural Dissolution:** If `L.Cohesion < ch.ConfederacyDissolutionThreshold` (`0.22`) or `L.Members.Count < 2`: remove $L$ peacefully and emit `PolityReport(Kind = "ConfederacyDissolved")`.
     - **(b) Corporate Endurance:** If `L.Cohesion >= 0.22` and hegemonic drift stays `< 1.0`, $L$ persists as a peer corporate league.
   - **Step C — Delian-League Hegemonic Drift:**
     For each $m \in L$, compute composite power weight:
     $$w_m = 0.50 \cdot \frac{S_m}{\sum S} + 0.30 \cdot \frac{N_m}{\sum N} + 0.20 \cdot \frac{V_m}{\max(1, \sum V)}$$
     where $S_m = \text{PolityWarfareSeam.DefensePower}(w, m)$, $N_m = m.\text{Population}$, $V_m = m.\text{RecentTradeVolume} + m.\text{Inventory.CopperIngots} + 10 \cdot \text{CopperEconomy.SmelterCapacity}(w, m, w.\text{Days})$.
     Let $h^* = \arg\max_m w_m$ (tie-break lowest `Camp.Id`), $w^* = w_{h^*}$, $w_{(2)}$ = second-largest share.
     - If $w^* \ge \text{HegemonicPowerShareThreshold}$ (`0.55`) AND $w^* / \max(0.05, w_{(2)}) \ge \text{HegemonicDominanceRatio}$ (`2.0`):
       - Set `L.LeadingMemberCamp = h^*`.
       - Ambition factor $\alpha_h = \text{Clamp}(0.50 + 0.50 \cdot (P_{h^*} + 0.50 M_{h^*} + 0.40), 0.25, 1.50)$.
       - Instantaneous drift target rate: $r_{\text{drift}} = \text{HegemonicDriftRatePerYear} \cdot \frac{w^* - 0.55}{0.45} \cdot \alpha_h$.
       - Update analytically: $L.\text{HegemonicDrift} \leftarrow \text{Clamp}(L.\text{HegemonicDrift} + r_{\text{drift}} \cdot dt, 0, 1)$ *(exact linear integral of constant hazard over $dt$, invariant under turn splitting!)*.
     - Else:
       - `L.LeadingMemberCamp = -1` (when $w^* < 0.45$), and relax back toward symmetry: $L.\text{HegemonicDrift} \leftarrow \text{CivicGovernance.Relax}(L.\text{HegemonicDrift}, 0, 0.03, dt)$.
     - **Conversion Trigger (`L.HegemonicDrift >= 1.0`):**
       - Remove $L$ from `Polities.Confederacies`.
       - For each peer $m \in L \setminus \{h^*\}$ in ascending `m.Id` order (up to `MaxTributariesPerOverlord`):
         - If $d(h^*, m) \le R_{\text{wealth}}(h^*, m)$ AND $m$'s posture is NOT `Resist`/`Exit` (or $w^* > 0.70$ and $m$ is circumscribed with `LastCircumscription >= 0.45`):
           create `TributePact { Id = NextPolityId++, OverlordCamp = h^*, SubordinateCamp = m, Kind = PactKind.HegemonicClient, Form = BestDefaultForm(w, h^*, m), AnnualBurdenShare = Clamp(TributeTierModest * 1.25, 0.08, 0.14), Loyalty = 0.72, PatronCredibility = 0.75, DefensiveLevyOwed = true, FamineReliefPromised = true, WealthPatronageActive = HasCopperSurplus(h^*) }`.
         - Else: $m$ cleanly secedes from the collapsing league (creates a `DiplomaticTruce("LeagueBreakup")` for 1 turn and logs `PolityReport(Kind = "DelianSecession")`).
       - Log `PolityReport(Kind = "DelianLeagueConversion", Actor = h^*)`.

### 4.3 Voluntary Patron-Client Pacts & Patron Failure Shock
- **Bargain Terms:**
  - `Kind = PactKind.PatronClient`, `AnnualBurdenShare = TributeTierModest` (`0.08`), `Loyalty = 0.80`, `PatronCredibility = 0.75`, `DefensiveLevyOwed = true`, `FamineReliefPromised = true`, `WealthPatronageActive` set from proposal option.
  - **Patron supplies:**
    1. Third-party defense reinforcement $D_{\text{patron}} = \text{PatronDefenseShare} \cdot \text{PatronCredibility} \cdot \text{PolityWarfareSeam.ProjectDefense}(w, o, s)$ on any third-party raid or coercive demand against client $s$.
    2. Trade synergy in `Trade.cs`: `+PatronTradeRangeBonus` (`+2`) range and `(1 - PatronTradeMarginReduction)` (`0.60x`) margin.
    3. Conserved `FamineRelief` at `PolityEconomy.Open`: when `s.Food < ConsumptionRequired * 1.10 || s.FoodNeedsMetRatio < 0.85`, Patron waives `StapleFood` tribute this turn and transfers up to `PatronFamineReliefMaxShare * spareFood_o * eta_corr` (1-for-1 conserved typed food).
    4. Optional **Wealth-Finance Patronage** at `PolityEconomy.Open`: when `WealthPatronageActive` and Patron holds `CopperIngots` above its domestic floor (`TargetCopperTools * IngotsPerCopperTool`), Patron transfers up to `min(PatronGiftIngotsPerYear * years, 0.20 * surplusIngots)` conserved `CopperIngots` to Client (also open to Coerced Vassals when an overlord enables wealth patronage!).
  - **Client supplies:** modest `AnnualBurdenShare` tribute (`StapleFood` if within $R_{\text{staple}}$, `CorveeLabor` if within $R_{\text{corvee}}$, else `PortableWealth` / `Livestock`), plus defensive/offensive levy multiplier (`+0.15 * Loyalty` boost to Patron's regional military projection within $R_{\text{conf}}$, capped across subordinates at `+0.50` so levies feel real without quadratic scaling!).
- **Patron Failure Shock (`PolityEconomy.Close`):**
  - Triggered if:
    1. Client $s$ was **raided and suffered loss/breach** (`raid.BreachScore > 0.15`) by a third party while Patron $o$ failed to commit effective defense (`patronDefenseCommitted < 0.35 * raid.AttackerPower`), OR
    2. Client suffered acute famine (`s.FoodNeedsMetRatio < 0.80`) with `FamineReliefPromised == true` while Patron held unshared surplus (`spareFood_o > s.Population * Consumption * 0.25`) and sent zero aid.
  - Effect:
    - `pact.PatronCredibility = Math.Max(0, pact.PatronCredibility - ch.PatronFailureCredibilityShock)` (`-0.35`).
    - `pact.Loyalty = Math.Max(0, pact.Loyalty - ch.PatronFailureLoyaltyShock)` (`-0.30`).
    - Record negative Patron Reliability event on `ContactKnowledge` for observers within `VisionRadius` + both parties.
    - **Immediate Defection:** If `pact.Loyalty < ch.VassalRebellionThreshold` (`0.25`) OR `pact.PatronCredibility < 0.25`: dissolve `pact`, log `PolityReport(Kind = "ClientDefected", Actor = s, Target = o)`, and create a cooldown `DiplomaticTruce("PatronFailure")`!

### 4.4 Coerced Vassals, Distance-Parity Loyalty Decay & Dubious Compliance
- **Discrete Shocks (applied in `PolityEconomy.Close` before continuous relaxation):**
  - Overlord $o$ suffered a raid defeat (`raid.Target == o && raid.BreachScore >= 0.35`): `pact.Loyalty -= ch.VassalOverlordDefeatShock` (`-0.25`).
  - Subordinate $s$ suffered famine (`s.FoodNeedsMetRatio < 0.85`) while paying tribute: `pact.Loyalty -= 0.15 * (1.0 - s.FoodNeedsMetRatio)`.
  - Overlord successfully defended $s$ from a third-party raid: `pact.Loyalty += 0.18; pact.PatronCredibility = Math.Min(1, pact.PatronCredibility + 0.15)`.
  - Wealth-finance patronage (`CopperIngots` gift delivered `> 0`): `pact.Loyalty += 0.12`.
  - Clean voluntary payment on modest `PatronClient`/`HegemonicClient` (`delivered >= 0.95 && AnnualBurdenShare <= 0.12`): `pact.Loyalty += 0.04`.
  - Clamp `pact.Loyalty` to `[0, 1]`.
- **Distance-Parity Equilibrium Loyalty $L_{\text{eq}}$ (`PolityEconomy.Close`, `O(1)` in `dt`):**
  Let $P_{\text{proj}} = \text{PolityWarfareSeam.ProjectOffense}(w, o, s)$ (incorporating ruggedness-weighted overland decay vs river/Sailing corridor reach from Slice B + `TradeCorridorIndex`), and $D_{\text{sub}} = \text{PolityWarfareSeam.LocalDefense}(w, s)$.
  $$\rho_{\text{deter}} = \frac{P_{\text{proj}}}{P_{\text{proj}} + D_{\text{sub}} + 10^{-6}} \in [0, 1]$$
  $$R_{\text{ext}} = \text{Clamp}\!\left(\frac{\text{AnnualBurdenShare} - 0.08}{0.22}, \; 0, \; 1\right)$$
  $$B_{\text{pat}} = 0.35 \cdot \text{PatronCredibility} \cdot \mathbb{1}[\text{Kind} \ne \text{CoercedVassal}] + 0.25 \cdot \mathbb{1}[\text{WealthPatronageActive}] + 0.20 \cdot \tau_{\text{bilateral}} + 0.15 \cdot \text{KinAffinity}(o, s)$$
  $$L_{\text{eq}} = \text{Clamp}\!\left(0.15 + 0.70 \cdot \rho_{\text{deter}} + B_{\text{pat}} - 0.55 \cdot R_{\text{ext}} - \text{OverextensionPenalty}(w, o), \; 0, \; 1\right)$$
  $$L_{\text{next}} = \text{CivicGovernance.Relax}\!\left(L, \; L_{\text{eq}}, \; \text{VassalLoyaltyRelaxRate}, \; dt\right)$$
  *(In Slice C, `OverextensionPenalty(w, o)` returns `0.0`; Slice D supplies physical Steward overextension pressure directly into this term!)*
- **Dubious Vassal Compliance Scaling & Quiet Secession:**
  - At `PolityEconomy.Plan`, a subordinate's voluntary compliance multiplier on its auto-renewing `TributePact` is:
    $$\phi_{\text{comply}}(L) = \begin{cases} 1.0 & L \ge \text{VassalDubiousThreshold} \; (0.50) \\ 0.40 + 0.60 \cdot \frac{L - 0.25}{0.25} & 0.25 \le L < 0.50 \\ 0.0 & L < \text{VassalRebellionThreshold} \; (0.25) \end{cases}$$
  - At `PolityEconomy.Close`:
    - If `pact.Loyalty < VassalRebellionThreshold` (`0.25`) AND ($\rho_{\text{deter}} < 0.35$ OR `pact.ConsecutiveDefaults >= 2`): the dubious vassal **quietly breaks away / secedes** (pact removed, `PolityReport(Kind = "VassalSeceded")` logged, 1-turn `DiplomaticTruce("Secession")` prevents infinite same-turn loops while leaving the overlord free to mount a real punitive demand/raid once ready!).
    - If `d(o.Tile, s.Tile) > R_wealth(o, s)` (e.g., subordinate relocated out of range!): pact immediately terminates (`PolityReport(Kind = "PactOutOfRange")`).

---

## 5. Same-Turn Coercive Tribute Handshake ("Pay or Be Raided") & Pass Contract

### 5.1 Exact One-Way Pass Order (Extending `Docs/TurnResolutionPasses.md`)

| Pass | Hook | Exact Authoritative / Transient Semantics |
| --- | --- | --- |
| **1. Prepare — Validate** (`TurnPlanning.cs:260`) | `OrderRules.Validate` against `BuildForValidation` | Allow per camp: at most 1 **ordinary** order (`NoOp`/`Move`/`Dispatch`/`Economy`), at most 1 **policy** order per distinct `IsPolicyOrder` kind (adding `TributePosture`), and at most 1 **diplomatic** order (`IsDiplomaticOrder`: `ProposeConfederacy`, `ProposePatronage`, `DemandTribute`, `RenegotiateOrSecede`; mutually exclusive with Slice B's `LaunchRaid`). `acceptedActions` excludes `IsPolicyOrder`, `IsDiplomaticOrder`, and `OrderKind.Economy`. |
| **2. Prepare — Polity Handshake** (`TurnPlanning.cs`, **BEFORE `CampPlacement.Resolve`**) | `PolityEconomy.Plan(world, prepared.Orders, effectivePolicies, execution)` | Pure function of committed `world` + validated orders. Evaluates: (a) explicit `RenegotiateOrSecede` orders, (b) voluntary `ProposeConfederacy`/`ProposePatronage` handshakes (mutual or posture-evaluated; unaccepted offers queued in 1-turn `PolityOffer`), (c) incoming `DemandTribute` orders -> **Submit / Resist / Exit**, (d) auto-renewing `TributePact` turn schedules (scaled by $\phi_{\text{comply}}(L)$ and horizon `years`), (e) Confederacy/Patron crisis famine aid & wealth-finance copper gifts. Outputs immutable `PolityPlan` containing `ExitMoves`, `BackedRaids` (with allied defenders!), `TributeSchedules`, `TradeModifiers`, and `GraphMutations`. |
| **3. Prepare — Placement** (`TurnPlanning.cs:284`) | `CampPlacement.Resolve` + `PolityEconomy.ReconcileBlockedExits` | `PolityPlan.ExitMoves` enter `CampPlacement.Resolve` alongside normal `Move` orders (using exact existing spacing & collision rules!). If an exiting camp's move is **rolled back** (socially circumscribed!), `ReconcileBlockedExits` converts that demand into either `BlockedExitFission` + `Resist`/`Submit` fallback cleanly BEFORE `Trade.Plan` and `DemandControl`. |
| **4. Prepare — Trade & Warfare** (`TurnPlanning.cs:307`) | `Trade.Plan` + Slice B `WarfareEconomy.Plan` | `Trade.Plan` reads `PolityPlan.TradeModifiers` (Confederacy & Patron-Client range bonuses & margin discounts) and subtracts `PolityPlan.TributeExports` from giveable stocks so the same ingot/cloth is never promised to both Trade and Tribute! Slice B `WarfareEconomy.Plan` merges explicit `LaunchRaid` orders with `PolityPlan.BackedRaids` and attaches `PolityPlan` Confederacy/Patron defensive reinforcements. |
| **5. Prepare — Planning View & `DemandControl`** (`TurnPlanning.cs:313, 697`) | `PlanningCampAt` + `DemandController.Plan` + `ComputeNeeds` | `PlanningCampAt` overlays `PolityPlan` onto the private planning camp (`Camp.TributeExports`, `Camp.PolityObligation`, `Camp.CorveeBuilderYears`). `DemandControl` places active tribute obligations (`StapleFood` surplus margin, `TributeExports` goods, `CorveeLabor` worker-years) in **`ServiceClass.Continuity`** — strictly **below `Survival` meals** and `Protected` clothing, strictly **above `Recovery` and `Development`**! |
| **6. Resolve — Open** (`TurnResolver.cs:108-125`) | `PolityEconomy.Open(w, prepared.Polities, record)` | Applies `TributePosture` policy orders; commits `PolityPlan.GraphMutations` (new Confederacies, new/updated Pacts, secessions, truces, 1-turn offers); sets `Camp.TributeExports` / `CorveeBuilderYears` / `EmergencyExitFission`; settles conserved `FamineAid` & `WealthPatronage` gifts and escrows stock parts of `PortableWealth` tribute (before `Trade.Settle` & `Dispatch`, matching `Trade.Settle` opening timing!). |
| **7. Resolve — Movement & Resources** (`TurnResolver.cs:185-195`) | `Move`, `ResolveEcology` | Exiting camps move via authoritative `Move` (releasing abandoned fields, canals, kilns, smelters, fortifications, civic capital via existing `ReleaseAbandoned` hooks!). Resource claims run untouched one-way. |
| **8. Resolve — Production, Post-Production Tribute & Warfare** (`GenerationalEconomy.cs:561`) | `NeolithicProduction` -> `Trade.SettleAfterProduction` -> `PolityEconomy.SettleAfterProduction` -> `ResolveNeeds` -> Slice B `WarfareEconomy.Resolve` | 1. Overlords with `CorveeBuilderYears > 0` add that conserved Builder-year budget inside `NeolithicProduction` Builder capacity (strictly bounded by real materials/tools).<br>2. After `Trade.SettleAfterProduction`, `PolityEconomy.SettleAfterProduction` settles: (a) made-to-order `PortableWealth` tribute (refunding unused escrow on shortfall and recording partial default), and (b) **`StapleFood` tribute strictly from post-meal safe food** (`Math.Max(0, sub.Food - survivalMealFloor)`), transferring typed `(Plant, Animal, Aquatic)` food 1-for-1 and updating `DemographicReport.TributeFood`.<br>3. `ResolveNeeds` runs so receivers use arrived tribute before storage & demography.<br>4. Slice B `WarfareEconomy.Resolve` executes resisted `BackedRaids` with Confederacy/Patron defenders. |
| **9. Resolve — Close** (`TurnResolver.cs:236-252`) | `PolityEconomy.Close(w, politySettlement, record, horizon.Years)` (after `CivicGovernance.Close` & `WarfareEconomy.Close`, BEFORE `Immigration`/`Fission`) | 1. Commits conserved `Livestock` tribute transfers (splitting whole `Herd`s exactly per `LivestockEconomy.Close`, preserving `>= 2` breeding reserve unless herd tiny) and conserved `Captives` tribute transfers via `PolityWarfareSeam.TransferCaptives`.<br>2. Processes `record.Raids`: decisive `BackedRaid` victory -> creates `CoercedVassal` pact; Patron defense failure -> `PatronFailure` shock & defection; Overlord defeat -> `VassalOverlordDefeatShock`.<br>3. Runs `dt`-invariant `Loyalty` & `PatronCredibility` relaxation, dubious secession, and `Confederacy` threat/cohesion/dissolution/Delian-League drift.<br>4. Cleans up extinct/moved/out-of-range pacts & leagues, enforces single-tier hierarchy invariant (releasing subordinates if their overlord was subjugated/killed), prunes expired truces & offers, clears transient `Camp` polity fields.<br>5. Next: `Immigration.Resolve` & `Fission.Resolve` (reading `EmergencyExitFission` if a movement-blocked Exit camp needs distress-fission escape), then `Invariants` (`PolityEconomy.Validate`), then `ContactKnowledge.EndTurn` (refreshing dated polity intel bands). |

### 5.2 Exact Decision Equations for "Pay or Be Raided" (`Submit` vs `Resist` vs `Exit`)
Evaluated purely in `PolityEconomy.Plan` when Aggressor $A$ issues `DemandTribute(target: B, form, tier)`:
1. **Standing Posture Check (`B.TributePosture`):**
   - If $B$ already submitted a voluntary `Move` order this turn away from $A$ (`Map.Distance(moveTile, A.Tile) > Map.Distance(B.Tile, A.Tile)`): resolves as **Exit**.
   - `TributeResponsePosture.Resist`: selects **Resist**.
   - `TributeResponsePosture.Exit`: selects **Exit** if a legal escape tile exists (`FindEscapeTile(w, B, A) >= 0`), else **Resist**.
   - `TributeResponsePosture.CallConfederacy`: if $B$ has allied defenders in range (`D_allies > 0`), selects **Resist**; else falls through to `Auto`.
   - `TributeResponsePosture.NegotiateUpToShare`: if `demandedShare <= B.NegotiateTributeCap + 1e-9` AND `B` can pay without breaching essential meals, selects **Submit**; else falls through to `Auto` with Submit disfavored (`+0.30`).
2. **Physical Utility Comparison (`Auto`):**
   - **Observation-safe threat estimate $T_{\text{att}}$:** Derived from $B$'s dated contact intel band on $A$ (or current sight band if $A$ is visible) scaled by distance decay — NEVER peeking at $A$'s hidden exact weapon stocks; floored by the credible minimum force arriving at the border (`MinCoercionProjectionPower`).
   - **Total defense:** $D_{\text{tot}} = D_{\text{own}}(B) + D_{\text{allies}}(B)$ where $D_{\text{allies}}$ sums Confederacy members within $R_{\text{conf}}$ plus any active third-party Patron (weighted by `PatronCredibility`).
   - **Defeat risk:** $p_{\text{lose}} = \frac{T_{\text{att}}^2}{T_{\text{att}}^2 + D_{\text{tot}}^2 + 10^{-6}}$.
   - **Sunk Fixed-Capital Share (`SunkCapitalShare_B ∈ [0, 1]`):**
     $$K_{\text{sunk}}(B) = \text{Clamp}\!\left(0.35 \cdot h_{\text{fixed}} + 0.30 \cdot \bar{q}_{\text{fields}} + 0.15 \cdot \min(1, \frac{\text{canals}}{2}) + 0.10 \cdot \mathbb{1}[\text{kiln/smelter}] + 0.10 \cdot \text{fortNorm}, \; 0, \; 1\right)$$
     where $h_{\text{fixed}}$ is fixed housing share (`CivicGovernance.cs:1665`), $\bar{q}_{\text{fields}}$ is mean radius-1 operated field intensity, and $\text{fortNorm} \in [0, 1]$ is normalized Slice B fortification capital.
   - **Three costs (lowest wins; tie-break `Resist < Submit < Exit`):**
     $$C_{\text{resist}} = p_{\text{lose}} \cdot \big(0.35 + 0.40 \cdot K_{\text{sunk}}(B)\big) + (1 - p_{\text{lose}}) \cdot 0.12 \cdot \frac{T_{\text{att}}}{T_{\text{att}} + D_{\text{tot}} + 10^{-6}} - 0.10 \cdot M_B$$
     $$C_{\text{submit}} = 1.60 \cdot \text{AnnualBurdenShare} + 0.08 \cdot \max(0, M_B) + 0.06 \cdot \max(0, -P_B) + \big(\text{mealsThreatened} ? 0.50 : 0.0\big)$$
     $$C_{\text{exit}} = \begin{cases} +\infty & \text{if no legal escape tile} \\ 0.10 + 0.55 \cdot B.\text{LastCircumscription} + 0.50 \cdot K_{\text{sunk}}(B) + 0.15 \cdot \mathbb{1}[B.\text{IsVillage}] & \text{otherwise} \end{cases}$$
   - **Escape tile selection (`FindEscapeTile(w, B, A)`):** Scans `w.Map.Radius(B.Tile, cfg.CampMovement)` for `TraversableLand` tiles not spacing-blocked (`CampSpacingBlocked` against observed camps) with `Distance(tile, A.Tile) > Distance(B.Tile, A.Tile)`, maximizing `Distance(tile, A.Tile)` then freshwater/food habitat then lowest tile ID.

### 5.3 Strict Conservation & Famine Default Guarantees
1. **Food conservation (`StapleFood`, `FamineAid`, `PatronFamineRelief`):** Every unit debited from sender's `(PlantFood, AnimalFood, AquaticFood)` equals the exact unit credited to receiver's `(PlantFood, AnimalFood, AquaticFood)` ($\left|\sum \Delta\right| \le 10^{-9}$), with both camps' `DemographicReport.TributeFood` updated identically so the per-camp food accounting identity stays exact.
2. **Portable goods & copper mass conservation (`PortableWealth`, `WealthPatronage`):**
   - Tribute good waterfall on `PortableWealth`: draws in priority order `CopperIngots` -> `Cloth` -> `AnimalFabric` -> `CopperTools` -> `Pots` (converted at benchmark labor-equivalent value so 1 unit of tribute value matches `AnnualBurdenShare * benchmarkAnnualWorkYears * horizonYears`), matching `Trade.SettleLegs` escrow + after-production delivery + refund semantics.
   - Global copper ingot-equivalent mass identity from [`ChalcolithicSliceAContract.md`](ChalcolithicSliceAContract.md) §5.3 holds to $\le 10^{-9}$ across all tribute and patronage transfers!
3. **Livestock conservation (`Livestock`):** Transfers integer animals by splitting existing domestic `Herd`s in canonical `Herd.Id` order (`new Herd { Id = w.NextId++, DomesticCamp = overlord.Id, OwnerSociety = overlord.SocietyId, Tile = overlord.Tile, ... }`, proportional `GrowthRemainder`/`DeathRemainder`, preserving at least `2` animals in any herd of size $\ge 3$), verified by `sum(herd.Animals)` before == after!
4. **Population & Captives conservation (`Captives`):** Draws first from subordinate's `Captives`, then (if short and `AnnualBurdenShare >= TributeTierStandard`) up to `floor(sub.Population * MaxCaptiveTributeResidentShare)` free residents keeping `sub.Population >= cfg.MinimumCamp`, committed strictly through `PolityWarfareSeam.TransferCaptives(w, sub, overlord, count, record)` so `w.Camps.Sum(w.LinkedPopulation)` is invariant (`delta == 0`) in `TurnResolver.Invariants`!
5. **Corvée worker-year conservation (`CorveeLabor`):** Subordinate reserves `corveePersons = Math.Min((int)Math.Floor(sub.Population * Math.Min(MaxCorveeWorkforceShare, AnnualBurdenShare * 0.5)), spareWorkersAfterSurvival)` in `DemandControl` `ServiceClass.Continuity`; `sub`'s available domestic worker-years shrink by `corveePersons * years`, while Overlord receives `CorveeBuilderYears = corveePersons * years * Math.Max(0.25, 1.0 - CorveeDistanceEfficiencyLoss * d_eff)` (strictly $\le$ subordinate's sacrificed worker-years!).
6. **Famine Default:** If realized post-meal safe food (`Math.Max(0, sub.Food - survivalMealFloor)`) or realized post-production goods fall below demanded tribute, subordinate pays only the safely available fraction (`deliveredRatio < 1.0`) — **never starving residents** — increments `pact.ConsecutiveDefaults`, reduces `pact.Loyalty` if willful (not famine-waived), and informs the Overlord via `PolityReport` so the Overlord can decide next turn whether to tolerate famine delay, ease terms, or `Enforce`!

### 5.4 `PlanningDraft` Consistency (`TurnPlanning.cs:302-339`)
- `Draft(world, excludedPlayer)` computes `draft.Polities = PolityEconomy.Plan(world, aiOrders, effectivePolicies, execution)` and attaches a deterministic 64-bit `PolityStamp` per camp onto `DraftIntent` (hashing that camp's `PolityPlan` tribute exports, obligation, corvée credit, and trade modifier signature).
- In `Prepare`:
  - Compute `prepared.Polities = PolityEconomy.Plan(...)` from all submitted orders (including Player 0).
  - Reuse `draft.Trade` iff `PolityPlan.TradeModifiersEqual(draft.Polities, prepared.Polities)` AND `PolityPlan.TributeExportsEqual(draft.Polities, prepared.Polities)`; otherwise recompute `Trade.Plan`.
  - Reuse `draft.Intents[camp.Id]` iff all existing cache keys match **AND** `cached.PolityStamp == prepared.Polities.StampOf(camp.Id)`.
  - Guarantees bit-identical results with or without `PlanningDraft` (`PlanningDraftChecks`) while retaining ~95%+ draft reuse on large worlds!

---

## 6. Unified Player 0 / AI / RL Diplomatic Agency & Observation Contract

### 6.1 Order Enum & Action Validation (`Model.cs`, `ActionContract.cs`, `TurnPlanning.cs`)
**Append ONLY to `OrderKind` (`Model.cs:11`) strictly AFTER Slice B's enum values** (`MartialFocus`, `SecurityPosture`, `LaunchRaid`), preserving every existing integer ordinal in saved records:
```csharp
public enum OrderKind
{
    NoOp, Move, Dispatch, Hunt, Fish, Reintegrate, Economy,
    FissionPolicy, ImmigrationPolicy, CivicFocus, Prospect,
    MartialFocus, SecurityPosture, LaunchRaid, // Slice B
    TributePosture,      // Slice C Policy slot (IsPolicyOrder)
    ProposeConfederacy,  // Slice C Diplomatic slot (IsDiplomaticOrder)
    ProposePatronage,    // Slice C Diplomatic slot (IsDiplomaticOrder)
    DemandTribute,       // Slice C Diplomatic slot (IsDiplomaticOrder)
    RenegotiateOrSecede  // Slice C Diplomatic slot (IsDiplomaticOrder)
}
```
**CRITICAL `CampPlacement` & `ActionContract` Safety Invariant:**
- Every Slice C order **MUST have `Destination == -1`** (`TurnPlanning.cs:84` and `ActionContract.cs:36` interpret any `Destination >= 0` as camp tile movement!).
- Discrete option parameters live in `Order.Population` (validated in early-return branches BEFORE `ActionContract.cs:36`, never colliding with `OrderKind.Dispatch`), so `Order.ToString()`, `Order.Copy()`, and `EntityActionMask.Allows(order)` work out-of-the-box with zero new serialization fields on `Order`!

| OrderKind | Slot | `Target` | `Destination` | `Population` (Option Code) | `OrderRules.Validate` Conditions (strictly from `AgentObservation`) |
| --- | --- | --- | --- | --- | --- |
| `TributePosture` | Policy (`IsPolicyOrder`) | `0..4` (`TributeResponsePosture`) | `-1` | `0` (Auto-evaluate offers) or `1` (`RequireMutualPolityConsent`) | `o.PolitiesEnabled`, `settlement != null`, valid enum & `0..1`. |
| `ProposeConfederacy` | Diplomatic (`IsDiplomaticOrder`) | `campId` in `settlement.PolityConfederacyTargets` | `-1` | `0` (`CrisisAid=false`) or `1` (`CrisisAid=true`) | `o.PolitiesEnabled`, `settlement != null`, `settlement.OverlordCamp < 0`, `target` in `settlement.PolityConfederacyTargets`. |
| `ProposePatronage` | Diplomatic (`IsDiplomaticOrder`) | `campId` in `settlement.PolityPatronageTargets` | `-1` | `0` (Offer Patron), `1` (Offer Patron + Copper), `2` (Request Client) | `o.PolitiesEnabled`, `settlement != null`, `target` in `settlement.PolityPatronageTargets`; if `0`/`1`: `settlement.OverlordCamp < 0 && Subordinates.Length < o.MaxTributariesPerOverlord`; if `2`: `settlement.OverlordCamp < 0 && Subordinates.Length == 0 && settlement.ConfederacyId == 0`. |
| `DemandTribute` | Diplomatic (`IsDiplomaticOrder`) | `campId` in `settlement.PolityTributeTargets` | `-1` | `form * 3 + tier` (`0..14`; `form = 0..4`, `tier = 0..2`) | `o.PolitiesEnabled`, `settlement != null`, `settlement.CanProjectCoercion`, `settlement.OverlordCamp < 0`, `target` in `settlement.PolityTributeTargets` AND `(entry.AllowedFormMask & (1 << form)) != 0` (enforcing corridor-aware `StapleFood <= R_staple`, `CorveeLabor <= R_corvee`, wealth/livestock/captives `<= R_wealth`). |
| `RenegotiateOrSecede` | Diplomatic (`IsDiplomaticOrder`) | Active pact partner or Confederacy anchor `campId` | `-1` | `0` (Secede / Leave / Release), `1` (Renegotiate Lighter / Enable Patronage), `2` (Enforce / Escalate on Subordinate) | `o.PolitiesEnabled`, `settlement != null`, `target` matches `settlement.OverlordCamp`, a member of `settlement.Subordinates`, or `settlement.ConfederacyAnchorCamp` (`mode == 0` only for Confederacy leave; `mode == 2` only for own Subordinate). |

**Turn-Planning Slot Rule (`TurnPlanning.cs:270-289`):**
```csharp
internal static bool IsPolicyOrder(OrderKind kind)
    => kind == OrderKind.FissionPolicy || kind == OrderKind.ImmigrationPolicy
       || kind == OrderKind.CivicFocus
       || kind == OrderKind.MartialFocus || kind == OrderKind.SecurityPosture
       || kind == OrderKind.TributePosture;

internal static bool IsDiplomaticOrder(OrderKind kind)
    => kind == OrderKind.ProposeConfederacy || kind == OrderKind.ProposePatronage
       || kind == OrderKind.DemandTribute || kind == OrderKind.RenegotiateOrSecede;
```
- Per camp per turn: `ordinary.Length <= 1`, no duplicate `policies` kinds, and `diplomatic.Length <= 1` (plus mutually exclusive with Slice B's `OrderKind.LaunchRaid` so one camp cannot run two concurrent offensive campaigns!).
- `acceptedActions` at `TurnPlanning.cs:289` excludes `OrderKind.Economy`, `IsPolicyOrder`, and `IsDiplomaticOrder` (so `.ToDictionary(o => o.Entity)` never collides!).

**`BuildForValidation` Pattern (Mirroring Slice B's `RaidTargetCamps` & Preserving `AgentContractChecks.cs:258`):**
- `Agents.cs:366` keeps `KnownSettlements = Array.Empty<SettlementContactObservation>()` whenever `forValidation == true` (100% preserving `AgentContractChecks.cs:258` in EVERY mode!).
- Mirroring Slice B's `SettlementObservation.RaidTargetCamps` (`ChalcolithicSliceBContract.md` §5.2) and `ExpeditionSites`, populate three compact pre-validated target arrays on `SettlementObservation` whenever `PolityEconomy.Enabled(w)` **even when `forValidation == true`** (`O(|Contacts|)` bounded local scan over `c.People.Memory.Contacts` + `TradeCorridorIndex`):
  - `int[] PolityConfederacyTargets` (sorted ascending legal partner camp IDs within `ConfederacyRange`, non-moved, foreign, not already same Confederacy, room `< MaxConfederacyMembers`),
  - `int[] PolityPatronageTargets` (sorted ascending legal partner camp IDs within `WealthRange`, non-moved, foreign),
  - `PolityTributeTarget[] PolityTributeTargets` (`struct/class { int Camp; int AllowedFormMask; }`, sorted ascending legal coercion target camp IDs within `WealthRange`, not same Confederacy, no active truce, with bit `1 << (int)form` set iff distance lies within that form's corridor range!).
- `OrderRules.Validate` and `LegalActions.Build` read ONLY these arrays + `settlement`'s compact polity summary (`OverlordCamp`, `ConfederacyId`, `ConfederacyAnchorCamp`, `Subordinates`, `CanProjectCoercion`), guaranteeing bit-identical verdicts and action masks between `Build` and `BuildForValidation`!

### 6.2 Observation-Safe Fog of War & DTO Extensions (`SchemaVersion = 32`)
Preserving `AgentObservation.SchemaVersion = 32` (`Agents.cs:293`) with purely additive fields:
1. **`AgentObservation` & `ObservationDto` (`Agents.cs`, `ObservationContract.cs`):**
   - `public bool PolitiesEnabled;`
   - `public int StapleOverlandRange, CorveeOverlandRange, WealthOverlandRange, ConfederacyBaseRange, MaxConfederacyMembers, MaxTributariesPerOverlord;`
2. **`SettlementObservation` & `ObservedSettlementDto` (`PlanningIndex.cs`, `ObservationContract.cs`) — Owner-Only:**
   - `public TributeResponsePosture TributePosture;`
   - `public bool RequireMutualPolityConsent, CanProjectCoercion;`
   - `public double NegotiateTributeCap, LastCircumscription;`
   - `public int ConfederacyId, ConfederacyAnchorCamp, ConfederacyLeaderCamp;`
   - `public int[] ConfederacyMembers;`
   - `public double ConfederacyCohesion, ConfederacySharedThreat, ConfederacyHegemonicDrift;`
   - `public int OverlordCamp;` (`-1` if independent)
   - `public PactKind OverlordPactKind;`
   - `public TributeForm OverlordTributeForm;`
   - `public double OverlordBurdenShare, OverlordLoyalty, OverlordCredibility;` *(Subordinate knows its OWN exact loyalty!)*
   - `public ObservedSubordinateDto[] Subordinates;` *(Fields: `int Camp; PactKind Kind; TributeForm Form; double BurdenShare; int LoyaltyBand; int ConsecutiveDefaults; bool WealthPatronageActive;` — **Overlord sees ONLY coarse `LoyaltyBand` `0..4`** (`0 = Rebellious < 0.25`, `1 = Dubious [0.25, 0.50)`, `2 = Wavering [0.50, 0.70)`, `3 = Compliant [0.70, 0.85)`, `4 = Loyal >= 0.85`), NEVER exact foreign stocks, troop counts, or continuous loyalty thresholds!)*
   - `public int[] PolityConfederacyTargets, PolityPatronageTargets, ActiveTruceCamps;` *(populated even when `forValidation == true`)*
   - `public PolityTributeTarget[] PolityTributeTargets;` *(populated even when `forValidation == true`)*
   - `public PolityOffer[] IncomingPolityOffers;` *(filtered strictly to `o.ToCamp == c.Id`; empty when `forValidation == true`)*
   - `public PolityReport[] PolityReports;` *(last turn's reports where `r.ActorCamp == c.Id || r.TargetCamp == c.Id` ONLY; empty when `forValidation == true`)*
3. **`SettlementContact`, `SettlementContactObservation` & `ObservedContactDto` (`ContactKnowledge.cs`, `ObservationContract.cs`) — Dated Public Intelligence:**
   - **Reuses Slice B's existing fields directly (zero duplication!):** `PolityId` (`0` = independent, `> 0` = `Confederacy.Id` or `OverlordCamp` polity tag), `PatronBand` (`0..2`, backed by `Camp.PatronReputation` via `WarfareEconomy.RecordPatronAction`), `PredatorBand` (`0..3`), `MilitaryBand` (`0..4`), `FortificationBand` (`0..2`), `SizeBand` (`0..4`), `CopperArmingBand` (`0..2`), `WealthBand` (`0..4`), `RiverCorridor`, `SailingCorridor` (`ChalcolithicSliceBContract.md` §5.1–§5.2).
   - **Adds ONLY 2 Slice C `[OptionalField]`s on `SettlementContact` / `ObservedContactDto`:**
     - `[OptionalField] public int ObservedOverlordCamp;` (`-1` = independent/unknown; default `-1` in `[OnDeserializing]` or `0` = none -> use `0` = independent/unknown so absent XML deserializes cleanly as `0` = none without an extra `[OnDeserializing]` callback, since every valid `Camp.Id >= 1`!).
     - `[OptionalField] public int ObservedConfederacySizeBand;` (`0..3`: None / Small 2–3 / Medium 4–5 / Large 6+).
   - **Also appends `ContactSource.Diplomacy`** after Slice B's `Raid`, `Scout` (`Sighting, Trade, Kin, Migration, Raid, Scout, Diplomacy`).
   - Refreshed ONLY on real contact events (`Sighting`, `Trade`, `Kin`, `Migration`, `Raid`, `Scout`, `Diplomacy`) inside `ContactKnowledge.UpsertPolityIntel` — NEVER live-peeking at uncontacted camps!

---

## 7. Broad-Spectrum Heuristic AI Polity Behavior (`Agents.cs`)

Implemented inside `HeuristicTribePolicy.DecidePolityOrders(AgentObservation o, SettlementObservation s, Mandate m)` — **strictly observation-safe** (reads ONLY `AgentObservation`!), 100% deterministic (tie-broken via `Numbers.Hash(o.PolicySeed, 710, targetId, o.Turn)` — stream `710`, disjoint from Slice B's `RaidVarianceStream = 610`! — then ascending `targetId`, player-ID relabel invariant!), and active ONLY when `o.PolitiesEnabled && s.Population > 0 && (s.Agriculture || s.Husbandry || s.FishingEnabled)`.

### 7.1 Local Archetype Signals (Observed Only)
From `s` (own settlement) and `o.KnownSettlements` (dated contacts within `WealthRange`):
- Own state: `IsVillage`, `Circumscription = s.LastCircumscription`, `SunkCapital = FixedHousing + fields + civic/kiln/smelter/fort`, `P = s.CivicStratification`, `M = s.CivicMartialEthos` (Slice B), `OwnMilBand` (derived from own `Population`, `RetinuePopulation`, `CopperWeapons`, `FortificationTier`), `TradeActivity = s.OwnTrades.Length`.
- Neighbor threat scan ($O(K_c)$): find strongest external non-allied non-truced contact within `WealthRange`:
  - `ThreatLevel = max(0, (maxThreatMilBand - OwnMilBand) * 0.35 + maxPredatorBand * 0.20)`.
  - `UnderAcuteThreat = ThreatLevel >= 0.45 || s.RecentRaidExposure >= 0.35`.

### 7.2 Five Coexisting Historical Decision Pathways
1. **Standing `TributeResponsePosture` Update (`OrderKind.TributePosture`, emitted only when desired posture != `s.TributePosture`):**
   - **Uncircumscribed mobile / low-capital camp** (`!s.IsVillage || (Circumscription < 0.35 && SunkCapital < 0.30)`): set `Exit` when `UnderAcuteThreat`, else `Auto`.
   - **Confederated settlement** (`s.ConfederacyId > 0`): set `CallConfederacy`.
   - **Fortified or Martial circumscribed village** (`s.FortificationTier >= 1 || M >= 0.25 || OwnMilBand >= maxThreatMilBand`): set `Resist`.
   - **Isolated circumscribed weak village** (`Circumscription >= 0.55 && UnderAcuteThreat && s.ConfederacyId == 0 && s.OverlordCamp < 0 && OwnMilBand < maxThreatMilBand`): set `NegotiateUpToShare` (pragmatically pay modest tribute rather than get razed while building fortifications!).
   - Default: `Auto`.

2. **Subordinate Secession & Renegotiation (when `s.OverlordCamp >= 0`):**
   - **Opportunistic Secession:** If `s.OverlordLoyalty < 0.30` AND (`overlordContact == null || overlordContact.Moved || overlordContact.MilitaryBand <= OwnMilBand + 1 || s.OverlordCredibility < 0.35`): emit `RenegotiateOrSecede(s.OverlordCamp, mode: 0 /* Secede */)`.
   - **Renegotiate Heavy Burden:** Else if `s.OverlordBurdenShare >= 0.20 && s.OverlordLoyalty < 0.50`: emit `RenegotiateOrSecede(s.OverlordCamp, mode: 1 /* Lighter */)`.
   - Skip all other bilateral diplomatic orders while subordinate.

3. **Ad-Hoc Greek-Style Confederacy Formation, Joining & Merging (`s.OverlordCamp < 0`):**
   - Triggered when `s.ConfederacyId == 0` (seeking peer league) OR `s.ConfederacyId > 0 && s.ConfederacyMembers.Length < Math.Min(10, o.MaxConfederacyMembers)` (inviting peers or merging adjacent distinct leagues within `MaxConfederacyMembers = 12` and `ConfederacyMaxSpan = 22` from the larger/lower-ID anchor via `PolityMutationKind.ConfederacyMerge = 10` / `ConfederacyMerged` report, blending cohesion and threat weighted by member count).
   - Score each eligible non-predatory peer $k$ in `s.PolityConfederacyTargets` (`maxMilGap = 1`, relaxed to `2` when joining/merging an established league or responding to an invite; `k.PredatorBand <= 1`), catalyzed by threat, regional trade, kinship, or neighboring non-predatory league ties (`regionalLeagueTie`), with join/merge and river/Sailing corridor bonuses.
   - Also accept valid `IncomingPolityOffers` of kind `ConfederacyInvite` when score `>= 0.40`.
   - If best score `>= 0.48`: emit `ProposeConfederacy(best.Camp, crisisAid: 1)`.
   - *(2-member Delian dominance guard: in `PolityEconomy.Close`, a 2-member league initiates hegemonic drift only when `wStar >= max(HegemonicPowerShareThreshold, 0.72)` and `domRatio >= max(HegemonicDominanceRatio, 2.6)`. `ComputeConfederacySizeBand` maps `0:<2`, `1:2..3`, `2:4..6`, `3:7+`.)*

4. **Voluntary Patronage & Peaceful Trade-Hub Leadership (`s.OverlordCamp < 0`):**
   - **Seeking a Reliable Patron (weak isolated circumscribed village):** When `UnderAcuteThreat && s.ConfederacyId == 0 && s.Subordinates.Length == 0 && Circumscription >= 0.45`, find strongest non-predatory contact $p$ in `s.PolityPatronageTargets` with `p.MilitaryBand >= OwnMilBand + 1`, `p.PredatorBand <= 1`, `p.PatronBand >= 1`. Emit `ProposePatronage(p.Camp, mode: 2 /* RequestClient */)`.
   - **Offering Voluntary Patronage (Peaceful Low-`M` Trade Hub or Rising Regional Center):** When `OwnMilBand >= 2 && s.Subordinates.Length < Math.Min(8, o.MaxTributariesPerOverlord) && (!o.GovernanceEnabled || s.OverextensionRatio < 0.85) && (M < 0.30 || s.CopperIngots >= 4.0)`, find weaker vulnerable trade/kin partner $c$ in `s.PolityPatronageTargets` (`c.MilitaryBand < OwnMilBand`, `c.ObservedOverlordCamp == 0`) and emit `ProposePatronage(c.Camp, mode: s.CopperIngots >= 4.0 ? 1 : 0)`. Independent non-predatory patrons (`PredatorReputation < 0.30`, `ownMilBand >= clientMilBand + 2`) may also peel a weak town from a small weak league (`<= 3` members, cohesion `< 0.60` or threat `>= 0.35`, elevated client acceptance hurdle `0.55`; client acceptance includes power-protection & shared-corridor pull).
   - **Multi-layer neighbor discovery (`ContactKnowledge.EndTurn`):** Chalcolithic worlds add settled-village hinterland sighting (`explore` minus `vision`, `IsVillage == true`, `DirectVision = false`) and bounded partner contact relay (`<= 4` relays/partner from a frozen pre-relay snapshot across active diplomatic and same-turn trade partners, verifying `targetCamp.Tile == rk.Tile` and corridor/league reach). *(Note: `SizeBand` and `MilitaryBand` span logarithmic `1..7` with `SchemaVersion == 32` unchanged.)*

5. **Coercive Tribute Demands & Vassal Enforcement (Dominant Warlord / Stratified-Martial Hubs):**
   - **Vassal Maintenance First:** If any subordinate $v \in s.\text{Subordinates}$ has `v.LoyaltyBand <= 1` (Dubious/Rebellious) or `v.ConsecutiveDefaults > 0`:
     - If `s.CopperIngots >= 6.0 && !v.WealthPatronageActive && !StapleReachable(v)`: stabilize distant vassal via `RenegotiateOrSecede(v.Camp, mode: 1 /* Enable Wealth Patronage / ease */)`.
     - Else if `M > 0.05 && NearEnoughToEnforce(v)`: enforce via `RenegotiateOrSecede(v.Camp, mode: 2 /* Enforce */)`.
   - **New Coercive Demand (`DemandTribute`):**
     - **Suppressed for peaceful hubs:** Skip if `M < -0.15` (unless target has `PredatorBand >= 3` — defensive retaliation only!) or `!s.CanProjectCoercion` or `s.Nutrition < 0.85` or `s.Subordinates.Length >= o.MaxTributariesPerOverlord`.
     - Evaluate reachable targets $t$ in `s.PolityTributeTargets`:
       - Compute **perceived coalition defense** $D_{\text{est}}(t) = \text{BandPower}(t.\text{MilitaryBand}, t.\text{FortificationBand}) \cdot (1 + 0.40 \cdot t.\text{ObservedConfederacySizeBand}) + (t.\text{ObservedOverlordCamp} > 0 ? \text{PatronDeterrenceEst} : 0)$.
       - Require clear local advantage: `PerceivedOffense(s, t) >= D_est(t) * (1.35 - 0.20 * Math.Max(0, M))` *(prevents suicidal demands against fortified Greek-style Confederacies or protected Clients!)*.
       - Select **historically appropriate legal `TributeForm`** (filtered strictly by `t.AllowedFormMask`):
         1. `CorveeLabor` if bit allowed AND `s` is constructing major infrastructure (Civic/Sanitation/Fortification/Smelter/Canal).
         2. `StapleFood` if bit allowed (especially river/Sailing corridors!).
         3. `Captives` if `M >= 0.30 && P >= 0.25 && s.Population >= 120` and `t.SizeBand >= 2`.
         4. `Livestock` if `t` is observed pastoral/low-fortification.
         5. `PortableWealth` otherwise (highland copper/craft targets!).
       - Select burden tier: `Modest (0)` if `M < 0.20`, `Standard (1)` if `0.20 <= M < 0.55`, `Heavy (2)` if `M >= 0.55` and overwhelming advantage.
       - Emit `Order(OrderKind.DemandTribute, s.Id, target: t.Camp, destination: -1, population: (int)form * 3 + tier)`.

---

## 8. Integration Seams: Slice B (`WarfareEconomy`) & Slice D (`Annexation / Bandwidth`)

### 8.1 Exact 1-to-1 Binding to Slice B (`PolityWarfareSeam` in `Polities.cs`)
Every Slice C interaction with Slice B binds directly to the exact entry points specified in [`ChalcolithicSliceBContract.md`](ChalcolithicSliceBContract.md) §7 through one narrow internal adapter `PolityWarfareSeam` in `Assets/_Anthropocene/Simulation/Polities.cs`:

| `PolityWarfareSeam` Method | Exact Slice B Binding (`ChalcolithicSliceBContract.md` §3, §5, §7) |
| --- | --- |
| `double MartialEthos(Camp c)` | `WarfareEconomy.Enabled(w) ? c.CivicMartialEthos : 0.0` |
| `double CooperativeTrust(Camp c)` | `WarfareEconomy.CooperativeTrustFactor(c)` (Pacifistic/Egalitarian league trust modifier) |
| `double EffectiveDistance(WorldState w, Camp a, Camp b, out bool reachable, out bool river, out bool sea)` | `WarfareEconomy.EffectiveDistance(w, a.Tile, b.Tile, FishingEconomy.SailingEnabled(w, a) \|\| FishingEconomy.SailingEnabled(w, b), out reachable, out river, out sea)` |
| `double LocalDefense(WorldState w, Camp c)` | `WarfareEconomy.DefensivePower(w, c, alliedDefensePower: 0)` |
| `double ProjectOffense(WorldState w, Camp from, Camp to)` | `WarfareEconomy.ProjectedOffensivePower(w, from, to.Tile)` |
| `double ProjectDefense(WorldState w, Camp ally, Camp defended)` | `WarfareEconomy.ProjectedOffensivePower(w, ally, defended.Tile)` (ally's projected expeditionary power reaching `defended.Tile`) |
| `double NormalizedFortification(WorldState w, Camp c)` | `WarfareEconomy.FortificationCoverage(w, c)` (or active tier/capital coverage in `[0, 1]`) |
| `bool CanProjectCoercion(WorldState w, Camp c)` | `c.FreePopulation >= w.Config.MinimumCamp && WarfareEconomy.ProjectedOffensivePower(w, c, c.Tile) >= w.Config.Chalcolithic.MinCoercionProjectionPower` |
| `void AttachBackedRaidsAndDefenders(PreparedTurn prepared)` | Appends resisted `PolityPlan.BackedRaids` as `RaidPlan`s into `prepared.Raids` (deduplicating against explicit `LaunchRaid`) and attaches `PolityPlan.AlliedDefensePowerByTarget[defenderId]` to Slice B's `WarfareEconomy.ExecuteSingleRaid(..., alliedDefensePower, ...)`! |
| `IEnumerable<PolityRaidOutcome> ReadRaidOutcomes(TurnRecord record)` | Reads Slice B's committed `TurnRecord.Raids` (`Attacker`, `Defender`, `BreachIntensity`, `Status`, `AttackerPower`) paired with `PolityPlan` metadata (`PatronDefenseCommitted`, `FromCoerciveDemand`). |
| `void RecordPatronReliability(Camp patron, double delta, double years)` | `WarfareEconomy.RecordPatronAction(patron, delta, years)` -> updates `patron.PatronReputation` / `SettlementContact.PatronBand` directly! |
| `int TransferCaptives(WorldState w, Camp from, Camp to, int count, TurnRecord record)` | Invokes `WarfareEconomy.TransferPeople(w, from, to, ...)` post-demography in `PolityEconomy.Close`: draws from `from.Captives` first (`fromCaptives: true, toCaptives: true`), then up to `floor(from.FreePopulation * MaxCaptiveTributeResidentShare)` free residents keeping `from.FreePopulation >= w.Config.MinimumCamp` (`fromCaptives: false, toCaptives: true`), strictly conserving `w.Camps.Sum(w.LinkedPopulation)`! |
| `int TransferLivestock(WorldState w, Camp from, Camp to, int maxAnimals, TurnRecord record)` | Invokes `WarfareEconomy.TransferLivestock(w, from, to, maxAnimals, record)` in `PolityEconomy.Close` (reusing Slice B's conserved herd-splitting & non-husbandry carcass conversion!). |

### 8.2 Zero-Refactor Forward Seam to Slice D (Steward Bandwidth, Direct Directives & Annexation)
Slice D plugs directly onto `Polities.cs` and `PolityEconomy.cs` without refactoring any Slice C class or save layout:
1. **Persisted Slice D Slots (already present on `TributePact` and `PolityGraph` as `[OptionalField]`):**
   - `TributePact.DirectiveKind` (`0` = autonomous local Elder in Slice C), `TributePact.BandwidthCost` (`0`), `TributePact.DirectlyIntegrated` (`false`), and `PolityGraph.CapitalStates` (`null` in Slice C).
   - `PactKind` reserves value `3` (`DirectAnnexed`).
2. **Functional Extension Hooks in `PolityEconomy.cs` (default no-ops in Slice C):**
   - `internal static double OverextensionPenalty(WorldState w, Camp overlord)` -> returns `0.0` in Slice C; Slice D computes physical Steward administrative overextension from `Stewards`, `CivicComplexity`, and `CivicPrecedents.TokensAndAccounting` and plugs straight into $L_{\text{eq}}$ (§4.4)!
   - `internal static bool CanAcceptAdditionalSubordinate(WorldState w, Camp overlord, PactKind kind)` -> checks `subCount < MaxTributariesPerOverlord` in Slice C; Slice D layers bandwidth budget gating!
   - `internal static void ApplySubordinateDirectives(WorldState w, Camp sub, TributePact pact, DemandController.Allocation alloc)` -> no-op when `pact.DirectiveKind == 0`; Slice D injects directed Fortification/Tribute/Levy priorities!
   - `internal static void OnDecisiveCoerciveVictory(WorldState w, Camp attacker, Camp target, PolityRaidOutcome raid, TurnRecord record)` -> creates `CoercedVassal` pact in Slice C; Slice D dispatches cleanly between `HarshSubjugation`, `ForcedNucleation` (synoecism), and civic-gated `DirectAnnexation`!

---

## 9. Clean Parallel File Ownership Split (Implementation Plan)

Designed for **2 sequential stages with 2 non-colliding parallel workers in Stage C2** (3 implementation workers total + 1 verification worker), guaranteeing **zero concurrent edits to any file**:

### Stage C1 — Core Graph, Settings & Persistence (`impl-c-core`, 6 files)
1. `Assets/_Anthropocene/Simulation/Polities.cs` *(new)* — all Slice C enums, `PolityGraph`, `Confederacy`, `TributePact`, `DiplomaticTruce`, `PolityOffer`, `PolityReport`, `PolityPlan`, `PolitySettlement`, `PolityTurnObligation`, `PolityTributeTarget`, `PolityWarfareSeam`.
2. `Assets/_Anthropocene/Simulation/PolityEconomy.cs` *(new)* — `Enabled`, corridor range queries (`TradeCorridorIndex` + `WarfareEconomy.EffectiveDistance`), `Plan`, `ReconcileBlockedExits`, `Open`, `SettleAfterProduction`, `Close`, `Validate`, and Slice D seam hooks.
3. `Assets/_Anthropocene/Simulation/CopperEconomy.cs` — append `PolitiesEnabled` + Slice C levers, `[OnDeserializing] InitializeSliceDefaults`, and `Validate()` rules on `ChalcolithicSettings`.
4. `Assets/_Anthropocene/Simulation/Model.cs` & `GenerationEconomy.cs` — append Slice C `OrderKind`s after Slice B (`MartialFocus`, `SecurityPosture`, `LaunchRaid`); `WorldState.Polities`; `Camp` posture/transient polity fields & `WithPrivateInventory()`; `TurnRecord.PolityReports`; `DemographicReport.TributeFood`.
5. `Assets/_Anthropocene/Simulation/SaveCodec.cs` — canonical `Polities` in `CopyWithoutTiles`/`Fingerprint`; `PolityEconomy.Validate` & `NegotiateTributeCap` migration in `MigrateGenerationalDefaults`.

*Gate C1 -> C2:* `dotnet build -c Release Tools/Headless/Anthropocene.Headless.csproj` succeeds with 0 errors and all 86 existing fixed suites stay green (`PolitiesEnabled == false`).

### Stage C2a — Turn Passes, Economy & Social Relocation (`impl-c-passes`, 10 files — runs in PARALLEL with Stage C2b!)
1. `Assets/_Anthropocene/Simulation/TurnPlanning.cs` — `IsPolicyOrder`/`IsDiplomaticOrder`, `PolityEconomy.Plan` before `CampPlacement.Resolve`, `ReconcileBlockedExits`, `PlanningCampAt` polity overlay, `Draft` `PolityStamp` reuse.
2. `Assets/_Anthropocene/Simulation/TurnResolver.cs` — `TributePosture` apply, `PolityEconomy.Open`, `PolityEconomy.Close`, `PolityEconomy.Validate` in `Invariants`.
3. `Assets/_Anthropocene/Simulation/GenerationalEconomy.cs` — `PolityEconomy.SettleAfterProduction` (goods + post-meal survival-safe `StapleFood` tribute), `DemographicReport.TributeFood`.
4. `Assets/_Anthropocene/Simulation/DemandControl.cs` — `ServiceClass.Continuity` funding for active `TributeExports`, `StapleFood` surplus margin, and `CorveeLabor` worker-years (strictly below `Survival` meals).
5. `Assets/_Anthropocene/Simulation/NeolithicProduction.cs` & `ProductionDemand.cs` — honor `Camp.TributeExports` alongside `TradeExports` and add Overlord's conserved `CorveeBuilderYears` credit to Builder capacity.
6. `Assets/_Anthropocene/Simulation/Trade.cs` — Confederacy & Patron-Client trade margin discount & range bonus; exclude `TributeExports` from voluntary stock offers.
7. `Assets/_Anthropocene/Simulation/Fission.cs` & `Immigration.cs` — `EmergencyExitFission` distress fallback when Exit move is blocked; daughters start independent; mild Confederacy/Patron immigration affinity.
8. `Assets/_Anthropocene/Simulation/WarfareEconomy.cs` *(Slice B file)* — minimal hook wiring `PolityWarfareSeam.AttachBackedRaidsAndDefenders` into `PrepareRaids` / `ExecuteSingleRaid(..., alliedDefensePower, ...)` (zero other Slice B logic modified).

### Stage C2b — Unified Agency, Fog-Safe Observation, AI & Profile (`impl-c-agency-ai`, 6 files — ZERO file overlap with Stage C2a!)
1. `Assets/_Anthropocene/Simulation/ActionContract.cs` — `OrderRules.Validate` & `LegalActions.Build` for all 5 Slice C `OrderKind`s (`Destination == -1`).
2. `Assets/_Anthropocene/Simulation/ContactKnowledge.cs` — append `ContactSource.Diplomacy`, add `ObservedOverlordCamp` & `ObservedConfederacySizeBand` alongside Slice B's `PolityId`/`PatronBand` on `SettlementContact` / `SettlementContactObservation`, plus `UpsertPolityIntel` refresh hook.
3. `Assets/_Anthropocene/Simulation/PlanningIndex.cs` & `ObservationContract.cs` — owner-only `SettlementObservation` / `ObservedSettlementDto` polity fields (with coarse `LoyaltyBand` `0..4` on `Subordinates`, and pre-validated `PolityConfederacyTargets`/`PolityPatronageTargets`/`PolityTributeTargets` populated even when `forValidation == true`) & `ObservedContactDto` polity intel (`SchemaVersion = 32`).
4. `Assets/_Anthropocene/Simulation/Agents.cs` — `AgentObservation` polity flags/ranges (leaving `BuildForValidation.KnownSettlements` empty!) and broad-spectrum 5-archetype `HeuristicTribePolicy.DecidePolityOrders`.
5. `Assets/_Anthropocene/Resources/ChalcolithicOpeningConfig.json` & `Assets/_Anthropocene/Scripts/Runtime/Presentation/OpeningGame.cs` — enable `"PolitiesEnabled": true` + all Slice C defaults in the Chalcolithic opening profile.

### Stage C3 — Verification & Multi-Seed Sweep (`verify-c`, 3 files)
1. `Tools/Headless/ChalcolithicSliceCChecks.cs` *(new)*
2. `Tools/Headless/Anthropocene.Headless.csproj` (`<Compile Include="ChalcolithicSliceCChecks.cs" />`)
3. `Tools/Headless/Program.cs` (`--chalcolithic-c-only` switch + fixed suite #87 entry in `fixedChecks`).

---

## 10. Verification Plan

### 10.1 Fixed Suite: `Tools/Headless/ChalcolithicSliceCChecks.cs` (`--chalcolithic-c-only`, Suite #87)

| # | Test Case | Asserted Invariants |
| --- | --- | --- |
| 1 | `LegacyAndSliceABBitExactness` | `Chalcolithic == null`, Slice A-only (`WarfareEnabled = false`), and Slice B-only (`PolitiesEnabled = false`) produce bit-identical fingerprints, `WorldState.Polities == null`, `AgentObservation.SchemaVersion == 32`, and `BuildForValidation.KnownSettlements.Count == 0` across all modes. |
| 2 | `ConfigValidationAndLegacySaveDefaults` | Invalid Slice C bounds throw `ArgumentException`; loading a serialized Slice A/B save (absent Slice C XML fields) initializes valid defaults via `[OnDeserializing]` with `PolitiesEnabled == false` and passes `Validate()`. |
| 3 | `DistanceParityStapleVsWealthLegality` | Overland `StapleFood` legal at `d = 3`, rejected at `d = 4`; shared river basin allows `StapleFood` at `d = 8`; Sailing sea corridor allows `StapleFood` at `d = 9`; `CorveeLabor` capped at `2` overland / `5` river; `PortableWealth`/`Livestock`/`Captives` legal up to `8` overland / `12` river / `14` Sailing. |
| 4 | `CoerciveHandshakeSubmitAndMealProtection` | Backed `DemandTribute` on a circumscribed isolated village resolves **Submit** same-turn, establishes auto-renewing `TributePact` + non-aggression truce, funds tribute in `DemandControl` `ServiceClass.Continuity`, transfers exact conserved food/goods ($\le 10^{-9}$), and **never starves essential meals** during forced famine (paying safely available partial share + incrementing `ConsecutiveDefaults`). |
| 5 | `CoerciveHandshakeResistAndBackedRaid` | Fortified or `TributeResponsePosture.Resist` target refuses `DemandTribute` -> triggers real Slice B `BackedRaid` same-turn with Militia + Retinue + Fortifications + Confederacy/Patron defenders; decisive attacker breach establishes `CoercedVassal`; defender victory blocks vassalage and creates post-repel truce. |
| 6 | `CoerciveHandshakeExitAndBlockedExitFission` | (a) Uncircumscribed low-capital camp facing heavy demand chooses **Exit**, executes authoritative `Move` away from aggressor via `CampPlacement`, pays zero tribute, suffers zero raid.<br>(b) Movement-blocked (socially circumscribed) camp triggers `EmergencyExitFission` fallback at Close rather than crashing placement. |
| 7 | `StrictMultiResourceConservation` | Across simultaneous `StapleFood`, `PortableWealth` (`CopperIngots`/`Cloth`/`CopperTools`), `Livestock`, `Captives`, `CorveeLabor`, `FamineAid`, and `WealthPatronage`: total world food, copper ingot-equivalents ($\le 10^{-9}$), domestic animals (exact integer via `WarfareEconomy.TransferLivestock`), linked population/captives (exact integer via `WarfareEconomy.TransferPeople`), and net worker-years (`CorveeReceived <= CorveePaid`) all conserve strictly. |
| 8 | `ConfederacyDeterrenceTradeAndCrisisAid` | Peer Confederacy (especially Egalitarian+Warlike `P < 0, M > 0`) pools mutual defense reinforcement into Slice B raids (turning an attacker win into a repelled raid!), lowers bilateral trade margins in `Trade.cs`, and delivers conserved crisis food aid to a starving member. |
| 9 | `ConfederacyDissolutionVsEnduranceVsDelianDrift` | (a) Threat-only ad-hoc league with zero trade/kin dissolves peacefully once threats vanish (`Cohesion < 0.22`).<br>(b) Symmetric high-trade/kin/egalitarian league endures across multiple generations.<br>(c) Asymmetric league where one member holds `>= 55%` composite power (`>= 2x` runner-up) accumulates `HegemonicDrift` analytically and converts cleanly into a **Hegemonic League / Patron-Client network** (`PactKind.HegemonicClient`) with defiant peers seceding cleanly. |
| 10 | `PatronClientObligationsAndFailureDefection` | Voluntary Patron defends Client against a third-party raid and provides trade/copper/famine relief; when Patron fails to defend a raided Client, `PatronCredibility` (`-0.35`), `Loyalty` (`-0.30`), and `PatronBand` (via `WarfareEconomy.RecordPatronAction`) drop sharply and Client **defects** cleanly. |
| 11 | `VassalDistanceParityAndSmoothCalendarDtInvariance` | Distant overland vassal's `Loyalty` decays faster than an equidistant riverine vassal or nearby garrisoned vassal; wealth-finance copper sharing stabilizes distant loyalty; `Loyalty`, `Cohesion`, `SharedThreatMemory`, and `HegemonicDrift` over 20 physical years match across `1x20 yr`, `2x10 yr`, and `4x5 yr` turns (`<= 1e-6`); `Loyalty < 0.50` scales compliance (`[0.40, 1.0]`) and `< 0.25` triggers quiet secession when projection fades. |
| 12 | `SingleTierHierarchyAndOverlordCollapse` | Defeating/subjugating an overlord immediately releases all of its existing subordinates (zero `A -> B -> C` cycles, zero subinfeudation); camp extinction or out-of-range move cleanly prunes pacts and confederacy seats; `Fission.Found` daughters start politically independent. |
| 13 | `UnifiedPlayerZeroAiRlAgencyAndFogSafety` | Human Player 0, Native AI, and RL submit identical `TributePosture`, `ProposeConfederacy`, `ProposePatronage`, `DemandTribute`, and `RenegotiateOrSecede` orders; `OrderRules.Validate` agrees identically between `Build` and `BuildForValidation` (with `BuildForValidation.KnownSettlements.Count == 0`); `EntityActionMask.Allows` matches every legal action; mutating foreign private food/stocks/exact loyalty within the same `LoyaltyBand` leaves `ObservationContract.Serialize` bit-identical; player-ID relabeling produces identical AI decisions! |
| 14 | `BroadSpectrumAiCoexistence` | Controlled 6-settlement regional fixture verifies all 5 heuristic archetypes simultaneously: mobile camp exits, egalitarian-warlike peers confederate, isolated circumscribed village seeks patron or submits, warlord demands distance-appropriate tribute, and peaceful low-`M` copper/trade hub builds voluntary patronage & stays competitive without spamming coercion. |
| 15 | `SaveCodecRoundtripAndParallelDeterminism` | Mid-polity save/load preserves exact `SaveCodec.Fingerprint`, `Confederacies`, `Pacts`, `Truces`, `Offers`, `TributePosture`, and dated `SettlementContact` polity bands; `PhaseExecution.Sequential` vs `PhaseExecution.Desktop` and `Prepare(withDraft)` vs `Prepare(withoutDraft)` produce bit-identical fingerprints. |
| 16 | `ScaleStressTest3000Camps` | Synthetic 3,000-camp world with active Confederacies, Patron-Client networks, Vassals, and coercive demands runs `PolityEconomy.Plan` + `Open` + `SettleAfterProduction` + `Close` strictly linearly (`O(C)`) with `< 5%` incremental turn-time overhead and zero quadratic regressions. |

### 10.2 Multi-Seed Native Heuristic Sweep (`ChalcolithicOpeningConfig.json`)
Run 3 `Continents` seeds + 2 `Archipelagos` seeds (20–30 turns post-Neolithic) comparing Slice B-only vs Slice B+C, reporting:
- Coercive `DemandTribute` outcome split (`Submit` / `Resist` / `Exit` / `BlockedExitFission`), verifying low-capital uncircumscribed camps predominantly Exit while circumscribed villages Fortify/Confederate/Submit.
- Staple (`StapleFood`/`CorveeLabor`) vs Portable Wealth (`CopperIngots`/`Cloth`/`Livestock`/`Captives`) tribute share on river/coastal vs upland overland corridors.
- Count of Confederacies founded, naturally dissolved, enduring corporate leagues, and Delian-League hegemonic conversions.
- Count of Voluntary Patron-Client pacts, successful Patron defenses, Patron failures & Client defections, and Coerced Vassal secessions.
- Survival & welfare parity of peaceful low-`M` trade/craft hubs and corporate leagues alongside warlord/hegemonic polities (verifying no degenerate universal-conquest monoculture!).
- Runtime overhead: `< 5%` median turn-resolution time delta vs Slice B at scale.
