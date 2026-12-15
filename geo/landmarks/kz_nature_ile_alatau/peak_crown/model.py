"""The broken rock of the summit ridge. The peak itself is the elevation model's. Our own shape, not a survey.
Model axes: x to the right, y to the front, z up; metres."""


def build(spec, kit):
    h = float(spec['height_m'])
    t = lambda x, y, rx, ry, top, seed, lean=(0.0, 0.0): dict(x=x, y=y, z0=-30.0, rx=rx, ry=ry, height=top + 30.0, seed=seed, lean=lean, shape='fin', rough=0.22)
    kit.crags(spec['id'], [
        t(0, 0, 15.0, 10.0, h, 41, (0.05, 0.0)), t(-22, 2, 14.0, 9.0, h * 0.62, 42), t(21, -2, 13.0, 9.0, h * 0.55, 43, (0.06, 0.0)),
        t(-42, 0, 13.0, 8.0, h * 0.3, 44), t(40, 1, 12.0, 8.0, h * 0.22, 45)], 'geo_rock_granite')
