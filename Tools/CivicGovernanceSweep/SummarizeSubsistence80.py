"""Summarize paired Standard-world playthroughs beginning with 80 independent tribes."""
import argparse
import csv
import hashlib
import json
from collections import defaultdict
from pathlib import Path

p = argparse.ArgumentParser()
p.add_argument('directories', nargs='+', type=Path)
p.add_argument('--output', type=Path, required=True)
a = p.parse_args()
a.output.mkdir(parents=True, exist_ok=True)
runs, trajectories, camps, turn_metrics, recoveries, seen, starts = [], [], [], [], [], set(), {}
for directory in a.directories:
    manifest = json.loads((directory/'manifest.json').read_text())
    assert manifest['freshTribes'] == 80 and manifest['years'] == 2000
    assert manifest['arms'] == ['full'] and manifest['startFile'] is None
    assert not manifest['policyTechniques']
    for path in sorted(directory.glob('*-result.json')):
        v = json.loads(path.read_text())
        seed, revision = v['seed'], v['revision']
        assert manifest['seeds'] == [seed] and manifest['revision'] == revision
        key = seed, revision
        assert key not in seen
        seen.add(key)
        assert revision in ('original', 'revised', 'spacing')
        assert v['freshTribes'] == v['initialCamps'] == 80
        assert (v['width'], v['height']) == (1024, 512)
        assert v['censusPure'] and v['totals']['rejectedOrders'] == 0
        recovered = v.get('validationMode') == 'saved-endpoint-recovery'
        if recovered:
            assert key == (1729, 'original') and not v['saveContinuation'] and v['savedReplayDeterministic']
            recovery = v['recovery']
            assert not recovery['originalLiveContinuationVerified']
            a_replay, b_replay = recovery['replays']
            for replay in (a_replay, b_replay):
                assert replay['inputSha256'] == v['finalSha256'] and replay['preparePure'] and replay['invariants']
                assert replay['rejectedOrders'] == 0 and replay['historyCount'] == v['turns']
            for field in ('initialFingerprint', 'nextFingerprint', 'simulationAssemblySha256'):
                assert a_replay[field] == b_replay[field]
            recoveries.append(recovery)
        else:
            assert v['saveContinuation']
        assert starts.setdefault(seed, v['checkpointSha256']) == v['checkpointSha256']
        e = v['endpoint']
        assert e['years'] >= 2000
        net_users, dairy_users, pasture_pairs, fish_pairs = set(), set(), set(), set()
        identified_fish_pairs, identified_fish = set(), 0.0
        totals = defaultdict(float)
        gear_wood = gear_stone = 0.0
        turns_path = path.with_name(f'seed-{seed}-full-turns.jsonl')
        count = 0
        for line in turns_path.open():
            turn = json.loads(line)
            count += 1
            for name, value in turn['stats'].items():
                totals[name] += value
            turn_metrics.append(dict(seed=seed,revision=revision,years=turn['years'],turn=turn['turn'],
                                     cumulativeFissions=totals['fissions'],cumulativeFish=totals['residentFish'],
                                     cumulativeVisitorForage=totals['visitorForage'],cumulativeStarvationDeaths=totals['starvationDeaths'],cumulativePersonYears=totals['personYears'],
                                     gearWood=sum(g['Wood'] for g in turn['gear']),gearStone=sum(g['Stone'] for g in turn['gear']),**turn['stats']))
            for f in turn['fish']:
                if f['net'] and f['covered'] > 0 and f['realized'] > 0:
                    net_users.add(f['CampId'])
            for h in turn['managed']:
                if h['DairyFood'] > 0:
                    dairy_users.add(h['Camp'])
            for g in turn['gear']:
                material = .5 if revision == 'revised' else 1
                tolerance = 1e-8 * max(1, g['Output'])
                assert abs(g['Wood'] - material*g['Output']) <= tolerance
                assert abs(g['Stone'] - material*g['Output']) <= tolerance
                assert abs(g['PlantFood'] - .5*material*g['Output']) <= tolerance
                gear_wood += g['Wood']
                gear_stone += g['Stone']
            for f in turn['flows']:
                tolerance = 1e-8 * max(1, f['Requested'], f['Authorized'], f['Realized'])
                assert -tolerance <= f['Authorized'] <= f['Requested'] + tolerance, (key, count, f)
                assert -tolerance <= f['Realized'] <= f['Authorized'] + tolerance, (key, count, f)
                if f['Claimant'] >= 0 and f['Claimant'] != f['Visitor'] and f['Realized'] > 0:
                    (pasture_pairs if f['Resource'] == 1 else fish_pairs).add((f['Claimant'], f['Visitor']))
                    if f['Resource'] == 0 and f['Detected']:
                        identified_fish += f['Realized']
                        identified_fish_pairs.add((f['Claimant'], f['Visitor']))
        assert count == v['turns']
        assert dict(totals) == v['totals'], key
        census = [json.loads(line) for line in path.with_name(f'seed-{seed}-full-census.jsonl').open()]
        assert census[0]['years'] == 0 and len(census[0]['camps']) == 80
        assert len({c['SocietyId'] for c in census[0]['camps']}) == 80
        assert census[0]['population'] == 1920
        if revision in ('revised','spacing'):
            assert all(x['closeVillagePairs'] == 0 for x in census)
        row = dict(seed=seed, revision=revision, initialTribes=80, initialPopulation=1920,
                   turns=v['turns'], years=e['years'], population=e['population'],
                   villages=e['villages'], mobileCamps=e['mobileCamps'],
                   foundersSurviving=v['foundersSurviving'], closeCampPairs=e['closeCampPairs'],
                   maxCloseCampPairs=max(x['closeCampPairs'] for x in census),
                   netUsers=len(net_users), dairyUsers=len(dairy_users),
                   fishPairs=len(fish_pairs), pasturePairs=len(pasture_pairs),
                   identifiedVisitorFish=identified_fish, identifiedFishPairs=len(identified_fish_pairs),
                   aquaticStock=e['aquaticStock'], landBiomass=e['landBiomass'],
                   claimedFish=e['claimedFish'], claimedPasture=e['claimedPasture'],
                   grievances=e['grievances'], **v['totals'])
        row['gearWood'] = gear_wood
        row['gearStone'] = gear_stone
        row['campPopulation'] = sum(c['Population'] for c in e['camps'])
        row['stratificationPeople'] = sum(c['Population']*c['CivicStratification'] for c in e['camps'])
        row['firstNetYears'] = v['first'].get('Netmaking')
        row['firstDairyYears'] = v['first'].get('Dairying')
        for k in ('prepareSeconds', 'resolveSeconds', 'censusSeconds', 'peakWorkingSetBytes', 'seconds'):
            row[k] = v[k]
        row['meanDecisionAndResolveSeconds'] = None if recovered else (v['prepareSeconds']+v['resolveSeconds'])/v['turns']
        row['checkpointSha256'] = v['checkpointSha256']
        row['finalSha256'] = v['finalSha256']
        row['binarySha256'] = manifest['binarySha256']
        row['resultSha256'] = hashlib.sha256(path.read_bytes()).hexdigest()
        row['directory'] = str(directory)
        row['censusPure'] = v['censusPure']
        row['saveContinuation'] = v['saveContinuation']
        row['savedReplayDeterministic'] = True
        row['validationMode'] = 'saved-endpoint-recovery' if recovered else 'live-versus-saved'
        row['nativePermissionsRespected'] = True
        runs.append(row)
        for x in census:
            trajectories.append(dict(seed=seed,revision=revision,**{k:x[k] for k in
                ('years','population','villages','mobileCamps','closeCampPairs','closeVillagePairs','aquaticStock','landBiomass','grievances')}))
        for c in e['camps']:
            camps.append(dict(seed=seed,revision=revision,**{k:c[k] for k in
                ('Id','SocietyId','Tile','Population','IsVillage','original','agriculture','watercraft','netmaking','dairying','fisher','herder','weaver','FishingTools','animals','eligibleDairyAnimals','netExperience','dairyExperience','CivicComplexity','CivicStratification','FoodNeedsMetRatio','FishHomePercent','PastureHomePercent','Automatic','claims')}))
assert seen == {(s,r) for s in (11,47,1729) for r in ('original','revised')} | {(11,'spacing')}, seen
assert len({r['binarySha256'] for r in runs}) == 1
for seed in (11, 47, 1729):
    assert len({(r['turns'], r['years']) for r in runs if r['seed'] == seed}) == 1
aggregates = {}
for revision in ('original','revised'):
    selected = [r for r in runs if r['revision']==revision]
    keys = ('population villages mobileCamps foundersSurviving netUsers dairyUsers fishPairs identifiedFishPairs identifiedVisitorFish pasturePairs residentFish fisherYears coveredFisherYears gearMade gearFiber gearWood gearStone gearCraftYears animalFood herderYears dairyFood managedForage visitorFish visitorForage visitorFishRequested visitorForageRequested excess observedExcess grievances fissions personYears starvationDeaths herdStarvationDeaths slaughter aquaticStock landBiomass campPopulation stratificationPeople').split()
    t = {k:sum(r[k] for r in selected) for k in keys}
    for out, numerator, denominator in [('fishPerFisherYear','residentFish','fisherYears'),('animalFoodPerHerderYear','animalFood','herderYears'),('fiberPerGear','gearFiber','gearMade'),('woodPerGear','gearWood','gearMade'),('stonePerGear','gearStone','gearMade'),('craftYearsPerGear','gearCraftYears','gearMade'),('populationWeightedStratification','stratificationPeople','campPopulation'),('starvationDeathsPerPersonYear','starvationDeaths','personYears')]:
        t[out] = t[numerator]/t[denominator] if t[denominator] else None
    aggregates[revision] = t
summary = dict(method='Six paired native AI/Prepare/Resolve playthroughs from three matched Standard 1024x512 Continents turn-one saves, each with 80 independent tribes and 1920 people; 2000 years, no additional technology/resource/workforce grants. One additional seed-11 spacing-only playthrough isolates the placement/civic-exit revision.', aggregates=aggregates,runs=runs,recoveries=recoveries)
(a.output/'summary.json').write_text(json.dumps(summary,indent=2)+'\n')
for name,rows in [('runs',runs),('trajectories',trajectories),('camps',camps),('turns',turn_metrics)]:
    with (a.output/(name+'.csv')).open('w',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]),lineterminator='\n');w.writeheader();w.writerows(rows)
print(json.dumps(aggregates,indent=2))

# Shareable trajectory figure, using the recorded native census rather than forecasts.
import os
os.environ.setdefault('MPLCONFIGDIR','/tmp/anthropocene-matplotlib')
os.environ.setdefault('XDG_CACHE_HOME','/tmp/anthropocene-cache')
Path(os.environ['XDG_CACHE_HOME']).mkdir(parents=True, exist_ok=True)
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
plt.rcParams['svg.hashsalt']='subsistence80'
fig, axes=plt.subplots(2,3,figsize=(12,6),sharex='col')
colors={'original':'#586675','revised':'#087e8b'}
for column,seed in enumerate((11,47,1729)):
    for revision in ('original','revised'):
        rows=sorted((r for r in trajectories if r['seed']==seed and r['revision']==revision),key=lambda r:r['years'])
        axes[0,column].plot([r['years'] for r in rows],[r['population']/1e6 for r in rows],label=revision,color=colors[revision])
        axes[1,column].plot([r['years'] for r in rows],[r['villages']+r['mobileCamps'] for r in rows],label=revision,color=colors[revision])
    axes[0,column].set_title(f'Seed {seed}: 80 founding tribes')
    axes[1,column].set_xlabel('Years from native start')
    for row in range(2):axes[row,column].grid(alpha=.2)
axes[0,0].set_ylabel('Population (millions)')
axes[1,0].set_ylabel('Settlements (villages + camps)')
axes[0,0].legend()
fig.suptitle('Standard 1024×512 Continents: original versus revised PR54 rules')
fig.tight_layout()
fig.savefig(a.output/'trajectories.svg')
fig.savefig(a.output/'trajectories.png',dpi=160)
plt.close(fig)
svg=a.output/'trajectories.svg'
svg.write_text('\n'.join(line.rstrip() for line in svg.read_text().splitlines())+'\n')
