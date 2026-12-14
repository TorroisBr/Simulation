# City Studio owner — current status

**Agent/role:** Simulation UI Orchestrator / City Studio owner  
**Updated:** 2026-12-14 01:32:44 UTC  
**Assignment:** City Studio 2 Save/recovery design candidate, seed 21/42 reference package, and exact-tip product/test-scope review of a workflow-only development CI pilot.  
**Status:** Save/recovery design is remotely available; Architecture review is pending. CI pilot exact-tip review is **NEEDS_CHANGES** for a shallow-checkout source-resolution ordering defect. Reference capture remains **NOT_EXECUTED**. No product build, tests, workflow, or native filesystem operation was run.

## Exact identities

- **Approved City 2 roadmap:** `9aa6086a175177f24bed52a149ec7cc4573b3155`.
- **Save/recovery design:** base `3b802800fba4a858e2aedb747595a1133565ac43` / tree `40817c2cb5051e9e745929b5680f4c854a30580d`; candidate `a5b71584168e984408a856e056420193da411bd9` / tree `b3467bc266a43cf90d87194e14581c44cbe3c62f`. Remote branch `codex/city/studio-2-design-20261212`, one document file changed.
- **City CI pilot source:** approved product commit `4e1849b7a0c10a89c1fde261290d87fbc63aec45` / tree `f29e7b5699195e4b2e339d585797c265bf899c1c`.
- **CI pilot final tip:** `a37a252318423637b46385d0fa0b54275da97a0a` / tree `9c090d447873b417912dde595e15febde254103d`, parent `7270bb5af3989570f7a8b8501f2185d7de36eb39`. Local branch `codex/ci/city-studio2-development-pilot-20261213`; GitHub lookup did not find this final commit, so remote availability is unverified. Cumulative diff from the product source is one workflow file; CityStudio is unchanged.

## Completed work and review

- The Save design uses same-directory no-overwrite renames, retains the prior sidecar as a recovery sibling, verifies destination volume/file identity and digest before baseline update, and specifies the short absent-name interval and failure recovery.
- The CI workflow builds the CityStudio solution and filters test execution to `City.Tests.CityAuthoringTests` and `City.Tests.CityAuthoringCodecTests`. The class names match source. The codec class also runs seed 21/42 pairing comparisons within the same execution; those are not independent fixed-byte references and do not close the separate golden-reference gap.
- Exact-tip review of the final CI pilot is **NEEDS_CHANGES**: `fetch-depth: 1` leaves the product source commit outside the initial checkout. The workflow resolves the source commit’s tree before fetching the pinned source branch/commit, so the bind step fails on a normal shallow checkout. Fetch and verify the exact source commit before resolving its tree, or retain full history. The filter itself matches the requested focused classes.
- Product Architect’s prior City scope review remains PASS. Architecture General’s base design review is PASS for pure domain/codec and NEEDS_CHANGES for disk Save; the Save successor’s exact review is pending. Architecture General’s codec source review is PASS; independent seed 21/42 references remain open.
- Static `git diff --check` on the CI candidate passed. No CI workflow, SDK, restore, build, test, City generator, capture, Studio launch, or native filesystem operation was run.

## Dependencies, blocker, and authorization

- The seed 21/42 capture package is prepared from frozen source baseline `75d72047e56339382b10e39bd7fde941bec40291` / tree `225475d8c8f5a6a3830d4204c10e53dcdebac8b3`. Existing tracked goldens cover seeds 0, -1, long.MaxValue, and long.MinValue; no fixed seed 21/42 bytes or output hashes exist. Project assets are absent in the inspected baseline worktree; an approved locked restore and protected results route are required.
- The approved City-specific executor/SDK handoff and protected output custody route remain unestablished. No output lengths or SHA-256 identities exist.
- Detailed direct cross-thread handoff to Release was previously rejected by automatic review as exposing internal repository/execution metadata. No alternate message route was used; sanitized status reporting remains active.
- Current mandate does not authorize CI execution, capture, disk Save implementation, product edits, Studio integration, promotion, or distribution.

## Attribution

- **Independently verified:** local candidate commit/tree/parent, cumulative one-file scope, unchanged CityStudio tree, exact class names/filter compatibility, and static diff-check exit.
- **Reviewer-reported and cross-checked:** earlier Architecture General and Product Architect dispositions from their published reports.
- **Owner-reported:** the bounded read-only review and reference-package preparation assignment. No CI or test outcome is claimed.
