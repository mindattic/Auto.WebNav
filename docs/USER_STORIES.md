---
codex: 1
project: Auto.WebNav
code: AWN2
layer: stories
status: living
updated: 2026-11-22
---
<!-- GENERATED from MindAttic.Tickets/data/Tickets.db by `tickets db render`. Do not edit: this file is rewritten from the database; change stories and tickets with the tickets CLI. -->

# Auto.WebNav — User Stories
> ✅ done (shipped & tested) · 🟡 partial · ⬜ planned. Every ✅ cites the test.

## Priority backlog
_Nothing recorded yet._

## Tickets
> Permanent log of every change and fix — this repo's ticket system. Rows are append-only: never
> delete or reword one; only move its Status (open → closed / wont-do) and fill in Ref. Status is
> a word, not a glyph, so tickets don't count toward the story index. Keep this section last.

| ID | Date | Type | Status | Summary | Ref |
|---|---|---|---|---|---|
| AWN2-T1 | 2026-11-22 | docs | closed | Start the permanent ticket log in the ticket database | — |
| AWN2-T2 | 2026-11-22 | docs | closed | 2026-11-22 morning | — |
| AWN2-T3 | 2026-11-24 | fix | wont-do | Hunt the whole repo for real bugs with no time limit and fix every confirmed one | portfolio reset: open-ended bughunt; real bugs get their own fix tickets |
| AWN2-T4 | 2026-11-27 | feature | open | Polish and release 5.0: AutoWebNav 5.0.0 documented and tagged as the stable library | — |
| AWN2-T5 | 2026-11-27 | feature | closed | Consumers on 4.0.0 can see the gap and know how to move to 5.0.0 | children done |
| AWN2-T6 | 2026-11-27 | feature | closed | The documentation describes AutoWebNav 5.0.0 as it is | children done |
| AWN2-T7 | 2026-11-27 | feature | closed | v5.0.0 tag on the packed commit | children done |
| AWN2-T8 | 2026-11-27 | feature | closed | Consumers have a guide for moving between major versions | children done |
| AWN2-T9 | 2026-11-27 | feature | closed | One command lists which workspace projects reference which AutoWebNav version | children done |
| AWN2-T10 | 2026-11-27 | docs | closed | docs/overview.md: version badge 5.0.0, what changed in 5.0 (off-screen lanes wire NewWindowRequested, AWN-T15), the consumer list, pack.ps1 usage writing 5.0.0 packages. Re-filed from AWN-T12 | 6c93d99 |
| AWN2-T11 | 2026-11-27 | chore | closed | Tag v5.0.0 on the commit the 5.0.0 packages in C:\LocalNuGet were built from (Directory.Build.props Version 5.0.0) and push the tag | 296b77487417a55e0eb4d0ab95ce93449826eaae |
| AWN2-T12 | 2026-11-27 | docs | closed | docs/UPGRADING.md: per major version (3, 4, 5) what changed in the public API and behaviour and what a consumer must change, read from git history; link it from docs/overview.md | 6d66495 |
| AWN2-T13 | 2026-11-27 | feature | closed | tools/consumers.ps1: scan the workspace for csproj PackageReferences to AutoWebNav / AutoWebNav.WebView2 and print repo, project and version, flagging anything below the current Directory.Build.props version; mention it in docs/overview.md | d11c6106e42463136a4bb9784e1567d9f1602098 |
| AWN2-T14 | 2026-11-27 | feature | wont-do | MS-90 check #3 (exists) fails: Upgrade guide written | portfolio reset: covered by the milestone's own tasks; the check passes when they are done (steward does not re-propose a declined check ticket) |
| AWN2-T15 | 2026-11-29 | feature | closed | Replace the README-rendered GitHub Page with a marketing brochure (.github/brochure.json, shared Agency generator, MAT-T356) | 5b34b69 |
| AWN2-T16 | 2026-11-29 | chore | closed | README.md becomes the standard short pointer to the repo's MindAttic docs wiki page; its full content moves to docs/overview.md, the wiki front page (MAT-T355) | — |
| AWN2-T17 | 2026-11-30 | feature | closed | One testable page surface over WebView2 with hard timeouts, trusted input and dialog-free uploads | built: 9685ff7 (extracted from Automata); docs/overview.md |
| AWN2-T18 | 2026-11-30 | feature | closed | Drive a page without hangs, untrusted clicks or file pickers | built: 9685ff7; AWN-T2, AWN-T3 |
| AWN2-T19 | 2026-11-30 | feature | closed | As a consumer app, I want every script call and navigation to carry a hard timeout, so that a hung page or a native alert never freezes a run | built: 9685ff7; BrowserActions |
| AWN2-T20 | 2026-11-30 | feature | closed | As a consumer app, I want clicks and typing sent as trusted CDP input and read back after acting, so that widgets that ignore synthetic events still respond | built: 9685ff7; AWN-T2 (a0d178f), AWN-T3 (aa2cc90) |
| AWN2-T21 | 2026-11-30 | feature | closed | As a consumer app, I want to attach files without the Windows picker, refusing cleanly across origins, so that uploads run unattended | built: DomFileInjector; AWN-T2 (a0d178f) |
| AWN2-T22 | 2026-11-30 | feature | closed | As a consumer developer, I want logic written against IBrowserSurface with a FakeBrowserSurface, so that it is covered by NUnit without WebView2 | built: AutoWebNav.Tests; AWN-T2, AWN-T3 |
| AWN2-T23 | 2026-11-30 | feature | closed | Declutter, known folders and form helpers | built: 8bee492 (AWN-T24); 4521d4c (AWN-T23) |
| AWN2-T24 | 2026-11-30 | feature | closed | As a consumer app, I want to hide page clutter one selector at a time and resolve Windows known folders, so that automation sees a clean page and saves to the right place | built: PageDeclutter (8bee492); KnownFolders (4521d4c) |
| AWN2-T25 | 2026-11-30 | feature | closed | Elements remembered eight ways, and a person's actions recorded into steps | built: 9685ff7; RecordingBuilder |
| AWN2-T26 | 2026-11-30 | feature | closed | Find an element again after a redesign | built: 9685ff7; FingerprintResolver |
| AWN2-T27 | 2026-11-30 | feature | closed | As a consumer app, I want elements remembered by id, CSS, name, classes, XPath, ARIA, label and text and re-learned on a fallback match, so that automation survives a redesign | built: 9685ff7; FingerprintResolver |
| AWN2-T28 | 2026-11-30 | feature | closed | Spectator Mode and the portable recording format | built: RecorderSession; 4521d4c (AWN-T23) |
| AWN2-T29 | 2026-11-30 | feature | closed | As a consumer app, I want Spectator Mode to record the person's own actions into coalesced steps, saved as a portable autowebnav-recording json, so that recordings travel between apps | built: RecorderSession, RecordingBuilder; 4521d4c (AWN-T23) |
| AWN2-T30 | 2026-11-30 | feature | closed | Every host app is observable while it runs and leaves a record of its session | built: 4d6ad24 (3.0.0); b1642b5 (4.0.0) |
| AWN2-T31 | 2026-11-30 | feature | closed | Per-app CDP ports, the instance registry and session recording | built: 4d6ad24; b1642b5 |
| AWN2-T32 | 2026-11-30 | feature | closed | As the owner, I want each host app to register a localhost-only CDP port that tools/awn-observe.mjs can read, so that I can watch any app while it runs | built: 4d6ad24 (3.0.0); LiveObservation |
| AWN2-T33 | 2026-11-30 | feature | closed | As the owner, I want every host session recorded and exported through MindAttic.Export, so that each run leaves a reviewable record | built: 4d6ad24, b1642b5 (4.0.0); SessionRecording |
| AWN2-T34 | 2026-11-30 | feature | closed | Two NuGet packages on the local feed and off-screen lanes for headless runs | built: tools/pack.ps1; 296b774 (5.0.0) |
| AWN2-T35 | 2026-11-30 | feature | closed | Packed to C:\LocalNuGet; lanes stay off-screen | built: 296b774 |
| AWN2-T36 | 2026-11-30 | feature | closed | As a consumer developer, I want AutoWebNav and AutoWebNav.WebView2 packed to C:\LocalNuGet with whole-number versions, so that apps reference a stable version | built: tools/pack.ps1; 1.0.0 to 5.0.0 packages in C:\LocalNuGet |
| AWN2-T37 | 2026-11-30 | feature | closed | As a consumer app, I want off-screen WebView2 lanes to keep new windows off-screen too, so that headless runs never flash a popup | built: 296b774 (AWN-T15, 5.0.0) |
| AWN2-T38 | 2026-12-01 | feature | closed | Generalise one clicked row into a repeating-row selector and harvest every row in one pass | 9685ff7 |
| AWN2-T39 | 2026-12-01 | feature | closed | harvest.js picks a row set and its fields, generalises the selector and harvests every row, deep into frames | 9685ff7 |
| AWN2-T40 | 2026-12-01 | feature | closed | The resolver walks open and closed shadow roots and same- and cross-origin frames | 9685ff7 |
| AWN2-T41 | 2026-12-01 | feature | closed | Zoom the page with browser zoom and fail when the measured zoom differs from the one asked | 9685ff7 |
| AWN2-T42 | 2026-12-01 | feature | closed | Tick matching native and ARIA checkboxes, refusing while the page shows a processing indicator | 9685ff7 4521d4c |
| AWN2-T43 | 2026-12-01 | feature | closed | IBrowserSurfaceFactory opens one browser session per named profile, each with its own user-data folder | 9685ff7 |
| AWN2-T44 | 2026-12-01 | feature | closed | Built membrane of E2: ToolkitScripts bundles the resolver, harvest and recorder into one document-start script, and WebNavJson is the one JSON wire format fingerprints and recordings share | 9685ff7 |
| AWN2-T45 | 2026-12-01 | chore | closed | Abstract and rebuild harvest picking out of recorder.js: the pick-set and pick-field calls and the request routing (recorder.js:83-132, :198, :215) move to the harvest feature, so the recorder records and nothing else | 4d5e79d |
| AWN2-T46 | 2026-12-01 | chore | closed | Abstract and rebuild the cross-origin frame bridge: frames.js becomes one transport whose clients (resolve, actions, harvest, recorder traffic) each live with their own feature (frames.js:186, :272, :283, :323, :336) | f8e8c16 |
| AWN2-T47 | 2026-12-01 | chore | closed | Abstract and rebuild settle-waiting: BrowserActions.WaitForSettleAsync (BrowserActions.cs:249-261), which polls the processing check, moves beside BrowserFormHelpers, so BrowserActions holds only F1.1 page control | a854758 |
| AWN2-T48 | 2026-12-01 | chore | closed | Abstract and rebuild lane observation: OffscreenWebView2Factory takes an injected per-session hook instead of LiveObservation directly (OffscreenWebView2Factory.cs:32, :66, :116, :149) | 13d3964 |
| AWN2-T49 | 2026-12-01 | chore | open | Delete the drifted .claude/hooks/quickload-on-do.ps1 and .claude/settings.json (which holds only that hook), so mindattic-agent-standard shared hook serves this repo | — |
| AWN2-T50 | 2026-12-01 | chore | closed | Remove stale references: .gitignore:18-19 (tools/verify-ui.mjs, an Automata file), stability.js:19 (tools/collect-names.mjs, Automata), and the TypeTextAsync doc comment orphaned on PressEnterAsync (WebView2BrowserSurface.cs:202-207) | 587c5e9 |
| AWN2-T51 | 2026-12-01 | fix | closed | BrowserFormHelpers parses EvalAsync results with GetProperty and no guard (BrowserFormHelpers.cs:30-33, :59-62); a script that throws returns null, so the helpers throw InvalidOperationException through WaitForSettleAsync | d4e2b16 |
| AWN2-T52 | 2026-12-01 | fix | closed | WebView2BrowserSurface.InjectFileAsync drops its token and skips WithTimeout (WebView2BrowserSurface.cs:135-136); DomFileInjector makes up to 11 CDP calls and a Task.Delay(1000) with neither (DomFileInjector.cs:46-49, :64), against the closed story AWN2-T19 | 6b2ad20 |
| AWN2-T53 | 2026-12-01 | feature | open | Membrane of E5: the overview (F5.1) and the tag (F5.2) meet at one commit: v5.0.0 points at the commit whose docs/overview.md describes 5.0.0 and whose Directory.Build.props built the 5.0.0 packages on C:\LocalNuGet | — |
| AWN2-T54 | 2026-12-01 | feature | closed | Membrane of E6: the upgrade guide (F6.1) and the consumer version script (F6.2) meet in one flow: tools/consumers.ps1 flags each workspace project behind 5.0.0, and docs/UPGRADING.md has the section that project needs; docs/overview.md links both | d19b7a3 |
| AWN2-T55 | 2026-12-03 | chore | closed | Commit the regenerated docs/USER_STORIES.md before the workspace reset (MAT-T541) | ea28a87 |
| AWN2-T56 | 2026-12-03 | chore | open | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | — |
| AWN2-T57 | 2026-12-03 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| AWN2-T58 | 2026-12-07 | feature | open | A CDP-backed IBrowserSurface drives an Electron webContents (or any Chromium page on a localhost CDP port) the way WebView2BrowserSurface drives WebView2, so apps moving to Electron keep Auto.WebNav automation (MAT-T587, needed by JobHunt JH-T148) | — |
| AWN2-T59 | 2026-12-07 | chore | open | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | — |
| AWN2-T60 | 2026-12-19 | feature | closed | AutoWebNav registers Live Observation panes and attaches SessionRecording over a localhost CDP page target without WebView2, for PlayPublish's Electron UiHost (PP-T19) | d19b7a3 |
| AWN2-T61 | 2026-12-19 | feature | wont-do | AutoWebNav registers Live Observation panes and attaches SessionRecording over a localhost CDP page target without WebView2, for PlayPublish's Electron UiHost (PP-T19) | — |
| AWN2-T62 | 2026-12-22 | fix | closed | tools/consumers.ps1 takes over two minutes because it walks every folder of every repo; it lists each repo's tracked projects through git instead, and the overview's consumer table names all six consumers | ac67920 |
