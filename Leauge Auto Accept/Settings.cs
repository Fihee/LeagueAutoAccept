﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Leauge_Auto_Accept
{
    internal class Settings
    {
        // Per-role picks, used for ranked queues (Solo/Duo, Flex, Ranked 5s).
        // Slot 5 (Fill) is the fallback for non-ranked modes and unassigned positions.
        public const int RoleTop = 0;
        public const int RoleJungle = 1;
        public const int RoleMid = 2;
        public const int RoleAdc = 3;
        public const int RoleSupport = 4;
        public const int RoleFill = 5;
        public const int RoleCount = 6;

        public const string SmiteId = "11";
        private const string FlashId = "4";

        public static string[][] roleChamp = RoleSlots();
        public static string[][] roleChampRunes = RoleSlots();
        public static string[][] roleBackupChamp = RoleSlots();
        public static string[][] roleBackupChampRunes = RoleSlots();
        public static string[][] roleSkin = RoleSlots();
        public static string[][] roleBackupSkin = RoleSlots();
        /// <summary>Chroma id of the skin above, "0" for the skin's own colours.</summary>
        public static string[] roleChroma = { "0", "0", "0", "0", "0", "0" };
        public static string[] roleBackupChroma = { "0", "0", "0", "0", "0", "0" };
        public static string[][] roleBan = RoleSlots();
        public static string[][] roleBackupBan = RoleSlots();
        public static string[][] roleSpell1 = RoleSlots();
        public static string[][] roleSpell2 = RoleSlots();

        private static string[][] RoleSlots()
        {
            var slots = new string[RoleCount][];
            for (int i = 0; i < RoleCount; i++)
            {
                slots[i] = new[] { "Unselected", "0" };
            }
            return slots;
        }

        /// <summary>
        /// The slot a pick should use: the assigned role when it has a champion set, otherwise the
        /// Fill slot so a player without a role-specific pick still locks something in.
        /// </summary>
        public static int effectiveRole(int role)
        {
            if (role >= 0 && role < RoleFill && roleChamp[role][1] != "0")
            {
                return role;
            }
            return RoleFill;
        }

        /// <summary>
        /// The ban pair (primary + backup) to use for a role. Falls back to the global ban when the
        /// role has no ban configured, so non-ranked modes (Fill) and unconfigured roles still work.
        /// </summary>
        public static void resolveBan(int role, out string[] ban, out string[] backupBan)
        {
            // A role's own ban wins; unconfigured roles (and non-ranked modes) use the Fill slot,
            // which doubles as the default ban for every other mode.
            if (role >= 0 && role < RoleFill && roleBan[role][1] != "0")
            {
                ban = roleBan[role];
                backupBan = roleBackupBan[role];
                return;
            }

            ban = roleBan[RoleFill];
            backupBan = roleBackupBan[RoleFill];
        }

        public static bool bravery = false;
        public static bool banCrowdFavourite = false;
        public static string[] crowdFavouraiteChamp1 = { "Unselected", "0" };
        public static string[] crowdFavouraiteChamp2 = { "Unselected", "0" };
        public static string[] crowdFavouraiteChamp3 = { "Unselected", "0" };
        public static string[] crowdFavouraiteChamp4 = { "Unselected", "0" };
        public static string[] crowdFavouraiteChamp5 = { "Unselected", "0" };
        public static bool chatMessagesEnabled = false;
        public static List<string> chatMessages = new List<string>();
        public static bool saveSettings = false;
        public static bool preloadData = false;
        public static bool instaLock = false;
        public static bool instaBan = false;
        public static bool disableUpdateCheck = false;
        public static bool autoPickOrderTrade = false;
        public static bool instantHover = false;
        public static bool shouldAutoAcceptbeOn = false;
        public static bool autoRestartQueue = false;
        public static bool cancelQueueAfterDodge = false;
        public static bool autoOpenWithLeague = false;
        public static bool autoCloseWithLeague = false;
        public static bool startWithWindows = false;
        /// <summary>No animations, for slower PCs.</summary>
        public static bool compatibilityMode = false;
        /// <summary>0 to 100.</summary>
        public static int soundVolume = 40;
        public static string currentLanguage = "en";
        public static bool languageAutoDetectPending = true;

        public static int pickStartHoverDelay = 10000;
        public static int pickStartlockDelay = 999999999;
        public static int pickEndlockDelay = 1000;
        public static int banStartHoverDelay = 1500;
        public static int banStartlockDelay = 999999999;
        public static int banEndlockDelay = 1000;
        public static int queueMaxTime = 300000;
        public static int chatMessagesDelay = 100;

        public static void settingsModify(int item)
        {
            switch (item)
            {
                case 0:
                    if (saveSettings && preloadData)
                    {
                        preloadData = !preloadData;
                    }
                    if (saveSettings && disableUpdateCheck)
                    {
                        disableUpdateCheck = !disableUpdateCheck;
                    }
                    saveSettings = !saveSettings;
                    break;
                case 1:
                    if (!preloadData && !saveSettings)
                    {
                        saveSettings = !saveSettings;
                    }
                    preloadData = !preloadData;
                    break;
                case 2:
                    instaLock = !instaLock;
                    break;
                case 3:
                    instaBan = !instaBan;
                    break;
                case 4:
                    if (!disableUpdateCheck && !saveSettings)
                    {
                        saveSettings = !saveSettings;
                    }
                    disableUpdateCheck = !disableUpdateCheck;
                    break;
                case 5:
                    autoPickOrderTrade = !autoPickOrderTrade;
                    break;
                case 6:
                    instantHover = !instantHover;
                    break;
                case 7:
                    autoRestartQueue = !autoRestartQueue;
                    break;
                case 8:
                    cancelQueueAfterDodge = !cancelQueueAfterDodge;
                    break;
                case 11:
                    autoOpenWithLeague = !autoOpenWithLeague;
                    break;
                case 12:
                    autoCloseWithLeague = !autoCloseWithLeague;
                    break;
                case 13:
                    startWithWindows = !startWithWindows;
                    ApplyWindowsStartup();
                    break;
                case 14:
                    compatibilityMode = !compatibilityMode;
                    break;
                case 9:
                case 10:
                    // Navigation to the delay / language screens is handled by the UI layer.
                    return;
            }

            if (saveSettings)
            {
                settingsSave();
            }
            else if (item == 0)
            {
                deleteSettings();
            }
        }

        public static void languageModify(int item)
        {
            if (item >= 0 && item < Strings.AvailableLanguages.Count)
            {
                currentLanguage = Strings.AvailableLanguages[item].Code;
                Strings.CurrentLanguage = currentLanguage;
                languageAutoDetectPending = false;
            }

            if (saveSettings)
            {
                settingsSave();
            }
        }

        public static void delayModify(int item, int number)
        {
            switch (item)
            {
                case 0:
                    {
                        int newNum = delayCalculateNewValue(pickStartHoverDelay, number);
                        pickStartHoverDelay = newNum;
                    }
                    break;
                case 1:
                    {
                        int newNum = delayCalculateNewValue(pickStartlockDelay, number);
                        pickStartlockDelay = newNum;
                    }
                    break;
                case 2:
                    {
                        int newNum = delayCalculateNewValue(pickEndlockDelay, number);
                        pickEndlockDelay = newNum;
                    }
                    break;
                case 3:
                    {
                        int newNum = delayCalculateNewValue(banStartHoverDelay, number);
                        banStartHoverDelay = newNum;
                    }
                    break;
                case 4:
                    {
                        int newNum = delayCalculateNewValue(banStartlockDelay, number);
                        banStartlockDelay = newNum;
                    }
                    break;
                case 5:
                    {
                        int newNum = delayCalculateNewValue(banEndlockDelay, number);
                        banEndlockDelay = newNum;
                    }
                    break;
                case 6:
                    {
                        int newNum = delayCalculateNewValue(queueMaxTime, number);
                        queueMaxTime = newNum;
                    }
                    break;
                case 7:
                    {
                        int newNum = delayCalculateNewValue(chatMessagesDelay, number);
                        chatMessagesDelay = newNum;
                    }
                    break;
            }

            if (saveSettings)
            {
                settingsSave();
            }
        }

        public static void setDelay(int item, int value)
        {
            if (value < 0)
            {
                value = 0;
            }
            if (value > 999999999)
            {
                value = 999999999;
            }

            switch (item)
            {
                case 0: pickStartHoverDelay = value; break;
                case 1: pickStartlockDelay = value; break;
                case 2: pickEndlockDelay = value; break;
                case 3: banStartHoverDelay = value; break;
                case 4: banStartlockDelay = value; break;
                case 5: banEndlockDelay = value; break;
                case 6: queueMaxTime = value; break;
                case 7: chatMessagesDelay = value; break;
            }

            if (saveSettings)
            {
                settingsSave();
            }
        }

        public static int getDelay(int item)
        {
            switch (item)
            {
                case 0: return pickStartHoverDelay;
                case 1: return pickStartlockDelay;
                case 2: return pickEndlockDelay;
                case 3: return banStartHoverDelay;
                case 4: return banStartlockDelay;
                case 5: return banEndlockDelay;
                case 6: return queueMaxTime;
                case 7: return chatMessagesDelay;
                default: return 0;
            }
        }

        public static int delayCalculateNewValue(int oldValue, int modifier)
        {
            string newNumString = oldValue.ToString();

            if (modifier >= 0)
            {
                newNumString = newNumString + modifier.ToString();
                if (newNumString.Length > 9)
                {
                    newNumString = "999999999";
                }
            }
            else
            {
                newNumString = newNumString.Substring(0, newNumString.Length - 1);
                if (newNumString.Length == 0)
                {
                    newNumString = "0";
                }
            }

            int newNum = Int32.Parse(newNumString);

            return newNum;
        }

        /// <summary>Stores the champion (or its backup) for one role slot.</summary>
        public static void saveRoleChamp(int role, bool backup, string name, string id)
        {
            var slot = backup ? roleBackupChamp[role] : roleChamp[role];
            if (slot[1] != id)
            {
                // A skin only fits the champion it was chosen for.
                (backup ? roleBackupSkin : roleSkin)[role] = new[] { "Unselected", "0" };
                (backup ? roleBackupChroma : roleChroma)[role] = "0";
            }
            slot[0] = name;
            slot[1] = id;

            if (saveSettings)
            {
                settingsSave();
            }
        }

        /// <summary>Stores the skin for a role's champion (or its backup).</summary>
        public static void saveRoleSkin(int role, bool backup, string name, string id)
        {
            var slot = backup ? roleBackupSkin[role] : roleSkin[role];
            if (slot[1] != id)
            {
                // A chroma only fits the skin it was chosen for.
                (backup ? roleBackupChroma : roleChroma)[role] = "0";
            }
            slot[0] = name;
            slot[1] = id;

            if (saveSettings)
            {
                settingsSave();
            }
        }

        /// <summary>Stores the chroma of a role's skin (or its backup's); "0" for the skin's own colours.</summary>
        public static void saveRoleChroma(int role, bool backup, string id)
        {
            (backup ? roleBackupChroma : roleChroma)[role] = id;

            if (saveSettings)
            {
                settingsSave();
            }
        }

        /// <summary>
        /// The configured skin id that belongs to the given champion and its chroma id, each 0 when
        /// there is none.
        /// </summary>
        public static int resolveSkin(int role, int championId, out int chromaId)
        {
            foreach (var (slot, chroma) in new[] { (roleSkin[role], roleChroma[role]), (roleBackupSkin[role], roleBackupChroma[role]) })
            {
                // Skin ids are the champion id followed by three digits.
                if (int.TryParse(slot[1], out int skinId) && skinId > 0 && skinId / 1000 == championId)
                {
                    int.TryParse(chroma, out chromaId);
                    return skinId;
                }
            }
            chromaId = 0;
            return 0;
        }

        /// <summary>Stores the rune page for a role's champion (or its backup).</summary>
        public static void saveRoleRune(int role, bool backup, string name, string id)
        {
            var slot = backup ? roleBackupChampRunes[role] : roleChampRunes[role];
            slot[0] = name;
            slot[1] = id;

            if (saveSettings)
            {
                settingsSave();
            }
        }

        /// <summary>Stores the ban (or its backup) for one role slot.</summary>
        public static void saveRoleBan(int role, bool backup, string name, string id)
        {
            var slot = backup ? roleBackupBan[role] : roleBan[role];
            slot[0] = name;
            slot[1] = id;

            if (saveSettings)
            {
                settingsSave();
            }
        }

        public static void saveSelectedChamp(string name, string id, int picker)
        {
            switch (picker)
            {
                case 5:
                    crowdFavouraiteChamp1[0] = name;
                    crowdFavouraiteChamp1[1] = id;
                    break;
                case 6:
                    crowdFavouraiteChamp2[0] = name;
                    crowdFavouraiteChamp2[1] = id;
                    break;
                case 7:
                    crowdFavouraiteChamp3[0] = name;
                    crowdFavouraiteChamp3[1] = id;
                    break;
                case 8:
                    crowdFavouraiteChamp4[0] = name;
                    crowdFavouraiteChamp4[1] = id;
                    break;
                case 9:
                    crowdFavouraiteChamp5[0] = name;
                    crowdFavouraiteChamp5[1] = id;
                    break;
            }

            if (saveSettings)
            {
                settingsSave();
            }
        }

        /// <summary>Stores one of a role's summoner spells (slot 0 = first, 1 = second).</summary>
        public static void saveRoleSpell(int role, int slot, string name, string id)
        {
            var store = slot == 0 ? roleSpell1 : roleSpell2;
            store[role][0] = name;
            store[role][1] = id;

            if (saveSettings)
            {
                settingsSave();
            }
        }

        /// <summary>Trades the two spells of a role between the D and F keys.</summary>
        public static void swapRoleSpells(int role)
        {
            (roleSpell1[role], roleSpell2[role]) = (roleSpell2[role], roleSpell1[role]);

            if (saveSettings)
            {
                settingsSave();
            }
        }

        /// <summary>Junglers always take Smite: gives it a key when neither spell of the role is Smite.</summary>
        public static void ensureJungleSmite()
        {
            string[] first = roleSpell1[RoleJungle], second = roleSpell2[RoleJungle];
            if (first[1] == SmiteId || second[1] == SmiteId)
            {
                return;
            }

            // Prefer an empty key, and never take Flash away.
            bool useFirst = first[1] == "0" || (second[1] != "0" && first[1] != FlashId);
            var slot = useFirst ? first : second;
            slot[0] = "Smite";
            slot[1] = SmiteId;
        }

        /// <summary>
        /// The summoner spells (first, second) to use for a role, falling back to the Fill slot when
        /// the role has no spells configured - mirrors the champion/ban fallback behaviour.
        /// </summary>
        public static void resolveSpells(int role, out string[] spell1, out string[] spell2)
        {
            if (role < 0 || role >= RoleFill ||
                (roleSpell1[role][1] == "0" && roleSpell2[role][1] == "0"))
            {
                role = RoleFill;
            }

            spell1 = roleSpell1[role];
            spell2 = roleSpell2[role];
        }

        public static void updateChatMessage(int index, string text)
        {
            if (chatMessages.Count > index)
            {
                chatMessages[index] = text;
            }
            else
            {
                chatMessages.Add(text);
            }
            updateChatMessagesToggle();
            if (saveSettings)
            {
                settingsSave();
            }
        }

        public static void deleteChatMessage(int index)
        {
            if (chatMessages.Count > index)
            {
                chatMessages.RemoveAt(index);
            }
            updateChatMessagesToggle();

            if (saveSettings)
            {
                settingsSave();
            }
        }

        private static void updateChatMessagesToggle()
        {
            if (chatMessages.Count > 0)
            {
                chatMessagesEnabled = true;
            }
            else
            {
                chatMessagesEnabled = false;
            }
        }

        private static string encodeMessagesIntoBase64()
        {
            byte[] byteArray = Encoding.UTF8.GetBytes(string.Join('|', chatMessages));
            string base64String = Convert.ToBase64String(byteArray);

            return base64String;
        }

        private static void decodeMessagesFromBase64(string messages)
        {
            if (messages == "") { return; }
            byte[] byteArray = Convert.FromBase64String(messages);
            string joinedString = Encoding.UTF8.GetString(byteArray);
            chatMessages = new List<string>(joinedString.Split('|'));
        }

        private static string encodeRoles()
        {
            var sb = new StringBuilder();

            for (int i = 0; i < RoleCount; i++)
            {
                appendSetting(sb, "role" + i + "ChampName", roleChamp[i][0]);
                appendSetting(sb, "role" + i + "ChampId", roleChamp[i][1]);
                appendSetting(sb, "role" + i + "RuneName", roleChampRunes[i][0]);
                appendSetting(sb, "role" + i + "RuneId", roleChampRunes[i][1]);
                appendSetting(sb, "role" + i + "BackupName", roleBackupChamp[i][0]);
                appendSetting(sb, "role" + i + "BackupId", roleBackupChamp[i][1]);
                appendSetting(sb, "role" + i + "BackupRuneName", roleBackupChampRunes[i][0]);
                appendSetting(sb, "role" + i + "BackupRuneId", roleBackupChampRunes[i][1]);
                appendSetting(sb, "role" + i + "SkinName", roleSkin[i][0]);
                appendSetting(sb, "role" + i + "SkinId", roleSkin[i][1]);
                appendSetting(sb, "role" + i + "BackupSkinName", roleBackupSkin[i][0]);
                appendSetting(sb, "role" + i + "BackupSkinId", roleBackupSkin[i][1]);
                appendSetting(sb, "role" + i + "ChromaId", roleChroma[i]);
                appendSetting(sb, "role" + i + "BackupChromaId", roleBackupChroma[i]);
                appendSetting(sb, "role" + i + "BanName", roleBan[i][0]);
                appendSetting(sb, "role" + i + "BanId", roleBan[i][1]);
                appendSetting(sb, "role" + i + "BackupBanName", roleBackupBan[i][0]);
                appendSetting(sb, "role" + i + "BackupBanId", roleBackupBan[i][1]);
                appendSetting(sb, "role" + i + "Spell1Name", roleSpell1[i][0]);
                appendSetting(sb, "role" + i + "Spell1Id", roleSpell1[i][1]);
                appendSetting(sb, "role" + i + "Spell2Name", roleSpell2[i][0]);
                appendSetting(sb, "role" + i + "Spell2Id", roleSpell2[i][1]);
            }

            return sb.ToString();
        }

        private static void appendSetting(StringBuilder sb, string key, string value)
        {
            if (sb.Length > 0)
            {
                sb.Append(',');
            }
            // The two separators cannot appear in a value ("PROJECT: Yi", a typed rune page name).
            sb.Append(key).Append(':').Append(value.Replace(":", "").Replace(",", ""));
        }

        public static void settingsSave()
        {
            string config =
                encodeRoles() +
                ",arenaBravery:" + bravery +
                ",banCrowdFavourite:" + banCrowdFavourite +
                ",arenaCrowdFavourite1Name:" + crowdFavouraiteChamp1[0] +
                ",arenaCrowdFavourite1ChampId:" + crowdFavouraiteChamp1[1] +
                ",arenaCrowdFavourite2Name:" + crowdFavouraiteChamp2[0] +
                ",arenaCrowdFavourite2ChampId:" + crowdFavouraiteChamp2[1] +
                ",arenaCrowdFavourite3Name:" + crowdFavouraiteChamp3[0] +
                ",arenaCrowdFavourite3ChampId:" + crowdFavouraiteChamp3[1] +
                ",arenaCrowdFavourite4Name:" + crowdFavouraiteChamp4[0] +
                ",arenaCrowdFavourite4ChampId:" + crowdFavouraiteChamp4[1] +
                ",arenaCrowdFavourite5Name:" + crowdFavouraiteChamp5[0] +
                ",arenaCrowdFavourite5ChampId:" + crowdFavouraiteChamp5[1] +
                ",autoAcceptOn:" + shouldAutoAcceptbeOn +
                ",preloadData:" + preloadData +
                ",instaLock:" + instaLock +
                ",instaBan:" + instaBan +
                ",pickStartHoverDelay:" + pickStartHoverDelay +
                ",pickStartlockDelay:" + pickStartlockDelay +
                ",pickEndlockDelay:" + pickEndlockDelay +
                ",banStartHoverDelay:" + banStartHoverDelay +
                ",banStartlockDelay:" + banStartlockDelay +
                ",banEndlockDelay:" + banEndlockDelay +
                ",queueMaxTime:" + queueMaxTime +
                ",chatMessagesDelay:" + chatMessagesDelay +
                ",autoPickOrderTrade:" + autoPickOrderTrade +
                ",instantHover:" + instantHover +
                ",autoRestartQueue:" + autoRestartQueue +
                ",cancelQueueAfterDodge:" + cancelQueueAfterDodge +
                ",autoOpenWithLeague:" + autoOpenWithLeague +
                ",autoCloseWithLeague:" + autoCloseWithLeague +
                ",startWithWindows:" + startWithWindows +
                ",compatibilityMode:" + compatibilityMode +
                ",soundVolume:" + soundVolume +
                ",disableUpdateCheck:" + disableUpdateCheck +
                ",chatMessages:" + encodeMessagesIntoBase64() +
                ",language:" + currentLanguage;

            string dirParameter = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + @"\Leauge Auto Accept Config.txt";
            using (StreamWriter m_WriterParameter = new StreamWriter(dirParameter, false))
            {
                m_WriterParameter.Write(config);
            }
        }

        public static void toggleBraverySetting()
        {
            bravery = !bravery;
            if (saveSettings)
            {
                settingsSave();
            }
        }

        public static void toggleBanCrowdFavouriteSetting()
        {
            banCrowdFavourite = !banCrowdFavourite;
            if (saveSettings)
            {
                settingsSave();
            }
        }

        public static void toggleAutoAcceptSetting()
        {
            if (MainLogic.isAutoAcceptOn)
            {
                MainLogic.isAutoAcceptOn = false;
                shouldAutoAcceptbeOn = false;
            }
            else
            {
                MainLogic.isAutoAcceptOn = true;
                shouldAutoAcceptbeOn = true;
            }
            if (saveSettings)
            {
                settingsSave();
            }
        }

        public static void deleteSettings()
        {
            string dirParameter = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + @"\Leauge Auto Accept Config.txt";
            File.Delete(dirParameter);
        }

        private const string WindowsRunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string WindowsRunValueName = "LeagueAutoAccept";

        /// <summary>
        /// Adds or removes the current-user Run entry so the app starts (minimized) with Windows.
        /// Best effort: failures (e.g. group policy) are ignored.
        /// </summary>
        public static void ApplyWindowsStartup()
        {
            try
            {
                using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(WindowsRunKeyPath);
                if (key == null)
                {
                    return;
                }

                if (startWithWindows)
                {
                    string exe = Environment.ProcessPath;
                    if (!string.IsNullOrWhiteSpace(exe))
                    {
                        key.SetValue(WindowsRunValueName, "\"" + exe + "\" --minimized");
                    }
                }
                else
                {
                    key.DeleteValue(WindowsRunValueName, false);
                }
            }
            catch
            {
                // Registry access may be blocked; the setting still persists in the config file.
            }
        }

        private static readonly string[] roleKeySuffixes =
        {
            "BackupRuneName", "BackupRuneId",
            "BackupBanName", "BackupBanId",
            "BackupSkinName", "BackupSkinId",
            "BackupChromaId", "ChromaId",
            "Spell1Name", "Spell1Id",
            "Spell2Name", "Spell2Id",
            "BanName", "BanId",
            "BackupName", "BackupId",
            "RuneName", "RuneId",
            "SkinName", "SkinId",
            "ChampName", "ChampId"
        };

        /// <summary>
        /// Loads a "role{index}{Slot}" key such as "role0ChampName" or "role2BackupRuneId".
        /// Returns false when the key is not one of the per-role settings.
        /// </summary>
        private static bool tryLoadRoleSetting(string key, string value)
        {
            if (!key.StartsWith("role", StringComparison.Ordinal))
            {
                return false;
            }

            foreach (var suffix in roleKeySuffixes)
            {
                if (!key.EndsWith(suffix, StringComparison.Ordinal))
                {
                    continue;
                }

                if (!int.TryParse(key.Substring(4, key.Length - 4 - suffix.Length), out int role) ||
                    role < 0 || role >= RoleCount)
                {
                    return false;
                }

                switch (suffix)
                {
                    case "ChampName": roleChamp[role][0] = value; break;
                    case "ChampId": roleChamp[role][1] = value; break;
                    case "RuneName": roleChampRunes[role][0] = value; break;
                    case "RuneId": roleChampRunes[role][1] = value; break;
                    case "BackupName": roleBackupChamp[role][0] = value; break;
                    case "BackupId": roleBackupChamp[role][1] = value; break;
                    case "BackupRuneName": roleBackupChampRunes[role][0] = value; break;
                    case "BackupRuneId": roleBackupChampRunes[role][1] = value; break;
                    case "SkinName": roleSkin[role][0] = value; break;
                    case "SkinId": roleSkin[role][1] = value; break;
                    case "BackupSkinName": roleBackupSkin[role][0] = value; break;
                    case "BackupSkinId": roleBackupSkin[role][1] = value; break;
                    case "ChromaId": roleChroma[role] = value; break;
                    case "BackupChromaId": roleBackupChroma[role] = value; break;
                    case "BanName": roleBan[role][0] = value; break;
                    case "BanId": roleBan[role][1] = value; break;
                    case "BackupBanName": roleBackupBan[role][0] = value; break;
                    case "BackupBanId": roleBackupBan[role][1] = value; break;
                    case "Spell1Name": roleSpell1[role][0] = value; break;
                    case "Spell1Id": roleSpell1[role][1] = value; break;
                    case "Spell2Name": roleSpell2[role][0] = value; break;
                    case "Spell2Id": roleSpell2[role][1] = value; break;
                }

                return true;
            }

            return false;
        }

        public static void loadSettings()
        {
            string dirParameter = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + @"\Leauge Auto Accept Config.txt";
            if (File.Exists(dirParameter))
            {
                bool languageLoaded = false;
                string text = File.ReadAllText(dirParameter);
                string[] commas = text.Split(',');
                foreach (var comma in commas)
                {
                    string[] columns = comma.Split(':');
                    if (columns.Length < 2)
                    {
                        continue;
                    }

                    if (tryLoadRoleSetting(columns[0], columns[1]))
                    {
                        saveSettings = true;
                        continue;
                    }

                    switch (columns[0])
                    {
                        case "arenaBravery":
                            bravery = Boolean.Parse(columns[1]);
                            break;
                        case "banCrowdFavourite":
                            banCrowdFavourite = Boolean.Parse(columns[1]);
                            break;
                        case "arenaCrowdFavourite1Name":
                            crowdFavouraiteChamp1[0] = columns[1];
                            break;
                        case "arenaCrowdFavourite1ChampId":
                            crowdFavouraiteChamp1[1] = columns[1];
                            break;
                        case "arenaCrowdFavourite2Name":
                            crowdFavouraiteChamp2[0] = columns[1];
                            break;
                        case "arenaCrowdFavourite2ChampId":
                            crowdFavouraiteChamp2[1] = columns[1];
                            break;
                        case "arenaCrowdFavourite3Name":
                            crowdFavouraiteChamp3[0] = columns[1];
                            break;
                        case "arenaCrowdFavourite3ChampId":
                            crowdFavouraiteChamp3[1] = columns[1];
                            break;
                        case "arenaCrowdFavourite4Name":
                            crowdFavouraiteChamp4[0] = columns[1];
                            break;
                        case "arenaCrowdFavourite4ChampId":
                            crowdFavouraiteChamp4[1] = columns[1];
                            break;
                        case "arenaCrowdFavourite5Name":
                            crowdFavouraiteChamp5[0] = columns[1];
                            break;
                        case "arenaCrowdFavourite5ChampId":
                            crowdFavouraiteChamp5[1] = columns[1];
                            break;
                        case "pickStartHoverDelay":
                            pickStartHoverDelay = Int32.Parse(columns[1]);
                            break;
                        case "pickStartlockDelay":
                            pickStartlockDelay = Int32.Parse(columns[1]);
                            break;
                        case "pickEndlockDelay":
                            pickEndlockDelay = Int32.Parse(columns[1]);
                            break;
                        case "banStartHoverDelay":
                            banStartHoverDelay = Int32.Parse(columns[1]);
                            break;
                        case "banStartlockDelay":
                            banStartlockDelay = Int32.Parse(columns[1]);
                            break;
                        case "banEndlockDelay":
                            banEndlockDelay = Int32.Parse(columns[1]);
                            break;
                        case "queueMaxTime":
                            queueMaxTime = Int32.Parse(columns[1]);
                            break;
                        case "chatMessagesDelay":
                            chatMessagesDelay = Int32.Parse(columns[1]);
                            break;
                        case "autoAcceptOn":
                            shouldAutoAcceptbeOn = Boolean.Parse(columns[1]);
                            break;
                        case "preloadData":
                            preloadData = Boolean.Parse(columns[1]);
                            break;
                        case "instaLock":
                            instaLock = Boolean.Parse(columns[1]);
                            break;
                        case "instaBan":
                            instaBan = Boolean.Parse(columns[1]);
                            break;
                        case "disableUpdateCheck":
                            disableUpdateCheck = Boolean.Parse(columns[1]);
                            break;
                        case "autoPickOrderTrade":
                            autoPickOrderTrade = Boolean.Parse(columns[1]);
                            break;
                        case "instantHover":
                            instantHover = Boolean.Parse(columns[1]);
                            break;
                        case "autoRestartQueue":
                            autoRestartQueue = Boolean.Parse(columns[1]);
                            break;
                        case "cancelQueueAfterDodge":
                            cancelQueueAfterDodge = Boolean.Parse(columns[1]);
                            break;
                        case "autoOpenWithLeague":
                            autoOpenWithLeague = Boolean.Parse(columns[1]);
                            break;
                        case "autoCloseWithLeague":
                            autoCloseWithLeague = Boolean.Parse(columns[1]);
                            break;
                        case "startWithWindows":
                            startWithWindows = Boolean.Parse(columns[1]);
                            break;
                        case "compatibilityMode":
                            compatibilityMode = Boolean.Parse(columns[1]);
                            break;
                        case "soundVolume":
                            soundVolume = Math.Clamp(Int32.Parse(columns[1]), 0, 100);
                            break;
                        case "chatMessages":
                            decodeMessagesFromBase64(columns[1]);
                            updateChatMessagesToggle();
                            break;
                        case "language":
                            currentLanguage = columns[1];
                            Strings.CurrentLanguage = currentLanguage;
                            languageLoaded = true;
                            break;
                    }
                    saveSettings = true;
                }

                languageAutoDetectPending = !languageLoaded;
            }
        }
    }
}
