"""The Ordabasy Square column, Shymkent: a tapering shaft of red granite on steps, on a round island, and the bronze figure of a woman
holding up an openwork ring. +y is towards the steps of the footbridge, where the photographs were taken."""
import math

TOP, FOOT = 18.1, 0.52                                       # the top of the column and its half width there
RING = (0.27, 0.0, TOP + 5.5)                                # the middle of the ring she holds up


def woman(kit):
    """Her right arm (+x) holds up the ring, her left hand is at her waist; a cloak flies round her."""
    b = kit.person(right=((0.115, 0.0, 0.98), (0.075, 0.0, 1.17)), left=((-0.22, 0.0, 0.68), (-0.09, 0.07, 0.60)), skirt=(0.04, 0.10), hair=True, slim=0.85)
    for chain in ([(0.02, -0.06, 0.86, 0.04), (-0.12, -0.09, 0.82, 0.045), (-0.20, -0.09, 0.70, 0.04), (-0.17, -0.07, 0.56, 0.025), (-0.21, -0.06, 0.43, 0.012)],     # the cloak at her left
                  [(0.05, -0.06, 0.84, 0.04), (0.15, -0.05, 0.77, 0.04), (0.10, 0.0, 0.70, 0.04)],                                                                # and over her right shoulder
                  [(-0.12, 0.05, 0.63, 0.025), (0.02, 0.08, 0.60, 0.028), (0.14, 0.03, 0.55, 0.026), (0.15, 0.0, 0.46, 0.022), (0.10, 0.0, 0.38, 0.014)],          # a sash round the hips
                  [(-0.07, 0.04, 0.45, 0.028), (-0.16, 0.0, 0.32, 0.012)],
                  [(0.03, 0.06, 0.38, 0.05), (0.07, 0.15, 0.20, 0.05), (0.08, 0.12, 0.06, 0.035)]):                                                                # the hem blown forward
        b += [[chain[i], chain[i + 1]] for i in range(len(chain) - 1)]
    return kit.placed(b, (0, 0, TOP + 0.76), 3.65)


def stand(kit, material):
    """The four-pointed cup under her feet."""
    star = lambda a, b, z0, z1: [((a if k % 2 == 0 else b) * math.cos(k * math.pi / 4), (a if k % 2 == 0 else b) * math.sin(k * math.pi / 4), z1 if k % 2 == 0 else z0) for k in range(8)]
    return kit.loft('stand', [star(0.16, 0.16, TOP, TOP), star(0.2, 0.18, TOP + 0.12, TOP + 0.12), star(0.8, 0.26, TOP + 0.66, TOP + 0.86), star(0.2, 0.2, TOP + 0.74, TOP + 0.74)], material)


def ring(kit, material, sides):
    c = lambda a, r: (RING[0] + r * math.cos(a), 0.0, RING[2] + r * math.sin(a))
    parts = [kit.path('ring', [c(2 * math.pi * i / sides, 0.36) for i in range(sides + 1)], 0.035, 4, material)]
    for a in (0.5, 2.6, 4.4):                                # the openwork inside it
        parts.append(kit.path('bar', [c(a, 0.36), c(a + 0.5, 0.17), c(a + 1.5, 0.12), c(a + 2.1, 0.36)], 0.022, 4, material))
    return kit.join('ring', parts)


def build(spec, kit):
    n = spec['id']
    red, pale, grey = 'geo_lm_granite_red', 'geo_lm_granite_pink', 'geo_lm_granite_grey'
    sq = lambda r, z: [(-r, -r, z), (r, -r, z), (r, r, z), (-r, r, z)]

    def shape(sides):
        parts = [kit.cylinder('isle', 0, 0, 13.0, -2, 0.18, sides, None, grey), kit.box('floor', -8, -8, 8, 8, -1, 0.45, pale)]
        parts += [kit.box('step', -4.2 + k * 0.5, -4.2 + k * 0.5, 4.2 - k * 0.5, 4.2 - k * 0.5, 0, 0.45 + 0.28 * (k + 1), red) for k in range(4)]
        parts += [kit.loft('shaft', [sq(1.45, 1.5), sq(FOOT, TOP - 0.45)], red), kit.loft('cap', [sq(FOOT, TOP - 0.45), sq(0.74, TOP - 0.25), sq(0.74, TOP)], red)]
        return parts

    parts = shape(48)
    for k in range(1, 15):                                   # the joints of the granite
        z = 1.5 + k * 1.1
        r = 1.45 - (z - 1.5) / (TOP - 1.95) * (1.45 - FOOT) + 0.012
        parts.append(kit.loft('joint', [sq(r, z), sq(r, z + 0.045)], 'geo_lm_brick_shade', cap0=False, cap1=False))
    for k in range(4):                                       # flower beds round the island
        a = math.pi / 2 * k + math.pi / 4
        pts = [(math.cos(a + t) * q, math.sin(a + t) * q) for q, ts in ((12.4, (-0.5, -0.25, 0, 0.25, 0.5)), (11.2, (0.5, 0.25, 0, -0.25, -0.5))) for t in ts]
        parts.append(kit.prism('bed', pts, 0, 0.36, 0, 'geo_roof_green'))
    metal = 'geo_lm_granite_dark'                            # old bronze, almost black in the photographs
    parts += [kit.statue('woman', woman(kit), metal, 0.03, 4500), stand(kit, metal), ring(kit, metal, 20)]
    kit.join(n + '_LOD0', parts)
    kit.join(n + '_LOD1', shape(16) + [kit.statue('woman', woman(kit), metal, 0.06, 500), stand(kit, metal), ring(kit, metal, 8)])
    kit.join(n + '_LOD2', [kit.cylinder('isle', 0, 0, 13.0, -2, 0.18, 8, None, grey), kit.loft('shaft', [sq(1.45, 0), sq(0.6, TOP)], red), kit.loft('woman', [sq(0.3, TOP), sq(0.45, TOP + 3), sq(0.1, TOP + 5.8)], 'geo_lm_granite_dark')])
    kit.join(n + '_COL', shape(12) + [kit.box('woman', -0.6, -0.5, 0.6, 0.5, TOP, TOP + 4.6, red), kit.box('ring', -0.1, -0.1, 0.64, 0.1, TOP + 4.6, TOP + 5.9, red)])
