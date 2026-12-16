"""Independence Monument: the square carved column of pinkish granite. The statues are left out."""
import math


def build(spec, kit):
    n = spec['id']
    stone, dark = 'geo_lm_granite_pink', 'geo_lm_granite_pink'
    sq = lambda r, z: [(-r, -r, z), (r, -r, z), (r, r, z), (-r, r, z)]
    flat = lambda r: [(-r, -r), (r, -r), (r, r), (-r, r)]

    def shape():
        return [kit.prism('plate', flat(6.5), -2, 0.35, 0, 'geo_lm_granite_grey'), kit.prism('plate', flat(4.6), -2, 0.7, 0, 'geo_lm_granite_grey'),
                kit.loft('foot', [sq(r, z) for r, z in ((1.95, 0.6), (1.85, 5.6), (1.95, 5.7), (1.95, 6.1), (1.5, 6.5))], stone), kit.loft('shaft', [sq(1.45, 6.4), sq(1.2, 21.6)], stone),
                kit.loft('cap', [sq(r, z) for r, z in ((1.3, 21.5), (1.5, 21.9), (1.5, 22.4), (1.25, 22.7), (1.25, 23.9), (1.55, 24.3), (1.2, 24.9), (0.8, 25.4), (0.8, 26.2), (1.0, 26.6))], stone)]

    parts = shape()
    for h in (0, 90, 180, 270):
        a = math.radians(h)
        for k in range(14):                                  # carved panels up the shaft
            z = 7.2 + k * 1.02
            r = 1.45 - 0.25 * (z - 6.4) / 15.2 - 0.02
            parts.append(kit.panel('c', [(-0.62, 0), (0.62, 0), (0.62, 0.8), (-0.62, 0.8)], (math.sin(a) * r, math.cos(a) * r, z), h, 0.07, dark))
        for z, w, t in ((1.2, 1.3, 1.7), (3.4, 1.3, 1.7)):
            parts.append(kit.panel('c', [(-w, 0), (w, 0), (w, t), (-w, t)], (math.sin(a) * 1.84, math.cos(a) * 1.84, z), h, 0.08, dark))
        parts.append(kit.panel('disc', [(0.95 * math.cos(t * math.pi / 6), 0.5 + 0.6 * math.sin(t * math.pi / 6)) for t in range(12)], (math.sin(a) * 1.22, math.cos(a) * 1.22, 22.7), h, 0.12, dark))
    kit.join(n + '_LOD0', parts)
    kit.copy_lods(n, shape(), stone, [kit.loft('c', [sq(2.0, -2), sq(1.9, 6), sq(1.3, 26)], stone)])
