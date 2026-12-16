"""Landmarks: the objects made by hand, one folder each.

    <landmarks dir>/<location id>/<name>/landmark.yaml     what it is, where it stands, what it replaces, how it is made
    <landmarks dir>/<location id>/<name>/refs.md           every reference image with its source and licence
    <landmarks dir>/<location id>/<name>/model.py          optional: the Blender script of a Scripted model

The landmarks dir is `landmarks/` beside the locations file. `build` reads the folders, checks them and writes
`landmarks.json` into the geodatabase; `grgeo landmarks <id>` makes the models with Blender.

The rule that matters most is checked here: a landmark may be `faithful` only if its row in the rights register says
`approved`. Until then it is `inspired` (typical of its kind, not a copy) or `mass` (the plain shape of its outline).
"""
import json
import math
import os
import re
import subprocess

import yaml
from shapely.geometry import Polygon

from . import config

TIERS = ('A', 'B', 'C')
ROUTES = ('scripted', 'artist', 'scan', 'stand-in')
MODES = ('faithful', 'inspired', 'mass')
REGISTER = os.path.join(config.ROOT, 'Docs', 'locations', 'RIGHTS_REGISTER.md')
BLENDER_SCRIPT = os.path.join(config.ROOT, 'Tools', 'Blender', 'landmarks', 'build_landmark.py')
NAME = re.compile(r'^[a-z][a-z0-9_]{1,40}$')


RING_MARGIN = 60.0


class LandmarkError(Exception):
    pass


def folder_of(loc):
    return os.path.join(loc.landmarks_dir, loc.id)


def model_path(loc_id, name):
    """Where the exported model lives in the Unity project (relative to the project root, forward slashes)."""
    return 'Assets/_Project/Locations/%s/Landmarks/%s/%s.fbx' % (loc_id, name, name)


def register_decision(loc_id, en_name, register=None):
    """The Decision cell of a landmark's row in the rights register ('' if the location or the row is not there)."""
    register = register or REGISTER
    if not os.path.exists(register):
        return ''
    with open(register, encoding='utf-8') as f:
        lines = f.read().split('\n')
    inside, column = False, None
    for line in lines:
        if line.startswith('## '):
            inside = ('`%s`' % loc_id) in line
            column = None
            continue
        if not inside or not line.startswith('|'):
            continue
        cells = [c.strip() for c in line.strip().strip('|').split('|')]
        if column is None:
            if 'Decision' in cells:
                column = cells.index('Decision')
            continue
        if cells and cells[0].split('/')[0].strip().lower() == en_name.strip().lower() and column < len(cells):
            return cells[column]
    return ''


def load(loc, register=None):
    """Reads and checks every landmark folder of a location. Returns a list of dicts sorted by name."""
    base = folder_of(loc)
    out = []
    if not os.path.isdir(base):
        return out
    proj = loc.projection
    for name in sorted(os.listdir(base)):
        path = os.path.join(base, name, 'landmark.yaml')
        if not os.path.isfile(path):
            continue
        where = '%s/%s' % (loc.id, name)
        if not NAME.match(name):
            raise LandmarkError('%s: a landmark folder is named in lower-case letters, digits and _' % where)
        with open(path, encoding='utf-8') as f:
            d = yaml.safe_load(f) or {}
        names = d.get('name') or {}
        for lang in ('kk', 'ru', 'en'):
            if not names.get(lang):
                raise LandmarkError('%s: name.%s is missing' % (where, lang))
        if d.get('tier') not in TIERS:
            raise LandmarkError('%s: tier must be one of %s' % (where, ', '.join(TIERS)))
        if d.get('route') not in ROUTES:
            raise LandmarkError('%s: route must be one of %s' % (where, ', '.join(ROUTES)))
        mode = d.get('mode')
        if mode not in MODES:
            raise LandmarkError('%s: mode must be one of %s' % (where, ', '.join(MODES)))
        if mode == 'faithful':
            decision = register_decision(loc.id, names['en'], register)
            if not decision.lower().startswith('approved'):
                raise LandmarkError('%s: a faithful model needs a row in the rights register whose Decision is "approved" (it says %r). '
                                    'Use mode: inspired or mass until then' % (where, decision or 'nothing'))
        anchor = d.get('anchor') or {}
        try:
            lat, lon, heading = float(anchor['lat']), float(anchor['lon']), float(anchor.get('heading', 0.0)) % 360.0
        except (KeyError, TypeError, ValueError):
            raise LandmarkError('%s: anchor needs lat and lon (and a heading in degrees clockwise from north)' % where)
        east, north = proj.to_local(lat, lon)
        # One building over the line is still drawn: the map keeps buildings that touch the Ring (Pavlodar's cathedral).
        if math.hypot(east, north) > loc.ring_radius + RING_MARGIN:
            raise LandmarkError('%s: the anchor is %.0f m from the origin, outside the Ring' % (where, math.hypot(east, north)))
        if mode != 'mass' and not os.path.isfile(os.path.join(base, name, 'refs.md')):
            raise LandmarkError('%s: refs.md is missing (every reference image with its source and licence)' % where)
        dims = d.get('dimensions') or []
        for dim in dims:
            if not isinstance(dim, dict) or 'what' not in dim or 'metres' not in dim or not dim.get('source'):
                raise LandmarkError('%s: every dimension needs what, metres and source' % where)
        script = os.path.join(base, name, 'model.py')
        out.append({'id': name, 'name': {k: names[k] for k in ('kk', 'ru', 'en')}, 'tier': d['tier'], 'route': d['route'], 'mode': mode,
                    'lat': lat, 'lon': lon, 'east': round(east, 2), 'north': round(north, 2), 'heading': round(heading, 2),
                    'replaces': sorted(str(i) for i in (d.get('replaces') or [])), 'dimensions': dims, 'views': d.get('views') or [],
                    'floors': d.get('floors'), 'height_m': d.get('height_m'), 'script': script if os.path.isfile(script) else '',
                    'model': model_path(loc.id, name)})
    return out


def to_model(east, north, lm):
    """A place in the location's metres as the model sees it: x to its right, y to its front, around its anchor."""
    h = math.radians(lm['heading'])
    de, dn = east - lm['east'], north - lm['north']
    return de * math.cos(h) - dn * math.sin(h), de * math.sin(h) + dn * math.cos(h)


def attach(marks, blds):
    """Marks the buildings each landmark replaces and gives each landmark the outline and height the map has for it.
    Returns the problems as text (an id that is not a building)."""
    by_id = {b['id']: b for b in blds}
    problems = []
    for lm in marks:
        outline, height = None, 0.0
        lm['replaces'] = sorted(set(lm['replaces']) | {b['id'] for b in blds if b.get('body_of') in lm['replaces']})   # a body we put back (parts.py) goes with its building
        for i in lm['replaces']:
            b = by_id.get(i)
            if b is None:
                problems.append('landmark %s replaces %s, which is not a building here' % (lm['id'], i))
                continue
            b['landmark'] = lm['id']
            poly = Polygon(b['outer'])
            if outline is None or poly.area > Polygon(outline).area:
                outline = [list(p) for p in b['outer']]
            height = max(height, float(b.get('height') or 0.0))
        if outline:                                      # a part of the same building that was forgotten would stand inside the model
            whole = Polygon(outline).buffer(0)
            for b in blds:
                if b.get('part') and not b.get('landmark') and b['id'] not in lm['replaces']:
                    poly = Polygon(b['outer']).buffer(0)
                    if poly.area > 0 and poly.intersects(whole) and poly.intersection(whole).area > 0.6 * poly.area:
                        problems.append('landmark %s leaves %s, a part of the building it replaces, standing' % (lm['id'], b['id']))
        lm['outline'] = [[round(x, 2), round(y, 2)] for x, y in (to_model(p[0], p[1], lm) for p in outline)] if outline else []
        if lm.get('height_m') is None:
            lm['height_m'] = round(height, 2) if height > 0 else None
    return problems


def exported(marks):
    """What goes into the geodatabase's landmarks.json: no local paths, nothing that changes from PC to PC."""
    keep = ('id', 'name', 'tier', 'route', 'mode', 'lat', 'lon', 'east', 'north', 'heading', 'replaces', 'outline', 'height_m', 'model')
    return [{k: lm.get(k) for k in keep} for lm in sorted(marks, key=lambda m: m['id'])]


def blender():
    exe = os.environ.get('GRGEO_BLENDER')
    if exe:
        return exe
    base = os.path.join(os.environ.get('ProgramFiles', r'C:\Program Files'), 'Blender Foundation')
    if os.path.isdir(base):
        for d in sorted(os.listdir(base), reverse=True):
            cand = os.path.join(base, d, 'blender.exe')
            if os.path.isfile(cand):
                return cand
    return 'blender'


def make(loc, out_dir, only=None):
    """Makes the model of every landmark of a built location (or of one) with Blender. Returns [(name, fbx path, statistics)]."""
    path = os.path.join(out_dir, 'landmarks.json')
    if not os.path.exists(path):
        raise LandmarkError('%s: build the location first (no landmarks.json in %s)' % (loc.id, out_dir))
    with open(path, encoding='utf-8') as f:
        marks = json.load(f)
    scripts = {lm['id']: lm['script'] for lm in load(loc)}
    done = []
    for lm in marks:
        if only and lm['id'] != only:
            continue
        if lm['mode'] == 'mass' and not lm['outline']:
            raise LandmarkError('%s/%s: a mass needs an outline: list the building it replaces' % (loc.id, lm['id']))
        if lm['mode'] != 'mass' and not scripts.get(lm['id']):
            raise LandmarkError('%s/%s: an %s landmark needs its model.py (or a model made by an artist, placed at %s by hand)'
                                % (loc.id, lm['id'], lm['mode'], lm['model']))
        spec_dir = os.path.join(config.GEO, 'cache', 'landmarks', loc.id)
        os.makedirs(spec_dir, exist_ok=True)
        spec = os.path.join(spec_dir, lm['id'] + '.json')
        with open(spec, 'w', encoding='utf-8') as f:
            json.dump(dict(lm, script=scripts.get(lm['id'], '')), f, ensure_ascii=False, indent=1, sort_keys=True)
        fbx = os.path.join(config.ROOT, *lm['model'].split('/'))
        os.makedirs(os.path.dirname(fbx), exist_ok=True)
        r = subprocess.run([blender(), '-b', '--factory-startup', '-P', BLENDER_SCRIPT, '--', spec, fbx], capture_output=True, text=True, encoding='utf-8', errors='replace')
        line = next((l for l in r.stdout.split('\n') if l.startswith('LANDMARK ')), None)
        if r.returncode != 0 or line is None or not os.path.exists(fbx):
            raise LandmarkError('%s/%s: Blender did not make the model:\n%s' % (loc.id, lm['id'], (r.stdout + r.stderr)[-1500:]))
        done.append((lm['id'], fbx, json.loads(line[len('LANDMARK '):])))
    return done
