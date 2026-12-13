# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-12  
**Assignment:** Implement the authorized CW-2 shared-Core topology seam from accepted design f6542c78b0eb8934db0f094388bb0775ffdc5825.  
**Status:** First implementation candidate received independent Architecture NEEDS_CHANGES; bounded correction work is active.

## Baseline and design authority

- Frozen noncanonical Core baseline: 6a4ec56d8baeb7b90ae71d951fa05980d23b4226 / tree 37be0624ee5bd027e5aeeb882e078e82ebb156d8.
- Accepted immutable design: f6542c78b0eb8934db0f094388bb0775ffdc5825 / tree ce4898c8931b20e0c023eac722df3d2b2cb0fb4c. Architecture Lab P8-C, Architecture General P10-A/B, and integrated design reviews were previously recorded PASS; no equivalent design review was repeated.

## Implementation candidate

- Candidate: 44a792910576da0a86477603d38d612c699071a1 / tree 5d9c74534711f901f3acbcafd26d55e2169bf718; parent is exact baseline 6a4ec56d8baeb7b90ae71d951fa05980d23b4226.
- The candidate is local-only on an isolated Core branch. It changes 33 source/test paths across shared Core topology, Unity adapters, the Lab/Net10 runtime profile and observation encoder, and focused regressions.
- Implemented scope includes Unity-independent topology values/store and identity integration; exact City and authored Ruin bindings to distinct registered P8 Locations; private-draft composition and rollback; topology sealing and same-cut owner witness; canonical topology stamp; directed Ruin entry-to-interior reachability; a separate opt-in ConnectedWorld-Daily-NoSave-v1 profile and closed atlas.connected-world/v1 geography, cities, and explorable-sites capabilities.
- Daily-v1 remains the default and its P12 exact-zero guards and legacy observation encoder are intended to remain unchanged. CW-3 population remains a separate preserved candidate. Travel, persistence, population integration, speculative networking, and unrelated capabilities are excluded.

## Checks and review

- Independently verified from Git: candidate SHA, tree, parent, clean worktree, and 33-path scope.
- `git diff HEAD^ --check`: PASS.
- Build and tests: NOT_EXECUTED. No Host, Atlas, Unity, or other product process was started; no evidence was produced.
- Architecture General independently reviewed 44a792910576da0a86477603d38d612c699071a1 / tree 5d9c74534711f901f3acbcafd26d55e2169bf718 and returned NEEDS_CHANGES in handoff ARCH-CW2-IMPLEMENTATION-01. Findings cover shared Core/.NET assembly boundaries and invalid site members; real P8 City/Ruin genesis and P10-A semantic ownership; populated admission and same-cut capture; closed observation row shape; and missing production-path Day 1–3/Market regressions.

## Dependencies and next action

- Prepare an additive correction successor on the existing isolated branch, preserving 44a7929. Do not change the accepted design or the independent CW-3 population candidate.
- After source corrections, request a fresh exact-tip Architecture General review. Prepare a focused validation package; actual build/test execution and protected evidence still require the Release route. The current assignment does not authorize SDK/build/test execution or Host/Atlas/Unity launch, protected evidence operations, paired qualification, promotion, or Phase closure.
- The approved acceptance sequence still requires two deterministic fresh Day 1–3 runs, real same-owner Market progression with matching revision/P12 census, and coherent Day 3 capture. Those runtime predicates remain unvalidated here.
