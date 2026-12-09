"""`grgeo fetch`: fills geo/cache for one location and records every file in the lock file.

Only this module touches the network. Bulk map data come from the Geofabrik extract (never from Overpass);
rasters are read as windows of cloud-optimised files; Overture buildings by bounding box with its own tool.
"""
import datetime
import os
import subprocess
import sys
import urllib.request

from . import config, lock, rasters

GEOFABRIK = 'https://download.geofabrik.de/asia/kazakhstan-latest.osm.pbf'
OVERTURE_RELEASE = '2026-11-18.0'
USER_AGENT = 'grgeo/0.1 (map data pipeline)'


def cache(*parts):
    return os.path.join(config.GEO, 'cache', *parts)


def extract_path():
    """The newest country extract in the cache, or '' if there is none."""
    folder = cache('osm')
    names = sorted(f for f in os.listdir(folder) if f.endswith('.osm.pbf')) if os.path.isdir(folder) else []
    return os.path.join(folder, names[-1]) if names else ''


def overture_path(loc):
    return cache('overture', loc.id + '_building.geojson')


def window_keys(loc):
    """Cache keys of the raster windows of a location."""
    return {'dem': loc.id + '_far', 'worldcover': loc.id + '_ring', 'canopy': loc.id + '_crown'}


def canopy_radius(loc):
    """Trees are placed from the 1 m canopy map out to here: the Ring, but never more than 2.5 km."""
    return min(loc.ring_radius, 2500.0)


def bounds(loc, radius):
    return rasters.bounds_around(loc.origin[0], loc.origin[1], radius)


def fetch(loc, today=None):
    if loc.source:
        print('%s is a test town: nothing to fetch' % loc.id)
        return
    today = today or datetime.date.today().isoformat()
    if not extract_path():
        os.makedirs(cache('osm'), exist_ok=True)
        dest = cache('osm', 'kazakhstan-%s.osm.pbf' % today.replace('-', '')[2:])
        print('downloading', GEOFABRIK)
        req = urllib.request.Request(GEOFABRIK, headers={'User-Agent': USER_AGENT})
        with urllib.request.urlopen(req, timeout=120) as r, open(dest + '.part', 'wb') as f:
            while True:
                chunk = r.read(1 << 20)
                if not chunk:
                    break
                f.write(chunk)
        os.replace(dest + '.part', dest)
    pbf = extract_path()
    import osmium
    header = osmium.io.Reader(pbf).header()
    lock.record('osm', GEOFABRIK, pbf, today, extra={'data_timestamp': header.get('osmosis_replication_timestamp') or ''})

    keys = window_keys(loc)
    far = bounds(loc, loc.far_radius + 500)
    ring = bounds(loc, loc.ring_radius + 200)
    crown = bounds(loc, canopy_radius(loc) + 100)
    _, _, _, urls = rasters.dem(keys['dem'], far)
    lock.record('copernicus-dem-30m', ' '.join(urls), cache('copernicus-dem-30m', keys['dem'] + '.tif'), today)
    _, _, _, urls = rasters.worldcover(keys['worldcover'], bounds(loc, loc.ring_radius + 500))      # surfaces are drawn in the Ring only
    lock.record('esa-worldcover', ' '.join(urls), cache('esa-worldcover', keys['worldcover'] + '.tif'), today)
    got = rasters.canopy(keys['canopy'], crown)
    if got is not None:
        lock.record('canopy-height', ' '.join(got[3]), cache('canopy-height', keys['canopy'] + '.tif'), today)
    else:
        print('%s: the canopy map has no tile here' % loc.id)

    dest = overture_path(loc)
    if not os.path.exists(dest):
        os.makedirs(os.path.dirname(dest), exist_ok=True)
        tool = os.path.join(os.path.dirname(sys.executable), 'overturemaps')
        # The tool's default timeouts are too short on a slow line (found in L0).
        subprocess.run([tool, 'download', '--bbox=%.5f,%.5f,%.5f,%.5f' % ring, '-f', 'geojson', '--type=building', '-r', OVERTURE_RELEASE,
                        '--connect_timeout', '60', '--request_timeout', '300', '-o', dest], check=True)
        state = dest + '.state'
        if os.path.exists(state):
            os.remove(state)        # it holds an absolute path and a time: not for the lock file
    lock.record('overture', 's3://overturemaps-us-west-2/release/%s/theme=buildings/type=building' % OVERTURE_RELEASE, dest, today,
                extra={'release': OVERTURE_RELEASE})
    print('%s fetched' % loc.id)
