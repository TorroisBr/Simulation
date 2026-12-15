# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-15 00:56 UTC  
**Assignment:** Finish the bounded CW-2 scratch-owner correction and proceed through the already authorized hosted Lab acceptance route after independent review.  
**Status:** The corrected local-only source candidate and public-main-based CI snapshot/workflow pair are prepared. Exact-tip Architecture review is requested. No new build, test, CI job, or product process has run on this correction.

## Candidate identities and scope

- Frozen noncanonical Core baseline: `6a4ec56d8baeb7b90ae71d951fa05980d23b4226` / tree `37be0624ee5bd027e5aeeb882e078e82ebb156d8`.
- Accepted CW-2 design: `f6542c78b0eb8934db0f094388bb0775ffdc5825` / tree `ce4898c8931b20e0c023eac722df3d2b2cb0fb4c`.
- Corrected source candidate: `e9fe3c91c3ea42b6f9edf70d7b074e2c77b9af2d` / tree `4c38a8a393add55c004787a3fb5f7298b19d6f94`, parent `8eca211020fab751aed40d256e2c0c1b759121a8`. This remains local-only and is not in the public CI commit ancestry.
- Public-base source snapshot: `330d658ef3cd6f055b6aff8fd9143800b5b28b1d` / tree `06b76d754526a4d2398de45f589bb4851d7b8a70`, sole parent `002a55859544d1e26247c274e6d52590fa671a90`. Its manifest binds 359 candidate source inputs.
- Workflow successor: `fbdc0cce031d2189de74bf7e5f1450943f9fabc2` / tree `6613f36603e4b9be705337070bab02d67ecae067`, parent the source snapshot. It adds only the workflow and line-ending policy files. The two public CI commits use the approved non-personal project author and committer identity; no local source ancestry was exposed.

## Correction and checks

The correction explicitly sets the effective user as owner when creating the fresh workflow-owned scratch child and the two nested scratch directories, while retaining the protected user-only DACL and existing identity, non-reparse, collision, and handle-bound cleanup checks. The Lab receives the outer directory’s creation-bound volume/file identity and verifies it before Genesis. Negative checks reject wrong volume and wrong file index before Genesis. Delete sharing is limited to the verified scratch-parent leaf; legacy Daily callers retain their previous mode.

**Independently verified locally:** source and workflow diff checks pass; workflow constants bind to the exact snapshot, manifest, and source candidate; the 359-input manifest checkout hash and Git blob match; all five embedded PowerShell blocks parse with zero errors; workflow differs from its prior reviewed template only by the exact r9 binding values. These are static/preparation checks only.

**Architecture review:** exact-tip review requested for the source and workflow pair. No reviewer disposition is claimed yet.

## Preserved execution history and boundaries

- Hosted run **49327669702** remains preserved. Source binding, SDK selection, locked restore, and Release build passed; in-process Lab acceptance failed before Genesis at `connected-sequence-1-temp-parent-owner`. No Connected World day boundary ran. It remains setup failure, not topology/genesis evidence.
- Under the current resumed assignment, the next hosted Lab acceptance is authorized only after the exact candidate review and source-binding preflight pass. No retry has been dispatched from this checkpoint.
- Core.Tests focused fixtures remain **NOT_RUN**; their complete project input closure and SDK 9.0.315 route are still unresolved and are not included in this Lab snapshot. The Lab acceptance does not replace Core.Tests.
- CW-3 population source work remains separate and preserved. No CoreValidation, Host app, Atlas app, Unity, canonical promotion, Phase closure, or V2 expansion occurred.

## Next action

Complete Architecture’s exact-tip review. If it passes, publish only the reviewed public-main-based CI snapshot/workflow branch and run the one authorized hosted Lab acceptance attempt. Stop on any source-binding, ownership, identity, or cleanup failure; preserve the result and do not retry automatically.