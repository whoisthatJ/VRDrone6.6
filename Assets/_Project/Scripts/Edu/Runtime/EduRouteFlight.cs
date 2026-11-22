using System;
using System.Collections.Generic;
using Ushqyr.Flight;
using Ushqyr.Vehicle;
using UnityEngine;

namespace Ushqyr.Edu
{
    /// <summary>
    /// Flies a route planned on the map (EDU_PLAN §8): the motors are armed, the drone takes off to the height of the
    /// first point, the simulator's own autopilot flies the points, taking a photo or letting the load go where the
    /// route says, and the drone lands: at the last point if the route says so, at the start otherwise.
    /// </summary>
    public sealed class EduRouteFlight : MonoBehaviour
    {
        public const string Allowed = "route", UploadNote = "route_upload";

        private static EduRouteFlight _instance;

        public static EduRouteFlight Instance
        {
            get
            {
                if (_instance != null) return _instance;
                var go = new GameObject("Route Flight");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<EduRouteFlight>();
                return _instance;
            }
        }

        private enum Stage { None, TakeOff, Route, Home, Down }

        private EduActivityRunner _for;
        private Stage _stage;
        private List<Waypoint> _waypoints;
        private FlightFrame _frame;
        private int _reached;

        /// <summary>True from the upload until the drone is down again.</summary>
        public bool Flying => _stage != Stage.None;
        /// <summary>Said when the drone has reached a point of the route (counted from 1).</summary>
        public event Action<int> Reached;

        /// <summary>The route the drone holds, as it would be read back from it; null when it holds none.</summary>
        public RoutePlan Held => _waypoints != null ? RoutePlan.FromWaypoints(_waypoints, _frame) : null;

        /// <summary>Gives the route to the drone of an attempt that has just started, and sets it off.</summary>
        public bool Fly(EduActivityRunner runner, RoutePlan plan)
        {
            if (runner == null || runner.State != EduActivityRunner.Phase.Flying || runner.Vehicle == null || plan == null || plan.Points.Count == 0) return false;
            EduFlight flight = runner.Vehicle.GetComponent<EduFlight>();
            if (flight == null) return false;
            _for = runner;
            _frame = runner.Frame;
            _waypoints = plan.ToWaypoints(_frame);
            _reached = 0;
            flight.PilotPresent = false;
            flight.ArmRequested = true;
            flight.Autopilot.Takeoff(runner.Vehicle.State, (float)plan.Points[0].Z, _frame.Y);
            _stage = Stage.TakeOff;
            EduRecorder recorder = runner.Vehicle.GetComponent<EduRecorder>();
            if (recorder != null) recorder.Event(UploadNote, plan.Points.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return true;
        }

        /// <summary>Takes the route from the autopilot: the drone holds where it is.</summary>
        public void StopRoute()
        {
            if (_stage == Stage.None) return;
            _stage = Stage.None;
            if (_for == null || _for.Vehicle == null) return;
            EduFlight flight = _for.Vehicle.GetComponent<EduFlight>();
            if (flight != null && !flight.Autopilot.Landed) flight.Autopilot.Hold(_for.Vehicle.State);
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            if (_stage == Stage.None) return;
            EduActivityRunner runner = EduActivityRunner.Current;
            if (runner == null || runner != _for || runner.State != EduActivityRunner.Phase.Flying || runner.Vehicle == null)
            {
                _stage = Stage.None;
                return;
            }
            QuadVehicle vehicle = runner.Vehicle;
            EduFlight flight = vehicle.GetComponent<EduFlight>();
            if (flight == null)
            {
                _stage = Stage.None;
                return;
            }
            Autopilot ap = flight.Autopilot;
            flight.PilotPresent = false;
            switch (_stage)
            {
                case Stage.TakeOff:
                    if (!vehicle.State.Armed || ap.Mode == GuidedMode.Takeoff) break;
                    if (ap.StartMission(_waypoints)) _stage = Stage.Route;
                    else _stage = Stage.Home;
                    break;
                case Stage.Route:
                    while (ap.TryTakeAction(out int _, out WaypointAction action))
                    {
                        if (action == WaypointAction.Photo)
                        {
                            EduGimbal gimbal = vehicle.GetComponent<EduGimbal>();
                            if (gimbal != null && gimbal.enabled) gimbal.TakePhoto();
                            else vehicle.GetComponent<EduRecorder>()?.Event("photo");
                        }
                        else if (action == WaypointAction.Drop)
                        {
                            EduPayload load = vehicle.GetComponent<EduPayload>();
                            if (load != null && load.enabled) load.Drop();
                        }
                    }
                    for (int done = ap.Mode == GuidedMode.Mission ? ap.MissionIndex : _waypoints.Count; _reached < done; _reached++) Reached?.Invoke(_reached + 1);
                    if (ap.Mode == GuidedMode.Mission) break;
                    // The points are flown. A route that does not end with a landing comes home.
                    if (ap.Mode == GuidedMode.Land || ap.Landed) _stage = Stage.Down;
                    else
                    {
                        ap.Return();
                        _stage = Stage.Home;
                    }
                    break;
                case Stage.Home:
                    if (ap.Landed) _stage = Stage.Down;
                    else if (ap.Mode != GuidedMode.Return && ap.Mode != GuidedMode.Land) ap.Return();
                    break;
                case Stage.Down:
                    if (!ap.Landed) break;
                    flight.ArmRequested = false;
                    _stage = Stage.None;
                    break;
            }
        }
    }
}
