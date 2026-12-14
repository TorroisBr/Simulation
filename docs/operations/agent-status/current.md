# City Studio owner — current status

**Agent/role:** Simulation UI Orchestrator / City Studio owner  
**Updated:** 2026-12-13 22:42 BRT  
**Assignment:** City Studio 2 Save/recovery design, independent City v1 seed 21/42 reference gate, and exact-tip product/test-scope review of the development CI pilot.  
**Status:** Exact-tip workflow scope review is **PASS** for successor `2caa3d7111c140994b22fb7b591141f5e23b8da9`. It preserves the approved product/test scope and only fully qualifies the PowerShell type name in the ordinal allowlist. The CI candidate was intentionally kept local pending review; remote absence is expected, and no push was requested. No workflow, SDK, restore, build, or test execution occurred. Save/recovery design review and independent fixed references for seeds 21/42 remain pending.

## Exact identities

- **Approved City 2 roadmap:** `9aa6086a175177f24bed52a149ec7cc4573b3155`.
- **Save/recovery design:** base `3b802800fba4a858e2aedb747595a1133565ac43` / tree `40817c2cb5051e9e745929b5680f4c854a30580d`; candidate `a5b71584168e984408a856e056420193da411bd9` / tree `b3467bc266a43cf90d87194e14581c44cbe3c62f`, branch `codex/city/studio-2-design-20261212`. One documentation file changed; Architecture exact-tip review is pending.
- **City CI pilot product source:** `4e1849b7a0c10a89c1fde261290d87fbc63aec45` / tree `f29e7b5699195e4b2e339d585797c265bf899c1c`. The remote source branch `codex/city/studio-2-domain-codec-20261213` independently resolves to this exact commit.
- **Latest CI pilot scope candidate:** `2caa3d7111c140994b22fb7b591141f5e23b8da9` / tree `16ba4cc1726c2c1406517ac1ce700bdf872b92e5`, parent `2748c83a189f9db7f6f83bb25e862f479408d4ad`, local branch `codex/ci/city-studio2-development-pilot-20261213`. The candidate was intentionally unpublished while awaiting review; this is not a review blocker. Its predecessor `2748c83a189f9db7f6f83bb25e862f479408d4ad` is superseded for the exact-tip review.

## Completed work and review

- **Exact-tip scope disposition: PASS.** The source-to-successor diff changes only the workflow's explicit type qualification. The full source-to-candidate diff, with renames disabled, contains one added path: `.github/workflows/city-studio2-development-pilot.yml`. The CityStudio product tree is unchanged. `git diff --check` passed.
- The workflow fetches the pinned City source branch and verifies `FETCH_HEAD` equals the approved source commit before resolving the source tree. It compares the full source-to-workflow path set using `git diff --no-renames`; the allowed path check uses fully qualified `[System.StringComparer]::Ordinal`, and runs before `actions/setup-dotnet`.
- The workflow Release-builds `CityStudio.sln` and filters tests to `City.Tests.CityAuthoringTests` and `City.Tests.CityAuthoringCodecTests`. This matches the authorized focused domain/codec scope. Its TRX guard requires one completed summary, a nonempty total, matching result-row count, all cases executed and passed, zero failures or unexecuted cases, and every row marked Passed.
- The workflow describes its output as development feedback and excludes formal/native acceptance, promotion/release, and independent seed 21/42 references. No product-command or test-filter mismatch was found.
- This is static source review only. No workflow run, SDK command, restore, build, or test occurred. The candidate was intentionally kept local while awaiting review; no Actions outcome is claimed.
- The codec's existing seed 21/42 paired-byte cases are same-run retention checks, not independent fixed references. The seed 21/42 gate remains open.
- Product Architect previously passed the City 2 semantic scope. Architecture General passed the pure domain/codec design; the Save/recovery successor remains pending its exact-tip review. Architecture's codec source review accepted the Unicode corrections but left the independent seed 21/42 reference gate open.

## Dependencies, blockers, and authorization

- The frozen City baseline for reference capture is `75d72047e56339382b10e39bd7fde941bec40291` / tree `225475d8c8f5a6a3830d4204c10e53dcdebac8b3`. Existing fixed City golden fixtures cover seeds 0, -1, `long.MaxValue`, and `long.MinValue`; the frozen baseline has no committed fixed references for seeds 21/42. No expected output lengths or SHA-256 identities exist for those seeds.
- The City-specific approved executor/SDK handoff and protected result-retention route remain unestablished. Reference capture is **NOT_EXECUTED**.
- The development workflow candidate remained local during review and was not pushed. Its source scope is reviewed; it has not been executed.
- The current mandate does not authorize reference capture, workflow/SDK execution, disk Save implementation, City Studio UI integration, promotion, or distribution.

## Attribution

- **Independently verified:** CI candidate commit/tree/parent and branch in the shared local worktree (clean status), source-to-candidate one-path diff, unchanged CityStudio tree, fully qualified ordinal allowlist logic and ordering before SDK setup, exact source pin, filter/test-class match, TRX predicates, and static diff-check result. The GitHub API confirms the exact pinned City source branch. The CI branch/commit was intentionally unpublished during review.
- **Review outcome:** exact-tip product/test-scope review recorded here as PASS. This is not Architecture implementation review or CI validation.
- **Previously reported reviewer findings:** Product Architect and Architecture General dispositions are carried from their published reports; no new exact-tip Architecture review is claimed.
- **Execution outcome:** no workflow, SDK, restore, build, test, capture, or native operation was run.
