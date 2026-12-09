# Credits and notices

## ViVeTool-GUI-Revamped

ViVeTool-GUI-Revamped is maintained by **David Dennison**. It is a downstream combination and modification of the projects below, not an official release of any upstream project. David's work covers the combined distribution, documented fixes, GUI improvements, feature-discovery work, scanner changes, and build integration recorded in [UPSTREAMS.md](UPSTREAMS.md). This maintainer credit does not replace or remove the original authors' rights or notices.

## Upstream projects

| Component | Credit and source | License / notice |
|---|---|---|
| ViVe and ViVeTool | [thebookisclosed/ViVe](https://github.com/thebookisclosed/ViVe), with this tree sourced from [davidldennison/ViVe](https://github.com/davidldennison/ViVe) | See [`ViVe/LICENSE`](ViVe/LICENSE) and the component's source headers. |
| Mach2 | Rafael Rivera and contributors, [riverar/mach2](https://github.com/riverar/mach2) | GNU GPL v3; see [`mach2/LICENSE`](mach2/LICENSE). Local scanner changes are documented in `mach2/README.md` and `UPSTREAMS.md`. |
| ViVeTool GUI | Peter Strick / Peters Software Solutions, [PeterStrick/ViVeTool-GUI](https://github.com/PeterStrick/ViVeTool-GUI) | GNU GPL v3; see [`ViVeTool-GUI/LICENSE`](ViVeTool-GUI/LICENSE). The GUI in this repository includes downstream modifications. |

## Other project and data credits

- [Windows Velocity Feature Lists](https://github.com/phantomofearth/windows-velocity-feature-lists), maintained by phantomofearth. The GUI can retrieve selected list files on demand; this repository does not bundle that repository's list contents.
- [Pureinfotech's ViVeTool feature codes guide](https://pureinfotech.com/vivetool-codes-enable-features-windows-11/), used as one source for the local feature relationship catalog. The catalog distinguishes stated prerequisites from IDs that are merely grouped together by the source.
- [Icons8](https://icons8.com/), for icon assets attributed by the original GUI project.
- [AutoUpdater.NET](https://github.com/ravibpatel/AutoUpdater.NET), [CrashReporter.NET](https://github.com/ravibpatel/CrashReporter.NET), [Newtonsoft.Json](https://www.newtonsoft.com/json), and [Microsoft Edge WebView2](https://developer.microsoft.com/microsoft-edge/webview2/), declared in the GUI project/package files. The inherited auto-update feed is disabled in these downstream builds; third-party notices and license terms remain with their packages.
- Telerik UI for WinForms 2021.3.1109.40 is present in the GUI's library cache. Keep the vendor-supplied files and notices intact; this attribution is not a license grant.

## License handling

The ViVe, Mach2, and GUI components retain their separate license files. Preserve those files, source notices, and corresponding source when redistributing modified binaries, and review each component's applicable license. Third-party libraries and data sources have their own terms; see their included notices and the source links above. No original copyright or license text has been replaced by the maintainer credit.

For exact commits, file hashes, and the scope of local changes, see [UPSTREAMS.md](UPSTREAMS.md). For the distinction between OG, Revamped, and Remastered, see [VERSIONS.md](VERSIONS.md).
