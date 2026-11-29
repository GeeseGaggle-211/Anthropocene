"""Recover measured endpoints after an audit-only validation OOM; never invent lost timings."""
import argparse
import hashlib
import json
from collections import defaultdict
from pathlib import Path

p = argparse.ArgumentParser()
p.add_argument('--directory', type=Path, required=True)
p.add_argument('--start', type=Path, required=True)
p.add_argument('--replays', type=Path, nargs=2, required=True)
p.add_argument('--failure-log', type=Path, required=True)
a = p.parse_args()

def sha(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest()

manifest = json.loads((a.directory/'manifest.json').read_text())
assert manifest['freshTribes'] == 80 and manifest['years'] == 2000
assert manifest['seeds'] == [1729] and manifest['revision'] == 'original' and manifest['arms'] == ['full']
assert 'Out of memory.' in a.failure_log.read_text()
result_path = a.directory/'seed-1729-full-result.json'
assert not result_path.exists(), 'Do not replace an existing result'
final_sha = sha(a.directory/'seed-1729-full-final.anthro')
replays = [json.loads(path.read_text()) for path in a.replays]
for r in replays:
    assert r['inputSha256'] == final_sha and r['preparePure'] and r['invariants'] and r['rejectedOrders'] == 0
for key in ('inputSha256', 'initialFingerprint', 'nextFingerprint', 'initialTurn', 'initialDays',
            'historyCount', 'population', 'survivingSocieties', 'nextTurn', 'nextDays', 'simulationAssemblySha256'):
    assert replays[0][key] == replays[1][key], key
census = [json.loads(line) for line in (a.directory/'seed-1729-full-census.jsonl').open()]
opening, endpoint = census[0], census[-1]
assert opening['years'] == 0 and opening['population'] == 1920 and len(opening['camps']) == 80
assert endpoint['years'] >= 2000 and replays[0]['population'] == endpoint['population']
founders = {c['SocietyId'] for c in opening['camps']}
assert len(founders) == 80
totals, first, turns = defaultdict(float), {}, 0
for line in (a.directory/'seed-1729-full-turns.jsonl').open():
    turn = json.loads(line)
    turns += 1
    for key, value in turn['stats'].items():
        totals[key] += value
    for key, name in [('net', 'Netmaking'), ('dairy', 'Dairying')]:
        if any(d[key] for d in turn['discoveries']):
            first.setdefault(name, turn['years'])
assert turns == replays[0]['historyCount'] == replays[0]['initialTurn']-1
assert turn['years'] == endpoint['years']
assert totals['rejectedOrders'] == 0
replay_evidence = []
for path, replay in zip(a.replays, replays):
    evidence = {k: v for k, v in replay.items() if k != 'survivingSocieties'}
    evidence['replayResultSha256'] = sha(path)
    evidence['survivingSocietyCount'] = len(replay['survivingSocieties'])
    evidence['survivingFounders'] = sorted(founders.intersection(replay['survivingSocieties']))
    replay_evidence.append(evidence)
recovery = dict(
    failure='Original two-world endpoint validation exited 134: Out of memory.',
    failureLogSha256=sha(a.failure_log),
    failureLog=a.failure_log.read_text(),
    originalLiveContinuationVerified=False,
    explanation='The 2004-year census and final save were written after endpoint census/Prepare purity and invariants passed. '
                'Two independent, one-world processes loaded that save and produced identical next-turn fingerprints. '
                'The original pre-save live comparator and phase timing totals were not persisted before the abort.',
    replays=replay_evidence)
result = dict(seed=1729, arm='full', revision='original', turns=turns, freshTribes=80, initialCamps=80,
              foundersSurviving=len(founders.intersection(replays[0]['survivingSocieties'])), width=1024, height=512,
              prepareSeconds=None, resolveSeconds=None, censusSeconds=None, peakWorkingSetBytes=None, seconds=None,
              checkpointSha256=sha(a.start), finalSha256=final_sha, first=first, totals=dict(totals), endpoint=endpoint,
              censusPure=True, saveContinuation=False, savedReplayDeterministic=True,
              validationMode='saved-endpoint-recovery', recovery=recovery)
result_path.write_text(json.dumps(result, separators=(',', ':'))+'\n')
(a.directory/'recovery.json').write_text(json.dumps(recovery, indent=2)+'\n')
print('Recovered completed native history; original live/save comparison remains unverified. Timings are null.')
