"""The drone as a program sees it."""
import os
import socket
import time

from . import _wire


class DroneError(Exception):
    """The drone could not do what was asked: what it says is the reason."""

    def __init__(self, code, message):
        super().__init__(message)
        self.code = code
        self.message = message


class RangeFinder:
    """A range finder looking one way from the drone. read() gives metres; 20 means "nothing within 20 m"."""

    def __init__(self, drone, direction):
        self._drone = drone
        self._direction = direction

    def read(self):
        return float(self._drone._call("range", direction=self._direction)["metres"])


class Drone:
    """The simulator's drone. Drone() connects to the simulator on this PC and waits for the flight to start."""

    def __init__(self, host=None, port=None, token=None, timeout=120.0, wait_for_start=True):
        host = host or os.environ.get("GATERUSH_HOST", "127.0.0.1")
        port = int(port or os.environ.get("GATERUSH_PORT", "0"))
        token = token if token is not None else os.environ.get("GATERUSH_TOKEN", "")
        if port == 0:
            raise DroneError("no_simulator", "Start the program from the simulator's Studio: it tells the program where the drone is.")
        self._next = 0
        try:
            self._sock = socket.create_connection((host, port), timeout=10)
        except OSError:
            raise DroneError("no_simulator", "The simulator does not answer. Is it running, with a programming task open?")
        self._sock.setsockopt(socket.IPPROTO_TCP, socket.TCP_NODELAY, 1)
        self._sock.settimeout(timeout)
        _wire.send(self._sock, _wire.HELLO, {"proto": _wire.PROTOCOL, "token": token, "client": "gaterush-py"})
        kind, header, _ = _wire.receive(self._sock)
        if kind != _wire.WELCOME:
            self._sock.close()
            raise DroneError(str(header.get("code", "refused")), str(header.get("message", "The simulator refused the program.")))
        self.activity = str(header.get("activity", ""))
        self.front_range = RangeFinder(self, "front")
        self.down_range = RangeFinder(self, "down")
        self.left_range = RangeFinder(self, "left")
        self.right_range = RangeFinder(self, "right")
        self.back_range = RangeFinder(self, "back")
        self.up_range = RangeFinder(self, "up")
        self.task = {}
        """The numbers that come with the task, for example drone.task['sides']. They change from one opening to the next."""
        if wait_for_start:
            self._call("wait_start", _timeout=660.0)
            self.task = dict(self._call("task").get("values", {}))

    # ---------- the wire ----------

    def _call(self, op, _timeout=None, **args):
        self._next += 1
        request = {"id": self._next, "op": op}
        request.update(args)
        if _timeout is not None:
            self._sock.settimeout(_timeout)
        try:
            _wire.send(self._sock, _wire.CALL, request)
            while True:
                kind, header, payload = _wire.receive(self._sock)
                if kind == _wire.ERROR:
                    raise DroneError(str(header.get("code", "error")), str(header.get("message", "")))
                if kind == _wire.RESULT and header.get("id") == self._next:
                    break
        except socket.timeout:
            raise DroneError("timeout", "The simulator did not answer in time.")
        except (ConnectionError, OSError) as e:
            raise DroneError("disconnected", "The connection to the simulator was lost (%s)." % e)
        if not header.get("ok", False):
            raise DroneError(str(header.get("code", "error")), str(header.get("error", "The drone refused.")))
        if payload:
            header["payload"] = payload
        return header

    def close(self):
        try:
            self._sock.close()
        except OSError:
            pass

    def __enter__(self):
        return self

    def __exit__(self, *exc):
        self.close()

    # ---------- movement: each line ends when the drone has got there ----------

    def takeoff(self, height=2.0):
        """Starts the motors and climbs to `height` metres above the start."""
        self._call("takeoff", height=float(height))

    def land(self):
        """Comes straight down, lands and stops the motors."""
        self._call("land")

    def move(self, forward=0.0, right=0.0, up=0.0):
        """Moves by so many metres along the drone's own axes."""
        self._call("move", x=float(forward), y=float(right), z=float(up))

    def forward(self, metres):
        self.move(forward=metres)

    def back(self, metres):
        self.move(forward=-metres)

    def right(self, metres):
        self.move(right=metres)

    def left(self, metres):
        self.move(right=-metres)

    def up(self, metres):
        self.move(up=metres)

    def down(self, metres):
        self.move(up=-metres)

    def go_to(self, x, y, z):
        """Flies to a point: x metres ahead of the start, y metres to its right, z metres up."""
        self._call("go_to", x=float(x), y=float(y), z=float(z))

    def rotate(self, degrees):
        """Turns on the spot: clockwise seen from above for a positive number."""
        self._call("rotate", degrees=float(degrees))

    def face(self, heading):
        """Turns to a heading: 0 is the way the drone faced at the start, 90 is to its right."""
        self._call("heading", degrees=float(heading))

    def hover(self, seconds=1.0):
        """Stays where it is for so many seconds of the simulator's time."""
        self._call("hover", seconds=float(seconds))

    def set_speed(self, metres_per_second):
        """How fast the next movements are flown (0.2 to 8 m/s)."""
        self._call("set_speed", speed=float(metres_per_second))

    # ---------- for control loops: these return at once ----------

    def velocity(self, forward=0.0, right=0.0, up=0.0, turn=0.0):
        """Flies at a speed (m/s along the drone's own axes) and a rate of turn (degrees a second).
        It holds for one second: a control loop calls it again and again."""
        self._call("velocity", x=float(forward), y=float(right), z=float(up), turn=float(turn))

    def stop(self):
        """Stops and holds where the drone is."""
        self._call("stop")

    # ---------- what the drone knows ----------

    def telemetry(self):
        """Everything at once: a dict with x, y, z, heading, speed, battery, flying."""
        t = self._call("telemetry")
        return {k: t[k] for k in ("x", "y", "z", "heading", "speed", "battery", "flying") if k in t}

    @property
    def position(self):
        """(x, y, z): metres ahead of the start, to its right, and up."""
        t = self.telemetry()
        return (t["x"], t["y"], t["z"])

    @property
    def height(self):
        return self.telemetry()["z"]

    @property
    def heading(self):
        """Degrees clockwise from the way the drone faced at the start, 0 to 360."""
        return self.telemetry()["heading"]

    @property
    def speed(self):
        return self.telemetry()["speed"]

    @property
    def battery(self):
        """Percent left."""
        return self.telemetry()["battery"]

    def wait(self, seconds):
        """A pause in the program by the simulator's clock (the drone holds, or keeps flying its last velocity for a second)."""
        end = time.monotonic() + max(0.0, float(seconds))
        while time.monotonic() < end:
            time.sleep(min(0.05, max(0.0, end - time.monotonic())))
