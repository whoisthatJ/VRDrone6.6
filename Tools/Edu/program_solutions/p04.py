# Reference solution of programming task 4 (climb to a reading, report the battery).
from gaterush import Drone

drone = Drone()
target = drone.task["target"]
drone.takeoff(1.5)
while True:
    reading = drone.down_range.read()
    if abs(target - reading) < 0.1:
        break
    drone.up(target - reading)
drone.hover(3)
print("battery", drone.battery)
drone.land()
