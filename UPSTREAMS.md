# Component provenance

This repository is a source snapshot assembled from three projects. The original component histories remain separate; this file records their source revisions and the local fixes carried into this combined repository.

| Component | Source | Base revision | Carried changes |
|---|---|---|---|
| ViVe | `https://github.com/davidldennison/ViVe` | `3f8c6a3425983412da1e8b26cd757c3aa17b3f25` | No local source edits in this snapshot. |
| mach2 | `https://github.com/riverar/mach2` | `e20cf4d5f232ecd368ed84a128005fcdec731ca2` | Scanner fixes in `src/scanner.cpp` and `src/subcommand_scan.cpp`, plus updated x64 `msdia140.dll`. The tested `mach2.exe` is SHA-256 `C144A44B8FF689887C191FEAA0367FF9A3A236E39EDD99242CF271DA44CC376E`. |
| ViVeTool-GUI | `https://github.com/davidldennison/ViVeTool-GUI` (same base tree as `PeterStrick/ViVeTool-GUI`) | `880ff2369575c0adc5d0752d9ec3104ad6095219` | GUI scaling/layout work, search-result preservation, group-15 reporting, and safer feature-row handling in `SetConfig`. The scanner project bundles the tested mach2 executable and matching x64 DIA DLL. |

## Runtime data source

- The GUI can fetch plain-text build lists from [phantomofearth/windows-velocity-feature-lists](https://github.com/phantomofearth/windows-velocity-feature-lists). It discovers the repository's current `main` tree on user refresh and downloads the selected file from that pinned commit.
- The catalog and list contents are not bundled. Selected files are cached under `%LOCALAPPDATA%\ViVeTool-GUI\FeatureLists\Velocity\<commit>\` and parsed by the existing GUI grid worker; no downloaded file is executed.
- The upstream tree had no `LICENSE` file or GitHub release asset when this integration was implemented (November 29, 2026). Keep the integration pull-based and do not redistribute or bundle upstream list contents unless the project's licensing terms are clarified.

## Scope

- The initial Revamped snapshot is based on OG commit `36824cb`.
- Revamped-only work is implemented in `ViVeTool-GUI/vivetool-gui/FeatureTools.vb` and `FeatureRelationships.json`; it adds a feature details view, status explanations, fuzzy search, and an explicit Google lookup.
- The relationship catalog is based on the Pureinfotech guide, last updated November 23, 2026 and reviewed November 29, 2026. It distinguishes explicit prerequisite sets from IDs merely listed together.
- The Velocity list picker is implemented in `VelocityFeatureLists.vb`; the existing Mach2 list source and feature parser remain available.
- `FEATURE-NAMING-GUIDE.md` and `FeatureNamingGuide.json` summarize repeated names in the Windows Velocity lists, link documented acronym expansions to Microsoft Learn, and catalog observed naming prefixes. Badge matches are maintained separately from the feature-relationship catalog and do not claim the exact feature behavior.
- Keep each component's license and build instructions with its source.
- No unified installer or release packaging is added in this source snapshot.

## Build evidence

- The GUI and ViVe solutions built successfully in Release configuration from the combined draft.
- The Revamped x64 Release GUI solution builds successfully with MSBuild 18.13.1 after reusing the local package cache from the OG checkout; the relationship JSON is copied alongside the GUI output.
- The included mach2 executable is byte-for-byte identical to the executable in `C:\vive\v1.7_PRE_RELEASE_HOTFIX\mach2\mach2.exe` and the successful build output from `H:\_working\vivetool-symbol-scan-diagnostic-20261129\mach2-source`.
- The successful mach2 MSBuild logs are under `C:\LOGS\MSBuild-Debug\`.
