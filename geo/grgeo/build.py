"""`grgeo build`: the map, the elevation, the land cover and the canopy of one location -> its geodatabase."""
import json
import os
import pickle

import numpy as np
from scipy import ndimage
from shapely.geometry import LineString, Point, Polygon
from shapely.ops import unary_union

from . import buildings, config, export, features, fetch, landmarks, lock, nature, osmread, overrides, rasters, streets, terrain, trees, waterbodies

READER_VERSION = 4
BANK_M = 6.0         # ground kept beside a mapped street, path or building where the land cover says water


def _raw(loc, radius):
    """The map of a location. Reading the country extract takes minutes, so the result is kept in the cache,
    under the extract's own name and size."""
    if loc.source:
        return osmread.read(loc.source, loc.projection, radius)
    pbf = fetch.extract_path()
    if not pbf:
        raise config.ConfigError('no map extract in geo/cache/osm: run `grgeo fetch %s` first' % loc.id)
    key = '%s_%s_%d_%d_v%d.pkl' % (loc.id, os.path.basename(pbf).split('.')[0], os.path.getsize(pbf), int(radius), READER_VERSION)
    path = fetch.cache('raw', key)
    if os.path.exists(path):
        with open(path, 'rb') as f:
            return pickle.load(f)
    raw = osmread.read(pbf, loc.projection, radius)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, 'wb') as f:
        pickle.dump(raw, f)
    return raw


def _sources(loc):
    """Which downloaded files this location was built from, with their dates and hashes (from the lock file)."""
    if loc.source:
        return []
    mine = {os.path.basename(fetch.extract_path()), os.path.basename(fetch.overture_path(loc))} | {v + '.tif' for v in fetch.window_keys(loc).values()}
    out = []
    for s in lock.read()['sources']:
        files = [f for f in s.get('files', []) if os.path.basename(f['path']) in mine]
        if files:
            out.append({'id': s['id'], 'name': s['name'], 'licence': s['licence'], 'credit': s['credit'],
                        'files': [{k: f[k] for k in ('path', 'sha256', 'fetched', 'data_timestamp', 'release') if k in f} for f in files]})
    return out


def layers_of(loc, overrides_dir=None):
    """Everything `export.write` needs, computed from the inputs. No file is written."""
    cfg = config.defaults()
    cfg.update(loc.settings or {})
    cfg['modern'] = loc.id in (cfg.get('modern_districts') or [])
    cfg['stalin'] = loc.id in (cfg.get('stalin_districts') or [])
    cfg['south'] = loc.id in (cfg.get('historic_south_districts') or [])
    wild = nature.settings(loc, cfg)
    if wild:
        cfg['sidewalk_m'] = 0.0                  # a road in the mountains has no pavement beside it
    proj = loc.projection
    radius = loc.ring_radius + 100.0
    skipped = []
    raw = _raw(loc, radius)
    skipped += raw.skipped
    ov = overrides.load(loc.id, overrides_dir)

    overture = []
    if not loc.source and os.path.exists(fetch.overture_path(loc)):
        with open(fetch.overture_path(loc), encoding='utf-8') as f:
            overture = json.load(f)['features']
    blds, bcounts = buildings.build(raw, overture, cfg, ov, proj, skipped, radius=radius)
    # landmarks that L0 found on the map carry their name; whether each is modelled faithfully is decided in the rights register
    slugs = {l['map_id']: ''.join(ch if ch.isalnum() else '_' for ch in l.get('en', '').lower()).strip('_') for l in loc.landmarks if l.get('map_id')}
    for b in blds:
        if not b['landmark'] and b['id'] in slugs:
            b['landmark'] = slugs[b['id']]
    marks = landmarks.load(loc)
    landmark_problems = landmarks.attach(marks, blds)
    st = streets.build(raw, cfg, skipped)
    feats = features.build(raw, st, cfg, skipped)

    landcover_at = canopy = forest = None
    crown = fetch.canopy_radius(loc)
    if loc.source:
        fixture = np.load(loc.dem).astype('float64')
        n = fixture.shape[0]
        span = 400.0 / (n - 1)
        dem_at = lambda x, y: ndimage.map_coordinates(fixture, [(200.0 - np.asarray(y)) / span, (np.asarray(x) + 200.0) / span], order=1, mode='nearest')
    else:
        keys = fetch.window_keys(loc)
        far = fetch.bounds(loc, loc.far_radius + 500)
        a, tr, crs, _ = rasters.dem(keys['dem'], far)
        dem_at = rasters.sampler(a.astype('float64'), tr, crs, proj, order=1)
        a, tr, crs, _ = rasters.worldcover(keys['worldcover'], fetch.bounds(loc, loc.ring_radius + 500))
        landcover_at = rasters.sampler(a, tr, crs, proj, order=0)
        got = rasters.canopy(keys['canopy'], fetch.bounds(loc, crown + 100)) if os.path.exists(fetch.cache('canopy-height', keys['canopy'] + '.tif')) else None
        if got is not None:
            n = int(2 * crown)
            c = (np.arange(n) + 0.5) - crown
            gx, gy = np.meshgrid(c, -c)
            canopy = (rasters.sampler(got[0].astype('float32'), got[1], got[2], proj, order=1)(gx, gy).astype('float32'), 1.0)
        # stand-in trees go only near the Core, where the land cover or the map says forest
        step, half = 10.0, np.ceil((max(abs(v) for v in loc.core.bounds) + 300.0) / 10.0) * 10.0
        n = int(2 * half / step)
        c = (np.arange(n) + 0.5) * step - half
        gx, gy = np.meshgrid(c, -c)
        grid = landcover_at(gx, gy) == 10
        grid |= terrain.mask_of([(a_['outer'], a_['holes']) for a_ in feats['areas'] if a_['kind'] == 'wood'], half, step, n)
        near = terrain.mask_of(terrain.shapes_of(loc.core.buffer(300.0)), half, step, n)
        forest = (grid & near, step, half)

    far_step = max(30.0, float(np.ceil(loc.far_radius / 400.0)))
    heights = terrain.ground(dem_at, blds, radius, cfg, far_half=np.ceil(loc.far_radius / far_step) * far_step, far_step=far_step)
    ground0 = st.surfaces.get(0) or {}
    standing = [ground0[k] for k in ('carriageway', 'sidewalk', 'footway') if k in ground0] + [Polygon(b['outer']).buffer(0) for b in blds if not b['part']]
    land = unary_union([g.buffer(BANK_M) for g in standing if not g.is_empty])
    wide = waterbodies.build(feats['water'], landcover_at, None if loc.source else dem_at, radius, loc.far_radius, cfg, land=land)
    if wild:
        for w in feats['water']:
            if 'path' in w and w['width'] <= 0:
                w['width'] = wild['river_m'].get(w['kind'], 1.5)
        calm = terrain.shapes_of(land) + [(w['outer'], w.get('holes') or []) for w in feats['water'] if 'outer' in w]
        calm += [s for w in feats['water'] if 'path' in w for s in terrain.shapes_of(LineString(w['path']).buffer(w['width'] / 2.0 + 2.0))]
        heights.detail = nature.Detail(heights, wild, calm)
    terrain.fit_water(heights, feats['water'])
    wide['bluffs_m2'] = round(terrain.sharpen_bluffs(heights, feats['water'], terrain.shapes_of(land)), 0)
    terrain.fit_roads(heights, st, raw.rails)
    terrain.sink_far(heights, feats['water'])          # last: everything above reads the wide model as it was measured
    tr_, tcounts = trees.build(raw, canopy, blds, st, cfg, half=crown, forest=forest, water=feats['water'], patchy=bool(wild))
    rocks = []
    if wild:
        tr_ = sorted(nature.shape_trees(tr_, wild) + nature.bushes(heights, loc.core, wild, landcover_at, calm), key=lambda t: (t['x'], t['z'], t['source']))
        tcounts['bushes'] = sum(1 for t in tr_ if t['species'] == 'bush')
        rocks, rcounts = nature.rocks(heights, loc.core, wild, calm)
        heights.stats['nature'] = dict(nature.tolerance(heights, dem_at, loc.core, calm), **rcounts)

    in_core = lambda x, y: loc.core.contains(Point(x, y))
    core_b = [b for b in blds if in_core(*b['outer'][0]) and not b.get('body_of')]
    stats = {
        'counts': {'buildings': sum(1 for b in blds if not b.get('body_of')), 'buildings_in_core': len(core_b), 'roads': len(st.roads), 'trees': len(tr_), 'points': len(feats['points']),
                   'lines': len(feats['lines']), 'water': len(feats['water']), 'areas': len(feats['areas']), 'labels': len(feats['labels']),
                   'graph_nodes': len(st.graph['nodes']), 'graph_edges': len(st.graph['edges'])},
        'buildings': dict(bcounts, kits={k: sum(1 for b in blds if b['kit'] == k) for k in sorted({b['kit'] for b in blds})},
                          height_source_in_core={s: sum(1 for b in core_b if b['height_source'] == s) for s in buildings.HEIGHT_SOURCES},
                          landmarks=sorted(b['landmark'] for b in blds if b['landmark'])),
        'landmark_problems': landmark_problems,
        'roads': {'width_source': {s: sum(1 for r in st.roads if r['width_source'] == s) for s in ('width', 'lanes', 'class')},
                  'length_km': round(sum(e['length'] for e in st.graph['edges']) / 1000.0, 2),
                  'named': sum(1 for r in st.roads if r['name']), 'bridges': sum(1 for r in st.roads if r['bridge']), 'tunnels': sum(1 for r in st.roads if r['tunnel']),
                  'median_m2': round(sum(s['median'].area for s in st.surfaces.values()), 1),
                  'carriageway_m2': round(sum(s['carriageway'].area for s in st.surfaces.values()), 1)},
        'names': {'streets_kk': sum(1 for r in st.roads if (r['tags_kk'])), 'streets_ru': sum(1 for r in st.roads if r['tags_ru']),
                  'streets_named': sum(1 for r in st.roads if r['name'])},
        'trees': tcounts, 'terrain': heights.stats,
        'water_outlines_not_read': sorted(raw.open_outlines), 'water_from_landcover': wide,
        'skipped': sorted(skipped, key=lambda s: (s['id'], s['reason'])),
        'override_orphans': ov.orphans(), 'overrides': len(ov.entries),
    }
    for r in st.roads:
        del r['tags_kk'], r['tags_ru'], r['lit_tag']
    return {'landmarks': landmarks.exported(marks), 'cfg': cfg, 'nature': wild, 'rocks': rocks, 'buildings': blds, 'streets': st, 'trees': tr_, 'features': feats, 'heights': heights, 'canopy': canopy,
            'landcover_at': landcover_at, 'stats': stats, 'sources': _sources(loc)}


def build(loc, out_dir, overrides_dir=None):
    return export.write(loc, layers_of(loc, overrides_dir), out_dir)
