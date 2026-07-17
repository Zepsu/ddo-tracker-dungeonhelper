# Dungeon Tracker

**Version 0.0.2 (beta)** — a [Dungeon Helper](https://dungeonhelper.com/) plugin that tracks DDO dungeon runs locally and optionally syncs completions to [DDO Tracker](https://ddotracker.zepsu.com/).

> **Beta notice:** Challenge difficulty (Casual / Normal / Hard / Elite / Reaper) is often reported as **Unknown** with the current Dungeon Helper SDK. Reliable difficulty detection is expected with **Dungeon Helper 5**. Until then, completions still sync when the difficulty is Unknown, but they post without a challenge setting (Unknown is not guessed as Elite).

## Features

- **Auto-start** when you enter a dungeon instance (portal + instance quest detection)
- **Live timer** with pause while you briefly leave the instance, resume on re-enter
- **Auto-complete** on the in-game “adventure/quest completed” alert (not on mid-run leave)
- **Stop Tracking** to cancel a run without recording a completion
- **Local history** per character (time, XP, remake tier, challenge setting when known)
- **Quest catalog** for levels / names (bundled + refresh from DDO Tracker when signed in)
- **DDO Tracker cloud sync** — sign in, link website characters, auto-post completions
- **Name canonicalization** so game title casing matches the website catalog (e.g. Murder by Night)
- **In-game overlay** with status, cloud controls, history, and optional debug probe

## Requirements

- Windows x64
- [Dungeon Helper 4+](https://dungeonhelper.com/) (includes .NET 8 — you do not need to install the runtime separately)
- DDO **64-bit** client running in **windowed** mode
- A free account on **[DDO Quest Tracker](https://ddotracker.zepsu.com/)** if you want cloud sync (local tracking works without it)

## 1. Set up Dungeon Helper

Follow the official install guide on **[https://dungeonhelper.com/](https://dungeonhelper.com/)**:

1. Download the latest **Dungeon Helper 4** release from the site and install it.
   - If you previously used DH 3 or earlier, uninstall it and remove old plugin folders first.
2. Run Dungeon Helper **as Administrator** (required for DH 4+).
3. Set DDO to **windowed** mode and use the **64-bit** client.
4. Start **Dungeon Helper before** you launch DDO the first time after installing DH.

Official troubleshooting tips (overlay missing, VC++ redistributable, etc.) are on the [Dungeon Helper home page](https://dungeonhelper.com/).

## 2. Install Dungeon Tracker

**Latest download:** [github.com/Zepsu/ddo-tracker-dungeonhelper/releases/latest](https://github.com/Zepsu/ddo-tracker-dungeonhelper/releases/latest)

### Option A — Add plugin from zip (recommended)

1. Download `DungeonTracker-*.zip` from the Releases page (keep it zipped).
2. In Dungeon Helper, use **Add plugin** / install from **zip file** and select that zip.
3. Enable/load **Dungeon Tracker**.
4. Restart Dungeon Helper if prompted.

### Option B — Manual install

1. Close Dungeon Helper.
2. Download `DungeonTracker-*.zip` and extract it so you have a folder named `DungeonTracker` containing `DungeonTracker.dll`.
3. Copy that folder to:

   `%AppData%\Dungeon Helper\plugins\DungeonTracker`

4. Start Dungeon Helper and enable/load **Dungeon Tracker**.

Do **not** copy someone else’s `ddotracker-settings.json` or `quest-history.json`.

## 3. Create a DDO Tracker account (optional, for cloud sync)

1. Open **[https://ddotracker.zepsu.com/](https://ddotracker.zepsu.com/)** and register / sign up.
2. Add your DDO character(s) on the site (name, server, classes, etc.).
3. In the plugin, open **DDO Tracker** settings, sign in with that account, and select the matching website character.

Local run history still works if you skip this; only website progress / sync requires registration.

## Releasing (maintainers)

Pushing a version tag triggers GitHub Actions to build the plugin zip and publish a GitHub Release:

```powershell
git tag v0.0.2
git push origin v0.0.2
```

CI also builds on every push/PR to `main` (no release upload).

## Build from source

```powershell
dotnet build .\src\DungeonTracker\DungeonTracker.csproj -c Release
```

The project deploys `DungeonTracker.dll`, deps, and `quests.json` into this plugin folder after a successful build.

## Known limitations (0.0.2 beta)

| Area | Status |
|------|--------|
| Challenge difficulty (Hard / Elite / …) | Often **Unknown**; fix targeted for **Dungeon Helper 5** |
| XP-based difficulty inference | Not used as a reliable source (VIP / potions / optional XP) |
| PluginId / PluginKey | Placeholder pending official DH registration for wider distribution |

## Privacy

- Local history and logs stay under the plugin / character folders.
- API sign-in stores a **bearer token** protected with Windows DPAPI (Current User) in `ddotracker-settings.json`.
- Completions sync only when auto-sync is on and a website character is selected.

## License

All rights reserved unless otherwise noted by the author. Provided as beta software — use at your own risk.

