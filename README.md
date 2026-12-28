# Age of Empires II DE Save Editor

An unofficial Windows editor for Age of Empires II: Definitive Edition single-player saves. Change wood, food, gold, stone, housing capacity and population limit for the human player.

**[Download AoE2DE-Save-Editor-v3.1.zip](https://github.com/moneybags-nz/aoe2de-save-editor/raw/refs/heads/main/downloads/AoE2DE-Save-Editor-v3.1.zip)**

Requires 64-bit Windows and .NET Framework 4.8. The ZIP includes the unsigned executable, source code and instructions.

## Edit a save

1. Save your game to a manual slot. Extract the ZIP and run `AoE2SaveEditor.exe`.
2. Click **Choose save** to open a `.aoe2spgame` file, or **Latest** to find the newest manual save. Check the filename, player number and timestamp.
3. Enter totals under **Set to**. Leave a field blank to keep its saved value. Each click of **+100,000** adds that amount to all four resources, starting from any values already entered. Population fields stay unchanged.
4. Click **Overwrite save**, review the changes and confirm. Wait for verification.
5. In the game, use **Load Game** to reload the same slot. Saving your previous session to that slot first will replace your edits.

**Housing capacity** sets total housing. **Population limit** sets the player's maximum. The lower value determines available space. Existing units stay unchanged.

## Backups and compatibility

Each overwrite keeps the previous file in the `Stockpile backups` folder beside the save. Use **Undo overwrite** in the same editing session, or follow the [manual recovery instructions](README.txt).

The editor recognises the DE 9.4 save layout with one human player. File edits and undo were tested on temporary saves. In-game loading and scenario-specific limits remain unverified.

## Build from source

On Windows, run [Source/Build.cmd](Source/Build.cmd) from the extracted project. It uses the .NET Framework compiler and writes `AoE2SaveEditor.exe` to the project root.

## Verify the download

In PowerShell, run `Get-FileHash .\AoE2DE-Save-Editor-v3.1.zip -Algorithm SHA256`. The expected SHA-256 is `062D6C4207011964E5E4A1CE6C34D132AE65CB4C564E3CF238713B37B7C9D8CA`.

[MIT licence](LICENSE)
