# ViVeTool repository versions

All three repositories are maintained by David Dennison and combine the same upstream projects: ViVe/ViVeTool, Mach2, and ViVeTool-GUI. Each is a separate source tree. A fix copied into one repository does not automatically update the others; compare the component revisions and binary hashes in each repository's `UPSTREAMS.md` before building or distributing.

| Repository | Intended use | What distinguishes it |
|---|---|---|
| **ViVeTool-GUI-OG** | Conservative, fixed distribution | Carries targeted bug fixes and only the small GUI changes needed for reliable use. It is the baseline for the other two repositories. |
| **ViVeTool-GUI-Revamped** | Feature-rich GUI distribution | Starts from the OG baseline and adds feature discovery: fuzzy search, feature details, relationship sets, naming-guide badges, broad feature categories, and on-demand Windows Velocity list updates. |
| **ViVeTool-Remastered** | Modernization and compatibility workbench | Carries the expanded GUI and configuration-option work, a .NET 11 ViVeTool CLI build path, and a refreshed native Mach2 build. Its GUI build path remains the original .NET Framework 4.8.1 project with bundled Telerik 2021.3 controls; the newer Telerik GUI experiment is not in its solution. |

The repository name is the release identity. Component names such as `ViVeTool`, `mach2`, and `ViVeTool GUI` remain unchanged where they identify upstream commands, projects, namespaces, or file formats. See [CREDITS.md](CREDITS.md) and [UPSTREAMS.md](UPSTREAMS.md) for attribution and exact source revisions.

## Binary distinction at this snapshot

The OG and Revamped trees currently carry the same x64 Mach2 executable (`5EDD5687...`). Remastered carries the newer x64 Mach2 build (`3A181D65...`) with matching x64 `msdia140.dll` (`E232FE7C...`) in its scanner package. The Remastered Mach2 build passes `--help`, but has not been rerun against the full symbol folder. The user-confirmed full-folder scan was with an earlier `C144A44B...` build, so that result does not validate the newer binary. Verify each repository's [UPSTREAMS.md](UPSTREAMS.md) before distribution.
