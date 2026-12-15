# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-15 01:00 UTC  
**Assignment:** Correct the CW-2 scratch ownership boundary and complete the next eligible hosted Lab acceptance after review.  
**Status:** The exact r9 source/workflow pair received independent Architecture **NEEDS_CHANGES**. No build, test, push, CI retry, or product process was run on r9. The one bounded correction is clear and remains local.

## Candidate identities and review

- Frozen noncanonical Core baseline: `6a4ec56d8baeb7b90ae71d951fa05980d23b4226` / tree `37be0624ee5bd027e5aeeb882e078e82ebb156d8`.
- Accepted CW-2 design: `f6542c78b0eb8934db0f094388bb0775ffdc5825` / tree `ce4898c8931b20e0c023eac722df3d2b2cb0fb4c`.
- Source candidate reviewed: `e9fe3c91c3ea42b6f9edf70d7b074e2c77b9af2d` / tree `4c38a8a393add55c004787a3fb5f7298b19d6f94`, parent `8eca211020fab751aed40d256e2c0c1b759121a8`.
- Public-main-based source snapshot: `330d658ef3cd6f055b6aff8fd9143800b5b28b1d` / tree `06b76d754526a4d2398de45f589bb4851d7b8a70`, sole parent `002a55859544d1e26247c274e6d52590fa671a90`; 359 candidate source inputs are manifest-bound.
- Workflow successor: `fbdc0cce031d2189de74bf7e5f1450943f9fabc2` / tree `6613f36603e4b9be705337070bab02d67ecae067`, parent the snapshot. Exact additions are the workflow and line-ending policy files. Both newly exposed commits use the approved non-personal project identity; local source ancestry is not exposed.
- Architecture verified exact manifested paths/blobs, workflow YAML, Lab pre-Genesis volume/file identity comparison, and the two negative identity cases. Review found one compatibility defect: the helper's legacy mode now allows delete sharing on every directory-chain component, while frozen 6a4 and the accepted diagnostic candidate used only read/write sharing. Restore the legacy behavior and retain delete sharing only on the verified hosted scratch-parent leaf. No broader security predicate change is requested.

## Correction and checks

The r9 correction explicitly uses the effective token user as owner at creation for the workflow scratch child and nested scratch directories, retains protected user-only DACL/identity/non-reparse/collision/cleanup guards, and passes creation-bound parent volume/file identity to the Lab for verification before Genesis. The wrong-volume and wrong-file-index rejection cases are wired before Genesis, but have not been executed.

Static checks on r9 passed: exact snapshot/manifest/source bindings; all 359 input blob, path, length, and raw-byte checks; five embedded PowerShell blocks parsed with zero errors; staged diff-check; workflow differs from the prior template only in eight exact r9 bindings. These checks do not override Architecture's NEEDS_CHANGES.

## Preserved execution history and dependencies

- Hosted run **49327669702** remains preserved. Source binding, SDK selection, locked restore, and Release build passed; in-process Lab acceptance failed before Genesis at `connected-sequence-1-temp-parent-owner`. No Connected World day boundary ran. This is a scratch setup failure, not topology/genesis evidence.
- The resumed assignment authorizes the next hosted Lab acceptance after the reviewed compatibility correction and exact binding checks. The r9 candidate was not published or dispatched; no CI retry has occurred.
- Core.Tests focused fixtures remain **NOT_RUN**. Their complete build-input closure and SDK 9.0.315 route remain unresolved and are outside the Lab snapshot. This acceptance does not replace Core.Tests.
- CW-3 population work remains separately preserved. No CoreValidation, Host app, Atlas app, Unity, promotion, Phase closure, or V2 expansion occurred.

## Next action

Restore legacy share behavior and restrict delete sharing to the verified hosted leaf, commit the smallest source successor, prepare a new public-base snapshot/workflow binding, and request fresh Architecture exact-tip review. If review passes, use the already authorized hosted Lab acceptance route once. Stop on any source-binding, ownership, identity, or cleanup failure; do not retry automatically.