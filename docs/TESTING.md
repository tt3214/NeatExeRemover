# NeatExe Remover: testing record

Only results that were actually observed are recorded here.

## Environment
| | |
|---|---|
| OS | Windows 11 Home 26H2 (build 26300) |
| Date | 2026-12-28 |
| Rights | Standard (not elevated) process |

## Automated tests
`cd tests; dotnet run -c Release -- --live`: 87 passed, 0 failed (86 without `--live`).
- Run value matching (exact name and command; look-alikes, extra arguments, chained commands, relative paths rejected), temp name patterns, task folder filter and marker, size formatting, drive-root refusal, hash and size lookup.
- Every released exe under `releases/` is recognised by the embedded hash list.
- Scratch tree with injected folders, `HKCU\Software\WUH_TEST_Remover` and task folder `\WUH_TEST_Remover`: the scan finds exactly the expected items; forged and changed items are refused (including a Microsoft task path); a running tool's data and drives without a Recycle Bin are kept; matched items go to the Recycle Bin; unknown folders, look-alike files and other values and tasks survive; the test key, tasks and folders are removed afterwards. A few tiny test files remain in the Recycle Bin.
- `--live` scans the real locations only and prints counts. On the development PC (large Desktop with many build copies of the tools) the program search took about 95 seconds.

## Manual checks
- [x] Sample data renders in light and dark mode without clipped text or a horizontal scrollbar.
- [x] Release exe (sample data, started minimised): responding in 60 of 60 samples over 6 s, no CPU use once idle.
- [x] Release exe: Microsoft Defender found no threats.

## Not tested
- [ ] Clicking through the real window: Scan, Cancel, ticking rows and headings, the folder chooser, the confirmation, Remove selected, the summary and the manual-steps window were not operated (logic exercised through Core and Sys only).
- [ ] Removing real NeatExe items on a PC (only scratch items were removed).
- [ ] Administrator restart for a task created by an elevated process.
- [ ] Network, removable and OneDrive cloud-only files; very long paths.
- [ ] Windows 10, 32-bit Windows, high DPI, keyboard-only and screen reader use.
