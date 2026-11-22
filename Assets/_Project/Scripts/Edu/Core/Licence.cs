using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Ushqyr.Edu
{
    /// <summary>What a check of a licence came to.</summary>
    public enum LicenceStatus
    {
        /// <summary>This build has no public key in it: licences are not asked for (a development build).</summary>
        NotEnforced,
        Valid,
        /// <summary>No licence file on this PC.</summary>
        Missing,
        /// <summary>The file is not a licence, or is damaged.</summary>
        Unreadable,
        /// <summary>The licence was changed after it was issued, or issued by somebody else.</summary>
        BadSignature,
        /// <summary>The licence was issued for another PC.</summary>
        OtherPc,
        Expired,
        /// <summary>The PC's clock stands before a time it has already seen: it was turned back.</summary>
        ClockTurnedBack,
    }

    /// <summary>The seat's request: who asks, and the PC's fingerprint (hashes only, never the identifiers themselves).</summary>
    public sealed class LicenceRequest
    {
        public const int Format = 1;
        public const string Extension = ".ushqyr-request", BundleExtension = ".ushqyr-requests";

        public string Seat = "", Version = "", Created = "";
        public Dictionary<string, string> Fingerprint = new Dictionary<string, string>();

        public Dictionary<string, object> ToJson()
        {
            var print = new Dictionary<string, object>();
            foreach (KeyValuePair<string, string> kv in Fingerprint) print[kv.Key] = kv.Value;
            return new Dictionary<string, object> { ["format"] = (double)Format, ["product"] = Licence.Product, ["seat"] = Seat, ["version"] = Version, ["created"] = Created, ["fingerprint"] = print };
        }

        public static LicenceRequest Parse(Dictionary<string, object> o)
        {
            if (o == null || Json.Str(o, "product", "") != Licence.Product) throw new FormatException("this is not a licence request of the simulator");
            var r = new LicenceRequest { Seat = Json.Str(o, "seat", ""), Version = Json.Str(o, "version", ""), Created = Json.Str(o, "created", "") };
            Dictionary<string, object> print = Json.Obj(o, "fingerprint");
            if (print == null || print.Count == 0) throw new FormatException("the request has no fingerprint");
            foreach (KeyValuePair<string, object> kv in print) r.Fingerprint[kv.Key] = kv.Value as string ?? "";
            return r;
        }

        /// <summary>The requests of a whole room in one file, for the vendor.</summary>
        public static string Bundle(IEnumerable<LicenceRequest> requests)
        {
            var list = new List<object>();
            foreach (LicenceRequest r in requests) list.Add(r.ToJson());
            return Json.Write(new Dictionary<string, object> { ["format"] = (double)Format, ["product"] = Licence.Product, ["requests"] = list });
        }

        /// <summary>Reads one request or a bundle of them.</summary>
        public static List<LicenceRequest> ReadAny(string text)
        {
            Dictionary<string, object> o = Json.ParseObject(text);
            var result = new List<LicenceRequest>();
            List<object> many = Json.Arr(o, "requests");
            if (many == null) result.Add(Parse(o));
            else foreach (object item in many) result.Add(Parse(item as Dictionary<string, object>));
            return result;
        }
    }

    /// <summary>
    /// The offline licence of a workstation (EDU_PLAN §10, D10): a text signed by the vendor that names the customer,
    /// the PC it is for (its fingerprint), the modules, and until when it and its updates are good. The simulator holds
    /// only the public half of the key and uses no network. A licence stays good when some part of the PC was
    /// changed: <see cref="Need"/> of the identifiers it names must still be the same.
    /// </summary>
    public sealed class Licence
    {
        public const int Format = 1;
        public const string Product = "ushqyr-edu", Extension = ".ushqyr-licence", BundleExtension = ".ushqyr-licences";
        public static readonly string[] AllModules = { "training", "racing", "soccer", "scenarios", "programming", "teacher" };
        /// <summary>A clock that stands this far before the latest time it has seen was turned back (a day covers a flat battery's reset to the same day and time zones).</summary>
        public static readonly TimeSpan ClockSlack = TimeSpan.FromHours(26);

        public string Id = "", Customer = "", Seat = "", Issued = "";
        /// <summary>"yyyy-MM-dd", or "" for a licence without an end.</summary>
        public string ValidUntil = "", UpdatesUntil = "";
        public int Need;
        public List<string> Modules = new List<string>();
        public Dictionary<string, string> Fingerprint = new Dictionary<string, string>();

        private const string DateFormat = "yyyy-MM-dd";

        public bool Has(string module) => Modules.Contains(module);

        /// <summary>The licence's text exactly as it is signed.</summary>
        public string Payload()
        {
            var print = new SortedDictionary<string, string>(Fingerprint, StringComparer.Ordinal);
            var sb = new StringBuilder();
            sb.Append("format=").Append(Format.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("product=").Append(Product).Append('\n');
            sb.Append("id=").Append(Clean(Id)).Append('\n');
            sb.Append("customer=").Append(Clean(Customer)).Append('\n');
            sb.Append("seat=").Append(Clean(Seat)).Append('\n');
            sb.Append("issued=").Append(Clean(Issued)).Append('\n');
            sb.Append("valid_until=").Append(Clean(ValidUntil)).Append('\n');
            sb.Append("updates_until=").Append(Clean(UpdatesUntil)).Append('\n');
            sb.Append("need=").Append(Need.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("modules=").Append(string.Join(",", Modules)).Append('\n');
            foreach (KeyValuePair<string, string> kv in print) sb.Append("print.").Append(Clean(kv.Key)).Append('=').Append(Clean(kv.Value)).Append('\n');
            return sb.ToString();
        }

        private static string Clean(string s) => (s ?? "").Replace("\r", " ").Replace("\n", " ");

        private static Licence FromPayload(string payload)
        {
            var l = new Licence();
            bool product = false;
            foreach (string line in payload.Split('\n'))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq), value = line.Substring(eq + 1);
                switch (key)
                {
                    case "format": if (value != Format.ToString(CultureInfo.InvariantCulture)) throw new FormatException("a licence of another format"); break;
                    case "product": product = value == Product; break;
                    case "id": l.Id = value; break;
                    case "customer": l.Customer = value; break;
                    case "seat": l.Seat = value; break;
                    case "issued": l.Issued = value; break;
                    case "valid_until": l.ValidUntil = value; break;
                    case "updates_until": l.UpdatesUntil = value; break;
                    case "need": l.Need = int.Parse(value, CultureInfo.InvariantCulture); break;
                    case "modules": if (value.Length > 0) l.Modules.AddRange(value.Split(',')); break;
                    default: if (key.StartsWith("print.", StringComparison.Ordinal)) l.Fingerprint[key.Substring(6)] = value; break;
                }
            }
            if (!product) throw new FormatException("this is not a licence of the simulator");
            return l;
        }

        /// <summary>The licence file: the signed text and its signature.</summary>
        public static string File(string payload, byte[] signature) =>
            Json.Write(new Dictionary<string, object> { ["licence"] = payload, ["signature"] = Convert.ToBase64String(signature) });

        /// <summary>The licences of a whole room in one file, as the vendor returns them.</summary>
        public static string Bundle(IEnumerable<string> files)
        {
            var list = new List<object>();
            foreach (string f in files) list.Add(Json.ParseObject(f));
            return Json.Write(new Dictionary<string, object> { ["format"] = (double)Format, ["product"] = Product, ["licences"] = list });
        }

        /// <summary>The licence files in a file that holds one or a bundle of them.</summary>
        public static List<string> SplitAny(string text)
        {
            Dictionary<string, object> o = Json.ParseObject(text);
            var result = new List<string>();
            List<object> many = Json.Arr(o, "licences");
            if (many == null) result.Add(text);
            else foreach (object item in many) if (item is Dictionary<string, object> one) result.Add(Json.Write(one));
            return result;
        }

        /// <summary>
        /// The vendor's side: a licence for a request, signed with the private key. Used by the licence tool and by
        /// the tests; the simulator itself never holds a private key.
        /// </summary>
        public static string Issue(LicenceRequest request, string customer, IEnumerable<string> modules, string validUntil, string updatesUntil, RSA privateKey, DateTime today, int need = 0)
        {
            var l = new Licence
            {
                Id = Guid.NewGuid().ToString("N").Substring(0, 12), Customer = customer ?? "", Seat = request.Seat, Issued = today.ToString(DateFormat, CultureInfo.InvariantCulture),
                ValidUntil = validUntil ?? "", UpdatesUntil = updatesUntil ?? "",
            };
            foreach (KeyValuePair<string, string> kv in request.Fingerprint) l.Fingerprint[kv.Key] = kv.Value;
            foreach (string m in modules) if (!l.Modules.Contains(m)) l.Modules.Add(m);
            // Tolerant of a changed part: all but two of the identifiers must still be there, and never fewer than two.
            l.Need = need > 0 ? need : Math.Max(Math.Min(2, l.Fingerprint.Count), l.Fingerprint.Count - 2);
            string payload = l.Payload();
            return File(payload, privateKey.SignData(Encoding.UTF8.GetBytes(payload), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
        }

        /// <summary>
        /// Checks a licence file on this PC. <paramref name="here"/> is this PC's fingerprint, <paramref name="lastSeen"/>
        /// the latest time the simulator has ever seen on it (DateTime.MinValue when none is kept).
        /// </summary>
        public static LicenceStatus Check(string file, byte[] modulus, byte[] exponent, IDictionary<string, string> here, DateTime now, DateTime lastSeen, out Licence licence)
        {
            licence = null;
            if (modulus == null || modulus.Length == 0 || exponent == null || exponent.Length == 0) return LicenceStatus.NotEnforced;
            if (string.IsNullOrWhiteSpace(file)) return LicenceStatus.Missing;
            string payload;
            byte[] signature;
            try
            {
                Dictionary<string, object> o = Json.ParseObject(file);
                payload = Json.Str(o, "licence", "");
                signature = Convert.FromBase64String(Json.Str(o, "signature", ""));
                if (payload.Length == 0) return LicenceStatus.Unreadable;
            }
            catch (Exception) { return LicenceStatus.Unreadable; }
            // The signature first: nothing of an unsigned text is believed.
            if (!LicenseCheck.SignatureValid(Encoding.UTF8.GetBytes(payload), signature, modulus, exponent)) return LicenceStatus.BadSignature;
            try { licence = FromPayload(payload); }
            catch (Exception) { return LicenceStatus.Unreadable; }
            if (LicenseCheck.Matches(licence.Fingerprint, here) < Math.Max(1, licence.Need)) return LicenceStatus.OtherPc;
            if (lastSeen != DateTime.MinValue && now < lastSeen - ClockSlack) return LicenceStatus.ClockTurnedBack;
            if (licence.ValidUntil.Length > 0)
            {
                if (!DateTime.TryParseExact(licence.ValidUntil, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime until)) return LicenceStatus.Unreadable;
                if (now.Date > until.Date) return LicenceStatus.Expired;
            }
            return LicenceStatus.Valid;
        }

        /// <summary>The licence of a bundle that is for this PC; null when none is.</summary>
        public static string PickFor(string bundle, IDictionary<string, string> here)
        {
            string best = null;
            int most = 0;
            foreach (string file in SplitAny(bundle))
            {
                try
                {
                    Licence l = FromPayload(Json.Str(Json.ParseObject(file), "licence", ""));
                    int same = LicenseCheck.Matches(l.Fingerprint, here);
                    if (same >= Math.Max(1, l.Need) && same > most) { most = same; best = file; }
                }
                catch (Exception) { /* not a licence: the next one */ }
            }
            return best;
        }
    }
}
