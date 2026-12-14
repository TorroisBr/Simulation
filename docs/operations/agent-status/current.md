# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-14 15:12 UTC  
**Assignment:** Correct the bounded CW-2 shared-Core topology implementation against accepted design `f6542c78b0eb8934db0f094388bb0775ffdc5825`.  
**Status:** Corrected source candidate `926fcf183e3c77c40bfaa6f215936e280150f93a` / tree `42c2c6da4c0c8055dd62be2316696f78a3` has independent Architecture static **PASS**. A public-base CI snapshot and workflow are prepared locally; final exact-tip workflow review is pending. No build, acceptance, or hosted run has been performed for this source candidate.

## Baseline and implementation

- Frozen noncanonical baseline: `6a4ec56d8baeb7b90ae71d951fa05980d23b4226` / tree `37be0624ee5bd027e5aeeb882e078e82ebb156d8`.
- Accepted immutable design: `f6542c78b0eb8934db0f094388bb0775ffdc5825` / tree `ce4898c8931b20e0c023eac722df3d2b2cb0fb4c`.
- Candidate `829e34f0cc30738939f580e92a31477fbb5b5f20` moved the unchanged Unity-independent `LocalTopologyPath` type into shared Core compilation. Architecture static review passed that correction.
- Candidate `ac2738177912db40265706d92ca84ce8c01b0479` added the missing parenthesis reported by hosted compiler CS1026. Architecture static review passed that correction.
- Candidate `926fcf183e3c77c40bfaa6f215936e280150f93a` restores the approved opaque topology stamp from the validated pre-copy owner-cut witness, emits the approved four-field site row, and requires stamp stability through Days 1–3 and between deterministic runs. Publication rollback is bound to a unique pending session-exchange token, consumed on successful session CAS; post-commit rollback is rejected. Core.Tests updates the closed profile row and malformed-stamp negatives. Daily-v1 behavior is unchanged. Scope is seven paths. Architecture exact-tip static review is **PASS**, no findings.
- Static source verification: exact commit/tree/parent and clean worktree; `git diff --check` passes. No local build or tests.

## Hosted development feedback

- Earlier workflow run **49307925193** failed its manifest checkout-byte preflight. Workflow-only correction `7a8856241e515e4e6581f1dea94537406cc6ac54` was independently reviewed.
- GitHub Actions run **49309334768**, on earlier source snapshot `d469a7ca7d41ae5911e448bdf9cb6ee7b401de77` (candidate `829e34f`), passed source binding, SDK 10.0.404 selection, and locked win-x64 restore (native exit 0), then failed Release build with CS1026 “) expected” in `ConnectedWorldProfileAcceptance.cs` (native exit 1). Lab acceptance was skipped. This preserved compiler finding does not apply to corrected `926fcf1`.
- Fresh source snapshot `f617827de172c2fef73058a333b0879fd6a2cc15` / tree `16b7f66039c045fd587470456c9017fd06035bfc` has public main `002a55859544d1e26247c274e6d52590fa671a90` as sole parent and adds only 359 manifest-bound inputs plus the manifest. All 359 paths are additive; six compiled inputs differ from the prior snapshot. Core.Tests remains outside this Lab closure.
- Workflow successor `73f980caff8e75901c02d6ba6cc7282b6b5a482f` added only `.gitattributes` and the workflow. It disables text conversion for the checkout, with explicit LF for the manifest/workflow, and verifies each manifested file's raw checked-out bytes against its committed Git blob and length. Architecture review found the pinned manifest digest still represented the CRLF working copy, so the exact review was **NEEDS_CHANGES**; no hosted run was started.
- One-line workflow successor `136a6a2c6d6590be215715dedab54f582c2c5e43` pins the SHA-256 of the committed 69,816-byte LF manifest blob. A fresh attribute-aware checkout of the manifest matched its committed blob and LF digest; the 359-input source checkout matched all Git blobs. Five embedded PowerShell blocks parse with zero errors; diff-check passes; public main still matches the snapshot parent. All three newly exposed commits have the approved project author and committer identity. Independent exact-tip review of `136a6a2` is pending. No source build or hosted CI run occurred.

## Next action and boundaries

- After exact workflow review passes, publish the fresh dedicated `codex/ci/*` branch and run its focused Core/Lab Release build plus in-process acceptance once. This is development feedback only and launches zero child processes.
- Core.Tests remains deferred because its effective input closure and four documentation CSV fixture classifications are unresolved. Do not substitute the Lab job for Core.Tests or CoreValidation.
- No CoreValidation, Host, Atlas, Unity, application launch, promotion, publication qualification, Phase closure, or V2 implementation occurred. The separate CW-3 population candidate remains preserved and unchanged.
