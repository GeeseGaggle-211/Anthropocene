#!/usr/bin/env python3
"""Compare complete, matched native Sailing playthroughs above PR54."""
import argparse
import csv
import hashlib
import json
import math
from pathlib import Path


def digest(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def quantile(values, p):
    if not values:
        return None
    ordered = sorted(values)
    rank = (len(ordered) - 1) * p
    lo, hi = math.floor(rank), math.ceil(rank)
    return ordered[lo] + (ordered[hi] - ordered[lo]) * (rank - lo)


def distribution(camps, field):
    values = [c[field] for c in camps]
    return dict(n=len(values), p25=quantile(values, .25), median=quantile(values, .5),
                p75=quantile(values, .75), total=sum(values))


def summarize(root, seed, mode, shape='Continents'):
    directory = root / mode / f'seed-{seed}'
    stem = directory / f'seed-{seed}-full'
    result_path = Path(str(stem) + '-result.json')
    result = json.loads(result_path.read_text())
    manifest = json.loads((directory / 'manifest.json').read_text())
    turns = [json.loads(s) for s in Path(str(stem) + '-turns.jsonl').read_text().splitlines()]
    censuses = [json.loads(s) for s in Path(str(stem) + '-census.jsonl').read_text().splitlines()]
    assert result['saveContinuation'] and result['censusPure']
    assert manifest.get('shape', 'Continents') == result.get('shape', 'Continents') == shape
    assert result['freshTribes'] == result['initialCamps'] == 80
    assert 0 <= result['foundersSurviving'] <= 80
    assert result['totals']['rejectedOrders'] == 0
    assert manifest['growthAwareMobility'] and manifest['sailing'] == (mode == 'on')
    assert len(turns) == result['turns'] and censuses[0]['population'] == 1920
    assert all(c['closeVillagePairs'] == 0 for c in censuses)
    for key, total in result['totals'].items():
        actual = sum(t['stats'].get(key, 0) for t in turns)
        assert abs(actual - total) < 1e-8 * max(1, abs(total)), (seed, mode, key)
    offshore_users, sailing_users, fishing_users = set(), set(), set()
    catch_by_distance = {d: 0.0 for d in range(1, 6)}
    for turn in turns:
        for fish in turn['fish']:
            if fish['realized'] > 0:
                fishing_users.add(fish['CampId'])
            if fish['sailing'] and fish['realized'] > 0:
                sailing_users.add(fish['CampId'])
            assert len(fish['grounds']) <= 3
            assert sum(g['Offshore'] for g in fish['grounds']) <= 1
            for ground in fish['grounds']:
                if not fish['sailing']:
                    assert not ground['Offshore'] and ground['Distance'] <= 3
                assert ground['Distance'] <= 5
                catch_by_distance[ground['Distance']] += ground['realized']
                if ground['Offshore'] and ground['realized'] > 0:
                    offshore_users.add(fish['CampId'])
        for receipt in turn['flows']:
            # Ordinary AI does not deliberately breach the configured access.
            tolerance = 1e-8 * max(1, receipt['Requested'])
            assert receipt['Realized'] <= receipt['Authorized'] + tolerance
            assert receipt['Authorized'] <= receipt['Requested'] + tolerance
    camps = result['endpoint']['camps']
    last_fishers = {f['CampId'] for f in turns[-1]['fish'] if f['realized'] > 0}
    if mode == 'off':
        assert not any(c['sailing'] for c in camps)
        assert result['totals']['offshoreFish'] == result['totals']['extendedRangeFish'] == 0
    row = dict(seed=seed, sailing=mode, turns=result['turns'], years=result['endpoint']['years'],
               population=result['endpoint']['population'], foundersSurviving=result['foundersSurviving'], villages=sum(c['IsVillage'] for c in camps),
               mobile=sum(not c['IsVillage'] for c in camps),
               villagePopulation=sum(c['Population'] for c in camps if c['IsVillage']),
               mobilePopulation=sum(c['Population'] for c in camps if not c['IsVillage']),
               netmakingKnown=sum(c['netmaking'] for c in camps), dairyingKnown=sum(c['dairying'] for c in camps),
               sailingKnown=sum(c['sailing'] for c in camps), sailingUsers=len(sailing_users),
               offshoreUsers=len(offshore_users), firstSailingYear=result['first'].get('Sailing'),
               activeFishingCamps=sum(c['fisher'] > 0 for c in camps),
               activeFishingVillages=sum(c['fisher'] > 0 and c['IsVillage'] for c in camps),
               activeFishingMobile=sum(c['fisher'] > 0 and not c['IsVillage'] for c in camps),
               lastTurnHarvestingVillages=sum(c['Id'] in last_fishers and c['IsVillage'] for c in camps),
               fishingVillageResidents=sum(c['Population'] for c in camps if c['fisher'] > 0 and c['IsVillage']),
               peakCensusFishingVillages=max(sum(c['fisher'] > 0 and c['IsVillage'] for c in census['camps']) for census in censuses),
               peakCensusFishingSettlements=max(sum(c['fisher'] > 0 for c in census['camps']) for census in censuses),
               watercraftKnown=sum(c['watercraft'] for c in camps), fishingUsers=len(fishing_users),
               planningSecondsPerTurn=result['prepareSeconds'] / result['turns'],
               resolutionSecondsPerTurn=result['resolveSeconds'] / result['turns'],
               peakGiB=result['peakWorkingSetBytes'] / 1024**3,
               checkpointSha256=result['checkpointSha256'], finalSha256=result['finalSha256'],
               binarySha256=manifest['binarySha256'], resultSha256=digest(result_path),
               liveNextFingerprint=result['liveNextFingerprint'], saveContinuation=True)
    for key in ('residentFish', 'offshoreFish', 'extendedRangeFish', 'sailingCampFish', 'fisherYears',
                'fissions', 'mobileMoves', 'starvationDeaths', 'personYears', 'visitorFish', 'visitorForage',
                'gearMade', 'gearFiber', 'gearCraftYears', 'dairyFood'):
        row[key] = result['totals'][key]
    row['fishPerFisherYear'] = row['residentFish'] / max(1e-12, row['fisherYears'])
    assert abs(sum(catch_by_distance.values()) - row['residentFish']) < 1e-8 * max(1, row['residentFish'])
    row.update({f'fishDistance{d}': value for d, value in catch_by_distance.items()})
    return row, camps, censuses, turns


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--root', type=Path, default=Path('TestResults/SailingIntegration'))
    parser.add_argument('--output', type=Path, default=Path('Docs/Experiments/SailingIntegration-20261129'))
    parser.add_argument('--plot', action='store_true')
    parser.add_argument('--shape', choices=('Continents', 'Archipelagos', 'Pangaea'), default='Continents')
    args = parser.parse_args()
    rows, trajectories, pooled = [], [], {'off': [], 'on': []}
    pairs = []
    prior = None
    if args.shape == 'Continents':
        previous = json.loads(Path('Docs/Experiments/CampGrowthMobility-20261129-summary.json').read_text())
        prior = {r['seed']: r for r in previous['runs'] if r['arm'] == 'candidate'}
    for seed in (11, 47, 1729):
        pair, histories = [], []
        for mode in ('off', 'on'):
            row, camps, censuses, turns = summarize(args.root, seed, mode, args.shape)
            rows.append(row); pair.append(row); histories.append(turns); pooled[mode].extend(camps)
            trajectories.extend(dict(seed=seed, sailing=mode, years=c['years'], population=c['population'],
                                     villages=c['villages'], mobile=c['mobileCamps'],
                                     activeFishingVillages=sum(x['fisher'] > 0 and x['IsVillage'] for x in c['camps']),
                                     activeFishingSettlements=sum(x['fisher'] > 0 for x in c['camps']),
                                     sailingKnown=sum(x['sailing'] for x in c['camps'])) for c in censuses)
        off, on = pair
        assert off['checkpointSha256'] == on['checkpointSha256']
        if prior is not None:
            assert off['checkpointSha256'] == prior[seed]['checkpointSha256']
        assert off['binarySha256'] == on['binarySha256']
        assert off['turns'] == on['turns'] and off['years'] == on['years']
        # Enabling progression must not alter economic outcomes before first mastery.
        for a, b in zip(*histories):
            assert a['turn'] == b['turn'] and a['years'] == b['years']
            if on['firstSailingYear'] is None or b['years'] <= on['firstSailingYear']:
                assert a['stats'] == b['stats'], (seed, b['years'], 'pre-mastery divergence')
        pair_summary = dict(seed=seed, integratedOffPopulation=off['population'], sailingOnPopulation=on['population'],
                            sailingPopulationPercent=100 * (on['population']/off['population'] - 1))
        if prior is not None:
            pair_summary.update(priorPR54Population=prior[seed]['population'],
                                otherPR47ChangesPercent=100 * (off['population']/prior[seed]['population'] - 1))
        pairs.append(pair_summary)
    livelihoods, civics = [], []
    groups = {
        'Fishing (active Fishers)': lambda c: c['fisher'] > 0,
        'Fishing villages': lambda c: c['fisher'] > 0 and c['IsVillage'],
        'Fishing mobile camps': lambda c: c['fisher'] > 0 and not c['IsVillage'],
        'Agriculture (fields)': lambda c: c['cultivatedTiles'] > 0,
        'Agricultural villages': lambda c: c['cultivatedTiles'] > 0 and c['IsVillage'],
        'Agricultural mobile camps': lambda c: c['cultivatedTiles'] > 0 and not c['IsVillage'],
        'Mobile pastoral (live herds)': lambda c: c['animals'] > 0 and not c['IsVillage'],
    }
    for mode, camps in pooled.items():
        for label, select in groups.items():
            livelihoods.append(dict(sailing=mode, group=label, **distribution([c for c in camps if select(c)], 'Population')))
        for label, select in {'villages': lambda c: c['IsVillage'], 'mobile': lambda c: not c['IsVillage']}.items():
            group = [c for c in camps if select(c)]
            civics.append(dict(sailing=mode, group=label, n=len(group),
                complexity=distribution(group, 'CivicComplexity'), stratification=distribution(group, 'CivicStratification'),
                egalitarian=sum(c['CivicStratification'] <= -.2 for c in group),
                middle=sum(-.2 < c['CivicStratification'] < .2 for c in group),
                stratified=sum(c['CivicStratification'] >= .2 for c in group),
                populationWeightedStratification=sum(c['Population'] * c['CivicStratification'] for c in group)/sum(c['Population'] for c in group)))
    summary = dict(shape=args.shape, method=f'Six matched native 80-founder Standard {args.shape} playthroughs; 2000 years; no grants or policy overrides. Growth-aware mobility on in both arms. Same integrated executable, only Sailing flag differs.',
                   limits='Three seeds are descriptive balance evidence, not a statistically established universal effect. Livelihood groups overlap; residents exclude detached hunters. Quartiles interpolate rank (N-1)*p. Civic bands use -0.2/+0.2 as descriptive boundaries, not government types.',
                   runs=rows, comparisons=pairs, livelihoods=livelihoods, civics=civics)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    Path(str(args.output)+'-summary.json').write_text(json.dumps(summary, indent=2)+'\n')
    for name, data in (('runs', rows), ('pairs', pairs), ('livelihoods', livelihoods), ('trajectories', trajectories)):
        with Path(str(args.output)+f'-{name}.csv').open('w', newline='') as stream:
            writer = csv.DictWriter(stream, list(data[0]), lineterminator='\n')
            writer.writeheader(); writer.writerows(data)
    if args.plot:
        import os
        os.environ.setdefault('MPLCONFIGDIR', '/tmp/sailing-matplotlib')
        os.environ.setdefault('XDG_CACHE_HOME', '/tmp/sailing-font-cache')
        Path(os.environ['XDG_CACHE_HOME']).mkdir(parents=True, exist_ok=True)
        import matplotlib
        matplotlib.use('Agg')
        import matplotlib.pyplot as plt
        plt.rcParams['svg.hashsalt'] = 'sailing-integration'
        fig, axes = plt.subplots(2, 3, figsize=(12, 6.3), sharex=True)
        differences = []
        for column, seed in enumerate((11, 47, 1729)):
            ax = axes[0, column]
            for mode, color in (('off', '#757b87'), ('on', '#12806a')):
                points = [r for r in trajectories if r['seed'] == seed and r['sailing'] == mode]
                ax.plot([r['years'] for r in points], [r['population']/1000 for r in points], color=color, label='Sailing '+mode)
            ax.set_title(f'Seed {seed}'); ax.grid(alpha=.2)
            off = [r for r in trajectories if r['seed'] == seed and r['sailing'] == 'off']
            on = [r for r in trajectories if r['seed'] == seed and r['sailing'] == 'on']
            assert [r['years'] for r in off] == [r['years'] for r in on]
            delta = [100*(b['population']/a['population']-1) for a, b in zip(off, on)]
            differences.extend(delta)
            ax = axes[1, column]
            ax.plot([r['years'] for r in off], delta, color='#12806a')
            ax.axhline(0, color='#757b87', linewidth=.8)
            ax.set_xlabel('Simulated years'); ax.grid(alpha=.2)
        for ax in axes[1]:
            ax.set_ylim(min(-.25, min(differences)-.25), max(.25, max(differences)+.25))
        axes[0, 0].set_ylabel('People (thousands)')
        axes[1, 0].set_ylabel('Population change from control (%)')
        fig.legend(*axes[0, 0].get_legend_handles_labels(), loc='upper center', ncol=2, frameon=False)
        fig.tight_layout(rect=(0, 0, 1, .88))
        path = Path(str(args.output)+'-trajectories.svg'); fig.savefig(path, metadata={'Date': None})
        path.write_text('\n'.join(line.rstrip() for line in path.read_text().splitlines())+'\n')
        fig.savefig(args.root/'trajectories.png', dpi=140); plt.close(fig)
    print(json.dumps(dict(comparisons=pairs, livelihoods=livelihoods, civics=civics), indent=2))


if __name__ == '__main__':
    main()
