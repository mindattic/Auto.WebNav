# Code ledger: Auto.WebNav

Every tracked source file and the ticket in this repo's tree that accounts for it (MAT-T484; method:
`mindattic-agent-standard/docs/build-up.md`). Regenerate with
`tickets ledger Auto.WebNav`. Rows marked `assigned`
are written by agents and kept on regeneration; a folder row (ending in `/`) covers every file under it.

**Accounted: 46 of 46 files (100%).** Unseated: 0. Unaccounted: 0.

## Assigned

| Path | Ticket | How | Note |
|---|---|---|---|
| `.claude/hooks/quickload-on-do.ps1` | AWN2-T49 | assigned | drifted copy of the agent standard's shared hook; removal (R14, PL-T70) |
| `.claude/settings.json` | AWN2-T49 | assigned | holds only the local hook's registration; removed with it |
| `.github/` | AWN2-T34 | assigned | vendor: Agency brochure workflow and its config (AWN2-T15, parented only in MAT-T356, R73) |
| `AutoWebNav.slnx` | AWN2-T34 | assigned | build |
| `AutoWebNav.Tests/AutoWebNav.Tests.csproj` | AWN2-T22 | assigned | build |
| `AutoWebNav.Tests/BrowserActionsTests.cs` | AWN2-T18 | assigned | follows BrowserActions (old-prefix credits AWN-T2/T3, R23) |
| `AutoWebNav.Tests/Fakes/FakeBrowserSurface.cs` | AWN2-T22 | assigned | the story names it |
| `AutoWebNav.Tests/FingerprintResolverTests.cs` | AWN2-T27 | assigned | history credit stood |
| `AutoWebNav.Tests/InstanceRegistryTests.cs` | AWN2-T60 | assigned |  |
| `AutoWebNav.Tests/KnownFoldersTests.cs` | AWN2-T24 | assigned |  |
| `AutoWebNav.Tests/PageDeclutterTests.cs` | AWN2-T24 | assigned |  |
| `AutoWebNav.Tests/RecordingBuilderTests.cs` | AWN2-T29 | assigned |  |
| `AutoWebNav.Tests/RecordingExportTests.cs` | AWN2-T29 | assigned |  |
| `AutoWebNav.Tests/WebNavJsonTests.cs` | AWN2-T44 | assigned | tests the JSON wire and the bundle (the membrane's files) |
| `AutoWebNav.WebView2/AutoWebNav.WebView2.csproj` | AWN2-T36 | assigned | build |
| `AutoWebNav.WebView2/CdpAttachment.cs` | AWN2-T60 | assigned | recording a page over its DevTools port |
| `AutoWebNav.WebView2/DomFileInjector.cs` | AWN2-T21 | assigned | dialog-free upload |
| `AutoWebNav.WebView2/ILaneObserver.cs` | AWN2-T48 | assigned | what a lane tells an observer |
| `AutoWebNav.WebView2/LiveObservation.cs` | AWN2-T32 | assigned | history credit to T33 wrong; T32 names it |
| `AutoWebNav.WebView2/OffscreenWebView2Factory.cs` | AWN2-T37 | assigned | off-screen lanes; observation reaches it only through ILaneObserver (AWN2-T48) |
| `AutoWebNav.WebView2/RecorderSession.cs` | AWN2-T29 | assigned | the WebView2 side of recording a person |
| `AutoWebNav.WebView2/SessionRecording.cs` | AWN2-T33 | assigned | history credit stood on reading |
| `AutoWebNav.WebView2/WebView2BrowserSurface.cs` | AWN2-T18 | assigned | timeouts, trusted input, upload, zoom; fix AWN2-T52 follows |
| `AutoWebNav/AutoWebNav.csproj` | AWN2-T36 | assigned | build |
| `AutoWebNav/BrowserActions.cs` | AWN2-T18 | assigned | F1.1 actions only since AWN2-T47 |
| `AutoWebNav/BrowserFormHelpers.cs` | AWN2-T42 | assigned | checkbox ticking and the processing check; fix AWN2-T51 follows |
| `AutoWebNav/CdpBrowserSurface.cs` | AWN2-T58 | assigned | the page seam over a DevTools port |
| `AutoWebNav/CdpConnection.cs` | AWN2-T58 | assigned | the connection the surface and CdpAttachment share |
| `AutoWebNav/ElementFingerprint.cs` | AWN2-T27 | assigned | history credit stood on reading |
| `AutoWebNav/FingerprintResolver.cs` | AWN2-T27 | assigned | history credit stood on reading |
| `AutoWebNav/IBrowserSurface.cs` | AWN2-T18 | assigned | the page seam; every member serves F1.1's stories (timeouts, input, upload, zoom AWN2-T41) |
| `AutoWebNav/IBrowserSurfaceFactory.cs` | AWN2-T43 | assigned | profile-keyed sessions |
| `AutoWebNav/InstanceRegistry.cs` | AWN2-T60 | assigned | the Live Observation registration without WebView2 |
| `AutoWebNav/KnownFolders.cs` | AWN2-T24 | assigned | old-prefix credit AWN-T23 was a bughunt (R23) |
| `AutoWebNav/PageDeclutter.cs` | AWN2-T24 | assigned | old-prefix AWN-T24 describes it (R23) |
| `AutoWebNav/Recording/` | AWN2-T29 | assigned | steps, events, builder and export of a recording |
| `AutoWebNav/Scripts/act.js` | AWN2-T46 | assigned | actions forwarded into a cross-origin frame |
| `AutoWebNav/Scripts/closed.js` | AWN2-T40 | assigned | closed shadow-root registry |
| `AutoWebNav/Scripts/fingerprint.js` | AWN2-T27 | assigned | history credit stood on reading |
| `AutoWebNav/Scripts/frames.js` | AWN2-T46 | assigned | the frame transport, no feature logic |
| `AutoWebNav/Scripts/harvest.js` | AWN2-T39 | assigned | row harvesting |
| `AutoWebNav/Scripts/pick.js` | AWN2-T45 | assigned | one-shot harvest picking |
| `AutoWebNav/Scripts/recorder.js` | AWN2-T29 | assigned | recording only since AWN2-T45 |
| `AutoWebNav/Scripts/resolver.js` | AWN2-T26 | assigned | the T27 cascade plus the shadow and frame walk (AWN2-T40): one feature |
| `AutoWebNav/Scripts/stability.js` | AWN2-T25 | assigned | one id/class stability rule used by F2.1 and F2.3: one reason to change (R1) |
| `AutoWebNav/Scripts/ToolkitScripts.cs` | AWN2-T44 | assigned | built membrane of E2: the document-start bundle |
| `AutoWebNav/WebNavJson.cs` | AWN2-T44 | assigned | built membrane of E2: one JSON wire for fingerprints and recordings |
| `Directory.Build.props` | AWN2-T36 | assigned | build: version and package metadata |
| `NuGet.config` | AWN2-T36 | assigned | build |
| `tools/awn-observe.mjs` | AWN2-T32 | assigned | the story names this tool |
| `tools/pack.ps1` | AWN2-T36 | assigned | packs to C:\LocalNuGet |

## Every file

| Path | Status | Ticket | From | Other tickets in its history |
|---|---|---|---|---|
| `.claude/hooks/quickload-on-do.ps1` | accounted | AWN2-T49 | assigned |  |
| `AutoWebNav.Tests/BrowserActionsTests.cs` | accounted | AWN2-T18 | assigned |  |
| `AutoWebNav.Tests/Fakes/FakeBrowserSurface.cs` | accounted | AWN2-T22 | assigned |  |
| `AutoWebNav.Tests/FingerprintResolverTests.cs` | accounted | AWN2-T27 | assigned |  |
| `AutoWebNav.Tests/InstanceRegistryTests.cs` | accounted | AWN2-T60 | assigned |  |
| `AutoWebNav.Tests/KnownFoldersTests.cs` | accounted | AWN2-T24 | assigned |  |
| `AutoWebNav.Tests/PageDeclutterTests.cs` | accounted | AWN2-T24 | assigned |  |
| `AutoWebNav.Tests/RecordingBuilderTests.cs` | accounted | AWN2-T29 | assigned |  |
| `AutoWebNav.Tests/RecordingExportTests.cs` | accounted | AWN2-T29 | assigned |  |
| `AutoWebNav.Tests/WebNavJsonTests.cs` | accounted | AWN2-T44 | assigned |  |
| `AutoWebNav.WebView2/CdpAttachment.cs` | accounted | AWN2-T60 | assigned |  |
| `AutoWebNav.WebView2/DomFileInjector.cs` | accounted | AWN2-T21 | assigned |  |
| `AutoWebNav.WebView2/ILaneObserver.cs` | accounted | AWN2-T48 | assigned |  |
| `AutoWebNav.WebView2/LiveObservation.cs` | accounted | AWN2-T32 | assigned |  |
| `AutoWebNav.WebView2/OffscreenWebView2Factory.cs` | accounted | AWN2-T37 | assigned |  |
| `AutoWebNav.WebView2/RecorderSession.cs` | accounted | AWN2-T29 | assigned |  |
| `AutoWebNav.WebView2/SessionRecording.cs` | accounted | AWN2-T33 | assigned |  |
| `AutoWebNav.WebView2/WebView2BrowserSurface.cs` | accounted | AWN2-T18 | assigned |  |
| `AutoWebNav/BrowserActions.cs` | accounted | AWN2-T18 | assigned |  |
| `AutoWebNav/BrowserFormHelpers.cs` | accounted | AWN2-T42 | assigned |  |
| `AutoWebNav/ElementFingerprint.cs` | accounted | AWN2-T27 | assigned |  |
| `AutoWebNav/FingerprintResolver.cs` | accounted | AWN2-T27 | assigned |  |
| `AutoWebNav/IBrowserSurface.cs` | accounted | AWN2-T18 | assigned |  |
| `AutoWebNav/IBrowserSurfaceFactory.cs` | accounted | AWN2-T43 | assigned |  |
| `AutoWebNav/InstanceRegistry.cs` | accounted | AWN2-T60 | assigned |  |
| `AutoWebNav/KnownFolders.cs` | accounted | AWN2-T24 | assigned |  |
| `AutoWebNav/PageDeclutter.cs` | accounted | AWN2-T24 | assigned |  |
| `AutoWebNav/Recording/RecordedStep.cs` | accounted | AWN2-T29 | assigned |  |
| `AutoWebNav/Recording/RecorderEvent.cs` | accounted | AWN2-T29 | assigned |  |
| `AutoWebNav/Recording/RecordingBuilder.cs` | accounted | AWN2-T29 | assigned |  |
| `AutoWebNav/Recording/RecordingExport.cs` | accounted | AWN2-T29 | assigned |  |
| `AutoWebNav/Scripts/act.js` | accounted | AWN2-T46 | assigned |  |
| `AutoWebNav/Scripts/closed.js` | accounted | AWN2-T40 | assigned |  |
| `AutoWebNav/Scripts/fingerprint.js` | accounted | AWN2-T27 | assigned |  |
| `AutoWebNav/Scripts/frames.js` | accounted | AWN2-T46 | assigned |  |
| `AutoWebNav/Scripts/harvest.js` | accounted | AWN2-T39 | assigned |  |
| `AutoWebNav/Scripts/pick.js` | accounted | AWN2-T45 | assigned |  |
| `AutoWebNav/Scripts/recorder.js` | accounted | AWN2-T29 | assigned |  |
| `AutoWebNav/Scripts/resolver.js` | accounted | AWN2-T26 | assigned |  |
| `AutoWebNav/Scripts/stability.js` | accounted | AWN2-T25 | assigned |  |
| `AutoWebNav/Scripts/ToolkitScripts.cs` | accounted | AWN2-T44 | assigned |  |
| `AutoWebNav/WebNavJson.cs` | accounted | AWN2-T44 | assigned |  |
| `Directory.Build.props` | accounted | AWN2-T36 | assigned |  |
| `tools/awn-observe.mjs` | accounted | AWN2-T32 | assigned |  |
| `tools/consumers.ps1` | accounted | AWN2-T13 | name |  |
| `tools/pack.ps1` | accounted | AWN2-T36 | assigned |  |
