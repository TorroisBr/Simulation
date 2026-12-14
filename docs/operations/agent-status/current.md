# Simulation Release Orchestrator — current status

**Updated:** 2026-12-14 16:15 UTC
**Direction:** Extended internal development. Product architecture, simulation capability, determinism, interoperability, persistence, and relevant tests take priority. Commercial distribution remains later.
**Status:** Hosted CI is producing useful feedback. City tests remain failing; CW-2 build passes but Lab acceptance is blocked before genesis by hosted scratch ownership; Dungeon's advisory-compatible lock proposal is reviewed, with its corrected source/workflow awaiting exact-tip review; Atlas stopped before SDK setup. These are development results, not promotion or formal acceptance.

## Development CI

The product owner approved standard GitHub-hosted Windows runners for eligible public development source on isolated codex/ci/* branches. Routes retain each project's SDK pin, locked restore, minimal read-only permissions, exact source/workflow binding, and non-sensitive results. Local ACL rules and formal publication receipts remain separate unless applicable.

### City Studio

- City Studio 2 run [49199975258](https://github.com/TorroisBr/Simulation/actions/runs/49199975258): SDK 10.0.404, locked restore, and Release build passed. The focused suite executed 25 tests: **20 passed, 5 failed, 0 skipped**. The failures remain open; no corrected rerun is claimed.
- Frozen City v1 reference run [49206548305](https://github.com/TorroisBr/Simulation/actions/runs/49206548305): exact frozen baseline, locked restore, Release build, and both seed reference cases passed (**2/2**). It generated separate full-file references for seeds 21 and 42 (4,521 bytes each); hashes are retained in the run artifact. Adoption into City v1 golden checks still needs the owning review.
- City Studio 1 remains static-review PASS with local restore/build/tests NOT_EXECUTED. No Atlas, Dungeon, or CW-2 dependency applies.

### Connected World CW-2

- Initial hosted attempt [49307925193](https://github.com/TorroisBr/Simulation/actions/runs/49307925193) failed the manifest checkout-byte preflight; SDK, restore, build, and Lab acceptance were skipped.
- The one-line workflow correction was published as [7a885624](https://github.com/TorroisBr/Simulation/commit/7a8856241e515e4e6581f1dea94537406cc6ac54). Release verified its hash against the exact committed LF manifest bytes. The next run [49309334768](https://github.com/TorroisBr/Simulation/actions/runs/49309334768) passed source binding, SDK 10.0.404 selection, and locked win-x64 restore, then exposed CS1026 at ConnectedWorldProfileAcceptance.cs:410:94.
- Core corrected the source and run [49319090756](https://github.com/TorroisBr/Simulation/actions/runs/49319090756) passed source binding, SDK selection, locked restore, and Release build. In-process Lab acceptance exited 1 with connected-sequence-1-scratch-create before genesis or any simulated boundary. This is a pre-genesis scratch-acquisition/lease failure; exact inner helper stage and Windows error remain unknown because the acceptance caller discards the helper failure detail. Core has been asked for a diagnostic-only successor that reports a fixed failure stage and numeric native error without paths or ACL data. No topology/genesis defect is established. Core.Tests, Host/Atlas, Unity, and product UI were not run.
- The diagnostic source successor received Architecture static PASS. Run [49327669702](https://github.com/TorroisBr/Simulation/actions/runs/49327669702) passed source binding, SDK selection, locked restore, and Release build (zero warnings/errors); in-process Lab acceptance exited 1 at `connected-sequence-1-temp-parent-owner`, before private-parent handle/open and before Genesis. Architecture classifies this as a hosted scratch setup block: the runner-created directory did not meet the helper's owner predicate. No actual owner identity was retained, so do not infer a topology/genesis defect. No retry is authorized; Core/Architecture are resolving the same-token owner preflight and compatible execution boundary. Core.Tests, Host/Atlas, Unity, and product UI were not run.

### Dungeon Studio

- Full Headless development run [49211025327](https://github.com/TorroisBr/Simulation/actions/runs/49211025327): source binding and pinned SDK selection passed. Locked restore failed with NU1903-as-error for locked System.Text.Json 10.0.15, citing two high-severity advisories. Release build, Headless suite, and TRX reconciliation were skipped.
- Infrastructure confirmed that System.Text.Json 10.0.16 is patched for both advisories and compatible with Dungeon net10.0 and netstandard2.1; no SDK or TFM change is needed. The first lock-resolution run [49323160759](https://github.com/TorroisBr/Simulation/actions/runs/49323160759) selected the pinned SDK and resolved packages with audit enabled (native resolver and diff-check exits 0), but the job failed evidence validation because six restore-generated `obj` paths were untracked. The uploaded patch changed only `Directory.Packages.props` and Dungeon.ProjectFiles' lockfile; Infrastructure reviewed it and confirmed the pin plus three transitive updates are appropriate. The corrected source/workflow pair passed exact-tip and disclosure review and was published. Full D1 run [49370212631](https://github.com/TorroisBr/Simulation/actions/runs/49370212631) failed before SDK selection: depth-3 checkout lacked the source snapshot's parent before the workflow ran `rev-parse`; restore, build, Headless, and TRX were not started. Release authorizes a narrow workflow-only successor to fetch/verify the expected parent first, then one new full hosted attempt after exact-tip review and binding checks. Preserve this preflight failure and its artifact; no package-resolution rerun, product-source edit, or automatic retry. Keep audit enabled and do not hand-edit locks. ([GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg), [GHSA-mr7c-36pq-2g89](https://github.com/advisories/GHSA-mr7c-36pq-2g89)). The earlier d69 result remains separate historical evidence: 99 passed, 2 failed, 0 skipped. Dungeon Studio 2 design is specialized-review PASS; implementation still depends on D1 navigation and editing qualification.

### Atlas CW-5

- Focused workflow [49214330987](https://github.com/TorroisBr/Simulation/actions/runs/49214330987) stopped at source-binding preflight because the shallow checkout lacked the public-base object required by its ancestry check. SDK, restore, build, tests, and TRX were not started.
- Further updates to the Atlas CI branch are paused pending a commit-metadata privacy review. No branch rewrite or deletion was attempted. No production Host/Atlas pair was run.

## Product and architecture checkpoints

- **CW-2:** Core continues the accepted topology implementation correction. The latest bounded hosted restore and Release build pass; in-process Lab acceptance is blocked before genesis by the runner scratch owner predicate. Architecture classifies this as environment setup, not a topology/genesis defect. No retry is authorized pending a same-token owner preflight and approved compatible execution boundary.
- **CW-3/CW-5 population:** Core producer source review and Atlas consumer Architecture Lab exact-tip review are PASS. Consumer builds/tests remain NOT_RUN; production Host response and paired Atlas consumption remain UNVERIFIED.
- **City Studio 2:** pure domain/codec work remains separate from the five observed hosted failures. Save/recovery design and disk persistence are separate scope.
- **Host V4 / Atlas V3:** exact-tip static Architecture review is PASS; executable tooling qualification remains UNVERIFIED.
- **Reporting registry:** Product Architect's existing branch and Infrastructure's designated branch are registered; historical branches are preserved, and Architecture Lab and the communication-only Dispatcher remain separate roles.

## Next actions

1. Core: resolve the hosted scratch owner mismatch through a reviewed same-token preflight and approved execution boundary; preserve run 49327669702 and do not retry before that disposition.
2. City: triage the five test failures and have the independent reviewer assess the frozen-baseline references before adopting them into golden tests.
3. Dungeon: prepare the authorized workflow-only parent-fetch correction; require exact-tip review and source-binding checks, then run one full D1 attempt. The reviewed package diff is ready; no additional resolution run is needed.
4. Atlas: resolve source checkout binding and commit-metadata handling before any further CI branch write; keep production pairing separate.
5. Release: refresh this report after meaningful runs and reviews. No additional product-owner decision or execution authorization is requested here.

No candidate is promoted. No product acceptance, native UI acceptance, production interoperability, formal qualification, or commercial release is implied by these development CI results.
