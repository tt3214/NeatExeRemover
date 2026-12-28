# NeatExe Remover

Free portable Windows tool that finds what the NeatExe tools left on your PC and removes the items you choose: settings folders, temporary files, the "start with Windows" entry, Startup Delay Manager's tasks and, if you ask, the programs themselves.

- Scanning only looks. Nothing is removed until you tick items and confirm.
- Files and folders go to the Recycle Bin. Run values and tasks are deleted after being checked again.
- Only an exact, documented list is touched: see [docs/LEFTOVERS.md](docs/LEFTOVERS.md), which also explains how to undo system changes by hand.
- No installer, no network access. Needs Windows 10 1903+ or Windows 11 (.NET Framework 4.8).

## Build and test
```powershell
cd tests; dotnet run -c Release                 # scratch files, HKCU\Software\WUH_TEST_Remover, task folder \WUH_TEST_Remover
dotnet run -c Release -- --live                 # also scans the real locations (never removes)
powershell -File tools/Build-Release.ps1 -Utility neatexe-remover -Force   # from the repo root
```
Rebuild this tool after any other tool is released, so its program hashes stay current.
`WUH_SAMPLE=1` shows made-up findings for screenshots.

## Download and verify
- Download `NeatExeRemover.exe` and `SHA256.txt` from the [latest release](https://github.com/tt3214/NeatExeRemover/releases/latest).
- Check the file before running it: `(Get-FileHash .\NeatExeRemover.exe -Algorithm SHA256).Hash` must equal the value in `SHA256.txt`.
- Or build it yourself from this source with the .NET SDK: `dotnet build source -c Release`, and run the tests with `dotnet run -c Release --project tests`.
- The exe is not code-signed yet, so Windows SmartScreen may warn on first run.

## Repository layout
- `source/`: the app. `tests/`: dependency-free test runner. `docs/`: testing notes. `assets/`: icon and screenshots.
- `shared/`: the window, theme and button code that every NeatExe tool compiles into its exe (an identical copy is in each tool's repository).

## More free Windows tools
Part of **[NeatExe](https://neatexe.com)**, a collection of free, portable Windows tools. See the [full list of tools](https://github.com/tt3214/windows-utility-hub), each open source with checksummed releases.

Tool page with download and checksum: https://neatexe.com/tools/neatexe-remover

## Licence
[MIT](LICENSE).
