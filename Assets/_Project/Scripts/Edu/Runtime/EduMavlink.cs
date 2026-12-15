using System;
using System.Collections.Generic;
using Ushqyr.Flight;
using Ushqyr.Vehicle;
using UnityEngine;

namespace Ushqyr.Edu
{
    /// <summary>
    /// MAVLink for the drone that is being flown (EDU_PLAN §8, D8/D19): while an attempt whose task allows it is in
    /// flight, the simulator presents the drone as an ArduPilot quadrotor on UDP, to a ground station at port 14550
    /// and to a program at port 14551 of this PC. What comes in becomes commands of the simulator's own autopilot
    /// (<see cref="MavDrone"/>); the drone's state goes out as telemetry. Only this PC is listened to.
    /// <para>Every use of arming, take-off and "go to" over MAVLink is noted in the recording, so a task can ask
    /// that they were used.</para>
    /// </summary>
    public sealed class EduMavlink : MonoBehaviour
    {
        public const int GroundStationPort = 14550, ProgramPort = 14551;
        public const string Allowed = "mavlink", ArmNote = "mav_arm", TakeoffNote = "mav_takeoff", GoToNote = "mav_goto";
        /// <summary>Where a hand-built venue stands on the map: the EXPO site in Astana. A generated real place has an origin of its own.</summary>
        public const double OriginLat = 51.0893, OriginLon = 71.4161;
        public const float OriginAlt = 350f;

        private static EduMavlink _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (_instance != null) return;
            var go = new GameObject("MAVLink");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<EduMavlink>();
        }

        public static EduMavlink Instance => _instance;

        private EduActivityRunner _for;
        private MavDrone _drone;
        private MavlinkEndpoint _endpoint;
        private int _arms, _takeoffs, _goTos;

        /// <summary>True while a drone is presented over MAVLink.</summary>
        public bool Serving => _endpoint != null;
        public int Received => _endpoint != null ? _endpoint.Received : 0;

        /// <summary>The MAVLink system id of this seat: 1 to 250, from the seat's name, so the drones of a room differ.</summary>
        public static byte SystemId()
        {
            uint hash = 2166136261u;
            foreach (char c in EduSession.SeatName ?? "") hash = (hash ^ c) * 16777619u;
            return (byte)(1 + hash % 250u);
        }

        private static bool Wanted(EduActivityRunner runner)
        {
            if (runner == null || runner.State != EduActivityRunner.Phase.Flying) return false;
            Dictionary<string, object> program = Json.Obj(runner.Activity.Raw, "program");
            List<object> allowed = program != null ? Json.Arr(program, "allowed") : null;
            return allowed != null && allowed.Contains(Allowed);
        }

        private void Close()
        {
            _endpoint?.Dispose();
            _endpoint = null;
            _drone = null;
            _for = null;
        }

        private void OnDestroy()
        {
            Close();
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            EduActivityRunner runner = EduActivityRunner.Current;
            if (!Wanted(runner))
            {
                if (_endpoint != null) Close();
                return;
            }
            QuadVehicle vehicle = runner.Vehicle;
            EduFlight flight = vehicle != null ? vehicle.GetComponent<EduFlight>() : null;
            if (flight == null) return;
            if (_endpoint == null || _for != runner)
            {
                Close();
                _for = runner;
                var place = FindAnyObjectByType<Ushqyr.Geo.GeoLocationRoot>();
                _drone = place != null
                    ? new MavDrone(flight.Autopilot, place.originLat, place.originLon, (float)place.originAlt, true)
                    : new MavDrone(flight.Autopilot, OriginLat, OriginLon, OriginAlt);
                try
                {
                    _endpoint = new MavlinkEndpoint(_drone, SystemId(), GroundStationPort);
                    _endpoint.AddPeer("127.0.0.1", ProgramPort);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[Edu] MAVLink could not be opened: " + e.Message);
                    Close();
                    return;
                }
                _arms = _takeoffs = _goTos = 0;
            }
            // The program (or the ground station) is the pilot of this flight.
            flight.PilotPresent = false;
            _drone.Sync(vehicle.State, flight.Sensors, 13.2f + 3.6f * flight.Battery);
            _endpoint.Poll(Time.realtimeSinceStartupAsDouble);
            flight.ArmRequested = _drone.ArmRequested;

            EduRecorder recorder = vehicle.GetComponent<EduRecorder>();
            if (recorder == null) return;
            for (; _arms < _drone.Arms; _arms++) recorder.Event(ArmNote);
            for (; _takeoffs < _drone.Takeoffs; _takeoffs++) recorder.Event(TakeoffNote);
            for (; _goTos < _drone.GoTos; _goTos++) recorder.Event(GoToNote);
        }
    }
}
