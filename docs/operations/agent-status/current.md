# Simulation Release Orchestrator — current status

**Updated:** 2026-12-12  
**Direction:** Extended internal development. Prioritize architecture, simulation depth, interoperability, determinism, persistence, useful product capabilities, and product tests. Commercial release remains a later gate.  
**Status:** Active coordination. Product work and design continue independently; no global wait on tooling qualification.

## Current delivery posture

Distinguish product correctness from auxiliary execution/custody readiness. Required product build, tests, native acceptance, and independent review remain gates for accepting the corresponding Studio checkpoint. Unexecuted work is not PASS. Environment or evidence-access failures are not product failures. Receipt-bound publication/RunOnce and commercial distribution requirements remain preserved for those claims; they do not block unrelated Studio design or local internal development.

No SDK command, build, test, product process, publication, root creation, or ACL change occurred in this reporting checkpoint.

## City Studio

- **City Studio 1 candidate:** [e358a9aee81de6478f195925e45d66746556d502](https://github.com/TorroisBr/Simulation/commit/e358a9aee81de6478f195925e45d66746556d502), tree `90c2413b5dcf666272b076ea8687d49c565026a8`. The two design reviews passed. Architecture General’s exact-tip implementation review is **NEEDS_CHANGES**: fixture `n-0-0` expects `(0,0)), while the generator produces `(400,400)`. The UI owner has the narrow correction and review handoff. Restore, build, tests, offline publish, and native acceptance remain **NOT_EXECUTED**. The City-specific approved SDK consumer handoff remains unresolved; this is an access/custody gap, not evidence of machine-wide SDK absence. City 1 has no Atlas, Core, or Dungeon product dependency.
- **City Studio 2:** design-only preparation is assigned to the UI owner against the approved [product roadmap](https://github.com/TorroisBr/Simulation/blob/9aa6086a175177f24bed52a149ec7cc4573b3155/docs/product-planning/02-roadmaps.md). It covers the named district and establishment-on-existing-building workflow, typed authored identities/associations, compatibility, minimal authoring commands, and save/reopen/undo. Design may proceed while City 1 executable qualification is pending; City 1 usability remains an implementation/integration dependency. No product code is authorized by this assignment.

## Dungeon Studio

- **Dungeon Studio 1:** [f46eb51ef75b2ce21c835e93e7defbe19913ec64](https://github.com/TorroisBr/Simulation/commit/f46eb51ef75b2ce21c835e93e7defbe19913ec64), tree `8cd8bda93220553d6cfdb0c921eda038e0586e99`, has exact-tip static review PASS for its test-only successor. Its build and full Headless suite are **NOT_EXECUTED**. The earlier d69 run remains separately recorded as 99 passed, 2 failed, 0 skipped; it is not evidence for f46.
- **Caller and provenance:** the caller remains an uncommitted three-file draft on base `f3f25972a9590532238f581455ded48f7f040ad8`; no immutable integrated caller candidate exists. Capture helper `519a4d9d` has static review PASS, not executable qualification. Latest reported provenance candidate `200700ec9b14570ab23bb7501f8a81f17a1efe1a` is Architecture **NEEDS_CHANGES**; caller/provenance synthetics remain unexecuted. Root attestation/private route and exact execution package are not ready. No new build/test authorization is requested.
- The C: partial worktree is outside the current accessible checkpoint. Read-only comparison found the DungeonStudio and SharedDesktopUi product subtrees in f3 and f46 identical, and the f46 ancestry includes later edits in the same functional area; exact equivalence of the inaccessible uncommitted hunks is unverified. No overwrite, reset, or deletion occurred.
- **Dungeon Studio 2:** design-only preparation is authorized against the approved content-first roadmap and is being coordinated with the Dungeon Studio Architect. It may proceed offline while D1 validation is pending; reliable D1 navigation/selection and editing remain prerequisites for D2 implementation. No product implementation or execution is authorized.

## Connected World and observation work

- **CW-2:** Architecture Lab returned a bounded read-only design handoff at [status commit 816022b34323ab199dc37a8ea93a9c017f6fb099](https://github.com/TorroisBr/Simulation/blob/816022b34323ab199dc37a8ea93a9c017f6fb099/docs/operations/agent-status/current.md). Architecture General is asked to settle the remaining acceptance boundary: Ruin-internal directed reachability plus real owner progression, or a separate City-to-Ruin travel contract. Core is asked to confirm the smallest shared-source/topology-seal/admission/witness design. No CW-2 implementation or pair validation is authorized.
- **CW-3:** Last verified local Core tip is `e00b7146a2a158a2a55a4a061f73e14181d78755` / tree `a6194b13e7fbd8f09d3db9f4231299afb0223231`, with producer implementation introduced by parent `61788037d1d22d8e12f26b4f61089abaab621c76`. A prior handoff reported Architecture PASS and focused 2/2 tests; current Core reconciliation cannot bind a published exact-tip review or test-run identity and is recording that gap. Production Net10 captured-response and paired Atlas conformance remain **UNVERIFIED**. Keep legacy daily-map-stock unchanged.
- **CW-5:** Atlas is reconciling the exact current population-consumer candidate and its review/test state. The last separately reported implementation tip was `59927d9433657299650ad8213827627b20903716` / tree `185f83388b1815fa89fdf0950d1f101de91faa30`; its currentness, independent exact-tip review, and executable result are **UNVERIFIED**. Preserve the one-file successor/history pending Atlas’s response. No population profile consumer or paired Core/Host behavior is accepted by inference.

## City-first Host/Atlas and infrastructure

- Preserve City-first Atlas candidate `dd182fb6a832ea730a4586216094fa544aa7df98` / tree `adcd66cb1c5ce582d5183a20199b86626b615052): Architecture review PASS; focused City tests 29/29 PASS; full-suite report 91 Passed plus one optional producer-pair result NotExecuted, not 92/92. The producer pair remains unverified.
- Preserve Host V4 / Atlas V3 tooling candidate [3710767976b0af3fa16187d5604d7a8ff5b9d22c](https://github.com/TorroisBr/Simulation/commit/3710767976b0af3fa16187d5604d7a8ff5b9d22c): Architecture static review PASS; executable qualification **UNVERIFIED**.
- Infrastructure’s current scope reconciliation is recorded at [commit 901dabd088ba34e53f13ee98fa5b7ecf45690f80](https://github.com/TorroisBr/Simulation/blob/901dabd088ba34e53f13ee98fa5b7ecf45690f80/docs/operations/agent-status/current.md). It confirms receipt schemas and full publication inventory are required for receipt-bound Host/Atlas publication and RunOnce, not merely for consuming a separate internal artifact. Tool/artifact qualification still needs the exact approved SDK handoff, consumer-approved scratch/TEMP, evidence custody, and separate execution authorization. Commercial rights/notices/source-publication remain future release obligations.
- These gates do not block unrelated City/Dungeon design, code review, or other internal product work. Do not redesign the reviewed tooling while it awaits a qualified execution route.

## Status registry and open decisions

The Release-owned registry is already corrected: Product Architect reports on `codex/status/product-architect`; Infrastructure on `codex/status/infrastructure` with historical `codex/status/garbage` preserved; Architecture General and Architecture Lab have distinct branches; Dispatcher uses `codex/status/dispatcher` and remains communication-only. Multi-recipient processing is not independently verified.

No product-owner decision is currently required. Request fresh direct execution authorization only after a specific candidate, SDK/toolchain handoff, exact invocation, required roots, and preflight are ready. Preserve all prior evidence, review findings, and qualification limitations; do not close a Phase, promote a product, or distribute publicly under this status update.
