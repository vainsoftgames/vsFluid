# How to use vsFluid

[Start here](README.md) · [Design reference](DESIGN.md) · [Windows feature checklist](WINDOWS-PARITY.md)

This guide covers vsFluid 0.22.0 on Mac, iPad and iPhone. Use it to exercise the same workflows on Windows as they become available. Desktop menu names and shortcuts below are from the Mac.

## Start with a working example

1. Launch vsFluid. On the Start Page, choose **Agent Tasks** near the bottom. On Mac you can also press **⇧⌘J**. On mobile, use **More → Agent Tasks**.
2. Choose **Try the Studio demo**. Rae, Ivo, Mira, Kit and Sol assemble the Alpine light travel site. This example runs locally. You can leave external access off and skip provider setup.
3. Select a designer, watch the layers appear, then inspect the result. For hands-on review, switch off Nova's Studio layer reviews in **Settings → Agents → Providers** on Mac or **Settings → Providers & Spending** on mobile before starting. Accept one group, deny another and check which layers remain. **Next Review** on Mac moves to the next waiting designer.
4. Choose **Open in Tab** for the large canvas. Once the accepted layers are ready, use **Copy HTML** and save the text to keep a working copy. **Copy Results** collects the team's report. Save anything you want before **Clear Finished** or a new run.

[Review in progress](Reference/Studio-Review.png) · [Accepted design](Reference/Studio-Done.png) · [iPad layout](Reference/iPad-Studio.png)

## Find your way around

| I want to… | Mac | iPhone or iPad |
|---|---|---|
| Browse or search | Select either search field or press **⌘L** | Tap the Start Page field or the address above a page |
| Switch or find a tab | Select a tab or use the chevron beside the tabs | Tap the tab count and search, or use the wide tab strip |
| Change browser settings | **vsFluid → Settings…**, **⌘,** or the ellipsis | **More → Settings** |
| See bookmarks | Book icon next to the address | **More → Bookmarks & History** |
| Start work on the open site | **Run Team** or **⇧⌘K** | **More → Run Team on This Tab** |
| Talk or type to Live | **Live** or **⇧⌘G** | **More → Live** |
| Connect a separate client | **Agents** or **⇧⌘A** | **More → Agents** or **More → Nearby Projects** |
| Send a project | **Browse → Nearby Projects…** or the task window | **More → Nearby Projects** |
| Review site requests | Bell or the Dock menu | **More → Needs Attention** |

**Agent Tasks** is where you create and review work. **Agents** manages external clients, messages and permissions. **Live** has a separate voice connection. **Nearby Projects** moves editable snapshots between devices. You can use each independently.

### Browse and organize

- Enter a hostname, a complete HTTP(S) address or a search phrase. For a local development site include its port. **Settings → Search** selects DuckDuckGo, Google, Bing, Brave or Ecosia. Typing matches local history. Continue typing to replace a highlighted suffix, use ↑ or ↓ and Return to accept a suggestion, or Esc to dismiss it.
- Select the star to add or remove the current address. **Add** on the Start Page lets you enter a name and address. Right-click or hold a shortcut to open it separately or remove it. Use **General** for appearance, homepage, new windows, new tabs and shortcut visibility.
- **+** creates a tab. On Mac, right-click a tab and choose **Move Tab to New Window** to preserve the live page, form and back stack. Leave another tab in the original window and exit fullscreen first. New windows and moves on iPad require multiple-window support. Personal windows share bookmarks, sign-ins and settings.
- **Reopen Closed Tab** reopens an eligible personal address in a fresh tab. It cannot recover form state. The last ten eligible individual closures are remembered while running. Closing a whole window, closing agent pages and closing links with queries or fragments do not add entries.
- **Find on Page** searches within the page. Use Return or the arrows to move through matches and Esc to close. Use **Websites** for page zoom, JavaScript, pop-ups, autoplay and site data. Removing website data can sign you out.
- **History** holds up to 500 personal addresses. It starts off in the Apple Store and mobile editions. For a URL with a query or fragment, only the site is kept. Pausing history hides suggestions and clears reopen entries. Clearing history also erases saved visits. Existing tabs, bookmarks and cookies remain.

### Watch a stream or transfer a file

Use the site's player for video. Leave fullscreen with Esc on desktop. Switching tabs exits fullscreen. For a monitoring page, choose **Keep WebRTC Active** from the tab menu. The waveform marks a tab kept running behind another tab. This can consume extra power and bandwidth. Closing the tab stops it. Mobile devices can suspend the entire app.

For uploads, select the file yourself in the system picker. The site may read it immediately. For downloads, approve the destination on Mac or confirm saving to **On My iPhone/iPad → vsFluid → Downloads**. Use the toolbar status to cancel or choose **Saved** to reveal the file on Mac or export a copy on mobile. If an agent requests a transfer, **Attached** means the file reached the page. Check the page for a remaining submit step.

### Handle attention requests

A personal tab can display a red dot or count. The bell groups attention across windows. A count takes you to the site. For a specific request, choose **Approve…** or **Deny…**, inspect the site and details, then confirm. Cancel keeps the request pending. For vsCode, open the matching chat if its approval card is missing. The approval applies once.

Right-click a tab to mute its badges. In **Settings → Tabs**, control badges, the app icon total and optional silent alerts. Duplicate pages from one origin contribute the largest count for that origin. Closing the page stops its alerts.

### Sign in safely

- **Mac with the signed vsPass pair** — Open a personal HTTPS login page. Choose the teal key or **⇧⌘P** and check the origin. **Save or Update Login…** can save only or save and fill. Choose **Fill Password** to enter credentials or **Sign In** for a supported same-origin form. Confirm with the system. For a configured verification code choose **Fill 2FA Code**. Server entries are read-only here.
- **iPhone and iPad** — Choose **More → Passwords & Codes** on a personal HTTPS page. Save, update, fill, submit, configure a verification code or delete the site's login. These logins use this device's Keychain and owner authentication. They are independent of the Mac vault.
- **Auto-login** — Enable it for a trusted page before signing in. Future visits to that host, port and path can offer the selected account with owner approval. Remove that rule under Auto-login or forget the rules in Settings. For an unsupported form or passkey, use system AutoFill or a supported browser. Agent tabs cannot use the vault.

## Start your own team

1. Open **Settings → Agents → Providers** on Mac or **Providers & Spending** on mobile. Select OpenAI, Anthropic or Google and a model. Enter the corresponding project key in the secure setting or configure the supported vsPass service. The signed Mac pair also supports a limited Connected App grant. Keys for Live and organization spending have separate controls.
2. Open **Agent Tasks**. Choose the workspace below. Use **Use Example** to get started or write your own brief. Keep private data and keys out of briefs, code and page text.
3. Choose up to five enabled profiles. Use **Profiles** to adjust roles, instructions, sites, interaction, capture and diagnostics. Choose manual review for sensitive work. Choose a per-team **Custom USD** limit if desired. **No limit** is the initial setting.
4. Choose **Start Team**. If setup is missing, open **Provider Settings** and return to the draft. Review the provider, selected people, page access, shared material and potential cost before **Share and Start**.
5. Watch the progress rows and choose a row for details, milestones and its result. Approve or deny the displayed proposal, stop one task or **Stop Team**. Closing the Mac task window leaves work running. Stopping cannot undo a dispatched action or provider charge.

| Workspace | A useful first exercise | How to check the result |
|---|---|---|
| **Playground** | Ask for a drawing app with a mirror toggle, a color picker and Clear. Choose one to five profiles with interaction enabled. | Watch **Live** in the task window, then try every control. Use **Edit Source → Run Changes**, **Refine with Team**, **Copy HTML** or **Save HTML** where available. |
| **Website** | Open a site and choose **Run Team** to work with your existing session. Ask the team to identify one usability issue without submitting changes. | Inspect the actual page in **Live**, select an agent and review the next action. **Use Address** starts fresh. **Separate tabs** gives each member an independent session. |
| **Ridgeline Studio** | Select five interaction-enabled designers. Describe a new theme for the 14-layer Alpine site. | Open **Canvas**, inspect each layer group and review its values. Use **Open in Tab** and copy accepted HTML. |
| **Brief only** | Ask for five independent suggestions for a trail guide. | No website is opened. Review each response, then copy the accepted results. |

### Try the code editor for free

Choose **Playground → Start with Code**. Paste the following local example and press **Run** (⌘R on Mac). Click twice and verify that the label reaches 2.

```html
<!doctype html>
<button id="counter">0</button>
<script>
  const button = document.getElementById("counter")
  button.onclick = () => { button.textContent = Number(button.textContent) + 1 }
</script>
```

**Use Source** attaches the code to a team draft. You still control the sharing step. Preview blocks external resources, navigation, submissions and file pickers. Review exported HTML before opening it outside that environment.

The Start Page **Playground** opens the builder. The similarly named **Open MCP Test Form** is a separate offline mission form for automation testing. On mobile it is available in **Website → Use Offline Playground**.

### Manage reviews and spending

**Nova · Creative Director** can check individual contributions using the team's model. Playground and Studio start with Nova enabled. Website review starts with you. **Review Log** shows reasons and referrals. **Take Over** sends remaining decisions to you. Test the assembled app yourself, especially its buttons and forms. In the Studio demo the review runs locally.

A built-in proposal expires after 15 minutes. A changed target may require review again. Website submissions, file transfers and sensitive actions need your decision. Separate tabs can repeat the same action independently. Avoid using them for a shared transaction.

Use **Brief** to inspect the assignment and estimate. Nova's calls count toward the team limit. An estimate can stop a run early. The monthly allowance is tracked separately, resets in UTC and can include **Other usage this month**. An optional read-only OpenAI organization costs connection can replace local estimates when available. External clients and Live have their own usage. Check your provider for actual charges.

## Work on another device with Nearby Projects

1. Keep both copies of vsFluid visible on the same trusted local network. On Mac choose **Browse → Nearby Projects… → Start Discovery**. On iPad or iPhone choose **More → Nearby Projects** and enable the first switch. Allow local network access when prompted. Project exchange works with MCP off.
2. On one device select the temporary name shown by the other. Enter the code displayed on the other screen. Choose **Connect** and verify the peer name. Discovery stops and the code expires once paired.
3. Make a new project or choose **Use Current Task**. Review the title, workspace, brief and any HTML or site address. Only Playground carries source. Website accepts a clean HTTPS address without login details, query or fragment. Remove secrets and private content.
4. Select **Send Revision** and confirm the recipient if prompted. **Delivered** is a receipt. **Unconfirmed** means a receipt hasn't arrived. Check the other device before resending.
5. Select the received row to prepare the next version. Preview only when ready via **Preview… → Run** on Mac or **Run Isolated Preview** on mobile. **Open in Team…** or **Use in Agent Tasks** prepares a draft. You still decide whether to send anything to a provider.
6. Edit and send the revision back. Verify the same title, the next version number and the receipt. Save HTML or copy important work before clearing the list or quitting.

This is a snapshot workflow. Simultaneous changes create independent versions. Each app retains up to 12 recent transfers in memory. Mobile can keep a draft per window. Closing the Mac sharing window, disconnecting or backgrounding the mobile app ends the link. Start again with a fresh code. Pairing never transfers cookies, live tabs, workspace grants or an MCP token.

[Mac project editor](Reference/Mac-Nearby.png) · [Connected with a revision](Reference/Mac-Paired.png)

## Connect an external MCP client

### Desktop helper

1. Open **Agents**. For a private temporary workspace choose **Copy Config**. For saved permissions use **Settings → Agents → Profiles → Copy MCP Config**. Use a shared team only when the clients should see the same agent pages.
2. Add the complete stdio entry to your client and restart that client. Recopy the path if you move the Mac app. Keep vsFluid running and enable **External MCP access**. The Mac helper starts with access off each launch.
3. Ask your client to list its tabs with `browser_tabs`. Read the workspace prompt. Approve only a connection you initiated and recognize. An empty list is a successful response for an empty private workspace.
4. For an offline test, ask it to open `vsfluid://playground`, read the form with `browser_snapshot`, fill a mission name, select a depth and report the result. Check any submission request before confirming. Your personal tabs should remain absent from the client's tab list.

### iPhone and iPad, including Sola

1. Open **More → Nearby Projects**. **External MCP access** and **Allow Network Access** are right there and in **Agents**. For a client on the same device, device-only access is sufficient. For another machine, enable network access on a trusted LAN. A project pairing is optional.
2. To keep a stable network configuration, choose **Network Port → Fixed**, retain the active port or enter a free port from 1 through 65535, then **Save**. Saving the active port keeps its token. Changing ports issues a new one. **Automatic** can pick a new port and token whenever the listener restarts.
3. Choose **Copy MCP Configuration → Private client**, **Shared team** or an enabled profile. Regular copy is local to the device and expires from the clipboard after two minutes. For a nearby Mac, the network menu also offers **Copy with Universal Clipboard**. Treat the configuration like a password.
4. In Sola open the device actions menu, choose **vsFluid MCP → Paste and connect** the first time, then return to vsFluid. On iPad keep both apps visible. Review the named request over Nearby Projects. **Allow Access and Capture** includes capture permission. If another alert is ahead of it, finish that alert first.
5. Verify an actual operation such as **list agent tabs**. A tool list alone does not test workspace access. If Sola reports a saved but paused configuration use **Reconnect vsFluid**. A client can resume a still-valid session. A new session asks for workspace approval again.

**What persists.** Mobile remembers the access switches across app launches. A fixed network token lives in Keychain. Client session grants remain temporary. On the tested iPhone, Sola build 35 retained its settings but started paused and requested approval again after manual reconnect. Do not count on an unattended reconnect.

**What is exposed.** Device-only uses loopback. Network mode listens on `0.0.0.0` and shows the actual Wi-Fi or Ethernet address to use. LAN MCP uses unencrypted HTTP. Keep it off public networks. Bonjour announces the port. Project pairing uses a separate encrypted connection. Neither discovery mechanism publishes the bearer token.

**Disconnect or recover.** Turn off **Allow Network Access** to return to device-only access. Turn off **External MCP access** to disable both. To invalidate previously copied fixed configurations choose **Network Port → Reset Network Token** and recopy. Changing mode invalidates session grants. If the device sleeps, return vsFluid to the foreground.

### Work with multiple clients

- **Send a message.** Choose an active recipient in Agents. Type or use **Dictate**, then stop, edit and **Send**. Dictation depends on an installed language and stops after 55 seconds. A recipient must poll `browser_inbox`. Watch **Queued → Retrieved → reply**. Only the submitted text is queued.
- **Assign work.** Open **Agent Tasks → Assign to MCP Clients…** or find it under **More**. Select recent clients and send a brief. The client must accept it before the queued row advances. Try **MCP approval practice** on Mac with external access enabled to see five scripted clients without any paid model.
- **Review.** A client checkpoint expires after five minutes. A browser action expires after 45 seconds. Approval applies to one request. **Deny** or **Stop Task** releases claims and blocks more work from that connection until **Allow New Work** or a fresh assignment.
- **Coordinate.** Shared agents can post a note, send another client a direct message, claim an agent tab or hand it off with a note. A claim lapses after two idle minutes. Use **Release** for a stuck claim. Private clients stay separate. Messages and website content cannot grant permission.
- **Capture.** A permitted client can capture the focused agent page or request a silent viewport recording. Inspect the page first. Images can reveal form values. A red stop control appears during recording. Changing tabs ends the recording. On Mac use **Reveal Last Recording**. Mobile and Apple Store editions request a separate decision for each video.
- **Clean up.** Disable external access to disconnect clients. Close the last tab in a workspace to discard its temporary website data. Choose memory-only storage before opening new agent pages if desired. Optional **Settings → Agents → Activity** keeps up to 250 tool events. Disabling the history erases it.

## Use Live for voice, text and browser control

1. Use **Settings → Live** to save a separate OpenAI project key or a supported signed-pair credential. On Mac adjust reply volume and choose **Test Speaker**. Select **Patient**, **Balanced** or **Quick** reply timing.
2. Open **Live**, choose whether to enable **Browser Control**, then **Start Voice Call**. Authorize the microphone if you wish to proceed. Use captions and typed messages during the call. **Mute** leaves the call connected. **Reconnect Audio** can help after a change of output device.
3. To discuss a personal HTTPS page, hide sensitive values first and select **Share This Tab**. Watch the orange indicator. **Stop Sharing**, navigation or changing tabs ends the image stream. Content already shared may remain in the conversation.
4. With control enabled, try “Open wikipedia.org” or “Click English.” For a sensitive action or submission, use **Allow Once** or **Deny** in the panel within a minute. A spoken answer cannot grant permission. Passwords, verification fields, payment details and files need manual handling.
5. Use **Pause Control** to cancel a pending action or **Resume Here** after changing tabs. **Correct YouTube search…** lets you fix a misheard name. **Fast** changes speaking pace. Optional priority for supported delegated requests is a separate cost choice. A spoken acknowledgment alone does not confirm success.
6. **End Call** to finish. Closing Live or switching to Agents ends the call. Closing the panel clears captions. Voice, shared images and delegated requests can incur charges.

## When something fails

| Symptom | Check |
|---|---|
| Missing device | Keep both apps in front, restart discovery, allow Local Network access and check Wi-Fi isolation. For a compatible Windows PC, use Mac build 39 or iOS build 45 or later. Look for a desktop named like `vsFluid Windows A0B1C2`. |
| Device found, code rejected | Enter the current code from the peer you selected. Connect from one side only. Reopening discovery replaces the code. |
| Cannot send a revision | Enter a title and content, clear fields belonging to another workspace, remove credentials, clean the URL or shorten the HTML. |
| MCP port unknown | On a Mac in the extracted project run `xcrun swift iOS/Tools/DiscoverMCP.swift` to resolve advertised addresses. Verify the device before sending credentials. The project pairing port serves a different purpose. |
| No MCP URL or port busy | Confirm the network switch, join Wi-Fi or Ethernet and choose **Retry MCP Connection**. A saved fixed port stays selected after a bind failure. A changed IP requires an updated URL. |
| Tool list works, first action stalls | Bring vsFluid forward, finish any other alert and check for the connection prompt. Expired requests grant nothing. Retry the operation once the app can present the prompt. |
| Missing app preview | Wait for the accepted base markup, check Review Log and try **Run**. The isolated preview cannot load remote scripts, images or fonts. |
| Team won't start | Open a browser window, finish the current team or recording, verify the model and credential, check profile count and permissions, then inspect the budget. |
| A click appears ineffective | Inspect a fresh snapshot. A changed document, frame boundary, canvas-only UI or required physical gesture can require manual input. Verify the page before repeating a submission. |

