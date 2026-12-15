# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-15 01:27 UTC  
**Assignment:** Complete the bounded CW-2 hosted scratch-ownership correction and the already authorized in-process Lab acceptance.  
**Status:** The r10 source/workflow candidate has independent Architecture exact-tip **PASS / no findings** and is published on the dedicated `codex/ci/*` branch. GitHub confirms the branch head is `516b83f7d5334c5c617787b8fa9275594ddf78a7`. Its single push-triggered run is `49438201927`; exact source/workflow binding and pinned SDK install/selection passed, and locked win-x64 restore is in progress. No acceptance process has started.

## Candidate identities

- Frozen noncanonical Core baseline: `6a4ec56d8baeb7b90ae71d951fa05980d23b4226` / tree `37be0624ee5bd027e5aeeb882e078e82ebb156d8`.
- Accepted CW-2 design: `f6542c78b0eb8934db0f094388bb0775ffdc5825` / tree `ce4898c8931b20e0c023eac722df3d2b2cb0fb4c`.
- Corrected source successor: `5c532932ceaff59388b6c60ebba83ca5b2fe8f09` / tree `a124de229485b5979c375433d66fb0b7d622114b`, parent `e9fe3c91c3ea42b6f9edf70d7b074e2c77b9af2d`. One-file helper correction; local-only.
- Fresh public-main-based source snapshot: `098b07b05b25dee8c82ca23fb7443f0d3c2177e2` / tree `d9de85f395dec33d6e65090a431aa12651f95661`, sole parent `002a55859544d1e26247c274e6d52590fa671a90`. It binds 359 source inputs by exact paths, Git blobs, lengths and raw bytes.
- Workflow successor: `516b83f7d5334c5c617787b8fa9275594ddf78a7` / tree `9cb7bbf2916d4761dc951840550458d073044f86`, parent the snapshot. It adds only the workflow and line-ending policy files. Newly exposed history contains only the public base and these two CI commits; both use the approved project identity, with no local-only source ancestry exposed.

## Review correction and checks

Architecture’s r9 review confirmed source/path/manifest binding and the pre-Genesis volume/file identity check, but found that the helper widened delete sharing for the legacy Daily chain. The r10 source restores legacy read/write sharing and allows delete sharing only on the last component of the verified hosted scratch-parent chain. Effective-user ownership at creation, protected user-only DACLs, exclusive creation/collision checks, non-reparse and identity checks, handle-bound cleanup, and pre-Genesis wrong-volume/wrong-file-index rejection remain.

**Static preparation checks:** 359 exact source inputs and 360 additive snapshot paths pass; the case-sensitive Git tree spelling is preserved for the three lowercase paths; manifest blob/hash and workflow constants match r10; all five embedded PowerShell blocks parse with zero errors; workflow differs from the r9 template only by the eight exact r10 binding substitutions; snapshot/workflow diff checks pass.

**Independent review:** Architecture exact-tip review of the r10 source/workflow pair is **PASS / no findings**. The reviewer confirmed the legacy sharing behavior, final-component-only delete sharing, retained security and cleanup checks, exact snapshot blobs, manifest digest, workflow bindings and public ancestry. No build/test or product launch occurred during review.

The existing r10 linked checkout showed 381 unstaged worktree differences, all ignored by an end-of-line-only diff comparison; the staged tree was empty. This follows the repository’s `core.autocrlf=true` combined with the candidate’s new `* -text` rule and reflects old checkout materialization, not candidate content. No worktree changes were staged or included in the push.

## Preserved results and boundaries

- Hosted run **49327669702** remains preserved: source binding, SDK selection, locked restore and Release build passed; Lab acceptance failed before Genesis at `connected-sequence-1-temp-parent-owner`. It produced no Connected World boundary result.
- Current authorized r10 attempt: one hosted CI run, `49438201927`; source binding and SDK checks passed; locked win-x64 restore is in progress. The Lab acceptance mode is in-process and declares `childProcesses=0`.
- Core.Tests focused fixtures remain **NOT_RUN**; the full project input closure and SDK 9.0.315 route remain unresolved and are not included in this Lab snapshot.
- CW-3 population work remains separate. No CoreValidation, Host app, Atlas app, Unity, canonical promotion, Phase closure, or V2 expansion occurred.

## Next action

Capture the result of run `49438201927`, classify the native workflow stage accurately, and publish a sanitized status update. No automatic retry.
