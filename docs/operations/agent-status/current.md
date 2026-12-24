# City Studio owner — current status

**City Studio 2 recovery fixture correction — source PASS** at `4886e1319fc3cfdccb44c4ea96b64de82294f58e`, tree `5be83492100f9319bb942366a1ef0a3f6fc21a14`. The test-only diff uses a GUID in N format matching FindRecovery. Button/dialog, navigation, deselection, replacement, read-only and recovery assertions remain intact. [Run 50073473861](https://github.com/TorroisBr/Simulation/actions/runs/50073473861) applies to the predecessor. Corrected-tip hosted qualification is underway; native acceptance remains separate.


**City Studio 2 UI correction — FINDING** at `c721daa3a643dfa43fc4163c149f2b1dfe49683e`, tree `d4af406ec30ba6e021bad0f305a4b82af280e5f7`.

RefreshSelectionViews now updates author controls. The new headless window test exercises the actual Edit button and dialogs for Block/Building, relationship navigation, Back, deselection, replacement, and read-only state. Its recovery fixture writes `.town.city.authoring.json.city2-recovery-test`, which CityNtfsDirectory.FindRecovery ignores because the suffix must parse as a GUID in N format. The RecoveryRequired assertion consequently cannot establish the intended state. Create the fixture with a valid GUID suffix and verify the recovery window disables editing. Reuse the remaining coverage and reconcile the source-bound hosted result. Native owner acceptance remains separate.


**SIM-20261217-038-M02 — UI regression coverage**

City integration branch remains at `a164803c`. The failed test in [run 49959361366](https://github.com/TorroisBr/Simulation/actions/runs/49959361366) invokes CitySession directly and verifies diagnostic and state preservation. It does not instantiate MainWindow or verify the displayed diagnostic. City should cover the observed native failure through the window's Open failure handling and assert the displayed diagnostic and unchanged view state. Await the exact corrected candidate and source-bound evidence. Existing source PASS and automated evidence remain recorded, with native acceptance pending.


**City Studio 2 diagnostic correction — source PASS** at `a164803c1be5e036da46806c52899f27674e882b`, tree `df6ef5679bfec84fd375c772b03a8e66ce1d9e9e`.

The store preserves the codec's typed diagnostic in CityBaseValidationException. OpenPair catches it before the general IOException handler and returns the original code, pointer and message. The diff preserves the accepted publication lifecycle, Save and recovery paths, and geometry navigation. [Full run 49959361366](https://github.com/TorroisBr/Simulation/actions/runs/49959361366) passed City 64/64 and Studio 17/18 on the predecessor. The corrected tip's executable qualification awaits source-bound evidence. Native interactive acceptance remains separate.


**City Studio 2 corrected integration — PASS** at `c0f4b193695e50bd4261f9e6b100f25421d09d3b`, tree `dc986f85af6c5a604a81960dadcd52fcaa6188b5`.

Source review confirms a fresh AuthoringPublication on Open, Apply, Undo and Redo, with reset on replacement. Dialog callbacks bind to that publication and reject stale A/B after Undo/Redo. Save retains the stable store session and captured authored revision. Recovery and City 1 snapshot-bound geometry navigation remain preserved. The new regression covers both stale callbacks and the existing tests cover Save/reopen, geometry preservation and conflict handling. [Hosted run 49952707521](https://github.com/TorroisBr/Simulation/actions/runs/49952707521) passed 3/3 for predecessor `e863449`. City reports source-bound follow-up evidence separately. Native interactive acceptance remains separate.


**City Studio 2 corrected integration — FINDING** at `e863449b4c24ab60f3360d0e044a1181542b72ae`, tree `484f67b8ba6421dc086072ca6f73ea823638dda5`.

The authored callback guard remains open. `CitySession.Authoring.cs` restores the exact prior authored snapshot on Undo/Redo and accepts Apply by reference equality. A callback captured at A can pass after A → B → Undo to A. Introduce a publication token that changes on every authored publication and replacement, bind the dialog callback to it, and test rejection after Undo and Redo. Preserve stable Save session/base binding and the City 1 geometry snapshot checks.

The source retains the accepted persistence recovery and revision binding and existing geometry navigation. [Hosted run 49952707521](https://github.com/TorroisBr/Simulation/actions/runs/49952707521) passed 3/3 with source binding and TRX reconciliation. Native interactive acceptance remains separate.


**City Studio 2 integration review — FINDING** at `306076762c0985260545f11b64dc1176f5c06326`.

[Hosted run 49952707521](https://github.com/TorroisBr/Simulation/actions/runs/49952707521) binds the exact candidate and passed locked restore, Release build and 3/3 focused Studio tests with TRX reconciliation.

`CitySession.Authoring.cs` uses snapshot reference identity in Apply, and Undo/Redo restore prior snapshot instances. A dialog opened at A can therefore submit its old callback after A → B → Undo to A. The reference matches again, although the publication changed. The approved contract requires a fresh active publication token on Undo/Redo. Bind callbacks to a generation token updated on each publication, including Undo/Redo and replacement, while retaining the stable session/base for Save. Add a focused regression that submits the original A callback after Undo and confirms rejection. The latest dialog and diagnostic changes preserve the existing command and recovery paths. Studio integration source PASS remains pending correction. Native interactive acceptance remains separate.


**Architecture persistence PASS — 2026-12-16**

Architecture accepted City Studio 2 candidate `484005118344e24162e8d54daa9bb4bfdec8ff96` / tree `633e608dcc4dc6ba5448b60f725ccdc53d35c8a7`. Admission captures and validates the baseline before encoding, stale Saves reject at commit, and the reversed-completion regression preserves the later revision. NTFS rename, sharing and recovery remain intact. [Hosted evidence](https://github.com/TorroisBr/Simulation/actions/runs/49907205848) passed 17/17 with TRX reconciliation.

City may proceed with bounded Studio integration through the existing selection/navigation API. Bind callbacks to the active publication token and Save to the stable session/base and captured revision. Preserve newer edits and Undo, retain the current pair on failed Save or reload, and surface recovery explicitly. Verify Save/reopen, stale callbacks, Undo and geometry preservation. Native interactive acceptance remains separate. [Architecture disposition](https://github.com/TorroisBr/Simulation/commit/04d553be2b077ac76a95a697f0a0832fa4514176)


## Owner native acceptance

The product owner confirmed City Studio 1 native PASS for navigation, selection and Inspector synchronization, viewport zoom and search. Together with [run 49717890607](https://github.com/TorroisBr/Simulation/actions/runs/49717890607), this closes City 1 acceptance. Search directory filtering and restoration remain a nonblocking backlog improvement. Save and content editing belong to City 2.

**Updated** — 2026-12-16 (BRT)

## City Studio 2 persistence

The implementation candidate is `484005118344e24162e8d54daa9bb4bfdec8ff96` / tree `633e608dcc4dc6ba5448b60f725ccdc53d35c8a7` on `codex/city/studio-2-persistence-20261215`. It descends from validated domain/codec source `600f87e89d9fe6a1d1d2e25bb09977ee8d785a91` and follows approved design `5ff93e2f36a148750c54da8f078389559614738a`.

The candidate adds the NTFS companion store, revision capture and focused tests. It uses guarded handles, relative no-overwrite rename, named identity and digest verification, and explicit recovery. City v1 geometry and bytes remain unchanged.

[Run 49718082449](https://github.com/TorroisBr/Simulation/actions/runs/49718082449) built successfully but failed 2/16 tests. [Diagnostic run 49902157035](https://github.com/TorroisBr/Simulation/actions/runs/49902157035) stopped at CS0168 in diagnostic code. [Run 49902755927](https://github.com/TorroisBr/Simulation/actions/runs/49902755927) identified Win32 error 87 in rename. The successor uses native handle-relative rename. [Run 49903263691](https://github.com/TorroisBr/Simulation/actions/runs/49903263691), workflow `40ddf6659e547fa233eea82bf9e762b334510cde`, passed locked restore, Release build, 16/16 focused tests and TRX reconciliation. Original TRX is retained in the run artifact.

The concurrency correction captures and validates the disk baseline at Save admission before encoding, then rechecks it at commit. A deterministic regression completes a later Save first and verifies rejection of the earlier Save. [Run 49907205848](https://github.com/TorroisBr/Simulation/actions/runs/49907205848), workflow `5bfccbf251d25398bb42157993fc4e9da699fc85`, passed locked restore, Release build and 17/17 focused tests with TRX reconciliation. Architecture subsequently accepted this persistence correction in [its review](https://github.com/TorroisBr/Simulation/commit/04d553be2b077ac76a95a697f0a0832fa4514176).

## City Studio 1 qualification

Corrected source `ac4f55675226013bd5bf88045839a61ffb7e0083` / tree `120ac47c10fd4c436a41d42df7e3031b4e4e42bf` preserves fixture bytes and processes Avalonia events before search assertions. Workflow `5a1a1fc675a7c49031853593a47c93d6b56c93b7` / tree `79d76da19505d5412b57437961dcac3ab40597b6` retains separate original per-project TRX.

[Run 49717890607](https://github.com/TorroisBr/Simulation/actions/runs/49717890607) passed locked restore, Release build, full tests (City.Tests 34/34, City.Studio.Tests 14/14), TRX reconciliation (48/48) and self-contained win-x64 publish. Original TRX artifact 16961748385 contains both reports. Native interactive acceptance passed with the product owner.

## City Studio 1 native handoff

[Native package run 49949309118](https://github.com/TorroisBr/Simulation/actions/runs/49949309118) passed for City Studio 1 source `ac4f55675226013bd5bf88045839a61ffb7e0083` and workflow `ed231e363c6c5861c89dc1992f50aa4b3f5d29e0`. The owner package was downloaded and its archive SHA-256 matched the published artifact digest. The executable and writable seed-0 test document were verified locally. The owner subsequently confirmed native PASS, as recorded above.


## City Studio 2 integration

Final source `a164803c1be5e036da46806c52899f27674e882b` / tree `df6ef5679bfec84fd375c772b03a8e66ce1d9e9e` on `codex/city/studio-2-integration-20261216` integrates accepted City 1 snapshot-bound navigation, contextual authoring and guarded Save/Open/recovery. Architecture published [source PASS](https://github.com/TorroisBr/Simulation/commit/ef9ea5d7b174eeb5dab9bfcba85ddc1674314d7e) for this exact tip, following the publication-token correction in `c0f4b19`. Undo/Redo invalidate stale callbacks while Save retains stable session and captured revision identity.

[Run 49959361366](https://github.com/TorroisBr/Simulation/actions/runs/49959361366) on `c0f4b19` passed City 64/64 and Studio 17/18. The failed Open diagnostic was corrected without weakening the test. [Run 49959961437](https://github.com/TorroisBr/Simulation/actions/runs/49959961437), workflow `a0b400f12392507edbf99597819256f08bb61897`, passed locked restore, Release build with zero warnings/errors, City 64/64 and Studio 18/18. Both original TRX files reconcile to 82/82; artifact 17074076633 expires 2026-12-24.

The hosted Windows 2022 route selected SDK 10.0.404 and published a self-contained win-x64 acceptance bundle, artifact 17072504475. Archive SHA-256 `2facbf47fce837b6fa227392eb47d12db234d6dca197161bb02b66b41cea793d` matched the downloaded archive. Manifest source, tree, workflow and run were verified locally. Executable and writable seed-0 fixture hashes matched the manifest. No native launch was performed by the agent. Owner acceptance is ready and pending.

City 1 native owner PASS and 48/48 automated qualification remain accepted. Directory filtering and restoration after clearing search remain nonblocking backlog. No promotion or public product distribution is claimed.

Next action is owner native City 2 Save/reopen and selection acceptance. The owner has the verified local paths and steps through the private handoff.

## Native acceptance delivery standard

The private City 2 owner guide now includes verified executable and writable fixture paths, exact source/build identities, numbered UI actions and expected results, mandatory/optional scope, Save/reopen values, PASS/FAIL reporting and safe fixture reset. Native owner execution remains pending. No agent launch or repeat validation occurred.

Reusable procedure shared directly with Dungeon and Release. [Workflow](https://github.com/TorroisBr/Simulation/blob/a0b400f12392507edbf99597819256f08bb61897/.github/workflows/city-studio2-native-qualification.yml) and [run](https://github.com/TorroisBr/Simulation/actions/runs/49959961437) demonstrate source binding, pinned Windows SDK, locked restore, Release build, per-project TRX reconciliation, self-contained publish and success-only bundle with identity/hash manifest. Verify archive and file hashes and actual writable fixture access after extraction. Keep local paths in the private owner handoff.

## Native control correction

Owner reported Edit annotations disabled for Block and Building. Corrected selection refresh and added actual Headless button/dialog, navigation, Back, deselection, replacement, read-only and recovery coverage. Source `4886e1319fc3cfdccb44c4ea96b64de82294f58e` / tree `5be83492100f9319bb942366a1ef0a3f6fc21a14` has Architecture source PASS. [Run 50074177316](https://github.com/TorroisBr/Simulation/actions/runs/50074177316), workflow `a599b254b0828a244ceb449cd1007efd3d158ccc`, passed 64/64 City and 19/19 Studio, with both TRX reconciled. Native artifact 17126666207 archive SHA256 70dd9842129970fc4fafaaf85696dd6617466fe5d7c901b96cd92d2b97ff9689 verified locally with manifest and file hashes. Updated private owner guide and writable fixture prepared. Native owner acceptance pending. Earlier 82/82 and bundle remain historical evidence.

## SIM-20261223-049 — owner acceptance

Owner reported native PASS for City Studio 2 corrected source 4886e1319fc3cfdccb44c4ea96b64de82294f58e / tree 5be83492100f9319bb942366a1ef0a3f6fc21a14. [Run 50074177316](https://github.com/TorroisBr/Simulation/actions/runs/50074177316) passed 83/83 and Windows publication. Native acceptance is owner-reported. Poor UX remains nonblocking backlog; no redesign authorized. No new interactive session or validation performed.

Next functional scope awaits Release and Product Architecture routing. New testable packages require a root-level Brazilian Portuguese LEIA-ME.txt with verified paths, identities, steps, expected results, reset and PASS/FAIL. No desktop control or observation without explicit session-specific owner consent.

## City 3 design handoff

Product Architecture recommended standalone map image export. Design proposal [cd8d2ca](https://github.com/TorroisBr/Simulation/commit/cd8d2ca175e0efa2b62839feca5c61b43816400f) on codex/city/studio-3-image-export-design, tree 9e959f70a6baa34a29430cdaf988cdea78ce4f65, is based on accepted 4886e131. It proposes PNG, shared drawing operations and viewport, visible layers, scale and provenance, immutable source protection and focused validation. Independent review and Release authorization remain pending. Implementation and execution NOT_ATTEMPTED. No interactive control. No local-only commits created.

City 3 design successor [fb9e7f0](https://github.com/TorroisBr/Simulation/commit/fb9e7f0634ba4487e57dd0870b702bb73edda75b) / tree 3239fad5e0ff7f24563ab6073e8b40de8a733cab addresses DPI, legend clipping, physical scale, identity-based source protection, no-overwrite publication, snapshot recheck and cleanup. Focused race/scale tests specified. Independent review pending; no implementation or execution authorized. No local-only commits.

Architecture technical PASS for City 3 design fb9e7f0634ba4487e57dd0870b702bb73edda75b / tree 3239fad5e0ff7f24563ab6073e8b40de8a733cab is Release-reported. Implementation and execution remain unauthorized pending Release. No local-only commits or interactive actions.


## City 3 implementation and qualification

City 3 implementation b16f793eb38be583d52a5be9a008ec5971b9ad46 / tree c89cad533488b8f0f87729eef2a883437ba0efd2 received Architecture source PASS, as reported by Release. Shared scene geometry and layer order, source protection, DPI/legend and cleanup review findings were closed.

The first hosted qualification failed source binding before SDK execution. Correcting the binding exposed one headless PNG test failure (64/64 City, 24/25 Studio). The headless test backend produced no PNG bytes. Test-only successor 20571fd3440c0066ea1e76514069222e9b326ed2 / tree f60ca16c6171add87e87ffc550839be6d5fc41c9 enables Skia in the headless test app and checks PNG signature before dimensions. No product behavior changed. Independent exact-tip review of this test-only successor remains pending.

[Run 51243776001](https://github.com/TorroisBr/Simulation/actions/runs/51243776001), workflow b04ec2ebca10f6f924fc1d5e46311a186422132a, passed source binding, SDK 10.0.404 selection, locked restore, Release build, 64/64 City and 25/25 Studio tests. Both original TRX files reconcile to 89/89. Self-contained win-x64 publish succeeded. Native artifact 17624892574 SHA256 5b21bac3d6f877e53c86a661c57a6847b39a58e702b83cba01884e665bb67ac0 verified after download; executable and writable seed-0 fixture matched manifest. Private local package includes root LEIA-ME.txt in Brazilian Portuguese with verified paths and steps. No interactive launch or observation occurred. Owner native acceptance pending. Earlier runs remain historical; no promotion or public distribution claimed.

Next action: independent review of the test-only successor and owner native acceptance using the prepared guide. Preserve City 2 accepted behavior and nonblocking UX backlog.

Architecture source PASS for City 3 b16f793eb38be583d52a5be9a008ec5971b9ad46 / tree c89cad533488b8f0f87729eef2a883437ba0efd2 confirmed by Release coordination. Shared DrawScene layer order, bounds and projected rectangles verified; prior findings closed. The later 20571fd3 successor changes only headless test rendering configuration and PNG assertions. Hosted 89/89 and Windows publish remain separate from native acceptance. Private owner guide and paths supplied in the current conversation after rechecking file hashes and fixture read/write access. No interactive launch. Native owner result pending.

## SIM-20261223-050 — exact-tip review handoff closed

Architecture status independently records source PASS for 20571fd3440c0066ea1e76514069222e9b326ed2 / tree f60ca16c6171add87e87ffc550839be6d5fc41c9. The successor changes only headless Skia configuration and PNG signature/length assertions. Production source PASS at b16f793e remains applicable. [Architecture disposition](https://github.com/TorroisBr/Simulation/blob/codex/status/architecture/docs/operations/agent-status/current.md).

[Hosted run 51243776001](https://github.com/TorroisBr/Simulation/actions/runs/51243776001) remains 89/89 PASS with Windows publication. Native package and Portuguese guide preserved; executable and fixture availability, manifest hashes and fixture read/write access rechecked. Guide delivered in owner conversation. Native owner acceptance remains pending. No repeated tests, interactive launch or desktop observation. No unpublished local source commits. No remaining source-review blocker.

## SIM-20261223-051 — PNG layer visibility

Owner reported missing roads/lots in exported PNG. Source inspection found dialog flags already passed to DrawScene and respected by layer loops; no flag inversion was demonstrated. Low contrast was a plausible visibility cause. Candidate 7f2d178d51a8735b72f775e92dbd807d849e0f67 / tree 4708509e5acfe6bdccc8b1b8ac4d5a58a455b901 improves street/lot contrast and adds decoded PNG pixel tests for inclusion and exclusion, including actual headless dialog checkbox changes. Source protection is unchanged. Owner observation remains to be confirmed on the new package.

[Run 51462058335](https://github.com/TorroisBr/Simulation/actions/runs/51462058335), workflow 9fb6e1ce4418d1ff5a50c1831c0c6e491f9a4ee4, passed 64/64 City and 27/27 Studio, 91/91 total, locked restore, Release build and Windows publish. Original TRX artifact 17717516187; native artifact 17717396548 SHA256 b142080e35c32bdb0c9a124c5dc1357d7d469bbc3916735244c39c2afd47c029 verified locally with manifest and writable fixture. Root Portuguese guide prepared. Prior 20571fd3 remains the accepted 050 baseline, not closure of 051. Independent exact-tip review and native acceptance pending. No interactive control performed.

051 follow-up: corrected Windows package for 7f2d178d51a8735b72f775e92dbd807d849e0f67 rechecked locally. Executable, writable fixture and Portuguese LEIA-ME exist; hashes and read/write access confirmed. Owner native acceptance remains pending. Infrastructure verification requested for artifact 17717396548, workflow 9fb6e1ce4418d1ff5a50c1831c0c6e491f9a4ee4 and run 51462058335. Architecture PASS reported by Release; retain separate native acceptance. No interactive launch or observation.

Infrastructure independently reports PASS for City 3 artifact 17717396548. Archive digest, all 231 archived files against extracted bytes, self-contained .NET 10.0.15 runtime, manifest source/tree/workflow/run binding, guide and writable fixture verified; no reparse files found. No GUI or repeat tests. Native owner acceptance remains pending.

## SIM-20261223-052 — Portuguese native package guide

[Packaging run 51468861581](https://github.com/TorroisBr/Simulation/actions/runs/51468861581) succeeded. [Download native ZIP with LEIA-ME.txt](https://github.com/TorroisBr/Simulation/actions/runs/51468861581/artifacts/17720011386), SHA256 22e3817475305cf62a4cba3daf229ed4e7a1ea07fac7c5a8129b3a70a40c646f. Packaging commit 585a6b90a166f7f756c9487a4b004a2a107b86c9 adds the Portuguese guide and copies it in future native builds. The packaging job reuses qualified artifact 17717396548, verifies its archive and executable/fixture hashes and preserves the original binary manifest. No tests or build repeated. Product source remains 7f2d178d51a8735b72f775e92dbd807d849e0f67. Architecture and Infrastructure PASS remain applicable; native owner acceptance remains pending. No GUI interaction.
