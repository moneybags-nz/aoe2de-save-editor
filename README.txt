AGE OF EMPIRES II DEFINITIVE EDITION
Save Editor 3.1   /   Windows x64   /   Single player

Extract the ZIP into a new folder and run AoE2SaveEditor.exe.
This unsigned desktop app uses .NET Framework 4.8. It works with saved
games on disk. It does not connect to the game, read your screen, install
mods or send hotkeys.

EDIT YOUR SAVE

1. Save your single-player match in AoE II DE. Remember the slot name.
   Use a manual save so the game will not rotate it like an autosave.
2. Open the editor. Check the name, player number and time at the top.
   Choose save opens an exact .aoe2spgame file. You can point to a file
   made by a previous version of the trainer as well. Hover over the name
   for the full path.
3. Latest finds the most recent manual save in the standard Windows game
   profiles, excluding autosaves and previous trainer-generated copies.
   Once a file is selected, the editor stays on it until you change it.
   The editor cannot tell which slot the running game loaded.
4. Enter the desired totals under SET TO. Blank fields stay unchanged.
   Click +100,000 to add that amount to wood, food, gold and stone.
   Each click adds to the pending total, using the saved value for a
   blank field. For example, 1,056 wood becomes 101,056, then 201,056.
   Population fields stay untouched. If any result would exceed 1,000,000
   or a resource entry is invalid, all fields stay as they were.
   Enter zero to clear a resource. Clear fields cancels pending entries.
5. Select Overwrite save. Review the filename, folder, player number and
   changes. Choose Yes to overwrite that file. Wait for verification.
6. In AoE II DE, choose Load Game and load that same save. Do this before
   saving the old session to that slot again, or the game will overwrite
   the changes. No second playable save is created.

POPULATION

Housing capacity sets the total housing available to your player. Enter
the full capacity you want, not just the free spaces. Population limit
sets the maximum for your player. Other players and existing units are
left alone. You can change either field or both. Set both to 500 fills
the two fields without changing the resource entries.

For example, with 28 population used, 350 housing and a limit of 500,
the editor previews 28 / 350 with 322 free. The lower limit takes effect.
If a limit is below the used count, the preview shows how far over the
limit you are. The editor does not spawn, remove or recount units.

The input range is 0 to 1,000,000 for resources and housing, and 1 to
1,000,000 for the population limit. The game may impose lower limits.
Campaign scripts, scenarios or game updates may recalculate these values.

UNDO AND BACKUPS

Each successful overwrite keeps the previous file in a Stockpile backups
subfolder of the save folder, with a timestamp and .bak extension. It is
not a playable slot. The editor does not prune these backups.

To reverse the last edit while the same file is open, select Undo overwrite,
check the name and confirm. Then load that same save in the game.

For manual recovery after closing the editor, close the game. In File
Explorer enable file name extensions. Locate the backup in Stockpile
backups using the original name and timestamp. Copy it to the savegame
folder and rename the copied file to a unique name ending in .aoe2spgame,
for example Recovered.aoe2spgame. Leave the .bak file in place. Start
the game and load Recovered.

COMPATIBILITY AND CHECKS

The editor recognises the DE 9.4 single-player save layout with one human
player. It checks the source again before replacement and verifies the
expanded file against the edits. A locked or changed save may require you
to close the game and open the file again. If the game does not accept
the edited file, use Undo overwrite or recover the original backup.

Overwrite, independent population changes, resource preservation and undo
were tested with temporary save files. I also edited a save with v3.1,
loaded it in the game and confirmed the changes. Scenarios and game
updates can affect how the game applies population limits.

Source\Build.cmd rebuilds the program using the Windows .NET Framework
compiler. This unofficial editor includes no game files or saved matches.
