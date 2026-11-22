# Reference solution of programming task 3 (polygon): the numbers come with the task.
from gaterush import Drone

drone = Drone()
sides = int(drone.task["sides"])
side = drone.task["side"]
drone.takeoff(2)
for corner in range(sides):
    drone.forward(side)
    drone.rotate(360 / sides)
drone.go_to(0, 0, 2)
drone.land()
