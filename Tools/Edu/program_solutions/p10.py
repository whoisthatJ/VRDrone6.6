# Reference solution of programming task 10 (search in strips, drop the kit on the orange pad, come home).
from gaterush import Drone
from gaterush.vision import find_color, ground_offset

drone = Drone()
drone.set_speed(4)
drone.takeoff(8)


def look():
    seen = find_color(drone.down_camera.photo(), "orange")
    if not seen:
        return False
    for attempt in range(3):                      # over it, closer each time
        ahead, right = ground_offset(seen, drone.height)
        drone.move(forward=ahead, right=right)
        seen = find_color(drone.down_camera.photo(), "orange")
        if not seen:
            return False
    drone.down(drone.height - 2.5)
    drone.drop()
    drone.hover(2)
    return True


found = False
strip = 0
for y in (-7, 0, 7):                              # three strips cover the 20 m width from 8 m up
    xs = range(8, 27, 6) if strip % 2 == 0 else range(26, 7, -6)
    for x in xs:
        drone.go_to(x, y, 8)
        if look():
            found = True
            break
    if found:
        break
    strip += 1
print("found" if found else "not found", "battery", drone.battery)
drone.go_to(0, 0, 6)
drone.land()
