# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-15 01:32 UTC  
**Assignment:** Complete the bounded CW-2 hosted scratch-ownership correction and the already authorized in-process Lab acceptance.  
**Status:** The r10 source/workflow candidate has independent Architecture exact-tip **PASS / no findings**. The single authorized hosted run `49438201927` completed successfully on workflow tip `516b83f7d5334c5c617787b8fa9275594ddf78a7`. Source binding, pinned SDK selection, locked restore, Release build, and in-process Lab acceptance passed. No Host/Atlas/Unity app process was launched.

## Candidate identities

- Frozen noncanonical Core baseline: `6a4ec56d8baeb7b90ae71d951fa05980d23b4226` / tree `37be0624ee5bd027e5aeeb882e078e82ebb156d8`.
- Accepted CW-2 design: `f6542c78b0eb8934db0f094388bb0775ffdc5825` / tree `ce4898c8931b20e0c023eac722df3d2b2cb0fb4c`.
- Corrected source successor: `5c532932ceaff59388b6c60ebba83ca5b2fe8f09` / tree `a124de229485b5979c375433d66fb0b7d622114b`, parent `e9fe3c91c3ea42b6f9edf70d7b074e2c77b9af2d`. One-file helper correction; local-only.
- Fresh public-main-based source snapshot: `098b07b05b25dee8c82ca23fb7443f0d3c2177e2` / tree `d9de85f395dec33d6e65090a431aa12651f95661`, sole parent `002a55859544d1e26247c274e6d52590fa671a90`. It binds 359 source inputs by exact paths, Git blobs, lengths and raw bytes.
- Workflow successor: `516b83f7d5334c5c617787b8fa9275594ddf78a7` / tree `9cb7bbf2916d4761dc951840550458d073044f86`, parent the snapshot. It adds only the workflow and line-ending policy files. Newly exposed history contains only the public base and these two CI commits; both use the approved project identity, with no local-only source ancestry exposed.

## Review correction and checks

Architecture’s r9 review confirmed source/path/manifest binding and the pre-Genesis volume/file identity check, but found that the helper widened delete sharing for the legacy Daily chain. The r10 source restores legacy read/write sharing and allows delete sharing only on the last component of the verified hosted scratch-parent chain. Effective-user ownership at creation, protected user-only DACLs, exclusive creation/collision checks, non-reparse and identity checks, handle-bound cleanup, and pre-Genesis wrong-volume/wrong-file-index rejection remain.

**Static preparation checks:** 359 exact source inputs and 360 additive snapshot paths pass; the case-sensitive Git tree spelling is preserved for the three lowercase paths; manifest blob/hash and workflow constants match r10; all five embedded PowerShell blocks parse with zero errors; workflow differs from the r9 template only by the eight exact r10 binding substitutions; snapshot/workflow diff checks pass.

**Independent review:** Architecture exact-tip review of the r10 source/workflow pair is **PASS / no findings**. The reviewer confirmed the legacy sharing behavior, final-component-only delete sharing, retained security and cleanup checks, exact snapshot blobs, manifest digest, workflow bindings and public ancestry.

The existing r10 linked checkout showed 381 unstaged worktree differences, all ignored by an end-of-line-only diff comparison; the staged tree was empty. This follows the repository’s `core.autocrlf=true` combined with the candidate’s new `* -text` rule and reflects old checkout materialization, not candidate content. No worktree changes were staged or included in the push.

## Validation and preserved results

- **Hosted run 49438201927:** completed successfully; workflow run number 7, push event, head `516b83f7d5334c5c617787b8fa9275594ddf78a7`. Source/workflow binding passed; SDK probe and SDK info native exits were 0; locked win-x64 restore native exit 0; Release build native exit 0; in-process Connected World acceptance native exit 0.
- Acceptance output: `CW2_ACCEPTANCE PASS connectedRuns=2 boundariesPerRun=3 legacyDaily=1 childProcesses=0 evidenceFiles=0`. The two-sequence development acceptance passed its declared production-path contract with no child process and no evidence package.
- Hosted run **49327669702** remains preserved as a separate failure: source binding, SDK selection, locked restore and Release build passed; acceptance stopped before Genesis at `connected-sequence-1-temp-parent-owner`, producing no Connected World boundary result. The later reviewed correction and r10 success do not rewrite that historical result.
- Core.Tests focused fixtures remain **NOT_RUN**. Read-only inspection of exact 6a4 Git objects confirms root `global.json` pins SDK 9.0.315; the repository also has a nested 10.0.404 pin for the separate GenesisNet10 project, which is not in the Core.Tests reference graph. Core.Tests targets net8.0 plus Core netstandard2.1, so the SDK route is to invoke the official evaluator/test runner from repository root with the exact 9.0.315 pin. The exact evaluated input closure and runtime availability were not established: the accessible inspection checkout is a different later tree, and no MSBuild evaluation/build/test was run. Four CSV fixtures are included as copied test data and still require Release’s disclosure classification before a public Core.Tests job.
- CW-3 population work remains separate. This is not a Core promotion, Phase closure, paired Atlas qualification, or product release. No CoreValidation, Host app, Atlas app, Unity, or V2 expansion occurred.

## Next action

Retain the successful hosted acceptance record and send it to Release and Architecture. Core.Tests remains a separate optional development job: Release must resolve the four fixture classifications and provide an exact-6a input-closure route before that job runs. No accepted gate is repeated and Core is not promoted.
