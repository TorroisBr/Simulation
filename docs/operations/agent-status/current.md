# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-13 02:41 UTC  
**Assignment:** Correct the CW-2 shared-Core topology implementation against accepted design `f6542c78b0eb8934db0f094388bb0775ffdc5825`.  
**Status:** Corrected immutable source successor committed; independent Architecture exact-tip review requested. Build/test execution remains **NOT_EXECUTED** pending the Release authorization route.

## Baseline and design authority

- Frozen noncanonical Core baseline: `6a4ec56d8baeb7b90ae71d951fa05980d23b4226` / tree `37be0624ee5bd027e5aeeb882e078e82ebb156d8`.
- Accepted immutable design: `f6542c78b0eb8934db0f094388bb0775ffdc5825` / tree `ce4898c8931b20e0c023eac722df3d2b2cb0fb4c`. Architecture Lab P8-C, Architecture General P10-A/B, and integrated design reviews remain previously recorded PASS; the design was not reopened.
- Original implementation `44a792910576da0a86477603d38d612c699071a1` and first corrected candidate `0093e2f216d54895eb900cc0b9911a6fba577eae` remain preserved with their actual review outcomes.

## Corrected CW-2 implementation candidate

- Candidate: `58ac113c2e61b1a7d35a26cdcb84e0efc7930246` / tree `fde437c8db3c8522b595b6c7a0f4c2c3a9ef843f`, parent `0093e2f216d54895eb900cc0b9911a6fba577eae`. This candidate is local-only on the isolated Core branch; no product source was published.
- The 13-path cumulative successor corrects the reviewed shared Core/.NET boundary, active advance-reservation admission, P10-A definition and semantic graph composition, exact separate City/Ruin P8 owner anchors, whole-draft rollback, and same-cut topology/owner/anchor/census witness around connected snapshot capture. Daily-v1 remains the default and its P12 exact-zero path is unchanged.
- The public `atlas.connected-world/v1` profile is limited to geography/v1, cities/v1, and explorable-sites/v1. Its site capability is exactly scope/coverage/rows and its row is exactly siteInstanceId/definitionId/p8LocationId/topologyStamp; private graph and witness data remain Core-owned.
- Focused regressions cover selected production composition, directed Ruin entry-to-interior reachability, exact/swapped owner-location rejection, rollback, and closed observation row shape. The in-process acceptance entry prepares two fresh Day 1–3 runs, same-owner Market progression, coherent Day 3, and legacy compatibility. These tests have not been executed.
- CW-3 population candidate `e00b7146a2a158a2a55a4a061f73e14181d78755` remains separate and untouched. Travel, persistence, population integration, speculative networking, and unrelated capabilities remain excluded.

## Checks and review

- Verified locally from Git: exact candidate SHA/tree/parent, isolated branch, clean worktree, and cumulative 13-path scope.
- Owner-run source-only checks: `git diff --check` passes; relevant caller signatures and prohibited shared observation-type/site-field references were inspected. No build, unit test, acceptance invocation, Host, Atlas, Unity, or other product process was run; no evidence was produced.
- Architecture General exact-tip implementation review of `58ac113c` is **PENDING**. The prior `0093e2f` NEEDS_CHANGES findings are not treated as resolved until this fresh review returns.

## Dependencies and next action

- Architecture General: complete the fresh exact-tip review and return any remaining implementation findings.
- Release Orchestrator: after review, authorize the precise focused Core/Lab build and process-free test invocation. Actual execution, protected evidence, paired Host/Atlas qualification, promotion, and Phase closure remain separate gates.
- Production Net10 Host response-body conformance and paired Atlas qualification remain unverified. The prepared acceptance entry is in-process and does not establish production Host or Atlas behavior.
- Preserve all existing evidence provenance; do not repeat CoreValidation or unrelated accepted suites.
