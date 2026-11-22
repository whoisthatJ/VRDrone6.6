"""The wire between a program and the simulator: the AI Bench's frames (a length, a message number, a MessagePack
header, a payload). The few MessagePack types the link uses are written and read here, so the package needs nothing
that does not come with Python."""
import struct

HELLO, CALL = 1, 10
WELCOME, ERROR, RESULT = 129, 132, 138
PROTOCOL = 1
_MAX_FRAME = 64 * 1024 * 1024


def pack(value):
    """MessagePack for None, bool, int, float, str, bytes, list and dict."""
    out = bytearray()
    _pack(value, out)
    return bytes(out)


def _pack(v, out):
    if v is None:
        out.append(0xC0)
    elif v is True:
        out.append(0xC3)
    elif v is False:
        out.append(0xC2)
    elif isinstance(v, int):
        if 0 <= v <= 0x7F:
            out.append(v)
        elif -32 <= v < 0:
            out.append(v & 0xFF)
        else:
            out.append(0xD3)
            out += struct.pack(">q", v)
    elif isinstance(v, float):
        out.append(0xCB)
        out += struct.pack(">d", v)
    elif isinstance(v, str):
        data = v.encode("utf-8")
        n = len(data)
        if n < 32:
            out.append(0xA0 | n)
        elif n < 256:
            out += bytes((0xD9, n))
        else:
            out.append(0xDA)
            out += struct.pack(">H", n)
        out += data
    elif isinstance(v, (bytes, bytearray)):
        out.append(0xC6)
        out += struct.pack(">I", len(v))
        out += v
    elif isinstance(v, (list, tuple)):
        n = len(v)
        if n < 16:
            out.append(0x90 | n)
        else:
            out.append(0xDC)
            out += struct.pack(">H", n)
        for item in v:
            _pack(item, out)
    elif isinstance(v, dict):
        n = len(v)
        if n < 16:
            out.append(0x80 | n)
        else:
            out.append(0xDE)
            out += struct.pack(">H", n)
        for key, item in v.items():
            _pack(str(key), out)
            _pack(item, out)
    else:
        # numpy numbers and the like
        try:
            _pack(float(v), out)
        except (TypeError, ValueError):
            raise TypeError("cannot send a %s to the drone" % type(v).__name__)


def unpack(data):
    value, at = _unpack(memoryview(data), 0)
    return value


def _unpack(b, at):
    t = b[at]
    at += 1
    if t <= 0x7F:
        return t, at
    if t >= 0xE0:
        return t - 256, at
    if 0xA0 <= t <= 0xBF:
        n = t & 0x1F
        return str(b[at:at + n], "utf-8"), at + n
    if 0x90 <= t <= 0x9F:
        return _array(b, at, t & 0x0F)
    if 0x80 <= t <= 0x8F:
        return _map(b, at, t & 0x0F)
    if t == 0xC0:
        return None, at
    if t == 0xC2:
        return False, at
    if t == 0xC3:
        return True, at
    if t == 0xCA:
        return struct.unpack_from(">f", b, at)[0], at + 4
    if t == 0xCB:
        return struct.unpack_from(">d", b, at)[0], at + 8
    sizes = {0xCC: ">B", 0xCD: ">H", 0xCE: ">I", 0xCF: ">Q", 0xD0: ">b", 0xD1: ">h", 0xD2: ">i", 0xD3: ">q"}
    if t in sizes:
        fmt = sizes[t]
        return struct.unpack_from(fmt, b, at)[0], at + struct.calcsize(fmt)
    if t in (0xD9, 0xDA, 0xDB):
        fmt = {0xD9: ">B", 0xDA: ">H", 0xDB: ">I"}[t]
        n = struct.unpack_from(fmt, b, at)[0]
        at += struct.calcsize(fmt)
        return str(b[at:at + n], "utf-8"), at + n
    if t in (0xC4, 0xC5, 0xC6):
        fmt = {0xC4: ">B", 0xC5: ">H", 0xC6: ">I"}[t]
        n = struct.unpack_from(fmt, b, at)[0]
        at += struct.calcsize(fmt)
        return bytes(b[at:at + n]), at + n
    if t == 0xDC:
        return _array(b, at + 2, struct.unpack_from(">H", b, at)[0])
    if t == 0xDE:
        return _map(b, at + 2, struct.unpack_from(">H", b, at)[0])
    raise ValueError("the simulator sent something this package cannot read (0x%02x)" % t)


def _array(b, at, n):
    items = []
    for _ in range(n):
        item, at = _unpack(b, at)
        items.append(item)
    return items, at


def _map(b, at, n):
    items = {}
    for _ in range(n):
        key, at = _unpack(b, at)
        items[key], at = _unpack(b, at)
    return items, at


def send(sock, kind, header, payload=b""):
    h = pack(header)
    sock.sendall(struct.pack("<IBI", 5 + len(h) + len(payload), kind, len(h)) + h + payload)


def _read_exact(sock, count):
    buf = bytearray(count)
    view = memoryview(buf)
    got = 0
    while got < count:
        n = sock.recv_into(view[got:], count - got)
        if n == 0:
            raise ConnectionError("the simulator closed the connection")
        got += n
    return buf


def receive(sock):
    """One frame: (message number, header, payload)."""
    (length,) = struct.unpack("<I", _read_exact(sock, 4))
    if length < 5 or length > _MAX_FRAME:
        raise ConnectionError("a frame of %d bytes from the simulator" % length)
    body = _read_exact(sock, length)
    kind = body[0]
    (header_length,) = struct.unpack_from("<I", body, 1)
    header = unpack(bytes(body[5:5 + header_length]))
    return kind, header, bytes(body[5 + header_length:])
