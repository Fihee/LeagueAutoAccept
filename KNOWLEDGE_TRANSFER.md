# Knowledge Transfer — League Auto Accept

Handoff document for an AI (or developer) continuing work on this project. Read this first, then
skim the files it points to. Everything here reflects the current state of the working tree.

---

## 1. What this is

A Windows desktop companion for **League of Legends** that:

- Auto-accepts the ready check and can auto-hover / insta-lock a **champion, runes, summoner
  spells and ban** during champ select.
- Supports **per-role** picks (champion + runes + ban, each with a backup) for ranked queues.
- Has an Arena (crowd favourites), chat-messages, and settings/delay screen.
- Talks **only to the local LCU** (the League client's local HTTPS API) — **no Riot Games API key
  and no official Web API is used**. Role detection comes from the LCU champ-select session.
- Falls back to **CommunityDragon** for champion/spell/rune data and icons so the UI stays usable
  while the client is closed.

---

## 2. Tech stack & environment

| Item | Value |
| --- | --- |
| Language / framework | C# / **.NET 9** (`net9.0-windows`) |
| UI | **WPF** (`UseWPF=true`) + `UseWindowsForms=true` (for the tray icon) |
| Output | `WinExe`, single self-contained `.exe` for **win-x64** |
| Root namespace | `Leauge_Auto_Accept` (note the misspelling — intentional, matches the assembly) |
| Assembly name | `Leauge Auto Accept` |
| Version | `3.7` (set in the `.csproj`; `Updater.appVersion` = `Major.Minor`) |
| ImplicitUsings | **disabled** — add explicit `using System.Linq;` etc. where needed |
| Key packages | `RestSharp 112.1.0` (LCU HTTP), `NLog 6.0.4`, `NVorbis 0.10.5` (Ogg decoding), `System.Management 4.7.0` (process cmdline) |

Project file: `Leauge Auto Accept/Leauge Auto Accept.csproj`.
GC is tuned for a small idle footprint (`ServerGarbageCollection=false`,
`ConcurrentGarbageCollection=true`, `System.GC.ConserveMemory=5`).

---

## 3. Repository layout

```
LeagueAutoAccept-main/
├─ Leauge Auto Accept/                 ← the only project
│  ├─ App.xaml(.cs)                    ← startup, background threads, working-set trim
│  ├─ MainWindow.xaml(.cs)             ← borderless chrome, nav, tray, exit confirm
│  ├─ MainLogic.cs                     ← the "brain": queue loop, champ-select state machine
│  ├─ LCU.cs                           ← LCU process/auth + RestSharp client
│  ├─ Data.cs                          ← champion/spell/rune data + icon loading (LCU → CDragon)
│  ├─ Cdn.cs                           ← CommunityDragon fallback (assets + text)
│  ├─ Sounds.cs                       ← client click/lock-in/voice sounds (CDragon Ogg → cached WAV)
│  ├─ Settings.cs                      ← the persisted data model (see §5)
│  ├─ Strings.cs  (file: String.cs)    ← localization (Strings.Get)
│  ├─ Ui.cs                            ← shared WPF UI kit / theme helpers
│  ├─ ChampionLanes.cs                 ← hand-maintained champion→lane map (picker filter)
│  ├─ RuneSpec.cs                      ← rune-page encode/decode
│  ├─ Icons.cs                         ← icon cache
│  ├─ Updater.cs                       ← GitHub latest-release check
│  ├─ PickerWindow.xaml(.cs)           ← shared champion/spell picker
│  ├─ PickerItem.cs                    ← picker row view-model
│  ├─ RuneMakerWindow.xaml(.cs)        ← rune page editor
│  ├─ RoleEditorWindow.cs              ← per-role editor (champ+rune+ban, +backups)
│  ├─ ExitConfirmWindow.cs             ← League-styled exit confirmation dialog
│  ├─ Views/                           ← HomeView, ArenaView, ChatView, SettingsView, InfoView
│  ├─ LCUTypes/                        ← typed LCU request/response records
│  ├─ Theme/Theme.xaml                 ← brushes, fonts, control styles
│  ├─ Languages/*.json                 ← en.json, tl.json (Taglish)
│  └─ icon.ico, NLog.config
├─ publish/                            ← self-contained win-x64 output (ship this, zipped)
└─ League Auto Accept.zip              ← a pre-built distribution (for reference)
```

Config file at runtime: `%AppData%\Leauge Auto Accept Config.txt`
(note the misspelling in the filename — it is intentional/legacy; do not "fix" it or existing
users lose their settings).

---

## 4. Build & publish

```powershell
# Build (Release)
dotnet build "Leauge Auto Accept\Leauge Auto Accept.csproj" -c Release

# Publish the shippable, self-contained single-file win-x64 build
dotnet publish "Leauge Auto Accept\Leauge Auto Accept.csproj" `
  -c Release -r win-x64 --self-contained true `
  /p:PublishSingleFile=true -o publish
```

- The result in `publish/` is `Leauge Auto Accept.exe` + `Languages/`, `NLog*.config`, and a few
  native WPF DLLs. **Zip the whole `publish` folder** to distribute (keep `Languages/`).
- The app runs with `--minimized` for silent startup (used by the Windows Run entry).
- **Build gotcha (bit us once):** plain `dotnet build` uses MSBuild's incremental/up-to-date
  check. If a source file was *deleted*, that check can report success while reusing a stale
  assembly. The RID-specific `dotnet publish` recompiles from scratch and reveals the real error.
  If something "builds" but behaves wrong, run the publish command to force a clean compile.

---

## 5. Settings / persisted data model (`Settings.cs`)

Everything is a flat `key:value` list joined by `,` (written by `settingsSave()`, read by
`loadSettings()`). Values must not contain `,` or `:` — that is why rune pages are encoded with
`-` and chat messages with `|`+base64.

### Per-role picks (the core of the recent work)

6 slots: `RoleTop=0, RoleJungle=1, RoleMid=2, RoleAdc=3, RoleSupport=4, RoleFill=5`.

| Array | Meaning |
| --- | --- |
| `roleChamp[i]` | `{ name, id }` champion to lock for role `i` |
| `roleChampRunes[i]` | `{ name, encodedSpec }` rune page for that champion |
| `roleBackupChamp[i]` / `roleBackupChampRunes[i]` | backup champion + its rune page |
| `roleSkin[i]` / `roleBackupSkin[i]` | skin for the champion / backup; cleared when that champion changes, applied after lock-in by `MainLogic.handleSkin`, skipped when not owned |
| `roleChroma[i]` / `roleBackupChroma[i]` | chroma id of that skin ("0" = none); cleared with the skin. `handleSkin` tries it 3 times, then sends the plain skin |
| `roleBan[i]` | `{ name, id }` ban for role `i` |
| `roleBackupBan[i]` | `{ name, id }` ban used when a teammate is on your primary ban |

Default slot value is `{ "Unselected", "0" }`; **`"0"` means "not set"**.

Persistence keys (see `encodeRoles()`): `role{n}ChampName/ChampId`, `role{n}RuneName/RuneId`,
`role{n}BackupName/BackupId`, `role{n}BackupRuneName/BackupRuneId`,
`role{n}BanName/BanId`, `role{n}BackupBanName/BackupBanId`.

Loading uses `tryLoadRoleSetting()` with an **ordered** suffix list (`roleKeySuffixes`). The order
matters: longer/more-specific suffixes (`BackupRuneName`, `BackupBanName`, …) must be checked
before shorter ones (`BanName`, `RuneName`) so `role2BackupBanId` parses role `= 2` correctly. If
you add a suffix, insert it in the right place.

### Resolution helpers

- `effectiveRole(role)` — the slot a **pick** should use: the assigned role if it has a champion,
  else `RoleFill`. Non-ranked modes and unassigned positions always resolve to `RoleFill`.
- `resolveBan(role, out ban, out backupBan)` — the ban for a role if configured, else the global
  `currentBan` / `currentBackupBan` (the Home "Ban" card).

### Other persisted state

Global `currentBan`/`currentBackupBan`, `currentSpell1/2`, Arena crowd favourites (`crowdFavouraiteChamp1..5`,
`banCrowdFavourite`), all the toggles (`instaLock`, `instaBan`, `autoRestartQueue`,
`autoOpenWithLeague`, `autoCloseWithLeague`, `startWithWindows`, …), the 8 delay values
(`*Delay`, milliseconds), chat messages (base64), and `language`.
`ApplyWindowsStartup()` maintains `HKCU\...\CurrentVersion\Run\LeagueAutoAccept`.

---

## 6. Runtime flow

**Startup (`App.OnStartup`)** → `Strings.LoadLanguages()` → `Settings.loadSettings()` →
`Updater.initialize()` → show `MainWindow` (optionally minimized) → start 3 background threads:

1. `LCU.CheckIfLeagueClientIsOpenTask` — polls for `LeagueClientUx`, reads auth, fires
   `LeagueConnected` / `LeagueDisconnected` / `DataPreloaded`.
2. `MainLogic.acceptQueue` — the main loop (see below).
3. A data-preload thread (`Data.loadChampionsList/loadSpellsList/loadRuneStyles/preloadRuneIcons`),
   then `TrimWorkingSet()` to return idle pages to the OS.

**`MainLogic.acceptQueue`** polls `GET lol-gameflow/v1/session` and switches on `Phase`:
`Lobby → Matchmaking → ReadyCheck → ChampSelect → InProgress → …`.

**Champ select** (`handleChampSelect`):
- Detects Arena (`isArena`) and sets up crowd favourites.
- `currentRole = resolveRoleIndex(session, localPlayerCellId)` — maps `assignedPosition`
  (`top/jungle/middle/bottom/utility`) to a role slot, **only for ranked queue ids
  `{420 Solo/Duo, 440 Flex, 4 Ranked 5s}`**; anything else → `RoleFill`.
- `int pickRole = Settings.effectiveRole(currentRole)` then `handleChampSelectActions(..., pickRole)`.
- Bans use `Settings.resolveBan(currentRole, out ban, out backupBan)`.
- Pick/ban actions honour the delay settings (`pickStartHoverDelay`, `*lockDelay`, …) and the
  insta-lock/insta-ban toggles.

---

## 7. UI kit & theme

- `Theme/Theme.xaml` holds brush keys (`BgDeep`, `Gold1/Gold3`, `GoldBorder`, `BgSurface`,
  `Line`, `Success`, `Danger`, …), fonts (`FontBody`, `FontTitle`, …) and styles
  (`HeaderText`, `BodyText`, `MutedText`, `PrimaryButton`, `GoldButton`, `ChromeCloseButton`,
  `SegmentButton`, `RoleCard`, …). Gold marks actions and selection, teal means "on", `Line` is for neutral borders.
- `Ui.cs` is the code-behind UI kit used by every screen: `Brush/Font/StyleOf`, `PageHeader`,
  `Card(title, rows...)`, `Row(label, control)`, `Muted`, `Value`, `ToggleRow`,
  `Switch`, `PickerBtn`, `TimeInput`, `PickChampion`, `PickSpell`.
- Screens are `UserControl`s created in `MainWindow.CreateView`; those implementing
  `IRefreshableView` get `RefreshUi()` on connect/disconnect/navigation.
- Windows are borderless (`WindowStyle=None`) with a custom `BgSurface` title bar that calls
  `DragMove()`. Follow this pattern for any new window (see `RoleEditorWindow`, `ExitConfirmWindow`).

### Per-role editor — `RoleEditorWindow.cs`
Modal, `Show(role, label)`. Rows: **Champion**, **Rune page**, ── , **Backup champion**,
**Backup rune page**, ── , **Ban**, **Backup ban**. Each picker saves immediately via
`Settings.saveRoleChamp / saveRoleRune / saveRoleBan` and then rebuilds that part (`BuildChampion()` / `BuildShared()`). Splash art and skin tiles use `Icons.Load`, outside the icon cache, so they are freed with the window.

### Exit confirmation — `ExitConfirmWindow.cs`
Replaces the old `MessageBox`. `ExitConfirmWindow.Confirm()` returns `true` to exit. Invoked from
`MainWindow.OnClosing` (bypassed when `forceExit` is set, e.g. via the tray "Exit" item).

### Home layout — `Views/HomeView.cs`
Top: the auto-accept toggle with its state in words. Below: one card per role
(Top/Jungle/Mid/ADC/Support/Fill) showing the champion's loading-screen art (`Cdn.LoadingArtUrl`,
square icon as fallback) with rune tree, backup champion and ban. Each opens `RoleEditorWindow`
then `RefreshUi()`. Navigation and connection state live in the top bar of `MainWindow.xaml`.

---

## 8. Data & assets

- `Data.loadChampionsList()` / `loadSpellsList()` prefer the LCU
  (`GET lol-game-data/assets/...` / champion-summary) and fall back to CommunityDragon
  (`Cdn.GetText`, `Cdn.AssetUrl`, `Cdn.GetBytes`). Icons are fetched in parallel and cached
  (`Icons.cs` caches **only successful** loads so transient failures retry).
- `Data.championById(id)`, `Data.spellById(id)`, `Data.runeStyleById(id)`, `Data.runePerkById(id)`
  are the lookups used across the UI.
- **Rune pages** are `RuneSpec`: `primaryStyle-subStyle-perk1..perk9` (11 parts,
  `PerkCount = 9`; order = keystone, 3 primary, 2 secondary, 3 stat shards). `Encode()` /
  `TryParse()` / `PrimaryStyleIcon()`. The LCU 404s perk art, so rune images come from CDragon.
- **`ChampionLanes.cs`** — a hand-written `id → ["top"|"jungle"|"mid"|"adc"|"support"]` map used
  only by the picker's lane filter (the client/CDragon expose class tags like "Fighter", not
  lanes). Unmapped ids return an empty array (they just show under "All"). See §10.

---

- **Local assets:** `Cdn` keeps every downloaded image/sound in `Assets/` next to the exe and reads it
  from there first; the JSON lists go online first and use the local copy when offline. `publish/Assets`
  ships pre-filled. Deleting the folder makes the app download fresh copies.

---

## 9. Localization

`Strings.LoadLanguages()` reads `Languages/*.json` (next to the exe), sorted so `en` is first.
Each file is a flat `key → value` map with an optional `"__name"`. Use `Strings.Get("key")`
(returns the `en` value or the key itself as fallback). The app can auto-match the client locale
via `GET /riotclient/region-locale` (`Strings.MatchLocale`).

**When you add UI text:** add the key to **every** language file. Recent keys added:
`roles_title`, `desc_roles_ranked`, `role_fill`, `role_champion`, `role_backup_champion`,
`role_ban`, `role_backup_ban`, `desc_role_editor`, `done_button`.

---

## 10. Conventions & hard constraints (do not regress)

- **Parallel icon loading** so the picker never stalls the UI (`PickerWindow.xaml.cs`).
- **Low idle memory footprint** (~56 MB target): GC tuning + `TrimWorkingSet()` after preload.
- Champion tiles in `PickerWindow.xaml` are **square with `Stretch="Uniform"`** so portraits are
  not cropped.
- Summoner spells whose name contains **"Placeholder"** are filtered out in `Data.parseSpells`.
- Jungle always keeps Smite: `Settings.ensureJungleSmite` runs after loading, and the role window only lets it trade keys. The five ranked roles offer CLASSIC spells only; Fill also offers Mark and Clarity.
- Champion lane data **must** be maintained manually in `ChampionLanes.cs`.
- Picker filters are **cumulative** (name search + lane) via `ApplyFilter()`.
- The app **minimizes to the tray** instead of exiting when the League client disconnects, so it
  can auto-restore.
- Borderless windows, `BgSurface` drag bar, no white title-bar artifacts.
- Distribution = zip the whole `publish/` folder including `Languages/`.

---

## 11. Recent uncommitted work (this session's changes)

1. **Per-role lock-in** — `Settings.cs` role model (champ + runes + ban, each with a backup),
   `RoleEditorWindow.cs` editor, `HomeView.cs` role-button grid (replaced the old
   Primary/Secondary cards), and `MainLogic.cs` `resolveRoleIndex` / role-threaded pick & ban.
   Ranked queues `{420, 440, 4}` use the assigned position; everything else uses Fill.
2. **Per-role ban** — added `roleBan` / `roleBackupBan`, kept the Home **Ban** card as the
   fallback; `resolveBan()` picks the role ban when set, else the global ban.
3. **League-styled exit dialog** — `ExitConfirmWindow.cs` replaces the Windows `MessageBox`.
4. **Restored `ChampionLanes.cs`** — the file was missing and broke the build; it was recreated
   from scratch. **Verify the id→lane entries** against a current champion list (see §12).
5. **Repaired the `.csproj`** — it had a duplicated UTF-8 BOM, which made MSBuild fail with
   `MSB4025 "Data at the root level is invalid"`. Rewrote the file (version `3.7` preserved).
6. Regenerated the `publish/` output (self-contained win-x64, single file).

---

## 12. Known issues / follow-ups

- **`ChampionLanes.cs` is reconstructed, not authoritative.** Lane assignments and the newest
  champions (Ambessa `799`, Mel `800`, Aurora `893`, and any champion released after) should be
  sanity-checked. Missing ids are harmless (they only hide from the lane filter).
- **BOM pollution:** `Settings.cs` currently begins with **7 UTF-8 BOMs** (`EF BB BF` ×7). C#
  tolerates it (U+FEFF is whitespace), so it compiles, but it is the same class of problem that
  broke the `.csproj`. Cleaning these files is a safe cosmetic fix worth doing.
- The `.csproj.user` references a `FolderProfile.pubxml` that does not exist in this tree; the
  publish is done via the CLI command in §4.
- No runtime smoke test has been done against a live ranked champ select — `assignedPosition`
  mapping (and per-role ban in-game) is logically verified only.

---

## 13. Quick task recipes

- **Add a new setting:** add a field in `Settings.cs`, a line in `settingsSave()`, a `case` in the
  `loadSettings()` switch, and a `settingsModify`/`ToggleRow` entry in `Views/SettingsView.cs`.
- **Add a new screen:** create `Views/XxxView.cs` (`UserControl`, optionally `IRefreshableView`),
  add it to `MainWindow.CreateView` and to the nav buttons in `MainWindow.xaml`.
- **Add a new window:** copy the borderless chrome pattern from `RoleEditorWindow.cs`.
- **Add UI text:** add the key to all `Languages/*.json` and use `Strings.Get`.
- **Debug LCU:** `NLog.debug.config` enables JSON request logging (`JsonLog`) via NLog.

## Background use

- The window minimizing triggers `App.TrimWorkingSet`; publishing precompiles the app (`PublishReadyToRun`) to cut startup CPU.
- `Fonts/*.otf` (Riot's Beaufort and Spiegel) are not in the public repository. Without them the theme falls back to Georgia and Segoe UI.
- `Motion.cs` holds all animations: short, one-shot, off when Windows animations are off. Do not add looping ones.
- `App.ReleaseMemory` runs when the role window closes. Owned skins and chromas come from `lol-champions/v1/inventories/{summoner}/champions/{id}/skins` (one champion, about 60 KB), not the full `skins-minimal` list.
- While League is open but has not answered yet, the role window lists only the default and saved skin and asks again every 2 s.
- A role without a champion shows five suggestions (`ChampionLanes.Suggest`): the account's best by mastery points (`Data.loadTopChampions`) whose first lane in `ChampionLanes` is that role, then a fixed list of common picks. League has no per-role mastery.
- Loading-screen art goes through `Ui.LoadingArt`, which shows the whole picture. `UniformToFill` pushes it left and cuts the champion off.
- Chat's artwork is the first champion set on Home (with its skin), else the best mastery champion; it is dropped when the page is left. Ready-made phrases are `chat_phrases` in the language files, one per line.
- Exit waits for the League sound to end (`Sounds.Exit`, at most 4 s) with the window already hidden.
- `ImageDownload` fetches missing images into `Assets` at startup; `Tour` highlights the main controls and shows the download progress on the first start (remembered by `Leauge Auto Accept Intro Seen.txt` in `%AppData%`).
