"""Compare native continuations of PR54; no forecast/fixture results are included."""
import argparse
import csv
import hashlib
import json
from collections import Counter, defaultdict
from pathlib import Path

p = argparse.ArgumentParser()
p.add_argument('--original', nargs='+', type=Path, required=True)
p.add_argument('--revisions', nargs='+', type=Path, required=True)
p.add_argument('--output', type=Path, required=True)
p.add_argument('--replay', type=Path, required=True)
p.add_argument('--encounters', nargs='+', type=Path, required=True)
a = p.parse_args()
a.output.mkdir(parents=True, exist_ok=True)
runs, histories, seen, checkpoints, native = [], [], set(), {}, {}
for directory in a.original + a.revisions:
    manifest = json.loads((directory / 'manifest.json').read_text())
    for path in sorted(directory.glob('*-result.json')):
        v = json.loads(path.read_text())
        if directory in a.original and v['arm'] != 'full':
            continue
        revision, seed, arm = v.get('revision', 'original'), v['seed'], v['arm']
        key = revision, seed, arm
        assert key not in seen, ('duplicate', key)
        seen.add(key)
        native[key] = v
        assert v['turns'] == 267 and v['totals']['rejectedOrders'] == 0, key
        assert v['censusPure'] and v['saveContinuation'], key
        assert checkpoints.setdefault(seed, v['checkpointSha256']) == v['checkpointSha256'], key
        e = v['endpoint']
        camps = e['camps']
        net_users, dairy_users, observed_pairs, pasture_pairs = set(), set(), set(), set()
        limits, craft = Counter(), Counter()
        for line in path.with_name(f'seed-{seed}-{arm}-turns.jsonl').open():
            turn = json.loads(line)
            for f in turn['fish']:
                if f.get('net') and f['covered'] > 0:
                    net_users.add(f['CampId'])
            for h in turn['managed']:
                if h['DairyFood'] > 0:
                    dairy_users.add(h['Camp'])
            for f in turn['flows']:
                if f['Detected'] and f['Excess'] > 0:
                    observed_pairs.add((f['Claimant'], f['Visitor'], f['Resource']))
                if f['Claimant'] >= 0 and f['Visitor'] != f['Claimant'] and f['Resource'] == 1 and f['Realized'] > 0:
                    pasture_pairs.add((f['Claimant'], f['Visitor']))
            for c in turn['gear']:
                for name in ['Stone', 'Wood', 'PlantFood', 'Output', 'WorkerIntervals']:
                    craft[name] += c[name]
            for c in turn.get('craftLimits', []):
                keys = ['Requested', 'LaborToolLimit', 'MaterialLimit', 'FoodLimit', 'DependencyLimit', 'StorageLimit']
                limits['attempts'] += 1
                limits['zeroPlantAttempts'] += c['OpeningPlantFood'] == 0
                for before, after in zip(keys, keys[1:]):
                    limits[after] += c[before] - c[after]
        census = [json.loads(line) for line in path.with_name(f'seed-{seed}-{arm}-census.jsonl').open()]
        if revision in ('spacing', 'revised'):
            assert all(x['closeVillagePairs'] == 0 for x in census), key
        row = dict(revision=revision, seed=seed, arm=arm, turns=v['turns'], years=e['years'],
                   population=e['population'], villages=e['villages'], mobileCamps=sum(not c['IsVillage'] for c in camps),
                   closeCampPairs=e.get('closeCampPairs', 0), maxCloseCampPairs=max(x.get('closeCampPairs', 0) for x in census),
                   aquaticStock=e['aquaticStock'], landBiomass=e['landBiomass'], claimedFish=e['claimedFish'], claimedPasture=e['claimedPasture'],
                   grievances=e['grievances'], stratificationPeople=sum(c['Population']*c['CivicStratification'] for c in camps), campPopulation=sum(c['Population'] for c in camps), netUsers=len(net_users), dairyUsers=len(dairy_users),
                   observedPairs=len(observed_pairs), pasturePairs=len(pasture_pairs), **v['totals'])
        row['fishPerFisherYear'] = row['residentFish'] / row['fisherYears'] if row['fisherYears'] else 0
        row['foodPerHerderYear'] = row['animalFood'] / row['herderYears'] if row['herderYears'] else 0
        row['craftMaterials'] = dict(craft)
        row['craftLimits'] = dict(limits)
        row['firstNetYears'] = v['first'].get('Netmaking')
        row['firstDairyYears'] = v['first'].get('Dairying')
        row['checkpointSha256'] = v['checkpointSha256']
        row['resultSha256'] = hashlib.sha256(path.read_bytes()).hexdigest()
        row['binarySha256'] = manifest['binarySha256']
        row['directory'] = str(directory)
        row['censusPure'] = row['saveContinuation'] = True
        runs.append(row)
        for x in census:
            histories.append(dict(revision=revision, seed=seed, arm=arm,
                **{k: x[k] for k in ('years', 'population', 'villages', 'aquaticStock', 'landBiomass', 'grievances')},
                mobileCamps=sum(not c['IsVillage'] for c in x['camps']), closeCampPairs=x.get('closeCampPairs', 0)))
aggregates = {}
for revision in ('original', 'spacing', 'nets', 'revised'):
    selected = [r for r in runs if r['revision'] == revision and r['arm'] == 'full']
    assert {r['seed'] for r in selected} == {11, 23, 47, 101, 1729}, revision
    keys = ('population villages mobileCamps closeCampPairs netUsers dairyUsers residentFish fisherYears coveredFisherYears gearMade gearFiber gearCraftYears animalFood herderYears managedForage visitorFish visitorForage excess observedExcess grievances pasturePairs observedPairs fissions aquaticStock landBiomass slaughter stratificationPeople campPopulation').split()
    totals = {k: sum(r[k] for r in selected) for k in keys}
    totals['populationWeightedStratification'] = totals['stratificationPeople'] / totals['campPopulation']
    totals['fishPerFisherYear'] = totals['residentFish'] / totals['fisherYears']
    totals['foodPerHerderYear'] = totals['animalFood'] / totals['herderYears']
    totals['fiberPerGear'] = totals['gearFiber'] / totals['gearMade']
    totals['craftYearsPerGear'] = totals['gearCraftYears'] / totals['gearMade']
    aggregates[revision] = totals
for revision in ('original', 'detection', 'revised'):
    assert {r['arm'] for r in runs if r['revision']==revision and r['seed']==101 and r['arm']!='full'} == {'reserved', 'open', 'closed', 'overuse'}, revision
for arm in ('reserved', 'open', 'closed', 'overuse'):
    before, after = native['original', 101, arm], native['detection', 101, arm]
    assert before['endpoint']['camps'] == after['endpoint']['camps'], ('detection changed economy', arm)
    assert all(value == after['totals'][k] for k, value in before['totals'].items() if k != 'observedExcess'), arm
assert native['detection', 101, 'overuse']['totals']['observedExcess'] > 0
assert all(native[rev, 101, 'closed']['totals']['visitorFish'] == 0 for rev in ('original','detection','revised'))
assert aggregates['revised']['visitorForage'] > 0
assert {r['arm'] for r in runs if r['revision']=='revised' and r['seed']==47 and r['arm']!='full'} == {'reserved','open','closed','overuse'}
assert native['revised', 47, 'closed']['totals']['visitorForage'] == 0
replay_path = a.replay / 'seed-101-full-result.json'
replay = json.loads(replay_path.read_text())
prior = native['original',101,'full']
assert replay['totals'] == prior['totals'] and replay['endpoint']['camps'] == prior['endpoint']['camps']
replay_limits = Counter()
for line in (a.replay / 'seed-101-full-turns.jsonl').open():
    for c in json.loads(line).get('craftLimits', []):
        replay_limits['attempts'] += 1
        replay_limits['zeroPlantAttempts'] += c['OpeningPlantFood'] == 0
        replay_limits['requested'] += c['Requested']
        replay_limits['output'] += c['StorageLimit']
        keys = ['Requested','LaborToolLimit','MaterialLimit','FoodLimit','DependencyLimit','StorageLimit']
        for before,after in zip(keys,keys[1:]):
            replay_limits[after] += c[before] - c[after]
replay_check = dict(seed=101, originalTotalsAndCampsExact=True, censusPure=replay['censusPure'],
                   saveContinuation=replay['saveContinuation'], craftLimits=dict(replay_limits),
                   resultSha256=hashlib.sha256(replay_path.read_bytes()).hexdigest())
encounters=[]
for path in sorted(p for directory in a.encounters for p in directory.glob('*-result.json')):
    v=json.loads(path.read_text())
    assert v['seed']==47 and v['endpoint']['years']>=200 and v['censusPure'] and v['saveContinuation']
    assert v['checkpointSha256']==native['revised',47,'full']['finalSha256']
    assert v['totals']['rejectedOrders']==0
    pasture_excess=pasture_observed=0
    for line in path.with_name(f"seed-47-{v['arm']}-turns.jsonl").open():
        for f in json.loads(line)['flows']:
            if f['Resource']==1:
                pasture_excess+=f['Excess']
                if f['Detected']:pasture_observed+=f['Excess']
    encounters.append(dict(arm=v['arm'],turns=v['turns'],years=v['endpoint']['years'],population=v['endpoint']['population'],
                           visitorForage=v['totals']['visitorForage'],requestedForage=v['totals']['visitorForageRequested'],
                           pastureExcess=pasture_excess,pastureObserved=pasture_observed,
                           animalFood=v['totals']['animalFood'],slaughter=v['totals']['slaughter'],
                           grievances=v['endpoint']['grievances'],checkpointSha256=v['checkpointSha256'],
                           resultSha256=hashlib.sha256(path.read_bytes()).hexdigest()))
assert {e['arm'] for e in encounters}=={'reserved','open','closed','overuse','closed-overuse'}
assert len(encounters)==5
assert next(e for e in encounters if e['arm']=='closed-overuse')['pastureObserved'] > 0
assert next(e for e in encounters if e['arm']=='closed')['visitorForage']==0
(a.output / 'summary.json').write_text(json.dumps(dict(method='Native AI -> validated Prepare -> Resolve, 267 turns / 2002.88988 years, identical saved starts; original evidence reused from PR54.', aggregates=aggregates, originalReplay=replay_check, encounters=encounters, runs=runs), indent=2)+'\n')
for filename, rows in [('runs.csv', [{k:v for k,v in r.items() if not isinstance(v,dict)} for r in runs]), ('trajectories.csv', histories)]:
    with (a.output / filename).open('w', newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]));w.writeheader();w.writerows(rows)
print(json.dumps(aggregates, indent=2))
