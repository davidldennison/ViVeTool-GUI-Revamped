# Component provenance

This repository is a source snapshot assembled from three projects. The original component histories remain separate; this file records their source revisions and the local fixes carried into this combined repository.

| Component | Source | Base revision | Carried changes |
|---|---|---|---|
| ViVe | `https://github.com/davidldennison/ViVe` | `3f8c6a3425983412da1e8b26cd757c3aa17b3f25` | No local source edits in this snapshot. |
| mach2 | `https://github.com/riverar/mach2` | `e20cf4d5f232ecd368ed84a128005fcdec731ca2` | Scanner fixes in `src/scanner.cpp` and `src/subcommand_scan.cpp`, plus updated x64 `msdia140.dll`. The tested `mach2.exe` is SHA-256 `C144A44B8FF689887C191FEAA0367FF9A3A236E39EDD99242CF271DA44CC376E`. |
| ViVeTool-GUI | `https://github.com/davidldennison/ViVeTool-GUI` (same base tree as `PeterStrick/ViVeTool-GUI`) | `880ff2369575c0adc5d0752d9ec3104ad6095219` | GUI scaling/layout work, search-result preservation, group-15 reporting, and safer feature-row handling in `SetConfig`. The scanner project bundles the tested mach2 executable and matching x64 DIA DLL. |

## Scope

- The initial Revamped snapshot is based on OG commit `36824cb`; no Revamped-only features have been implemented yet.
- The inherited baseline includes OG's fixes; new Revamped-only behavior should be kept distinct and documented here.
- Keep each component's license and build instructions with its source.
- No unified installer or release packaging is added in this source snapshot.

## Build evidence

- The GUI and ViVe solutions built successfully in Release configuration from the combined draft.
- The included mach2 executable is byte-for-byte identical to the executable in `C:\vive\v1.7_PRE_RELEASE_HOTFIX\mach2\mach2.exe` and the successful build output from `H:\_working\vivetool-symbol-scan-diagnostic-20261129\mach2-source`.
- The successful mach2 MSBuild logs are under `C:\LOGS\MSBuild-Debug\`.
