# Windows Feature Name Clues

Maintained by **David Dennison** for ViVeTool-GUI-Revamped. The source history and references below describe how the guide was assembled; this is a naming aid, not a substitute for upstream feature documentation. See [CREDITS.md](CREDITS.md) for attribution.

This guide is a fallback for reading a feature's **name**, especially when the symbol scanner reports Feature ID `0`. It offers clues about terminology and likely component areas. It does not identify a feature's exact behavior, state, prerequisites, or a valid ViVeTool ID.

## How this guide was assembled

The naming audit examined all 168 full `.txt` feature-list snapshots added to the upstream [Windows Velocity Feature Lists](https://github.com/phantomofearth/windows-velocity-feature-lists) history from **December 18, 2024 through November 26, 2026**, newest snapshot first. It also parsed the patch files in the same history, since they record names added or removed between builds. The latest audited upstream commit was [`887f603`](https://github.com/phantomofearth/windows-velocity-feature-lists/tree/887f6033eb94583b2521d39ce750b4b6bb30955f). The repository README describes these as feature dumps and says its file layout follows Mach2 for familiarity; it does not define a formal feature-name grammar.

The full snapshots contained 24,638 distinct names. The patch files were also inspected; 15 names appeared only in patch deltas and not in any full snapshot, mostly numeric labels. Counts below are repeated appearances across build snapshots, not independent features. A feature that persists across 100 builds contributes 100 appearances. The count helps show that a naming clue recurs; it does not make the interpretation more certain.

## Documented acronym clues

| Name token | Documented expansion | What the name can suggest | Evidence in the audited lists |
|---|---|---|---|
| `CBS` | Component-Based Servicing | Windows component servicing, update installation, or component-store work. | 58 distinct names, appearing 1,352 times across 157 of 168 snapshots. [Microsoft: servicing stack and CBS](https://learn.microsoft.com/en-us/windows/deployment/update/servicing-stack-updates) |
| `MDM` | Mobile Device Management | Device enrollment, policy, configuration, or management behavior. | 16 names, 785 appearances, 166 snapshots. [Microsoft: MDM device update management](https://learn.microsoft.com/en-us/windows/client-management/device-update-management) |
| `OOBE` | Out-of-Box Experience | First-run setup, provisioning, or setup screens. | 25 names, 2,445 appearances, 164 snapshots. [Microsoft: customize OOBE](https://learn.microsoft.com/en-us/windows-hardware/customize/desktop/customize-oobe-in-windows-11) |
| `UAC` | User Account Control | Elevation prompts, consent, or administrator-privilege behavior. | 8 names, 383 appearances, 167 snapshots. [Microsoft: User Account Control](https://learn.microsoft.com/en-us/windows/security/application-security/application-control/user-account-control/) |
| `WNS` | Windows Notification Services | Push notifications or notification delivery. | 10 names, 398 appearances, 167 snapshots. [Microsoft: push notification support for device management](https://learn.microsoft.com/en-us/windows/client-management/push-notification-windows-mdm) |
| `DXGI` | DirectX Graphics Infrastructure | Graphics adapters, presentation, buffers, or display paths. | 54 names, 2,827 appearances, all 168 snapshots. [Microsoft: DXGI](https://learn.microsoft.com/en-us/windows/win32/direct3ddxgi/dx-graphics-dxgi) |
| `AMSI` | Antimalware Scan Interface | Script or content scanning integration with antimalware products. | 2 names, 166 appearances, 166 snapshots. [Microsoft: AMSI](https://learn.microsoft.com/en-us/windows/win32/amsi/antimalware-scan-interface-portal) |
| `DWM` | Desktop Window Manager | Desktop composition, window presentation, or related visual behavior. | 14 names, 398 appearances, 161 snapshots. [Microsoft: Desktop Window Manager](https://learn.microsoft.com/en-us/windows/win32/dwm/dwm-overview) |
| `LSA` | Local Security Authority | Authentication, sign-in, credentials, or related security behavior. | 4 names, 200 appearances, all 168 snapshots. [Microsoft: LSA protection](https://learn.microsoft.com/en-us/windows/security/identity-protection/lsa-protection) |
| `ETW` | Event Tracing for Windows | Tracing, event collection, or diagnostic instrumentation. | 7 names, 69 appearances, 48 snapshots. [Microsoft: About Event Tracing](https://learn.microsoft.com/en-us/windows/win32/etw/about-event-tracing) |
| `MSRC` | Microsoft Security Response Center | The prefix is used in many symbolic names, often followed by digits. The list does not establish that those digits are a public MSRC case number or that a specific feature is a security fix. | 2,292 distinct names, 63,499 appearances, 167 snapshots. [Microsoft: security incident management](https://learn.microsoft.com/en-us/compliance/assurance/assurance-security-incident-management) |

The app shows a small **Guide** badge when a row name matches a cataloged acronym or naming prefix. Click the badge to open this guide. A badge means “this name contains a documented clue,” not “the feature is understood.” The catalog includes acronym entries in the table above and the observed prefixes `Servicing_`, `Enable_`, `Disable_`, and `Fix_` below.

## Repeated naming patterns

- **`Servicing_` prefix:** Appeared 101,898 times across the snapshots in 3,437 distinct names. It usually frames the following name as servicing or update-maintenance work. The text after it often names an area and a fix, for example `Servicing_CBSRestartHandling` or `Servicing_DWMCrashesInBamoPrincipalImplLoop`. This is a broad label, not proof that the behavior belongs to CBS.
- **Component token plus a behavior phrase:** Names often combine an acronym with readable CamelCase words, such as `MDMDiagnosticsTool_FlattenOutputFile`, `ScriptingEngines_AMSI`, or `WNSPushNotificationPayload`. The remaining words are clues, but can be internal shorthand.
- **Action words:** `Enable_`, `Disable_`, and `Fix_` occurred 83, 35, and 45 times respectively. They are much less common than names beginning with a component or scenario. These verbs describe the apparent intent, not whether the item is safe or currently active.
- **Numeric suffixes and `MSRC` numbers:** Underscore-number suffixes and `MSRC`-number names recur. The dumps do not document a universal mapping from those numbers to bug IDs, work items, feature IDs, or public cases. Treat them as opaque labels unless an independent source confirms them.
- **Version markers:** Suffixes such as `_V2` distinguish variants, but do not explain how the variant behaves or whether it supersedes another name.
- **Names can persist across builds:** Repetition shows that a symbol name was present in multiple dumps. It does not show that the feature stayed enabled, remained compatible, or kept the same implementation.

## Unresolved acronyms and shorthand

The lists contain many other all-caps tokens and project-specific names. This guide intentionally does not expand them unless an authoritative source supports the expansion and the feature-name context makes the match useful. In particular, an acronym can have several Windows meanings; a plausible expansion is not enough to label it.

If a name has no **Guide** badge, use the full feature name as a search phrase and compare results against the exact Windows build. Do not infer behavior from a numeric ID suffix or enable a feature just because its name sounds familiar.

## Keeping the guide current

When updating this guide:

1. Refresh the upstream list catalog and inspect the newest full list and its patch, then work backward through the two-year window.
2. Record a repository commit and date range. Count distinct names separately from repeated appearances across build snapshots.
3. Add an acronym expansion only when an authoritative source supports it. Keep uncertain meanings in the unresolved section without a badge match.
4. For each cataloged acronym or naming prefix, update both this document and `ViVeTool-GUI/vivetool-gui/FeatureNamingGuide.json`. The JSON match pattern must target the acronym as a name token or documented prefix, not an arbitrary substring.
5. Recheck the pattern against representative feature names and verify that the link opens the copied guide next to the application.

## Sources

- Upstream feature dumps and history: [windows-velocity-feature-lists](https://github.com/phantomofearth/windows-velocity-feature-lists)
- The upstream [README](https://github.com/phantomofearth/windows-velocity-feature-lists/blob/887f6033eb94583b2521d39ce750b4b6bb30955f/README.md) describes the dumps and notes that the folder structure follows Mach2 for familiarity.
- Acronym expansions above link to Microsoft Learn documentation. The interpretations of the surrounding feature names are cautious inferences from the names and their repeated use in the dumps.
