"""A stack of worn granite pillows standing in the bay, 18 m high. Our own shape, not a survey.
Model axes: x to the right, y to the front, z up; metres."""


def build(spec, kit):
    h = float(spec['height_m'])
    b = lambda x, y, z, rx, ry, t, seed, **k: dict(x=x, y=y, z0=z, rx=rx, ry=ry, height=t, seed=seed, shape='block', rough=0.1, **k)
    kit.crags(spec['id'], [
        b(0, 0, -5.0, 11.0, 8.0, 9.5, 1), b(-9.5, 1.5, -4.0, 6.0, 5.0, 7.0, 2), b(9.0, -1.0, -4.0, 5.5, 4.5, 6.5, 3),
        b(0.5, 0, 2.6, 7.6, 5.8, 5.2, 4), b(-5.6, 0.5, 2.0, 3.4, 3.6, 4.0, 5),
        b(1.2, 0.2, 6.6, 6.2, 4.8, 4.6, 6), b(0.4, 0, 10.2, 5.0, 4.2, 4.4, 7),
        b(1.6, 0.3, 13.4, 3.9, 3.4, h - 13.4, 8)], 'geo_rock_granite')
