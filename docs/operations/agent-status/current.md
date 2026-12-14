# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-14 14:44 UTC  
**Assignment:** Correct the bounded CW-2 shared-Core topology implementation against accepted design `f6542c78b0eb8934db0f094388bb0775ffdc5825`.  
**Status:** Corrected source successor `926fcf183e3c77c40bfaa6f215936e280150f93a` / tree `42c2c6da4c0c8055dd62be2316696f78a3f382a0`, parent `ac2738177912db40265706d92ca84ce8c01b0479`, is committed on the isolated noncanonical CW-2 branch. Exact-tip Architecture review is pending. No build/test result applies to this successor.

## Baseline and implementation

- Frozen noncanonical baseline: `6a4ec56d8baeb7b90ae71d951fa05980d23b4226` / tree `37be0624ee5bd027e5aeeb882e078e82ebb156d8`.
- Accepted immutable design: `f6542c78b0eb8934db0f094388bb0775ffdc5825` / tree `ce4898c8931b20e0c023eac722df3d2b2cb0fb4c`.
- Prior product candidates remain preserved. Architecture review of `2e9e30f2ac956e58b74567b2101f841697a277fe` identified the missing Net10 acceptance parenthesis, omitted approved `topologyStamp`, and unrestricted publication-mark rollback.
- Candidate `829e34f0cc30738939f580e92a31477fbb5b5f20` moved the unchanged Unity-independent `LocalTopologyPath` type into shared Core compilation and fixed the reported Core compile input gap. Architecture static review passed that correction.
- Candidate `ac2738177912db40265706d92ca84ce8c01b0479` fixed the hosted CS1026 syntax failure. Architecture static review passed that one-line correction.
- Current successor `926fcf1` restores the approved opaque topology stamp from the validated pre-copy owner-cut witness, checks it across Days 1–3 and in the deterministic signature, restores the four-field approved site row, and updates closed-profile tests. It also binds publication commit/rollback callbacks to an opaque per-attempt token, committing after the session CAS and rejecting post-commit rollback. Daily-v1 behavior is unchanged. Diff scope is seven Core/Lab/acceptance/test paths.
- Current successor `926fcf1` is **not independently reviewed yet**. `git diff --check` passed; no local build or tests were run.

## Hosted development feedback

- The first hosted job on the earlier CI snapshot reached source preflight and exposed a CRLF-versus-LF manifest hash assumption. The workflow-only correction was independently reviewed and is `7a8856241e515e4e6581f1dea94537406cc6ac54`.
- GitHub Actions run **49309334768** on that workflow passed exact source binding, SDK 10.0.404 selection, and locked win-x64 restore (native exit 0). Release build then failed with **CS1026: `)` expected** in `ConnectedWorldProfileAcceptance.cs`; native build exit 1 and in-process acceptance was skipped. This is a compiler failure on the earlier `829e34f` source snapshot, not a test result for `926fcf1`.
- The syntax correction is in `ac273817`; the newly corrected `926fcf1` has not yet been included in a fresh CI snapshot or run.
- Public CI snapshot/workflow records remain separate from product candidate history. Only the dedicated `codex/ci/*` route is used for hosted development.

## Next action and boundaries

- Await independent exact-tip Architecture review of `926fcf183e3c77c40bfaa6f215936e280150f93a`. After PASS, prepare a new public-base source snapshot bound to this exact candidate, recheck disclosure and ancestry, then run the dedicated hosted Core/Lab Release build and in-process acceptance.
- Core.Tests remains deferred; its effective input closure and four documentation CSV fixture classifications are unresolved. Do not substitute the Lab job for Core.Tests or CoreValidation.
- No CoreValidation, Host, Atlas, Unity, application launch, promotion, publication qualification, Phase closure, or V2 implementation occurred. The separate CW-3 population candidate remains preserved and unchanged.
- The current topology witness/rollback changes are preparation for review only. No acceptance result or product PASS is claimed.
