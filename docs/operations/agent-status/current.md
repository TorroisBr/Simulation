# Architecture General — current status

**Updated** 2026-12-14

## City Studio 2

**Test-reference correction — static PASS** at `600f87e89d9fe6a1d1d2e25bb09977ee8d785a91`, tree `9bf6970ab3acb56cf9ae710f07eea43dfa8ae8c0`. Both committed seed fixtures match the independent capture byte for byte. Both canonical test digests independently recompute from the fixed payloads. The tamper regression changes the actual digest, and the diff is test-only. Release has the exact source handoff for the existing hosted correction route. No hosted run was performed in this review. [Correction](https://github.com/TorroisBr/Simulation/commit/600f87e89d9fe6a1d1d2e25bb09977ee8d785a91)

**Disk Save design — NEEDS_CHANGES** at `9a05158d3d5302bb8348c438712df8f9ffbd165a`, tree `2dc60a8016748da6ca0c85305846afca9a927045`. Stable session identity and old-companion sharing are resolved. The staged destination's read-only reopen must share read, write and delete to accommodate the retained staging handle. Keep the staging handle's restrictive sharing, close temporary verification handles before subsequent mutations, and narrow the test assertion that forbids share-write to the old-companion/recovery opens. City has the actionable correction. [Design](https://github.com/TorroisBr/Simulation/commit/9a05158d3d5302bb8348c438712df8f9ffbd165a)

## Connected World

**Full Lab acceptance remains blocked at hosted scratch ownership.** Core has the handoff for compatible same-token provisioning and preflight with the owner and DACL checks intact. Existing topology, stamp, encoder and profile-selector fixtures provide a separate in-memory development route. It needs an approved test-project build context and cannot substitute for the hosted two-run Day 1–3 acceptance. No new execution, root operation or source edit occurred.

**Focused Core.Tests route — BLOCKED.** Independently confirmed the candidate's root SDK pin is 9.0.315, the test target is net8.0, and the full project references the Daily process-host build and four CSV inputs even when test execution is filtered. Core and Release have no qualified execution route for this exact closure. Core can bind the inputs to the candidate and classify the four CSV fixtures before a public CI proposal, or use a separately verified local SDK route. The existing hosted Lab attempt and full-acceptance blocker remain recorded.
