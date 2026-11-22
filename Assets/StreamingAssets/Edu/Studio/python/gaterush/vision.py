"""Looking at a picture from the drone's camera. Everything here is plain numpy.

    from gaterush import Drone
    from gaterush.vision import find_color

    picture = drone.down_camera.photo()       # a numpy array: rows, columns, (red, green, blue), 0 to 255
    seen = find_color(picture, "red")
    if seen:
        print("red at", seen.x, seen.y, "filling", seen.share, "of the picture")

A picture from the down camera has the way the drone faces at its top: seen.y > 0 is ahead of the drone,
seen.x > 0 is to its right.
"""
import numpy as np

# How a colour is told from the others: by how the red, green and blue of a pixel stand to each other.
_RULES = {
    "red": lambda r, g, b: (r > 150) & (g < 90) & (b < 90),
    "green": lambda r, g, b: (g > 170) & (r < 110) & (b < 110),
    "blue": lambda r, g, b: (b > 150) & (r < 100) & (g < 140),
    "orange": lambda r, g, b: (r > 180) & (g > 80) & (g < 175) & (b < 80),
    "yellow": lambda r, g, b: (r > 180) & (g > 180) & (b < 100),
}

COLORS = tuple(_RULES)


class Blob:
    """Where a colour is in a picture.

    x, y: its middle, from -1 to 1, measured from the middle of the picture (x to the right, y upwards).
    share: how much of the picture it fills, 0 to 1.
    """

    def __init__(self, x, y, share):
        self.x = x
        self.y = y
        self.share = share

    def __repr__(self):
        return "Blob(x=%.2f, y=%.2f, share=%.3f)" % (self.x, self.y, self.share)


def color_mask(picture, color):
    """A True/False array the size of the picture: True where a pixel has the colour."""
    if color not in _RULES:
        raise ValueError("find_color knows %s, not %r" % (", ".join(COLORS), color))
    p = np.asarray(picture)
    r, g, b = (p[..., i].astype(np.int16) for i in range(3))
    return _RULES[color](r, g, b)


def find_color(picture, color, least=0.002):
    """The place of a colour in a picture as a Blob, or None when less than `least` of the picture has it."""
    mask = color_mask(picture, color)
    count = int(mask.sum())
    share = count / mask.size
    if count == 0 or share < least:
        return None
    rows, columns = np.nonzero(mask)
    height, width = mask.shape
    return Blob(float(columns.mean() / (width - 1) * 2 - 1), float(1 - rows.mean() / (height - 1) * 2), share)


def ground_offset(blob, height, fov=70.0):
    """For a Blob in a picture from the down camera taken `height` metres up: how far the thing is from the point
    under the drone, as (ahead, right) in metres."""
    import math

    half_width = height * math.tan(math.radians(fov) / 2)   # the fov is across the picture's height
    aspect = 160 / 120
    return blob.y * half_width, blob.x * half_width * aspect
