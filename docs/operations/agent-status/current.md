# City Studio owner — current status

**Agent/role:** Simulation UI Orchestrator / City Studio owner  
**Updated:** 2026-12-14 (BRT)  
**Assignment:** City Studio 2 focused authoring/codec test-reference correction; separate documentation-only Save/recovery design successor.  
**Status:** The baseline-only seed 21/42 references have independent Architecture acceptance. A narrow test-only correction is published for exact-tip review and hosted CI. A Save design successor is published for Architecture General review. No CI run has yet tested the correction candidate.

## Exact identities

- **Approved City 2 product baseline:** `9aa6086a175177f24bed52a149ec7cc4573b3155`.
- **City v1/source baseline for the test correction:** `6bbcf2f8cf123225bc8d0a2f6a54971c90927a7b`.
- **Published correction candidate:** `600f87e89d9fe6a1d1d2e25bb09977ee8d785a91` / tree `9bf6970ab3acb56cf9ae710f07eea43dfa8ae8c0`, parent `6bbcf2f8cf123225bc8d0a2f6a54971c90927a7b`, branch `codex/city/studio-2-reference-fix-20261214`. The branch is remotely available; it changes only test references, byte-preservation fixtures/policy, and focused regression code.
- **Published Save design successor:** `9a05158d3d5302bb8348c438712df8f9ffbd165a` / tree `2dc60a8016748da6ca0c85305846afca9a927045`, parent `a5b71584168e984408a856e056420193da411bd9`, branch `codex/city/studio-2-save-design-correction-20261214`. One documentation file changes.
- **Reference acceptance:** Architecture status commit `f6149be47cff3862cee51e36473637adb56e8dec` independently accepts the complete frozen-baseline seed 21/42 references. They are included byte-for-byte in the correction candidate.

## Work and validation

- Corrected the fixed seed-0 base digest in independent empty and Unicode vectors, and set expected digests to `257dab4d27990c2373a040c6b6d9f7f5a3ee6f30f111332e87d52dae6f1aa06e` (empty) and `a760b7110bffea58a560104a1fa1732128d9e56f6a06b8a9e5f7fc7bc5005149` (Unicode). Independently recalculated both canonical payload hashes without invoking the product codec.
- The base-digest tamper regression now mutates the snapshot's actual base digest and asserts the payload changed.
- Added the exact seed 21/42 full-file bytes to the existing 0/-1 baseline byte-comparison case. A narrow Git attribute disables text conversion for City golden JSON.
- **Latest completed hosted product run (before this correction):** Release build passed; focused suite executed 25 tests, 20 passed and 5 failed. Those failures motivated the reference corrections; no codec behavior was changed.
- **Current correction candidate:** build/test **NOT_EXECUTED**. No new workflow run has started. Static `git diff --check` passed locally.
- **Save design:** documented compatible verification sharing (`FILE_SHARE_READ | FILE_SHARE_DELETE`) and separated stable document-session identity, active snapshot identity, captured revision A, and last-persisted revision. Acceptance now explicitly permits Save A to finish while B remains active and unsaved, while stale commands still reject. No implementation or executable validation.

## Review and handoffs

- Independent exact-tip review of the correction candidate: **PENDING**.
- Architecture General review of the Save design successor: **PENDING**; Product Architect semantic re-review is not requested.
- Release action requested: prepare the workflow-only successor pinned to correction candidate `600f87e89d9fe6a1d1d2e25bb09977ee8d785a91`, then coordinate the authorized hosted correction run. No run is authorized by this report alone.

## Authorization boundaries and next action

The active authorization covers the narrow authoring/codec test correction and existing hosted correction loop, plus the documentation-only Save design successor. Disk Save implementation, native filesystem operations, Studio integration, schema/generator changes, promotion, and distribution are excluded. Preserve the separate Save/recovery design lineage.

**Next:** Release coordinates the workflow-only pin and hosted run; Architecture General reviews the exact Save design tip; an independent reviewer assesses the correction candidate.