import json
import os
import shutil

import pytest

from conftest import FIXTURES
from grgeo import build, check, config, landmarks

LOCS = config.load(os.path.join(FIXTURES, 'locations.test.yaml'))


def town_with(tmp_path, text, refs=False, name='hall'):
    """TestTown with one more landmark folder, in a copy of the fixtures' landmarks dir."""
    base = tmp_path / 'landmarks'
    shutil.copytree(os.path.join(FIXTURES, 'landmarks'), base)
    folder = base / 'testtown' / name
    folder.mkdir(parents=True)
    (folder / 'landmark.yaml').write_text(text, encoding='utf-8')
    if refs:
        (folder / 'refs.md').write_text('none\n', encoding='utf-8')
    loc = LOCS['testtown']
    return config.Location(**dict(loc.__dict__, landmarks_dir=str(base)))


HALL = 'name: {kk: "Әкімдік", ru: "Акимат", en: "Town hall"}\ntier: B\nroute: scripted\nmode: %s\nreplaces: ["osm:w122"]\nanchor: {lat: 45.00027, lon: 64.99949, heading: 0}\n'


def test_the_fixture_landmark_is_read_and_placed():
    marks = landmarks.load(LOCS['testtown'])
    assert [m['id'] for m in marks] == ['school']
    m = marks[0]
    assert (m['east'], m['north'], m['heading']) == (40.0, 75.0, 90.0)             # the anchor, in the location's metres
    assert m['name'] == {'kk': 'Мектеп', 'ru': 'Школа', 'en': 'School'} and m['mode'] == 'mass' and m['replaces'] == ['osm:w118']
    assert m['model'] == 'Assets/_Project/Locations/testtown/Landmarks/school/school.fbx'


def test_the_model_sees_the_outline_around_its_anchor_and_turned_to_its_front():
    lm = {'east': 40.0, 'north': 75.0, 'heading': 90.0}
    # the landmark faces east: a point 20 m east of the anchor is 20 m in front of it, a point 15 m north is 15 m to its left
    assert landmarks.to_model(60.0, 75.0, lm) == pytest.approx((0.0, 20.0), abs=1e-9)
    assert landmarks.to_model(40.0, 90.0, lm) == pytest.approx((-15.0, 0.0), abs=1e-9)


def test_build_marks_the_building_and_writes_landmarks_json(tmp_path):
    out = str(tmp_path / 'testtown')
    h1 = build.build(LOCS['testtown'], out, overrides_dir=str(tmp_path / 'none'))
    marks = json.load(open(os.path.join(out, 'landmarks.json'), encoding='utf-8'))
    assert len(marks) == 1 and marks[0]['id'] == 'school' and marks[0]['height_m'] == 12.0
    xs, ys = [p[0] for p in marks[0]['outline']], [p[1] for p in marks[0]['outline']]
    assert (min(xs), max(xs), min(ys), max(ys)) == pytest.approx((-15.0, 15.0, -20.0, 20.0), abs=0.02)   # 40 × 30 m, turned
    assert 'script' not in marks[0] and not any(os.path.isabs(str(v)) for v in marks[0].values() if isinstance(v, str))
    stats = json.load(open(os.path.join(out, 'stats.json'), encoding='utf-8'))
    assert stats['landmark_problems'] == []
    assert check.check(LOCS['testtown'], out) == []
    assert build.build(LOCS['testtown'], str(tmp_path / 'again'), overrides_dir=str(tmp_path / 'none')) == h1


def test_a_faithful_model_needs_an_approved_row(tmp_path):
    loc = town_with(tmp_path, HALL % 'faithful', refs=True)
    register = tmp_path / 'register.md'
    row = '## TestTown — `testtown`\n\n| Landmark (en / ru) | Tier | Decision | Source |\n|---|---|---|---|\n| Town hall / Акимат | B | %s | none |\n'
    register.write_text(row % 'to decide', encoding='utf-8')
    with pytest.raises(landmarks.LandmarkError, match='rights register'):
        landmarks.load(loc, str(register))
    register.write_text(row % 'approved (letter of 1 May)', encoding='utf-8')
    assert [m['mode'] for m in landmarks.load(loc, str(register)) if m['id'] == 'hall'] == ['faithful']
    register.write_text('## Elsewhere — `othertown`\n\n| Landmark (en / ru) | Decision |\n|---|---|\n| Town hall | approved |\n', encoding='utf-8')
    with pytest.raises(landmarks.LandmarkError, match='rights register'):          # another town's row does not count
        landmarks.load(loc, str(register))


def test_every_real_landmark_folder_obeys_the_register():
    # the real folders against the real register: none may be faithful unless its row says approved
    for loc in config.load().values():
        for m in landmarks.load(loc):
            if m['mode'] == 'faithful':
                assert landmarks.register_decision(loc.id, m['name']['en']).lower().startswith('approved')


@pytest.mark.parametrize('text, fault', [
    (HALL.replace('en: "Town hall"', 'en: ""') % 'mass', 'name.en'),
    (HALL.replace('tier: B', 'tier: D') % 'mass', 'tier'),
    (HALL.replace('route: scripted', 'route: magic') % 'mass', 'route'),
    (HALL % 'copy', 'mode'),
    (HALL.replace('lat: 45.00027, ', '') % 'mass', 'anchor'),
    (HALL.replace('lat: 45.00027', 'lat: 45.1') % 'mass', 'outside the Ring'),
    (HALL % 'inspired', 'refs.md'),
    (HALL % 'mass' + 'dimensions: [{what: height, metres: 12}]\n', 'dimension'),
])
def test_a_faulty_landmark_file_is_refused_by_name(tmp_path, text, fault):
    with pytest.raises(landmarks.LandmarkError, match=fault):
        landmarks.load(town_with(tmp_path, text))


def test_a_landmark_may_stand_one_building_over_the_ring_and_no_further(tmp_path):
    ring = LOCS['testtown'].ring_radius
    at = lambda metres: HALL.replace('lat: 45.00027', 'lat: %.7f' % (45.0 + metres / 111132.0)) % 'mass'
    assert 'hall' in [m['id'] for m in landmarks.load(town_with(tmp_path / 'a', at(ring + 30)))]
    with pytest.raises(landmarks.LandmarkError, match='outside the Ring'):
        landmarks.load(town_with(tmp_path / 'b', at(ring + 100)))


def test_replacing_what_is_not_a_building_fails_the_check(tmp_path):
    loc = town_with(tmp_path, HALL.replace('osm:w122', 'osm:w424242') % 'mass')
    out = str(tmp_path / 'out')
    build.build(loc, out, overrides_dir=str(tmp_path / 'none'))
    assert any('osm:w424242, which is not a building' in p for p in check.check(loc, out))


def test_a_forgotten_part_of_a_replaced_building_is_reported():
    square = lambda x, s: [[x, 0], [x + s, 0], [x + s, s], [x, s]]
    blds = [{'id': 'osm:w1', 'outer': square(0, 40), 'height': 10}, {'id': 'osm:w2', 'outer': square(5, 10), 'height': 30, 'part': True},
            {'id': 'osm:w3', 'outer': square(60, 10), 'height': 5, 'part': True}]
    mark = lambda ids: {'id': 'hall', 'east': 0.0, 'north': 0.0, 'heading': 0.0, 'replaces': ids}
    assert landmarks.attach([mark(['osm:w1'])], blds) == ['landmark hall leaves osm:w2, a part of the building it replaces, standing']
    assert landmarks.attach([mark(['osm:w1', 'osm:w2'])], blds) == []


def test_a_mass_without_an_outline_and_an_inspired_one_without_a_script_are_not_made(tmp_path):
    loc = town_with(tmp_path, HALL.replace('replaces: ["osm:w122"]', 'replaces: []') % 'mass')
    out = str(tmp_path / 'out')
    build.build(loc, out, overrides_dir=str(tmp_path / 'none'))
    with pytest.raises(landmarks.LandmarkError, match='needs an outline'):
        landmarks.make(loc, out, only='hall')
    loc = town_with(tmp_path / 'b', HALL % 'inspired', refs=True)
    out = str(tmp_path / 'out2')
    build.build(loc, out, overrides_dir=str(tmp_path / 'none'))
    with pytest.raises(landmarks.LandmarkError, match='model.py'):
        landmarks.make(loc, out, only='hall')
