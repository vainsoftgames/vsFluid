# Windows performance audit — 2026-12-26

The native shell starts in about one second, but tab UI work scales poorly. With 30 blank tabs, switching takes 30.36 ms median and allocates 2.61 MiB on the UI thread. Loaded-page performance remains unverified: the WebView2 probe failed. Product code was not changed during this audit.

## Prioritized findings

1. **Blocking: establish reliable WebView2 operation.** One playground navigation probe reported `WebView2 process failed` after 6.09 seconds. This is a failure duration, not a page-load measurement. Investigate runtime/process failure details and validate the intended SDK/runtime combination. Then measure the complete browser process tree, navigation, scrolling, snapshots, and loaded tabs. Native shell startup does not establish that browsing works.
2. **High: retain tab controls instead of rebuilding them.** `MainWindow.cs:138` clears the strip at line 142 and recreates every tab. `UpdateChrome` and `SizeChanged` both invoke it. At 30 tabs, refresh alone takes 20.99 ms median, exceeding a 16.67 ms frame budget; switching reaches 46.41 ms p95. Retain controls, update changed state, and coalesce resize/layout work. Successive tab creation also repeatedly rebuilds the growing collection. A proposed target is under 8 ms p95 for shell updates at 30 tabs, verified on representative hardware.
3. **High for large agent messages: replace character-at-a-time framing.** `vsFluid.Core/Protocol.cs:50` awaits a one-character read in a loop. A 1 MiB ASCII frame takes 102.47 ms median in the isolated framing benchmark. Use bounded buffered framing with preserved leftover input, cancellation, and existing size limits. Avoid an unbounded line reader. This benchmark includes UTF-8 byte creation and reader setup, but excludes network and JSON parsing; allocation is not solely the parser's.
4. **Medium, static finding: snapshots repeatedly scan the document.** `BrowserTab.cs:101` fetches frame/context information, reads full body text, enumerates all interactive elements, and checks visibility before slicing results. Pagination bounds the response, not the work. Consider a generation-scoped execution context and stopping scans once the requested page is collected. Preserve document-generation and access checks. Snapshot timing was blocked by engine failure.
5. **Medium, static finding: agent parsing can compete with UI work.** `AgentServer.cs:94` parses input for cancellation and again for handling. Review synchronization-context capture and move bounded protocol processing away from the dispatcher while retaining WPF/WebView thread requirements. Validate cancellation, ordering, queue limits, and concurrent clients. Small metadata calls are already fast; they do not measure heavy tool execution.
6. **Lower priority: profile drawing and environment setup after the above fixes.** `Ui.cs:106` constructs wave geometry during drawing; cache/freeze drawings per size/theme if rendering profiles justify it. These waves are not continuously animated. `BrowserTab.cs:35` creates an environment per initialized tab; evaluate caching compatible environments separately for personal and agent profiles. This does not imply one browser process per tab, and profile isolation must remain intact.

## Measurements

Three sequential UI workers; one warm-up per timing group. Pooled median and nearest-rank p95 are wall time. Allocation is mean managed allocation on the calling thread.

| Operation | Samples | Median ms | p95 ms | Allocation KiB/op |
|---|---:|---:|---:|---:|
| Switch, 1 blank tab | 90 | 1.72 | 2.41 | 73 |
| Switch, 10 blank tabs | 90 | 12.59 | 25.07 | 933 |
| Switch, 30 blank tabs | 90 | 30.36 | 46.41 | 2,676 |
| Chrome refresh, 1 tab | 90 | 1.65 | 2.10 | 73 |
| Chrome refresh, 10 tabs | 90 | 9.32 | 19.30 | 757 |
| Chrome refresh, 30 tabs | 90 | 20.99 | 34.99 | 2,265 |
| Resize, 1 tab | 60 | 8.92 | 15.25 | 431 |
| Resize, 30 tabs | 60 | 39.78 | 51.70 | 2,679 |
| New tab then close | 60 | 9.80 | 15.80 | 973 |
| Theme toggle | 30 | 7.23 | 11.26 | 946 |
| Task window open/close | 30 | 19.87 | 36.53 | 426 |
| Read 1 KiB ASCII frame | 30 | 0.067 | 0.128 | 9 |
| Read 64 KiB ASCII frame | 30 | 4.44 | 4.79 | 338 |
| Read 1 MiB ASCII frame | 30 | 102.47 | 113.61 | 5,150 |
| Named-pipe MCP ping | 90 | 0.274 | 0.436 | Not measured |
| Named-pipe MCP tools/list | 90 | 0.408 | 0.641 | Not measured |

Five launches of the existing executable, from `C:\Windows`, reached a nonzero window handle in **1,048 ms median**, range **933–1,166 ms**. This is process launch to window availability, polled every 20 ms, not first painted frame or usable engine. All five test processes closed normally.

After five seconds settling, executable processes had **137–141 MiB working set** and **112–115 MiB private bytes**. Three-second idle samples consumed **15.6–156.3 ms CPU**, equivalent to **0.52–5.20% of one logical processor** (0.016–0.162% of this 32-processor machine). These short samples are noisy, not battery or long-term idle evidence. Add a longer idle trace before prioritizing idle CPU changes.

In the offscreen harness, working set grew from **135–136 MiB with one blank tab** to about **155 MiB with 30**. All measured blank-tab states had **zero WebView instances**, a useful lazy-initialization property. After closing to one tab and forcing GC for diagnosis, managed heap size was about **3.67 MiB**, working set **140–144 MiB**. This does not prove absence of leaks; do not add forced GC to product code.

Current `artifacts/polished` top-level files total about **1.49 MiB**, excluding installed .NET, WebView2 runtime, and profiles. Small deployment files do not establish a small running browser.

## Method and limits

- Windows build 10.0.26300; .NET 9.0.16; 32 logical processors; WPF render tier 2. CPU model and installed RAM could not be queried under current permissions.
- Tested existing `artifacts/polished/vsFluid.dll`, SHA256 `E59B6FD45BE607F55D22EA5839E004DAEE4025E5B041B482A8DB65B1949AB06C`. This directly compiled development binary is unoptimized, not a release-performance baseline. The harness itself was optimized.
- Local artifacts use available WebView2 SDK 1.0.2903.40; the project declares 1.0.3650.58. Normal NuGet restore was unavailable. Reproduce against the intended release build before setting acceptance thresholds.
- UI workers run offscreen, settle for five seconds, and explicitly complete WPF layout. Measurements cover synchronous UI work, not GPU presentation, visible FPS, input latency, or an interactive resize gesture. Switch tests include wraparound/current-tab selections.
- Named-pipe measurements use one sequential local client and initialized protocol metadata. They exclude the stdio bridge, remote agents, approval dialogs, browser actions, and concurrent clients.
- Test workers ran sequentially; existing user processes were left alone. Filesystem caches, background activity, power settings, and thermals were uncontrolled. Five launches are not a cold-start distribution.
- No successful website-load, JavaScript, video, network, loaded-tab memory, long-duration leak, or battery benchmark. A single engine failure does not identify its cause.

## Evidence and reproduction

Raw data: [UI 1](artifacts/performance/ui-1.json), [UI 2](artifacts/performance/ui-2.json), [UI 3](artifacts/performance/ui-3.json), [startup](artifacts/performance/startup.json), [engine failure](artifacts/performance/engine.json), [aggregated timings](artifacts/performance/summary.json). `pilot.json` is exploratory and excluded: it settled for less time and wrote output between samples. MCP allocation was not measured; zero in the aggregate JSON is a placeholder for those rows.

Harness: [Program.cs](tests/vsFluid.Performance/Program.cs). With normal package access, build its project in the desired configuration and run the resulting executable with an absolute output JSON path; optional second argument `engine` selects the engine probe. Set `VSFLUID_DATA_DIR` to a dedicated disposable workspace directory, create the output directory, and run workers serially. Default UI mode temporarily enables the local agent server for metadata measurements only; it skips this portion if an existing listener is detected. Review raw output for errors, skips, and engine failures before interpreting results. The harness writes results even when an operation fails.

Next sequence: fix engine reliability, retain/update tab controls, optimize bounded framing, then repeat against an optimized release build with real pages and concurrent agent workloads.

## Follow-up speed audit of agent and bookmark workflows

The largest newly measured delay was creating and closing 30 empty agent tabs. The operation took 120 ms median before any web content was loaded. Tripling the batch size from 10 to 30 increased time by 7.9 times and allocation by 7.6 times. This is consistent with rebuilding the growing and shrinking tab strip at every step.

| Workload | Samples | Median ms | p95 ms | Mean UI allocation MiB |
|---|---:|---:|---:|---:|
| Create and close 10 agent tabs | 30 | 15.23 | 21.19 | 1.87 |
| Create and close 30 agent tabs | 30 | 120.03 | 145.97 | 14.27 |
| Bookmark UI refresh with 1 blank tab | 36 | 7.05 | 8.63 | 0.41 |
| Bookmark UI refresh with 30 blank tabs | 36 | 54.57 | 65.36 | 4.29 |
| Shortcut refresh alone with 1 blank tab | 36 | 5.35 | 6.35 | 0.34 |
| Shortcut refresh alone with 30 blank tabs | 36 | 21.41 | 27.04 | 2.08 |
| Encode 1 MiB and serialize JSON with a stream copy | 45 | 7.20 | 10.96 | 8.68 |
| Encode the same data directly from the buffer | 45 | 7.10 | 8.30 | 6.61 |
| Decode the window icon | 60 | 1.45 | 4.91 | 0.011 |
| Construct and dispose the agent server | 60 | 0.91 | 1.28 | 0.14 |

### Recommended order

1. Retain tab controls and update visibility only for the previous and next selections in MainWindow.Select. During AgentServer.Revoke, dispose each affected view promptly and refresh selection and layout once per affected window. BrowserTab events at lines 57â€“99 also refresh the entire window for background navigation. Update the affected tab label and reserve address/navigation changes for the selected tab. Verify keyboard focus, selection after closing, overflow scrolling, and session isolation.
2. Update the visible start page immediately and mark hidden pages for refresh when selected. MainWindow.RefreshTheme currently visits every start page. StartPage.Refresh discards and recreates every shortcut even when only the theme changed. Keep theme resources dynamic and update shortcut content only when bookmarks or the compact layout change.
3. Replace the repeated full snapshot in AgentServer.cs around line 220 with a text-only check in the isolated world. A missing match currently triggers another snapshot after a 150 ms delay until the deadline. Each scan also computes control geometry and names that the text check discards. Preserve the first 12,000 character window, cancellation, document identity and authorization checks. This is a code finding. Measure on large pages once WebView2 works.
4. Address bounded input buffering across both processes. The persistent stdio adapter and the pipe server both call Protocol.ReadLineAsync. The adapter additionally parses and serializes every valid object even when it makes no identity change. Forward unchanged frames directly where possible and measure the full round trip. The earlier 102 ms microbenchmark measures a single reader and cannot predict total transport latency.
5. For screenshot output, use the valid segment of the capture stream to avoid copying the PNG before Base64 conversion. Median time changed by only 0.10 ms in the synthetic comparison. Treat this as an allocation improvement. Removing the explicit copy saves one payload-sized array. Pool reuse and fixed test order can affect the remaining allocation difference. Icon and catalog construction are lower priorities given their small warmed costs. Cold startup needs separate tracing.

### Follow-up evidence

The [workloads harness](tests/vsFluid.Performance/Program.cs) ran in three sequential offscreen processes against the same development DLL and settings described above. Pass workloads as the second argument. Each group had one warm-up. All three completed without recorded errors. See [run 1](artifacts/performance/workloads-1.json), [run 2](artifacts/performance/workloads-2.json), and [run 3](artifacts/performance/workloads-3.json).

Agent batches begin with one personal tab, create unconnected agent tabs, close them in creation order and complete layout once. They exclude server transport, navigation and WebView creation. Bookmark tests call the refresh methods with unchanged bookmarks and exclude disk saves and dialog closure. Encoding tests use deterministic random bytes and a simplified JSON envelope. They exclude capture and pipe writes. The earlier WebView2 failure still limits loaded-page conclusions. These tests changed only the benchmark harness and report.
