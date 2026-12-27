# vsFluid for Windows · development preview

The Windows implementation lives in `src/`. The supplied Apple handoff (`README.md`, `DESIGN.md`, `HOW-TO-USE.md`, `WINDOWS-PARITY.md` and `Reference/`) is preserved. This is a first native foundation, not a claim of 0.22.0 feature parity.

## Try this build

Open **[artifacts/app/vsFluid.exe](artifacts/app/vsFluid.exe)**. Keep the files in that folder together. It needs the .NET 9 Desktop Runtime and the Evergreen WebView2 Runtime. Both are installed on the development machine.

The current local development output is approximately **1.30 MiB**, excluding the installed .NET/WebView2 runtimes and subsequent browsing data. This is a file-size measurement, not a memory or performance benchmark. This unsigned development build uses the locally installed Visual Studio WebView2 SDK 1.0.2903.40. The normal project instead pins NuGet SDK 1.0.3650.58; that restore has not succeeded in the restricted environment.

**Known verification blocker:** native UI and MCP transport tests pass, but the WebView2 browser process crashed during the local HTTP fixture test. Live browsing, page inspection and image capture remain unverified here. Run the full desktop check in a normal Windows session before relying on browser automation. The failure was not resolved by weakening the engine sandbox or changing machine permissions.

## What is implemented

- WPF desktop shell, native light/dark Start Page, supplied FluidMark paths and four wave layers. Blank tabs do not allocate WebViews.
- Lazy WebView2 hosting, separate tab surfaces, multiple windows, back/forward, stop/reload, URL/search routing, tab search and keyboard commands.
- Five search engines, bookmarks, saved appearance/search preferences, local settings dialog and basic find-in-page.
- Native offline Alpine light demo: five deterministic contributors, manual accept/deny or automatic demo acceptance, accepted-only HTML export and a working exported adventure button. It makes no model calls. This is an adapted demo, not the original 14-layer Studio implementation.
- Local stdio MCP helper over a current-user-only Windows named pipe. Access starts off, first tool use prompts in a native window, sessions get separate InPrivate profiles, and personal tabs are excluded.
- Ten advertised tools: `browser_tabs`, `browser_open`, `browser_navigate`, `browser_back`, `browser_forward`, `browser_reload`, `browser_focus`, `browser_close`, `browser_snapshot`, `browser_screenshot`.
- Snapshot pagination with main-frame text and visible control descriptions; no input values are deliberately collected. Inspection runs in a separate JavaScript world. References are informational until action tools are implemented.
- Viewport PNG capture, bounded requests, strict advertised argument validation, navigation/document checks and a metadata-only activity list capped at 30 operations.

## Use the local agent connection

1. Start the browser, open **Agents**, and enable **External MCP access**.
2. Choose **Copy MCP configuration**, then add that configuration to an MCP client.
3. Keep the browser running. Ask the client to call `browser_tabs` and review the native **Allow Access and Capture** request. Names shown in the prompt are self-reported.
4. A new private workspace returns an empty tab list. Open a normal HTTP(S) URL or `vsfluid://playground` with `browser_open`.
5. Keep one stdio connection open for a work session. Disconnecting or turning off access closes that connection's agent tabs. Other personal tabs remain.

`vsFluid.Mcp.exe --list` is a one-shot catalog check. `--call TOOL JSON` is a one-shot private session: its workspace ends when the command exits, so it is not suitable for a sequence of browser actions. The helper never starts the browser or enables access automatically, and does not replay failed requests. No HTTP server, remote debugging port, provider credential or external service is configured.

In this preview, any `notifications/cancelled` notification conservatively ends the entire private client session. There is no reconnect/resume grant. Session names are not authentication. Native consent expires after 45 seconds. Agent tabs deny permission requests, downloads and pop-ups. Temporary InPrivate profile isolation is implemented but cross-profile cookie tests and cleanup after process failure still need verification.

## Build and test

Prerequisites: Windows, .NET 9 SDK, WebView2 Runtime, and access to NuGet for the pinned WebView2 SDK.

```powershell
.\build.ps1
.\artifacts\app\vsFluid.exe
```

The build restores, compiles, runs core tests and produces a framework-dependent browser plus helper in `artifacts/app`. If your development policy requires signed PowerShell scripts, use your normal signing workflow. The scripts do not change execution policy.

Dependency-free core tests can be compiled without NuGet:

```powershell
.\scripts\test-core.ps1
```

A local SDK fallback is also provided for developers with the three WebView2 assemblies already installed. Supply the actual directory containing `Microsoft.Web.WebView2.Core.dll`, `Microsoft.Web.WebView2.Wpf.dll` and the x64 `WebView2Loader.dll`:

```powershell
.\scripts\build-local-sdk.ps1 -WebView2Directory 'YOUR_EXISTING_SDK_DIRECTORY'
```

This fallback uses the installed .NET compiler and app-host generator, and is for local development only. It does not establish that an older SDK has full compatibility with the pinned project dependency. Check the SDK license before distributing a local-SDK build.

For the desktop harness, first build `tests/vsFluid.DesktopChecks/vsFluid.DesktopChecks.csproj`, then run its DLL with `dotnet`. Set `VSFLUID_DATA_DIR` to a dedicated test directory and `VSFLUID_CHECK_OUTPUT` to an existing output directory. `--native-only` checks native surfaces and MCP without starting WebView2; omit it to include the local HTTP fixture. The harness uses only its own windows and a loopback fixture. Rendered PNGs include WPF content, not the OS caption buttons or desktop.

Normal browser data is in `%LOCALAPPDATA%\vsFluid`. `VSFLUID_DATA_DIR` is an optional development override. Preferences are stored locally; access grants are never persisted. Do not use the development override to mix personal data with test fixtures.

## Gaps and validation

See [WINDOWS-STATUS.md](WINDOWS-STATUS.md) for recorded evidence and remaining parity work. The most significant missing areas are MCP click/fill/select/submit, shared teams and saved profiles, real provider tasks, full Studio/Playground, Live voice, Nearby Projects, vault/passkeys, recording, complete transfer handling, history and accessibility/DPI/media certification. Unsupported tools are not advertised. The original 55-tool catalog remains unchanged in `Reference/`.

Latest UI build: `artifacts/polished/vsFluid.exe`. This includes the caption-control/tab-layout fixes and the full native UI polish pass. Before/after images and the current test scope are recorded in `WINDOWS-STATUS.md`.

## Site notifications

A personal HTTPS site can request Windows notifications. **Always allow** saves the decision for that origin in the personal WebView2 profile. **Block** declines the current request. Open a personal website and choose **More → Site notifications → Reset** to remove a saved decision. Microphone and camera requests remain temporary.

vsFluid forwards WebView2 notifications for open matching tabs to the Windows notification area. Selecting an alert brings its source tab forward. Changing documents or closing the tab retires its active alerts. Agent tabs cannot send alerts. Windows notification settings may suppress banners.

Remote Web Push depends on service worker and Push API support in the installed WebView2 runtime. The engine probe failed before subscription support could be verified. This build has no independent push service for closed sites or an exited browser.

## Smart notifications

In **Settings → Tab activity**, choose whether to show unread badges, the taskbar total, and silent alerts. Silent alerts start off. These are local signals from open personal HTTPS pages. Website notification permissions remain separate.

vsFluid listens for top-level Web Badging API changes and recognizes unread counts at the beginning of a title such as (3) Inbox. An explicit badge or clear takes precedence for that document. Right-click a tab to mute or unmute its badges. The bell lists sites across windows, using the largest count per origin and counting a dot as one. Choose a site to return to its tab.

When enabled, increases from background sites can produce a silent alert with the site and count, limited to one per origin every 30 seconds. If Windows rejects the tray request, vsFluid shows a temporary clickable banner in the source window. Navigating away or closing the tab removes its activity. These alerts do not subscribe to a remote push service.

## Settings and Windows updates

Open the toolbar gear or press **Ctrl+,**. General contains appearance and search. Notifications contains tab activity and site permissions. Choose **Updates** to see the installed version, choose whether to check at startup, and check manually. **More → Updates** goes straight there.

### VSAS Windows release feed

This preview has no production endpoint. The integration expects VSAS to serve the Windows JSON manifest described below. Confirm the publisher URL and response format before distributing a connected build. Do not include credentials in the URL.

For a packaged default, put the public HTTPS manifest URL on one line in **vsas-feed.txt** beside **vsFluid.exe** before signing. Previously saved custom URLs still take precedence over the bundled default. To manage a deployment externally, set **VSFLUID_VSAS_FEED** to the manifest URL. The existing **VSFLUID_UPDATE_FEED** override takes priority over all sources. Settings does not display or edit the source URL.

Startup checks are opt-in and run after the first window renders. A newer version changes the gear to an update indicator. Startup checks never download or launch a package.

Publish the signed x64 MSIX and JSON over HTTPS on the same host and port without redirects or cookies. The application expects package identity Vainsoft.vsFluid and publisher CN=Vainsoft, matching the preview package. Keep JSON below 64 KiB and the MSIX at or below 512 MiB. The manifest contains version, package (absolute MSIX URL), sha256 (hex), and optional notes. The following command writes a local manifest from a signed package. Replace the example URLs with the confirmed public addresses.

~~~powershell
.\scripts\New-VsasManifest.ps1 -Package .\vsFluid.msix -PackageUrl https://releases.example.invalid/windows/vsFluid-0.2.0.msix -FeedUrl https://releases.example.invalid/windows/windows.json -Notes 'Windows release notes' | Set-Content -Encoding UTF8 windows.json
~~~
The version has three or four numeric components. Keep the project and package versions aligned. Direct local compiler builds without assembly version metadata use 0.1.0. Publish the signed package before updating the JSON.

**Download update** stages the file in the Updates folder under the vsFluid data directory. A mismatch discards the partial file. **Open installer** checks the file again and hands it to Windows App Installer. Review the publisher there. A checksum from the feed only proves the package matches that feed. Windows controls signature checks and installation. The feed must be trusted.

The portable preview and a packaged installation have different deployment mechanisms. Opening an MSIX from the portable preview installs a packaged application and leaves the portable folder in place. Future in-place MSIX upgrades require a matching package identity and publisher, a higher version and a trusted signature. Use the packaged app for subsequent launches. No live publisher feed or signed installer was available for end-to-end testing.

## Popout windows

In a selected personal tab, clicking a link or button that opens a window can launch a separate vsFluid window. For automatic requests, the permission bar shows the requesting origin. Choose **Allow once** or **Block**. Switching tabs, navigating away or dismissing the bar cancels the request. A popout uses the personal WebView2 profile and can communicate with its opener subject to the site's browser security policies. Agent tabs, background tabs and offline previews cannot open popouts.

## Address autocomplete

Type in the address bar (Ctrl+L) or Start Page search to see up to five matches. Continue typing to replace the highlighted suffix. Use the arrow keys and Enter to open a suggestion, or Escape to dismiss it. A title match requires an explicit selection. Searches and ranking run locally.

The first launch with history enabled reads recent entries from the named personal WebView2 profile in read-only mode using Windows SQLite. Next launches use autocomplete.json in the vsFluid data folder. Successful personal HTTP and HTTPS visits update this index, which holds at most 500 addresses. URLs with a query, fragment or encoded path over 512 bytes contribute the site alone. Agent tabs do not contribute visits or receive suggestions.

Use **Settings → History** to pause collection and suggestions or clear the index and recently closed tabs. Clear leaves an empty index so prior WebView2 history does not reappear after restart. The separate WebView2 browsing database, cookies and bookmarks remain in place.
