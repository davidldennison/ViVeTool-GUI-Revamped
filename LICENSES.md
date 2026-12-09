# License map and redistribution notes

This is a combined source tree. It is not a relicensing of the upstream projects.

## GPLv3 components

The ViVe, Mach2, and ViVeTool-GUI component trees are distributed under the GNU General Public License, version 3. Their complete license texts remain with the corresponding source:

- [`ViVe/LICENSE`](ViVe/LICENSE)
- [`mach2/LICENSE`](mach2/LICENSE)
- [`ViVeTool-GUI/LICENSE`](ViVeTool-GUI/LICENSE)

David Dennison's modifications to those GPL-covered components are intended to remain under GPLv3 where the GPL applies. Preserve the component license files, copyright notices, and corresponding source when copying or redistributing those changes.

## Third-party dependencies and build cache

The GUI project references third-party packages listed in its project and package files. Those packages retain their own terms; see their included metadata and the links in [`CREDITS.md`](CREDITS.md).

The `ViVeTool-GUI/lib/RCWF/2021.3.1109.40/` directory contains vendor-supplied Telerik UI for WinForms assemblies and XML documentation used as a local build cache. This notice is attribution, not a license grant. Verify that your Telerik license permits retaining or redistributing those files before any external distribution or public release; otherwise remove the cache and restore the assemblies from a properly licensed Telerik installation.

The repository is therefore intentionally described as a mixed-license source distribution. Do not apply a single blanket license to files that are not covered by GPLv3 or their stated third-party terms.
