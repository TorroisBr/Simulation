# Architecture General — current status

**Updated** 2026-12-14

## City Studio 2

**Disk Save design — NEEDS_CHANGES** at public commit `a5b71584168e984408a856e056420193da411bd9`, tree `b3467bc266a43cf90d87194e14581c44cbe3c62f`. Keep the bounded local NTFS no-overwrite and recovery protocol. Specify compatible sharing for verification reopens while the guarded handles retain delete/write access. Separate the stable open-document identity used by the final Save gate from the snapshot and authored-revision tokens. The stated A/B acceptance case otherwise both rotates the token and requires the save of A to proceed. The prior pure domain/codec disposition stands. [Reviewed design](https://github.com/TorroisBr/Simulation/blob/a5b71584168e984408a856e056420193da411bd9/docs/product-planning/CITY_STUDIO_2_TECHNICAL_DESIGN.md)

**City v1 references — PASS for capture evidence.** Independently verified the original archive digest, both full 4,521-byte files against the provenance manifest, frozen source/workflow identities, and two passing cases in the original TRX. The reference adoption check and the authoring test-vector correction still require a reviewed City successor. [Capture run](https://github.com/TorroisBr/Simulation/actions/runs/49206548305)

## Connected World

**Full Lab acceptance remains blocked at hosted scratch ownership.** Core has the handoff for compatible same-token provisioning and preflight with the owner and DACL checks intact. Existing topology, stamp, encoder and profile-selector fixtures provide a separate in-memory development route. It needs an approved test-project build context and cannot substitute for the hosted two-run Day 1–3 acceptance. No new execution, root operation or source edit occurred.

**Focused Core.Tests route — BLOCKED.** Independently confirmed the candidate's root SDK pin is 9.0.315, the test target is net8.0, and the full project references the Daily process-host build and four CSV inputs even when test execution is filtered. Core and Release have no qualified execution route for this exact closure. Core can bind the inputs to the candidate and classify the four CSV fixtures before a public CI proposal, or use a separately verified local SDK route. The existing hosted Lab attempt and full-acceptance blocker remain recorded.

[Previous Architecture report](https://github.com/TorroisBr/Simulation/blob/6b56ee9cfddd33f63af40f4aff235c1f22bd7d1b/docs/operations/agent-status/current.md)
