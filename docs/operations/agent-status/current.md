# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-14 00:52 UTC
**Assignment:** Correct CW-2 shared-Core topology implementation against accepted design `f6542c78b0eb8934db0f094388bb0775ffdc5825`.
**Status:** Successor `4cbc147b24d4dd506b87c98dd81661a0494ff6b9` is committed on the isolated noncanonical candidate branch, local-only. Architecture General exact-tip review is **NEEDS_CHANGES** in `ARCH-CW2-IMPLEMENTATION-05` (report commit `9e8300981058fc9f24c948d58ccb412ca14b6d56`). The existing Core correction sequence is active; this update reconciles status only. Build/test execution remains **NOT_EXECUTED** pending the Release authorization route.

## Baseline and design authority

- Frozen noncanonical Core baseline: `6a4ec56d8baeb7b90ae71d951fa05980d23b4226` / tree `37be0624ee5bd027e5aeeb882e078e82ebb156d8`.
- Accepted immutable design: `f6542c78b0eb8934db0f094388bb0775ffdc5825` / tree `ce4898c8931b20e0c023eac722df3d2b2cb0fb4c`. The accepted design remains closed.
- Original implementation `44a792910576da0a86477603d38d612c699071a1`, first correction `0093e2f216d54895eb900cc0b9911a6fba577eae`, reviewed predecessor `58ac113c2e61b1a7d35a26cdcb84e0efc7930246`, and reviewed-but-needs-changes candidate `9870dd34519128599750f6d82e41382cbd64e434` remain preserved with their actual review dispositions.

## Current candidate and review

- Candidate: `4cbc147b24d4dd506b87c98dd81661a0494ff6b9` / tree `4fd0f4134aa32d3500b07cc93cd2fbc3c147519c`, parent `9870dd34519128599750f6d82e41382cbd64e434`; 11 Core/Lab/test paths changed. It is **local-only**, not canonical.
- The previous exact-tip review of `9870dd3` returned **NEEDS_CHANGES** for P12-C spatial exact-zero admission being checked after CW topology additions, and for the site store not being identity-bound/sealed with rollback restricted to its exact unpublished owner. This successor captures and retains P12-C roots against the original Daily-v1 spatial baseline before CW adds its locations/bindings; the populated session consumes those roots without weakening the legacy guard. The site store now participates in the exact runtime/token seal, rejects writes and rollback while sealed, and can be unsealed only during rollback by the exact unpublished owner. Application publication marks that owner published, after which genesis rollback is rejected.
- The public site row remains the approved four fields (`siteInstanceId`, `definitionId`, `p8LocationId`, `topologyStamp`) within the three approved capabilities. Private graph and witness data remain inside Core.
- Focused source tests cover exact/swapped owner-location bindings, directed Ruin entry-to-interior reachability, private rollback, post-seal writes, seal rollback, and rejecting cloned authority stores at capture.
- Architecture General exact-tip review is **NEEDS_CHANGES**, not pending or PASS. The report records:
  1. Two C# compile blockers: the containing store invokes the nested seal token's private constructor, and the initial-publication method redeclares `connectedWorld` in overlapping pattern-variable declaration spaces.
  2. The populated P8-C anchor census is still rejected at Connected World startup, advance, and capture because the shared anchor provider reports two real typed bindings while Daily-v1 labels that section exact-empty. Connected World must use its exact live anchor witness without weakening Daily-v1 or P12 continuation contracts.
  3. Publication and rollback ownership are not one atomic authority transition: the active session becomes visible before the rollback guard is set, and identity-registry undo can remove the installed members without the seal token. Keep the composed runtime local until sealing succeeds and make published state authoritative for each undo route.
  4. The replacement-site-store regression must use a distinct store with identical rows and revision.
- Architecture states that the existing production-path acceptance entry can exercise publication, rollback rejection, and two fresh Day 1–3 sequences after source PASS and separate execution authorization. Its result remains **NOT_EXECUTED**.

## Checks and validation

- Independently verified from Git: exact candidate SHA/tree/parent, frozen base, 11-file successor scope, clean worktree, and `git diff --check` PASS. These static checks do not supersede the Architecture findings above.
- Existing Core/Lab in-process acceptance source exercises two fresh Day 1–3 sequences, same-owner Market quantity/revision progression, coherent Day 3, closed schema/capabilities, census-witnessed Daily capture, and legacy Daily compatibility. This is prepared source, not a new test result.
- No build, unit test, acceptance invocation, Host, Atlas, Unity, or other product process ran for this successor. Validation is **NOT_EXECUTED**; no evidence was produced.

## Dependencies and next action

- Core/Architecture: continue the already active bounded correction sequence against `ARCH-CW2-IMPLEMENTATION-05`; this status update does not duplicate or change that assignment.
- The checked isolated implementation worktree remains at `4cbc147b24d4dd506b87c98dd81661a0494ff6b9`; no corrected successor is present there. The four Architecture findings remain open, so a post-correction validation package is not ready.
- Release Orchestrator's current report says CoreValidation's SDK 9.0.315 profile is not an established CW-2 route; the focused executor, command/CWD, and result-retention route are unresolved, and the other profile's evidence-root route has no established applicability here. Do not substitute SDK 10.0.404 into that CoreValidation profile or infer authorization from SDK availability.
- After source correction and exact-tip PASS, bind the focused Core test and Lab acceptance projects to their exact SDK pins, commands/CWD, locked inputs and generated assets, authorized executor, and result-retention mechanism. Release must separately authorize execution. No build/test/SDK execution is authorized by this status update.
- Preserve CW-3 population candidate `e00b7146a2a158a2a55a4a061f73e14181d78755` and its separate evidence. Production Net10 Host response-body and paired Atlas conformance remain unverified.
- Travel, persistence, population integration, speculative networking, promotion, and Phase closure remain outside this assignment.

## CW-2 corrected source and focused CI preparation — 2026-12-14

- **Corrected product candidate:** 2e9e30f2ac956e58b74567b2101f841697a277fe / tree 9cf6baaa7cfe2093f87328c73834db0b07d721e, parent 4cbc147b24d4dd506b87c98dd81661a0494ff6b9, based on frozen noncanonical Core 6a4ec56d8baeb7b90ae71d951fa05980d23b4226. Architecture General exact-tip review is pending; no build or test is claimed.
- **Development CI snapshot:** dedicated branch codex/ci/cw2-lab-development-20261214; snapshot 60bb9970b77f4c593aaa7621912d7a0ac8aaf889 / tree fcf7433fa3b1e0895f8ce9ea45de2285b8d4bdc8, based directly on public main 002a55859544d1e26247c274e6d52590fa671a90. Its source-binding manifest covers 358 exact Core/Lab project-reference and compile inputs from the corrected candidate, plus the manifest itself.
- **Workflow candidate:** 02860fb6d44775fe5044a405eec0bffcf1a6af04 / tree 96d174c66dd901de3e3e2da3e5d698de1178f01b, parent the source snapshot. It adds only the workflow and LF rules for workflow/source-manifest checkout.
- **Preparation checks:** exact snapshot path/blob/size comparison, additive public-base diff, and source-disclosure scan passed; disclosure scan reported zero private path, credential-assignment, email, or license-marker findings. Embedded PowerShell parser reported 5 blocks and 0 errors; git diff --check passed. These are static preparation checks, not a product validation result.
- **Authorized focused job scope:** the reviewed job is intended to select the nested .NET 10 SDK, run locked win-x64 restore and Release build, then invoke the in-process --acceptance-connected-world-v1 entrypoint. The expected acceptance marker requires two fresh Connected World runs with three boundaries each, legacy Daily compatibility, zero child processes and zero evidence files. Core.Tests remains deferred; no Host, Atlas, Unity, promotion or publication qualification is claimed.
- **Execution status:** the CI snapshot/workflow are committed locally but not pushed; GitHub Actions has not run. No local SDK/build/test command, Host process, Atlas app, Unity app, protected-evidence operation or canonical change occurred.
- **Dependencies and next action:** obtain the pending exact-tip Architecture disposition and complete the final public-branch preflight; then publish only this dedicated codex/ci branch and inspect one hosted result. The separate Core.Tests closure remains deferred pending disposition of its four documentation CSV fixtures and input closure.

## CW-2 hosted preflight failure and bounded correction — 2026-12-14

- **Hosted attempt:** GitHub Actions run 49299051641 completed with failure in the workflow’s source-manifest checkout-byte preflight. Checkout, source snapshot commit/tree, source manifest Git blob, and snapshot ancestry checks passed. The guard then rejected the manifest’s raw checkout SHA because it expected the local CRLF worktree hash while the committed source manifest is LF. SDK setup, restore, build, and Connected World acceptance were skipped. This is a workflow/preflight defect, not product compilation or regression feedback.
- **Correction:** workflow-only successor 8e7d30e526fdf1377438d23df52229d3c0db260f / tree 4bfa67ff5e45a05c89edd4b7182b8187abbddffb, parent 02860fb6d44775fe5044a405eec0bffcf1a6af04. It pins the SHA-256 of the committed LF manifest blob and accepts workflow-only successors while requiring the exact approved source snapshot to remain an ancestor and the cumulative workflow delta to stay within the two approved support files.
- **Static correction checks:** the embedded PowerShell blocks parse (5 blocks, 0 errors); the expected manifest SHA-256 matches the committed blob; only the workflow file changed; diff-check passed. No second hosted attempt has run.
- **Preserved scope:** product source candidate remains 2e9e30f2ac956e58b74567b2101f841697a277fe / tree 9cf6baaa7cfe2093f87328c73834db0b07d721e, still awaiting Architecture General exact-tip review. No local SDK/build/test, Host, Atlas, Unity, protected-evidence operation, or canonical change occurred. Core.Tests remains deferred.
- **Next action:** publish the workflow-only correction on the same dedicated codex/ci branch, verify remote identity, then inspect the resulting hosted run as a separate attempt. Any process-initialization failure will be reported separately from compiler or product-test feedback.

