# Reference solution of programming task 9 (MAVLink: arm, take off, fly a triangle, land) with pymavlink.
import math
import time

from pymavlink import mavutil

from gaterush import task

side, height = task()["side"], task()["height"]
link = mavutil.mavlink_connection("udpin:127.0.0.1:14551")
link.wait_heartbeat(timeout=30)
print("heartbeat from system", link.target_system)


def position():
    return link.recv_match(type="GLOBAL_POSITION_INT", blocking=True, timeout=5)


def command(number, *params):
    values = list(params) + [0] * (7 - len(params))
    link.mav.command_long_send(link.target_system, link.target_component, number, 0, *values)
    ack = link.recv_match(type="COMMAND_ACK", blocking=True, timeout=5)
    return ack is not None and ack.result == 0


home = position()
lat0, lon0 = home.lat / 1e7, home.lon / 1e7
link.set_mode("GUIDED")
time.sleep(0.5)
command(mavutil.mavlink.MAV_CMD_COMPONENT_ARM_DISARM, 1)
time.sleep(1.5)
command(mavutil.mavlink.MAV_CMD_NAV_TAKEOFF, 0, 0, 0, 0, 0, 0, height)
while position().relative_alt / 1000.0 < height - 0.3:
    pass


def fly_to(north, east):
    lat = lat0 + north / 111319.5
    lon = lon0 + east / (111319.5 * math.cos(math.radians(lat0)))
    link.mav.set_position_target_global_int_send(
        0, link.target_system, link.target_component, mavutil.mavlink.MAV_FRAME_GLOBAL_RELATIVE_ALT_INT, 0b0000111111111000,
        int(lat * 1e7), int(lon * 1e7), height, 0, 0, 0, 0, 0, 0, 0, 0)
    while True:
        p = position()
        d_north = (p.lat / 1e7 - lat) * 111319.5
        d_east = (p.lon / 1e7 - lon) * 111319.5 * math.cos(math.radians(lat0))
        if math.hypot(d_north, d_east) < 0.15 and abs(p.vx) + abs(p.vy) < 15:
            return


fly_to(side, 0)
print("north corner")
fly_to(side, side)
print("north-east corner")
fly_to(0, 0)
link.set_mode("LAND")
print("landing")
while position().relative_alt > 150:
    pass
time.sleep(3)
