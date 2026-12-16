"""Reference photographs from Wikimedia Commons (LOCATIONS_PLAN.md 5.3): looked at while modelling, never put into the product.

For every location: the freely licensed pictures taken in and round its Core, and those found by each landmark's name.
Small copies go to geo/cache/photos/<id> (not committed); Docs/locations/<id>/photos.md lists each with its page,
author and licence.
"""
import json
import os
import re
import time
import urllib.error
import urllib.parse
import urllib.request

import yaml

API = 'https://commons.wikimedia.org/w/api.php'
AGENT = 'grgeo-reference-photos/1.0 (offline modelling reference; low volume)'
WIDTH = 960
# people, food, cars and insides are no help in modelling a street, and people did not ask to be kept here
SKIP = re.compile(r'Spirit of Tengri|\bMSK\b|Moscow|Arbat, \d|Volgograd|Sloviansk|interior|inside|mall, |seal\.|Toyota|Chevrolet|Galmart|prayer|GBIF|election|museum exhibit|'
                  r'\b(map|logo|coat of arms|flag|stamp|banknote|portrait|diagram|herb|emblem)\b|карта|герб|\.(svg|pdf|ogg|webm|tiff?|gif)$', re.I)


def _get(url, tries=5):
    for n in range(tries):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers={'User-Agent': AGENT}), timeout=60) as r:
                return r.read()
        except urllib.error.HTTPError as e:
            if e.code not in (429, 500, 502, 503) or n == tries - 1:
                raise
            wait = float(e.headers.get('Retry-After') or 0) + 5 * (n + 1)
            print('  asked to wait', int(wait), 's', flush=True)
            time.sleep(wait)
        except (urllib.error.URLError, TimeoutError):
            if n == tries - 1:
                raise
            time.sleep(5 * (n + 1))


def _query(**kw):
    kw = {'action': 'query', 'format': 'json', 'formatversion': '2', 'prop': 'imageinfo|coordinates', 'iiprop': 'url|extmetadata|size',
          'iiurlwidth': str(WIDTH), 'iiextmetadatafilter': 'LicenseShortName|Artist|DateTimeOriginal|ImageDescription', 'maxlag': '5', **kw}
    d = json.loads(_get(API + '?' + urllib.parse.urlencode(kw)))
    time.sleep(1.5)
    return d.get('query', {}).get('pages', [])


def _plain(html):
    return re.sub(r'\s+', ' ', re.sub(r'<[^>]+>', '', html or '')).strip()


def _record(page, why):
    info = (page.get('imageinfo') or [None])[0]
    title = page.get('title', '')
    if not info or SKIP.search(title) or info.get('width', 0) < 600:
        return None
    meta = info.get('extmetadata', {})
    at = (page.get('coordinates') or [{}])[0]
    return {'title': title, 'page': info.get('descriptionurl'), 'thumb': info.get('thumburl'), 'why': [why],
            'licence': _plain(meta.get('LicenseShortName', {}).get('value')) or 'not stated', 'author': _plain(meta.get('Artist', {}).get('value'))[:80] or 'not stated',
            'taken': _plain(meta.get('DateTimeOriginal', {}).get('value'))[:10], 'about': _plain(meta.get('ImageDescription', {}).get('value'))[:160],
            'lat': at.get('lat'), 'lon': at.get('lon')}


# the cities' own categories on Commons, where pictures of ordinary streets are
CATEGORIES = {
    'kz_kyzylorda_centre': ['Kyzylorda', 'Buildings in Kyzylorda', 'Streets in Kyzylorda', 'Kyzylorda Railway Station', 'Mosques in Kyzylorda', 'Kyzylorda railway station'],
    'kz_astana_nurzhol': ['Baiterek Tower', 'Bayterek Tower', 'Khan Shatyr Entertainment Center', 'Nurzhol Boulevard', 'Northern Lights (Astana)', 'KazMunayGas headquarters', 'Ak Orda Presidential Palace',
                          'Kazakhstan Central Concert Hall', 'Emerald Towers (Astana)', 'Abu Dhabi Plaza', 'Nur-Astana Mosque', 'Astana skyline', 'Transport Tower (Astana)', 'Buildings in Astana', 'Skyscrapers in Astana'],
    'kz_almaty_centre': ['Hotel Kazakhstan', 'Palace of the Republic (Almaty)', 'Abay Square (Almaty)', 'Almaty Tower', 'Kok Tobe', 'Dostyk Avenue (Almaty)', 'Republic Square (Almaty)', 'Central State Museum of Kazakhstan',
                         'Buildings in Almaty', 'Apartment buildings in Almaty', 'Streets in Almaty', 'Independence Monument (Almaty)', 'Skyline of Almaty'],
    'kz_shymkent_centre': ['Shymkent', 'Buildings in Shymkent', 'Streets in Shymkent', 'Ordabasy Square', 'Parks in Shymkent', 'Monuments and memorials in Shymkent', 'Shymkent citadel', 'Mosques in Shymkent'],
    'kz_karaganda_centre': ['Karaganda', 'Buildings in Karaganda', 'Miners Palace of Culture (Karaganda)', 'Monuments and memorials in Karaganda', 'Parks in Karaganda', 'Streets in Karaganda', 'Central Park (Karaganda)'],
    'kz_aktobe_centre': ['Aktobe', 'Aktobe City', 'Buildings in Aktobe', 'Nur Gasyr Mosque', 'Saint Nicholas Cathedral, Aktobe', 'Streets in Aktobe', 'Monuments and memorials in Aktobe', 'Parks in Aktobe'],
    'kz_aktau_seafront': ['Aktau', 'Buildings in Aktau', 'Aktau Lighthouse', 'Streets in Aktau', 'Monuments and memorials in Aktau', 'Beaches of Aktau', 'Melovoy Lighthouse'],
    'kz_oskemen_strelka': ['Oskemen', 'Ust-Kamenogorsk', 'Buildings in Oskemen', 'Buildings in Ust-Kamenogorsk', 'Streets in Oskemen', 'Monuments and memorials in Oskemen', 'Mosques in Oskemen', 'Öskemen', 'Buildings in Öskemen'],
    'kz_pavlodar_embankment': ['Pavlodar', 'Buildings in Pavlodar', 'Mashkhur Jusup Mosque', 'Annunciation Cathedral, Pavlodar', 'Streets in Pavlodar', 'Monuments and memorials in Pavlodar'],
    'kz_turkistan_azret_sultan': ['Mausoleum of Khoja Ahmed Yasawi', 'Turkistan (city)', 'Buildings in Turkistan', 'Rabia Sultan Begum Mausoleum', 'Karavansaray Turkistan', 'Azret Sultan'],
    'kz_nature_charyn': ['Charyn Canyon', 'Valley of Castles (Charyn Canyon)'],
    'kz_nature_burabay': ['Burabay National Park', 'Zhumbaktas', 'Okzhetpes', 'Burabay Lake'],
    'kz_nature_ile_alatau': ['Big Almaty Lake', 'Ile-Alatau National Park', 'Big Almaty Peak'],
}


def collect(loc, near_m=1800, per_name=6, most=140):
    """The records for one location: by landmark name first, then by distance from the middle of the Core."""
    found, order = {}, []

    def add(page, why):
        r = _record(page, why)
        if r is None:
            return
        if r['title'] in found:
            if why not in found[r['title']]['why']:
                found[r['title']]['why'].append(why)
            return
        found[r['title']] = r
        order.append(r['title'])

    city = loc['name']
    for lm in loc.get('landmarks', []):
        for lang in ('en', 'ru'):
            if lm.get(lang):
                term = f"{lm[lang]} {city[lang]}" if loc['kind'] == 'city' else lm[lang]
                for p in sorted(_query(generator='search', gsrnamespace='6', gsrsearch=term, gsrlimit=str(per_name)), key=lambda p: p.get('index', 0)):
                    add(p, lm['en'])
    for category in CATEGORIES.get(loc['id'], []):
        for p in _query(generator='categorymembers', gcmtitle='Category:' + category, gcmtype='file', gcmlimit='25'):
            add(p, category)
    for lm in loc.get('landmarks', []):
        if lm.get('lat'):
            for p in _query(generator='geosearch', ggsnamespace='6', ggscoord=f"{lm['lat']}|{lm['lon']}", ggsradius='250', ggslimit='15'):
                add(p, 'beside ' + lm['en'])
    c = loc['centre']
    for p in _query(generator='geosearch', ggsnamespace='6', ggscoord=f"{c['lat']}|{c['lon']}", ggsradius=str(near_m if loc['kind'] == 'city' else 5000), ggslimit='50'):
        add(p, 'near the Core')
    return [found[t] for t in order[:most]]


def listing(loc_id, kept):
    """The list that is committed in place of the pictures: where each one is, who made it and on what terms."""
    cell = lambda t: str(t or '').replace('|', '/').replace('\n', ' ')
    rows = ['| %s | [%s](%s) | %s | %s | %s |' % (p['file'][:3], cell(p['title'].replace('File:', '')).replace('[', '(').replace(']', ')'), p['page'], cell(p['author']), cell(p['licence']), cell(p['why'][0])) for p in kept]
    return ('# %s: photographs looked at while modelling\n\nFrom Wikimedia Commons, for reference only: no picture, and no part of one, is in the product '
            '(LOCATIONS_PLAN.md 5.3). Made by `python -m grgeo.photos %s`; do not edit.\n\n| No | Photograph | Author | Licence | Found by |\n|---|---|---|---|---|\n' % (loc_id, loc_id)
            + '\n'.join(rows) + '\n')


def run(locations, root, only=None):
    for loc in locations:
        if only and loc['id'] not in only:
            continue
        folder = os.path.join(root, 'geo', 'cache', 'photos', loc['id'])
        os.makedirs(folder, exist_ok=True)
        kept = []
        record = os.path.join(folder, 'photos.json')
        before = {}
        if os.path.exists(record):
            with open(record, encoding='utf-8') as f:
                before = {p['title']: p['file'] for p in json.load(f)}
        number = max([int(f[:3]) for f in os.listdir(folder) if f[:3].isdigit()] or [-1])
        wanted = collect(loc)
        print(loc['id'], len(wanted), 'found', flush=True)
        for r in wanted:
            if r['title'] in before:                     # looked at before: never asked for twice
                kept.append(dict(r, file=before[r['title']]))
                continue
            number += 1
            name = f'{number:03d}.jpg'
            try:
                data = _get(r['thumb'])
            except (urllib.error.URLError, TimeoutError) as e:
                print('  not fetched:', r['title'], e)
                continue
            with open(os.path.join(folder, name), 'wb') as f:
                f.write(data)
            r['file'] = name
            kept.append(r)
            time.sleep(1.5)
        with open(record, 'w', encoding='utf-8') as f:
            json.dump(kept, f, ensure_ascii=False, indent=1)
        docs = os.path.join(root, 'Docs', 'locations', loc['id'])
        os.makedirs(docs, exist_ok=True)
        with open(os.path.join(docs, 'photos.md'), 'w', encoding='utf-8', newline='\n') as f:
            f.write(listing(loc['id'], kept))
        print(loc['id'], len(kept), 'photographs', flush=True)


def load(root):
    with open(os.path.join(root, 'geo', 'locations.yaml'), encoding='utf-8') as f:
        return yaml.safe_load(f)['locations']


if __name__ == '__main__':
    import sys
    here = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    run(load(here), here, sys.argv[1:] or None)
