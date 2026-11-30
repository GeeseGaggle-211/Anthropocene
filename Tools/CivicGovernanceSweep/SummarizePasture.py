"""Reduce matched 80-founder seasonal-pasture runs; reject incomplete evidence."""
import argparse,csv,json,statistics
from pathlib import Path
p=argparse.ArgumentParser();p.add_argument('root',type=Path);p.add_argument('control',type=Path);p.add_argument('output',type=Path);a=p.parse_args()
rows=[];runs=[]
for seed in (11,47,1729):
    checkpoint=None
    for arm,folder in [('home',a.root/'control-47' if seed==47 else a.control/'fix-11-1729'),('pasture',a.root/('final-pasture-47' if seed==47 else 'final-pasture-11-1729'))]:
        m=json.loads((folder/'manifest.json').read_text());d=json.loads((folder/f'seed-{seed}-full-result.json').read_text());t=d['totals'];e=d['endpoint']
        assert m['freshTribes']==80 and m['sharedFood']=='1' and m.get('pastures','0')==('1' if arm=='pasture' else '0')
        assert d['saveContinuation'] and d['censusPure'] and t['rejectedOrders']==0 and e['years']>=2000
        checkpoint=checkpoint or d['checkpointSha256'];assert checkpoint==d['checkpointSha256']
        row=dict(seed=seed,arm=arm,population=e['population'],founders=d['foundersSurviving'],personYears=t['personYears'],starvationDeaths=t['starvationDeaths'],starvationPer100kPersonYears=1e5*t['starvationDeaths']/t['personYears'])
        for key in ('pastureTrips','pastureAgreements','pastureRefusals','pastureForage','pastureContractedForage','pasturePayment','pastureTravelYears','pastureAwayHerderYears','animalFood','dairyFood','herdStarvationDeaths','herderYears'):row[key]=t.get(key,0)
        rows.append(row);e.pop('camps',None);runs.append(dict(manifest=m,result=d))
old=json.loads((a.control/'fix-47'/'seed-47-full-result.json').read_text());fresh=runs[2]['result']
for key in old['totals']:assert old['totals'][key]==fresh['totals'][key],key
assert old['endpoint']['population']==fresh['endpoint']['population']
with a.output.with_suffix('.csv').open('w',newline='') as f:
    writer=csv.DictWriter(f,fieldnames=rows[0]);writer.writeheader();writer.writerows(rows)
a.output.with_suffix('.json').write_text(json.dumps(dict(rows=rows,runs=runs,disabledSeed47MatchesPublishedFix=True),indent=2)+'\n')
for r in rows:print(r)
