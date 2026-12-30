using RestSharp;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;

namespace Leauge_Auto_Accept
{
    internal class MainLogic
    {
        private static readonly NLog.ILogger Log = NLog.LogManager.GetCurrentClassLogger();

        public static bool isAutoAcceptOn = false;

        private static bool pickedChamp = false;
        private static bool lockedChamp = false;
        private static bool pickedBan = false;
        private static bool lockedBan = false;
        private static bool pickedSpell1 = false;
        private static bool pickedSpell2 = false;
        private static bool sentChatMessages = false;
        private static bool skinDone = false;
        private static int skinAttempts = 0;

        // Arena
        private static bool isArena = false;
        private static string crowdFavorite1ChampId = "";
        private static string crowdFavorite2ChampId = "";
        private static string crowdFavorite3ChampId = "";
        private static string crowdFavorite4ChampId = "";
        private static string crowdFavorite5ChampId = "";

        // Queues where a per-role pick applies: Solo/Duo, Ranked Flex and Ranked 5s.
        private static readonly HashSet<int> rankedQueueIds = new HashSet<int> { 420, 440, 4 };

        // Role slot used for the current champ select (resolved from the assigned position).
        private static int currentRole = Settings.RoleFill;

        private static long champSelectStart;
        private static string lastChatRoom = "";

        private static long queueStartTime;
        private static string lastPhase = "";

        public static void acceptQueue()
        {
            while (true)
            {
                if (isAutoAcceptOn)
                {
                    var gameSessionResp = LCU.clientRequest<LCUTypes.LolGameflowSessionV1>("GET", "lol-gameflow/v1/session");

                    if (gameSessionResp.IsSuccessful && gameSessionResp.Data != null)
                    {
                        var gameSession = gameSessionResp.Data;

                        Log.Info("Phase={0}", gameSession.Phase);

                        if (Settings.autoRestartQueue)
                        {
                            handleQueueRestart(gameSession.Phase);
                        }

                        switch (gameSession.Phase)
                        {
                            case "Lobby":
                                Thread.Sleep(5000);
                                break;
                            case "Matchmaking":
                                handleMatchmakingCancel();
                                Thread.Sleep(2000);
                                break;
                            case "ReadyCheck":
                                handleMatchmakingAccept();
                                break;
                            case "ChampSelect":
                                var gameMode = gameSessionResp.Data.GameData?.Queue?.GameMode ?? "";
                                //Console.WriteLine(gameMode);
                                //Console.ReadLine();
                                handleChampSelect(gameMode);
                                handlePickOrderSwap();
                                break;
                            case "InProgress":
                                // No need to spam requests
                                // In game
                                Thread.Sleep(9000);
                                break;
                            case "WaitingForStats":
                                // No need to spam requests
                                // Waiting for stats screen (nice game riot)
                                Thread.Sleep(9000);
                                break;
                            case "PreEndOfGame":
                                // No need to spam requests
                                // Honor screen
                                Thread.Sleep(9000);
                                break;
                            case "EndOfGame":
                                // No need to spam requests
                                // End of game stats screen
                                Thread.Sleep(5000);
                                break;
                            default:
                                // Debug.WriteLine(phase);
                                // TODO: add more special cases?
                                Thread.Sleep(1000);
                                break;
                        }

                        if (gameSession.Phase != "ChampSelect")
                        {
                            lastChatRoom = "";
                        }
                    }
                    Thread.Sleep(1000);
                }
                else
                {
                    Thread.Sleep(10000);
                }
            }
        }

        private static void handleMatchmakingCancel()
        {
            if (!Settings.cancelQueueAfterDodge)
            {
                return;
            }
            if (lastChatRoom != "")
            {
                LCU.clientRequest("DELETE", "lol-lobby/v2/lobby/matchmaking/search");
                lastChatRoom = "";
            }
        }

        private static void handleMatchmakingAccept()
        {
            if (!Settings.cancelQueueAfterDodge)
            {
                LCU.clientRequest("POST", "lol-matchmaking/v1/ready-check/accept");
                return;
            }
            else
            {
                if (lastChatRoom != "")
                {
                    LCU.clientRequest("POST", "lol-matchmaking/v1/ready-check/decline");
                    lastChatRoom = "";
                }
                else
                {
                    LCU.clientRequest("POST", "lol-matchmaking/v1/ready-check/accept");
                }
            }
        }

        private static void handleQueueRestart(string phase)
        {
            if (phase == "Matchmaking" && phase != lastPhase)
            {
                queueStartTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            }
            else if (phase == "Matchmaking")
            {
                long currentTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
                if ((currentTime - Settings.queueMaxTime) > queueStartTime)
                {
                    LCU.clientRequest("DELETE", "lol-lobby/v2/lobby/matchmaking/search");
                    LCU.clientRequest("POST", "lol-lobby/v2/lobby/matchmaking/search");
                    queueStartTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
                }
            }
            lastPhase = phase;
        }


        private static void handleChampSelect(string gameMode)
        {
            // Get data for the current ongoing champ select
            var currentChampSelect = LCU.clientRequest<LCUTypes.LolChampSelectSessionV1>("GET", "lol-champ-select/v1/session");

            if (currentChampSelect.IsSuccessStatusCode && currentChampSelect.Data != null)
            {
                // Resolve the role to pick for (re-evaluated each poll so position swaps are picked up).
                currentRole = resolveRoleIndex(currentChampSelect.Data, currentChampSelect.Data.LocalPlayerCellId);

                // Get needed data from the current champ select 
                string currentChatRoom = currentChampSelect.Data.ChatDetails?.MultiUserChatId ?? "";
                if (lastChatRoom != currentChatRoom || lastChatRoom == "")
                {
                    // Reset stuff in case someone dodged the champ select
                    Log.Debug("Resetting variables due to chat room change. currentChatRoom={0} lastChatRoom={1}", currentChatRoom, lastChatRoom);

                    pickedChamp = false;
                    lockedChamp = false;
                    pickedBan = false;
                    lockedBan = false;
                    pickedSpell1 = false;
                    pickedSpell2 = false;
                    sentChatMessages = false;
                    skinDone = false;
                    skinAttempts = 0;
                    champSelectStart = DateTimeOffset.Now.ToUnixTimeMilliseconds();

                    isArena = currentChampSelect.Data.QueueId == 1700; //1700=arena
                    crowdFavorite1ChampId = "";
                    crowdFavorite2ChampId = "";
                    crowdFavorite3ChampId = "";
                    crowdFavorite4ChampId = "";
                    crowdFavorite5ChampId = "";
                }
                lastChatRoom = currentChatRoom;

                handleSkin(currentChampSelect.Data, Settings.effectiveRole(currentRole));

                Log.Debug("pickedChamp={0} lockedChamp={1} pickedBan={2} lockedBan={3} pickedSpell1={4} pickedSpell2={5}", pickedChamp, lockedChamp, pickedBan, lockedBan, pickedSpell1, pickedSpell2, sentChatMessages);
                if (pickedChamp && lockedChamp && pickedBan && lockedBan && pickedSpell1 && pickedSpell2 && sentChatMessages)
                {
                    // Sleep a little if we already did everything we needed to do
                    Log.Debug("Sleep 1000");
                    Thread.Sleep(1000);
                }
                else
                {
                    // Get more needed data from the current champ select
                    int pickRole = Settings.effectiveRole(currentRole);
                    if (Settings.roleChamp[pickRole][1] == "0" && !isArena)
                    {
                        pickedChamp = true;
                        lockedChamp = true;
                    }
                    Settings.resolveBan(currentRole, out string[] ban, out _);
                    if (ban[1] == "0")
                    {
                        pickedBan = true;
                        lockedBan = true;
                    }
                    if (!Settings.chatMessagesEnabled)
                    {
                        sentChatMessages = true;
                    }
                    else
                    {
                        if (Settings.chatMessages.Count == 0)
                        {
                            sentChatMessages = true;
                        }
                    }

                    if (isArena)
                    {
                        // Output example:
                        //[
                        // 51,
                        // 23,
                        // 120,
                        // 555,
                        // 111
                        //]
                        // It's misspelled in the endpoint as "favorte" instead of "favorite"
                        var arenaCrowdFavorites = LCU.clientRequest("GET", "lol-lobby-team-builder/champ-select/v1/crowd-favorte-champion-list");
                        if (arenaCrowdFavorites.IsSuccessStatusCode)
                        {
                            var arenaCrowdFavoritesData = JsonNode.Parse(arenaCrowdFavorites.Content)?.AsArray();

                            // Might be less than 5 champs if the player doesn't own that many champs
                            if (arenaCrowdFavoritesData?.Count > 0) crowdFavorite1ChampId = arenaCrowdFavoritesData[0]?.ToString() ?? "";
                            if (arenaCrowdFavoritesData?.Count > 1) crowdFavorite2ChampId = arenaCrowdFavoritesData[1]?.ToString() ?? "";
                            if (arenaCrowdFavoritesData?.Count > 2) crowdFavorite3ChampId = arenaCrowdFavoritesData[2]?.ToString() ?? "";
                            if (arenaCrowdFavoritesData?.Count > 3) crowdFavorite4ChampId = arenaCrowdFavoritesData[3]?.ToString() ?? "";
                            if (arenaCrowdFavoritesData?.Count > 4) crowdFavorite5ChampId = arenaCrowdFavoritesData[4]?.ToString() ?? "";
                        }
                    }
                    
                    if (isArena || !pickedChamp || !lockedChamp || !pickedBan || !lockedBan)
                    {
                        handleChampSelectActions(currentChampSelect.Data, currentChampSelect.Data.LocalPlayerCellId, pickRole);
                    }
                    if (!sentChatMessages)
                    {
                        handleChampSelectChat(currentChatRoom);
                    }

                    // Handle Summoner Spell selection (per-role, falling back to the Fill slot)
                    Settings.resolveSpells(currentRole, out string[] spell1, out string[] spell2);

                    if (!pickedSpell1 || !pickedSpell2)
                    {
                        pickedSpell1 = pickedSpell2 = handleSpells(currentChampSelect.Data, spellFor(spell1, gameMode), spellFor(spell2, gameMode));
                    }
                }
            }
        }

        /// <summary>The spell's id, or 0 when none is configured or the game mode does not have it.</summary>
        private static int spellFor(string[] slot, string gameMode)
        {
            var spell = Data.spellsSorted.FirstOrDefault(s => s.id == slot[1]);
            return spell != null && spell.gameModes.Contains(gameMode) ? int.Parse(spell.id) : 0;
        }

        /// <summary>
        /// Selects the given spells (0 = keep the player's own) and returns whether that is done. Both
        /// keys go in one request, so a spell that only changes keys is never asked for twice.
        /// </summary>
        private static bool handleSpells(LCUTypes.LolChampSelectSessionV1 session, int want1, int want2)
        {
            var me = session.MyTeam?.FirstOrDefault(x => x.CellId == session.LocalPlayerCellId);
            if ((want1 == 0 && want2 == 0) || me == null)
            {
                return want1 == 0 && want2 == 0;
            }

            int first = want1 != 0 ? want1 : me.Spell1Id;
            int second = want2 != 0 ? want2 : me.Spell2Id;
            if (first == second)
            {
                // The wanted spell is on the other key already: trade places.
                if (want2 == 0) second = me.Spell1Id;
                else first = me.Spell2Id;
            }
            if (first == me.Spell1Id && second == me.Spell2Id)
            {
                return true;
            }

            return LCU.clientRequest("PATCH", "lol-champ-select/v1/session/my-selection", new { spell1Id = first, spell2Id = second }).IsSuccessStatusCode;
        }


        /// <summary>
        /// Selects the skin configured for the champion the player ended up with, once it is locked in,
        /// in its chroma if one is set. The plain skin is used when the client refuses the chroma.
        /// A skin the account cannot use is skipped, leaving the client's own choice in place.
        /// </summary>
        private static void handleSkin(LCUTypes.LolChampSelectSessionV1 session, int role)
        {
            var me = session.MyTeam?.FirstOrDefault(x => x.CellId == session.LocalPlayerCellId);
            if (skinDone || me == null || me.ChampionId <= 0)
            {
                return;
            }

            int skinId = Settings.resolveSkin(role, me.ChampionId, out int chromaId);
            bool stillPicking = session.Actions?.SelectMany(list => list.AsArray()).Any(x =>
                (int?)x["actorCellId"] == session.LocalPlayerCellId
                && (string)x["type"] == "pick"
                && (bool?)x["completed"] == false) == true;
            if (skinId == 0 || stillPicking)
            {
                return;
            }

            int wantedId = chromaId != 0 && skinAttempts < 3 ? chromaId : skinId;

            // Stop once the client confirms it, so a skin the player then picks by hand is left alone.
            if (me.SelectedSkinId == wantedId || (chromaId != 0 && me.SelectedSkinId == chromaId) || skinAttempts >= 5)
            {
                skinDone = true;
                return;
            }
            skinAttempts++;

            if (!canUseSkin(skinId))
            {
                Log.Info("Skin {0} is not available on this account, skipping", skinId);
                skinDone = true;
                return;
            }

            LCU.clientRequest("PATCH", "lol-champ-select/v1/session/my-selection", new { selectedSkinId = wantedId });
        }

        private static bool canUseSkin(int skinId)
        {
            var resp = LCU.clientRequest("GET", "lol-champ-select/v1/pickable-skin-ids");
            if (resp.IsSuccessStatusCode && !string.IsNullOrWhiteSpace(resp.Content))
            {
                try
                {
                    var ids = JsonNode.Parse(resp.Content)?.AsArray();
                    if (ids?.Count > 0)
                    {
                        return ids.Any(id => (int?)id == skinId);
                    }
                }
                catch (Exception ex)
                {
                    Log.Debug(ex, "Failed to parse pickable skins.");
                }
            }

            // Unknown: let the client decide.
            return true;
        }

        /// <summary>
        /// Works out which role slot to pick for. For ranked queues the player's assigned position in
        /// champ select decides; every other mode (and unassigned positions) falls back to Fill.
        /// </summary>
        private static int resolveRoleIndex(LCUTypes.LolChampSelectSessionV1 currentChampSelect, int localPlayerCellId)
        {
            if (!rankedQueueIds.Contains(currentChampSelect.QueueId))
            {
                return Settings.RoleFill;
            }

            var player = currentChampSelect.MyTeam?.FirstOrDefault(x => x.CellId == localPlayerCellId);
            string position = player?.AssignedPosition ?? "";

            switch (position.ToLowerInvariant())
            {
                case "top": return Settings.RoleTop;
                case "jungle": return Settings.RoleJungle;
                case "middle": return Settings.RoleMid;
                case "bottom": return Settings.RoleAdc;
                case "utility": return Settings.RoleSupport;
                default: return Settings.RoleFill;
            }
        }


        private static void handleChampSelectChat(string chatId)
        {
            var conversationsResp = LCU.clientRequest<LCUTypes.LolChatConversationsV1[]>("GET", "lol-chat/v1/conversations", "");

            if (!string.IsNullOrEmpty(chatId) && conversationsResp.Content?.Contains(chatId) == true)
            {
                if (!Data.loadPlayerChatId())
                {
                    return;
                }

                long currentTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();

                if ((currentTime - Settings.chatMessagesDelay) > champSelectStart)
                {
                    handleChampSelectChatSendMsg(chatId);
                }

            }

        }

        private static void handleChampSelectChatSendMsg(string chatId)
        {
            foreach (var message in Settings.chatMessages)
            {
                Log.Info("Sending chat message '{0}'.", message);

                int attempts = 0;
                RestResponse httpRes;
                do
                {
                    string timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");

                    var json = new LCUTypes.LolChatConversationsMessagesV1 {
                        type = "chat",
                        fromId = Data.currentChatId,
                        fromSummonerId = Data.currentSummonerId,
                        isHistorical = false,
                        timestamp = timestamp,
                        body = message
                    };
                    httpRes = LCU.clientRequest("POST", $"lol-chat/v1/conversations/{chatId}/messages", json);

                    if (httpRes.IsSuccessful == true)
                    {
                        sentChatMessages = true;
                        break;
                    }

                    Log.Debug("Failed to send message.  attempts={0}", attempts);
                    attempts++;
                    Thread.Sleep(attempts * 20);
                } while (httpRes.IsSuccessful == false && attempts < 3);

            }

        }

        internal static void handleChampSelectActions(LCUTypes.LolChampSelectSessionV1 currentChampSelect, int localPlayerCellId, int role)
        {
            // This logic skips modes that aren't draft
            if (currentChampSelect.Actions == null || currentChampSelect.Actions.Count == 0) return;

            var actionsFlat = currentChampSelect.Actions.SelectMany(list => list.AsArray()); //flatten the weird two dimensional array

            foreach (var act in actionsFlat.Where(x => (int?)x["actorCellId"] == localPlayerCellId && (bool?)x["completed"] == false))
            {
                string actionType = (string)act["type"];
                int championId = (int?)act["championId"] ?? 0;
                int actId = (int?)act["id"] ?? 0;
                bool ActIsInProgress = (bool?)act["isInProgress"] ?? false;

                switch(actionType)
                {
                    case "pick":
                        handlePickAction(actId, championId, ActIsInProgress, currentChampSelect, role);
                        break;
                    case "ban":
                        handleBanAction(actId, championId, ActIsInProgress, currentChampSelect);
                        break;
                }
            }
        }

        private static bool ShouldHoverChampion(LCUTypes.LolChampSelectSessionV1 currentChampSelect)
        {
            // Hover champion when champ select starts
            string champSelectPhase = currentChampSelect.Timer.Phase;
            long currentTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            return (currentTime - Settings.pickStartHoverDelay) > champSelectStart
                   || champSelectPhase != "PLANNING"
                   || Settings.instantHover;
        }

        private static bool isInCrowdFavoriteChamps(string champId) =>
            champId == crowdFavorite1ChampId ||
            champId == crowdFavorite2ChampId ||
            champId == crowdFavorite3ChampId ||
            champId == crowdFavorite4ChampId ||
            champId == crowdFavorite5ChampId;

        private static bool isTeammateOnChampion(LCUTypes.LolChampSelectSessionV1 currentChampSelect, string champIdStr)
        {
            if (!int.TryParse(champIdStr, out int champId) || champId <= 0)
            {
                return false;
            }

            return currentChampSelect.MyTeam.Any(p =>
                p.CellId != currentChampSelect.LocalPlayerCellId &&
                (p.ChampionId == champId || p.ChampionPickIntent == champId));
        }

        private static void handlePickAction(int actId, int championId, bool ActIsInProgress, LCUTypes.LolChampSelectSessionV1 currentChampSelect, int role)
        {
            // Check if the hover gets cleared (by either a ban or teammate taking it)
            if (championId == 0) pickedChamp = false;

            if (!pickedChamp && ShouldHoverChampion(currentChampSelect))
            {
                if (isArena)
                {
                    string[] favorites = {
                        Settings.crowdFavouraiteChamp1[1],
                        Settings.crowdFavouraiteChamp2[1],
                        Settings.crowdFavouraiteChamp3[1],
                        Settings.crowdFavouraiteChamp4[1],
                        Settings.crowdFavouraiteChamp5[1]
                    };

                    foreach (var favIdStr in favorites)
                    {
                        if (!pickedChamp && int.TryParse(favIdStr, out int favId) && isInCrowdFavoriteChamps(favIdStr))
                        {
                            hoverChampion(actId, favId, "pick");
                            if (pickedChamp) championId = favId; // assign only if hover succeeded
                        }
                    }

                    // In arena mode runes and spells are disabled, so mark them as picked
                    pickedSpell1 = pickedSpell2 = true;
                }

                if (!pickedChamp && championId != -3)  //TODO: -3 is what???
                {
                    // The role slot already accounts for the assigned position (or Fill as a fallback).
                    int primaryChampId = ParseId(Settings.roleChamp[role][1]);
                    string primaryRunes = Settings.roleChampRunes[role][1];
                    int backupChampId = ParseId(Settings.roleBackupChamp[role][1]);
                    string backupRunes = Settings.roleBackupChampRunes[role][1];

                    // Try this role's first choice, then its backup if the first was taken/banned
                    if (primaryChampId > 0)
                    {
                        hoverChampion(actId, primaryChampId, "pick");
                        handleRunes(primaryRunes);
                    }

                    // If first choice didn't work (pickedChamp is still false), try second choice
                    if (!pickedChamp && backupChampId > 0)
                    {
                        hoverChampion(actId, backupChampId, "pick");
                        handleRunes(backupRunes);
                        if (pickedChamp) championId = backupChampId;
                    }
                    else
                    {
                        championId = primaryChampId;
                    }
                }
            }

            if (ActIsInProgress == true)
            {
                if (Log.IsDebugEnabled)
                    Log.Debug($"ActIsInProgress: {ActIsInProgress} | pickedChamp: {pickedChamp}, lockedChamp: {lockedChamp}, championId: {championId}");

                if (isArena && Settings.bravery)
                {
                    if (!pickedChamp)
                    {
                        hoverChampion(actId, -3, "pick");
                        if (pickedChamp) championId = -3;
                    }

                    lockedChamp = false;
                }

                if (!lockedChamp)
                {
                    if (Settings.instaLock) 
                        lockChampion(actId, championId, "pick");
                    else 
                        checkLockDelay(actId, championId, currentChampSelect, "pick");
                }
            }
        }

        private static void handleBanAction(int actId, int championId, bool ActIsInProgress, LCUTypes.LolChampSelectSessionV1 currentChampSelect)
        {
            string champSelectPhase = currentChampSelect.Timer.Phase;

            // make sure it's my turn to pick and that it is not the planning phase anymore
            if (ActIsInProgress == true && champSelectPhase != "PLANNING")
            {

                if (!pickedBan)
                {
                    // Hover champion when champ select starts
                    long currentTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();

                    if (currentTime - Settings.banStartHoverDelay > champSelectStart) // Check if enough time has passed since planning phase has started
                    {
                        // Ban none if the setting is disabled.
                        Settings.resolveBan(currentRole, out string[] ban, out string[] backupBan);
                        bool dontBanCrowd = isArena && Settings.banCrowdFavourite && isInCrowdFavoriteChamps(ban[1]);

                        string banTargetId;
                        if (dontBanCrowd)
                        {
                            banTargetId = "0";
                        }
                        else if (isTeammateOnChampion(currentChampSelect, ban[1]))
                        {
                            // Avoid banning a champion a teammate already picked or is intent on picking
                            banTargetId = backupBan[1];
                        }
                        else
                        {
                            banTargetId = ban[1];
                        }

                        hoverChampion(actId, ParseId(banTargetId), "ban");
                    }
                }

                if (!lockedBan)
                {
                    // Check the instaBan setting
                    if (!Settings.instaBan)
                    {
                        checkLockDelay(actId, championId, currentChampSelect, "ban");
                    }
                    else
                    {
                        lockChampion(actId, championId, "ban");
                    }
                }
            }
        }

        private static void hoverChampion(int actId, int currentChampId, string actType)
        {
            var champSelectAction = LCU.clientRequest("PATCH", $"lol-champ-select/v1/session/actions/{actId}", new { championId = currentChampId });
            if (champSelectAction.IsSuccessStatusCode)
            {
                if (actType == "pick")
                {
                    pickedChamp = true;
                }
                else if (actType == "ban")
                {
                    pickedBan = true;
                }
            }
        }

        private const string CustomRunePageName = "League Auto Accept";

        private static void handleRunes(string runesSetting)
        {
            if (string.IsNullOrWhiteSpace(runesSetting) || runesSetting == "0")
            {
                return;
            }

            // A custom page made with the rune maker is stored as an encoded rune spec.
            if (RuneSpec.TryParse(runesSetting, out var spec))
            {
                applyRuneSpec(spec);
                return;
            }

            // Otherwise fall back to activating an existing rune page by its id.
            if (int.TryParse(runesSetting, out int pageId) && pageId > 0)
            {
                Log.Info("handleRunes: activating existing page {0}", pageId);
                LCU.clientRequest("PUT", "lol-perks/v1/currentpage", pageId);
            }
        }

        /// <summary>
        /// Applies a rune page built with the rune maker by creating/updating a single managed page
        /// (so pages don't pile up) and making it the current page.
        /// </summary>
        private static void applyRuneSpec(RuneSpec spec)
        {
            Log.Info("handleRunes: applying custom page primary={0} sub={1} perks={2}",
                spec.PrimaryStyleId, spec.SubStyleId, string.Join(",", spec.PerkIds));

            var body = new Dictionary<string, object>
            {
                ["name"] = CustomRunePageName,
                ["primaryStyleId"] = spec.PrimaryStyleId,
                ["subStyleId"] = spec.SubStyleId,
                ["selectedPerkIds"] = spec.PerkIds,
                ["current"] = true
            };

            int targetId = findManagedPageId();

            if (targetId > 0)
            {
                var update = LCU.clientRequest("PUT", $"lol-perks/v1/pages/{targetId}", body);
                if (!update.IsSuccessStatusCode)
                {
                    Log.Warn("Failed to update rune page {0}. statusCode={1}", targetId, update.StatusCode);
                }
            }
            else
            {
                var create = LCU.clientRequest("POST", "lol-perks/v1/pages", body);
                if (!create.IsSuccessStatusCode)
                {
                    Log.Warn("Failed to create rune page. statusCode={0}", create.StatusCode);
                    return;
                }

                try
                {
                    targetId = (int?)JsonNode.Parse(create.Content)?["id"] ?? 0;
                }
                catch (JsonException ex)
                {
                    Log.Debug(ex, "Failed to parse created rune page response.");
                }
            }

            if (targetId > 0)
            {
                LCU.clientRequest("PUT", "lol-perks/v1/currentpage", targetId);
            }
        }

        /// <summary>Returns the id of the page previously created by this app, or 0 when absent.</summary>
        private static int findManagedPageId()
        {
            var pagesResp = LCU.clientRequest("GET", "lol-perks/v1/pages");
            if (!pagesResp.IsSuccessStatusCode || string.IsNullOrWhiteSpace(pagesResp.Content))
            {
                return 0;
            }

            try
            {
                var pages = JsonNode.Parse(pagesResp.Content)?.AsArray();
                if (pages == null)
                {
                    return 0;
                }

                foreach (var page in pages)
                {
                    if ((string)page?["name"] == CustomRunePageName)
                    {
                        return (int?)page?["id"] ?? 0;
                    }
                }
            }
            catch (JsonException ex)
            {
                Log.Debug(ex, "Failed to parse rune pages response.");
            }

            return 0;
        }

        private static void lockChampion(int actId, int championId, string actType)
        {
            Log.Info("lockChampion: championId={0} actType={1}", championId, actType);
            var champSelectAction = LCU.clientRequest("PATCH", $"lol-champ-select/v1/session/actions/{actId}", new { completed = true, championId = championId });
            if (champSelectAction.IsSuccessStatusCode)
            {
                if (actType == "pick")
                {
                    lockedChamp = true;
                }
                else if (actType == "ban")
                {
                    lockedBan = true;
                }
            }
        }

        private static void checkLockDelay(int actId, int championId, LCUTypes.LolChampSelectSessionV1 currentChampSelect, string actType)
        {
            long totalTime = currentChampSelect.Timer.TotalTimeInPhase;
            long remaining = currentChampSelect.Timer.AdjustedTimeLeftInPhase;
            long elapsed = totalTime - remaining;

            int startDelay = actType == "pick" ? Settings.pickStartlockDelay : Settings.banStartlockDelay;
            int endDelay = actType == "pick" ? Settings.pickEndlockDelay : Settings.banEndlockDelay;

            if (remaining <= endDelay || elapsed >= startDelay)
            {
                lockChampion(actId, championId, actType);
            }
        }

        private static void handlePickOrderSwap()
        {
            // Return if we already locked in or if the settings is off
            if (!Settings.autoPickOrderTrade || lockedChamp)
            {
                return;
            }

            // Get ongoing swap data
            var swapResp = LCU.clientRequest("GET", "lol-champ-select/v1/ongoing-swap");
            if (swapResp.IsSuccessStatusCode)
            {
                JsonNode swap;
                try
                {
                    swap = JsonNode.Parse(swapResp.Content);
                }
                catch (JsonException ex)
                {
                    Log.Debug(ex, "Failed to parse ongoing swap response.");
                    return;
                }

                // If the swap was called by local player, return
                if ((bool?)swap?["initiatedByLocalPlayer"] == true)
                {
                    return;
                }
                // Get action ID
                int? swapId = (int?)swap?["id"];
                if (swapId == null)
                {
                    return;
                }

                // Swap pick order
                LCU.clientRequest("POST", "lol-champ-select/v1/session/swaps/" + swapId + "/accept");
                LCU.clientRequest("POST", "lol-champ-select/v1/ongoing-swap/" + swapId + "/clear");
            }
        }

        private static int ParseId(string value)
        {
            return int.TryParse(value, out int result) ? result : 0;
        }
    }
}
