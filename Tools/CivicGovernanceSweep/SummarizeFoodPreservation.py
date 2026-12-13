#!/usr/bin/env python3
"""Reduce complete matched native preservation playthroughs; no simulated estimates."""
import argparse
import csv
import json
from pathlib import Path
from SummarizeSailingIntegration import digest, distribution


def read_run(root, seed, mode):
    folder = root / mode / f'seed-{seed}'
    stem = folder / f'seed-{seed}-full'
    result_path = Path(str(stem) + '-result.json')
    result = json.loads(result_path.read_text())
    manifest = json.loads((folder / 'manifest.json').read_text())
    turns = [json.loads(line) for line in Path(str(stem) + '-turns.jsonl').read_text().splitlines()]
    census = [json.loads(line) for line in Path(str(stem) + '-census.jsonl').read_text().splitlines()]
    assert manifest['preservation'] == (mode == 'on') and manifest['sailing'] and manifest['growthAwareMobility']
    assert manifest['shape'] == result['shape'] == 'Archipelagos'
    assert result['freshTribes'] == result['initialCamps'] == 80 and census[0]['population'] == 1920
    assert result['censusPure'] and result['saveContinuation'] and result['totals']['rejectedOrders'] == 0
    assert len(turns) == result['turns'] and all(c['closeVillagePairs'] == 0 for c in census)
    assert digest(Path(str(stem) + '-final.anthro')) == result['finalSha256']
    for key, total in result['totals'].items():
        actual = sum(t['stats'].get(key, 0) for t in turns)
        assert abs(actual-total) < 1e-8*max(1, abs(total)), (seed, mode, key)
    distances = {d: 0.0 for d in range(1, 6)}
    for turn in turns:
        for receipt in turn['flows']:
            epsilon = 1e-8*max(1, receipt['Requested'])
            assert receipt['Realized'] <= receipt['Authorized']+epsilon <= receipt['Requested']+2*epsilon
        for fish in turn['fish']:
            assert len(fish['grounds']) <= 3 and sum(g['Offshore'] for g in fish['grounds']) <= 1
            for ground in fish['grounds']:
                assert 1 <= ground['Distance'] <= (5 if fish['sailing'] else 3)
                assert fish['sailing'] or not ground['Offshore']
                distances[ground['Distance']] += ground['realized']
    totals = result['totals']
    assert abs(sum(distances.values())-totals['residentFish']) < 1e-8*max(1, totals['residentFish'])
    camps = result['endpoint']['camps']
    learned = [c for c in camps if c['preservation']]
    if mode == 'off':
        assert not learned and 'FoodPreservation' not in result['first']
    row = dict(seed=seed, preservation=mode, turns=result['turns'], years=result['endpoint']['years'],
               population=result['endpoint']['population'], foundersSurviving=result['foundersSurviving'],
               villages=sum(c['IsVillage'] for c in camps), mobile=sum(not c['IsVillage'] for c in camps),
               activeFishingVillages=sum(c['IsVillage'] and c['fisher'] > 0 for c in camps),
               preservationKnown=len(learned), preservationVillages=sum(c['IsVillage'] for c in learned),
               preservationFishingVillages=sum(c['IsVillage'] and c['fisher'] > 0 for c in learned),
               supportedFishingVillages=sum(c['IsVillage'] and c['fisher'] > 0 and c['potteryCoverage'] > 0 for c in learned),
               firstPreservationYear=result['first'].get('FoodPreservation'),
               maxPractice=max(c['preservationExperience'] for c in camps),
               pots=sum(c['Pots'] for c in camps), storedFood=sum(c['food'] for c in camps),
               residentFish=totals['residentFish'], fisherYears=totals['fisherYears'],
               fishPerFisherYear=totals['residentFish']/max(1e-12,totals['fisherYears']),
               offshoreFish=totals['offshoreFish'], extendedRangeFish=totals['extendedRangeFish'],
               fissions=totals['fissions'], starvationDeaths=totals['starvationDeaths'], personYears=totals['personYears'],
               planningSecondsPerTurn=result['prepareSeconds']/result['turns'], resolutionSecondsPerTurn=result['resolveSeconds']/result['turns'],
               peakGiB=result['peakWorkingSetBytes']/1024**3,
               checkpointSha256=result['checkpointSha256'], finalSha256=result['finalSha256'], resultSha256=digest(result_path),
               binarySha256=manifest['binarySha256'], liveNextFingerprint=result['liveNextFingerprint'])
    row.update({f'fishDistance{d}': value for d, value in distances.items()})
    return row, camps, turns, census


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--root', type=Path, default=Path('TestResults/FoodPreservation'))
    parser.add_argument('--output', type=Path, default=Path('Docs/Experiments/FoodPreservation-20261130'))
    args = parser.parse_args()
    runs, pairs, trajectories = [], [], []
    pooled = {'off': [], 'on': []}
    old = json.loads(Path('Docs/Experiments/SailingArchipelagos-20261129-summary.json').read_text())
    controls = {r['seed']: r for r in old['runs'] if r['sailing'] == 'on'}
    for seed in (11, 47, 1729):
        pair, histories = [], []
        for mode in ('off', 'on'):
            row, camps, turns, census = read_run(args.root, seed, mode)
            runs.append(row); pair.append(row); pooled[mode].extend(camps); histories.append(turns)
            trajectories.extend(dict(seed=seed,preservation=mode,years=c['years'],population=c['population'],
                                     villages=c['villages'],preservationKnown=sum(x['preservation'] for x in c['camps'])) for c in census)
        off, on = pair
        assert off['checkpointSha256'] == on['checkpointSha256'] == controls[seed]['checkpointSha256']
        assert off['binarySha256'] == on['binarySha256'] and off['years'] == on['years'] and off['turns'] == on['turns']
        for key in ('population','villages','mobile','residentFish','fisherYears','offshoreFish','extendedRangeFish'):
            assert off[key] == controls[seed][key], (seed, key, 'disabled compatibility')
        for a, b in zip(*histories):
            assert a['turn'] == b['turn'] and a['years'] == b['years']
            if on['firstPreservationYear'] is None or b['years'] <= on['firstPreservationYear']:
                assert a['stats'] == b['stats'], (seed, b['years'], 'pre-mastery economic divergence')
        pairs.append(dict(seed=seed,offPopulation=off['population'],onPopulation=on['population'],
                          populationPercent=100*(on['population']/off['population']-1),
                          fishPercent=100*(on['residentFish']/off['residentFish']-1)))
    groups = {'Fishing villages': lambda c: c['IsVillage'] and c['fisher']>0,
              'Agricultural villages': lambda c: c['IsVillage'] and c['cultivatedTiles']>0,
              'Mobile pastoral': lambda c: not c['IsVillage'] and c['animals']>0}
    livelihoods, civics = [], []
    for mode,camps in pooled.items():
        for name,select in groups.items():
            livelihoods.append(dict(preservation=mode,group=name,**distribution([c for c in camps if select(c)],'Population')))
        villages=[c for c in camps if c['IsVillage']]
        civics.append(dict(preservation=mode,complexity=distribution(villages,'CivicComplexity'),
                          stratification=distribution(villages,'CivicStratification'),
                          egalitarian=sum(c['CivicStratification']<=-.2 for c in villages),
                          middle=sum(-.2<c['CivicStratification']<.2 for c in villages),
                          stratified=sum(c['CivicStratification']>=.2 for c in villages)))
    summary=dict(method='Six native 80-founder Archipelagos 2000-year playthroughs. Sailing and growth-aware mobility on in both arms; only preservation differs. No grants or policy overrides.',
                 limits='Three paired seeds, descriptive only. Current livelihood groups overlap. Quartiles interpolate rank (N-1)*p. Disabled controls reproduce prior Sailing-on endpoints.',
                 runs=runs,comparisons=pairs,livelihoods=livelihoods,civics=civics)
    args.output.parent.mkdir(parents=True,exist_ok=True)
    Path(str(args.output)+'-summary.json').write_text(json.dumps(summary,indent=2)+'\n')
    for name,data in [('runs',runs),('pairs',pairs),('livelihoods',livelihoods),('trajectories',trajectories)]:
        with Path(str(args.output)+f'-{name}.csv').open('w',newline='') as stream:
            writer=csv.DictWriter(stream,list(data[0]),lineterminator='\n');writer.writeheader();writer.writerows(data)
    print(json.dumps(summary,indent=2))


if __name__ == '__main__':
    main()
