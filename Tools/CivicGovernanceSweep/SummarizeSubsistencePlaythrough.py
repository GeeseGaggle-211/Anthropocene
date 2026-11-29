"""Summarize native playthrough receipts; never substitutes forecast output for harvest."""
import argparse, csv, hashlib, json, os
from collections import defaultdict
from pathlib import Path
os.environ.setdefault('MPLCONFIGDIR','/tmp/anthropocene-matplotlib')
os.environ.setdefault('XDG_CACHE_HOME','/tmp/anthropocene-cache')
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt

parser=argparse.ArgumentParser()
parser.add_argument('directories',nargs='+',type=Path)
parser.add_argument('--output',type=Path,default=Path('TestResults/SubsistenceNative/report'))
parser.add_argument('--require-runs',type=int,default=0)
a=parser.parse_args();a.output.mkdir(parents=True,exist_ok=True)
old=json.loads(Path('Docs/Experiments/CivicCooperation-20261128-summary.json').read_text())
previous={r['seed']:r for r in old['runs'] if r['variant']=='cooperation'}
runs=[]; trajectories=[]; manifests=[]; original_camps=[]
for directory in a.directories:
 manifests.append(json.loads((directory/'manifest.json').read_text()))
 for path in sorted(directory.glob('*-result.json')):
  v=json.loads(path.read_text()); seed,arm=v['seed'],v['arm']; e=v['endpoint']; camps=e['camps']
  assert v['totals']['rejectedOrders']==0,(seed,arm,'rejected orders invalidate the intervention')
  visitors=set();net_users=set();dairy_users=set();net_equipped=0;net_fish=0; net_years=0
  first_net={};first_dairy={}; shared_fish=set();shared_pasture=set(); observed_pairs=set()
  for line in path.with_name(f'seed-{seed}-{arm}-turns.jsonl').open():
   r=json.loads(line)
   for f in r['fish']:
    if f.get('net') and f['covered']>0:net_users.add(f['CampId']);net_equipped+=f['covered'];net_fish+=f['realized'];net_years+=f['work']
   for h in r['managed']:
    if h['DairyFood']>0:dairy_users.add(h['Camp'])
   for d in r.get('discoveries',[]):
    if d['net']:first_net.setdefault(d['Id'],r['years'])
    if d['dairy']:first_dairy.setdefault(d['Id'],r['years'])
   bysite=defaultdict(set)
   for f in r['flows']:
    if f['Requested']>0:bysite[(f['Tile'],f['Resource'])].add(f['Visitor'])
    if f['Claimant']>=0 and f['Visitor']!=f['Claimant'] and f['Realized']>0:visitors.add((f['Claimant'],f['Visitor'],f['Resource']))
    if f['Detected'] and f['Excess']>1e-8:observed_pairs.add((f['Claimant'],f['Visitor'],f['Resource']))
   for (tile,resource),actors in bysite.items():
    if len(actors)>1:(shared_fish if resource==0 else shared_pasture).add(tile)
  ep={k:val for k,val in e.items() if k!='camps'}
  ep.update(netKnown=sum(c['netmaking'] for c in camps),dairyKnown=sum(c['dairying'] for c in camps),
   watercraftCamps=sum(c['watercraft'] for c in camps),fishingCamps=sum(c['fisher']>0 for c in camps),herdOwners=sum(c['animals']>0 for c in camps),
   dairyEligibleOwners=sum(c['eligibleDairyAnimals']>0 for c in camps),animals=sum(c['animals'] for c in camps),
   fishers=sum(c['fisher'] for c in camps),herders=sum(c['herder'] for c in camps),
   mixedAgriculturalFishers=sum(c['agriculture'] and c['fisher']>0 for c in camps),mixedAgriculturalHerders=sum(c['agriculture'] and c['animals']>0 for c in camps),
   foodReserves=sum(c['food'] for c in camps),meanFishReservation=sum(c['FishHomePercent'] for c in camps)/max(1,len(camps)),
   meanPastureReservation=sum(c['PastureHomePercent'] for c in camps)/max(1,len(camps)))
  if arm=='prior':
   prior=previous[seed]; pc={c['id']:c for c in prior['villages']}; current={c['Id']:c for c in camps if c['IsVillage']}
   assert ep['population']==prior['population'],(seed,'prior population mismatch')
   assert set(pc)==set(current),(seed,'prior village identities mismatch')
   for cid,c in current.items():
    assert c['Population']==pc[cid]['population'],(seed,cid,'population mismatch')
    assert abs(c['CivicStratification']-pc[cid]['stratification'])<1e-10,(seed,cid,'stratification mismatch')
   v['priorPublishedCensusParity']=True
  item={k:v[k] for k in ('seed','arm','turns','checkpointSha256','finalSha256','first','totals','seconds','censusPure','saveContinuation')}
  item.update(endpoint=ep,priorPublishedCensusParity=v.get('priorPublishedCensusParity'),
   actualNetUsers=sorted(net_users),actualDairyUsers=sorted(dairy_users),netEquippedYears=net_equipped,netEquippedCatch=net_fish,netEquippedAssignedYears=net_years,
   visitorRelationships=[list(x) for x in sorted(visitors)],observedBreachRelationships=[list(x) for x in sorted(observed_pairs)],
   sharedFishTiles=sorted(shared_fish),sharedPastureTiles=sorted(shared_pasture),firstNetByCamp=first_net,firstDairyByCamp=first_dairy,
   rawReceiptSha256=hashlib.sha256(path.with_name(f'seed-{seed}-{arm}-turns.jsonl').read_bytes()).hexdigest())
  original_camps.extend(dict(seed=seed,arm=arm,**c) for c in camps if c['original'])
  runs.append(item)
  for line in path.with_name(f'seed-{seed}-{arm}-census.jsonl').open():
   c=json.loads(line);cc=c['camps'];trajectories.append(dict(seed=seed,arm=arm,years=c['years'],population=c['population'],villages=c['villages'],
     aquaticStock=c['aquaticStock'],landBiomass=c.get('landBiomass'),grievances=c['grievances'],
     netKnown=sum(x['netmaking'] for x in cc),dairyKnown=sum(x['dairying'] for x in cc),animals=sum(x['animals'] for x in cc)))
assert len(runs)>=a.require_runs,(len(runs),a.require_runs)
assert len({(r['seed'],r['arm']) for r in runs})==len(runs),'duplicate run'
for seed in set(r['seed'] for r in runs):
 assert len({r['checkpointSha256'] for r in runs if r['seed']==seed})==1,'unmatched checkpoint'
aggregate={}
for arm in sorted(set(r['arm'] for r in runs)):
 rr=[r for r in runs if r['arm']==arm];tt={k:sum(r['totals'][k] for r in rr) for k in rr[0]['totals']}
 ee={k:sum(r['endpoint'][k] for r in rr) for k in ('population','villages','aquaticStock','landBiomass','grievances','netKnown','dairyKnown','animals','fishers','herders','mixedAgriculturalFishers','mixedAgriculturalHerders','herdOwners','dairyEligibleOwners','foodReserves')}
 aggregate[arm]=dict(seeds=[r['seed'] for r in rr],totals=tt,endpoint=ee,actualNetUsers=sum(len(r['actualNetUsers']) for r in rr),actualDairyUsers=sum(len(r['actualDairyUsers']) for r in rr),
  fishPerFisherYear=tt['residentFish']/tt['fisherYears'] if tt['fisherYears'] else None,animalFoodPerHerderYear=tt['animalFood']/tt['herderYears'] if tt['herderYears'] else None)
summary=dict(method=manifests,scope='Native 2000-year AI continuations; matched inherited histories with only feature flags or explicit policy orders changed. Not analytical sweeps or fixed-workforce fixtures.',
 definitions={'forage':'all herds, including wild; managedForage isolates managed-herd receipts','animalFood':'single renewable living-animal receipt, includes dairyFood','visitor':'claims-enabled arms only; disabled arms do not record political visitor classifications','netEquippedCatch':'entire realized catch in plans with positive net-covered work; includes uncovered share, not a causal net-only yield','originalCampEndpoints':'Only checkpoint IDs matched across divergent worlds; daughter numeric IDs are not matched','baselineParity':'Published PR53 per-village population/stratification and village identities, not byte-identical historic saves'},aggregate=aggregate,runs=runs)
(a.output/'summary.json').write_text(json.dumps(summary,indent=2)+'\n')
with (a.output/'original-camps.csv').open('w') as f:
 writer=csv.DictWriter(f,fieldnames=list(original_camps[0]));writer.writeheader();writer.writerows(original_camps)
with (a.output/'trajectories.csv').open('w') as f:
 writer=csv.DictWriter(f,fieldnames=list(trajectories[0]));writer.writeheader();writer.writerows(trajectories)
for arm,v in aggregate.items():
 print(arm,'seeds',v['seeds'],'pop',v['endpoint']['population'],'fish',round(v['totals']['residentFish']),'dairy',round(v['totals']['dairyFood']),
  'net users',v['actualNetUsers'],'dairy users',v['actualDairyUsers'],'visitor fish/forage',round(v['totals']['visitorFish']),round(v['totals']['visitorForage']),
  'food/fisher-year',v['fishPerFisherYear'],'animal food/herder-year',v['animalFoodPerHerderYear'])
# Main matched cohort only, aggregated by census index (identical calendar boundaries).
main=[x for x in ('prior','fishing','claims','net','dairy','full') if x in aggregate]
fig,axes=plt.subplots(2,2,figsize=(12,8),constrained_layout=True)
colors={'prior':'#777777','fishing':'#6699aa','claims':'#d88b22','net':'#287cb8','dairy':'#8a55b0','full':'#20834c'}
for arm in main:
 rr=[r for r in trajectories if r['arm']==arm];buckets=defaultdict(list)
 for r in rr:buckets[round(r['years'],5)].append(r)
 times=sorted(buckets)
 for ax,key,title in ((axes[0,0],'population','Population'),(axes[0,1],'animals','Domestic animal units'),(axes[1,0],'netKnown','Villages/camps knowing Netmaking'),(axes[1,1],'dairyKnown','Villages/camps knowing Dairying')):
  ax.plot(times,[sum(r[key] for r in buckets[t]) for t in times],label=arm,color=colors[arm]);ax.set_title(title);ax.set_xlabel('Years after feature activation');ax.grid(alpha=.2)
axes[0,0].legend(ncol=2,fontsize=9)
fig.suptitle('Native playthroughs: matched histories, ordinary AI decisions',fontsize=14)
fig.savefig(a.output/'native-trajectories.svg');fig.savefig(a.output/'native-trajectories.png',dpi=160);plt.close(fig)
svg=a.output/'native-trajectories.svg'
svg.write_text('\n'.join(line.rstrip() for line in svg.read_text().splitlines())+'\n')
