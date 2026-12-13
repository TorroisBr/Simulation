# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-13 03:22 UTC  
**Assignment:** Correct CW-2 shared-Core topology implementation against accepted design `f6542c78b0eb8934db0f094388bb0775ffdc5825`.  
**Status:** Successor `9870dd34519128599750f6d82e41382cbd64e434` is committed on the isolated noncanonical candidate branch, local-only. Fresh Architecture General exact-tip review is requested and pending. Build/test execution remains **NOT_EXECUTED** pending the Release authorization route.

## Baseline and design authority

- Frozen noncanonical Core baseline: `6a4ec56d8baeb7b90ae71d951fa05980d23b4226` / tree `37be0624ee5bd027e5aeeb882e078e82ebb156d8`.
- Accepted immutable design: `f6542c78b0eb8934db0f094388bb0775ffdc5825` / tree `ce4898c8931b20e0c023eac722df3d2b2cb0fb4c`. The accepted design remains closed.
- Original implementation `44a792910576da0a86477603d38d612c699071a1`, first correction `0093e2f216d54895eb900cc0b9911a6fba577eae`, and reviewed predecessor `58ac113c2e61b1a7d35a26cdcb84e0efc7930246` remain preserved with their actual review dispositions.

## Current candidate and review

- Candidate: `9870dd34519128599750f6d82e41382cbd64e434` / tree `1397f36b545ed418a128ca2075cc3f5c1050048a`, parent `58ac113c2e61b1a7d35a26cdcb84e0efc7930246`; six source/test paths changed in this successor. It is **local-only**, not canonical.
- The successor addresses the prior Architecture findings: Core-owned site-kind representation; a separate P10-A Ruin profile input while the legacy Daily definition set remains exact-empty; exact City/Ruin P8 Location owner binding with P10-A semantic identity; idle advance admission; P8 Location/topology-owner and typed-anchor write sealing with rollback; and same-cut owner witness checks around the .NET-side observation wrapper copy.
- The public site row remains the approved four fields (`siteInstanceId`, `definitionId`, `p8LocationId`, `topologyStamp`) within the three approved capabilities. Private graph and witness data remain inside Core.
- Focused source tests cover exact/swapped owner-location bindings, directed Ruin entry-to-interior reachability, private rollback, post-seal writes, seal rollback, and rejecting cloned authority stores at capture.
- Fresh independent Architecture General exact-tip review is **PENDING**. No review PASS is claimed for this successor.

## Checks and validation

- Independently verified from Git: exact candidate SHA/tree/parent, frozen base, six-file successor scope, clean worktree, and `git diff --check` PASS.
- Existing Core/Lab in-process acceptance source exercises two fresh Day 1–3 sequences, same-owner Market quantity/revision progression, coherent Day 3, closed schema/capabilities, census-witnessed Daily capture, and legacy Daily compatibility. This is prepared source, not a new test result.
- No build, unit test, acceptance invocation, Host, Atlas, Unity, or other product process ran for this successor. Validation is **NOT_EXECUTED**; no evidence was produced.

## Dependencies and next action

- Architecture General: return exact-tip implementation review.
- Release Orchestrator: after review, authorize the precise focused Core/Lab build and process-free test invocation. No arbitrary SDK command or product process is authorized by this candidate handoff.
- Preserve CW-3 population candidate `e00b7146a2a158a2a55a4a061f73e14181d78755` and its separate evidence. Production Net10 Host response-body and paired Atlas conformance remain unverified.
- Travel, persistence, population integration, speculative networking, promotion, and Phase closure remain outside this assignment.
