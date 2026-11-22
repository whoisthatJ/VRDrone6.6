using System;
using System.Collections.Generic;
using System.IO;
using Ushqyr.Core;
using Ushqyr.Edu;
using TMPro;
using UnityEngine;

namespace Ushqyr.UI
{
    /// <summary>
    /// The licence page (EDU_PLAN §10): what this PC's licence says, a request file for the vendor, and a licence
    /// file taken from a USB stick or the desktop. On the teacher's PC with a class open: the requests of the whole
    /// room in one file, and the returned licences given out to the seats.
    /// </summary>
    public sealed partial class MenuController
    {
        private static readonly string[] LicenceStates =
        {
            "This build asks for no licence.", "The licence is good.", "There is no licence on this PC.", "The file is not a licence, or is damaged.",
            "The licence was changed, or was not issued by the vendor.", "The licence was issued for another PC.", "The licence has run out.",
            "The PC's clock was turned back. Set the date and time right.",
        };

        private string _licenceNote = "";

        /// <summary>True when the module is closed on this PC; the licence page is shown in its place.</summary>
        private bool LicenceCloses(string module)
        {
            if (EduLicence.Allows(module)) return false;
            _licenceNote = L.T("This part of the simulator is not in this PC's licence.");
            ShowLicence();
            return true;
        }

        private static string LicenceState(LicenceStatus status) => L.T(LicenceStates[Mathf.Clamp((int)status, 0, LicenceStates.Length - 1)]);

        private void ShowLicence()
        {
            RectTransform p = NewPage(L.T("Licence"));
            BackButton(p);
            EduLicence.Refresh();
            LicenceStatus status = EduLicence.Status;
            Licence licence = EduLicence.Current;
            float y = -120f;
            UiKit.Label(p, LicenceState(status), new Vector2(Margin, y), new Vector2(ContentWidth, 56f), 32f, TextAlignmentOptions.MidlineLeft,
                status == LicenceStatus.Valid || status == LicenceStatus.NotEnforced ? UiKit.TextColor : UiKit.AccentColor);
            y -= 62f;
            if (licence != null)
            {
                var parts = new List<string>();
                foreach (string module in licence.Modules) parts.Add(L.T(ModuleName(module)));
                string until = licence.ValidUntil.Length > 0 ? L.F("good until {0}", licence.ValidUntil) : L.T("without an end");
                string updates = licence.UpdatesUntil.Length > 0 ? ",   " + L.F("updates until {0}", licence.UpdatesUntil) : "";
                UiKit.Label(p, licence.Customer + "   " + until + updates, new Vector2(Margin, y), new Vector2(ContentWidth, 44f), 24f, TextAlignmentOptions.MidlineLeft, UiKit.DimTextColor);
                y -= 44f;
                UiKit.Label(p, string.Join(",  ", parts), new Vector2(Margin, y), new Vector2(ContentWidth, 44f), 24f, TextAlignmentOptions.MidlineLeft, UiKit.DimTextColor);
                y -= 44f;
            }
            y -= 16f;
            void Row(string text, UnityEngine.Events.UnityAction act, string note)
            {
                UiKit.Button(p, text, new Vector2(Margin, y), new Vector2(700f, 70f), act, 26f);
                UiKit.Label(p, note, new Vector2(Margin + 730f, y), new Vector2(ContentWidth - 730f, 70f), 21f, TextAlignmentOptions.MidlineLeft, UiKit.DimTextColor);
                y -= 82f;
            }
            Row(L.T("Save a request file"), () =>
            {
                string file = EduLicence.SaveRequest();
                _licenceNote = file.Length > 0 ? L.F("Saved: {0}", file) : L.T("The request file could not be written.");
                ShowLicence();
            }, L.T("Send it to the vendor; it names this PC by hashes only. No internet is needed here."));
            Row(L.T("Find a licence file"), () =>
            {
                string file = EduLicence.FindAndInstall(out LicenceStatus last);
                _licenceNote = file.Length > 0 ? L.F("The licence was taken from {0}", file) : LicenceState(last);
                ShowLicence();
            }, L.T("Looked for on USB sticks, the desktop, and in the documents and downloads folders."));

            // A room at once: the teacher's PC gathers the seats' requests and gives the licences out.
            EduClassroom room = EduClassroom.Instance;
            if (_teacherIn && room != null && room.Host != null)
            {
                Row(L.T("Save the requests of the whole room"), () =>
                {
                    try
                    {
                        List<LicenceRequest> requests = room.LicenceRequests();
                        requests.Add(EduLicence.Request());
                        string folder = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                        string file = Path.Combine(folder, "ushqyr-room" + LicenceRequest.BundleExtension);
                        File.WriteAllText(file, LicenceRequest.Bundle(requests));
                        _licenceNote = L.F("{0} requests saved: {1}", requests.Count, file);
                    }
                    catch (Exception e) { _licenceNote = L.F("Not saved: {0}", e.Message); }
                    ShowLicence();
                }, L.T("Every seat that is connected now, and this PC."));
                Row(L.T("Give the licences out to the seats"), () =>
                {
                    int given = 0;
                    foreach (string file in EduLicence.FindFiles())
                    {
                        try
                        {
                            string text = File.ReadAllText(file);
                            given += room.SendLicences(text);
                            EduLicence.Install(text);
                        }
                        catch (Exception) { /* not a licence file: the next one */ }
                    }
                    _licenceNote = L.F("Licences sent to {0} seats.", given);
                    ShowLicence();
                }, L.T("From the vendor's answer, found in the same places. Each seat takes its own and checks it."));
            }
            if (_licenceNote.Length > 0)
                UiKit.Label(p, _licenceNote, new Vector2(Margin, y - 4f), new Vector2(ContentWidth, 60f), 24f, TextAlignmentOptions.MidlineLeft, UiKit.AccentColor);
            _licenceNote = "";
        }

        private static readonly string[] ModuleNames = { "Training", "Racing", "Drone soccer", "Scenarios", "Programming", "Teacher's console" };

        private static string ModuleName(string module)
        {
            int i = Array.IndexOf(Licence.AllModules, module);
            return i >= 0 ? ModuleNames[i] : module;
        }
    }
}
