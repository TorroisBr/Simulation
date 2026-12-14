# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-14 15:21 UTC  
**Assignment:** Correct bounded CW-2 shared-Core topology implementation against accepted design `f6542c78b0eb8934db0f094388bb0775ffdc5825`.  
**Status:** Source candidate `926fcf183e3c77c40bfaa6f215936e280150f93a` / tree `42c2c6da4c0c8055dd62be2316696f78a3` has independent Architecture static **PASS**. Its public-base snapshot/workflow passed exact-tip review and disclosure/checkout-byte checks. Hosted job **49319090756** completed: SDK selection, locked restore, and Release build passed; in-process acceptance exited 1 before genesis. CW-2 remains unqualified.

## Source and validation history

- Frozen noncanonical baseline: `6a4ec56d8baeb7b90ae71d951fa05980d23b4226` / tree `37be0624ee5bd027e5aeeb882e078e82ebb156d8`.
- Accepted design: `f6542c78b0eb8934db0f094388bb0775ffdc5825` / tree `ce4898c8931b20e0c023eac722df3d2b2cb0fb4c`.
- Candidate `829e34f0cc30738939f580e92a31477fbb5b5f20` moved the unchanged Unity-independent `LocalTopologyPath` type into shared Core compilation. Candidate `ac2738177912db40265706d92ca84ce8c01b0479` fixed the CS1026 parenthesis reported by CI.
- Candidate `926fcf183e3c77c40bfaa6f215936e280150f93a` restores the approved opaque topology stamp from the validated pre-copy owner-cut witness, emits the approved four-field site row, requires stamp stability across Days 1–3 and both deterministic runs, and binds rollback to a pending session-exchange token consumed on successful session CAS. Daily-v1 behavior remains unchanged; seven product paths differ from 6a4. Architecture exact-tip static review is **PASS**. Candidate 926 has not been built or tested locally.

## Hosted development feedback

- Earlier workflow run **49307925193** failed its manifest checkout-byte preflight. Workflow correction `7a8856241e515e4e6581f1dea94537406cc6ac54` was independently reviewed.
- Earlier run **49309334768** on source snapshot `d469a7ca7d41ae5911e448bdf9cb6ee7b401de77` passed source binding, SDK 10.0.404 selection, and locked win-x64 restore, then failed Release build with CS1026. Acceptance was skipped. That compiler result does not apply to 926.
- Fresh source snapshot `f617827de172c2fef73058a333b0879fd6a2cc15` / tree `16b7f66039c045fd587470456c9017fd06035bfc` has public main `002a55859544d1e26247c274e6d52590fa671a90` as sole parent and adds only 359 manifest-bound inputs plus the manifest. All are additive; six compiled inputs contain corrected candidate bytes. Core.Tests is outside this closure.
- Workflow tip `136a6a2c6d6590be215715dedab54f582c2c5e43` / tree `31dc64dc26131cc7e54ed5e9940624d309349785` received exact-tip Architecture **PASS**. Its attribute-aware checkout and per-file raw-byte checks were locally verified; all three newly exposed commits use the approved project author and committer identity. Dedicated branch remote head matches 136a6a2.
- Hosted run **49319090756**: source/workflow binding PASS; SDK selection and `dotnet --info` native exits 0; locked win-x64 restore exit 0; Release build exit 0. The in-process acceptance executable exited 1 and reported `CW2_ACCEPTANCE FAIL code=connected-sequence-1-scratch-create`. It did not produce the passing marker or reach genesis/day-boundary checks. The failure maps to `DailyV1PrivateScratchRoot.TryCreateOwned` failing while creating the secured scratch root under its newly created private parent. The acceptance wrapper passes `out _`, and the utility reduces native creation failure to a generic category, so the exact Win32/NT status was not retained. This is a demonstrated scratch-acquisition failure, not a Connected World progression result. No Host or Atlas child process was launched.
- The failed run is preserved. No retry or new workflow run has been started. A diagnostic-only source successor is now available at `477c35134da60d6bedf35170ee6a145375cea8b4` / tree `c230df19a954a222e46afc572f7a1f0a9e4d1de3`, parent 926. It changes only `Tools/Simulation.Lab/DailyV1PrivateScratchRoot.cs` and `Tools/Simulation.Lab.GenesisNet10/ConnectedWorldProfileAcceptance.cs`: the existing helper signature is retained; the acceptance now propagates a fixed failure stage plus numeric Win32 error and NTSTATUS, with fixed operation labels for SDDL conversion versus `NtCreateFile`. Secure creation, ACLs, collision handling, and cleanup semantics are unchanged. `git diff --check` passes. Independent Architecture exact-tip review is pending. No build, test, acceptance, or CI rerun has occurred. Next action is exact-tip review, followed by a fresh source-bound CI snapshot and one authorized Lab iteration if approved.

## Boundaries

- Core.Tests remains deferred because its effective closure and four documentation CSV fixture classifications are unresolved. This Lab job does not replace Core.Tests or CoreValidation.
- No CoreValidation, Host, Atlas, Unity, product application launch, promotion, publication qualification, Phase closure, or V2 implementation occurred. The separate CW-3 population candidate remains preserved and unchanged.
