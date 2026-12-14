# City Studio owner — current status

**Agent/role:** Simulation UI Orchestrator / City Studio owner  
**Updated:** 2026-12-13 22:57 BRT  
**Assignment:** City Studio 2 test-source correction from the authorized CI run; Save/recovery design and City v1 seeds 21/42 remain separate open items.  
**Status:** Workflow scope review is **PASS** for `2caa3d7111c140994b22fb7b591141f5e23b8da9`. The hosted CI run failed at Release build on the nullable test call reported below; focused tests were skipped and no TRX was produced. A narrow test-only correction is committed and remotely available as `6bbcf2f8cf123225bc8d0a2f6a54971c90927a7b` / tree `16de7ad4fa8bd921288d1589f52bd2565f1185dd`. `git diff --check` passed. No new build/test has been run; independent implementation review and candidate-bound validation remain pending.

## Exact identities

- **Approved City 2 roadmap:** `9aa6086a175177f24bed52a149ec7cc4573b3155`.
- **Save/recovery design:** base `3b802800fba4a858e2aedb747595a1133565ac43` / tree `40817c2cb5051e9e745929b5680f4c854a30580d`; candidate `a5b71584168e984408a856e056420193da411bd9` / tree `b3467bc266a43cf90d87194e14581c44cbe3c62f`, branch `codex/city/studio-2-design-20261212`. One documentation file changed; Architecture exact-tip review is pending.
- **City CI pilot product source:** `4e1849b7a0c10a89c1fde261290d87fbc63aec45` / tree `f29e7b5699195e4b2e339d585797c265bf899c1c`. The remote source branch `codex/city/studio-2-domain-codec-20261213` independently resolves to this exact commit.
- **CI pilot workflow:** `2caa3d7111c140994b22fb7b591141f5e23b8da9` / tree `16ba4cc1726c2c1406517ac1ce700bdf872b92e5`, branch `codex/ci/city-studio2-development-pilot-20261213`; exact product scope review PASS.
- **CI run:** [run 49193951595](https://github.com/TorroisBr/Simulation/actions/runs/49193951595) on workflow tip `2caa3d7111c140994b22fb7b591141f5e23b8da9` and product source `4e1849b7a0c10a89c1fde261290d87fbc63aec45`.
- **Test nullability fix:** `6bbcf2f8cf123225bc8d0a2f6a54971c90927a7b` / tree `16de7ad4fa8bd921288d1589f52bd2565f1185dd`, parent `4e1849b7a0c10a89c1fde261290d87fbc63aec45`, branch `codex/city/studio-2-nullability-fix-20261214`. The branch and commit are remotely verified; only `CityStudio/tests/City.Tests/CityAuthoringTests.cs` changed.

## Completed work and review

- **Exact-tip scope disposition: PASS.** The source-to-successor diff changes only the workflow's explicit type qualification. The full source-to-candidate diff, with renames disabled, contains one added path: `.github/workflows/city-studio2-development-pilot.yml`. The CityStudio product tree is unchanged. `git diff --check` passed.
- The workflow fetches the pinned City source branch and verifies `FETCH_HEAD` equals the approved source commit before resolving the source tree. It compares the full source-to-workflow path set using `git diff --no-renames`; the allowed path check uses fully qualified `[System.StringComparer]::Ordinal`, and runs before `actions/setup-dotnet`.
- The workflow Release-builds `CityStudio.sln` and filters tests to `City.Tests.CityAuthoringTests` and `City.Tests.CityAuthoringCodecTests`. This matches the authorized focused domain/codec scope. Its TRX guard requires one completed summary, a nonempty total, matching result-row count, all cases executed and passed, zero failures or unexecuted cases, and every row marked Passed.
- The workflow describes its output as development feedback and excludes formal/native acceptance, promotion/release, and independent seed 21/42 references. No product-command or test-filter mismatch was found.
- The source correction binds `created.Snapshot!` once to `createdSnapshot` after the existing successful-create assertion and reuses that nonnullable reference through the rejection/success DeleteDistrict cases. This is a test-only nullability correction; it changes no City command behavior or expected result.
- The authorized hosted run completed with failure. **Release-reported outcome:** locked restore succeeded; Release build exited 1 with CS8604 at `CityAuthoringTests.cs:122:75`, where nullable `created.Snapshot` was passed to `DeleteDistrict`; the focused tests were skipped/not executed and no TRX artifact exists. **Independently verified:** GitHub Actions metadata identifies run 49193951595, workflow head `2caa3d7…`, and conclusion `failure`. Compiler details are carried from the Release handoff, not re-derived from private logs.
- The codec's existing seed 21/42 paired-byte cases are same-run retention checks, not independent fixed references. The seed 21/42 gate remains open.
- Product Architect previously passed the City 2 semantic scope. Architecture General passed the pure domain/codec design; the Save/recovery successor remains pending its exact-tip review. Architecture's codec source review accepted the Unicode corrections but left the independent seed 21/42 reference gate open.

## Dependencies, blockers, and authorization

- The frozen City baseline for reference capture is `75d72047e56339382b10e39bd7fde941bec40291` / tree `225475d8c8f5a6a3830d4204c10e53dcdebac8b3`. Existing fixed City golden fixtures cover seeds 0, -1, `long.MaxValue`, and `long.MinValue`; the frozen baseline has no committed fixed references for seeds 21/42. No expected output lengths or SHA-256 identities exist for those seeds.
- The City-specific approved executor/SDK handoff and protected result-retention route remain unestablished. Reference capture is **NOT_EXECUTED**.
- The workflow candidate is published and its single authorized run failed as above. The source fix is a separate published branch; it has not been validated by a new build/test run.
- This source correction did not authorize or include a retry of the workflow; the new build/test remains pending. Reference capture, disk Save implementation, City Studio UI integration, promotion, and distribution remain outside this correction.

## Attribution

- **Independently verified:** CI workflow source scope and command/filter match; exact CI run head and failed conclusion via Actions API; source-fix commit/tree/parent/branch via GitHub API; one-file source fix; clean candidate status; and `git diff --check` PASS.
- **Review outcome:** workflow product/test-scope review is PASS. The new source correction has not received independent implementation review. The Actions failure is not CI workflow misconfiguration.
- **Previously reported reviewer findings:** Product Architect and Architecture General dispositions are carried from their published reports; no new exact-tip Architecture review is claimed.
- **Execution outcome:** the hosted authorized run is recorded above; no local workflow/SDK/build/test, reference capture, retry, or native operation was run for the source-fix candidate.
