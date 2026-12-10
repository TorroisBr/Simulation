# _Garbage — current status

**Agent/role:** `_Garbage` — infrastructure / environment owner  
**Updated:** 2026-12-10 13:11:46 UTC

## Current assignment

Resolve bounded scratch/evidence custody handoffs for Host V4 / Atlas V3 and Dungeon synthetic qualification, while preserving reviewed candidates and execution boundaries.

**Status:** Host V4 / Atlas V3 candidate 3710767976b0af3fa16187d5604d7a8ff5b9d22c / tree 5d9b2db38e3df19aa94ddf5fc9b81a490a879180 remains Architecture static-review PASS and executable qualification NOT_EXECUTED, blocked by the SDK consumer handoff and scratch/TEMP custody route. Dungeon capture helper 519a4d9d64f8787f4525383c8bf6d60665ed307c remains Architecture PASS, synthetics NOT_EXECUTED. Dungeon caller candidate ee400bf06d32d7338e3b5e2afbaa836a196d7cb3 / tree 99de182e0146d16e92e3af4fc6c45ead6638b02c has Architecture NEEDS_CHANGES; synthetics remain NOT_EXECUTED. The product owner confirms their Windows account as Dungeon evidence custodian, custody role only. No approved Dungeon verifier/root policy/private handoff exists. No SDK, test, root, ACL, or product process ran.

## Candidate and scope

- Isolated branch: codex/tools/atlas-tooling-process-bounded-capture-20261210.
- Base: 1d3e148168968a3d903fcbbf898290d929085532 / tree fc057dfb62e16c0a95b25d50c49e4508b26d402a.
- Prior candidate: ee7e33c97b85ef30496cdd4a22a4654172f71e80 / tree 929fc6f71be6108bb1f6964ea30a0a2da259a093; Architecture review NEEDS_CHANGES.
- Current successor: 6b4656fad1e01490335e24a8edf82f058329fb97 / tree 7d327653a3abe079882c1ba73779abd7245da210; parent ee7e33c; local-only, clean.
- Two changed paths: Tools/AtlasNativeAcceptance/ToolingValidationProcess.psm1 and Tools/AtlasNativeAcceptance/tests/ToolingValidationProcessTests.ps1.
- Bounded v1 journal is evidence-only and never persists PASS; the versioned wrapper grants PASS/continuation only after journal/stream authentication, expected-marker verification and final readback within deadline. No-deadline callers retain the existing result and Int32 contract.
- Timeout event reports processWasLiveAtObservation, nominal deadlineUtc, observed deadlineObservedUtc, processCompletionUtc when available, elapsedMilliseconds and capture-finalization state. A bounded pre-start failure remains NOT_STARTED with no native exit.

## Validation and independent review

- Static PowerShell parser: PASS for both changed files. Committed git diff --check: PASS.
- Synthetic process-capture suite: NOT_EXECUTED. Do not treat the added synthetic cases as passing.
- Independent exact-tip Architecture review of 519a4d9: PASS/no findings.
- No SDK command, build, test process, product launch, root creation or ACL change occurred.

## Confirmed integration contract and blockers

- Dungeon Orchestrator confirmed the adapter will treat the v1 journal and stdout/stderr as evidence only; it will use the bounded wrapper's process state/outcome/canContinue as the stage result. Timeout status is non-continuable and does not assert liveness at the nominal cutoff.
- Architecture conditionally permits the v1 journal only as an internal low-level record behind the Dungeon-specific outer run record.
- No approved Dungeon scratch/TEMP/evidence-root ACL predicate, verifier or test-root route is available. The existing helper's non-reparse check is not a Dungeon ACL contract; Atlas ProtectedEvidenceRoot is not approved for Dungeon reuse.
- No roots were created and no ACLs were changed. Dungeon caller integration and product validation remain NOT_EXECUTED.

## Separate Host V4 / Atlas V3 track

Candidate 3710767976b0af3fa16187d5604d7a8ff5b9d22c / tree 5d9b2db38e3df19aa94ddf5fc9b81a490a879180 remains Architecture static-review PASS and executable-unverified. No SDK, build, synthetic test, publication or RunOnce occurred.

## Next action

Complete independent exact-tip Architecture review. If it passes, obtain the actual Dungeon test-root custody predicate before running the focused synthetic suite. Keep caller integration, product validation and publication separate; no execution is authorized by this report.

## Corrected timeout-observation successor — 2026-12-10 03:08 UTC

- Architecture review of `6b4656fad1e01490335e24a8edf82f058329fb97` / tree `7d327653a3abe079882c1ba73779abd7245da210` returned NEEDS_CHANGES. The successor `064bfa0c302aa1442455850893e83ac11c10a53f` / tree `beee50db466175b27797dbdb3728428c0c8b3d3f`, parent 6b4656f, fixes the private-callback scope, adds tri-state process observation (LIVE/EXITED/UNKNOWN with nullable liveness), maps UNKNOWN to generic INCONCLUSIVE, and corrects the launch-failure and final-journal timeout regressions.
- Changed scope remains the two existing process-capture module/test files. Static PowerShell parse and committed diff-check PASS. Synthetic tests remain NOT_EXECUTED due the unresolved approved Dungeon test-root predicate. Exact-tip Architecture review has been requested.
- Dungeon Orchestrator and Architecture confirmed this mapping for the future outer adapter: TIMED_OUT_LIVE means verified LIVE at the first post-deadline observation; TIMED_OUT_CAPTURE_PENDING means verified EXITED while capture remains pending; UNKNOWN remains generic INCONCLUSIVE without a liveness claim. Nominal deadline and observed time stay separate. All are non-continuable, and later Headless remains NOT_STARTED after a Build timeout.
- No SDK/build/test/product process, root creation, ACL change, caller integration, or publication occurred. Preserve the candidate until exact-tip review and root-custody resolution.


## Natural-reap custody correction — 2026-12-10 03:16:29 UTC

- Architecture exact-tip review of `064bfa0c302aa1442455850893e83ac11c10a53f` / tree `beee50db466175b27797dbdb3728428c0c8b3d3f` returned NEEDS_CHANGES: if liveness sampling failed, a later `HasExited` query could also fail before natural wait, releasing ownership too early.
- Successor `146838886702c50dc63c6370934e7e631ccd403d` / tree `4039170c0838c4dd72ab55ad7f8aa6286e49ccc1`, parent 064bfa0, now gates release on a successful natural `WaitForExit` return rather than a liveness query. A focused synthetic case injects an observation exception for a started child and asserts durable UNKNOWN/INCONCLUSIVE before natural-exit evidence, then non-continuable late exit 0.
- Changed paths remain the existing process-capture module and its synthetic tests. Static PowerShell parse and exact commit diff-check PASS. Synthetic suite remains NOT_EXECUTED because the approved Dungeon test-root custody predicate is unresolved. Fresh exact-tip Architecture review is requested.
- No SDK/build/test/product process, root creation, ACL change, caller integration, or publication occurred.


## Natural-wait retry successor — 2026-12-10 03:21:39 UTC

- Architecture review of `146838886702c50dc63c6370934e7e631ccd403d` / tree `4039170c0838c4dd72ab55ad7f8aa6286e49ccc1` returned NEEDS_CHANGES: a failure from the recovery `WaitForExit()` itself could still release process/reservation custody without confirmed natural exit.
- Successor `866e750e90ef83cc9ac4df69477448dbf3aeff05` / tree `d19548ddd261435f755c79bc8ea4281079591428`, parent 1468388, adds a bounded-path natural-wait retry that retains ownership until a successful wait return, records recovered wait-failure type in the existing journal fields, and adds a synthetic started-child case injecting both observation and first-wait failures.
- Changed paths remain the process-capture module and synthetic test script. Static PowerShell parse and exact commit diff-check PASS. Synthetic suite remains NOT_EXECUTED because the approved Dungeon scratch/evidence-root predicate is unresolved. Fresh exact-tip Architecture review has been requested.
- No SDK/build/test/product process, root creation, ACL change, caller integration, or publication occurred.


## Bounded wait-recovery successor — 2026-12-10 03:25:10 UTC

- Architecture review of `866e750e90ef83cc9ac4df69477448dbf3aeff05` / tree `d19548ddd261435f755c79bc8ea4281079591428` returned NEEDS_CHANGES: repeated bounded wait failures could enter natural waiting before the deadline callback had durably recorded the timeout.
- Successor `519a4d9d64f8787f4525383c8bf6d60665ed307c` / tree `6f27fc2dc522e17e2e3722ef48a9bbad51cec69b`, parent 866e750, retries bounded process waits against the monotonic deadline, records the first failure, and calls the deadline callback before switching to natural wait. Its synthetic case injects two pre-deadline wait failures and a post-record natural-wait failure, then checks ordering and non-continuable late exit.
- Changed paths remain the existing process-capture module and synthetic test script. Static PowerShell parse and exact commit diff-check PASS. Synthetic suite remains NOT_EXECUTED because the approved Dungeon scratch/evidence-root predicate is unresolved. Fresh exact-tip Architecture review is requested.
- No SDK/build/test/product process, root creation, ACL change, caller integration, or publication occurred.


## Exact-tip review completed — 2026-12-10 03:26:39 UTC

- Architecture General returned PASS/no findings for `519a4d9d64f8787f4525383c8bf6d60665ed307c` / tree `6f27fc2dc522e17e2e3722ef48a9bbad51cec69b`. It confirmed deadline retries remain monotonic/bounded until timeout persistence, after which natural waiting retains custody, and late zero exit stays non-continuable.
- The candidate remains local-only and executable-unqualified. Static PowerShell parsing and exact commit diff-check PASS; the synthetic suite remains NOT_EXECUTED because no approved Dungeon test-root custody predicate is available.
- Exact helper candidate/API handoff was sent to Dungeon Orchestrator. No caller integration, SDK/build/test/product process, root creation, ACL change or publication occurred. Next action: Dungeon/Release must provide the approved test-root custody predicate before synthetic execution.

## Host V4 / Atlas V3 qualification route — 2026-12-10 03:32 UTC

- Candidate 3710767976b0af3fa16187d5604d7a8ff5b9d22c / tree 5d9b2db38e3df19aa94ddf5fc9b81a490a879180: Architecture static review PASS; candidate is local-only; executable qualification NOT_EXECUTED.
- Independently verified from the exact candidate source: the inventory synthetic project is a console executable and creates its test workspace beneath Path.GetTempPath(). The project-level global.json selects SDK 10.0.404. No SDK command was run.
- Owner-reported in the current Release report: the approved SDK identity is retained in protected custodian records, while the intended Atlas executor cannot access the handoff. This is an executor/custody limitation, not evidence that the SDK is absent from the machine. No approved owner-operated execution route is recorded here.
- Owner-reported documented sequence from Tools/AtlasNativeAcceptance: locked restore of PublicationInventory.Tests/AtlasPublicationInventory.Tests.csproj; Release build with --no-restore; execute the compiled inventory test DLL. The README separately documents the acceptance-tool self-test and executable regression sequence. These commands were not run.
- Independently verified helper boundary: ProtectedEvidenceRoot.CreateFresh validates/protects the evidence child, but is not a scratch/TEMP policy and does not establish an approved parent. Architecture's existing conditional allowance applies to an evidence child under a separately approved parent; it does not authorize a scratch child or generic Path.GetTempPath() use.
- Blockers: (1) the SDK custodian must provide the approved executable identity/selection handoff to the intended executor or confirm an already approved owner-operated context; (2) Release/Architecture must identify the approved run-specific scratch/TEMP custodian and predicate applicable to this console consumer. Until both are available, no compliant synthetic execution route is established.
- Next action: obtain those two bounded handoffs through Release/Architecture, then recheck exact candidate and consumer-specific preflight before any separately authorized tooling qualification. No candidate redesign, alternate SDK probing, root creation, ACL change, publication, or product launch is part of this status update.

## Host tooling command handoff — 2026-12-10 03:36 UTC

- Exact reviewed README working directory: Tools/AtlasNativeAcceptance. These are command vectors only; they were not invoked.
- Acceptance self-test: `dotnet .\bin\Release\net10.0-windows\AtlasNativeAcceptance.dll --self-test`. Success requires native exit 0 and output marker `ATLAS_NATIVE_ACCEPTANCE_SELF_TEST=PASS;Assertions=<count>`; the executable also emits its synthetic summary. Failure emits the corresponding FAIL marker and exits 1.
- Executable regression: `dotnet ..\AtlasNativeAcceptance.Tests\bin\Release\net10.0-windows\AtlasNativeAcceptance.RegressionTests.dll --tool-assembly .\bin\Release\net10.0-windows\AtlasNativeAcceptance.dll`. Success requires native exit 0 and both `ATLAS_NATIVE_ACCEPTANCE_EXECUTABLE_REGRESSION=PASS;Checks=13` and `ATLAS_NATIVE_ACCEPTANCE_MANIFEST_PREFLIGHT_REGRESSION=PASS;Checks=11`. The regression checks Windows x64 and the pinned .NET runtime before running; internal default-mode and incomplete-RunOnce children must exit 64, and the self-test child must exit 0. It launches the compiled tool only in synthetic/default/incomplete modes, not Atlas or Host.
- These vectors supplement, and do not replace, the inventory console sequence or its unresolved SDK handoff and scratch/TEMP custody prerequisites. No SDK or application process was started.

## Dungeon caller root-custody handoff — 2026-12-10 03:59:52 UTC

- Dungeon Orchestrator reports caller candidate ee400bf06d32d7338e3b5e2afbaa836a196d7cb3 / tree 99de182e0146d16e92e3af4fc6c45ead6638b02c; synthetic cases are present but NOT_EXECUTED. The candidate requires a custodian verifier result bound to the run before it starts.
- Architecture General's current report says the caller's present preflight checks root existence and leaf non-reparse state, then accepts a run-ID/reference result; this does not bind the attestation to the actual root used and does not cover child TEMP/TMP scratch. Architecture requires the approved attestation to cover the actual roots, ancestry, effective access and run isolation before stage start.
- Architecture General has defined the minimum Dungeon pre-start attestation contract. The product owner now reports a Dungeon-scoped confirmation of their Windows account as local evidence custodian; that confirms the custody role only. No approved root predicate, verifier, or private handoff route is available. The conditional Host evidence-child helper does not authorize Dungeon roots or scratch.
- **Next action:** Release/Architecture must confirm the execution identity and approve the root classes, verifier, and private evidence route. Then the caller attestation must bind RunId/executor to each actual scratch/evidence root, including role, canonical identity, ancestry/redirection, effective access/isolation, freshness, and disjointness. Until this handoff is approved, keep the caller synthetic suite NOT_E## Proposed Dungeon root verifier contract — 2026-12-10 13:11:46 UTC

- The owner-confirmed local Windows account is the Dungeon evidence custodian only. This is not authorization to provision roots, alter ACLs, or execute a runner.
- No current helper is sufficient. The Dungeon caller's reported presence/leaf-reparse check and RunId/reference do not bind the reference to the actual roots or scratch use. Host ProtectedEvidenceRoot is not approved for Dungeon/TEMP; ToolingValidationProcess captures process results but does not attest roots.
- Proposed bounded verifier (new Dungeon-specific, read-only): accept RunId, actual executor identity, process-resolved TEMP and TMP, any separately configured test work directory, and evidence destination. Return a versioned typed result with PASS/FAIL and a protected attestation reference; privately bind each root role to its canonical path and stable directory identity.
- Before any child start or run-evidence write, verify each root is a dedicated fresh run child; inspect every ancestor and leaf for redirection/reparse/substitution; evaluate effective access against an Architecture/Release-approved predicate; bind executor-required scratch/capture access and deny unauthorized mutation/replace/redirect/take-control rights; and prove scratch roles and evidence destination do not overlap or substitute for one another. If TEMP/TMP resolve to one directory, attest both aliases to that same identity; if distinct, attest each separately. A distinct test work directory is another role.
- The private immutable attestation record should bind schema/version, RunId, executor identity, issuance/freshness, each root role/path/stable identity, ancestry and redirection results, effective-access policy reference/result, isolation/freshness/disjointness results, and an opaque protected reference. Keep raw paths and access details within approved custody.
- The caller must compare returned root identities to the actual environment/destination immediately before each stage boundary and retain or revalidate the binding. Any missing, stale, untrusted, or mismatched result yields NOT_STARTED with no child launch. After a permitted run, use the existing bounded capture helper for native result and separate streams; final evidence readback must confirm each recorded item's identity, length and digest under the attested evidence root before the outer record can pass.
- Architecture/Release still must approve the exact effective-access predicate and the verifier/private handoff. No root or ACL operation occurred; this proposal is not an approved policy and caller synthetics remain NOT_EXECUTED.
