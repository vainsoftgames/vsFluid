# vsFluid Windows audit · 2026-12-26

## Release assessment

**WebView2 startup is the main unresolved issue.** Both baseline and candidate passed the native desktop and named-pipe checks, then timed out opening the loopback page. Two offline Playground probes also timed out. The instrumented probe stopped in the initialization and navigation-request stage at 15.03 seconds. No page load time was obtained. Four disposable profiles each yielded the same two crash signatures, 0x0517A7ED in msedge_elf.dll and 0x80000003 in msedge.dll. The signatures alone do not identify a cause.

The first follow-up is to repeat DesktopChecks with the pinned WebView2 SDK and a supported runtime on an interactive Windows machine. Record environment creation, controller initialization and first navigation separately. Keep the browser sandbox and profile isolation enabled. Until navigation works there is no basis for a Chrome or Firefox speed comparison.

## Improvements measured

| Operation | Original | Optimized | Scope |
|---|---:|---:|---|
| 1 MiB screenshot JSON, median | 14.16 ms | 1.14 ms | 30 serializations per method |
| Same comparison in a second process | 16.04 ms | 0.96 ms | 30 per method |
| Final build paired comparison | 7.65 ms | 0.80 ms | 30 per method |
| Screenshot allocation | 5,675 KiB | 2,732 KiB | Managed bytes on calling thread |
| Autocomplete, mean | 0.145–0.194 ms | 0.056–0.065 ms | 500 broad lookups over 500 visits per run |
| Autocomplete allocation | 87,176 bytes | 576 bytes | Per lookup including test invocation |

Screenshot JSON now serializes only the populated slice of the PNG buffer. The same-process benchmark compares complete JSON-RPC response construction and serialization over identical deterministic random bytes. The old method ran first. A round-trip test covers buffer boundaries, MIME type and Base64 decoding. Capture, pipe transfer and client decoding are outside this measurement.

Autocomplete ranks at most five finalists in stack storage and creates strings only for returned completions. Tests compare nine queries with a full stable sort using 500 synthetic visits, including equal scores, stripped www prefixes, title-only matches, scheme completion and misses. Tests also cover history import, sanitization, pause, clear, restart, keyboard selection and tab switching.

## Window and tab behavior

Eight alternating fresh-profile launches produced median process-to-window-handle times of 1,103 ms for the original and 1,098 ms for the first candidate. Treat this as unchanged. Polling was every 20 ms. First paint and WebView startup were outside this measurement.

The initial UI benchmark showed slower blank-tab cycling, so I repeated it separately. The first candidate ranged from 13.82 to 23.17 ms per worker against 13.14 to 13.59 ms for the original. I then removed an unnecessary keyboard focus transfer for already-empty editors, skipped empty URL validation on close and reused the tab index for removal.

In the final isolated comparison each build completed 120 timed cycles across two processes, in baseline, final, final, baseline order. The median moved from 14.36 to 14.14 ms and p95 from 23.11 to 21.87 ms. Treat this as flat given variance. In the broader UI workload the final median was 18.96 ms against 15.55 ms initially and p95 reached 65.08 ms. The discrepancy warrants profiling, especially when opening tabs after a large batch is closed.

Final native shell measurements from the updated worker follow. These are blank tabs, with zero initialized WebViews.

| Operation | Samples | Median ms | p95 ms |
|---|---:|---:|---:|
| Switch among 10 tabs | 30 | 0.49 | 9.60 |
| Switch among 30 tabs | 30 | 8.20 | 9.67 |
| Resize with 30 tabs | 20 | 7.79 | 12.30 |
| Toggle theme | 10 | 9.62 | 14.53 |
| Open and close Agent Tasks | 10 | 23.05 | 30.09 |
| Create and close 30 blank agent tabs | 10 | 13.82 | 15.28 |
| Local MCP ping | 30 | 0.49 | 1.73 |
| Local MCP tools/list | 30 | 0.71 | 1.51 |

Process working set rose from 129 MiB at one tab to 139 MiB at 30. It was 138 MiB after closing back to one and forcing collection. A separate 100-cycle test kept weak references to closed tabs. Zero remained alive at each 20-cycle checkpoint after dispatcher idle and forced collection. Native engine memory is outside this test. Idle process CPU ranged from 63 to 141 ms in three-second samples on candidate builds, too short to establish steady idle usage.

## Remaining performance opportunities

1. **First navigation and recovery.** Instrument the failing engine stage before tuning loaded-page memory, scrolling, snapshots or popouts. The performance harness now reports a process failure status for exceptions, timeouts and missing snapshots.
2. **Tab and window latency.** Opening a native Start Page constructs its search control, tiles and effects. Profile creation, layout and rendering individually before pooling controls. A reused page must never expose an old draft or personal state in an agent workspace.
3. **Resizing.** The Start Page caches one ocean drawing per size and theme. Each new viewport rebuilds the vector curves, gradients and pens. Profile normalized geometry and frozen brush reuse with a visual comparison at multiple DPI settings. The frame test sampled an opaque dark background in 40/40 layouts. It cannot detect every compositor flash.
4. **Large agent requests.** Reading a synthetic 1 MiB message allocated about 5 MiB including fixture encoding, reader creation and string assembly. Profile real traffic and preserve the byte limit, cancellation and multi-frame buffering before changing this code.
5. **History persistence.** Each saved visit queues a complete index write. Measure bursts and consider coalescing pending snapshots while retaining clear and exit guarantees.

## Test boundaries and evidence

269 passing assertions on the final build across core (41), WPF interaction (144), frame and edge behavior (29), history and focus (43) and native desktop checks (12). Repeated runs are counted once. The desktop suite’s live navigation step and the independent engine benchmark failed separately on the preceding build. The final tab-only change was verified with the native suite.

The suite covers window controls and edge hit tests, tab overflow and close targets, focus and autocomplete, bookmark icons, settings, menus and contrast, scrollbars, permission decisions, badge aggregation, notification routing, task review and export, update manifests, checksums, MCP schemas, local named pipes, consent and cancellation. The visual suite renders 29 screenshots. UI assertions include synthetic WPF input and fixtures. Real microphone and camera access, OS push delivery, a signed VSAS install, cross-profile cookies, page interaction, live agent tools and Desktop popout communication remain unverified.

Windows build 26300, 32 logical processors, WPF tier 2, .NET 9.0.16. Optimized local Roslyn builds used the available WebView2 1.0.2903.40 assemblies. The project pins 1.0.3650.58. Compilation emitted the WPF assembly unification warning CS1701. Benchmark workers used isolated profiles and offscreen windows. Results represent this machine and workload. WPF UpdateLayout timing excludes time to display a composed frame.

In the CSV, before and control refer to the original build, after and repeat to the first candidate, and updated to the final build. The isolated tab repeats are the cycle JSON files. The current report supersedes the performance findings in the original PERFORMANCE-AUDIT.md for the paths measured here.

[Benchmark CSV](artifacts/audit-current/summary.csv) · [Raw runs](artifacts/audit-current/) · [Interaction checks](artifacts/audit-current/updated-verify/interaction-checks.txt) · [History checks](artifacts/audit-current/updated-history/audit.txt) · [Frame checks](artifacts/audit-current/updated-frame-only/audit.txt) · [Engine diagnostic](artifacts/audit-current/engine-diagnostic.json)

