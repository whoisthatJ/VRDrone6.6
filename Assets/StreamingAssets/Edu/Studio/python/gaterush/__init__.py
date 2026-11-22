"""Fly the simulator's drone from a Python program.

    from gaterush import Drone

    drone = Drone()            # connects to the simulator on this PC
    drone.takeoff(2.0)         # up to 2 m; the line finishes when the drone is there
    drone.forward(5)
    drone.rotate(90)           # degrees, clockwise seen from above
    print(drone.height, drone.battery)
    drone.land()

Every movement waits until the drone has got there, so a program reads from top to bottom.
Distances are metres. The drone's own axes: x ahead (the way it faced at the start), y to the right, z up.
"""
from .drone import Camera, Drone, DroneError, Marker, RangeFinder

__all__ = ["Camera", "Drone", "DroneError", "Marker", "RangeFinder"]
__version__ = "0.1.0"
