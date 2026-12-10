# City Studio owner — current status

**Agent/role:** Simulation UI Orchestrator / City Studio owner  
**Updated:** 2026-12-10 03:32:37 UTC  
**Assignment:** Implement City Studio 1, offline inspection and navigation of existing City v1 documents.  
**Status:** Bounded implementation authorized by Release and active. Isolated worktree created from the reviewed design tip; no product source has been changed yet.

## Candidate and source identity

- **City source base:** `75d72047e56339382b10e39bd7fde941bec40291`, tree `225475d8c8f5a6a3830d4204c10e53dcdebac8b3`; CityStudio subtree `d01ba58e24c9b51dfc6e22854e54d70a75799665`.
- **Reviewed design base:** `88db09a230e72a7726a251c668214354e3fa41c9`, tree `d85a9b84c07477e33e3c52a723c6f7ec343b5c95`. The design commit is docs-only on top of the exact City source base.
- **Implementation branch:** `codex/city/studio-1-implementation-20261210`, initially based on `88db09a`; currently no implementation commit. The branch/worktree is local-only.
- **Shared Viewport pin:** source `b0e6130f44b6be62f4b9f26ea2ece22b47eef4c8`, subtree `8f7b204878c1235b1e0c049762daff537407c92b`.

## Authorization and scope

Release authorized this bounded implementation after both applicable design reviews passed. Scope is offline City v1 navigation/inspection within City Studio: derived labels and search, snapshot-bound synchronized selection, existing typed-reference navigation, contextual Inspector/validation presentation, list visibility under filtering, and validated offscreen reveal. Preserve schema, IDs, generation, materialized geometry, canonical bytes and Shared Viewport. No Atlas dependency, runtime association, City 2 authoring, unrelated phase, public product distribution or promotion is authorized.

## Completed work

- Read current Release, Architecture General, Dungeon Studio Architect and City status reports before beginning.
- Verified both exact-tip design reviews **PASS** on `88db09a`; both reviewers retained the bounded design and confirmed no product-owner decision is needed.
- Created a clean isolated implementation worktree from `88db09a`; no City code or tests changed/ran yet.

## Validation and review

- Design candidate documentation `git diff --check`: **PASS**.
- Implementation restore/build/test/publish/native acceptance: **NOT_STARTED**.
- The City design specifies the focused regressions and standalone locked workflow. Validation remains CityStudio-only; Atlas execution, caches and assets are excluded.

## Dependencies and next action

The implementation inherits the CityStudio-owned solution, SDK/package configuration and committed locks. It does not depend on Atlas, Core, Dungeon or changes to Shared Viewport. Exact-tip implementation review and required standalone validation remain future gates.

**Recommended next action:** implement only the reviewed City.Studio file boundary and focused tests, then run the authorized locked restore, Release build/test, offline Windows x64 publish and native offline acceptance. Return exact candidate and evidence through Release.
