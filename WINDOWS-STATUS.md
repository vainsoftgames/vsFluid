# Windows implementation status

Recorded against the supplied Apple 0.22.0 / Mac 39 / iOS 45 handoff. No original parity checklist row is marked complete: each covers more behavior than this preview implements.

## Verification on this machine

- Windows reported by .NET: 10.0.26300, x64; .NET SDK 9.0.314, Desktop Runtime 9.0.16.
- Installed WebView2 Runtime registry version: 159.0.4402.78.
- Normal SDK package restore: **blocked** by denied access to user NuGet configuration. HTTPS package retrieval also failed during TLS initialization.
- Alternate local compilation: **succeeded** against existing Visual Studio WebView2 SDK 1.0.2903.40 and real .NET 9 desktop reference assemblies. Compiler emitted CS1701 for that SDK's older PresentationFramework reference.
- Native `artifacts/app/vsFluid.exe`: **launched**, created `Start Page — vsFluid`, and **closed on a normal close request**. No test browser instance was left running.
- Core checks: **37 passed**, compiled with the installed Roslyn compiler without package restore. Coverage: routing, all five engines, credentials/unsafe schemes/ports, typed MCP fields and limits, JSON-RPC IDs, bounded transport, immutable review decisions and accepted-only exports.
- Native desktop/MCP harness: **12 passed**. Initial Start Page and additional blank tabs allocate no WebView; access starts off; light/dark rendering and task window creation work; real current-user pipe initialization and ten-tool discovery work; malformed arguments and unsupported script requests fail; first tool use opens consent; cancellation dismisses it without creating agent pages.
- Full desktop harness: the above passed, then **failed at real WebView2 navigation/snapshot** because the browser process stopped. Browser navigation, cookie isolation, page inspection and capture are **not verified**. A native failure state and manual Retry are implemented. The root cause of the engine crash is not established.
- Build/test PowerShell scripts: parsed successfully. Execution is blocked here by the machine's signing policy; equivalent compiler commands were used directly. No policy or permissions were changed.

Evidence in ignored development output:

- `artifacts/local-sdk/desktop-checks.txt`: latest native-only checks.
- `artifacts/local-sdk/desktop-checks-with-engine.txt`: full-run failure.
- `artifacts/local-sdk/windows-start-light.png` and `windows-start-dark.png`: rendered WPF surfaces inspected against the supplied Mac reference. These do not verify OS chrome, accessibility, native DPI behavior or WebView composition.

## Parity tracking

| Area | Current implementation | Still required |
|---|---|---|
| B01–B03 | Native/lazy Start Page, routing tests, browsing source and error recovery | Real navigation and redirect tests, exact focus/find/loading behavior, high contrast |
| B04–B05 | Separate windows and tab selections, tab search, basic shortcuts | Move live tabs, modifier clicks, close-last preference, exact overflow/shortcut parity |
| B06–B08 | Local bookmarks, appearance and search preferences | History/completion, reopen parity, site icons, complete preference surface |
| B09–B14 | Personal engine permission prompt, blocked agent permissions/downloads/pop-ups | Media/fullscreen, transfer UI, attention decisions, vault/passkeys and platform integration |
| T01 | Adapted offline demo, review model and accepted-only HTML export | Original 14-layer Studio, timed progress, individual-result workflow, exact visuals |
| T02–T11 | Demo contributors only; no paid calls | Saved profiles, provider execution, workspace composer, coordination, Nova, budgets |
| L01–L05 | Not implemented | Voice, image sharing, control, pacing and dictation |
| M01–M04 | Ten-tool subset, schema validation and read-only inspection/capture source | Live engine verification, actions, transfers, full-page/node images and capture workflows |
| M05–M11 | Not implemented beyond basic browsing | Video, tasks, messages, team claims, extended inspection and diagnostics |
| M12–M13 | Local helper, private pipe sessions, initialize/ping/catalog/calls | Profile/team flags, protocol fuzzing, real client sessions, full lifecycle parity |
| M14–M15 | No HTTP listener | Optional network transport, persistent protected credentials and LAN discovery |
| M16–M18 | Native consent, off-state revocation, cancellation and private InPrivate profiles | Grants after explicit approval, cookie isolation under real engine, cleanup, resume, action reviews |
| N01–N07 | Not implemented | Nearby transport and actual Windows↔Apple device interoperability |
| R01–R05 | Rendered native Start Page, local compilation and bounded checks | OS/DPI/accessibility checks, signed packaging, complete restore tests, benchmarks and release sign-off |

## Implementation choices

WPF hosts the native Start Page and offline demo; WebView2 is created only for a loaded website. This avoids bundling Chromium and avoids engine cost for blank tabs, but does not establish a RAM advantage for loaded pages. Personal browsing uses the Personal environment; each MCP connection uses a distinct InPrivate profile in the Agents environment. No general debugging endpoint is exposed; read-only CDP calls are internal to the native host.

The local helper serves private workspaces only. The catalog exposes ten supported tool names and explicitly describes screenshot and snapshot limitations; the supplied reference schemas remain intact. Script evaluation and action tools cannot be invoked. Captures require selected, unchanged agent pages. Standard input is bounded to 1 MiB per request; each connection queues at most four pending requests, and the listener permits at most eight clients.

No Apple implementation archive was supplied. Only the Markdown guides, JSON fixtures and screenshot references were read, so source-level behavior comparisons and cross-device compatibility remain open.

## Screenshot alignment · December 26

Updated the Windows Start Page against the supplied dark Mac screenshot: pale shortcut tiles with local vector artwork, wider shortcut spacing, a structured Agent Tasks capsule with people icon and Windows shortcut keycap, search icons, rounded toolbar controls and a real FluidMark in tabs. New profiles default to dark appearance; existing appearance preferences remain respected. Live is visibly disabled with an explanatory tooltip because voice is not implemented. Windows caption controls remain platform-specific; the Mac screen-sharing notification is not part of the browser design.

The currently running build was locked, so the updated executable is staged at `artifacts/preview/vsFluid.exe`. Source changes also apply to subsequent normal builds. Native-only checks were rerun; browser-engine verification remains subject to the previously recorded crash.

## Launch and icon follow-up

Added the supplied FluidMark as a seven-size Windows ICO, embedded it in the managed assembly, copied its native icon resources into the executable app host, and assigned the window/taskbar icon. Both normal project builds and the local SDK build path now include these resources. The MCP catalog is embedded so startup no longer depends on a loose JSON file. Invalid/null saved search preferences are sanitized; startup failures display a native message instead of disappearing silently.

Rebuilt both `artifacts/app/vsFluid.exe` and `artifacts/preview/vsFluid.exe`. Direct executable launch was verified with a workspace test profile, including a working directory outside the application directory. Native-only desktop checks passed again. Windows successfully extracted the executable icon (`artifacts/local-sdk/exe-icon.png`). The user-reported launch failure was not reproduced; no root cause is claimed. Real browsing retains the earlier engine-verification limitation.

## Native UI polish and interaction audit · December 26

The title bar previously reserved 140 pixels for system captions without rendering usable caption buttons. It now draws explicit Windows-style Minimize, Maximize/Restore and Close controls, backed by WPF window-state operations. Close has a red hover state; labels and tooltips expose the current action. WindowChrome still supplies dragging and resizing. Snap-layout flyouts and multi-monitor/maximized DPI behavior have not been certified.

Tab widths now use the allocated strip width instead of the previous layout pass's ActualWidth. Geometric checks verify the last tab meets the + area for one, two and four tabs; nine-tab overflow and the 780×510 minimum window were rendered separately.

The native UI pass includes both Start Page themes, toolbar/find bar, tab overflow/search/empty results, bookmark menu/editor/validation, settings (all three appearance choices and all five engines), Agents panel and its empty state, offline tasks (launcher, pending, mixed accepted/denied, completed and small-window review), About, confirmation sheets and permission prompts. Changes include consistent rounded fields/cards, readable selection controls, themed menus and scrollbars, keyboard focus strokes, primary/secondary actions, explicit cancellation, scrollable reviews and compact Start Page layouts. The native OS Save File picker remains an OS-controlled dialog; no file export or real website permission request was executed during this pass.

Verification: **47 interaction assertions passed**, plus **12 native/MCP regression checks**. Tests exercised settings save/cancel, invalid and valid bookmarks, tab-search filtering, all caption actions, review decisions, clear/restart cancellation, a synthetic website permission sheet and cancellation of the real native MCP-consent flow. Direct launch of `artifacts/polished/vsFluid.exe` from a different working directory also succeeded. The older WebView2 process-crash limitation remains; this audit does not claim live-page or engine-error recovery verification.

Before/after evidence is in `artifacts/screenshots/before/` and `artifacts/screenshots/after/`. These are rendered native WPF client surfaces, not mockups or full-desktop captures. Original OS title bars on secondary dialogs are outside those client images. `after/interaction-checks.txt` records assertions and `after/audit.txt` records the basic render sweep. Twenty after-state images were captured, with native page, menu and dialog states visually inspected. A side-by-side gallery is available at `artifacts/screenshots/index.html`.

The newest build is `artifacts/polished/vsFluid.exe`; `artifacts/preview/vsFluid.dll` was updated as well. A running older `artifacts/app` instance was not closed or overwritten. The source and normal build scripts include all changes. The visual audit source is in `tests/vsFluid.VisualAudit/`; use a disposable `VSFLUID_DATA_DIR` when running it and pass an output directory followed by `--verify` to include the interaction assertions.

