# Revamped feature scanner

This extends the existing Windows Forms/Telerik scanner in Revamped. The GUI still targets .NET Framework 4.8 and uses the bundled Telerik components.

## Regenerate a missing feature list

1. Open the feature scanner from ViVeTool GUI.
2. Set **Symbols folder** to the PDB folder you already have.
3. Set **Scan root** to the matching executable-image tree (normally `C:\`).
4. Choose **Scan Existing Symbols**.

This skips SymChk entirely. It uses the same bundled Mach2 executable, scanner working directory, image matching, `-u -s` options, output validation, and Done page as the scan after a download. Mach2 writes `<current-Windows-build>.txt` inside the selected symbols folder. No new symbols folder or download is required. The PDBs and matching images available determine the results; an arbitrary existing folder may not contain everything needed.

## Download, then scan

Choose the scan root, `symchk.exe`, symbols folder, and desired servers, then select **Download Symbols**. Microsoft alone is selected initially; **Select all four** selects Microsoft, NuGet, NVIDIA driver, and CUDA Toolkit symbols. Five optional fields accept additional server URLs or complete `srv*`/`symsrv*` paths. Saved choices are restored on later launches.

One recursive SymChk process checks each selected symbol-path entry (`/se`), uses `<symbols folder>\Cache`, and retains the original `/oc` flat PDB output layout. Successful collection then enters the same Mach2 routine as **Scan Existing Symbols**. Missing public symbols are normal; incomplete SymChk execution without a summary is reported instead of treated as completion.

Detailed collector output goes to `<symbols folder>\Logs`. The GUI receives occasional status updates instead of every output line, and no extra folder-statistics traversal runs alongside Mach2.

**Stop Download** ends collection; closing the scanner also stops its active child process. Downloaded files remain in place. A new collection traverses the root again and can reuse cached symbols. There are no pause/resume controls or scan-progress checkpoint files. Server/root preferences are settings only.

## Collection CLI

The solution also builds `ViVeTool-GUI\SymbolScanCli\bin\x64\Release\ViVeTool.Revamped.SymbolScan.exe`. Run `--help` for options. No arguments displays help and does not start collection.

From an elevated PowerShell, this command requests the full recursive collection:

```powershell
& '.\ViVeTool-GUI\SymbolScanCli\bin\x64\Release\ViVeTool.Revamped.SymbolScan.exe' --root C:\ --output F:\Symbols-FULL --all-default-servers
```

Add `--symchk <path>` to override the installed SDK path, and repeat `--server <URL-or-path>` for extra servers. Without `--all-default-servers`, Microsoft is the default. Ctrl+C stops the child process and exits with code 130. Otherwise the CLI preserves SymChk's exit code, including nonzero results for missing symbols.

The CLI collects symbols only. Use the GUI's **Scan Existing Symbols** afterward to generate the feature TXT through the scanner's Mach2 integration.

## Build

Build `ViVeTool-GUI\ViVeTool_GUI.sln` using full Visual Studio MSBuild, `Release|x64`, and `/p:ResolveNuGetPackages=false`. The solution includes the GUI, existing scanner, and collection CLI. This change does not add a disassembler or a missing-image download service.
