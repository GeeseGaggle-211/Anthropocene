#!/usr/bin/env python3
"""Summarize cooperation versus feedback-only native playthroughs."""
import collections,json,os
from pathlib import Path
os.environ.setdefault('MPLCONFIGDIR','/tmp/anthropocene-matplotlib')
os.environ.setdefault('XDG_CACHE_HOME','/tmp/anthropocene-cache')
import numpy as np
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
out=Path('TestResults/CivicCooperation/report')
runs=json.loads((out/'evidence.json').read_text())
assert len(runs)==10 and all(r['result']['saveContinuation'] and r['result']['censusPure'] for r in runs)
summary={}
for variant in ['feedback','cooperation']:
 rs=[r for r in runs if r['variant']==variant];vs=[v for r in rs for v in r['villages']]
 social=collections.defaultdict(collections.Counter)
 for r in rs:
  for group,stats in r['social'].items():social[group].update(stats)
 summary[variant]={k:sum(r[k] for r in rs) for k in ['population','tradeCount','mutualFull','migrationEvents','migrants','fissions']}
 summary[variant].update(villages=len(vs),groups=dict(collections.Counter(v['group'] for v in vs)),
   focus=dict(collections.Counter(v['focus'] for v in vs)),immigration=dict(collections.Counter(v['immigration'] for v in vs)),
   accounting=sum(v['accounting'] for v in vs),irrigationUsers=sum(v['irrigating'] for v in vs),
   quartiles=np.quantile([v['population'] for v in vs],[.25,.5,.75]).tolist(),
   meanP=float(np.mean([v['stratification'] for v in vs])),meanAbsP=float(np.mean([abs(v['stratification']) for v in vs])),
   meaningfulCooperation=sum(v['reinforcement']>1e-6 for v in vs),meanReinforcement=float(np.mean([v['reinforcement'] for v in vs])),
   social={g:{**s,'tradeParticipationsPer1000SettlementYears':s['Trades']/max(1,s['TradeSettlementYears'])*1000,
     'arrivalsPer1000PersonYears':s['Arrivals']/max(1,s['PersonYears'])*1000,'departuresPer1000PersonYears':s['Departures']/max(1,s['PersonYears'])*1000} for g,s in social.items()})
result=dict(summary=summary,runs=runs,zeroFeatureReplay=json.loads(Path('TestResults/CivicCooperation/control/seed-11-annual-result.json').read_text()),
 definitions=dict(scope='Five paired annual-food worlds, feedback strength .20, cooperation flag false versus true, from civic activation through year 2002.89',
 trade='Settled exchange records. Full mutual means fully delivered and positive planned gains for both parties, not measured realized welfare.',
 migration='Gross people moved; repeat movements count. Fission excluded. Rates use integrated person-years.',
 groups='Incipient C<=.05, otherwise egalitarian P<-.25, stratified P>.25, mixed between. Trade classified before civic update, migration after.',
 quartiles='Unweighted endpoint village populations; linear interpolation',
 cooperation='Partner dependence/diversity is a bounded local proxy, not whole-network brokerage. Relocation credit uses next-turn survival/nutrition, not individual migrant outcomes.'))
(out/'summary.json').write_text(json.dumps(result,indent=2)+'\n')
plt.rcParams.update({'font.family':'DejaVu Sans','axes.spines.top':False,'axes.spines.right':False,'figure.facecolor':'#fafbf9','axes.facecolor':'#fafbf9'})
fig,axs=plt.subplots(2,2,figsize=(12,8),constrained_layout=True)
colors={'feedback':'#947050','cooperation':'#087f8c'}
seeds=sorted({r['seed'] for r in runs})
for i,variant in enumerate(colors):
 vs=[v for r in runs if r['variant']==variant for v in r['villages']]
 axs[0,0].scatter([v['stratification'] for v in vs],[v['complexity'] for v in vs],s=[10+v['population']/70 for v in vs],alpha=.5,label=variant,color=colors[variant])
 groups=['egalitarian','mixed','stratified']
 bars=axs[0,1].bar(np.arange(3)+(i-.5)*.35,[summary[variant]['groups'].get(g,0) for g in groups],width=.35,color=colors[variant],label=variant)
 axs[0,1].bar_label(bars,padding=2)
 rs=sorted([r for r in runs if r['variant']==variant],key=lambda r:r['seed'])
 axs[1,0].bar(np.arange(5)+(i-.5)*.35,[r['tradeCount'] for r in rs],width=.35,label=variant,color=colors[variant])
 axs[1,1].bar(np.arange(5)+(i-.5)*.35,[r['migrants']/1000 for r in rs],width=.35,label=variant,color=colors[variant])
axs[0,0].set(title='Final civic coordinates',xlabel='Stratification P',ylabel='Complexity C',xlim=(-1,1),ylim=(-.02,1.04))
axs[0,1].set(title='Final village civic types',xticks=np.arange(3),xticklabels=groups,ylabel='Villages')
axs[1,0].set(title='Settled exchanges over 2,000 years',xticks=np.arange(5),xticklabels=seeds,xlabel='Seed',ylabel='Trades')
axs[1,1].set(title='People moved, including repeat movements',xticks=np.arange(5),xticklabels=seeds,xlabel='Seed',ylabel='People (thousands)')
for ax in axs.flat:ax.legend(fontsize=8)
fig.suptitle('Cooperative institutions • five matched native playthroughs',fontsize=15)
fig.savefig(out/'civic-cooperation.png',dpi=180);plt.close(fig)
print(json.dumps(summary,indent=2))
