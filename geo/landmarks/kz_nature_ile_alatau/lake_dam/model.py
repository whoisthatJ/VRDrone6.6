"""The crest of the dam at the lake's north end: two low walls along the mapped crest road. The dam's body is the ground itself. Our own shape, not a survey.
Model axes: x to the right, y to the front, z up; metres."""


def build(spec, kit):
    n = spec['id']

    def walls(prefix, posts):
        parts = [kit.box(prefix + 'w%d' % k, -146.0, y - 0.25, 146.0, y + 0.25, -3.0, 1.0, 'geo_concrete') for k, y in enumerate((-5.0, 5.0))]
        for i in range(posts):
            x = -146.0 + 292.0 * i / max(1, posts - 1)
            parts += [kit.box(prefix + 'p%d_%d' % (i, k), x - 0.35, y - 0.35, x + 0.35, y + 0.35, -3.0, 1.2, 'geo_concrete') for k, y in enumerate((-5.0, 5.0))]
        return parts
    kit.join(n + '_LOD0', walls('a', 30))
    kit.join(n + '_LOD1', walls('b', 0))
    kit.join(n + '_LOD2', walls('c', 0))
    kit.join(n + '_COL', walls('d', 0))
