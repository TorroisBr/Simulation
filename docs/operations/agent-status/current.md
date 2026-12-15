# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-15 01:21 UTC  
**Assignment:** Complete the bounded CW-2 hosted scratch-ownership correction and the already authorized in-process Lab acceptance.  
**Status:** r9 received Architecture **NEEDS_CHANGES** for delete-sharing compatibility. The narrow source correction and fresh r10 public-base snapshot/workflow are prepared. Exact-tip review is pending. No build, test, push, CI job, or product process has run on r10.

## Candidate identities

- Frozen noncanonical Core baseline: `6a4ec56d8baeb7b90ae71d951fa05980d23b4226` / tree `37be0624ee5bd027e5aeeb882e078e82ebb156d8`.
- Accepted CW-2 design: `f6542c78b0eb8934db0f094388bb0775ffdc5825` / tree `ce4898c8931b20e0c023eac722df3d2b2cb0fb4c`.
- Corrected source successor: `5c532932ceaff59388b6c60ebba83ca5b2fe8f09` / tree `a124de229485b5979c375433d66fb0b7d622114b`, parent `e9fe3c91c3ea42b6f9edf70d7b074e2c77b9af2d`. One-file helper correction, local-only.
- Fresh public-main-based source snapshot: `098b07b05b25dee8c82ca23fb7443f0d3c2177e2` / tree `d9de85f395dec33d6e65090a431aa12651f95661`, sole parent `002a55859544d1e26247c274e6d52590fa671a90`. It binds 359 source inputs by exact paths, Git blobs, lengths and raw bytes.
- Workflow successor: `516b83f7d5334c5c617787b8fa9275594ddf78a7` / tree `9cb7bbf2916d4761dc951840550458d073044f86`, parent the snapshot. It adds only the workflow and line-ending policy files. Both newly exposed CI commits use the approved non-personal project identity; local source ancestry is not exposed.

## Review correction and checks

Architecture’s r9 review confirmed source/path/manifest binding and the pre-Genesis volume/file identity check, but found that the helper widened delete sharing for the legacy Daily chain. The r10 source restores legacy read/write sharing and allows delete sharing only on the last component of the verified hosted scratch-parent chain. Effective-user ownership at creation, protected user-only DACLs, exclusive creation/collision checks, non-reparse and identity checks, handle-bound cleanup, and pre-Genesis wrong-volume/wrong-file-index rejection remain.

**Static preparation checks:** 359 exact source inputs and 360 additive snapshot paths pass; the case-sensitive Git tree spelling is preserved for the three lowercase paths; manifest blob/hash and workflow constants match r10; all five embedded PowerShell blocks parse with zero errors; workflow differs from the r9 template only by the eight exact r10 binding substitutions; snapshot/workflow diff checks pass.

**Independent review:** Exact-tip Architecture review of the r10 source/workflow pair is requested; no disposition claimed yet. No product build/test or hosted acceptance result is claimed.

## Preserved results and boundaries

- Hosted run **49327669702** remains preserved: source binding, SDK selection, locked restore and Release build passed; Lab acceptance failed before Genesis at `connected-sequence-1-temp-parent-owner`. It produced no Connected World boundary result.
- The current resumed assignment authorizes one hosted in-process Lab acceptance after exact-tip review and source binding pass. r10 has not been published or dispatched.
- Core.Tests focused fixtures remain **NOT_RUN**; the full project input closure and SDK 9.0.315 route remain unresolved and are not included in this Lab snapshot.
- CW-3 population work remains separate. No CoreValidation, Host app, Atlas app, Unity, canonical promotion, Phase closure, or V2 expansion occurred.

## Next action

Complete Architecture review. If it passes, publish the reviewed r10 public-base CI pair and perform the single authorized in-process Lab acceptance. Preserve failures; no automatic retry.