# Simulation Release Orchestrator — current status

**Updated:** 2026-12-14  
**Direction:** Extended internal development. Product architecture, simulation capability, determinism, interoperability, persistence, and relevant tests take priority. Commercial distribution remains later.  
**Status:** The corrected City candidate’s hosted build passed and its focused tests exposed five real failures (20 passed, 5 failed). The separately reviewed frozen-baseline capture workflow then passed on GitHub Actions and produced the independent seed 21/42 City v1 references. The original test failures remain open; the new run does not establish product acceptance or promotion.

## Execution policy and SDK handoff

The approved x64 .NET SDK 10.0.404 identity is retained in protected custodian records. Its availability is not yet an executor handoff. Each consumer must select it from its own `global.json` scope using the approved host; do not install, substitute, or change machine settings. Keep `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` process-scoped before the first SDK command. The City Studio development pilot below now uses GitHub-hosted Windows CI and selects SDK 10.0.404 from `CityStudio/global.json`; this does not establish the local SDK handoff. Other consumer-specific local handoffs remain separate.

Ordinary internal build/test evidence remains separate from receipt-bound Host/Atlas publication. Publication receipts and commercial checks do not gate unrelated Studio or Core development.

## City Studio

- **City 1:** candidate [9191d5ea1b214cea02623fce17eeba54f3617ac0](https://github.com/TorroisBr/Simulation/commit/9191d5ea1b214cea02623fce17eeba54f3617ac0), tree `81d791f806d57c5677fd174c10720e757436814f`. Architecture exact-tip static review PASS. Restore, build, tests, offline publish and native acceptance remain NOT_EXECUTED. No Atlas, Dungeon, or CW-2 dependency applies. Next step: Simulation UI and Release bind a designated executor, the pinned SDK handoff and the minimum City result-retention route; then prepare a candidate-bound validation package.
- **City 2 design:** Product Architect and Architecture General passed the pure domain/codec design. Disk Save/recovery remains NEEDS_CHANGES and is separate from the pure slice.
- **City 2 pure domain/codec:** candidate `4e1849b7a0c10a89c1fde261290d87fbc63aec45` / tree `f29e7b5699195e4b2e339d585797c265bf899c1c`. Architecture review passes the Unicode corrections but is NEEDS_CHANGES for independent City v1 full-byte references for seeds 21 and 42.
- **Reference availability:** a complete read-only scan of the frozen baseline `75d72047e56339382b10e39bd7fde941bec40291` / tree `225475d8c8f5a6a3830d4204c10e53dcdebac8b3` found no committed seed-21/42 golden files. Its tracked City golden fixtures cover seeds 0, -1, `long.MaxValue`, and `long.MinValue`. Baseline `CityStudio/global.json` pins SDK 10.0.404 with roll-forward disabled; the test project is net10.0/win-x64 and references City.Core and City.ProjectFiles. Release asked the City owner to prepare a separate baseline-only capture package binding exact inputs, generated full-file bytes, lengths and SHA-256; completion is not confirmed. No generator, SDK, build or test was run. Do not generate expectations from the modified candidate.

## Dungeon Studio

- **D1 product candidate:** preserve [`f46eb51ef75b2ce21c835e93e7defbe19913ec64`](https://github.com/TorroisBr/Simulation/commit/f46eb51ef75b2ce21c835e93e7defbe19913ec64) / tree `8cd8bda93220553d6cfdb0c921eda038e0586e99`. Build and full Headless suite remain NOT_EXECUTED. The earlier d69 run remains historical and separate: 99 passed, 2 failed, 0 skipped. Its prelaunch argument mismatch is unexplained; there is no retry.
- Architecture General conditionally accepts a directly authorized custodian-run Release build without restore followed by full unfiltered Headless without build/restore for the two internal automated gates. Native acceptance and promotion remain separate. The advanced caller/provenance framework and versioned restore receipt are preserved but not required for this limited claim.
- **Build vector, CWD `DungeonStudio`:** `dotnet build .\\DungeonStudio.sln --configuration Release --no-restore --verbosity minimal -m:1 -nr:false`.
- **Headless vector, proposed reviewed amendment:** `dotnet test .\\tests\\Dungeon.Studio.Tests\\Dungeon.Studio.Tests.csproj --configuration Release --no-build --no-restore --verbosity minimal -m:1 -nr:false --logger "trx;LogFileName=Dungeon.Studio.Tests.trx" --results-directory <fresh-protected-results-child>`. Architecture accepts adding these logger/results arguments in principle. Keep the test suite full and unfiltered. Preserve original TRX, native exits, full stdout/stderr and the built test outputs; reconcile discovered/result nodes and runner totals, including skips and nonexecuted cases. The TRX syntax is supported by [Microsoft's VSTest command documentation](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-vstest).
- **Preflight identities and outputs:** the Dungeon owner read-only verified the f46 test-project and global.json hashes plus six lockfile and six existing project.assets.json fingerprints. These are current input fingerprints, not a new restore result. Existing Dec. 9 bin outputs are not accepted build evidence; after the authorized build, inventory all six solution-project Release outputs and bind the test/dependency assemblies, then verify the consumed outputs before and after Headless.
- **Dungeon owner package report:** the exact argv arrays, input fingerprints, and post-build inventory plan are recorded in the [owner status](https://github.com/TorroisBr/Simulation/blob/ef71a43b3c9420f7934f2bd7e163d84a982db27e/docs/operations/agent-status/current.md). It confirms the owner account is custodian only; the literal results path, named executor, and approved root procedure remain unresolved. Infrastructure also confirms there is no recorded approved private route for the existing `dotnet-sdk-installation/v1` handoff to a D1 executor; this is a custody/routing gap, not evidence that SDK 10.0.404 is absent.
- **Still needed before direct authorization:** Infrastructure and Dungeon must establish the operational run-bound custodian preflight and name the executor / approved private SDK handoff. Architecture's preflight contract binds RunId and identities to fresh disjoint scratch/evidence/results children; verifies actual TEMP/TMP and other writable test locations, containment, directory identity, non-reparse ancestry, effective access and isolation; and preserves parent ACLs. The Windows account is designated local evidence custodian only, not executor. Exact logger/results path and full vector must be frozen after a fresh protected root is approved. The prior failed preflight and d69 evidence remain untouched. No user execution authorization is requested until this exact package is actionable.
- **D2:** design `3579cb6a031d7f2992b5ca986ebf2ebe970e4190` / tree `afd418c110d7ee5c5fe4ca9b9e8d242e24bd3dde` has specialized exact-tip PASS. D1 navigation, selection and editing qualification remains its implementation/integration dependency.

## Connected World and population

- **CW-2:** candidate `4cbc147b24d4dd506b87c98dd81661a0494ff6b9` / tree `4fd0f4134aa32d3500b07cc93cd2fbc3c147519c` remains Architecture NEEDS_CHANGES in `ARCH-CW2-IMPLEMENTATION-05`. Core owns the existing correction sequence; do not duplicate it or reopen the accepted design. Once source blockers close, prepare focused Core/Lab development build/tests against the consumer's actual SDK pin; do not substitute 10.0.404 into CoreValidation's SDK 9.0.315 profile.
- **CW-3 producer:** `e00b7146a2a158a2a55a4a061f73e14181d78755` has Architecture Lab PASS (source). This does not establish production Host output.
- **CW-5 consumer:** Atlas candidate `a19825e4a36e75ffd768a480afd8dde910453878` / tree `358e4d8eb34a0754173e22ca39c9c15775a2ff05` has Architecture Lab exact-tip PASS/no findings. Atlas prepared a focused VSTest filter statically selecting 17 cases; this count is a plan, not a test result. The eight solution-graph `project.assets.json` files and Release test DLL are absent, so locked solution restore and separate audited Desktop-root restore (7 projects, 7 audited, 0 skipped) must precede Release build and the focused no-build/no-restore test. The proposed test writes an original TRX and uses a separate runsettings WorkDirectory under unique scratch; retain native exit and full stdout/stderr, runsettings hash, exact filter/argv, all eight assets, test DLL/PDB and SDK/VSTest/TestHost/adapter identities. SDK 10.0.404 is selected by WorldAtlas `global.json` (`latestFeature`); no executor-specific SDK handoff is established. No CW-5-specific protected scratch/evidence provisioner is verified, so no root or command may be used yet. Atlas is preparing the exact command package. Tests remain NOT_RUN; production Host/Atlas response pairing remains UNVERIFIED. These population checks remain independent of CW-2 topology work.

## City-first publication tooling and preserved gates

- **Host V4 / Atlas V3:** preserve tooling candidate `3710767976b0af3fa16187d5604d7a8ff5b9d22c` / tree `5d9b2db38e3df19aa94ddf5fc9b81a490a879180`. Architecture static review PASS; executable qualification UNVERIFIED. The next step is the existing candidate's consumer-authorized SDK and protected synthetic-test route; no redesign is requested. Receipt-bound publication remains separate from internal development.
- City-first Atlas candidate `dd182fb6a832ea730a4586216094fa544aa7df98` retains focused City 29/29 PASS. Its historical full suite was 91 Passed plus one optional producer-pair NotExecuted; that case is not a pass and production pairing remains unverified.

## Immediate operational actions and user authorization

1. Infrastructure/Dungeon: provide the concrete approved run-bound preflight, name the D1 executor, and confirm the protected SDK handoff for that identity. Release will then freeze the exact two command vectors and protected result path and request fresh direct authorization for that single build-then-test sequence. No retry is authorized.
2. City owner: finish the baseline-only seed-21/42 capture package. A separate one-run capture authorization will be requested only after source, inputs, executor, SDK, outputs and custody are bound.
3. Atlas and Core owners: provide their candidate-bound focused command/input/result plans when their respective source checkpoints are ready.
4. Release: reconcile the published owner/reviewer reports at the next meaningful checkpoint. No product-owner action is requested today because the remaining execution packages are incomplete.

No promotion, formal closure or commercial distribution is authorized by this status.

## GitHub Actions City Studio development pilot — 2026-12-13

- **Workflow branch:** `codex/ci/city-studio2-development-pilot-20261213`; workflow commit `2caa3d7111c140994b22fb7b591141f5e23b8da9`, tree `16ba4cc1726c2c1406517ac1ce700bdf872b92e5`. The cumulative branch changes one workflow file above exact City source `4e1849b7a0c10a89c1fde261290d87fbc63aec45` / tree `f29e7b5699195e4b2e339d585797c265bf899c1c`. Architecture, Infrastructure, and City owner exact-tip reviews passed; the workflow uses a standard `windows-2022` runner and full-SHA official action pins.
- **Run:** [GitHub Actions run 49193951595](https://github.com/TorroisBr/Simulation/actions/runs/49193951595), push event, completed with **failure**. Source guard and exact SDK 10.0.404 selection passed. Locked solution restore exited 0.
- **Build:** Release solution build exited 1 with source diagnostic `CS8604` at `CityStudio/tests/City.Tests/CityAuthoringTests.cs:122:75`: nullable `created.Snapshot` is passed to the non-null `current` parameter of `DeleteDistrict`. The build used warnings-as-errors and reported zero warnings plus one error.
- **Tests/result artifact:** focused City authoring/codec test stage was skipped because build failed. No test case ran, no TRX was produced, and no artifact was uploaded. Do not report a test count or PASS. No retry or product-source edit was made.
- **Disposition:** this is a genuine test-source nullability compile finding, not a workflow-configuration failure. Simulation UI has been notified to reconcile it in the City product work. The independent City v1 fixed references for seeds 21 and 42 remain open; formal/native acceptance, promotion, and release remain separate.


## Current checkpoint — 2026-12-14

### City Studio hosted development run

- **Run:** [GitHub Actions run 49199975258](https://github.com/TorroisBr/Simulation/actions/runs/49199975258), workflow commit `b7f28d933c28ac21d1b7d17cd13ca6429a7f72cc`, exact product source `6bbcf2f8cf123225bc8d0a2f6a54971c90927a7b` (one test-only nullability correction over the earlier source).
- Source binding, SDK 10.0.404 selection, locked restore, and Release build passed; build reported 0 warnings and 0 errors.
- Focused tests failed with native exit 1. Original TRX summary: **25 total, 20 passed, 5 failed, 0 not executed**; all 25 result rows reconcile. The failures are two City v1 compatibility issues (missing authoring-base mismatch validation and final-newline byte differences for seeds 0/-1) and two canonical codec digest mismatches (empty-profile and nonempty-Unicode vectors; the latter failure row is one test). No tests were skipped. The City owner is triaging these observed failures; no rerun is claimed.
- Artifact `city-studio2-authoring-codec-trx-49199975258` (artifact 16712430632), 5,466 bytes, SHA-256 `ced0bc40ac3066073e145f3b7ed3e76672b5772200360facd9cfe8183c0c42c4`, retained for 7 days. The run is development feedback, not product acceptance.

### Frozen City v1 baseline-reference capture

- The frozen baseline contains no committed fixed files for seeds 21 or 42. The independent capture workflow is prepared on isolated branch `codex/ci/city-v1-baseline-reference-capture-20261214`, candidate commit `0abf137efeccfc68cc1a0a5486876a4f2f858c7d`, based on the exact approved baseline source.
- The workflow and baseline-only test procedure passed exact-tip review from Architecture General, Infrastructure, and the City owner. The workflow gates artifact upload on successful generation and validation, requires both expected files, and records full-file lengths/SHA-256 plus source, workflow, SDK, command, TRX and run identities. Static diff and workflow-script parse checks passed. No baseline generator, SDK, build, test, or Actions run has occurred.
- Publication did not start: the documented noninteractive Git Credential Manager preflight failed when Windows denied the helper process. No remote branch was created and no alternate publication route was used. The reviewed candidate is preserved. The already approved hosted capture can proceed once normal documented Git Credential Manager process launch is available; no new execution authorization is requested.

### Hosted CI expansion and source-publication boundary

- Public Actions cannot currently resolve the exact local-only Dungeon D1, Atlas CW-5, or Core CW-2 commits (GitHub returned “No commit found for SHA” for each exact source; the frozen Core baseline is likewise absent). No workflows were created for these tracks, and no source or protected evidence was published.
- The product owner has since authorized eligible Simulation development source and required eligible history on dedicated public `codex/ci/*` branches. This does not authorize canonical promotion. Before each push, screen the exact candidate and every newly exposed commit/tree/blob for secrets, private machine data, protected evidence, restricted third-party material, and redistribution limits. If protected material appears, do not push that ancestry; assess a reviewed sanitized snapshot without misrepresenting its relationship. Native acceptance and production Host/Atlas pairing remain separate.

No main/canonical promotion, commercial publication, or product acceptance is implied by this checkpoint.


## Adopted development CI publication policy — 2026-12-14

The product owner has approved eligible development candidates and required eligible source history for isolated public CI branches under `codex/ci/*`. This standing authorization covers ordinary locked restore, compilation, automated tests, corrections driven by concrete failures, and non-sensitive result artifacts. It does not cover canonical promotion, commercial release, protected evidence, credentials, private machine details, or restricted assets. The public-disclosure scan must precede each source publication; use a sanitized snapshot only with an accurate source relationship and applicable review.

### City baseline capture run

- The reviewed baseline-only workflow was published to `codex/ci/city-v1-baseline-reference-capture-20261214` at commit `0abf137efeccfc68cc1a0a5486876a4f2f858c7d` / tree `b5be3047634840c4b3ff620ad14034817b314ed3`. It binds exact frozen source `75d72047e56339382b10e39bd7fde941bec40291` / tree `225475d8c8f5a6a3830d4204c10e53dcdebac8b3`.
- [Run 49206548305](https://github.com/TorroisBr/Simulation/actions/runs/49206548305) completed successfully on `windows-2022`, x64, image `20261207.389.1`. SDK 10.0.404 selection, locked restore, Release build, and capture validation passed. Capture TRX: Completed, 2 total / 2 executed / 2 passed / 0 failed / 0 not executed; two Passed result rows.
- **Seed 21 reference:** 4,521 bytes, SHA-256 `48a42c1962b004e7352e08ecf27f999643db91d9d018b2cf42b298f09aed8ec7`.
- **Seed 42 reference:** 4,521 bytes, SHA-256 `6f9aff54d8ec636a692c76de955ce16525d41932a3c8d9b38ac6dfceea4315f3`.
- Manifest SHA-256 `e0a5dbeef9fccfc7df413453dd63bd73c39b95b6ebeff5619ff5780be23e2891`. Artifact `city-v1-baseline-reference-capture-49206548305`, ID 16714981310, SHA-256 `c9b3505ea6e94d11981587d21020b4cce090d7a882c0d3d9848c436050c6cc5e`, expires 2027-03-14. It contains both full JSON files, the manifest and original TRX.
- Git Credential Manager works in the owner's normal Windows session. The restricted Codex child-process dry-run returned `NtCreateDirectoryObject(..., 0xC0000022)`; the same documented dry-run through the approved elevated route succeeded, then a normal non-force push created the dedicated branch. No credentials or ACLs were changed. Remote branch identity was verified against the exact commit and tree.

### Development-track readiness

- **Dungeon D1:** the candidate and required history are absent from the public repository. Candidate/history disclosure screening and a dedicated CI branch/workflow have not been performed. Its local D1 build/full Headless package remains separately preserved; hosted CI does not replace native acceptance.
- **Atlas CW-5:** the consumer candidate/history is absent from the public repository. Its prepared focused test filter remains a source-owner plan, not a CI result. Any hosted route must perform the candidate/history disclosure screen and preserve the original TRX; production Host/Atlas pairing remains separate.
- **Core/Lab CW-2:** the implementation candidate/history is absent from the public repository and still has active Architecture corrections. Development CI may provide compiler feedback before final source PASS once the current candidate is ready and its disclosure screen passes. Select each project’s actual SDK/profile; do not substitute .NET 10.0.404 into the CoreValidation profile pinned to 9.0.315.
- No Dungeon, Atlas, or Core CI branch/workflow has been published. The public source-access errors establish only that those exact objects are not currently reachable there; they do not establish disclosure eligibility. No local source, protected evidence, SDK custody record, or machine data was copied to GitHub.

The standing policy removes per-iteration product-owner approval for eligible ordinary CI. It does not remove the pre-push disclosure screen, the Windows GCM process restriction, or independent review for product acceptance and promotion.


### Preliminary CI source-disclosure inventory

Against public `main` head `002a55859544d1e26247c274e6d52590fa671a90`, the raw local lineages are broad: Dungeon is 1,027 commits / 1,228 changed paths beyond that head; Atlas is 997 commits / 1,258 changed paths; CW-2 Core is 3,194 commits / 4,916 changed paths, including 789 binary numstat rows. A tip-tree heuristic found no known credential-token patterns or absolute user-path patterns in those three current trees. This is not a complete cumulative-history or third-party-rights disclosure clearance.

The raw candidate ancestries are therefore not yet cleared for public CI publication. Next, screen their cumulative commit metadata/blobs and identify restricted binary/assets; where the full lineage includes unrelated or protected material, prepare a reviewed minimal input-complete snapshot and bind it accurately to the original candidate. No Dungeon, Atlas, or Core CI source was pushed and no workflow was created for those tracks. Their development work continues locally; the City capture result is independent.


## Current operational checkpoint — 2026-12-14

### Windows Git authentication and City baseline branch

The owner confirmed Git 2.46.0.windows.1 and Git Credential Manager 2.5.1 launch normally in an unelevated Windows PowerShell session; the configured helper is `manager`. The earlier `NtCreateDirectoryObject(..., 0xC0000022)` restriction is specific to the ordinary Codex child process. The documented no-write dry run and a normal non-force push succeeded through the approved Git execution route; no credential, ACL, or machine security setting changed.

The frozen City v1 capture branch is remotely verified at `codex/ci/city-v1-baseline-reference-capture-20261214`, commit `0abf137efeccfc68cc1a0a5486876a4f2f858c7d`, tree `b5be3047634840c4b3ff620ad14034817b314ed3`. No manual push is needed. The exact local worktree and verification/push commands were returned privately to the owner.

### Dungeon Studio 1 hosted development checkpoint

The public CI branch uses a sanitized input snapshot based on public `main`, not the original local-only f46 commit or full tree. Snapshot source is `36143217f65935db2caba3f20e6219777c00804f` / tree `d1cc24673692033d08afc6544d894a8d5ebc23f3`; it contains 101 exact candidate Git blobs plus its source-binding manifest. The original relationship and omitted history are explicitly documented.

Workflow branch `codex/ci/dungeon-d1-development-snapshot-20261214` currently points to `c3eb8daae70c5d41f0f5a2723481af34e5eff987` / tree `e816e85932da097b4c467e833974f105f5def8da`. The workflow binds source and manifest identities, selects the pinned SDK, restores locked packages, builds Release and then runs the complete unfiltered Headless suite with an original TRX artifact and reconciled result counters. Product inputs were unchanged through the workflow-only corrections.

- [Run 49210118402](https://github.com/TorroisBr/Simulation/actions/runs/49210118402): source binding and SDK 10.0.404 passed; locked restore exited 1 with NU1004 because the locked solution graph requires `win-x64`. Build and Headless were NOT_STARTED.
- [Run 49210440239](https://github.com/TorroisBr/Simulation/actions/runs/49210440239): source binding stopped before SDK selection because the shallow clone lacked the public comparison base.
- [Run 49210855573](https://github.com/TorroisBr/Simulation/actions/runs/49210855573): source binding stopped before SDK selection because the shallow clone lacked the exact snapshot source object.
- [Run 49211025327](https://github.com/TorroisBr/Simulation/actions/runs/49211025327): source binding and SDK selection passed; locked restore exited 1 with NU1903, treating two high-severity NuGet audit findings as errors for locked `System.Text.Json` 10.0.15. The notices identify GHSA-jhxf-6qff-p2jg and GHSA-mr7c-36pq-2g89; the advisories list 10.0.16 as the fixed package version ([first advisory](https://github.com/advisories/GHSA-jhxf-6qff-p2jg), [second advisory](https://github.com/advisories/GHSA-mr7c-36pq-2g89)). Build and Headless were NOT_STARTED; no TRX exists. The run's diagnostic artifact is retained as artifact 16715874024, SHA-256 `25bfa2c18be44e75bdbcc4273c4c09bdc3e35721d395013cde7f1c9287b94c57`, expiring 2027-03-14.

No audit suppression, lockfile update or further run was made. D1's product build/full Headless result remains NOT_ESTABLISHED for f46. Dungeon owner review of the locked dependency and security notices is the next required source decision; preserve the original f46 candidate and the historical d69 result (99 passed, 2 failed, 0 skipped) separately.

### Core/Lab focused development route

Core owns the active 4cbc CW-2 correction; do not run the current dirty source state or substitute SDKs. Once the owner produces an immutable source checkpoint, the focused hosted route uses two project-specific SDK scopes:

- Core contract tests: repository-root CWD, root `global.json` selects SDK 9.0.315. Locked restore, Release build without restore, then no-build/no-restore test filtered to `FullyQualifiedName~Simulation.Core.Tests.Geography.ConnectedWorldTopologyContractTests`. Project TFM is net8.0; its references include Simulation.Core, DailyV1.DotNetHostIdentity, Simulation.Lab and the process-host fixture project.
- Connected World Lab acceptance: CWD `Tools/Simulation.Lab.GenesisNet10`, whose nested `global.json` pins SDK 10.0.404. Use the project-native locked restore and Release build for `Simulation.Lab.GenesisNet10.csproj`, then invoke `--acceptance-connected-world-v1 <owned-temp-parent>`. The project pins win-x64, runtime 10.0.15 and SelfContained. This acceptance runs inside the Lab process and its implementation declares `childProcesses=0`; it does not launch the DailyV1 Host. It uses the existing owner-checked scratch creator and produces no evidence files, so hosted job logs/result summary retain its exit and PASS marker separately from Core TRX.

Both hosted job parts must carry process-local `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false`, exact selected SDK probes, native exits and their own non-sensitive artifacts. Formal CoreValidation's local protected-evidence profile remains separate; no SDK 10.0.404 is substituted into its 9.0.315 root profile. No Core or Lab command was executed in this checkpoint.
