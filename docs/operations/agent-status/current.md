# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-13 02:44 UTC  
**Assignment:** Correct the CW-2 shared-Core topology implementation against accepted design `f6542c78b0eb8934db0f094388bb0775ffdc5825`.  
**Status:** Candidate `58ac113c` received independent Architecture General **NEEDS_CHANGES**. A bounded source successor is in progress. Build/test execution remains **NOT_EXECUTED** pending the Release authorization route.

## Baseline and design authority

- Frozen noncanonical Core baseline: `6a4ec56d8baeb7b90ae71d951fa05980d23b4226` / tree `37be0624ee5bd027e5aeeb882e078e82ebb156d8`.
- Accepted immutable design: `f6542c78b0eb8934db0f094388bb0775ffdc5825` / tree `ce4898c8931b20e0c023eac722df3d2b2cb0fb4c`. Architecture Lab P8-C, Architecture General P10-A/B, and integrated design reviews remain previously recorded PASS; the design was not reopened.
- Original implementation `44a792910576da0a86477603d38d612c699071a1` and first corrected candidate `0093e2f216d54895eb900cc0b9911a6fba577eae` remain preserved with their actual review outcomes.

## Current candidate and review

- Candidate: `58ac113c2e61b1a7d35a26cdcb84e0efc7930246` / tree `fde437c8db3c8522b595b6c7a0f4c2c3a9ef843f`, parent `0093e2f216d54895eb900cc0b9911a6fba577eae`. It remains immutable and local-only.
- Architecture General independently verified its exact identity and returned **NEEDS_CHANGES**. Findings:
  1. The shared package still references Unity-only `ExplorableSiteKind`; use a Core-owned representation.
  2. The frozen NoSave Daily definition set is exact-empty, so the authored P10-A Ruin definition must be supplied through the Connected World profile input without altering the legacy definition set.
  3. Advance admission must validate under the actual idle application reservation before the Daily operation scope is acquired; the current count==1 predicate rejects the valid call.
  4. Seal Connected World spatial Location registration and typed anchor writes after genesis; add regressions for post-publication extra-Location and second-City binding attempts.
- Earlier findings corrected in `58ac113c` include shared stable-key use, the P10-A graph path, exact four-field site row and capability, and anchor/census witness changes. The candidate’s remaining findings are not waived.
- The successor delta is 13 paths against its immediate parent; the cumulative source/test diff from frozen 6a4 is 36 paths. The prepared focused Core/Lab tests and in-process acceptance entry remain **NOT_EXECUTED**.
- CW-3 population candidate `e00b7146a2a158a2a55a4a061f73e14181d78755` remains separate and untouched. Travel, persistence, population integration, speculative networking, and unrelated capabilities remain excluded.

## Checks and validation

- Verified locally from Git: candidate SHA/tree/parent, isolated branch, clean status at commit, and the two diff scopes above.
- Owner-run source-only `git diff --check` and targeted call-site/reference scans passed for `58ac113c`. No build, unit test, acceptance invocation, Host, Atlas, Unity, or other product process was run; no evidence was produced.
- No review or validation result for the forthcoming successor is claimed.

## Dependencies and next action

- Core: implement only the four Architecture findings above in one additive successor and request a fresh exact-tip review.
- Release Orchestrator: after review, authorize the precise focused Core/Lab build and process-free test invocation. Actual execution, protected evidence, paired Host/Atlas qualification, promotion, and Phase closure remain separate gates.
- Production Net10 Host response-body conformance and paired Atlas qualification remain unverified. The in-process acceptance entry does not establish production Host or Atlas behavior.
- Preserve all existing evidence provenance; do not repeat CoreValidation or unrelated accepted suites.
