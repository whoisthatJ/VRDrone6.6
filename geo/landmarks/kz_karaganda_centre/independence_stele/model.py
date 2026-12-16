"""Independence Stele, Karaganda: a tall white marble shaft on an overhanging block and a low pyramid."""


def build(spec, kit):
    n = spec['id']
    marble, grey = 'geo_lm_marble', 'geo_lm_granite_grey'
    sq = lambda r, z: [(-r, -r, z), (r, -r, z), (r, r, z), (-r, r, z)]

    def shape(steps):
        parts = [kit.cylinder('s%d' % k, 0, 0, 13.0 - k * 1.0, -2, 0.16 * (k + 1), steps, None, grey) for k in range(3)]
        parts += [kit.loft('pyramid', [sq(6.4, 0.3), sq(2.3, 2.2)], grey), kit.box('neck', -1.75, -1.75, 1.75, 1.75, 2, 2.9, grey), kit.box('block', -2.2, -2.2, 2.2, 2.2, 2.9, 4.5, marble), kit.box('cap', -1.65, -1.65, 1.65, 1.65, 4.5, 4.8, marble),
                  kit.loft('shaft', [sq(1.45, 4.8), sq(1.15, 9.0), sq(0.5, 35.0)], marble)]
        return parts

    parts = shape(40)
    for k in range(1, 22):                                   # the joints of the marble
        z = 6.0 + k * 1.3
        r = 1.15 - (z - 9) / 26 * 0.65 if z > 9 else 1.45 - (z - 4.8) / 4.2 * 0.3
        parts.append(kit.loft('joint', [sq(r + 0.012, z), sq(r + 0.012, z + 0.05)], grey, cap0=False, cap1=False))
    kit.join(n + '_LOD0', parts)
    kit.join(n + '_LOD1', shape(12))
    kit.join(n + '_LOD2', [kit.loft('pyramid', [sq(6.4, 0), sq(2.3, 2.2)], grey), kit.loft('shaft', [sq(2, 2.2), sq(0.5, 35.0)], marble)])
    kit.join(n + '_COL', shape(8))
