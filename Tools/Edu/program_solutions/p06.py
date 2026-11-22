# Reference solution of programming task 6 (stop 1.5 m before a wall at an unknown distance).
from gaterush import Drone

drone = Drone()
drone.takeoff(2)
while True:
    ahead = drone.front_range.read()
    if abs(ahead - 1.5) < 0.08:
        break
    drone.forward(min(3.0, ahead - 1.5))
drone.hover(3)
drone.land()
