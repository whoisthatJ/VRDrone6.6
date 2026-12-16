using System;
using System.Collections.Generic;

namespace Ushqyr.EditorTools.Geo
{
    /// <summary>
    /// What the ordinary buildings of one city have in common and another city's have not: which colours of each kit it
    /// is built in, and which tall buildings are glass. Read off the photographs listed in Docs/locations/&lt;id&gt;/photos.md
    /// (LOCATIONS_PLAN.md D-L72). A city that is not here is drawn in every colour of every kit.
    /// </summary>
    public static class GeoCityStyle
    {
        // kit -> the letters of its colours (a letter written twice is twice as common)
        private static readonly Dictionary<string, Dictionary<string, string>> colours = new()
        {
            ["kz_astana_nurzhol"] = new() { ["panel5"] = "ace", ["panel9"] = "ace", ["modern_housing"] = "accde", ["office"] = "aabd", ["public_soviet"] = "bdd", ["generic"] = "abc", ["shop"] = "ad", ["band_housing"] = "aab", ["glass_tower"] = "aabbcd" },
            ["kz_almaty_centre"] = new() { ["panel5"] = "aace", ["panel9"] = "acce", ["stalin"] = "aadec", ["public_soviet"] = "bdde", ["modern_housing"] = "abde", ["generic"] = "abc" },
            ["kz_shymkent_centre"] = new() { ["panel5"] = "cce", ["panel9"] = "acd", ["stalin"] = "ace", ["public_soviet"] = "abd", ["modern_housing"] = "add", ["generic"] = "cd" },
            ["kz_karaganda_centre"] = new() { ["panel5"] = "dddeb", ["panel9"] = "abc", ["stalin"] = "aac", ["public_soviet"] = "bdde", ["generic"] = "cda" },
            ["kz_aktobe_centre"] = new() { ["panel5"] = "aab", ["panel9"] = "aabe", ["public_soviet"] = "bd", ["modern_housing"] = "abd" },
            // the peninsula's shell limestone, cut into blocks or used as facing
            ["kz_aktau_seafront"] = new() { ["panel5"] = "eec", ["panel9"] = "dddc", ["public_soviet"] = "bde", ["modern_housing"] = "dda", ["generic"] = "cd", ["private_house"] = "bd" },
            ["kz_oskemen_strelka"] = new() { ["panel5"] = "abd", ["panel9"] = "abe", ["stalin"] = "aacd", ["public_soviet"] = "abd" },
            ["kz_pavlodar_embankment"] = new() { ["panel5"] = "aab", ["panel9"] = "aabe", ["stalin"] = "acd", ["public_soviet"] = "bdd" },
            ["kz_turkistan_azret_sultan"] = new() { ["panel5"] = "ce", ["generic"] = "cd", ["public_soviet"] = "ab", ["modern_housing"] = "ad", ["private_house"] = "bd", ["shop"] = "ac", ["office"] = "cd" },
            ["kz_kyzylorda_centre"] = new() { ["panel5"] = "ace", ["panel9"] = "acd", ["public_soviet"] = "abd", ["generic"] = "acd", ["private_house"] = "abd" },
        };

        // The south and the Caspian shore are steppe and half-desert: in the photographs the open ground of these cities is
        // sand and dry weeds, and only what is watered is green. (The share of unwatered grass that is bare ground.)
        private static readonly Dictionary<string, float> dry = new() { ["kz_turkistan_azret_sultan"] = 0.85f, ["kz_kyzylorda_centre"] = 0.65f, ["kz_aktau_seafront"] = 0.65f };

        /// <summary>How much of the land the map calls by this class is dry bare ground in this city: 0 = green all over.</summary>
        public static float Dryness(string location, string surface)
        {
            if (location == null || !dry.TryGetValue(location, out float d)) return 0f;
            return surface switch { "grass" or "shrub" => d, "park" or "median" => d * 0.5f, _ => 0f };
        }

        /// <summary>The kit a building is drawn with: its own, or a taller city's version of it.</summary>
        public static GeoPalette.Kit KitOf(string location, string kit, float height, string id)
        {
            if (location == "kz_astana_nurzhol")
            {
                if (kit == "office" && height >= 40f) return GeoPalette.KitOf("glass_tower");
                if (kit == "modern_housing" || kit == "generic" || kit == "panel9")
                {
                    int dice = BuildingLayer.Pick(id + "style", 10);
                    if (height >= 70f) return GeoPalette.KitOf(dice < 6 ? "glass_tower" : dice < 8 ? "band_housing" : "modern_housing");
                    if (height >= 24f) return GeoPalette.KitOf(dice < 3 ? "band_housing" : "modern_housing");
                }
            }
            else if (kit == "generic" && height >= 30f) return GeoPalette.KitOf("modern_housing");
            return GeoPalette.KitOf(kit);
        }

        /// <summary>The colour of a kit a building has in its city.</summary>
        public static int VariantOf(string location, GeoPalette.Kit kit, string id)
        {
            if (location != null && colours.TryGetValue(location, out var city) && city.TryGetValue(kit.Name, out string letters))
                return Math.Min(letters[BuildingLayer.Pick(id, letters.Length)] - 'a', kit.Variants - 1);
            return BuildingLayer.Pick(id, kit.Variants);
        }

        private static readonly string[] flat = { "roof_bitumen", "roof_flat", "roof_bitumen", "roof_light" }, pale = { "roof_light", "roof_bitumen", "roof_light", "roof_grey" };

        /// <summary>What a flat roof is covered with: bitumen felt on the old blocks, gravel or membrane on the new.</summary>
        public static string FlatRoof(GeoPalette.Kit kit, string id) => kit.Name switch
        {
            "industrial" => "roof_grey",
            "historic_south" => "wall_historic_b",
            "modern_housing" or "office" or "glass_tower" or "band_housing" or "shop" => pale[BuildingLayer.Pick(id + "flat", pale.Length)],
            _ => flat[BuildingLayer.Pick(id + "flat", flat.Length)],
        };
    }
}
