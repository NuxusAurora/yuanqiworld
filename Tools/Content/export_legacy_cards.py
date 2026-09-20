"""Export presentation-only cards from a read-only legacy Unity snapshot."""
import argparse
import hashlib
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def scalar(text, key):
    match = re.search(r'^  ' + re.escape(key) + r': *(.*(?:\n    .*)*)', text, re.M)
    if not match:
        raise ValueError(f'Missing field: {key}')
    value = match[1].strip()
    value = re.sub(r'\\\n\s+', '', value)
    value = re.sub(r'\n\s+', ' ', value)
    return json.loads(value) if value.startswith('"') else value


def export(legacy):
    skills = legacy / 'Assets/Game/Data/Skills'
    grouping = legacy / 'Assets/Game/UI/Battle/ClassicSkillPresentation.cs'
    ids = legacy / 'Assets/Game/Battle/Skills/SkillId.cs'
    groups = {}
    for cases, group in re.findall(r'((?:\s*case SkillId\.\w+:)+)\s*return SkillUiGroup\.(\w+);', grouping.read_text(encoding='utf-8')):
        for name in re.findall(r'SkillId\.(\w+)', cases):
            groups[name] = group
    entries = re.findall(r'(\w+)\s*=\s*(\d+)', ids.read_text(encoding='utf-8'))
    mapping = {'Foundation': 0, 'Firepower': 1, 'Dragon': 1, 'Element': 2, 'Tactics': 3, 'SpecialWeapon': 3}
    cards, sources = [], {}
    for name, number in entries:
        path = skills / f'{name}.asset'
        data = path.read_text(encoding='utf-8')
        def integer(key):
            return int(scalar(data, key))
        def value(prefix):
            if not integer(prefix + 'Specified'): return '未定'
            if integer(prefix + 'Infinite'): return '∞'
            lo, hi = integer(prefix + 'Minimum'), integer(prefix + 'Maximum')
            return str(lo) if lo == hi else f'{lo}–{hi}'
        if integer('id') != int(number): raise ValueError(f'ID mismatch: {name}')
        cards.append(dict(id=name, legacyId=int(number), title=scalar(data, 'displayName'),
            category=2 if name in ('Light', 'Dark', 'Trap') else mapping[groups[name]],
            legacyGroup=groups[name], cost=integer('energyCost'), gain=integer('energyGain'),
            attack=value('attack'), defense=value('defense'),
            description=scalar(data, 'description'), notes=scalar(data, 'unresolvedNotes'),
            self=bool(integer('canTargetSelf')), others=bool(integer('canTargetOthers')),
            empty=bool(integer('canTargetEmpty')), interval=integer('roundInterval'),
            firstRound=integer('firstAvailableRound')))
        sources[path.relative_to(legacy).as_posix()] = hashlib.sha256(path.read_bytes()).hexdigest()
    for path in (grouping, ids):
        sources[path.relative_to(legacy).as_posix()] = hashlib.sha256(path.read_bytes()).hexdigest()
    if len(cards) != 43 or len({c['id'] for c in cards}) != 43:
        raise ValueError('Review changed legacy catalog before exporting.')
    destination = ROOT / 'Unity/Assets/Resources/BattleSkillCards.json'
    destination.write_text(json.dumps({'cards': cards}, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    provenance = ROOT / 'Reference/BATTLE_CARDS_SNAPSHOT.json'
    provenance.write_text(json.dumps({'source': str(legacy), 'access': 'read-only current disk snapshot',
        'decision': 'PORT display fields; ADAPT user-confirmed grouping; no resolution import',
        'source_sha256': sources}, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(f'Exported {len(cards)} cards: ' + str([sum(c['category'] == g for c in cards) for g in range(5)]))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('legacy', type=Path)
    export(parser.parse_args().legacy.resolve())
