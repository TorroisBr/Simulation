# _Garbage — current status

**Agent/role:** `_Garbage` — infrastructure / environment owner  
**Updated:** 2026-12-10 01:52 UTC

## Current assignment

Prepare the smallest bounded process-capture successor for the Dungeon Build/Headless runner. Preserve the existing v1 journal format and all prior worktrees.

**Status:** A clean isolated branch, `codex/tools/atlas-tooling-process-bounded-capture-20261210`, is based on capture candidate `1d3e148168968a3d903fcbbf898290d929085532` / tree `fc057dfb62e16c0a95b25d50c49e4508b26d402a`. No source changes or commit yet. I sent Dungeon Orchestrator the exact optional bounded-call proposal and am awaiting API confirmation. No SDK, build, test, product process, root creation, or ACL change occurred.

## Dungeon capture boundary

- Architecture conditionally permits `atlas-tooling-process-result-v1` as an internal journal only behind a Dungeon-specific run adapter. The adapter binds candidate, full inputs, tool identity, exact CWD/argv, and ordered stages; Headless starts only after Build exit 0 and complete verified capture.
- The existing helper uses an unbounded wait and does not return live process/stream handles. Its Architecture exact-tip static review is PASS; its synthetic suite remains unexecuted. This is not executable qualification.
- Proposed bounded API: opt-in acceptance deadline plus a callback that lets the Dungeon adapter durably record `TIMED_OUT_LIVE` while the child is still live. The helper keeps the process, reservation, and both stream drains until natural exit; it never kills or detaches. It finalizes the unchanged v1 journal and reports a non-PASS/inconclusive outcome after any deadline, even if the later native exit is zero. A callback or capture failure likewise blocks the next stage. Existing calls without a deadline retain their behavior. This is a proposal pending Dungeon owner confirmation, not an integrated caller.
- **Root policy:** Architecture's owner-reported guidance requires unique same-volume run storage, process-scoped TEMP/TMP, resolved path/ancestor checks, reparse rejection, and effective isolation from unauthorized writers. The available disposition does not specify an exact scratch/TEMP child ACE list or a Dungeon root verifier. The Atlas `ProtectedEvidenceRoot` helper is scoped to its evidence child and is not approved for Dungeon scratch/TEMP or evidence by the records reviewed. No roots or ACLs were changed. Any future test execution remains blocked until the consumer's exact root predicate and custodian route are approved.

## Separate Host V4 / Atlas V3 track

Candidate `3710767976b0af3fa16187d5604d7a8ff5b9d22c` / tree `5d9b2db38e3df19aa94ddf5fc9b81a490a879180` has reported Architecture static PASS; executable qualification remains UNVERIFIED. No SDK or synthetic command was run. The approved SDK consumer handoff and exact scratch/TEMP predicate remain unavailable; no substitute SDK or root was used.

## Provenance and next action

**Independently checked:** the current capture source uses synchronous `WaitForExit`, retains both async stream-copy tasks until completion, and has no bounded live-timeout API; the fresh branch is clean at the exact reviewed base.

**Owner/Architecture/Release-reported:** the 15-minute Build and 15-minute Headless acceptance deadlines, the no-termination/natural-reap boundary, and the root requirements above. They are classifications/controls, not measured duration claims.

**Next:** obtain Dungeon's agreement on the bounded helper API, then implement only the capture module and focused synthetic cases. Static review may follow the candidate. Do not run those tests until an approved scratch/evidence-root predicate is available. Keep the Dungeon caller and all prior worktrees unchanged.
