"""A row of bedded sandstone towers growing out of one wall. Our own shape, not a survey.
Model axes: x to the right, y to the front, z up; metres."""


def build(spec, kit):
    h = float(spec['height_m'])
    t = lambda x, y, rx, ry, top, seed, lean=(0.0, 0.0): dict(x=x, y=y, z0=-44.0, rx=rx, ry=ry, height=top + 44.0, seed=seed, lean=lean, beds=4.2, rough=0.15)
    kit.crags(spec['id'], [
        t(0, 0, 6.5, 6.0, h, 21), t(-14, -2, 6.0, 5.5, h * 0.8, 22, (-0.03, 0.0)), t(13, 1, 5.2, 5.0, h * 0.88, 23), t(-27, -3, 7.0, 6.0, h * 0.58, 24),
        t(26, -1, 6.0, 5.5, h * 0.62, 25, (0.04, 0.0)), t(5, 10, 4.5, 4.2, h * 0.5, 26), t(-8, 9, 4.0, 4.0, h * 0.36, 27),
        dict(x=0, y=-5, z0=-44.0, rx=34.0, ry=8.0, height=54.0, seed=28, shape='fin', beds=4.2, rough=0.1)], 'geo_rock_red')
