"""Reduce matched river-lake weir runs; refuse incomplete or mismatched evidence."""
import argparse
import csv
import json
from pathlib import Path

p = argparse.ArgumentParser()
p.add_argument('root', type=Path)
p.add_argument('output', type=Path)
a = p.parse_args()
rows, runs, camps = [], [], []
for seed in (11, 47, 1729):
    checkpoint = None
    for directory, arm, flag in (('control', 'control', '0'), ('final-weir', 'weir', '1')):
        folder = a.root / f'{directory}-{seed}'
        manifest = json.loads((folder / 'manifest.json').read_text())
        d = json.loads((folder / f'seed-{seed}-full-result.json').read_text())
        assert manifest['kilns'] == '1' and manifest['weirs'] == flag and manifest['freshTribes'] == 80
        assert manifest['seeds'] == [seed] and manifest['arms'] == ['full'] and manifest['revision'] == 'revised'
        assert not manifest['growthAwareMobility'] and not manifest['policyTechniques']
        assert d['censusPure'] and d['saveContinuation'] and d['totals']['rejectedOrders'] == 0
        assert d['endpoint']['years'] >= 2000 and d['initialCamps'] == 80
        checkpoint = checkpoint or d['checkpointSha256']
        assert checkpoint == d['checkpointSha256'], 'paired initial bytes differ'
        e, t = d['endpoint'], d['totals']
        row = dict(seed=seed, arm=arm, years=e['years'], turns=d['turns'],
                   population=e['population'], founders=d['foundersSurviving'], villages=e['villages'],
                   residentPopulation=sum(c['Population'] for c in e['camps']),
                   hunterGroupPopulation=e['population']-sum(c['Population'] for c in e['camps']),
                   firstWeirYear=d['first'].get('FishWeirs'),
                   campsWithKnowledge=sum(c['weirKnowledge'] for c in e['camps']),
                   campsWithWeirs=sum(bool(c['weirs']) for c in e['camps']),
                   sites=sum(len(c['weirs']) for c in e['camps']),
                   retainedCapacity=sum(s['capacity'] for c in e['camps'] for s in c['weirs']),
                   eligibleActiveGrounds=e['eligibleWeirGrounds'],
                   capacityBuilt=t['weirCapacityBuilt'], directBuilderYears=t['weirBuilderYears'],
                   wood=t['weirWood'], supportedCatch=t['weirSupportedCatch'], weirFisherYears=t['weirFisherYears'],
                   allResidentFish=t['residentFish'], allFisherYears=t['fisherYears'],
                   starvationDeaths=t['starvationDeaths'], personYears=t['personYears'],
                   starvationPer100kPersonYears=t['starvationDeaths']/t['personYears']*100000,
                   prepareSeconds=d['prepareSeconds'], resolveSeconds=d['resolveSeconds'],
                   peakWorkingSetBytes=d['peakWorkingSetBytes'])
        rows.append(row)
        for c in e.pop('camps'):
            camps.append(dict(seed=seed, arm=arm, **{k:c[k] for k in ('Id','Tile','Population','SocietyId','IsVillage','fisher','weirKnowledge')},
                              weirs=json.dumps(c['weirs'], separators=(',',':'))))
        runs.append(dict(arm=arm, manifest=manifest, result=d))
a.output.parent.mkdir(parents=True, exist_ok=True)
for suffix, data in (('',rows),('-camps',camps)):
    with a.output.with_name(a.output.name+suffix).with_suffix('.csv').open('w',newline='') as f:
        w=csv.DictWriter(f,fieldnames=data[0],lineterminator='\n');w.writeheader();w.writerows(data)
a.output.with_suffix('.json').write_text(json.dumps(dict(
    implementation='d58adecdcede43fa1d9b3eddfc40a48c62f692a0',
    baseline='c39392827642f4256ecd55c2a66d4bd3e9e9e7e4',
    control11Note='Earlier frozen binary predates adding tool replacement to weir payback. With Weirs disabled, that branch is unreachable; all other final runs use the final binary.',
    comparisons=[dict(seed=seed, identicalCumulativeReceipts=runs[i]['result']['totals']==runs[i+1]['result']['totals'],
                      populationChange=rows[i+1]['population']-rows[i]['population'],
                      starvationChange=rows[i+1]['starvationDeaths']-rows[i]['starvationDeaths'])
                 for i,seed in zip(range(0,len(rows),2),(11,47,1729))],
    rows=rows,runs=runs),indent=2)+'\n')
print(json.dumps(rows,indent=2))
