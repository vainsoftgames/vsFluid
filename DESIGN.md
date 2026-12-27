# vsFluid design reference

[Start here](README.md) · [How to use vsFluid](HOW-TO-USE.md) · [Windows parity tests](WINDOWS-PARITY.md)

Use the Mac 0.22.0 build 39 interface as the Windows desktop baseline. Use iOS build 45 for touch layouts and mobile-specific controls. The earlier build 38 and 44 layout references still apply. All measurements below are logical points. Start at 1 point per Windows DIP at 100% scaling. Scale the entire coordinate system for higher DPI. The current Mac captures are **2×**. A 2360 × 1560 capture describes an 1180 × 780 window.

The identity comes from a compact two-row browser frame, the three-ribbon mark and a Start Page with a quiet upper field and four flowing wave layers. The actual website fills the content region. Agent work appears in a right sidebar or its own window. Keep the center of a blank page free of feeds and persistent settings.

![Light Start Page at default desktop size](Reference/Mac-Start.png)

[Dark](Reference/Mac-Dark.png) · [Narrow with nine tabs](Reference/Mac-Overflow.png) · [History suggestions](Reference/History.jpg)

## 1. Window geometry

| Surface | Baseline | Layout |
|---|---|---|
| Browser | 1180 × 780, content minimum 780 × 510 | Integrated title and tabs, navigation, hairline, content. Separate native windows per browser. |
| Agent Tasks | 1180 × 744, content minimum 805 × 535 | One shared work window. Launcher or activity board, optional review strip and bottom actions. |
| Nearby Projects | 880 × 605, content minimum 780 × 535 | One shared window. Left 270, divider, flexible editor. |
| Settings | Width 660 | General 350 high, Tabs 604, Search 388, AutoFill 384, Websites 410, Agents 554, Live 618. Apple Store Privacy 520. VSAS Updates 232. These are content sizes. |
| Agents and Live | 292 and 308 wide respectively | Mutually exclusive right panels beneath both bars. Resize the page to the remaining width. |
| Tab search | 364 wide | Popover under the chevron. Rows 42 high. List height is the smaller of 364 and 44 × matches + 12. |
| Add Bookmark | 340 wide including 24 padding | Name, Website address, Cancel and Add. Disable Add until valid. |

For Windows preserve native caption buttons on the right, resize borders, system menu, drag space, snapping and keyboard focus. Reserve measured caption space exactly once. Place the rightmost vsFluid control just inside it. The Mac traffic lights are OS chrome. The reference Mac fallback is a 32-high row with 78 leading points. Actual title height is twice the distance from the outer top to the close button center, accepted between 28 and 60. Use the measured value when comparing captures that include a title bar.

### Color and type

| Surface | Light | Dark |
|---|---|---|
| Tab row | `#E8EEF4` | `#1D252E` |
| Selected tab | `#FFFFFF` | `#38434E` |
| Navigation strip | `#F9FBFD` | `#262F38` |
| Start wordmark | `#122B48` | White |
| Start search | White | `#203649` |
| Shortcut text | `#3F566C` | White |
| Start task capsule | White at 94% | `#122C43` at 94% |
| Task launcher diagonal | `#FAFCFF → #ECF3F7` | `#1A1E26 → #202730` |

Use the native system UI type family for controls. Match the illustrated weight, line height and text width using a Windows system font. Semibold headings, medium 12-point tab labels, 13-point address text, 16-point Start Page input, 16-point semibold sidebar headers. Use monospaced digits for counts, timers and percentages and monospaced text for code, paths, endpoint and pairing code. Most controls use semantic primary, secondary, separator, selection, blue, orange, green and red colors. Respect high contrast and keyboard focus. The screenshots capture one system accent.

### Tab row

1. For the tab strip's allocated width `W` reserve 64 for the fixed controls. Let `room = max(0, W − 64)`. With `N` tabs set `width = clamp((room + 4) / max(1,N) − 4, 116, 214)` and `height = clamp(rowHeight − 6, 22, 31)`. Space tabs by 4. Show horizontal overflow without a visible scrollbar. Scroll the selected tab into view on selection and resize.
2. Selected tab corner radius 8. Others are transparent. Padding left 12, right 6. Inside use gap 8, 16-square icon, single-line title, optional waveform and red badge, then 20-square close hit target with 10-point glyph. Distinguish agent pages with a blue agent indicator. Tab menus include mute where eligible, Keep WebRTC Active, Move Tab to New Window and Close Tab.
3. Keep **+** and the search chevron accessible outside scrolling content, each 26 square. The status area follows in this order when applicable — attention bell, channel update, recording stop, capture notice, transfer, Live, task count, Run Team, Agents. Gap 8 and trailing padding 13. Review count takes priority over active count. Show Run Team for a loaded personal tab without an active native run.
4. Agents is a capsule with connected-points symbol, label and 7-point status dot. Dot turns green for enabled access. Open or enabled uses blue on 12% blue. Idle uses primary at 80% on 5.5% primary. Height is the lesser of 28 and row height minus 6. Opening the panel alone never changes access.

### Navigation and content

- Navigation is 47 high with 12 horizontal padding and 4 spacing. Back, Forward, Stop/Reload, flexible address field, Bookmarks, More. After 120 ms loading, change the reload glyph to stop. Hover uses primary at 8%, radius 7.
- Field height 32, radius 10, outer horizontal inset 8, inner left 12 and right 6. Fill and idle border use primary at 4.5%. Focus stroke is blue at 70%. Use an agent/provider capsule if relevant, then search, lock or globe, the editor, eligible key and passkey actions, then the bookmark star. Selected star is filled blue.
- Suggestions overlay the page. Show up to five under the address field and three under Start search. Use 43-high rows with a clock icon, title over address, return glyph for selection, radius 7 and 18% accent selection. Menu padding 5, radius 12, border 12% primary, black shadow 18% with radius 12 and y = 5. Anchor at y = 31 or 45 from the respective inner editor.
- Insert the Find bar above the page, with 225-wide editor, next/previous, **No match** and close. A failure replaces the page with the network warning, message and retry affordance. Only the selected document accepts input or accessibility focus. A background stream must stay behind an opaque foreground.

Source pointers in the extracted tree — `Sources/Browser/App.swift`, `TitleBarMetrics.swift`, `SiteField.swift`, `TabSearch.swift`, `Browser.swift` and `WebsiteBadges.swift`.

## 2. Reconstruct the Start Page

Center the vertical stack in the **available content rectangle**, after subtracting chrome, find bar and any panel. Shift its center up by `min(height × 0.081, 78)`. Paint the art once per size or theme change. The bottom task capsule is independently anchored.

| Component | Geometry and behavior |
|---|---|
| Wordmark | 61-square FluidMark, gap 10, “vsFluid” at 52 semibold with −2.1 tracking. Gap below 29. |
| Search | Cap width at 576, height 58, radius 18. Keep 40 side margins, reduced to 20 below 560 available width. Internal leading 20, trailing 14, gap 13, magnifier 17. Text **Search or enter a website**. |
| Search states | Idle stroke `#69869E` at 16%, width 1. Focus blue at 60%, width 1.5. Shadow `#00559E` at 10%, radius 19, y = 8. Trailing 31 × 29 action radius 8, disabled return when empty, white right arrow on blue when populated. |
| Shortcuts | 33 below search. 85-wide columns with 16 gap. Up to five bookmarks plus Add. Below 560 use three plus Add, zero gap. Initial order is Playground, GitHub, Wikipedia, Hacker News, Add. |
| Tile | White at 89%, 54 square, radius 16, white 80% outline. Artwork up to 32. Label 9 below. Shadow `#0E5482` at 9%, radius 8, y = 4. Hover lifts by 2 over 120 ms ease-out, tile turns opaque and shadow reaches 19%. |
| Agent Tasks | Center 25 above bottom. Horizontal gap 12, padding 12 left, 17 right and 10 vertical. 36-circle cyan-to-blue `#0ABDC9 → #2955E7`, two lines, shortcut keycap and chevron. Shadow `#073666` at 13%, radius 10, y = 5. Hover makes the capsule opaque and shadow 22%. |
| Task states | Idle “Start a team or try a demo”, running “N working”, review “N waiting for your review”, finished “View your team’s results”. Review overrides running, with an orange-to-red circle and raised hand. |

### FluidMark vector

Draw on a 100 × 100 canvas using the following cubic paths, in order. Fill each with a linear gradient from (32,80) to (67,14) in the same coordinate space. The monochrome variant fills all three with white.

```text
#06B5F7 → #23E0C4   M 3 51 C 21 9 58 -6 89 22 C 51 12 43 74 3 51 Z
#1665F3 → #10C5EF   M 1 58 C 47 78 54 0 99 38 C 64 25 48 107 1 58 Z
#343BE1 → #098EFF   M 13 78 C 57 94 62 35 98 45 C 90 86 45 111 13 78 Z
```

The in-app mark is in `Sources/Browser/Mark.swift`. For the packaged icon inspect `Scripts/Icon.swift` and `iOS/Assets.xcassets/AppIcon.appiconset/AppIcon.png`. The GitHub shortcut asset is `Resources/GitHub.png`.

### Ocean background

Use normalized (x × width, y × height), with origin at the top left. Keep the unbounded control points. Clip at the end. All three-color gradients use evenly spaced stops.

1. Fill a linear sky gradient from (0,0) to (.16,1). Light uses `#F7FBFF #EEFAFF #C4EFFF`. Dark uses `#0D192A #10283A #104C65`.
2. Overlay a radial glow at (.92,.72), radius .55 × width, from 50% to transparent. Light `#AFFBEF`, dark `#096072`.
3. Draw four wave layers in the order below. Interpolate the seven Y values from A to B at t. Each curve is `M 0 y0 C .19 y1 .33 y2 .52 y3 C .71 y4 .84 y5 1 y6`.
4. Close the t = 0 curve through (1,1) and (0,1). Fill with the layer gradient from (.02,1) to (.96,.68). Multiply fill alpha by .55 in dark mode.
5. For each i from 0 through n inclusive stroke the curve at t = i/n in white. At i = 0 use width 1.35 and alpha .79. Otherwise use width .67 and alpha `.42 × (1 − t) + .06`. Multiply stroke alpha by .45 in dark mode. Set stroke alpha independently of the fill.

```text
1  #77C2FF #8DCFFF #5DEDDE   alpha .42  n 26
A   .61 .68 .94 .84 .74 .49 .58
B   .89 .73 .97 .91 .85 .72 .93

2  #2275EF #60D4FF #43CFEC   alpha .48  n 22
A   .70 .53 .79 .85 .91 .77 .68
B   .92 .78 .78 .91 1.04 1.22 .78

3  #105FD4 #0D9EFA #1ED6DD   alpha .64  n 35
A   .75 .98 .98 .85 .72 .64 .69
B   1.17 1.01 .94 .95 .96 1.06 .83

4  #2555CF #188DFB #53DEFF   alpha .65  n 18
A   .83 .70 .93 .96 .99 .88 .78
B   1.26 .88 .95 .99 1.03 1.25 1.02
```

The exact implementation is `Ocean` in `Sources/Browser/StartPage.swift`. Changing the window aspect ratio stretches the normalized waves while the mark stays square.

## 3. Sidebars, activity and permission surfaces

[Agents](Reference/Mac-Agents.png) · [Live](Reference/Mac-Live.png) · [Cursor over a working page](Reference/Agent-Cursor.jpg) · [Profiles](Reference/Mac-Profiles.png) · [Providers](Reference/Mac-Providers.png)

**Agents.** Use a top-left blue connected-points icon, Agents heading and close at right with 16 padding. Below a divider, scroll a vertical stack with 16 spacing. Lead with Run Agents on This Tab when available, prominent Agent Tasks, Open Agent Playground, explanatory text, then the External MCP access switch. Keep Temporary disk cache and setup visible when disconnected. When connected show message, team, agent page and recording controls as applicable. Keep Manage Agent Profiles, Connect via MCP, selectable helper path, Copy Config, Copy Path, expandable tool list and activity below. Copied feedback lasts two seconds. Always resolve the path from the installed package.

**Live.** Use a teal waveform and GPT-Live 1.2 heading with timer and close, 15 horizontal and 12 vertical padding. Scroll the explanation, notice, sharing and captions area above a fixed action footer. Idle shows settings link, Browser Control, GPT-Live Fast, segmented Patient/Balanced/Quick, cost disclosure and a full-width teal Start Voice Call. During a call distinguish You and GPT-Live captions, editable text, reply volume, mute, orange shared origin, pending control review, pause, audio reconnect and red end control. Do not merge microphone, control and image sharing state.

**Settings.** Center the pane picker above grouped forms. Agents has a 420-wide segmented strip in order Profiles, Access, Activity, Providers. Profiles uses a 211-wide sidebar and selected role details, permissions, Edit, Copy MCP Config and trash action. Providers shows API destination, title, model ID, estimates, credential source, monthly usage and Nova settings. Credentials use secure inputs. Display the configured state without revealing the saved value.

**Status.** Badge-only attention is a 9-point red dot. Counts use white 10 bold monospaced digits, a minimum 17 × 17 red pill, 4 horizontal padding and a 99+ cap. The review count is separate and orange. Keep transfer cancellation, screenshot indication where required and red recording stop visible above the page.

**Agent pointer.** Use a hit-transparent 132 × 50 overlay. Place its (5,5) hotspot at the normalized page coordinate. Shape `M5 5 L10 28 L15 18 L26 15 Z`, `#1759D1` fill, 1.7 white rounded stroke. At (17,22) place the blue pill with 11 semibold white text, 9 × 4 padding and a white 85% outline. Show the first nine name characters, middle dot and Click, Typing, Select, Submit or Agent. Ease out over 140 ms unless reduced motion is requested. Team cursors have separate colors. Preserve website hit testing underneath.

**Consent.** Show a trusted native prompt above the current eligible surface. Include the requesting client's self-reported name, target profile, private or shared workspace, allowed sites, capabilities and what could be exposed. Use **Deny** and **Allow Access** or **Allow Access and Capture**. Preserve focus, serialize alerts and restore the previous view. Keep the action name, site, target, expiry and consequences visible during reviews. Distinguish temporary unavailability, denial, cancellation and expiry. Never let a page draw the approving controls.

Source pointers — `AgentsPanel.swift`, `AgentPreferences.swift`, `LivePanel.swift`, `Settings.swift`, `AgentCursor.swift`, `TeamCursors.swift`, `AgentProfiles.swift` and `iOS/Sources/Platform.swift`.

## 4. Agent Tasks

![Current four-workspace launcher](Reference/Mac-Tasks.png)

[Compact light launcher](Reference/Mac-Compact.png) · [Team setup](Reference/Playground-Setup.png) · [Local editor](Reference/Playground-Editor.png)

### Empty state and team composer

- Center two columns on a subtle diagonal wash. The left column is at most 410 wide. Use the small 26 mark, Agent Tasks, a Nearby Projects link, **New AI task** at 35 bold with −.9 tracking, a 14-point explanation, four rows and the selected provider/model link. A bottom strip holds external client setup or assignment. If no browser is open offer to open one. If recording is active explain why a team cannot start.
- Workspace order is **Playground** (purple code brackets), **Website** (blue globe), **Ridgeline Studio** (indigo layers), **Brief only** (teal text lines). Each row has a 38-square icon well at 13% tint with radius 11, stacked title and hint, then disclosure chevron. Height 69, radius 15, horizontal padding 14, vertical gap 9. Hover outlines in the workspace tint.
- Right column has a 396 × 494 maximum, 24-radius **Alpine light** card with 26 padding. Use the 400 × 500 normalized `AlpineCover` in `TeamWelcome.swift`. Preserve the cream sun, layered salmon and violet mountains, cable lines, red gondola and dark `#0B303B` pine foreground. Keep the white OFFLINE DEMO badge above a 31 bold rounded title, short description, mint `#90F6DD` button 40 high with radius 12 and `#092E36` text, then the no-key caption.
- Below 915 width change horizontal padding from 50 to 32 and inter-column gap from 55 to 28. Below 600 height use 20 vertical padding, 29 heading, 58 rows and a 424-high card with 20 padding and 27 title.
- The composer is a modal with 516-wide content plus 22 padding each side. Present workspace icon and heading, context action, four-segment workspace picker, mode-specific controls and review choice, shared brief, example action and counter, then Team list, model and spending controls, explanatory copy and Cancel/Start Team. Team rows include 21-point initial, name, role, read-only state and selection. Limit list height to min(134, 27 × people). Keep the sharing confirmation separate.
- Local code editor is 840 wide including 18 padding, split height 415, minimum editor 290, preview 300. Show **Local editor · No API calls**, Save HTML…, Run, a resizable divider, empty Live preview hint, then Cancel and Use Source. Code runs on explicit Run. Preserve unsaved editor text while switching focus.

### Working and review states

| Mode | Left track | Main region |
|---|---|---|
| [Details and results](Reference/Brief-Results.png) | 54% of body width, rows separated by 8 with 14 padding | Selected task source, request, result, recent steps, last update and per-task controls. No preview in Brief only. |
| [Playground](Reference/Playground-Review.png) | 26%, clamp to 216–315 | Parts bar 38, isolated preview or planning/empty state, bottom review 64. After completion show Original when applicable, Edit Source, Save HTML… and Refine with Team. |
| [Website](Reference/Website-Review.png) | 27%, clamp to 225–327 | Live host and Open in Tab strip 32, actual page with team pointers, bottom detail and Review action 64 or 52 compact. |
| [Studio](Reference/Studio-Review.png) | 36%, clamp to 316–456, five rows up to 118 high | One canvas on `#18191F`, plus a 68-high decision bar. [Completed canvas](Reference/Studio-Done.png) shows accepted count and export. |

Compact tracks start below 510 body height for Playground and Website, 533 for Studio. In the header put the project or task count and status totals at left, Live or Canvas / Details selector when applicable, More and New AI task at right. Keep Nova's review strip above the preview with Review Log and Take Over. The bottom strip carries Brief, applicable exports, Stop Team and Clear Finished. Finish states must keep the result reachable.

**Rows.** Use radius 12, inset 13 horizontally (10 in Studio), 9 vertically (7 compact). Selected uses accent 9% fill and 1.5 accent outline. Others use control background and a 1-point 16% secondary outline. A normal row has a 34 circle with first initial, name, role or source, current action, state pill, progress and a separate stop button. Compact layout releases avatar space. Use blue Working, orange Needs review, green Done, red Denied/Failed and secondary Queued/Idle/Stopped. Always show text. Indeterminate tasks must not invent a percentage.

| Preset | Role | Standard task accent | Studio accent |
|---|---|---|---|
| Rae | Brand and navigation | Indigo | `#A74BED` |
| Ivo | Illustration | Teal | `#147BCF` |
| Mira | Typography and copy | Pink | `#D93B73` |
| Kit | Interaction design | Orange | `#DB591B` |
| Sol | Collections and cards | Purple | `#008D74` |

Nova is an additional reviewer. A proposal must remain distinguishable from accepted work. In Studio, a draft preview may contain proposed layers. On export only accepted layers remain. In Playground pending code stays out of execution. An active website or canvas has one live host when moved between windows.

Source pointers — `AgentTaskWindow.swift`, `TeamWelcome.swift`, `TeamComposer.swift`, `PlaygroundSplit.swift`, `WebsiteSplit.swift`, `StudioSplit.swift` and their corresponding board types. The embedded editor and sample are generated from `DesignStudio/` via `Scripts/agent-studio.py`.

## 5. Nearby Projects

[Disconnected editor](Reference/Mac-Nearby.png) · [Paired revision](Reference/Mac-Paired.png) · [Mobile connection controls](Reference/iPad-mini-Nearby-MCP.png)

- Mac left side uses a bar background and 17 inset. Connection block grows during discovery. Otherwise cap it at 198 high. Below a divider show Revisions, Clear…, an empty tray or newest-first rows and the memory limit. Each row has transfer direction, title, version, peer or Unconfirmed/Delivered and time. Selected parent has 14% accent fill and radius 8.
- Disconnected offers Start Discovery. Searching shows local name, 13 semibold monospaced code, copy, peer choice and Connect. Pairing disables competing attempts. Paired shows a lock, peer, disconnect and optional reported MCP URL. Errors must leave a route to retry.
- Right side uses 13 vertical spacing. Heading New project or Draft revision N, New and conditional Use Current Task, title, segmented workspace, conditional website, brief, optional source with byte count, Save HTML and Preview. Brief height is at least 68 and capped at 105 in Playground. Source minimum height 90. Lock the mode while source or URL is present. At bottom keep the safety reminder, Open in Team and Send Revision. An incoming item only changes the list and unread state until selected.
- On mobile stack discovery and independent MCP controls in the same sheet above Share a project. Use a desktop icon for Mac and Windows, a phone for iPhone and a tablet for iPad. Include External MCP access, Allow Network Access, Network Port, live URL, copy menu and error/retry. Allow the workspace prompt above the sheet. Retain both switch preferences. The historical mobile illustration contains an example address and older footer wording. Follow the [usage guide](HOW-TO-USE.md).

## 6. Touch and resizing reference

[iPhone Start](Reference/iPhone-Start.png) · [Phone task panel](Reference/iPhone-Agent-Tasks.png) · [iPad Start](Reference/iPad-Start.png) · [iPad Studio](Reference/iPad-Studio.png)

- At mobile window width ≥740 use a scrolling strip of 185 × 36 tabs with a fixed 44-square add button, then 53-high navigation with 40-high address. Tasks, Agents or Live dock on the right at min(440, 46% of window width).
- Below 740, use the 50-high bottom toolbar with Back/Forward, New Tab, Tasks or Attention, tab switcher and More. Give tool buttons at least 44 × 44. Hide the bottom bar while editing an address or showing a panel. The lower panel uses 48% height, 78% when expanded or on a blank tab, minimum 150. Activity and transfer status remain visible.
- Start Page has its own width threshold of **over 600**. Large mark/type 62/52, small 49/42, tracking −1.8. Search height 56, radius 18. Show five or four shortcuts plus Add, white 51-square tiles radius 15. Below 480 height reduce vertical gaps and allow scrolling. Use a small standalone mark above a phone panel.
- Preserve text resizing, readable focus order, keyboard activation, named icon buttons, disabled-state explanations, contrast, screen-reader status and reduced motion. Test with the keyboard visible, rotated displays and long translated labels.

Source pointers — `iOS/Sources/FluidApp.swift`, `BrowserControls.swift`, `Tasks.swift`, `Agents.swift` and `NearbyPanel.swift`.

## 7. Compare a Windows build

Use the ten current Mac captures in this guide for geometry. They came from the native source using an isolated test process with default profiles and no personal pages. The two settings views use a test host for the real settings content. The small-window captures include title-bar height. The other references are earlier app, test and simulator captures for specific states. For differences in labels, defaults or behavior, prefer the current source, [defaults](Reference/defaults.json) and [parity checks](WINDOWS-PARITY.md).

Recreate the same state and logical size, hide the mouse, then compare content-aligned captures side by side and by overlay. Check both themes and 100%, 125%, 150% and 200% display scales. Measure bar edges, field bounds, logo silhouette, ribbon crossings, line wraps, shortcut centers, task capsule, card heights and preview splits. Record OS caption, font and native picker differences separately. Verify focus, hover, disabled, loading, empty, error, pending review and success states with the same inputs. A screenshot of the happy path alone cannot establish feature parity.

