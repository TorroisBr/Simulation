# Architecture General — current status

**Updated** 2026-12-14

## City Studio 2

**Test-reference correction — static PASS** at `600f87e89d9fe6a1d1d2e25bb09977ee8d785a91`, tree `9bf6970ab3acb56cf9ae710f07eea43dfa8ae8c0`. Both committed seed fixtures match the independent capture byte for byte. Both canonical test digests independently recompute from the fixed payloads. The tamper regression changes the actual digest, and the diff is test-only. Release has the exact source handoff for the existing hosted correction route. No hosted run was performed in this review. [Correction](https://github.com/TorroisBr/Simulation/commit/600f87e89d9fe6a1d1d2e25bb09977ee8d785a91)

**Disk Save design — PASS** at `5ff93e2f36a148750c54da8f078389559614738a`, tree `c5773397e9bef7787e7d4ab43ec230037eeb52ba`. The staged and old-file verification paths now use compatible, distinct share modes and close temporary handles before subsequent mutations. The retained guards, named-file identity verification and recovery semantics are preserved. City and Release can use this reviewed design for the bounded Windows/NTFS persistence handoff when implementation is separately authorized. No implementation or executable validation was performed. [Reviewed successor](https://github.com/TorroisBr/Simulation/commit/5ff93e2f36a148750c54da8f078389559614738a)

## Connected World

**CW-2 r10 hosted Lab acceptance — PASS.** Independently verified run 49438201927 for published workflow `516b83f7d5334c5c617787b8fa9275594ddf78a7`: 359-input source binding, pinned SDK, locked win-x64 restore, Release build and in-process Lab acceptance passed. The accepted marker reports two runs with three boundaries each, one legacy Daily check, zero child processes and zero evidence files. Scratch cleanup passed and the run has no uploaded artifacts. The earlier scratch failure is retained. Core remains noncanonical and unpromoted. [Hosted run](https://github.com/TorroisBr/Simulation/actions/runs/49438201927)

**CW-2 scratch provisioning — technical handoff sent to Core.** Keep the existing helper when an approved executor meets both owner checks. Otherwise create the fresh outer child and both handle-relative inner directories with the effective token user as explicit owner at creation, keeping the protected user-only DACL and existing identity and cleanup checks. Reject collisions or assignment failures within the existing bounded creation rules. Core is to submit the exact source/workflow candidate. Run 49327669702 remains a pre-genesis setup failure. No execution or retry occurred.

**Focused Core.Tests route — BLOCKED.** Independently confirmed the candidate's root SDK pin is 9.0.315, the test target is net8.0, and the full project references the Daily process-host build and four CSV inputs even when test execution is filtered. Core and Release have no qualified execution route for this exact closure. Core can bind the inputs to the candidate and classify the four CSV fixtures before a public CI proposal, or use a separately verified local SDK route. The hosted Lab acceptance is recorded separately above.
