# Age of Empires II DE Save Editor

I wanted to change the resources and population limits in a single-player game without starting the match again. This Windows app edits the save you select, keeps a backup and lets you reload the same slot in Age of Empires II: Definitive Edition.

![A ledger and quill surrounded by wood, food, stone and gold, with the editor's crest on the wax seal](docs/assets/stockpile.jpg)

**[Download AoE2DE-Save-Editor-v3.1.zip](https://github.com/moneybags-nz/aoe2de-save-editor/raw/refs/heads/main/downloads/AoE2DE-Save-Editor-v3.1.zip)** · [Build from source](#build-from-source) · [Contributing](CONTRIBUTING.md)

You’ll need **64-bit Windows**, **.NET Framework 4.8** and a single-player `.aoe2spgame` save. The ZIP includes the unsigned executable, source code and recovery instructions. There’s no installer or configuration file.

## AI disclosure

I used OpenAI Codex to generate the code and help with testing and documentation. I decided how the editor should work, including overwriting the same slot, adding resources with each click and keeping the two population settings separate. The illustrations were also generated with AI.

## 🏰 Edit a save

1. In the game, make a manual save and remember the slot name.
2. Extract the ZIP to a new folder and run `AoE2SaveEditor.exe`.
3. Check the **filename, player number and time** at the top. If the wrong save is open, click **Choose save** and select the file you want.
4. Enter the new totals under **Set to**. Leave a field blank to keep its saved value.
5. Click **Overwrite save**. Review the file path and changes, click **Yes** and wait for **Saved and verified**.
6. In the game, select **Load Game** and load the same slot.

> **Load the edited save before saving again.** The running match still has the old values. Saving it to the same slot first will overwrite your edits.

## What can I change?

| Control | What it does |
| --- | --- |
| Wood, food, gold and stone | Set each resource separately. Enter `0` to clear one. |
| **+100,000** | Adds 100,000 to each of the four pending totals. Blank fields start from the saved amounts. |
| **Housing capacity** | Sets total housing, including the spaces your units already use. |
| **Population limit** | Sets the maximum population for your player. Other players keep their limits. |
| **Set both to 500** | Fills in both population fields and leaves resources alone. |
| **Clear fields** | Discards pending entries. The saved file stays as it was. |

If you have **1,056 wood**, clicking **+100,000** once gives you **101,056** in the editor. Click it again and you’ll see **201,056**. The file changes only when you confirm the overwrite.

For population, the lower of the two limits applies. If you’re using 28 spaces, have housing for 350 and set the limit to 500, the preview shows **28 / 350** with **322 free**. Changing either field won’t create or remove units.

## ↩️ Undo an overwrite

With the same file still open, click **Undo overwrite** and confirm. Then reload the slot in the game.

Already closed the editor? Each overwrite leaves a timestamped `.bak` in **Stockpile backups** beside the selected save. Close the game, copy the backup into the save folder and rename the copy to a unique name such as `Recovered.aoe2spgame`. Leave the original backup in place. See [manual recovery instructions](README.txt) for details.

## Frequently Asked Questions (FAQ)

### Can I change a match while it’s running?

The editor reads and writes a saved game on disk. You’ll see the changes once you load the edited save. It doesn’t connect to the game or read your screen.

### Where are my saves?

Open File Explorer and paste `%USERPROFILE%\Games\Age of Empires 2 DE` into the address bar. Open your numbered profile folder, then `savegame`. Use **Choose save** if your files are somewhere else.

### Why did the editor open a different game?

At startup, the editor tries **Latest**. It looks for the newest manual save across the standard profiles and skips the usual autosaves. It can’t tell which slot you loaded in the game. If two saves share the latest timestamp, select the file yourself.

### What if I overwrite the same slot twice?

You’ll still have one playable slot. Each overwrite keeps a separate backup. **Undo overwrite** goes back one step in the current session. Use the timestamped backups for an earlier version.

### Why didn’t the numbers change when I clicked +100,000?

Check all four resource fields. If one entry is invalid or any result would exceed 1,000,000, all four stay as they were. You can still enter the totals individually.

### Which saves does v3.1 support?

The editor recognises the DE 9.4 save layout with one human player. Multiplayer saves are unsupported. If the game rewrites a file while you’re editing it, reopen it and check the totals again. If the file is locked, close the game before retrying.

Resources and housing accept values from 0 to 1,000,000. The population limit accepts 1 to 1,000,000. Both population fields take whole numbers. The game may enforce lower limits, and campaign or scenario scripts can change values after loading.

## Build from source

From the project folder, run these commands in PowerShell on 64-bit Windows with .NET Framework 4.8.

```powershell
.\Source\Build.cmd
.\AoE2SaveEditor.exe
```

The [build script](Source/Build.cmd) uses the .NET Framework C# compiler and writes the executable to the project folder. See [CONTRIBUTING.md](CONTRIBUTING.md) for a way to test changes on a disposable copy.

<details>
<summary>Verify the v3.1 download</summary>

Run this from the folder containing the downloaded ZIP.

```powershell
Get-FileHash .\AoE2DE-Save-Editor-v3.1.zip -Algorithm SHA256
```

Expected SHA-256

```text
062D6C4207011964E5E4A1CE6C34D132AE65CB4C564E3CF238713B37B7C9D8CA
```

</details>

## 🧪 Testing

I edited a save with v3.1, loaded it in Age of Empires II DE and confirmed the changes in-game. The test covered one save. Results can vary with game updates and scenario rules.

A separate test run on a synthetic save passed 99 overwrite checks and 22 interface checks. These covered repeated resource additions, independent population changes, backups and restoring the original file byte for byte.

## Contributing

[Report a bug or suggest an improvement](https://github.com/moneybags-nz/aoe2de-save-editor/issues) · [Contribution guide](CONTRIBUTING.md) · [MIT licence](LICENSE)

This is an unofficial project. No game files or saved matches are included.
