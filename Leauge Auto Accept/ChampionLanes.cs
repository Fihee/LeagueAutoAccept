using System;
using System.Collections.Generic;
using System.Linq;

namespace Leauge_Auto_Accept
{
    /// <summary>
    /// Hand-maintained champion-to-lane mapping used by the champion picker's lane filter.
    /// Neither the client nor CommunityDragon expose lane tags (only damage/class such as
    /// Fighter/Mage), so the five roles are mapped here by champion id.
    /// </summary>
    internal static class ChampionLanes
    {
        private static readonly Dictionary<string, string[]> byId = new Dictionary<string, string[]>();

        static ChampionLanes()
        {
            Add("1", "mid");                 // Annie
            Add("2", "top", "jungle");       // Olaf
            Add("3", "mid", "support");      // Galio
            Add("4", "mid", "adc");          // Twisted Fate
            Add("5", "jungle", "top");       // Xin Zhao
            Add("6", "top");                 // Urgot
            Add("7", "mid");                 // LeBlanc
            Add("8", "mid", "top");          // Vladimir
            Add("9", "jungle");              // Fiddlesticks
            Add("10", "top", "mid");         // Kayle
            Add("11", "jungle", "mid");      // Master Yi
            Add("12", "support");            // Alistar
            Add("13", "mid", "top");         // Ryze
            Add("14", "top", "jungle");      // Sion
            Add("15", "adc");                // Sivir
            Add("16", "support");            // Soraka
            Add("17", "top", "mid");         // Teemo
            Add("18", "adc", "mid");         // Tristana
            Add("19", "jungle", "top");      // Warwick
            Add("20", "jungle");             // Nunu & Willump
            Add("21", "adc", "support");     // Miss Fortune
            Add("22", "adc", "support");     // Ashe
            Add("23", "top", "jungle");      // Tryndamere
            Add("24", "top", "jungle");      // Jax
            Add("25", "support", "mid", "jungle"); // Morgana
            Add("26", "support", "mid");     // Zilean
            Add("27", "top");                // Singed
            Add("28", "jungle");             // Evelynn
            Add("29", "adc", "jungle", "support"); // Twitch
            Add("30", "jungle", "mid");      // Karthus
            Add("31", "top", "jungle", "mid"); // Cho'Gath
            Add("32", "jungle", "support");  // Amumu
            Add("33", "jungle");             // Rammus
            Add("34", "mid");                // Anivia
            Add("35", "jungle");             // Shaco
            Add("36", "top", "jungle");      // Dr. Mundo
            Add("37", "support");            // Sona
            Add("38", "mid");                // Kassadin
            Add("39", "top", "mid");         // Irelia
            Add("40", "support");            // Janna
            Add("41", "top", "mid");         // Gangplank
            Add("42", "mid", "adc");         // Corki
            Add("43", "support", "mid");     // Karma
            Add("44", "support");            // Taric
            Add("45", "mid", "support");     // Veigar
            Add("48", "jungle", "top");      // Trundle
            Add("50", "mid", "support", "top"); // Swain
            Add("51", "adc");                // Caitlyn
            Add("53", "support");            // Blitzcrank
            Add("54", "top", "jungle", "support"); // Malphite
            Add("55", "mid");                // Katarina
            Add("56", "jungle");             // Nocturne
            Add("57", "support", "jungle", "top"); // Maokai
            Add("58", "top");                // Renekton
            Add("59", "jungle", "top");      // Jarvan IV
            Add("60", "jungle");             // Elise
            Add("61", "mid");                // Orianna
            Add("62", "top", "jungle");      // Wukong
            Add("63", "support", "mid", "jungle"); // Brand
            Add("64", "jungle");             // Lee Sin
            Add("67", "adc", "top");         // Vayne
            Add("68", "top", "jungle");      // Rumble
            Add("69", "mid", "top");         // Cassiopeia
            Add("72", "jungle", "top");      // Skarner
            Add("74", "mid", "top", "support"); // Heimerdinger
            Add("75", "top", "jungle");      // Nasus
            Add("76", "jungle");             // Nidalee
            Add("77", "jungle", "top");      // Udyr
            Add("78", "top", "jungle", "support"); // Poppy
            Add("79", "jungle", "top", "mid"); // Gragas
            Add("80", "top", "mid", "support", "jungle"); // Pantheon
            Add("81", "adc", "mid");         // Ezreal
            Add("82", "top");                // Mordekaiser
            Add("83", "top");                // Yorick
            Add("84", "mid", "top");         // Akali
            Add("85", "top", "mid");         // Kennen
            Add("86", "top");                // Garen
            Add("89", "support");            // Leona
            Add("90", "mid", "support");     // Malzahar
            Add("91", "mid", "jungle");      // Talon
            Add("92", "top", "mid");         // Riven
            Add("96", "adc");                // Kog'Maw
            Add("98", "top", "support");     // Shen
            Add("99", "support", "mid");     // Lux
            Add("101", "mid", "support");    // Xerath
            Add("102", "jungle");            // Shyvana
            Add("103", "mid");               // Ahri
            Add("104", "jungle", "top");     // Graves
            Add("105", "mid", "jungle");     // Fizz
            Add("106", "top", "jungle");     // Volibear
            Add("107", "jungle", "top");     // Rengar
            Add("110", "adc", "mid");        // Varus
            Add("111", "support", "jungle"); // Nautilus
            Add("112", "mid");               // Viktor
            Add("113", "jungle");            // Sejuani
            Add("114", "top");               // Fiora
            Add("115", "mid", "adc");        // Ziggs
            Add("117", "support", "mid");    // Lulu
            Add("119", "adc");               // Draven
            Add("120", "jungle");            // Hecarim
            Add("121", "jungle");            // Kha'Zix
            Add("122", "top");               // Darius
            Add("126", "top", "mid");        // Jayce
            Add("127", "mid");               // Lissandra
            Add("131", "mid", "jungle");     // Diana
            Add("133", "top", "adc");        // Quinn
            Add("134", "mid");               // Syndra
            Add("136", "mid");               // Aurelion Sol
            Add("141", "jungle");            // Kayn
            Add("142", "mid", "support");    // Zoe
            Add("143", "support", "mid");    // Zyra
            Add("145", "adc");               // Kai'Sa
            Add("147", "support", "mid", "adc"); // Seraphine
            Add("150", "top");               // Gnar
            Add("154", "jungle", "top", "support"); // Zac
            Add("157", "mid", "top", "adc"); // Yasuo
            Add("161", "support", "mid");    // Vel'Koz
            Add("163", "mid", "jungle");     // Taliyah
            Add("164", "top", "jungle", "support"); // Camille
            Add("166", "mid", "top", "adc"); // Akshan
            Add("200", "jungle");            // Bel'Veth
            Add("201", "support");           // Braum
            Add("202", "adc");               // Jhin
            Add("203", "jungle");            // Kindred
            Add("221", "adc");               // Zeri
            Add("222", "adc");               // Jinx
            Add("223", "support", "top");    // Tahm Kench
            Add("233", "jungle");            // Briar
            Add("234", "jungle");            // Viego
            Add("235", "support", "adc");    // Senna
            Add("236", "adc", "mid");        // Lucian
            Add("238", "mid", "jungle");     // Zed
            Add("240", "top", "jungle");     // Kled
            Add("245", "mid", "jungle");     // Ekko
            Add("246", "mid", "jungle");     // Qiyana
            Add("254", "jungle");            // Vi
            Add("266", "top", "mid");        // Aatrox
            Add("267", "support");           // Nami
            Add("268", "mid");               // Azir
            Add("350", "support");           // Yuumi
            Add("360", "adc");               // Samira
            Add("412", "support");           // Thresh
            Add("420", "top");               // Illaoi
            Add("421", "jungle");            // Rek'Sai
            Add("427", "jungle", "support"); // Ivern
            Add("429", "adc");               // Kalista
            Add("432", "support");           // Bard
            Add("497", "support");           // Rakan
            Add("498", "adc");               // Xayah
            Add("516", "top");               // Ornn
            Add("517", "mid", "top", "jungle"); // Sylas
            Add("518", "mid", "support");    // Neeko
            Add("523", "adc");               // Aphelios
            Add("526", "support");           // Rell
            Add("555", "support");           // Pyke
            Add("711", "mid");               // Vex
            Add("777", "mid", "top");        // Yone
            Add("799", "top", "mid");        // Ambessa
            Add("800", "mid", "support");    // Mel
            Add("875", "top", "jungle", "support"); // Sett
            Add("876", "jungle", "top");     // Lillia
            Add("887", "top", "jungle");     // Gwen
            Add("888", "support");           // Renata Glasc
            Add("893", "mid", "jungle", "top"); // Aurora
            Add("895", "adc");               // Nilah
            Add("897", "top");               // K'Sante
            Add("901", "adc", "mid");        // Smolder
            Add("902", "support");           // Milio
            Add("910", "mid", "support");    // Hwei
            Add("950", "mid", "jungle");     // Naafiri
        }

        private static void Add(string id, params string[] lanes)
        {
            byId[id] = lanes;
        }

        // Offered in the role window while the account's own champions are unknown or too few; by role slot.
        // One more than is shown, because the champion of the other tab is left out.
        private static readonly string[][] Common =
        {
            new[] { "86", "122", "24", "164", "266", "54" },    // Garen, Darius, Jax, Camille, Aatrox, Malphite
            new[] { "64", "234", "121", "104", "254", "59" },   // Lee Sin, Viego, Kha'Zix, Graves, Vi, Jarvan IV
            new[] { "103", "157", "238", "134", "61", "99" },   // Ahri, Yasuo, Zed, Syndra, Orianna, Lux
            new[] { "222", "81", "145", "22", "51", "21" },     // Jinx, Ezreal, Kai'Sa, Ashe, Caitlyn, Miss Fortune
            new[] { "412", "117", "89", "111", "53", "267" },   // Thresh, Lulu, Leona, Nautilus, Blitzcrank, Nami
            new[] { "86", "64", "103", "222", "412", "99" }     // Fill: one of each
        };

        private static readonly string[] RoleLanes = { "top", "jungle", "mid", "adc", "support" };

        /// <summary>
        /// Up to <paramref name="count"/> champions for a role slot: the account's best ones whose main lane it is
        /// (any lane for Fill), then common picks with 0 points.
        /// </summary>
        public static List<(itemList champion, int points)> Suggest(int role, List<(string id, int points)> top, string exclude, int count)
        {
            var own = (top ?? new List<(string id, int points)>())
                .Where(t => role == Settings.RoleFill || Get(t.id).FirstOrDefault() == RoleLanes[role])
                .Select(t => (champion: Data.championById(t.id), t.points))
                .Where(t => t.champion != null && t.champion.free && t.points > 0);
            var common = Common[role].Select(id => (champion: Data.championById(id), points: 0)).Where(t => t.champion != null);
            return own.Concat(common)
                .Where(t => t.champion.id != exclude)
                .DistinctBy(t => t.champion.id)
                .Take(count)
                .ToList();
        }

        /// <summary>Lane tokens (top/jungle/mid/adc/support) for a champion id, or an empty array when unmapped.</summary>
        public static string[] Get(string id)
        {
            if (id != null && byId.TryGetValue(id, out string[] lanes))
            {
                return lanes;
            }
            return Array.Empty<string>();
        }
    }
}
