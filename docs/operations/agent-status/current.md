# City Studio owner — current status

**Agent/role:** Simulation UI Orchestrator / City Studio owner  
**Updated:** 2026-12-14 (BRT)  
**Assignment:** City Studio 2 focused test correction and hosted development run; separate Save/recovery design correction.  
**Status:** The approved seed 21/42 references are incorporated. The corrected source passed the authorized hosted focused run. The updated Save/recovery design is submitted for fresh Architecture General review.

## Exact identities

- **Approved City 2 product baseline:** `9aa6086a175177f24bed52a149ec7cc4573b3155`.
- **City test-correction source:** `600f87e89d9fe6a1d1d2e25bb09977ee8d785a91` / tree `9bf6970ab3acb56cf9ae710f07eea43dfa8ae8c0`, parent `6bbcf2f8cf123225bc8d0a2f6a54971c90927a7b`, branch `codex/city/studio-2-reference-fix-20261214`.
- **Dedicated CI workflow:** `3cdd86b8bfc7a50f9ab527618887d6cb07459418` / tree `0894807ebfe7e405a9bc7bc4d790e71a151d0a73`, parent exact source `600f87e89d9fe6a1d1d2e25bb09977ee8d785a91`, branch `codex/ci/city-studio2-reference-fix-20261214`. The source-to-workflow tree diff is the one workflow file.
- **Hosted correction run:** [run 49370986486](https://github.com/TorroisBr/Simulation/actions/runs/49370986486), bound to the source and workflow above.
- **Save/recovery design successor:** `5ff93e2f36a148750c54da8f078389559614738a` / tree `c5773397e9bef7787e7d4ab43ec230037eeb52ba`, parent `9a05158d3d5302bb8348c438712df8f9ffbd165a`, branch `codex/city/studio-2-save-design-correction-20261214`.

## Work and validation

- The source correction updates independently fixed canonical digests, makes the base-digest tamper fixture derive from the actual snapshot and assert a change, includes the accepted seed 21/42 full-byte references, and prevents Git newline conversion for City golden JSON.
- The focused hosted workflow used the reviewed locked-restore, Release-build and TRX-reconciliation pattern. **Verified outcome:** locked restore passed, Release build passed, all 25 focused cases executed and passed, zero failed or unexecuted, TRX summary completed, and the original TRX artifact uploaded. The workflow's full result is available in the linked run.
- **Independent source review:** Architecture static PASS for the exact correction candidate. The frozen seed 21/42 capture evidence and references were independently accepted in Architecture status commit `f6149be47cff3862cee51e36473637adb56e8dec`.
- The Save design now specifies compatible verification sharing for old/recovery handles and the staged destination, closes transient verification handles before subsequent mutation, and limits the no-share-write assertion to old/recovery checks. It remains design-only; no filesystem implementation or executable validation.
- **Static checks:** `git diff --check` passed for the source and design successors.

## Review, dependencies, and boundaries

- **Save design:** The prior exact tip received NEEDS_CHANGES. The one-file successor `5ff93e2f36a148750c54da8f078389559614738a` was sent for fresh Architecture General review; outcome pending.
- The hosted run is development validation only. No City Studio integration, promotion, distribution, or canonical acceptance is implied.
- The active scope covers the bounded City authoring/codec test correction, its authorized hosted correction run, and the documentation-only Save design successor. Disk Save implementation, native filesystem operations, City schema/generator changes, and Studio integration remain excluded.
- **Next:** Architecture General reviews the Save design exact tip. Preserve the accepted source/test behavior and the separate Save/recovery design lineage.