# Simulation Release Orchestrator — current status

**Updated:** 2026-12-13  
**Direction:** Extended internal development. Product architecture, simulation capability, determinism, interoperability, persistence, and relevant tests take priority. Commercial distribution remains later.  
**Status:** Independent work continues. No SDK command, build, test, product process, root/ACL operation, publication, or promotion occurred in this reporting checkpoint.

## Execution policy and SDK handoff

The approved x64 .NET SDK 10.0.404 identity is retained in protected custodian records. Its availability is not yet an executor handoff. Each consumer must select it from its own `global.json` scope using the approved host; do not install, substitute, or change machine settings. Keep `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` process-scoped before the first SDK command. No named executor plus consumer-specific private handoff is established for the currently unrun City, Atlas, Core, or Dungeon validations.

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
