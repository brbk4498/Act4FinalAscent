# Safe removal

Slay the Spire 2 is by Mega Crit. Final Ascent and the custom Architect fight are by kphxgames and the original contributors. This fork's removal helper prepares saves for removing this mod; it cannot make a custom Act 4 run playable without its code.

1. Close Slay the Spire 2. If subscribed to the Workshop version, unsubscribe separately so it cannot replace the removed local copy.
2. Open PowerShell in the source checkout. Run `.\build_current.ps1` to build the removal helper, then preview:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\tools\Uninstall-Act4FinalAscent.ps1
   ```

3. Review the affected file list. To back up and prepare saves, then archive the local mod folder:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\tools\Uninstall-Act4FinalAscent.ps1 -Apply -ArchiveLocalMod -ModDir 'C:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\Act4FinalAscent'
   ```

The helper requires the .NET 9 runtime. Without `-Apply`, no files are changed. Use `-SaveRoot` to select another save tree and `-BackupRoot` to choose a new, nonexistent backup directory outside the save tree and mod folder.

All affected originals are copied and SHA-256 verified before any save is changed. The default recovery folder is `%APPDATA%\SlayTheSpire2-removal-backups\FinalAscent-<timestamp>-<unique-id>`. Keep this backup and its `RESTORE.txt`.

Only exact Final Ascent model records are removed from recognized profile progress files. Native Architect records, scores, other mods, and unknown fields are preserved. Active runs and history containing Final Ascent models, including recovery copies, are archived outside the game's loading paths. Ordinary runs and history remain unchanged. Mod sidecar files are left alone because vanilla does not load them as models.

The tool stops before writing if recognized saves are malformed, a planned file has changed, or the game is running. On an operation failure it attempts to restore files already changed; the verified originals remain available for manual recovery. This has fixture coverage, but an actual post-removal game launch has not been tested.

To restore: close the game, reinstall the matching mod version (or move `mod\Act4FinalAscent` back into the game's `mods` folder), then copy the files under the backup's `original` folder to the matching paths under the save root listed in `RESTORE.txt`. Restoring old progress also restores its older scores and unlock state, so keep any newer saves before restoring.

Deleting only the DLL/folder during a mod-dependent run is not the supported removal procedure. Use the helper first, or finish/abandon those runs and retain a save backup.
