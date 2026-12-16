"""Buildings in parts: no body is missing, nothing hangs in the air."""
from shapely.geometry import Polygon

from grgeo import landmarks, parts


def sq(x, y, w, d):
    return [[x, y], [x + w, y], [x + w, y + d], [x, y + d]]


def bd(i, outer, height, foot=0.0, part=True, has_parts=False, source='osm_height'):
    b = {'id': i, 'outer': outer, 'holes': [], 'height': height, 'min_height': foot, 'part': part, 'kit': 'shop', 'name': 'x', 'housenumber': '', 'height_source': source, 'landmark': ''}
    if not part:
        b['has_parts'] = has_parts
    return b


def settled(*blds):
    out = list(blds)
    return parts.settle(out), {b['id']: b for b in out}


def test_a_crown_above_its_tower_is_let_down():
    n, b = settled(bd('w', sq(0, 0, 30, 30), 57, part=False, has_parts=True), bd('t', sq(0, 0, 30, 30), 45), bd('c', sq(5, 5, 20, 20), 57, 49))
    assert n == {'bodies': 0, 'lowered': 1} and b['c']['min_height'] == 45 and b['c']['height'] == 57


def test_the_low_body_round_a_tower_is_put_back():
    n, b = settled(bd('w', sq(0, 0, 60, 40), 8.4, part=False, has_parts=True), bd('t', sq(0, 0, 20, 20), 40))
    body = b['w.body']
    assert n['bodies'] == 1 and body['height'] == 8.4 and body['part'] and body['body_of'] == 'w' and b['w']['has_parts']
    p = Polygon(body['outer'])
    assert abs(p.area - 2000) < 5 and p.intersection(Polygon(b['t']['outer'])).area < 0.5


def test_a_top_storey_gets_the_building_under_it():
    n, b = settled(bd('w', sq(0, 0, 60, 40), 26.4, part=False, has_parts=True), bd('s', sq(10, 10, 20, 10), 32, 27))
    assert b['w.body']['height'] == 26.4 and b['s']['min_height'] == 26.4
    n, b = settled(bd('w', sq(0, 0, 60, 40), 32, part=False, has_parts=True), bd('s', sq(10, 10, 20, 10), 32, 27))
    assert b['w.body']['height'] == 27 and b['s']['min_height'] == 27                # the height of the outline was that of the whole


def test_a_building_fully_in_parts_is_left_alone():
    n, b = settled(bd('w', sq(0, 0, 40, 20), 30, part=False, has_parts=True), bd('a', sq(0, 0, 18, 20), 30), bd('b', sq(18, 0, 18, 20), 20))
    assert n == {'bodies': 0, 'lowered': 0} and len(b) == 3


def test_a_body_of_unknown_height_is_not_invented():
    n, b = settled(bd('w', sq(0, 0, 60, 40), 100, part=False, has_parts=True), bd('t', sq(0, 0, 20, 20), 100))
    assert n['bodies'] == 0


def test_a_passage_between_two_buildings_stays_up():
    n, b = settled(bd('a', sq(0, 0, 20, 20), 15, part=False), bd('b', sq(30, 0, 20, 20), 15, part=False), bd('p', sq(20, 5, 10, 5), 7, 4))
    assert n == {'bodies': 0, 'lowered': 0} and b['p']['min_height'] == 4


def test_a_landmark_takes_the_body_with_the_building():
    out = [bd('w', sq(0, 0, 60, 40), 8.4, part=False, has_parts=True), bd('t', sq(0, 0, 20, 20), 40)]
    parts.settle(out)
    lm = {'id': 'hall', 'replaces': ['t', 'w'], 'east': 0.0, 'north': 0.0, 'heading': 0.0, 'height_m': None}
    assert landmarks.attach([lm], out) == [] and lm['replaces'] == ['t', 'w', 'w.body']
