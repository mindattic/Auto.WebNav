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
| AWN2-T5 | 2026-11-27 | feature | open | Consumers on 4.0.0 can see the gap and know how to move to 5.0.0 | — |
| AWN2-T6 | 2026-11-27 | feature | open | The documentation describes AutoWebNav 5.0.0 as it is | — |
| AWN2-T7 | 2026-11-27 | feature | open | v5.0.0 tag on the packed commit | — |
| AWN2-T8 | 2026-11-27 | feature | open | Consumers have a guide for moving between major versions | — |
| AWN2-T9 | 2026-11-27 | feature | open | One command lists which workspace projects reference which AutoWebNav version | — |
| AWN2-T10 | 2026-11-27 | docs | open | docs/overview.md: version badge 5.0.0, what changed in 5.0 (off-screen lanes wire NewWindowRequested, AWN-T15), the consumer list, pack.ps1 usage writing 5.0.0 packages. Re-filed from AWN-T12 | — |
| AWN2-T11 | 2026-11-27 | chore | open | Tag v5.0.0 on the commit the 5.0.0 packages in C:\LocalNuGet were built from (Directory.Build.props Version 5.0.0) and push the tag | — |
| AWN2-T12 | 2026-11-27 | docs | open | docs/UPGRADING.md: per major version (3, 4, 5) what changed in the public API and behaviour and what a consumer must change, read from git history; link it from README | — |
| AWN2-T13 | 2026-11-27 | feature | open | tools/consumers.ps1: scan the workspace for csproj PackageReferences to AutoWebNav / AutoWebNav.WebView2 and print repo, project and version, flagging anything below the current Directory.Build.props version; mention it in README | — |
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
