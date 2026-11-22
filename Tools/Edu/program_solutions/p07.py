# Reference solution of programming task 7 (find the red pad among three and land on it).
from gaterush import Drone
from gaterush.vision import find_color, ground_offset

drone = Drone()
drone.takeoff(4)
for pad in (1, 2, 3):
    drone.go_to(drone.task["pad%d_x" % pad], drone.task["pad%d_y" % pad], 4)
    seen = find_color(drone.down_camera.photo(), "red")
    if seen and seen.share > 0.01:
        ahead, right = ground_offset(seen, drone.height)
        print("red pad", pad, "is", round(ahead, 2), "m ahead and", round(right, 2), "m to the right")
        drone.move(forward=ahead, right=right)
        break
drone.land()
