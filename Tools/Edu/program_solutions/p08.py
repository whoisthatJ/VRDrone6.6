# Reference solution of programming task 8 (treasure hunt along a chain of markers).
from gaterush import Drone

drone = Drone()
drone.takeoff(3)
while True:
    marker = drone.down_camera.read_marker()
    if marker is None:
        print("no marker here")
        break
    drone.move(forward=marker.ahead, right=marker.right)   # over its middle before going on
    print(marker)
    if marker.name == "treasure":
        break
    drone.face(marker.heading)
    drone.forward(marker.distance)
drone.land()
