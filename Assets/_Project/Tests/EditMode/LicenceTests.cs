using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using NUnit.Framework;
using Ushqyr.Edu;

namespace Ushqyr.Tests
{
    /// <summary>The offline licence (EDU_PLAN §10): issued for one PC, refused on another, refused when edited, expired, or with the clock turned back.</summary>
    public class LicenceTests
    {
        private static Dictionary<string, string> Pc(string seed) => LicenseCheck.Fingerprint(new Dictionary<string, string>
        {
            ["unity"] = "u-" + seed, ["cpu"] = "Intel i5 " + seed, ["model"] = "OptiPlex " + seed, ["machine_guid"] = "guid-" + seed, ["board"] = "board-" + seed, ["bios"] = "1.0." + seed, ["mac"] = "AABBCC" + seed,
        });

        private static LicenceRequest Request(string seat, Dictionary<string, string> pc) => new LicenceRequest { Seat = seat, Version = "1.5", Created = "2026-11-23", Fingerprint = pc };

        [Test]
        public void ALicence_IsGoodOnItsPc_AndNowhereElse()
        {
            using (RSA key = RSA.Create(2048))
            using (RSA other = RSA.Create(2048))
            {
                RSAParameters pub = key.ExportParameters(false), foreign = other.ExportParameters(false);
                Dictionary<string, string> pc = Pc("001"), second = Pc("002");
                var today = new DateTime(2026, 11, 23, 10, 0, 0);
                string file = Licence.Issue(Request("Seat 1", pc), "№ 12 мектеп", new[] { "training", "soccer" }, "2027-06-30", "2027-06-30", key, today);

                Assert.AreEqual(LicenceStatus.Valid, Licence.Check(file, pub.Modulus, pub.Exponent, pc, today, DateTime.MinValue, out Licence l));
                Assert.AreEqual("№ 12 мектеп", l.Customer);
                Assert.AreEqual("Seat 1", l.Seat);
                Assert.IsTrue(l.Has("soccer"));
                Assert.IsFalse(l.Has("programming"));
                Assert.AreEqual(5, l.Need, "seven identifiers: five must still be the same");

                // Another PC; a key that is not the vendor's; a build with no key in it.
                Assert.AreEqual(LicenceStatus.OtherPc, Licence.Check(file, pub.Modulus, pub.Exponent, second, today, DateTime.MinValue, out _));
                Assert.AreEqual(LicenceStatus.BadSignature, Licence.Check(file, foreign.Modulus, foreign.Exponent, pc, today, DateTime.MinValue, out _));
                Assert.AreEqual(LicenceStatus.NotEnforced, Licence.Check(file, null, null, pc, today, DateTime.MinValue, out _));
                Assert.AreEqual(LicenceStatus.Missing, Licence.Check("", pub.Modulus, pub.Exponent, pc, today, DateTime.MinValue, out _));
                Assert.AreEqual(LicenceStatus.Unreadable, Licence.Check("{\"x\":1}", pub.Modulus, pub.Exponent, pc, today, DateTime.MinValue, out _));
                Assert.AreEqual(LicenceStatus.Unreadable, Licence.Check("not a file", pub.Modulus, pub.Exponent, pc, today, DateTime.MinValue, out _));

                // Edited: more modules, a later date, another customer. Each breaks the signature.
                foreach (string[] change in new[] { new[] { "modules=training,soccer", "modules=training,soccer,programming" }, new[] { "2027-06-30", "2099-06-30" }, new[] { "№ 12", "№ 13" } })
                {
                    Assert.IsTrue(file.Contains(change[0]), change[0]);
                    Assert.AreEqual(LicenceStatus.BadSignature, Licence.Check(file.Replace(change[0], change[1]), pub.Modulus, pub.Exponent, pc, today, DateTime.MinValue, out Licence none), change[1]);
                    Assert.IsNull(none, "nothing of an unsigned text is believed");
                }

                // The last day is still good; the day after is not. No end date is for ever.
                Assert.AreEqual(LicenceStatus.Valid, Licence.Check(file, pub.Modulus, pub.Exponent, pc, new DateTime(2027, 6, 30, 23, 0, 0), DateTime.MinValue, out _));
                Assert.AreEqual(LicenceStatus.Expired, Licence.Check(file, pub.Modulus, pub.Exponent, pc, new DateTime(2027, 7, 1, 0, 30, 0), DateTime.MinValue, out _));
                string forEver = Licence.Issue(Request("Seat 1", pc), "School", Licence.AllModules, "", "2028-01-01", key, today);
                Assert.AreEqual(LicenceStatus.Valid, Licence.Check(forEver, pub.Modulus, pub.Exponent, pc, new DateTime(2040, 1, 1), DateTime.MinValue, out _));

                // The clock: a day's slack, then "turned back", which also stops an expired licence being revived.
                DateTime seen = new DateTime(2027, 7, 20);
                Assert.AreEqual(LicenceStatus.Valid, Licence.Check(forEver, pub.Modulus, pub.Exponent, pc, seen.AddHours(-20), seen, out _));
                Assert.AreEqual(LicenceStatus.ClockTurnedBack, Licence.Check(forEver, pub.Modulus, pub.Exponent, pc, seen.AddDays(-3), seen, out _));
                Assert.AreEqual(LicenceStatus.ClockTurnedBack, Licence.Check(file, pub.Modulus, pub.Exponent, pc, new DateTime(2027, 6, 1), seen, out _));
            }
        }

        [Test]
        public void ALicence_SurvivesAChangedPart_ButNotAnotherPc()
        {
            using (RSA key = RSA.Create(2048))
            {
                RSAParameters pub = key.ExportParameters(false);
                var today = new DateTime(2026, 11, 23);
                Dictionary<string, string> pc = Pc("001");
                string file = Licence.Issue(Request("Seat 1", pc), "School", Licence.AllModules, "", "", key, today);
                // A new network card and a BIOS update: two of seven changed.
                var repaired = new Dictionary<string, string>(pc) { ["mac"] = "0000000000000000", ["bios"] = "1111111111111111" };
                Assert.AreEqual(LicenceStatus.Valid, Licence.Check(file, pub.Modulus, pub.Exponent, repaired, today, DateTime.MinValue, out _));
                // A third change is one too many.
                repaired["board"] = "2222222222222222";
                Assert.AreEqual(LicenceStatus.OtherPc, Licence.Check(file, pub.Modulus, pub.Exponent, repaired, today, DateTime.MinValue, out _));
                // A PC of the same model from the same batch shares the processor and the model, nothing else.
                var twin = new Dictionary<string, string>(Pc("002")) { ["cpu"] = pc["cpu"], ["model"] = pc["model"] };
                Assert.AreEqual(LicenceStatus.OtherPc, Licence.Check(file, pub.Modulus, pub.Exponent, twin, today, DateTime.MinValue, out _));
            }
        }

        [Test]
        public void ARoom_IsActivatedInOneGo()
        {
            using (RSA key = RSA.Create(2048))
            {
                RSAParameters pub = key.ExportParameters(false);
                var today = new DateTime(2026, 11, 23);
                var pcs = new List<Dictionary<string, string>>();
                var requests = new List<LicenceRequest>();
                for (int i = 1; i <= 12; i++)
                {
                    pcs.Add(Pc(i.ToString("000")));
                    requests.Add(Request("Орын " + i, pcs[i - 1]));
                }
                // The teacher's PC gathers the requests into one file; the vendor answers with one file.
                string bundle = LicenceRequest.Bundle(requests);
                List<LicenceRequest> read = LicenceRequest.ReadAny(bundle);
                Assert.AreEqual(12, read.Count);
                Assert.AreEqual("Орын 7", read[6].Seat);
                Assert.AreEqual(1, LicenceRequest.ReadAny(Json.Write(requests[0].ToJson())).Count, "one request alone is read the same way");
                var files = new List<string>();
                foreach (LicenceRequest r in read) files.Add(Licence.Issue(r, "School", new[] { "training" }, "", "", key, today));
                string answer = Licence.Bundle(files);
                Assert.AreEqual(12, Licence.SplitAny(answer).Count);
                // Every seat finds its own licence in the answer, and it is good there and only there.
                for (int i = 0; i < 12; i++)
                {
                    string mine = Licence.PickFor(answer, pcs[i]);
                    Assert.IsNotNull(mine, "seat " + (i + 1));
                    Assert.AreEqual(LicenceStatus.Valid, Licence.Check(mine, pub.Modulus, pub.Exponent, pcs[i], today, DateTime.MinValue, out Licence l));
                    Assert.AreEqual("Орын " + (i + 1), l.Seat);
                    Assert.AreEqual(LicenceStatus.OtherPc, Licence.Check(mine, pub.Modulus, pub.Exponent, pcs[(i + 1) % 12], today, DateTime.MinValue, out _));
                }
                Assert.IsNull(Licence.PickFor(answer, Pc("999")), "a PC that asked for nothing gets nothing");
                Assert.Throws<FormatException>(() => LicenceRequest.ReadAny("{\"product\":\"something-else\",\"fingerprint\":{\"a\":\"b\"}}"));
            }
        }
    }
}
