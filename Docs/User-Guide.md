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
- Lines that are not pilot names, and names EVE does not recognise, are left out without a message. A name is also left out if EVE's servers do not respond; copy the list again to retry. If no name is recognised, the grid does not change.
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

### Group

Group counts the pilots in the scan that this pilot is linked to outside their own corporation and alliance. It shows two numbers, Direct/Chain:

- **Direct:** pilots who appear on the same kills as this pilot.
- **Chain:** pilots linked to this one through one other pilot, who may not be in the scan.

For example, `3/-` is three Direct links and no Chain links. A number here means you will see links in the Relationship column when you point at the Pilot cell.

### Relationship

Use Relationship to see who a pilot flies with outside their own corporation and alliance. Point at a Pilot cell, hold a pilot (see Pilot hold below) or filter to a pilot (see [Filters](#filters)).

Each linked row then shows a number and a square. A larger number means more shared kills. The fuller the square, the more likely it is that the pilots really fly together. Pilots in the same corporation or alliance show a dash.

To see what each square means, press *F1* and select the **Relationship** tab.

![The F1 help, Relationship tab](images/17-help-relationship.png)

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

*Right-click* a Pilot cell to open the Info Sheet for that pilot. Click anywhere else to close it.

![The Info Sheet for one pilot](images/10-info-sheet.png)

Some values show "Loading…" until they arrive.

The top half shows the pilot's stats:

- **Birthday:** when the pilot was created.
- **Threat** and **Sec:** as in the grid, with Threat in words.
- **General** and **Recent:** the pilot's two styles in words. `(podder)` marks a pilot who often kills pods.
- **Kills**, **Solos** and **Losses:** for the last 7 days (**Week**) and for the pilot's whole history (**Total**). Pods are not counted.
- **Faction:** the pilot's faction warfare militia. It shows only if the pilot is enlisted.

The bottom half, **Last Activity**, shows the pilot's most recent kill or loss, however long ago it was. Pods are not counted.

- For a kill, **Ship** and **Weapon** are what the pilot used, **Victim** is the ship they killed and **Attackers** is how many pilots were on the kill.
- For a loss, **Ship** is the ship they lost.
- If it is empty, there is no known kill or loss.

If the sheet shows "Error loading" at the top, some of the data could not be retrieved. Close the sheet and open it again to retry. If the message stays, scan the pilot again.

### Ship losses

See how a pilot fits a ship by looking at the ones they have lost:

1. Select **Ship losses** at the foot of the Info Sheet.
2. Type part of the ship's name to shorten the list.
3. Select the ship, then select **Open**. You can also *double-click* the ship or press *Enter*.

The pilot's zKillboard losses for that ship open in your browser. To close the list without choosing a ship, press *Esc*.

**Ship losses** is unavailable if KillRight could not identify the pilot, or if it has not finished loading its ship data. If it is the ship data, wait a little, then open the Info Sheet again.

### The pilot's zKillboard page

*Double-click* a Pilot cell to open the pilot's zKillboard page in your browser.

## Filters

Use filters to cut a long list down to the pilots you care about. They change only what you see; to leave someone out of every scan, use the Ignore List in the [Menu](#menu).

![A grid with an Ignore and a Filter applied](images/09-filtered-grid.png)

- **Ignore:** *right-click* a Corporation, Alliance, FW or Style cell and choose **Ignore** to hide every row with that value.
- **Filter to:** *right-click* the same cells and choose **Filter to** to show only the rows with that value.
- **Pilot Filter:** *Ctrl+right-click* a Pilot cell to show only that pilot, pilots in the same corporation or alliance, and pilots with a Direct or Chain link to them. Sharing an NPC corporation does not count. The Relationship column then shows links to that pilot.

For a Style cell, first choose **General** or **Recent**. The small `b` and `x` are ignored, so filtering to `S` also shows `Sb` and `Sx`. Cells with no value have no filter menu.

You can use several filters together. Each one applies to the rows still showing. Only one Pilot Filter can be on at a time; to choose a different pilot, press *Ctrl+R* first.

A column title shows `(I)` when the column has an Ignore and `(F)` when it has a Filter to. If it has both, it shows `(F)`. Pilot shows `(F)` while a Pilot Filter is on.

### Clearing filters

Press *Ctrl+R* to clear every filter. Hiding a column that has a filter also clears every filter.

A new scan keeps your filters, with two exceptions:

- If the pilot in your Pilot Filter is not in the new scan, the Pilot Filter is cleared. Your other filters stay.
- If your filters would leave nothing to show, they are all cleared.

## Menu

Press *Ctrl+M* to open the menu. Most changes show in the main window straight away, so you can try them out. Select **OK** to keep your changes or **Cancel** to undo them.

### Config

![The Menu, Config tab](images/11-menu-config.png)

- **Always on top:** keep KillRight above other windows.
- **Check for updates:** look for a new version each time KillRight starts. See Update notice below.
- **Skip Backup on Close:** close KillRight without making a backup, this time only. See Backups and restore in [Troubleshooting](#troubleshooting).
- **Theme:** choose **Light**, **Dark** or **Follow Windows**. Follow Windows uses your Windows theme; if you change that while KillRight is open, restart KillRight to match it.
- **Grid Font Size:** choose **Large**, **Medium**, **Small** or **Tiny**.
- **Background opacity:** drag the slider left to see through the window to the game behind it. Text and symbols stay solid.
- **Highlight Colours:** choose the **Pilot**, **Related** and **New pilot** colours used in the grid. For New pilot, you can also choose **Default**.

Use the buttons under **Default** to save your setup and go back to it later:

- **Save:** save the current settings as your own default.
- **Reset Mine:** go back to the default you saved. It is unavailable until you have saved one.
- **Reset System:** go back to KillRight's original settings.

These buttons cover everything on the **Config** and **Columns** tabs, and the size and position of the window. They do not change Skip Backup on Close or your Ignore List. Select **OK** afterwards to keep the result.

#### Update notice

If **Check for updates** is on and there is a new version, the "KillRight — Update Available" window opens shortly after KillRight starts. It shows the new version and its release notes.

- To get the new version, select **Open the release page**.
- To be reminded the next time you start KillRight, select **Close**.
- To stop being told about this version, select **Skip this version**. You are still told about later ones.

### Columns

![The Menu, Columns tab](images/12-menu-columns.png)

- **Show or hide a column:** tick or clear its box. Pilot cannot be hidden.
- **Move a column:** drag the `⠿` handle beside it.
- **Shorten a title:** tick **Short** beside the column. To change every column at once, select **All short** or **All full**.

You can also *right-click* a column title in the grid and choose **Hide**, **Short title** or **Full title**. Those changes are kept straight away.

### Ignore List

![The Menu, Ignore List tab](images/13-menu-ignore-list.png)

Use the Ignore List to leave pilots, corporations or alliances out of every scan, such as your own corporation.

To add an entry:

1. Under **List from Grid**, click a pilot, corporation or alliance. You can also type the full name and choose **Pilot**, **Corp** or **Alliance**.
2. Select **Add**.

If you see "ESI could not resolve", check the spelling and the type. If both are right, EVE's servers may not be responding; try again later.

To remove an entry, select the **x** at the end of its row.

Select **OK** to keep your changes. They apply from your next scan.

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

To hold a pilot, click the Pilot cell; the rest of the row does not respond.

Press *F1* to open the Help window. Its tabs are **Shortcuts**, **Style**, **Threat**, **Relationship**, **Group** and **About**. The **About** tab shows your KillRight version and has a link to the latest version of this guide on GitHub.

## Good to know

- **Results improve with use.** On a new install KillRight has little recent history to work from. It builds up as you scan, so later scans show more than early ones.
- **Copying other text can start a scan.** KillRight treats any short copied text that looks like a pilot name as one, even a single word or a system name. If a pilot has that name, the scan replaces your grid. To get your list back, copy it again.

## Troubleshooting

### "KillRight cannot start"

KillRight shows this message and closes if it cannot read its settings file. The message gives the reason and ends with "See the log file for details."

To fix it, download the installer from the [releases page](https://github.com/menaceofmorons/Killright/releases) and install KillRight again. Your history, backups and Ignore List are kept.

### The log file

The log file records what went wrong. Look in it if KillRight cannot start, if the EVE data does not load or if a scan does not work as you expect.

To find it, paste `%LOCALAPPDATA%\KillRight` into the File Explorer address bar and press *Enter*. The file is `killright-engine.log`.

### Backups and restore

KillRight backs up its data each time you close it and keeps the last few backups. You do not need to do anything.

To close without a backup, tick **Skip Backup on Close** on the **Config** tab in the [Menu](#menu) and select **OK**. Your earlier backups are kept, and the next session backs up as normal.

If the data is missing or damaged when KillRight starts, KillRight restores the latest backup it can read. If there is none, it starts again with no history.

After a restore, scan as usual to collect recent history again. Older history gathered since that backup may be lost, because zKillboard no longer provides it.

## Report a problem

Report a problem or suggest a feature on the KillRight Issues page: https://github.com/menaceofmorons/Killright/issues

For a problem, include your KillRight version (press *F1* and select the **About** tab) and the log file (see [Troubleshooting](#troubleshooting)). Check the log file for personal information before you attach it.

To ask a question or share an idea, use Discussions: https://github.com/menaceofmorons/Killright/discussions
