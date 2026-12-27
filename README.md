# vsFluid for Windows

A lightweight browser for people and AI agents. Browse in personal tabs, connect an MCP client to an isolated agent workspace, or try the offline Studio demo.

[Windows setup](WINDOWS.md) · [Performance audit](WINDOWS-AUDIT.md) · [All screenshots](docs/previews/)

[![vsFluid Start Page in dark mode with site shortcuts and Agent Tasks](docs/previews/start-dark.png)](docs/previews/start-dark.png)

| Light mode | Agent Tasks · Alpine light demo |
| --- | --- |
| [![Start Page in light mode](docs/previews/start-light.png)](docs/previews/start-light.png) | [![Offline Studio demo with an alpine landscape](docs/previews/tasks.png)](docs/previews/tasks.png) |
| **Appearance and search** | **History and autocomplete** |
| [![Theme and search engine preferences](docs/previews/settings.png)](docs/previews/settings.png) | [![Controls for local address suggestions and clearing history](docs/previews/settings-history.png)](docs/previews/settings-history.png) |

## Windows handoff and source backup

**Reference version 0.22.0** · macOS build 39 · iOS and iPadOS build 45

Open this folder in Codex on Windows. Keep the ZIP as a reference copy and build Windows in a separate working folder. The guides and screenshots also work without extracting the ZIP.

| Read | What you get |
|---|---|
| [DESIGN.md](DESIGN.md) | Native screens, light and dark colors, measurements, vector paths, waves, layout rules, small windows and review states |
| [HOW-TO-USE.md](HOW-TO-USE.md) | A working first exercise, everyday browsing, all four team modes, messages, Live, Nearby Projects, MCP, recovery and consent |
| [WINDOWS-PARITY.md](WINDOWS-PARITY.md) | 60 acceptance checks, proposed Windows shortcuts, source and test pointers, protocol details and platform differences |
| [Reference/defaults.json](Reference/defaults.json) | Default browser options, five preset profiles and 24 model entries exported from the Swift source. Rates are the app's built-in USD estimates per million text tokens at this snapshot. Verify before shipping. |
| [Reference/mcp-tools.json](Reference/mcp-tools.json) | The complete 55-tool MCP catalog, including field definitions, limits and annotations |
| [Reference/nearby-v1.json](Reference/nearby-v1.json) | Six sample Swift Codable packets, including a revision, receipt, reply, optional address and withdrawal |

## Start a Windows Codex project

Extract the archive to a short local path, for example `C:\Reference`. Add the extracted `vsFluid` folder as a reference alongside a separate empty Windows project. A suggested opening request follows.

> Build a native Windows desktop version of vsFluid. Read Docs/README.md, Docs/DESIGN.md, Docs/HOW-TO-USE.md and Docs/WINDOWS-PARITY.md in the reference tree. Treat the Mac desktop as the visual baseline, use the mobile network MCP controls for the optional network mode, and keep the Apple source untouched. Reproduce the Start Page using the supplied geometry. Implement functional browsing and the offline demo before connecting external services. Work through every numbered acceptance check. Compare screenshots and test real behavior, including negative cases. Keep a record of verified matches, platform adaptations and gaps. Flag any Apple-side compatibility work separately.

Begin with [desktop light](Reference/Mac-Start.png), [desktop dark](Reference/Mac-Dark.png), [Agent Tasks](Reference/Mac-Tasks.png) and [Nearby Projects](Reference/Mac-Nearby.png). The current native sources and tests take precedence over historical screenshots, older benchmark descriptions and store copy. The preset JSON describes this version. Refresh it when changing defaults.

**Compatibility.** Mac 39 and iOS 45 accept Windows peers. Advertise a fresh name like `vsFluid Windows A0B1C2` and repeat it in the v1 hello. See the [interop tests](WINDOWS-PARITY.md#4-nearby-projects-interoperability). Live Windows testing remains open. A saved Sola configuration can outlive an approved MCP session. Test reconnection explicitly and retain user approval for new sessions.

## Verify and restore a snapshot

A published folder has a timestamped ZIP, its `.zip.sha256` checksum, `FILES.sha256` with one hash per extracted file, and this complete documentation folder laid out beside the ZIP. Inside the archive the top-level directory is `vsFluid`. Its `Docs` directory is the same handoff. Timestamps in folder names are UTC.

**On Windows** open PowerShell in a local copy of one dated snapshot. This example checks the ZIP before extracting to a new folder, then checks every restored file.

```powershell
$ErrorActionPreference = 'Stop'
$zip = Get-Item -Path '.\vsFluid-*.zip'
$expected = (Get-Content -LiteralPath ($zip.FullName + '.sha256') -Raw).Substring(0, 64)
if ((Get-FileHash -LiteralPath $zip.FullName -Algorithm SHA256).Hash -ne $expected) {
    throw 'ZIP checksum mismatch'
}
$restore = Join-Path $PWD 'Restored'
if (Test-Path -LiteralPath $restore) { throw 'Choose an empty restore location' }
Expand-Archive -LiteralPath $zip.FullName -DestinationPath $restore
foreach ($line in Get-Content -LiteralPath '.\FILES.sha256' -Encoding UTF8) {
    $file = Join-Path $restore $line.Substring(66)
    if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $line.Substring(0, 64)) {
        throw "Mismatch in $file"
    }
}
```

**On Mac** from a local copy of one dated snapshot, use a fresh destination so existing work stays intact.

```sh
shasum -a 256 -c vsFluid-*.zip.sha256 &&
mkdir Restored &&
unzip -q vsFluid-*.zip -d Restored &&
(cd Restored && shasum -a 256 -c ../FILES.sha256)
```

The source tree contains the Mac browser and helper, shared Nearby transport, iPhone/iPad project, resources, generators, test fixtures, benchmark results, store support files, Studio and MiniTube. Compiled output in `.build` and `dist`, caches, logs, user-specific Xcode files, local environment files and signing material are excluded. Browser profiles, installed apps, saved passwords, device state and external sibling projects are outside this backup. For Apple rebuild instructions use the extracted `README.md` and `iOS/README.md`.

## Make another backup on the Mac

From the project root run `python3 -B Scripts/archive-source.py` for a local dated snapshot in `.build/archives/`. Add `--publish` to build a new snapshot and copy it to the mounted SMB folder `/Volumes/vsEarth/projects/vsFluid`. Review inputs before publishing. The script selects project paths, filters sensitive filenames, rejects symbolic links and checks for Windows name conflicts. It cannot detect arbitrary credentials embedded in source. Update the include list for any new top-level project directory.

Publication verifies extracted bytes against the source and reads back every copied file from SMB before renaming the new folder. A `.partial` directory is incomplete. Earlier snapshots remain in place. Backups run on demand. No automatic schedule or deletion policy is enabled.

