"""Manual fixes per location: geo/overrides/<id>.yaml (LOCATIONS_PLAN.md section 7, "Overrides").

Each entry: kind (building | road | tree | point), id and/or at [east, north], one of set {...} | delete: true | add {...},
and a reason and a source, both required. An entry is matched by id first; if the id is gone, by position (the nearest
feature of that kind within 5 m). Entries that match nothing are reported by `orphans()`, never dropped silently.
"""
import math
import os

import yaml

from . import config

REMATCH_M = 5.0


class OverrideError(Exception):
    pass


class Overrides:
    def __init__(self, entries=None):
        self.entries = entries or []
        for i, e in enumerate(self.entries):
            if not str(e.get('reason', '')).strip() or not str(e.get('source', '')).strip():
                raise OverrideError('override %d (%s): a reason and a source are required' % (i + 1, e.get('id') or e.get('at')))
            if e.get('kind') not in ('building', 'road', 'tree', 'point'):
                raise OverrideError('override %d: unknown kind %r' % (i + 1, e.get('kind')))
            if sum(1 for k in ('set', 'delete', 'add') if e.get(k)) != 1:
                raise OverrideError('override %d (%s): exactly one of set, delete, add' % (i + 1, e.get('id') or e.get('at')))
            e['_used'] = False

    def apply(self, kind, items, pos_of):
        """Returns the items with deletions removed, additions appended and `override` (the `set` dict) attached.
        pos_of(item) -> (east, north) is used to re-match an entry whose id no longer exists."""
        mine = [e for e in self.entries if e['kind'] == kind]
        by_id = {e['id']: e for e in mine if e.get('id') and not e.get('add')}
        present = {it['id'] for it in items}
        hit = {}
        for e in mine:
            if e.get('add'):
                continue
            if e.get('id') in present:
                hit[e['id']] = e
            elif e.get('at'):
                best = None
                for it in items:
                    if it['id'] in by_id and it['id'] in present and by_id[it['id']] is not e:
                        continue
                    x, y = pos_of(it)
                    d = math.hypot(x - e['at'][0], y - e['at'][1])
                    if d <= REMATCH_M and (best is None or d < best[0]):
                        best = (d, it['id'])
                if best:
                    hit[best[1]] = e
        out = []
        for it in items:
            e = hit.get(it['id'])
            if e is None:
                out.append(it)
                continue
            e['_used'] = True
            if e.get('delete'):
                continue
            out.append(dict(it, override=dict(e['set'])))
        for e in mine:
            if e.get('add'):
                e['_used'] = True
                out.append(dict(e['add'], id=e.get('id') or 'derived:override%d' % (self.entries.index(e) + 1), tags=e['add'].get('tags', {}), added=True))
        return out

    def orphans(self):
        return [{k: v for k, v in e.items() if not k.startswith('_')} for e in self.entries if not e['_used']]


def load(location_id, folder=None):
    path = os.path.join(folder or os.path.join(config.GEO, 'overrides'), location_id + '.yaml')
    if not os.path.exists(path):
        return Overrides([])
    with open(path, encoding='utf-8') as f:
        return Overrides(yaml.safe_load(f) or [])
