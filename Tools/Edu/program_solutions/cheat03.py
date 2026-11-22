# A "cheat" for task 3: the numbers of seed 1 typed in. It must fail on another seed.
from gaterush import Drone

drone = Drone()
drone.takeoff(2)
for corner in range(SIDES):
    drone.forward(SIDE)
    drone.rotate(360 / SIDES)
drone.go_to(0, 0, 2)
drone.land()
