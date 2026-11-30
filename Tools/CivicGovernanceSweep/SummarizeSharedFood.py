"""Reduce matched 80-founder shared-food runs; reject incomplete evidence."""
import argparse
import csv
import json
from pathlib import Path
p=argparse.ArgumentParser()
p.add_argument('root',type=Path)
p.add_argument('control',type=Path)
p.add_argument('output',type=Path)
a=p.parse_args()
rows=[];runs=[]
for seed in (11,47,1729):
    checkpoint=None
    for arm,folder in [('control',a.control/f'final-weir-{seed}'),('fix',a.root/('fix-47' if seed==47 else 'fix-11-1729'))]:
        manifest=json.loads((folder/'manifest.json').read_text())
        d=json.loads((folder/f'seed-{seed}-full-result.json').read_text())
        assert manifest['freshTribes']==80 and manifest['kilns']==manifest['weirs']=='1'
        assert manifest.get('sharedFood','0')==('1' if arm=='fix' else '0')
        assert d['saveContinuation'] and d['censusPure'] and d['totals']['rejectedOrders']==0
        assert d['endpoint']['years']>=2000 and d['initialCamps']==80
        checkpoint=checkpoint or d['checkpointSha256']
        assert checkpoint==d['checkpointSha256']
        t=d['totals'];e=d['endpoint']
        rows.append(dict(seed=seed,arm=arm,years=e['years'],population=e['population'],founders=d['foundersSurviving'],
            starvationDeaths=t['starvationDeaths'],personYears=t['personYears'],starvationPer100kPersonYears=1e5*t['starvationDeaths']/t['personYears'],
            fissions=t['fissions'],migrants=t['migrants'],prepareSeconds=d['prepareSeconds'],resolveSeconds=d['resolveSeconds'],peakWorkingSetBytes=d['peakWorkingSetBytes']))
        e.pop('camps',None)
        runs.append(dict(manifest=manifest,result=d))
a.output.parent.mkdir(parents=True,exist_ok=True)
with a.output.with_suffix('.csv').open('w',newline='') as f:
    w=csv.DictWriter(f,fieldnames=rows[0],lineterminator='\n');w.writeheader();w.writerows(rows)
a.output.with_suffix('.json').write_text(json.dumps(dict(rows=rows,runs=runs),indent=2)+'\n')
print(json.dumps(rows,indent=2))
