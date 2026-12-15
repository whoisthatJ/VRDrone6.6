"""Two bedded sandstone walls with a fallen block across them: a gate 9 m wide to fly through. Our own shape, not a survey.
Model axes: x to the right, y to the front, z up; metres."""


def build(spec, kit):
    h = float(spec['height_m'])
    f = lambda x, y, rx, ry, top, seed: dict(x=x, y=y, z0=-46.0, rx=rx, ry=ry, height=top + 46.0, seed=seed, shape='fin', beds=3.8, rough=0.11)
    kit.crags(spec['id'], [
        f(-11.5, 0, 6.0, 5.0, h - 3.0, 31), f(11.5, 0, 6.0, 5.0, h - 2.5, 32), f(-24, 1, 8.0, 5.0, h * 0.6, 33), f(24, -1, 8.5, 5.0, h * 0.7, 34),
        dict(x=0, y=0, z0=h - 5.5, rx=13.5, ry=3.8, height=5.5, seed=35, shape='block', beds=3.8, rough=0.1)], 'geo_rock_red')
