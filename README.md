# ViVeTool-GUI-Revamped

Maintained by **David Dennison**. This is the feature-discovery edition, built from the verified `ViVeTool-GUI-OG` baseline. It is intentionally distinct from OG's conservative fixes and Remastered's compatibility/modernization experiments. See [VERSIONS.md](VERSIONS.md) for the differences and [CREDITS.md](CREDITS.md) for upstream attribution and license notes. Original authorship and license notices remain intact.

## Current Revamped features

- Right-click a feature row for feature information, known bundles or related IDs, dependency notes, and a Google search for `vivetool id <feature-id>`.
- Use **Ctrl+Shift+F** for typo-tolerant fuzzy search across the currently visible feature rows. It does not reset the grid's existing search.
- Open **Explain IDs and feature states** from the grid context menu for plain-language notes about ID 0, runtime states, and scanner categories.
- Rows whose names contain a documented acronym or naming prefix show a small clickable **Guide** badge. For ID 0 rows, feature details also show the matching clue as a cautious naming hint. See [FEATURE-NAMING-GUIDE.md](FEATURE-NAMING-GUIDE.md).

The relationship catalog in `ViVeTool-GUI/vivetool-gui/FeatureRelationships.json` is a small, local, build-scoped collection derived from the [Pureinfotech feature-code guide](https://pureinfotech.com/vivetool-codes-enable-features-windows-11/). The guide sometimes lists IDs together without saying which one depends on another, so the UI labels those as related sets or options. Only entries explicitly called prerequisites are labeled as prerequisite sets. A missing catalog entry does not prove that a feature has no dependency, and a listed relationship may not apply to every Windows build.

The app does not call AI services or fetch relationship data automatically. Google and the source guide open in the browser only when the user chooses those menu items.

The inherited automatic application-update check is disabled until the Revamped distribution has its own published and verified release feed. User-requested build-list and Velocity-list refreshes remain separate.

The naming badge uses the local, source-controlled `ViVeTool-GUI/vivetool-gui/FeatureNamingGuide.json` catalog. It does not infer an ID or feature behavior from a name clue.

## Feature scanner

The existing scanner form now supports a configurable scan root, the four Microsoft/NuGet/NVIDIA/CUDA server presets (Microsoft selected initially), and five additional server fields on the setup page. **Download Symbols** collects symbols and then starts the existing Mach2 scan workflow. **Scan Existing Symbols** regenerates a missing feature TXT directly from an existing PDB folder, using that same Mach2 integration and the selected image root. It does not require SymChk or download symbols again.

Collection uses one recursive SymChk process with buffered logs and limited UI updates. Stop or closing the application ends the operation. There is no pause, resume, persistent scan queue, or checkpoint system. Previously downloaded symbols remain cached. See [SYMBOL-SCANNER.md](SYMBOL-SCANNER.md) for usage and the separate CLI.

## Windows Velocity feature lists

The **Lists** button opens a picker for the community-maintained [windows-velocity-feature-lists repository](https://github.com/phantomofearth/windows-velocity-feature-lists). **Refresh** reads the latest `main` commit and discovers available channel, architecture, and build text files. **Load** downloads only the selected `.txt` file, validates its format, and passes it through the existing feature-grid loader. The download is pinned to the catalog commit so the selected entry cannot change between refresh and download.

Lists are cached under `%LOCALAPPDATA%\ViVeTool-GUI-Revamped\FeatureLists\Velocity\<commit>\`. No list contents are bundled with this application. The picker does not substitute a nearby build when an exact one is absent; users should choose a list matching their Windows channel and build. The upstream repository has no GitHub release package, so the picker reads its source tree directly.

## Planned next

- Enrich ambiguous feature names with Windows metadata or other local system information.
- Offer optional AI explanations with clear control over any outbound requests.

See [UPSTREAMS.md](UPSTREAMS.md) for source provenance and the inherited OG fixes.
