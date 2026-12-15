"""Upright granite slabs crowning the hill over the bay. The hill itself is the elevation model's. Our own shape, not a survey.
Model axes: x to the right, y to the front, z up; metres."""


def build(spec, kit):
    h = float(spec['height_m'])
    t = lambda x, y, rx, ry, top, seed, lean=(0.0, 0.0): dict(x=x, y=y, z0=-14.0, rx=rx, ry=ry, height=top + 14.0, seed=seed, lean=lean, rough=0.17)
    kit.crags(spec['id'], [
        t(0, 0, 9.0, 7.0, h, 11, (0.03, 0.0)), t(-13, 2, 8.0, 7.5, h * 0.82, 12), t(12, -1, 7.5, 6.5, h * 0.74, 13, (0.05, 0.0)),
        t(-25, 0, 8.5, 7.0, h * 0.52, 14), t(23, 2, 8.0, 7.0, h * 0.45, 15), t(-4, 11, 10.0, 6.0, h * 0.4, 16), t(9, 11, 8.0, 5.5, h * 0.28, 17)], 'geo_rock_granite')
