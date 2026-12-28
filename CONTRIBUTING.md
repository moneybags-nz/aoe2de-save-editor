# Contributing to AoE II DE Save Editor

If you’ve found a problem, a short set of steps that reproduces it is the most useful place to start. For an improvement, explain what you’re trying to do and what you’d expect to happen.

## 📝 Report a bug or suggest a change

Check [existing issues](https://github.com/moneybags-nz/aoe2de-save-editor/issues) first. If there’s no match, [open an issue](https://github.com/moneybags-nz/aoe2de-save-editor/issues/new).

For a bug, include as much of the following as you can.

- Windows version, game build and editor version.
- The type of single-player match and whether you used **Latest** or **Choose save**.
- Your starting totals, what you entered and which buttons you clicked.
- What you expected, what the editor showed and what you saw after loading the save.
- The exact error message, if there was one. Remove account names, profile numbers and full paths from messages and screenshots.

Please keep saves and backups off public issues and pull requests. An example with made-up values is fine.

For an improvement, describe a specific use case. For example, “I’d like to add 10,000 wood without changing the other resources, so I can try a different build order.”

## 🔧 Build a local copy

1. Fork the repository and clone your fork, or download the source and extract it to a folder.
2. Open PowerShell in the folder containing `Source` and `README.md`.
3. On 64-bit Windows with .NET Framework 4.8, run the build script.

```powershell
.\Source\Build.cmd
```

Check the output for compiler errors. A successful build creates `AoE2SaveEditor.exe` in the project folder. The script uses the Windows .NET Framework compiler and WPF assemblies.

| File | Where to look |
| --- | --- |
| [Editor.xaml](Source/Editor.xaml) | Window layout and control labels |
| [Editor.cs](Source/Editor.cs) | Button actions, previews and confirmation prompts |
| [Values.cs](Source/Values.cs) | Input validation and the conversion between free and total housing |
| [PlayerHint.cs](Source/PlayerHint.cs) | Save discovery and human player detection |
| [SaveWriter.cs](Source/SaveWriter.cs) | Verification, replacement, backups and undo |

## 🧪 Check your change

Use a disposable copy of a supported single-player save. Keep the original outside the test folder.

1. Create a folder called `AoE2EditorTest` under your Windows user folder. Copy a manual save into it and rename the copy to `Test.aoe2spgame`. Make sure file extensions are visible.
2. From the project folder, record the copy’s hash and start the editor.

   ```powershell
   $testSave = "$HOME\AoE2EditorTest\Test.aoe2spgame"
   $before = (Get-FileHash -LiteralPath $testSave -Algorithm SHA256).Hash
   .\AoE2SaveEditor.exe
   ```

3. The editor may open a real save on startup. Click **Choose save**, select the test copy and check the full path before confirming any overwrite.
4. With all four starting resource totals below 800,000, click **+100,000** twice. Check that all four resource fields increase by 200,000 and the population fields stay unchanged.
5. Click **Clear fields**. Enter a different housing capacity only. Check that the preview uses the lower of housing and population limit, and that the used count hasn’t changed.
6. Click **Overwrite save**, check the test path again and select **No**. Run the hash check in step 7. It should return `True`. Repeat and select **Yes**. Check that only housing changed and that the previous file is in `Stockpile backups`.
7. Click **Undo overwrite** with the same file open and confirm. In the same PowerShell session, run the check below. It should return `True`.

   ```powershell
   (Get-FileHash -LiteralPath $testSave -Algorithm SHA256).Hash -eq $before
   ```

If you change the save format or the way totals are written, also check that the game can load a separate test slot. State which checks you ran and which ones you couldn’t run.

## Open a pull request

Create a branch on your fork for one change. Keep the diff focused and update the [README](README.md) if the steps or limits change. Leave out saves, backups, locally compiled executables and replacement release archives.

Push your branch to your fork and [open a pull request](https://github.com/moneybags-nz/aoe2de-save-editor/compare) against `main`. Link the issue if there is one. Briefly explain the problem, your change and how you verified the result. For UI changes, include a screenshot with personal details removed.
