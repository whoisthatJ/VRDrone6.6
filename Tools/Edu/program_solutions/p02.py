# Reference solution of programming task 2 (square).
from gaterush import Drone

drone = Drone()
drone.takeoff(2)
for corner in range(4):
    drone.forward(5)
    drone.rotate(90)
drone.go_to(0, 0, 2)
drone.land()
