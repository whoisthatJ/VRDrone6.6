"""The Ordabasy Square column, Shymkent: a tapering shaft of red granite on steps, on a round island."""
import math


def build(spec, kit):
    n = spec['id']
    red, pale, grey = 'geo_lm_granite_red', 'geo_lm_granite_pink', 'geo_lm_granite_grey'
    sq = lambda r, z: [(-r, -r, z), (r, -r, z), (r, r, z), (-r, r, z)]

    def shape(sides):
        parts = [kit.cylinder('isle', 0, 0, 13.0, -2, 0.18, sides, None, grey), kit.box('floor', -8, -8, 8, 8, -1, 0.45, pale)]
        parts += [kit.box('step', -4.2 + k * 0.5, -4.2 + k * 0.5, 4.2 - k * 0.5, 4.2 - k * 0.5, 0, 0.45 + 0.28 * (k + 1), red) for k in range(4)]
        parts += [kit.loft('shaft', [sq(1.75, 1.5), sq(0.72, 19.3)], red), kit.loft('cap', [sq(0.78, 19.3), sq(1.02, 19.7), sq(1.02, 20.0)], red)]
        return parts

    parts = shape(48)
    for k in range(1, 15):                                   # the joints of the granite
        z = 1.5 + k * 1.2
        r = 1.75 - (z - 1.5) / 17.8 * 1.03 + 0.012
        parts.append(kit.loft('joint', [sq(r, z), sq(r, z + 0.045)], 'geo_lm_brick_shade', cap0=False, cap1=False))
    for k in range(4):                                       # flower beds round the island
        a = math.pi / 2 * k + math.pi / 4
        pts = [(math.cos(a + t) * q, math.sin(a + t) * q) for q, ts in ((12.4, (-0.5, -0.25, 0, 0.25, 0.5)), (11.2, (0.5, 0.25, 0, -0.25, -0.5))) for t in ts]
        parts.append(kit.prism('bed', pts, 0, 0.36, 0, 'geo_roof_green'))
    kit.join(n + '_LOD0', parts)
    kit.join(n + '_LOD1', shape(16))
    kit.join(n + '_LOD2', [kit.cylinder('isle', 0, 0, 13.0, -2, 0.18, 8, None, grey), kit.loft('shaft', [sq(1.75, 0), sq(0.8, 20)], red)])
    kit.join(n + '_COL', shape(12))
