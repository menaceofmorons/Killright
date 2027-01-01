# KillRight User Guide

## Contents

- [What KillRight is](#what-killright-is)
- [Requirements](#requirements)
- [First run](#first-run)
- [Scanning](#scanning)
- [The grid](#the-grid)
- [Pilot Details](#pilot-details)
- [Filters](#filters)
- [Menu](#menu)
- [Shortcuts](#shortcuts)
- [Good to know](#good-to-know)
- [Troubleshooting](#troubleshooting)
- [Report a problem](#report-a-problem)

## What KillRight is

KillRight helps you judge the pilots around you in EVE Online. Copy a list of pilot names and KillRight shows you, for each one, how dangerous they are likely to be, how they fight and who they fly with.

![The main window after a scan](images/05-main-after-scan.png)

## Requirements

- 64-bit Windows.
- The .NET 10 Desktop Runtime. If it is missing, the KillRight installer tells you and offers to open the download page. You can also get it from https://dotnet.microsoft.com/download/dotnet/10.0 (choose the Desktop Runtime for Windows x64). Install it, then start KillRight.
- An internet connection.

KillRight keeps its data in your Windows user profile, so each Windows user has their own.

## First run

The first time you start KillRight, the "KillRight — Loading Reference Data" window opens and downloads the EVE data it needs. Wait for it to close. You can then scan.

If you see "Reference data load failed.", read the reason shown, check your internet connection and select **Retry**.

You only wait for this once. KillRight installs later updates to this data in the background, and you can keep scanning while it does.

## Scanning

1. In EVE Online, select the pilots you want in Local, in an intel channel or in a fleet window.
2. Copy them (*Ctrl+C*). The scan starts on its own; you do not paste anything into KillRight.
3. Wait for the grid to fill. All the pilots appear together when the scan finishes.

Good to know when you scan:

- To scan a different list, copy it. If a scan is still running, the new one replaces it.
- A name that is in the list twice is scanned once.
- Lines that are not pilot names, and names EVE does not recognise, are left out without a message. If no name is recognised, the grid does not change.
- Anyone on your Ignore List is left out (see [Menu](#menu)).

## The grid

![The grid columns](images/06-grid-columns.png)

Each row is one pilot. To arrange the grid:

- **Sort:** *left-click* a column title. R (Relationship) and Group cannot be sorted.
- **Move:** drag a column title.
- **Resize:** drag the edge of a column title.
- **Hide:** *right-click* a column title and choose **Hide**. Pilot cannot be hidden. To show a column again, use the **Columns** tab in the [Menu](#menu).
- **Shorten a title:** *right-click* a column title and choose **Short title**. Choose **Full title** to change it back. Hover a short title to see the full one.

| Column | Short title | What it shows |
| --- | --- | --- |
| Threat | T | How dangerous the pilot is likely to be. See Threat below. |
| Pilot | P | The pilot's name. A name in italics means some of the pilot's data could not be retrieved. |
| Relationship | R | How strongly this pilot is linked to the pilot you point at, hold or filter to. See Relationship below. |
| Style | St | How the pilot fights, overall and recently, for example `S/F`. Hover the cell to see it in words. |
| Sec | Sc | Security status, to one decimal place. `Unk` means it could not be retrieved. |
| Week | W | Kills in the last 7 days, then how many of them were solo. `4/2` is four kills, two of them solo. `5/-` is five kills, none solo. Pods are not counted. |
| Group | G | How many other pilots in the scan this pilot is linked to. See Group below. |
| Corporation | C | The pilot's corporation. `unk` means it could not be retrieved. |
| Alliance | A | The pilot's alliance. Blank means the pilot has none, or it could not be retrieved. |
| FW | F | The pilot's faction warfare militia. Hover the cell to see its name. A number, for example `(2)`, is how many scanned pilots are in that militia. A dash means the pilot is not enlisted. |
| Last Kill | L | How long ago the pilot last killed a ship, in hours (`11h`) or days (`3d`). `>30d` means 30 days or more. Pods are not counted. A dash means there is no known kill. |

A dash means zero or none. It can also mean the value could not be retrieved; if so, the pilot's name is in italics.

### Threat

Look here first. Threat rates each pilot from their kills, losses, recent activity and security status. From lowest to highest, the ratings are None, Low, Medium, High, Very High and Extreme. A question mark means KillRight could not rate the pilot.

To see what each symbol means, press *F1* and select the **Threat** tab.

![The F1 help, Threat tab](images/16-help-threat.png)

### Style

Style tells you what kind of fight to expect. The first code is the pilot's General style, from their whole history. The second is their Recent style, from about the last two weeks. For example, `S/F` is a pilot who usually flies solo but has lately been in fleets.

A small `b` after a code marks a beginner. A small `x` marks a pilot who often kills pods. `U` means KillRight could not work out the style.

To see what each code means, press *F1* and select the **Style** tab.

![The F1 help, Style tab](images/15-help-style.png)

### Relationship

Use Relationship to see who a pilot flies with outside their own corporation and alliance. Point at a Pilot cell, hold a pilot (see Pilot hold below) or filter to a pilot (see [Filters](#filters)).

Each linked row then shows a number and a square. A larger number means more shared kills. The fuller the square, the more likely it is that the pilots really fly together. Pilots in the same corporation or alliance show a dash.

To see what each square means, press *F1* and select the **Relationship** tab.

![The F1 help, Relationship tab](images/17-help-relationship.png)

### Group

Group counts the pilots in the scan that this pilot is linked to outside their own corporation and alliance. It shows two numbers, Direct/Chain:

- **Direct:** pilots who appear on the same kills as this pilot.
- **Chain:** pilots linked to this one through one other pilot, who may not be in the scan.

For example, `3/-` is three Direct links and no Chain links. To see who they are, point at the Pilot cell.

### Same-group counts

A number after a corporation or alliance name, for example `[3]`, is how many pilots in the scan belong to it. NPC corporations are not counted.

### Visualising Relationships

Point at a Pilot cell for a moment to colour the rows connected to that pilot:

- The pilot's own row takes the **Pilot** colour.
- Rows in the same corporation or alliance take a shade of the **Pilot** colour: darker in the Light theme, lighter in the Dark theme.
- Rows with a Direct or Chain link take the **Related** colour.

The colours clear when you move the mouse away. They do not show while a Pilot Filter is on.

To change the colours, use **Highlight Colours** on the **Config** tab in the [Menu](#menu).

![Related rows tinted under the mouse](images/07-hover-highlight.png)

### Pilot hold

Hold a pilot to keep their relationships on screen while you move the mouse. *Ctrl+left-click* the Pilot cell.

To release the pilot, *Ctrl+left-click* the same cell again or press *Ctrl+R*. *Ctrl+R* also clears your filters. A new scan releases the pilot too.

### New Pilots in Scan

Scan the same place again to see who has arrived. Pilots who were not in the previous scan are shown in the **New pilot** colour until the next scan.

No row is coloured after your first scan, or when the new list has no pilot in common with the previous one. The colour is hidden while you point at or hold a pilot, and comes back afterwards.

## Pilot Details

![The Info Sheet for one pilot](images/10-info-sheet.png)

Right clicking on a Pilot will bring up a detailed information sheet.

The Top half provides detailed statistics for the Pilot whilst the bottom describes their most recent zKill entry.

- A Kill will show what they killed, with what ship/weapon, and how many attackers involved.
- A Loss will show what ship they lost.

Select **Ship losses** at the foot of the sheet to see the pilot's losses in one type of ship. Choose a ship from the list, then select **Open**. The pilot's zKillboard losses page for that ship opens in your default browser.

Double-click a Pilot cell to open the pilot's zKillboard page in your browser.

## Filters

![A grid with an Ignore and a Filter applied](images/09-filtered-grid.png)

You can activate grid filters to limit what you see:

- **Ignore:** right-click a Corporation, Alliance, FW or Style cell and choose Ignore to hide every row with that value.
- **Filter to:** the same menu. Choose Filter to to show only rows with that value.
- **Pilot Filter:** *Ctrl+right-click* a Pilot cell to show only that pilot and the rows that share its corporation or alliance or have a Direct or Chain relationship to it. While it is on, the Relationship column shows relationships to that pilot, the hover highlight is off, and *Ctrl+right-click* does nothing.

Filters stack: each new filter applies to the rows still visible. A column that carries an Ignore shows `(I)` before its title and one that carries a Filter to shows `(F)`. While a Pilot Filter is on, `(F)` shows before Pilot.

Filters clear when you press *Ctrl+R* or hide a filtered column. A new scan keeps them, unless that would leave the scan empty. Then the filter is removed.

## Menu

*Ctrl+M* open the menu. Changes preview live. Selecting OK will keep the changes and Cancel will undo.

### Config

![The Menu, Config tab](images/11-menu-config.png)

- **Always on top** Keep KillRight above other windows.
- **Theme** Select the colour scheme of KillRight
- **Highlight Colours** How Pilot, Related and New pilot are highlighted on the grid.
- **Grid Font Size** Set to Large, Medium, Small or Tiny.
- **Background opacity** Make the window more or less see-through. It applies to the window background, the title bar and the highlighted cells.
- **Check for updates** When KillRight starts, check whether a new version is out. If there is, an Update Available window shows what changed and a download link.
- **Skip Backup on Close** Skip the backup once, for this session only.
- **Default**
  - ***Save:*** Creates a snapshot of current settings as your default
  - ***Reset Mine:*** Resets to the last saved snapshot
  - ***Reset System:*** Resets to the system defaults

### Columns

![The Menu, Columns tab](images/12-menu-columns.png)

Choose which columns show and in what order. Pilot cannot be hidden but can be moved.

Each column can show a short title (a single letter) instead of its full title. Use **Short** on a column to switch it, or **All short** and **All full** to switch every column. You can also choose **Short title** from a column's menu in the grid.

### Ignore List

![The Menu, Ignore List tab](images/13-menu-ignore-list.png)

The Ignore List identifies pilots, corporations and alliances that are left out of every scan. It is distinct from the temporary Ignore filter in the grid.

- To Add to the list you can either select from the provided Grid list, or type your own entry, selecting the type (Pilot, Corp, Alliance).
- To Remove an entry from the list, simply click the `x` at the end of the row.

## Shortcuts

| Shortcut | What it does |
| --- | --- |
| Alt + drag | Move window |
| Win+Down | Minimize window |
| Ctrl+R | Clear grid filters |
| Ctrl+right-click (Pilot cell) | Filter to pilot |
| Ctrl+left-click (pilot row) | Hold pilot |
| Ctrl+M | Open menu |
| Ctrl+Q | Quit |

## Good to know

- Recent history starts thin on a new install and builds up as you scan pilots, so early scans show less than later ones.
- Any short copied text that looks like a character name starts a scan and can replace the grid. A single word or a system name is enough. Mixed text scans only the lines that pass, without notice.

## Troubleshooting

### "KillRight cannot start"

A dialog titled "KillRight cannot start" appears when startup fails, for example when the settings file is missing, cannot be read or is not valid. It gives the reason and ends with "See the log file for details." KillRight then closes.

### The log file

The log file records what KillRight did and why something failed. Look in it when the startup dialog appears, when reference data will not load or when a scan does not behave as you expect. The file is `killright-engine.log` and it is in `%LOCALAPPDATA%\KillRight`.

### Backups and restore

- When KillRight closes, its first step is to write a backup copy of the whole database to a local backup folder. A new copy replaces the previous one only when it is complete, and the last few copies are kept.
- Skip Backup on Close (in the Menu, Config tab) skips the backup once. It applies to the current session only, and the backup runs normally the next time KillRight starts. A skipped backup is acceptable because the previous copy stands.
- If the database is missing or damaged at startup, KillRight sets the damaged file aside and puts the latest readable backup in its place. If there is no readable backup, it starts with a new, empty database.
- History gathered between the last backup and a restore is lost for good when it is older than the range zKillboard still returns.

## Report a problem

Report problems, questions and ideas on the KillRight Issues page: https://github.com/menaceofmorons/Killright/issues
