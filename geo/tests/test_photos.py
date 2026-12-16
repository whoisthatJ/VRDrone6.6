import json
import os

from grgeo import photos

PAGE = {'title': 'File:Street in Testtown.jpg', 'coordinates': [{'lat': 45.0, 'lon': 65.0}],
        'imageinfo': [{'width': 2000, 'descriptionurl': 'https://example.test/p', 'thumburl': 'https://example.test/t.jpg',
                       'extmetadata': {'LicenseShortName': {'value': 'CC BY-SA 4.0'}, 'Artist': {'value': '<a href="x">A.  Person</a>'}}}]}


def page(**kw):
    p = json.loads(json.dumps(PAGE))
    p['imageinfo'][0].update({k: v for k, v in kw.items() if k != 'title'})
    p['title'] = kw.get('title', p['title'])
    return p


def test_a_record_keeps_the_author_and_the_licence_as_plain_text():
    r = photos._record(page(), 'near the Core')
    assert (r['author'], r['licence'], r['why'], r['lat']) == ('A. Person', 'CC BY-SA 4.0', ['near the Core'], 45.0)


def test_small_pictures_maps_and_drawings_are_left_out():
    assert photos._record(page(width=400), 'x') is None
    for title in ('File:Map of Testtown.png', 'File:Testtown.svg', 'File:Герб города.jpg', 'File:Interior of the hall.jpg'):
        assert photos._record(page(title=title), 'x') is None, title


def test_pictures_go_to_the_cache_the_list_to_the_docs_and_nothing_is_fetched_twice(tmp_path, monkeypatch):
    asked = []
    monkeypatch.setattr(photos, 'collect', lambda loc: [photos._record(page(), 'near the Core')])
    monkeypatch.setattr(photos, '_get', lambda url: asked.append(url) or b'jpeg')
    monkeypatch.setattr(photos.time, 'sleep', lambda s: None)
    for _ in range(2):
        photos.run([{'id': 'testtown'}], str(tmp_path))
    assert asked == ['https://example.test/t.jpg']
    assert os.listdir(tmp_path / 'Docs' / 'locations' / 'testtown') == ['photos.md']            # no picture beside the list
    text = (tmp_path / 'Docs' / 'locations' / 'testtown' / 'photos.md').read_text(encoding='utf-8')
    assert '| 000 | [Street in Testtown.jpg](https://example.test/p) | A. Person | CC BY-SA 4.0 | near the Core |' in text
