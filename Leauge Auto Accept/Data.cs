using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Leauge_Auto_Accept
{
    public class itemList
    {
        public string name { get; set; }
        public string id { get; set; }
        public bool free { get; set; }
        /// <summary>LCU local asset path for the icon (e.g. /lol-game-data/assets/v1/champion-icons/1.png). May be null.</summary>
        public string portrait { get; set; }
        /// <summary>LCU asset path of the splash art (skins only).</summary>
        public string splash { get; set; }
        /// <summary>The colour variants of a skin (skins only).</summary>
        public List<itemList> chromas { get; set; } = new();
        /// <summary>The one or two colours the client shows for a chroma, as #RRGGBB (chromas only).</summary>
        public string[] colors { get; set; }
    }

    public class spellList
    {
        public string name { get; set; }
        public string id { get; set; }
        public List<string> gameModes { get; set; } = new();
        /// <summary>LCU local asset path for the icon. May be null.</summary>
        public string iconPath { get; set; }
    }

    /// <summary>A single rune slot (one row of choices) inside a rune style.</summary>
    public class runeSlot
    {
        /// <summary>kKeyStone, kMixedRegularSplashable or kStatMod.</summary>
        public string type { get; set; }
        public string slotLabel { get; set; }
        public List<int> perks { get; set; } = new();

        public bool isKeyStone => type == "kKeyStone";
        public bool isStatMod => type == "kStatMod";
    }

    /// <summary>A rune tree (Precision, Domination, Sorcery, Resolve, Inspiration).</summary>
    public class runeStyle
    {
        public int id { get; set; }
        public string name { get; set; }
        /// <summary>LCU local asset path for the tree icon.</summary>
        public string iconPath { get; set; }
        public List<int> allowedSubStyles { get; set; } = new();
        public List<runeSlot> slots { get; set; } = new();
        /// <summary>A valid default 9-rune setup: keystone, 3 primary, 2 secondary, 3 stat mods.</summary>
        public List<int> defaultPerks { get; set; } = new();
        public int defaultSubStyle { get; set; }
    }

    /// <summary>An individual rune (from perks.json).</summary>
    public class runePerk
    {
        public int id { get; set; }
        public string name { get; set; }
        public string shortDesc { get; set; }
        /// <summary>LCU local asset path for the rune icon.</summary>
        public string iconPath { get; set; }
    }

    internal class Data
    {
        private static readonly NLog.ILogger Log = NLog.LogManager.GetCurrentClassLogger();

        // League Classic ("Jade") is a legacy mode that re-lists the same champions under
        // shifted ids (60000+) and the same summoner spells under a "JADE" game mode.
        // Exclude both so the pickers don't show every champion/spell twice.
        private const int LeagueClassicChampionIdOffset = 60000;
        private const string LeagueClassicGameMode = "JADE";

        public static List<itemList> champsSorted = new List<itemList>();
        public static List<spellList> spellsSorted = new List<spellList>();

        // Rune data used by the rune maker (rune trees, their slots, and the individual runes).
        public static List<runeStyle> runeStyles = new List<runeStyle>();
        private static readonly Dictionary<int, runePerk> runePerks = new Dictionary<int, runePerk>();

        // Client display order of the rune trees.
        private static readonly int[] RuneStyleOrder = { 8000, 8100, 8200, 8400, 8300 };

        // Stat shards are not listed in perks.json, so their names and icons are defined here.
        private static readonly Dictionary<int, string> StatModNames = new Dictionary<int, string>
        {
            { 5001, "Health Scaling" },
            { 5002, "Armor" },
            { 5003, "Magic Resist" },
            { 5005, "Attack Speed" },
            { 5007, "Ability Haste" },
            { 5008, "Adaptive Force" },
            { 5010, "Move Speed" },
            { 5011, "Tenacity" },
            { 5013, "Health" },
        };

        private static readonly Dictionary<int, string> StatModIcons = new Dictionary<int, string>
        {
            { 5001, "statmodshealthscalingicon.png" },
            { 5002, "statmodsarmoricon.png" },
            { 5003, "statmodsmagicresicon.png" },
            { 5005, "statmodsattackspeedicon.png" },
            { 5007, "statmodscdrscalingicon.png" },
            { 5008, "statmodsadaptiveforceicon.png" },
            { 5010, "statmodsmovementspeedicon.png" },
            { 5011, "statmodstenacityicon.png" },
            { 5013, "statmodshealthplusicon.png" },
        };

        public static long currentSummonerId = 0;
        public static string currentChatId = "";
        public static string currentSummonerName = "";

        public static bool loadSummonerId()
        {
            Log.Debug("currentSummonerId={0}", currentSummonerId);
            if (currentSummonerId == 0)
            {
                Log.Info("Loading summonerId from service");
                var currentSummoner = LCU.clientRequestUntilSuccess<LCUTypes.LolSummonerV1CurrentSummoner>("GET", "lol-summoner/v1/current-summoner");
                if (!currentSummoner.IsSuccessStatusCode || currentSummoner.Data == null)
                {
                    Log.Warn("Failed to load summoner id. statusCode={0} responseStatus={1}", currentSummoner.StatusCode, currentSummoner.ResponseStatus);
                    return false;
                }
                currentSummonerId = currentSummoner.Data.SummonerId;
                currentSummonerName = string.IsNullOrWhiteSpace(currentSummoner.Data.DisplayName)
                    ? currentSummoner.Data.GameName
                    : currentSummoner.Data.DisplayName;
            }
            return true;
        }

        public static bool loadPlayerChatId()
        {
            var chatProfileResp = LCU.clientRequest<LCUTypes.LolChatMeV1>("GET", "lol-chat/v1/me");
            if (!chatProfileResp.IsSuccessStatusCode || chatProfileResp.Data == null)
            {
                Log.Warn("Failed to load player chat id. statusCode={0} responseStatus={1}", chatProfileResp.StatusCode, chatProfileResp.ResponseStatus);
                return false;
            }
            currentChatId = chatProfileResp.Data.Id;
            currentSummonerId = chatProfileResp.Data.SummonerId;
            return true;
        }

        public static bool loadChampionsList()
        {
            Log.Debug("champsSorted.Count={0}", champsSorted?.Count);
            if (champsSorted.Any())
            {
                return true;
            }

            if (LCU.isLeagueOpen && loadSummonerId())
            {
                Log.Info("Loading available champions list from service");

                var ownedChampsResp = LCU.clientRequestUntilSuccess<LCUTypes.LolChampionsInventoriesChampionsMinimalV1[]>("GET", $"lol-champions/v1/inventories/{currentSummonerId}/champions-minimal");
                if (ownedChampsResp.IsSuccessStatusCode && ownedChampsResp.Data != null)
                {
                    champsSorted = ownedChampsResp.Data
                        .Where(x => x.Name != "None" && x.Id < LeagueClassicChampionIdOffset)
                        .Select(x =>
                        {
                            bool isAvailable = x.Ownership.Owned || x.Ownership.XboxGPReward || x.FreeToPlay;
                            return new itemList() { name = x.Name, id = x.Id.ToString(), free = isAvailable, portrait = x.SquarePortraitPath };
                        })
                        .OrderBy(x => x.name)
                        .ToList();

                    return true;
                }

                Log.Warn("Failed to load champions list. statusCode={0} responseStatus={1}", ownedChampsResp.StatusCode, ownedChampsResp.ResponseStatus);
            }

            return loadChampionsFromCdn();
        }

        /// <summary>Fallback champion list from CommunityDragon (works with the client closed).</summary>
        private static bool loadChampionsFromCdn()
        {
            Log.Info("Loading champions list from CommunityDragon");

            string json = Cdn.GetText("v1/champion-summary.json");
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            try
            {
                using var doc = JsonDocument.Parse(json);
                var champs = new List<itemList>();

                foreach (var element in doc.RootElement.EnumerateArray())
                {
                    if (!element.TryGetProperty("id", out var idProp))
                        continue;

                    int id = idProp.GetInt32();
                    if (id < 0 || id >= LeagueClassicChampionIdOffset)
                        continue;

                    string name = element.TryGetProperty("name", out var nameProp) ? nameProp.GetString() : null;
                    if (string.IsNullOrWhiteSpace(name) || name == "None")
                        continue;

                    string portrait = element.TryGetProperty("squarePortraitPath", out var pathProp) ? pathProp.GetString() : null;

                    champs.Add(new itemList() { name = name, id = id.ToString(), free = true, portrait = portrait });
                }

                champsSorted = champs.OrderBy(x => x.name).ToList();
                return champsSorted.Any();
            }
            catch (Exception ex)
            {
                Log.Warn(ex, "Failed to parse champion list from CommunityDragon");
                return false;
            }
        }

        /// <summary>The skins of a champion and their chromas, limited to the given ids (null = all of them).</summary>
        public static List<itemList> loadSkins(string championId, HashSet<int> owned)
        {
            var skins = new List<itemList>();
            string json = loadAssetText("v1/champions/" + championId + ".json");
            if (string.IsNullOrWhiteSpace(json))
            {
                return skins;
            }

            try
            {
                foreach (var skin in JsonNode.Parse(json)?["skins"]?.AsArray() ?? new JsonArray())
                {
                    int id = (int?)skin?["id"] ?? 0;
                    if (id > 0 && (owned == null || owned.Contains(id)))
                    {
                        var item = new itemList { name = (string)skin["name"], id = id.ToString(), portrait = (string)skin["tilePath"], splash = (string)skin["splashPath"] };
                        foreach (var chroma in skin["chromas"]?.AsArray() ?? new JsonArray())
                        {
                            var colors = chroma?["colors"]?.AsArray();
                            int chromaId = (int?)chroma?["id"] ?? 0;
                            if (colors?.Count > 0 && (owned == null || owned.Contains(chromaId)))
                            {
                                item.chromas.Add(new itemList
                                {
                                    name = (string)chroma["name"],
                                    id = chromaId.ToString(),
                                    portrait = (string)chroma["chromaPath"],
                                    colors = colors.Select(c => (string)c).ToArray()
                                });
                            }
                        }
                        skins.Add(item);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warn(ex, "Failed to parse skins of champion {0}", championId);
            }
            return skins;
        }

        /// <summary>
        /// The logged-in account's champions with their mastery points, best first, or null when the client
        /// is closed or does not answer (yet). Never cached: the player may switch accounts.
        /// </summary>
        public static List<(string id, int points)> loadTopChampions()
        {
            if (!LCU.isLeagueOpen)
            {
                return null;
            }

            var resp = LCU.clientRequest("GET", "lol-champion-mastery/v1/local-player/champion-mastery");
            if (!resp.IsSuccessStatusCode || string.IsNullOrWhiteSpace(resp.Content))
            {
                Log.Warn("Failed to load champion mastery. statusCode={0}", resp.StatusCode);
                return null;
            }

            try
            {
                using var doc = JsonDocument.Parse(resp.RawBytes);
                return doc.RootElement.EnumerateArray()
                    .Select(m => (id: m.GetProperty("championId").GetInt32().ToString(), points: m.GetProperty("championPoints").GetInt32()))
                    .OrderByDescending(m => m.points)
                    .ToList();
            }
            catch (Exception ex)
            {
                Log.Warn(ex, "Failed to parse champion mastery.");
                return null;
            }
        }

        /// <summary>
        /// Ids of the champion's skins and chromas the logged-in account can use, or null when the client
        /// is closed or does not answer (yet). Never cached: the player may switch accounts.
        /// </summary>
        public static HashSet<int> loadOwnedSkinIds(string championId)
        {
            try
            {
                if (!LCU.isLeagueOpen || !loadSummonerId())
                {
                    return null;
                }

                var resp = LCU.clientRequest("GET", $"lol-champions/v1/inventories/{currentSummonerId}/champions/{championId}/skins");
                if (!resp.IsSuccessStatusCode || string.IsNullOrWhiteSpace(resp.Content))
                {
                    Log.Warn("Failed to load owned skins. statusCode={0}", resp.StatusCode);
                    return null;
                }

                static bool IsTrue(JsonElement e, string name) =>
                    e.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;

                var owned = new HashSet<int>();
                void AddUsable(JsonElement skin)
                {
                    bool usable = IsTrue(skin, "isBase")
                        || (skin.TryGetProperty("ownership", out var ownership)
                            && (IsTrue(ownership, "owned")
                                || (ownership.TryGetProperty("rental", out var rental) && IsTrue(rental, "rented"))));
                    if (usable && skin.TryGetProperty("id", out var id))
                    {
                        owned.Add(id.GetInt32());
                    }
                }

                using var doc = JsonDocument.Parse(resp.RawBytes);
                foreach (var skin in doc.RootElement.EnumerateArray())
                {
                    AddUsable(skin);
                    if (skin.TryGetProperty("chromas", out var chromas) && chromas.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var chroma in chromas.EnumerateArray())
                        {
                            AddUsable(chroma);
                        }
                    }
                }
                return owned.Count > 0 ? owned : null;
            }
            catch (Exception ex)
            {
                Log.Warn(ex, "Failed to parse owned skins.");
                return null;
            }
        }

        /// <summary>
        /// Loads the rune trees, their slots and the individual runes from the client's asset
        /// data (or the CommunityDragon mirror when the client is closed).
        /// </summary>
        public static bool loadRuneStyles()
        {
            Log.Debug("runeStyles.Count={0}", runeStyles?.Count);
            if (runeStyles.Any())
            {
                return true;
            }

            string stylesJson = loadAssetText("v1/perkstyles.json");
            string perksJson = loadAssetText("v1/perks.json");

            if (string.IsNullOrWhiteSpace(stylesJson))
            {
                Log.Warn("Failed to load rune styles.");
                return false;
            }

            try
            {
                parseRuneStyles(stylesJson);
                if (!string.IsNullOrWhiteSpace(perksJson))
                {
                    parseRunePerks(perksJson);
                }

                // Present the trees in the same order the client does.
                runeStyles = runeStyles
                    .OrderBy(s => Array.IndexOf(RuneStyleOrder, s.id))
                    .ToList();

                return runeStyles.Any();
            }
            catch (Exception ex)
            {
                Log.Warn(ex, "Failed to parse rune data.");
                return false;
            }
        }

        private static string loadAssetText(string relativePath)
        {
            if (LCU.isLeagueOpen)
            {
                var resp = LCU.clientRequest("GET", "lol-game-data/assets/" + relativePath);
                if (resp.IsSuccessStatusCode && !string.IsNullOrWhiteSpace(resp.Content))
                {
                    return resp.Content;
                }
            }

            return Cdn.GetText(relativePath);
        }

        private static void parseRuneStyles(string json)
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("styles", out var styles))
            {
                return;
            }

            foreach (var s in styles.EnumerateArray())
            {
                var style = new runeStyle
                {
                    id = s.GetProperty("id").GetInt32(),
                    name = s.TryGetProperty("name", out var n) ? n.GetString() : null,
                    iconPath = s.TryGetProperty("iconPath", out var ip) ? ip.GetString() : null
                };

                if (s.TryGetProperty("allowedSubStyles", out var allowed))
                {
                    foreach (var child in allowed.EnumerateArray())
                        style.allowedSubStyles.Add(child.GetInt32());
                }
                if (s.TryGetProperty("defaultSubStyle", out var sub))
                {
                    style.defaultSubStyle = sub.GetInt32();
                }
                if (s.TryGetProperty("defaultPerks", out var defaults))
                {
                    foreach (var child in defaults.EnumerateArray())
                        style.defaultPerks.Add(child.GetInt32());
                }
                if (s.TryGetProperty("slots", out var slots))
                {
                    foreach (var sl in slots.EnumerateArray())
                    {
                        var slot = new runeSlot
                        {
                            type = sl.TryGetProperty("type", out var t) ? t.GetString() : null,
                            slotLabel = sl.TryGetProperty("slotLabel", out var l) ? l.GetString() : null
                        };
                        if (sl.TryGetProperty("perks", out var perks))
                        {
                            foreach (var child in perks.EnumerateArray())
                                slot.perks.Add(child.GetInt32());
                        }
                        style.slots.Add(slot);
                    }
                }

                runeStyles.Add(style);
            }
        }

        private static void parseRunePerks(string json)
        {
            using var doc = JsonDocument.Parse(json);
            foreach (var p in doc.RootElement.EnumerateArray())
            {
                if (!p.TryGetProperty("id", out var idProp))
                {
                    continue;
                }

                int id = idProp.GetInt32();
                runePerks[id] = new runePerk
                {
                    id = id,
                    name = p.TryGetProperty("name", out var n) ? n.GetString() : null,
                    shortDesc = p.TryGetProperty("shortDesc", out var sd) ? sd.GetString() : null,
                    iconPath = p.TryGetProperty("iconPath", out var ip) ? ip.GetString() : null
                };
            }
        }

        public static bool loadSpellsList()
        {
            Log.Debug("spellsSorted.Count={0}", spellsSorted?.Count);
            if (spellsSorted.Any())
            {
                return true;
            }

            JsonArray spells = null;

            if (LCU.isLeagueOpen)
            {
                var spellsResp = LCU.clientRequest<JsonArray>("GET", "lol-game-data/assets/v1/summoner-spells.json");
                if (spellsResp.IsSuccessStatusCode && spellsResp.Data != null)
                {
                    spells = spellsResp.Data;
                }
                else
                {
                    Log.Warn("Failed to load spells list. statusCode={0} responseStatus={1}", spellsResp.StatusCode, spellsResp.ResponseStatus);
                }
            }

            if (spells == null)
            {
                // Fallback so the summoner spell list also works with the client closed.
                string json = Cdn.GetText("v1/summoner-spells.json");
                if (string.IsNullOrWhiteSpace(json))
                {
                    return false;
                }
                spells = JsonNode.Parse(json)?.AsArray();
            }

            if (spells == null)
            {
                return false;
            }

            spellsSorted = parseSpells(spells);
            return true;
        }

        private static List<spellList> parseSpells(JsonArray spells)
        {
            // Add to list with names and available gamemodes
            var spellsTmp = new List<spellList>(20);
            foreach (var spell in spells)
            {
                if (spell == null)
                    continue;

                var gameModes = System.Text.Json.JsonSerializer.Deserialize<List<string>>(spell["gameModes"]) ?? new List<string>();

                // Skip if array is spell has no available gamemodes
                if (gameModes.Count == 0)
                    continue;

                // Skip League Classic ("Jade") spells - they duplicate the normal summoner spells.
                if (gameModes.All(m => m == LeagueClassicGameMode))
                    continue;

                // Skip game-mode placeholder stubs ("Placeholder", "Placeholder and Attack-Smite")
                // that only exist for Ultimate Spellbook and would show as empty tiles.
                string spellName = (string)spell["name"];
                if (string.IsNullOrWhiteSpace(spellName) ||
                    spellName.IndexOf("Placeholder", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;

                spellsTmp.Add(new spellList()
                {
                    name = spellName,
                    id = spell["id"].ToString(),
                    gameModes = gameModes,
                    iconPath = spell["iconPath"]?.ToString()
                });
            }

            // The data source lists the same spell once per game mode (e.g. Flash appears
            // for Summoner's Rift, ARAM, URF, Arena...). Collapse those variants into a
            // single entry per display name so the picker doesn't show duplicates.
            spellsTmp = spellsTmp
                .Where(s => !string.IsNullOrWhiteSpace(s.name))
                .GroupBy(s => s.name, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.OrderByDescending(s => s.gameModes.Count).First())
                .ToList();

            // Remove spells from the list for gamemodes where the user has no choice
            foreach (var spell in spellsTmp.ToList())
            {
                foreach (var mode in spell.gameModes.ToList())
                {
                    int count = 0;

                    foreach (var otherSpell in spellsTmp)
                    {
                        if (otherSpell.gameModes.Contains(mode))
                            count++;
                    }
                    if (count <= 2)
                        spell.gameModes.Remove(mode);
                }
                if (spell.gameModes.Count == 0)
                    spellsTmp.Remove(spell);
            }

            return spellsTmp;
        }

        public static string championNameById(string id)
        {
            var match = champsSorted.FirstOrDefault(c => c.id == id);
            return match?.name;
        }

        public static itemList championById(string id)
        {
            return champsSorted.FirstOrDefault(c => c.id == id);
        }

        public static runeStyle runeStyleById(int id)
        {
            return runeStyles.FirstOrDefault(s => s.id == id);
        }

        public static runePerk runePerkById(int id)
        {
            return runePerks.TryGetValue(id, out var perk) ? perk : null;
        }

        /// <summary>Display name for a rune id (also covers stat shards).</summary>
        public static string runeNameById(int id)
        {
            var perk = runePerkById(id);
            if (perk != null)
            {
                return perk.name;
            }
            return StatModNames.TryGetValue(id, out var name) ? name : "Rune " + id;
        }

        /// <summary>LCU asset path for a rune id (also covers stat shards).</summary>
        public static string runeIconById(int id)
        {
            var perk = runePerkById(id);
            if (perk != null && !string.IsNullOrWhiteSpace(perk.iconPath))
            {
                return perk.iconPath;
            }
            return StatModIcons.TryGetValue(id, out var file)
                ? "/lol-game-data/assets/v1/perk-images/statmods/" + file
                : null;
        }

        public static spellList spellById(string id)
        {
            return spellsSorted.FirstOrDefault(s => s.id == id);
        }

        // Role/position icons only exist in the Clash plugin asset tree on CommunityDragon (the
        // LCU asset server does not serve them), so they are addressed by absolute URL.
        private const string PositionIconBase =
            "https://raw.communitydragon.org/latest/plugins/rcp-fe-lol-clash/global/default/assets/images/position-selector/positions/";

        private static readonly string[] RoleIconFiles =
        {
            "icon-position-top.png",
            "icon-position-jungle.png",
            "icon-position-middle.png",
            "icon-position-bottom.png",
            "icon-position-utility.png",
            "icon-position-fill.png"
        };

        /// <summary>Absolute CommunityDragon URL for a role slot's position icon.</summary>
        public static string roleIcon(int role)
        {
            if (role < 0 || role >= RoleIconFiles.Length)
            {
                role = Settings.RoleFill;
            }
            return PositionIconBase + RoleIconFiles[role];
        }

        /// <summary>
        /// Warms the icon cache with every rune tree and rune icon so the rune maker paints
        /// them immediately instead of showing placeholder letters while they download.
        /// </summary>
        /// <summary>Asset paths of every rune tree, rune and stat shard icon.</summary>
        public static HashSet<string> runeIconPaths()
        {
            var paths = new HashSet<string>(StringComparer.Ordinal);
            foreach (var style in runeStyles)
            {
                if (!string.IsNullOrWhiteSpace(style.iconPath))
                {
                    paths.Add(style.iconPath);
                }

                foreach (var slot in style.slots)
                {
                    foreach (var perkId in slot.perks)
                    {
                        string icon = runeIconById(perkId);
                        if (!string.IsNullOrWhiteSpace(icon))
                        {
                            paths.Add(icon);
                        }
                    }
                }
            }

            return paths;
        }

        public static void preloadRuneIcons()
        {
            // The assets are tiny, so a handful in parallel is plenty for a background warm-up.
            System.Threading.Tasks.Parallel.ForEach(
                runeIconPaths(),
                new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 6 },
                path => Icons.Get(path));
        }
    }
}
