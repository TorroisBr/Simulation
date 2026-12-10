# Dungeon Studio Orchestrator — current status

**Agent/role:** Dungeon Studio Orchestrator  
**Updated:** 2026-12-10 01:45:06 UTC

**Assignment:** Prepare the bounded Dungeon validation caller for candidate f46.  
**Status:** PREPARATION — isolated E: branch contains the exact reviewed argument guard; caller integration is blocked on infrastructure approval of live-timeout custody and a run-specific protected-root attestation. The earlier Studio 1 partial remains untouched; its current location/status is unknown.

## Source and candidate identity

- Reviewed design tip: `a60733457bbb03585bd31a520089b474b1d2d37b`, tree `b3385fa03bd7cce1fcdaf03e2e915318be2e106b`.
- Approved source baseline: `a06c3ea679e4a8a00d5ddbd58dddc6618bad7678`, tree `7654c9e647904dd6f8d36ffe29ac8b1479a3f6e3`.
- Last verified at the pause: branch `codex/dungeon/studio-1-implementation`, HEAD at the design tip, with uncommitted changes limited to `StudioViewModel.cs` and `MapCanvas.cs`; the MainWindow integration and focused tests were not present in that partial state. Current location/status of that C: Codex worktree is **unknown**. The current E: repository worktree registry does not list that C: path/branch; this does not establish that the checkout was deleted or preserved.

## Caller preparation candidate

- Branch: `codex/dungeon/validation-caller-20261210`, local-only, at `3945330180588b0e749be7956eca862dcd2acdbf`, tree `eb1edd9400077d17e41cca620cd4d8a17e791538`, based on f46. This E: worktree is clean. It fast-forwarded only to the exact reviewed Dungeon argument-guard tip; no Dungeon-specific outer caller or capture journal is integrated yet.
- The test project input `DungeonStudio/tests/Dungeon.Studio.Tests/Dungeon.Studio.Tests.csproj` is tracked in this branch and its locally measured SHA-256 matches `e458b3f3737fe6a3fcf7a423eb0b5ebc528a540a56f4ca945b1a5038c0c1f318`.

## Completed work and review

- The reviewed design specifies typed view-only room/passage navigation, exact existing identities, stable parallel-passage cues, synchronized selection, pan-only reveal, and Delete suppression while Directory focus is held.
- The exact design tip received **PASS** from the specialized Dungeon Studio Architect and **PASS** from Architecture General.
- The partial implementation adds directory-entry projection and stable ordinal-ID parallel cues in the view model, plus selection-only camera updates and pan-only target reveal in the map canvas. This implementation has not received independent review.

## Separate validation-caller coordination

- Release reported the test-only candidate `f46eb51ef75b2ce21c835e93e7defbe19913ec64`, tree `8cd8bda93220553d6cfdb0c921eda038e0586e99`, with the previous authorized attempt **NOT_EXECUTED** because the argument preflight failed before build. The runtime argument-array shape remains unknown.
- Release supplied the approved build vector `build .\\DungeonStudio.sln --configuration Release --no-restore --verbosity minimal -m:1 -nr:false` and the user-confirmed full Headless vector `test .\\tests\\Dungeon.Studio.Tests\\Dungeon.Studio.Tests.csproj --configuration Release --no-build --no-restore --verbosity minimal -m:1 -nr:false`.
- Independently checked the published validation evidence policy and .NET TRX evidence contract on `codex/status/release`. No approved Dungeon `Process.Start` consumer or general process-capture/result package contract was identified in those documents. The TRX contract is a separate CORE-A evidence-packaging design, not a Dungeon caller contract.
- Requirements were sent directly to Release: preserve the exact argument vectors; start Headless tests only after a successful build native exit; on start failure, timeout, nonzero, or unknown exit, mark tests `NOT_STARTED`; capture complete stdout/stderr and native exit while draining redirected streams concurrently; bind execution to source/test inputs and tool identity; and retain raw output only through an already-approved protected evidence mechanism with create-new behavior and a sanitized Git summary.
- The reviewed guard candidate `3945330180588b0e749be7956eca862dcd2acdbf` / tree `eb1edd9400077d17e41cca620cd4d8a17e791538` has 115 reported synthetic assertions and exact-tip review PASS, but no Process.Start integration; it does not by itself meet the caller requirements.
- Release has now reported a separate candidate `1d3e148168968a3d903fcbbf898290d929085532` containing `Invoke-ToolingNativeStep` (`Process.Start`, separate stream files, native exit/result record, capture-gated PASS). It is outside the reviewed f46/3945 base, its synthetic suite was reported unrun, and `_Garbage` has not yet confirmed reuse/approval. Treat it as **unverified and not integrated** pending owner disposition; no command was run.
- No product source was changed and no build, test, SDK command, protected-path search, old-root reuse, or product validation was performed for this handoff. This requirements response grants no execution authorization.

## Process-capture design follow-up

- Release reported that Architecture General accepts `atlas-tooling-process-result-v1` only as an internal journal behind a Dungeon-specific outer run adapter. The outer adapter must bind candidate, complete inputs, tool, CWD, argv, Build and Headless, with protected verifiable stream references; Headless may begin only after Build exit 0 and finalized capture.
- Release accepted **15 minutes for Build and 15 minutes for full Headless**, measured monotonically from successful process start and through capture finalization. These are classification limits only: no termination or detach; a live timeout remains `TIMED_OUT_LIVE/INCONCLUSIVE`, later stages are `NOT_STARTED`, custody remains through natural exit, and a late exit cannot become PASS. This is an operational default, not a benchmark.
- Required outer-run bindings sent to Release: f46 commit/tree and a full influencing-input inventory; owner-reported ignored test-project SHA-256 `e458b3f3737fe6a3fcf7a423eb0b5ebc528a540a56f4ca945b1a5038c0c1f318`; exact CWD and both confirmed argument vectors; SDK/runtime/host and tool identities; Build-produced test/dependency assembly SHA/MVIDs; native stage state/exit, complete stream references/bytes/hashes, and actual test result counts. No argument vectors were changed.
- No approved protected root/verifier is identified yet. `_Garbage` is a potential custodian, not a confirmed authority; Release must obtain a run-specific root/ACL/readback attestation from the designated custodian or fail preflight.
- Read-only inspection of the proposed `1d3e148...` helper found synchronous unbounded `WaitForExit()` and result conversion that requires completed output/native exit; it exposes no `TIMED_OUT_LIVE` return to the caller. It cannot implement the accepted no-termination deadline semantics as-is. Infrastructure must approve a custody-preserving async pattern/API before integration.
- These are design requirements only. No root, process, build or test was touched; no execution authorization was granted.

## Validation

- Dungeon Studio 1 build: **NOT_EXECUTED**.
- Focused Avalonia Headless tests: **NOT_EXECUTED**.
- Full Dungeon deterministic and Studio suites: **NOT_EXECUTED**.
- Implementation `git diff --check`: **NOT_EXECUTED**.
- The separate f46 attempt was reported by Release as **NOT_EXECUTED**; it is not evidence of a build/test failure or pass.
- The guard candidate’s 115 synthetic assertions and exact-tip review PASS were previously reported by Release. They were not rerun; no new outer-caller synthetic cases exist yet.

## Facts and authorization

**Independently checked:** The design baseline identities and reviews are recorded above. Public validation policy and .NET TRX guidance were read from the Release status branch; neither documented the requested Dungeon process caller/capture interface. Read-only Git history checks confirm `f46eb51...` descends from `a607334...` through `925229ca`, `08936623`, and `d69dc290`. `925229ca` touches `StudioViewModel.cs` and `MapCanvas.cs` and also adds `MainWindow.cs` and `MainWindowHeadlessTests.cs`; later commits refine those files. This proves functional-area overlap, not exact equality with the prior uncommitted diff. The E: repository's worktree registry no longer lists the former C: partial path/branch. I did not access or alter that checkout, files, index, or worktree metadata.

**Owner/Release-reported:** Release authorized preparation of a validation caller with no SDK/build/product-test execution. Release accepted 15m/15m as classification deadlines and Architecture General accepted the tooling journal only as an internal record behind a Dungeon-specific adapter. Infrastructure approval for the live-timeout custody boundary and protected-root attestation remains pending.

## Blocker, dependency, and next action

- The former C: partial checkout’s present state cannot be confirmed from the E: registry. Release reports a clean E: successor at `f46eb51ef75b2ce21c835e93e7defbe19913ec64`; its ancestry and overlapping implementation changes are verified, but exact incorporation of the uncommitted C: hunks is not. **Pending handoff:** DUNGEON-STUDIO-1-WORKTREE-HANDOFF-20261209-01 — recipient: Simulation Release Orchestrator; next action: safely reconcile the old C: checkout if it remains available, compare its exact diff to the descendant commits, and record disposition without resetting, deleting, overwriting or assuming prior partial state is preserved; disposition: pending.
- The caller remains dependent on Infrastructure confirming an API that can classify a live process at 15 minutes while retaining process/stream/root custody until natural exit, and on the designated evidence custodian attesting the exact protected root. Candidate `1d3e148...` is not integrated. Once those boundaries are confirmed, implement the outer adapter and bounded synthetic cases, then request independent exact-tip review. No SDK/build/product test or launch is authorized.
- Keep both f46 and the earlier C: partial untouched; do not access the latter. Keep the new caller branch local-only. Do not publish product source, merge, promote, or run SDK/build/product validation.
