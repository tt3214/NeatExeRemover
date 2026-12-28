# What NeatExe tools leave on a PC

Built by searching the sources of every tool (`utilities/*/source`, tests not included) on 2026-12-28.
Paths are relative to `utilities/`. NeatExe Remover acts only on the items in part 1.
**When a tool gains a new write location, add it here and in `neatexe-remover/source/Core/Catalog.cs`.**
Rebuild the remover after any tool release: the list of program hashes is read from `releases/*/v*/release.json` at build time.

## 1. What the remover can remove

### Settings and data (`%LOCALAPPDATA%`)
| Folder | Contents | Source (file:line) |
|---|---|---|
| `WindowsUtilityHub\ApiRequestTester` | `history.json`, `saved.json` (+ `.tmp`); may contain tokens or passwords | `api-request-tester/source/Core/Storage.cs:27,31-32,136` |
| `WindowsUtilityHub\DnsSwitcher` | `previous-<adapter id>.txt` (+ `.tmp`) | `dns-switcher/source/Sys/FileBackupStore.cs:14,20,27` |
| `WindowsUtilityHub\DownloadFolderWatcher` | `settings.txt`, `moves.log` | `download-folder-watcher/source/Core/Settings.cs:16,48`, `Core/Sorter.cs:84`, `UI/MainForm.cs:43,50` |
| `WindowsUtilityHub\EnvVarManager\backups` | undo files of changed variables | `env-var-manager/source/Sys/ChangeService.cs:20,45` |
| `WindowsUtilityHub\FileOrganizer` | `rules.txt`, `undo-last.csv` | `file-organizer/source/Core/AppData.cs:8-10`, `Core/TypeRules.cs:127`, `Core/Mover.cs:32` |
| `WindowsUtilityHub\GitBackup` | `settings.txt`, `backup-log.txt` | `git-backup/source/Core/Settings.cs:56,73`, `Core/UnattendedRun.cs:23` |
| `WindowsUtilityHub\IpSwitcher` | `profiles.xml`, `undo.xml`, `profiles.xml.bad` | `ip-switcher/source/Sys/DataStore.cs:18-23,62,116` |
| `WindowsUtilityHub\WindowLayoutSaver` | `settings.txt`, `layouts\*` | `window-layout-saver/source/Core/LayoutStore.cs:19,87`, `Core/Settings.cs:9,20` |
| `NeatExe\ClipboardManager` | `settings.txt`, `history.dat` (encrypted) | `clipboard-manager/source/Core/Settings.cs:16`, `Core/HistoryStore.cs:60`, `UI/MainForm.cs:65-66` |

The parents `WindowsUtilityHub` and `NeatExe` are removed only when empty. Other folders inside them are never touched.

### `%TEMP%` (normally deleted by the tool itself, except the HTML report)
| Name | Source |
|---|---|
| `WUH-BatteryHealth-<32 hex>\` | `battery-health/source/Sys/PowerCfg.cs:20` |
| `WUH-battery-report.html` (kept on purpose for the browser) | `battery-health/source/Sys/PowerCfg.cs:41` |
| `WUH_StartupDelay_<32 hex>.xml` | `startup-delay-manager/source/Sys/Scheduler.cs:48` |
| `WUH_GitBackup_<32 hex>\` | `git-backup/source/Core/BackupService.cs:125` |

### Starts with Windows
| `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` value | Command | Source |
|---|---|---|
| `WindowsUtilityHub.DownloadFolderWatcher` | `"<full path>\DownloadFolderWatcher.exe" --minimized` | `download-folder-watcher/source/Core/Settings.cs:84,86,101` |

Name and command must both match. A renamed copy of the program is deliberately not matched. No tool writes its own values under HKLM.

### Scheduled tasks
| Folder | Marker in the task description | Source |
|---|---|---|
| `\WindowsUtilityHub\StartupDelay\` | `WUH-StartupDelay=1` | `startup-delay-manager/source/Core/TaskXml.cs:40-41`, `Sys/Scheduler.cs:52` |

Removing such a task does **not** turn the original startup entry back on. Tasks made while running as administrator may need administrator rights to remove.

### Files next to a program
| File | Source |
|---|---|
| `WiFiConnect.settings` (+ `.tmp`) next to `WiFiConnect.exe`, first line `# WiFiConnect-Settings` | `wifi-connect/source/Core/SettingsFile.cs:26,57`, `UI/MainForm.cs:619` |

### The programs
Any `.exe` whose SHA-256 equals a released NeatExe program, searched only in Downloads, Desktop, Documents and one folder you pick. Off by default.

## 2. Changes that removing cannot undo (not touched)
| Tool | Change (source) | Undo by hand |
|---|---|---|
| DNS Switcher | adapter DNS via netsh (`dns-switcher/source/Sys/ProcessCommandRunner.cs:14`) | Restore previous in the tool **before** removing its data, or Settings > Network & internet > connection > DNS server assignment > Edit > Automatic (DHCP) |
| IP Switcher | adapter address via netsh (`ip-switcher/source/Sys/NetshApplier.cs:23`) | Undo in the tool before removing, or IP assignment > Edit > Automatic (DHCP) |
| Startup Manager | StartupApproved values (`startup-manager/source/Sys/StartupWriter.cs:23`) | Task Manager > Startup apps |
| Startup Delay Manager | turns the original entry off (`startup-delay-manager/source/Sys/StartupWriter.cs:23`) | Undo delay in the tool, or Task Manager > Startup apps |
| Environment Variable Manager | user and system variables (`env-var-manager/source/Sys/EnvStore.cs:59,74`) | Undo in the tool before removing backups, or Edit the system environment variables |
| Wi-Fi Connect, Wi-Fi Profile Manager | saved Wi-Fi networks (`wifi-connect/source/Wlan/WlanClient.cs:238`, `wifi-profile-manager/source/Wlan/WlanProfiles.cs:135`) | Settings > Network & internet > Wi-Fi > Manage known networks |
| Network Reset Tool | winsock and TCP/IP reset (`network-reset/source/Core/ResetPlan.cs:72,79`) | Cannot be reverted; set custom network settings up again |
| System Restore Manager | restore points (`system-restore-manager/source/Sys/WmiReader.cs:61`) | System Properties > System Protection > Configure |
| File Extension Changer, Bulk Renamer | renamed files | Undo / undo log in the tool while open, or rename back |
| File Organizer, Screenshot Organizer, Download Folder Watcher | moved files | Undo in the tool before removing its data, or move back |
| Metadata Cleaner | cleaned files | Use the originals if kept |
| Duplicate Finder, Empty Folder Finder | items in the Recycle Bin | Restore from the Recycle Bin |
| Git Backup Tool | backups in the chosen folder; a Task Scheduler task you made yourself for `--run` (`git-backup/source/Program.cs:14`) | Keep or delete the files; delete the task in Task Scheduler |

## 3. Not removed on purpose
- Files you saved with Save or Export (reports, CSV, images, recordings, Wi-Fi exports).
- Runtime-only objects (mutexes, the Clipboard Manager hotkey): they end with the program.
- What Windows records about any program (Prefetch, recent apps, `%LOCALAPPDATA%\Microsoft\CLR_v4.0\UsageLogs`, SmartScreen).
- NeatExeRemover.exe itself: delete it yourself.
