using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Ushqyr.Edu
{
    /// <summary>
    /// The licence of this workstation (EDU_PLAN §10): reads the PC's fingerprint, writes the request file, finds and
    /// installs a licence file (from a USB stick, the desktop, or the teacher's PC), and says which modules are open.
    /// Nothing here uses a network. A build with no public key in it asks for no licence.
    /// </summary>
    public static class EduLicence
    {
        private const string FileName = "licence" + Licence.Extension, ClockName = "seen.dat";

        private static Dictionary<string, string> _here;
        private static bool _checked;

        private static LicenceStatus _status = LicenceStatus.NotEnforced;
        private static Licence _current;

        /// <summary>What the check of this PC's licence came to. The first reading does the check.</summary>
        public static LicenceStatus Status
        {
            get { if (!_checked) Refresh(); return _status; }
            private set => _status = value;
        }

        /// <summary>The licence that is installed and good; null otherwise.</summary>
        public static Licence Current
        {
            get { if (!_checked) Refresh(); return _current; }
            private set => _current = value;
        }

        /// <summary>Where this PC keeps its licence: with the Windows user's own data, not with a class's data.</summary>
        public static string Folder => Path.Combine(Application.persistentDataPath, "licence");

#if UNITY_EDITOR
        private static string _trialModulus, _trialExponent;

        /// <summary>In the editor only: try the licence with a key made for the trial. A built copy has only the key built into it.</summary>
        public static void UseKeyForTrial(string modulus, string exponent)
        {
            _trialModulus = modulus;
            _trialExponent = exponent;
            Refresh();
        }
#endif

        private static byte[] Modulus()
        {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(_trialModulus)) return Key(_trialModulus);
#endif
            return Key(LicencePublicKey.Modulus);
        }

        private static byte[] Exponent()
        {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(_trialExponent)) return Key(_trialExponent);
#endif
            return Key(LicencePublicKey.Exponent);
        }

        private static byte[] Key(string base64)
        {
            try { return string.IsNullOrEmpty(base64) ? null : Convert.FromBase64String(base64); }
            catch (FormatException) { return null; }
        }

        /// <summary>This PC's fingerprint: a short hash of each hardware identifier that can be read.</summary>
        public static Dictionary<string, string> Here => _here ??= LicenseCheck.Fingerprint(EduSpike.Identifiers());

        /// <summary>The module an activity belongs to.</summary>
        public static string ModuleOf(string activityType) =>
            activityType == "race" ? "racing" : activityType == "soccer" ? "soccer" : activityType == "scenario" ? "scenarios" : activityType == "program" ? "programming" : "training";

        /// <summary>True when the module may be used on this PC.</summary>
        public static bool Allows(string module)
        {
            if (!_checked) Refresh();
            return Status == LicenceStatus.NotEnforced || (Status == LicenceStatus.Valid && Current != null && Current.Has(module));
        }

        private static DateTime LastSeen()
        {
            try
            {
                string file = Path.Combine(Folder, ClockName);
                if (File.Exists(file) && long.TryParse(File.ReadAllText(file).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticks)) return new DateTime(ticks, DateTimeKind.Utc);
            }
            catch (Exception) { /* no record: nothing to compare with */ }
            return DateTime.MinValue;
        }

        /// <summary>Checks the licence again (at the start, and after a licence was installed).</summary>
        public static void Refresh()
        {
            _checked = true;
            byte[] modulus = Modulus(), exponent = Exponent();
            string text = "";
            try
            {
                // The PC's own copy first; then one the installer or an administrator put beside the program.
                foreach (string file in new[] { Path.Combine(Folder, FileName), Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? "", FileName) })
                    if (text.Length == 0 && File.Exists(file)) text = File.ReadAllText(file);
            }
            catch (Exception) { text = ""; }
            DateTime now = DateTime.UtcNow, seen = LastSeen();
            Status = Licence.Check(text, modulus, exponent, Here, now, seen, out Licence licence);
            Current = Status == LicenceStatus.Valid ? licence : null;
            // The latest time this PC has shown, for the next check. It only ever moves forward.
            if (Status != LicenceStatus.NotEnforced && now > seen)
            {
                try
                {
                    Directory.CreateDirectory(Folder);
                    File.WriteAllText(Path.Combine(Folder, ClockName), now.Ticks.ToString(CultureInfo.InvariantCulture));
                }
                catch (Exception) { /* a folder that cannot be written: the clock check has nothing to go by */ }
            }
        }

        /// <summary>This PC's request, to send to the vendor.</summary>
        public static LicenceRequest Request() => new LicenceRequest
        {
            Seat = EduSession.SeatName ?? "", Version = Application.version, Created = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Fingerprint = new Dictionary<string, string>(Here),
        };

        /// <summary>Writes the request file to the desktop (or, failing that, to the licence folder) and returns where.</summary>
        public static string SaveRequest()
        {
            string name = "ushqyr-" + Safe(EduSession.SeatName) + LicenceRequest.Extension;
            string text = Json.Write(Request().ToJson());
            foreach (string folder in new[] { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Folder })
            {
                try
                {
                    if (string.IsNullOrEmpty(folder)) continue;
                    Directory.CreateDirectory(folder);
                    string file = Path.Combine(folder, name);
                    File.WriteAllText(file, text);
                    return file;
                }
                catch (Exception) { /* the next place */ }
            }
            return "";
        }

        private static string Safe(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in s ?? "") sb.Append(char.IsLetterOrDigit(c) || c == '-' ? c : '_');
            return sb.Length > 0 ? sb.ToString() : "seat";
        }

        /// <summary>
        /// Takes a licence file's text, or a bundle's: the licence in it that is for this PC is checked and, when it
        /// is good, kept. Returns what the check came to.
        /// </summary>
        public static LicenceStatus Install(string text)
        {
            byte[] modulus = Modulus(), exponent = Exponent();
            if (modulus == null) return LicenceStatus.NotEnforced;
            string mine;
            try { mine = Licence.PickFor(text, Here); }
            catch (Exception) { return LicenceStatus.Unreadable; }
            if (mine == null)
            {
                // Say why: a licence for another PC, or not a licence at all.
                try { return Licence.SplitAny(text).Count > 0 ? Licence.Check(Licence.SplitAny(text)[0], modulus, exponent, Here, DateTime.UtcNow, LastSeen(), out _) : LicenceStatus.Unreadable; }
                catch (Exception) { return LicenceStatus.Unreadable; }
            }
            LicenceStatus status = Licence.Check(mine, modulus, exponent, Here, DateTime.UtcNow, LastSeen(), out _);
            if (status != LicenceStatus.Valid) return status;
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(Path.Combine(Folder, FileName), mine);
            }
            catch (Exception) { return LicenceStatus.Unreadable; }
            Refresh();
            return Status;
        }

        /// <summary>The places a licence file is looked for: removable drives, the desktop, the documents and downloads folders, the licence folder.</summary>
        public static List<string> Places()
        {
            var places = new List<string>();
            try
            {
                foreach (DriveInfo drive in DriveInfo.GetDrives())
                    if (drive.DriveType == DriveType.Removable && drive.IsReady) places.Add(drive.RootDirectory.FullName);
            }
            catch (Exception) { /* no drives to list */ }
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            places.Add(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
            places.Add(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
            if (!string.IsNullOrEmpty(home)) places.Add(Path.Combine(home, "Downloads"));
            places.Add(Folder);
            return places;
        }

        /// <summary>The licence files and bundles in the usual places, newest first.</summary>
        public static List<string> FindFiles(bool requests = false)
        {
            var found = new List<string>();
            foreach (string place in Places())
            {
                try
                {
                    if (string.IsNullOrEmpty(place) || !Directory.Exists(place)) continue;
                    foreach (string file in Directory.GetFiles(place))
                    {
                        string name = file.ToLowerInvariant();
                        bool wanted = requests ? name.EndsWith(LicenceRequest.Extension) || name.EndsWith(LicenceRequest.BundleExtension)
                            : (name.EndsWith(Licence.Extension) || name.EndsWith(Licence.BundleExtension)) && Path.GetFileName(file) != FileName;
                        if (wanted) found.Add(file);
                    }
                }
                catch (Exception) { /* a place that cannot be read */ }
            }
            found.Sort((a, b) => File.GetLastWriteTimeUtc(b).CompareTo(File.GetLastWriteTimeUtc(a)));
            return found;
        }

        /// <summary>Looks for a licence for this PC in the usual places and installs the first good one. Returns the file it came from, "" when none was good.</summary>
        public static string FindAndInstall(out LicenceStatus last)
        {
            last = LicenceStatus.Missing;
            foreach (string file in FindFiles())
            {
                try
                {
                    last = Install(File.ReadAllText(file));
                    if (last == LicenceStatus.Valid) return file;
                }
                catch (Exception) { last = LicenceStatus.Unreadable; }
            }
            return "";
        }
    }
}
