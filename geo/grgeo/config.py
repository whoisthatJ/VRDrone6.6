"""Locations and default numbers: the one place the rest of the pipeline reads them from."""
import os
from dataclasses import dataclass, field

import yaml
from shapely.geometry import Polygon

from .projection import Projection

GEO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
ROOT = os.path.abspath(os.path.join(GEO, '..'))
CORE_MIN_M2 = 1_000_000.0


class ConfigError(Exception):
    pass


@dataclass
class Location:
    id: str
    kind: str                      # city | nature | test
    origin: tuple                  # (lat, lon)
    core: Polygon                  # local metres (east, north)
    ring_radius: float
    far_radius: float
    names: dict = field(default_factory=dict)
    source: str = ''               # path of an .osm file for the test towns, else ''
    dem: str = ''                  # path of a .npy elevation fixture for the test towns, else ''
    settings: dict = field(default_factory=dict)
    landmarks: list = field(default_factory=list)   # as resolved in L0: {en, ru, tier, match, map_id, ...}
    landmarks_dir: str = ''        # the folder that holds <id>/<name>/landmark.yaml (landmarks/ beside the locations file)

    @property
    def projection(self):
        return Projection(self.origin[0], self.origin[1])


def defaults():
    with open(os.path.join(os.path.dirname(__file__), 'defaults.yaml'), encoding='utf-8') as f:
        return yaml.safe_load(f)


def load(path=None):
    """Reads locations.yaml (or a test file of the same shape). Returns {id: Location}."""
    path = path or os.path.join(GEO, 'locations.yaml')
    with open(path, encoding='utf-8') as f:
        data = yaml.safe_load(f)
    base = os.path.dirname(os.path.abspath(path))
    dflt = data.get('defaults', {})
    out = {}
    for l in data['locations']:
        kind = l['kind']
        d = dflt.get('nature' if kind == 'nature' else 'city', {})
        origin = (float(l['centre']['lat']), float(l['centre']['lon']))
        proj = Projection(*origin)
        core = Polygon([proj.to_local(lat, lon) for lat, lon in l['core']['outline']])
        if not core.is_valid or core.area <= 0:
            raise ConfigError('%s: the Core outline is not a valid polygon' % l['id'])
        # 0.5 m² of tolerance: outlines are stored as rounded latitude and longitude
        if kind == 'city' and (core.area < CORE_MIN_M2 - 0.5 or float(l['core'].get('area_km2', 1.0)) < 1.0):
            raise ConfigError('%s: the Core is %.3f km², smaller than the 1.00 km² the TZ requires' % (l['id'], core.area / 1e6))
        out[l['id']] = Location(
            id=l['id'], kind=kind, origin=origin, core=core,
            ring_radius=float(l.get('ring_radius_m', d.get('ring_radius_m', 2500))),
            far_radius=float(l.get('far_radius_m', d.get('far_radius_m', 12000))),
            names=l.get('name', {}),
            source=os.path.join(base, l['source']) if l.get('source') else '',
            dem=os.path.join(base, l['dem']) if l.get('dem') else '',
            settings=l.get('settings', {}), landmarks=l.get('landmarks', []) or [], landmarks_dir=os.path.join(base, 'landmarks'))
    return out
