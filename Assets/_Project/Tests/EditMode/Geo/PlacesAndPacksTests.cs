using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Ushqyr.EditorTools.Geo;
using Ushqyr.Game;
using Ushqyr.UI;

namespace Ushqyr.Tests.EditMode.Geo
{
    /// <summary>The menu's map of the real places, and the packs they are installed from (LOCATIONS_PLAN §11).</summary>
    public class PlacesAndPacksTests
    {
        private static List<TrackCatalog.LocationCard> Cards() => LocationFlight.Offered.Select(LocationFlight.Card).ToList();

        private static bool Inside(List<Vector2> shape, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = shape.Count - 1; i < shape.Count; j = i++)
                if (shape[i].y > p.y != shape[j].y > p.y && p.x < shape[i].x + (p.y - shape[i].y) / (shape[j].y - shape[i].y) * (shape[j].x - shape[i].x)) inside = !inside;
            return inside;
        }

        [Test]
        public void EveryPlaceLiesInsideTheCountryOnTheMap()
        {
            List<Vector2> outline = PlacesMap.Outline();
            Assert.Greater(outline.Count, 500);
            Assert.IsTrue(outline.All(p => p.x > 0 && p.x < 1 && p.y > 0 && p.y < 1));
            foreach (var card in Cards()) Assert.IsTrue(Inside(outline, PlacesMap.At(card.Lat, card.Lon)), card.NameEn);
            Assert.IsFalse(Inside(outline, PlacesMap.At(55.75, 60.6)), "a point outside the country");
        }

        [Test]
        public void NoNameOnTheMapCoversAnotherOrAPin()
        {
            var cards = Cards();
            var map = new Vector2(1300f, 735f);
            foreach (string language in new[] { "kk", "ru", "en" })
            {
                var widths = cards.Select(c => PlacesMap.NameWidth(c.Name(language))).ToList();
                var (pins, names) = PlacesMap.Layout(cards.Select(c => PlacesMap.At(c.Lat, c.Lon)).ToList(), widths, map, 22f, 46f);
                for (int i = 0; i < names.Length; i++)
                {
                    Assert.IsTrue(names[i].xMin >= 0 && names[i].yMin >= 0 && names[i].xMax <= map.x && names[i].yMax <= map.y, language + " " + cards[i].NameEn);
                    var near = new Vector2(Mathf.Clamp(pins[i].x, names[i].xMin, names[i].xMax), Mathf.Clamp(pins[i].y, names[i].yMin, names[i].yMax));
                    Assert.Less((near - pins[i]).magnitude, 24f, $"{language}: {cards[i].NameEn} stands away from its pin");
                    for (int j = 0; j < names.Length; j++)
                    {
                        if (j > i) Assert.IsFalse(names[i].Overlaps(names[j]), $"{language}: {cards[i].NameEn} over {cards[j].NameEn}");
                        if (j != i) Assert.IsFalse(names[i].Contains(pins[j]), $"{language}: {cards[i].NameEn} over the pin of {cards[j].NameEn}");
                    }
                }
            }
        }

        [Test]
        public void APlaceThatIsNotInstalledIsLeftOutWithItsTracksAndABuiltVenueNever()
        {
            var places = new List<TrackCatalog.EnvironmentScene>
            {
                new TrackCatalog.EnvironmentScene { Environment = "field", SceneName = "Track_Field" },
                new TrackCatalog.EnvironmentScene { Environment = "kz_a", SceneName = "Flight_kz_a", Card = new TrackCatalog.LocationCard { Has = true } },
                new TrackCatalog.EnvironmentScene { Environment = "kz_b", SceneName = "Flight_kz_b", Card = new TrackCatalog.LocationCard { Has = true } },
            };
            var tracks = new List<TrackCatalog.Entry> { new TrackCatalog.Entry { Id = "1", Environment = "field" }, new TrackCatalog.Entry { Id = "2", Environment = "kz_a" }, new TrackCatalog.Entry { Id = "3", Environment = "kz_b" } };
            LocationPacks.LeaveOutMissing(tracks, places, scene => scene == "Flight_kz_b");
            CollectionAssert.AreEqual(new[] { "field", "kz_b" }, places.Select(p => p.Environment));
            CollectionAssert.AreEqual(new[] { "1", "3" }, tracks.Select(t => t.Id));
        }

        [Test]
        public void APackIsInstalledOnlyWithTheSharedPackBesideIt()
        {
            string before = LocationPacks.Folder, folder = Path.Combine(Path.GetTempPath(), "ushqyr-packs-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(folder);
                LocationPacks.Folder = folder;
                Assert.IsFalse(LocationPacks.Installed("Flight_kz_nowhere"));
                File.WriteAllText(LocationPacks.FileOf("Flight_kz_nowhere"), "x");
                Assert.IsFalse(LocationPacks.Installed("Flight_kz_nowhere"));
                File.WriteAllText(Path.Combine(folder, LocationPacks.Shared), "x");
                Assert.IsTrue(LocationPacks.Installed("Flight_kz_nowhere"));
                Assert.IsFalse(LocationPacks.Installed(""));
            }
            finally
            {
                LocationPacks.Folder = before;
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void TheInstallerOffersEveryPlaceByTheNameOfItsPack()
        {
            string script = File.ReadAllText("Tools/Installer/UshqyrEdu.iss");
            foreach (string id in LocationFlight.Offered)
            {
                string pack = Path.GetFileName(LocationPacks.FileOf(LocationFlight.SceneName(id)));
                StringAssert.Contains($"\\{pack}\"; DestDir: \"{{app}}\\Ushqyr_Data\\StreamingAssets\\Packs\"", script);
                StringAssert.Contains($"russian.Place_{id.Substring(3)}=", script);
                StringAssert.Contains($"Name: \"places\\{id.Substring(3)}\"", script);
            }
        }
    }
}
