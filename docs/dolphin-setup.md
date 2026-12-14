# Playing a league game on Dolphin (and getting its stats onto the site)

How to set up a Windows 11 PC to play Mario Super Sluggers on the Dolphin emulator with the
**Sluggers Stat Tracker** recording a box score, optionally with the computer playing both teams.
The tracker's `.xlsx` is what you upload on the site's **Enter result** page.

Researched December 2026. Items marked *unconfirmed* are worth checking with the league.

## 1. Dolphin

1. Download the latest **release** build for Windows x64 from the official site only:
   <https://dolphin-emu.org/download/>. In December 2026 that's the 2609 series.
   The tracker doesn't require a particular version.
2. Extract it to an ordinary folder (for example `C:\Games\Dolphin`) and run `Dolphin.exe`.
3. **Graphics:** start with Vulkan or Direct3D 11. If the picture glitches, try the other one.
4. **Controllers → Wii Remote 1 → Emulated Wii Remote → Configure.** Map A, B, 1, 2,
   Plus, **Minus** and the pointer (the mouse by default). The CPU vs CPU code below needs Minus.
5. **Config → General:** tick **Enable Cheats** (needed for Gecko codes).

## 2. The game: your own copy

- Dump your own disc on a homebrew-enabled Wii with **CleanRip**. Dolphin reads ISO, WBFS and
  RVZ files; to save space, right-click the game and choose **Convert File** to make an RVZ.
- Add its folder under **Config → Paths**. The game ID must be **RMBE01** (the USA version),
  because the tracker only works with that version.

## 3. Sluggers Stat Tracker

1. Download `sluggers-stat-tracker-windows.zip` from
   <https://isthatc2.github.io/Sluggers-Stat-Tracker/>
   (source code: <https://github.com/isThatC2/Sluggers-Stat-Tracker>).
2. Extract it to its own folder. Each game writes
   `<Away> vs <Home> - <date time>.xlsx` (plus a `.log`) into an **`output` folder beside the exe**.
3. Limits: Exhibition matches only, USA version only, Dolphin only.
4. **If it doesn't notice a match starting** (a known bug):
   1. Make a save state.
   2. Close the game, but leave Dolphin open.
   3. Go to **Config → Advanced** and switch **Enable MMU** on and off a few times, ending with it **off**.
   4. Reopen the game and load the save state.

   Doing this once before your first game can prevent the problem.

## 4. Computer vs computer (Gecko code)

To add it: right-click the game → **Properties → Gecko Codes → Add New Code**, paste the code,
then tick it. Use only **one** of these two codes.

**CPU vs CPU V2 [C^2].** C^2 appears to be the tracker's author. The JDCL league uses this code
alongside the tracker (its `GameSettings/RMBE01.ini`, at
<https://github.com/Dave-Systems/JDCLSuite>).

```
C2063D4C 00000005
3DC08131 A9EE7BB0
2C0F1800 4082000C
39E0FFFF 91E80018
7DCE7278 7DEF7A78
88080018 00000000
```

**V1** is the older version, from the description of the YouTube video "How to start a CPU vs CPU
Sluggers Game": <https://www.youtube.com/watch?v=U5J4Vzhl6fo>.

```
29317bb0 00001800
051f76b0 ffffffff
cc000000 00000000
051f76b0 00ffffff
e0000000 80008000
```

**To use it, hold Minus as the match starts**, and both teams play as CPU. After changing codes,
restart the game rather than loading an old save state.

## 5. A test game, start to finish

1. Start Dolphin, then Mario Super Sluggers (RMBE01), with the code ticked.
2. Run the tracker any time between the title screen and the end of the match-start cutscene.
   It waits for the match to begin.
3. Choose **Exhibition**, pick the teams, and hold **Minus** as the match starts.
4. When the MVP screen appears, the tracker writes the `.xlsx` to its `output` folder.
   Choosing **Rematch** tracks the next game automatically.
5. On the site: **Schedule → Enter result** on that game → **Fill from file** → check the
   notes, pick the winning and losing pitchers if asked, add any errors → **Save result**.
   If the file lists the teams the other way round, the site swaps them back to match the schedule.

## Unconfirmed: ask the league

- Exactly when to hold Minus (on one screen, or throughout the start).
- Whether the league uses V1 or V2, and any other codes it treats as standard (for example
  "Par Patch" or CPU tweaks). These change gameplay, so everyone should play with the same ones.
- The league's preferred Dolphin version and graphics settings.

## 6. Unlocking characters, stadiums and night games

A new save starts with most characters and four stadiums locked. Researched December 2026,
from the Super Mario Wiki and the codes list at <https://codes.rc24.xyz/txt.php?txt=RMBE01>.

**What's locked by default:**
- **Characters:** most are recruited in Challenge Mode; a few come from Toy Field or Practice.
- **Stadiums** (five are open from the start):
  - **Bowser Jr. Playroom:** beat Bowser Jr.'s team in Challenge Mode.
  - **Bowser Castle:** beat Bowser's team after that.
  - **Luigi's Mansion:** buy Luigi's Flashlight in the Mario Stadium shop.
  - **Daisy Cruiser:** buy the Cruiser Pass in the Peach Ice Garden shop.

**Night games:** pick the sun or moon icon on the stadium select screen. Bowser Jr. Playroom
is day-only; Luigi's Mansion and Bowser Castle are night-only.

**Unlocking with Gecko codes** (by TNTkryzt). Turn them on once, save in-game, then turn them off.
1. **Back up your save first:** copy
   `%APPDATA%\Dolphin Emulator\Wii\title\00010000\524d4245\` somewhere safe.
2. Add the codes under Properties → Gecko Codes, tick them, and make sure cheats are on.
3. Load your file, make the game save (for example, finish a Challenge Mode session), then
   untick the codes. **Keep them off for league games.**

```
$Unlock all Characters (Challenge) [TNTkryzt]
08E55AE8 02020202
20110004 00000000
02E559D6 00000202
02E559D8 00000202
00E559DC 00000002
02E559DE 00000202
02E559E0 00000202
$Have Luigi's Flashlight
00E55BF2 00000001
$Have Cruiser Pass
00E55BF3 00000001
$All Marked Star Players [TNTkryzt]
00E55AE7 00000001
08E559E8 01010101
20090004 00000000
```

**Star Player status:** the last code marks every character as a Star Player. Before the league
uses it, check whether stars change how characters play or are just a badge on the records
screen. In the GameCube game, star characters had better stats. If stars affect play,
everyone should agree on it, the same as the other gameplay codes.

**Unconfirmed:**
- **Do the unlocks stick?** They should once the game saves, but this hasn't been tested. If
  the stars or unlocks disappear after you turn a code off, leave that code ticked instead. The
  "(Challenge)" in the character code's name may mean it only covers Challenge Mode, so check
  the Exhibition roster afterwards.
- **Do night games need unlocking?** One source says "Play at Night" unlocks by beating Bowser
  Jr.'s Playroom in Challenge Mode. If the moon icon is missing, that's the likely reason.
- **Bowser Jr. Playroom and Bowser Castle** probably still need the Challenge Mode wins; no
  code was found for them.

**Miis:** the game reads Miis from Dolphin's emulated Wii system storage. To create them:
1. Install the Wii Menu with Tools → Perform Online System Update.
2. Open the Mii Channel from Tools → Load Wii System Menu.

Alternatively, copy `RFL_DB.dat` from a real Wii.
