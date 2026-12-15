using System;
using System.Collections.Generic;
using NUnit.Framework;
using Ushqyr.Edu;
using Ushqyr.Flight;

namespace Ushqyr.Tests
{
    /// <summary>Thin air (LOCATIONS_PLAN.md §10): the same quad at the height of a mountain lake, and unchanged at sea level.</summary>
    public class ThinAirTests
    {
        private const float Dt = 0.001f;
        private static float Ratio(double metres) => (float)(LocationProfile.StandardDensity(metres) / LocationProfile.SeaLevelDensity);

        private static IEnumerable<QuadProfile> Quads() { yield return QuadProfile.Race5Inch; yield return QuadProfile.Freestyle5Inch; yield return QuadProfile.Whoop65; }

        private static QuadState Fly(in QuadProfile p, in PilotInput input, float seconds)
        {
            var s = QuadState.AtRest(new Vec3(0f, 10f, 0f), Quat.Identity);
            float speed = MotorModel.HoverSpeed(p.Motors, p.Mass * 9.81f);
            for (int i = 0; i < 4; i++) s.MotorSpeed[i] = speed;
            s.Armed = true;
            int n = (int)MathF.Round(seconds / Dt);
            for (int i = 0; i < n; i++) QuadSimulator.Step(ref s, input, p, Dt);
            return s;
        }

        [Test]
        public void AirThinsWithHeightAsTheStandardAtmosphereSays()
        {
            Assert.AreEqual(1f, Ratio(0), 0.001f);
            Assert.AreEqual(0.957 / 1.225, Ratio(2500), 0.002);          // the standard atmosphere's table at 2,500 m
            Assert.Greater(Ratio(-28), 1f);                              // the Caspian's shore is below sea level
        }

        [Test]
        public void SeaLevelChangesNothing()
        {
            foreach (var quad in Quads())
            {
                var stick = PilotInput.Armed(0.6f);
                stick.Pitch = 0.2f;
                QuadState a = Fly(quad, stick, 1f), b = Fly(quad.InAir(1f), stick, 1f);
                Assert.AreEqual(a.Position.x, b.Position.x); Assert.AreEqual(a.Position.y, b.Position.y); Assert.AreEqual(a.Position.z, b.Position.z);
                Assert.AreEqual(a.Velocity.y, b.Velocity.y); Assert.AreEqual(a.AngularVelocity.x, b.AngularVelocity.x);
                Assert.AreEqual(quad.Motors.MaxThrustPerMotor, quad.InAir(0f).Motors.MaxThrustPerMotor, "a place with no density");
            }
        }

        [Test]
        public void AtTwoAndAHalfThousandMetresThereIsAFifthLessThrustAndMoreThrottleToHover()
        {
            foreach (var quad in Quads())
            {
                QuadProfile high = quad.InAir(Ratio(2500));
                float weight = quad.Mass * 9.81f;
                Assert.That(high.Motors.MaxThrustPerMotor / quad.Motors.MaxThrustPerMotor, Is.InRange(0.77f, 0.80f));
                // thrust goes with density times speed squared: the motors must turn 1/sqrt(density) faster to hold the weight
                Assert.AreEqual(MotorModel.HoverSpeed(quad.Motors, weight) / MathF.Sqrt(Ratio(2500)), MotorModel.HoverSpeed(high.Motors, weight), 1e-4f);

                // the sea-level hover throttle sinks up there, the new one holds
                QuadState sinks = Fly(high, PilotInput.Armed(MotorModel.HoverCommand(quad.Motors, weight)), 2f);
                QuadState holds = Fly(high, PilotInput.Armed(MotorModel.HoverCommand(high.Motors, weight)), 2f);
                Assert.Less(sinks.Position.y, 9f);
                Assert.AreEqual(10f, holds.Position.y, 0.1f);

                // full throttle: a slower climb away
                Assert.Less(Fly(high, PilotInput.Armed(1f), 0.5f).Velocity.y, Fly(quad, PilotInput.Armed(1f), 0.5f).Velocity.y * 0.9f);
            }
        }

        [Test]
        public void TheBotsEnvelopeKnowsOfIt()
        {
            var low = new Ushqyr.AI.FlightEnvelope(QuadProfile.Race5Inch);
            var high = new Ushqyr.AI.FlightEnvelope(QuadProfile.Race5Inch.InAir(Ratio(2500)));
            Assert.Less(high.ThrustToWeight, low.ThrustToWeight * 0.8f);
            Assert.Less(high.Lateral(15f), low.Lateral(15f));
        }
    }
}
