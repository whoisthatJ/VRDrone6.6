# A check, not a task's solution: a mission of five waypoints with a take-off and a landing is uploaded over MAVLink
# with pymavlink, read back and compared, then flown in AUTO. Run it on programming task 9 (the one that allows MAVLink).
import math
import time

from pymavlink import mavutil

link = mavutil.mavlink_connection("udpin:127.0.0.1:14551")
link.wait_heartbeat(timeout=30)
M = mavutil.mavlink


def position():
    return link.recv_match(type="GLOBAL_POSITION_INT", blocking=True, timeout=5)


home = position()
lat0, lon0 = home.lat, home.lon


def at(north, east):
    return (lat0 + int(round(north / 111319.5 * 1e7)), lon0 + int(round(east / (111319.5 * math.cos(math.radians(lat0 / 1e7))) * 1e7)))


# (command, hold seconds, latitude, longitude, height); item 0 is the home position, as ArduPilot keeps it.
plan = [(M.MAV_CMD_NAV_WAYPOINT, 0, lat0, lon0, 0.0), (M.MAV_CMD_NAV_TAKEOFF, 0, lat0, lon0, 4.0)]
for north, east, hold in ((8, 0, 0), (8, 8, 2), (0, 8, 0), (-6, 4, 0), (-6, -4, 0)):
    plan.append((M.MAV_CMD_NAV_WAYPOINT, hold) + at(north, east) + (4.0,))
plan.append((M.MAV_CMD_NAV_RETURN_TO_LAUNCH, 0, 0, 0, 0.0))

link.mav.mission_count_send(link.target_system, link.target_component, len(plan))
sent = 0
while True:
    m = link.recv_match(type=["MISSION_REQUEST_INT", "MISSION_REQUEST", "MISSION_ACK"], blocking=True, timeout=5)
    if m is None:
        raise SystemExit("the upload was not answered")
    if m.get_type() == "MISSION_ACK":
        print("upload acknowledged:", m.type == 0, "items sent:", sent)
        break
    command, hold, lat, lon, alt = plan[m.seq]
    link.mav.mission_item_int_send(link.target_system, link.target_component, m.seq, M.MAV_FRAME_GLOBAL_RELATIVE_ALT_INT, command,
                                   0, 1, hold, 0, 0, 0, lat, lon, alt)
    sent += 1

link.mav.mission_request_list_send(link.target_system, link.target_component)
count = link.recv_match(type="MISSION_COUNT", blocking=True, timeout=5).count
back = []
for seq in range(count):
    link.mav.mission_request_int_send(link.target_system, link.target_component, seq)
    item = link.recv_match(type="MISSION_ITEM_INT", blocking=True, timeout=5)
    back.append((item.command, int(item.param1), item.x, item.y, round(item.z, 2)))
link.mav.mission_ack_send(link.target_system, link.target_component, 0)
# The home item is the drone's own; the rest must be what was sent.
same = count == len(plan) and all(back[i] == (plan[i][0], plan[i][1], plan[i][2], plan[i][3], round(plan[i][4], 2)) for i in range(1, count))
print("items read back:", count, "unchanged:", same)
if not same:
    for i in range(count):
        print(i, plan[i] if i < len(plan) else None, back[i])

link.set_mode("GUIDED")
time.sleep(0.5)
link.mav.command_long_send(link.target_system, link.target_component, M.MAV_CMD_COMPONENT_ARM_DISARM, 0, 1, 0, 0, 0, 0, 0, 0)
time.sleep(1.5)
link.mav.command_long_send(link.target_system, link.target_component, M.MAV_CMD_NAV_TAKEOFF, 0, 0, 0, 0, 0, 0, 0, 4)
while position().relative_alt < 3500:
    pass
link.set_mode("AUTO")
seen = []
started = time.time()
while time.time() - started < 200:
    m = link.recv_match(type=["MISSION_CURRENT", "GLOBAL_POSITION_INT"], blocking=True, timeout=5)
    if m is None:
        break
    if m.get_type() == "MISSION_CURRENT" and (not seen or seen[-1] != m.seq):
        seen.append(m.seq)
        print("flying item", m.seq, flush=True)
    if m.get_type() == "GLOBAL_POSITION_INT" and len(seen) >= 5 and m.relative_alt < 450:
        break
print("items flown:", seen, flush=True)
time.sleep(4)
