"""Independence Monument: the square carved column of pinkish granite, the warrior on a winged leopard on its top
and the child on a foal before it. Both face -y, south, towards the akimat. The other statues of the group are not
modelled: no photograph shows them clearly."""
import math

TOP = 24.7                                                   # the top of the column
BRONZE = 'geo_lm_granite_dark'                               # old bronze, almost black in the photograph
FOAL = (7.0, -5.0, 1.6)                                      # where the child on the foal stands, and the top of its plinth


def chains(*lines):
    return [[c[i], c[i + 1]] for c in lines for i in range(len(c) - 1)]


def warrior(kit):
    """The warrior in a tall pointed hat, a falcon on his right hand and a bow in his left, on a leaping leopard."""
    beast = [[(0, -0.75, 0.27, 0.25), (0, -0.1, 0.48, 0.25)], [(0, -0.1, 0.48, 0.25), (0, 0.6, 0.78, 0.31)], [(0, 0.7, 0.85, 0.24), (0, 1.02, 1.24, 0.17)],
             [(0, 1.02, 1.28, 0.2), (0, 1.12, 1.25, 0.18)], [(0, 1.12, 1.22, 0.12), (0, 1.34, 1.18, 0.085)], [(0.13, 1.0, 1.47, 0.05)], [(-0.13, 1.0, 1.47, 0.05)]]
    for s, paw, hind in ((1, (1.72, 1.10), (-1.62, -0.48)), (-1, (1.62, 0.78), (-1.45, -0.72))):
        beast += chains([(s * 0.2, 0.68, 0.72, 0.18), (s * 0.24, 1.12, paw[1] - 0.22, 0.12), (s * 0.24, paw[0] - 0.12, paw[1] - 0.02, 0.085), (s * 0.24, paw[0], paw[1], 0.11)],
                        [(s * 0.17, -0.75, 0.25, 0.22), (s * 0.24, -1.12, 0.02, 0.14), (s * 0.24, hind[0] + 0.15, hind[1] + 0.08, 0.08), (s * 0.24, hind[0], hind[1], 0.11)])
        wing = [(0.22, 0.50, 0.92, 0.17), (0.42, 0.15, 1.10, 0.20), (0.60, -0.30, 1.16, 0.19), (0.76, -0.75, 1.22, 0.14), (0.88, -1.15, 1.36, 0.04)]   # root to tip: x, y, z, half its height
        for i in range(4):
            beast.append([(s * x, y, z + q * u, 0.03) for x, y, z, u in wing[i:i + 2] for q in (-1, 1)])
    man = kit.person(right=((0.21, 0.10, 0.64), (0.23, 0.27, 0.72)), left=((-0.26, 0.0, 0.69), (-0.36, 0.08, 0.58)), coat=(0.43, 0.115),
                     feet=((0.07, 0.08, 0.26), (0.08, 0.10, 0.03), (-0.07, -0.02, 0.27), (-0.08, -0.10, 0.03)))
    man += [[(0, 0, 0.965, 0.062), (0, -0.015, 1.15, 0.014)], [(0, 0.0, 1.10, 0.012), (0, -0.07, 1.17, 0.010)], [(0.045, -0.02, 0.89, 0.03), (-0.045, -0.02, 0.89, 0.03)],
            [(0.23, 0.31, 0.77, 0.035), (0.23, 0.28, 0.87, 0.025)], [(0.23, 0.28, 0.87, 0.025), (0.23, 0.32, 0.875, 0.012)], [(0.07, 0.0, 0.60, 0.062), (-0.07, 0.0, 0.60, 0.062)], [(-0.10, -0.08, 0.78, 0.035), (-0.21, -0.09, 0.92, 0.022)]]
    man += chains([(-0.19, -0.10, 0.67, 0.012), (-0.28, 0.0, 0.645, 0.014), (-0.37, 0.09, 0.57, 0.014), (-0.47, 0.17, 0.46, 0.014), (-0.56, 0.21, 0.42, 0.012), (-0.60, 0.23, 0.45, 0.010)])
    return kit.placed(beast + kit.placed(man, (0, 0.12, 0.80), 2.95), (0, 0, TOP), 1.0, 180)


def foal(kit):
    """A child riding a foal without a saddle, one hand held out. Measured on the photograph, in metres."""
    b = chains([(0, -0.52, 1.66, 0.26), (0, 0.0, 1.66, 0.25), (0, 0.45, 1.64, 0.28)],                                              # the body
               [(0, 0.50, 1.76, 0.22), (0, 0.66, 2.10, 0.15), (0, 0.80, 2.46, 0.115)], [(0, 0.80, 2.48, 0.12), (0, 0.98, 2.36, 0.095), (0, 1.20, 2.20, 0.062)],
               [(0, 0.40, 2.02, 0.035), (0, 0.60, 2.36, 0.035), (0, 0.72, 2.60, 0.03)],                                             # the mane
               [(0.06, 0.76, 2.58, 0.035), (0.075, 0.77, 2.74, 0.012)], [(-0.06, 0.76, 2.58, 0.035), (-0.075, 0.77, 2.74, 0.012)],
               [(0, -0.74, 1.74, 0.05), (0, -0.86, 1.55, 0.07), (0, -0.86, 1.15, 0.03)],
               [(-0.14, 0.45, 1.50, 0.15), (-0.14, 0.47, 0.84, 0.07), (-0.14, 0.56, 0.30, 0.043), (-0.14, 0.60, 0.12, 0.048), (-0.14, 0.65, 0.03, 0.055)],
               [(0.14, 0.60, 1.45, 0.15), (0.14, 1.00, 0.90, 0.07), (0.14, 1.04, 0.30, 0.043), (0.14, 1.05, 0.12, 0.048), (0.14, 1.11, 0.03, 0.055)],
               [(-0.15, -0.50, 1.55, 0.20), (-0.15, -0.60, 1.10, 0.11), (-0.15, -0.73, 0.82, 0.065), (-0.15, -0.55, 0.32, 0.043), (-0.15, -0.46, 0.12, 0.048), (-0.15, -0.38, 0.03, 0.055)],
               [(0.15, -0.46, 1.55, 0.20), (0.15, -0.45, 1.10, 0.11), (0.15, -0.60, 0.84, 0.065), (0.15, -0.55, 0.32, 0.043), (0.15, -0.60, 0.12, 0.048), (0.15, -0.52, 0.03, 0.055)],
               # the child
               [(-0.08, -0.02, 2.02, 0.10), (-0.27, 0.12, 1.83, 0.075), (-0.29, 0.10, 1.40, 0.045), (-0.29, 0.20, 1.31, 0.03)], [(0.08, -0.02, 2.02, 0.10), (0.27, 0.12, 1.83, 0.075), (0.29, 0.10, 1.40, 0.045), (0.29, 0.20, 1.31, 0.03)],
               [(-0.14, -0.08, 2.47, 0.055), (-0.21, -0.11, 2.26, 0.042), (-0.17, 0.12, 2.27, 0.032), (-0.16, 0.21, 2.30, 0.022)], [(0.14, -0.08, 2.47, 0.055), (0.20, -0.17, 2.27, 0.042), (0.14, -0.24, 2.07, 0.032)])
    b += [[(0.11, -0.08, 2.46, 0.065), (-0.11, -0.08, 2.46, 0.065), (0.07, -0.05, 2.10, 0.10), (-0.07, -0.05, 2.10, 0.10)], [(0, -0.08, 2.48, 0.085), (0, -0.07, 2.62, 0.07)],
          [(0, -0.09, 2.755, 0.115), (0, -0.04, 2.69, 0.085)], [(0, 0.065, 2.69, 0.02), (0, 0.045, 2.73, 0.02)]]
    return kit.placed(b, FOAL, 1.0, 180)


def plinth(kit, stone):
    x, y, z = FOAL
    w, l, c = 0.62, 1.4, 0.18
    o = [(x - w + c, y - l), (x + w - c, y - l), (x + w, y - l + c), (x + w, y + l - c), (x + w - c, y + l), (x - w + c, y + l), (x - w, y + l - c), (x - w, y - l + c)]
    return kit.join('plinth', [kit.prism('p', o, -2, z - 0.09, 0, stone), kit.box('p', x - 0.45, y - 1.25, x + 0.45, y + 0.75, z - 0.09, z, BRONZE)])


def build(spec, kit):
    n = spec['id']
    stone, dark = 'geo_lm_granite_pink', 'geo_lm_granite_pink'
    sq = lambda r, z: [(-r, -r, z), (r, -r, z), (r, r, z), (-r, r, z)]
    flat = lambda r: [(-r, -r), (r, -r), (r, r), (-r, r)]

    def shape():
        return [kit.prism('plate', flat(6.5), -2, 0.35, 0, 'geo_lm_granite_grey'), kit.prism('plate', flat(4.6), -2, 0.7, 0, 'geo_lm_granite_grey'),
                kit.loft('foot', [sq(r, z) for r, z in ((1.95, 0.6), (1.85, 5.6), (1.95, 5.7), (1.95, 6.1), (1.5, 6.5))], stone), kit.loft('shaft', [sq(1.45, 6.4), sq(1.2, 19.9)], stone),
                kit.loft('cap', [sq(r, z) for r, z in ((1.3, 19.8), (1.5, 20.2), (1.5, 20.7), (1.25, 21.0), (1.25, 22.2), (1.55, 22.6), (1.2, 23.1), (0.8, 23.6), (0.8, 24.3), (1.0, 24.7))], stone)]

    parts = shape()
    for h in (0, 90, 180, 270):
        a = math.radians(h)
        for k in range(13):                                  # carved panels up the shaft
            z = 7.2 + k * 1.02
            r = 1.45 - 0.25 * (z - 6.4) / 13.5 - 0.02
            parts.append(kit.panel('c', [(-0.62, 0), (0.62, 0), (0.62, 0.8), (-0.62, 0.8)], (math.sin(a) * r, math.cos(a) * r, z), h, 0.07, dark))
        for z, w, t in ((1.2, 1.3, 1.7), (3.4, 1.3, 1.7)):
            parts.append(kit.panel('c', [(-w, 0), (w, 0), (w, t), (-w, t)], (math.sin(a) * 1.84, math.cos(a) * 1.84, z), h, 0.08, dark))
        parts.append(kit.panel('disc', [(0.95 * math.cos(t * math.pi / 6), 0.5 + 0.6 * math.sin(t * math.pi / 6)) for t in range(12)], (math.sin(a) * 1.22, math.cos(a) * 1.22, 21.0), h, 0.12, dark))
    parts += [plinth(kit, stone), kit.statue('warrior', warrior(kit), BRONZE, 0.03, 9000), kit.statue('foal', foal(kit), BRONZE, 0.025, 6000)]
    kit.join(n + '_LOD0', parts)
    x, y, z = FOAL
    kit.join(n + '_LOD1', shape() + [plinth(kit, stone), kit.statue('warrior', warrior(kit), BRONZE, 0.07, 900), kit.statue('foal', foal(kit), BRONZE, 0.06, 600)])
    kit.join(n + '_LOD2', [kit.loft('c', [sq(2.0, -2), sq(1.9, 6), sq(1.3, TOP)], stone), kit.loft('w', [sq(0.9, TOP), sq(0.15, TOP + 4.5)], BRONZE),
                           kit.box('f', x - 0.5, y - 1.1, x + 0.5, y + 1.0, -2, z + 2.0, BRONZE)])
    kit.join(n + '_COL', [kit.loft('c', [sq(2.0, -2), sq(1.9, 6), sq(1.3, TOP)], stone), kit.box('w', -0.9, -1.6, 0.9, 1.6, TOP, TOP + 1.6, stone), kit.box('w', -0.8, -0.6, 0.8, 0.5, TOP + 1.6, TOP + 4.4, stone),
                          kit.box('f', x - 0.6, y - 1.35, x + 0.6, y + 1.15, -2, z + 2.0, stone), kit.box('f', x - 0.3, y - 1.1, x + 0.3, y + 0.3, z + 2.0, z + 2.9, stone)])
