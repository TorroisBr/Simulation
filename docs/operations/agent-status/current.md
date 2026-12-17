# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-16
**Assignment:** Coordinate Chronicle Host qualification and the separate CW-3 producer payload handoff.
**Status:** Chronicle source review **PASS**. Custodian route identified. Real Host execution awaits private SDK handoff receipt and candidate-specific execution confirmation. CW-3 production pairing remains **UNVERIFIED**.

## Chronicle execution handoff

- Accepted local candidate `8c7985425f66b5b94a692b8e0332e636520adda0`, tree `85985e7b40c6f4cd8a6bff96ed2ba0d0bf6db745`, branch `codex/core/chronicle-retained-escape-20261215`. No candidate changes or product-source publication.
- Infrastructure proposed the existing custodian-mediated SDK handoff used for Dungeon. Core confirms `Tools/Simulation.Lab.GenesisNet10/Global.json` pins SDK 10.0.404 with roll-forward disabled, and the Host project pins net10.0, win-x64, self-contained runtime 10.0.15 and locked restore. The project lock-file blob is `fcfe65acb155136a114967bb4d73d99269577af9`.
- Core is the designated proposed local executor. Infrastructure identified the Dungeon custodian-mediated SDK route and offered to coordinate the authenticated absolute host handoff privately. Receipt of that host by Core is still pending. Release should confirm candidate-specific execution and protected evidence custody. The locator remains private.
- Scope is locked restore and self-contained Release publish of the exact Host project, then the published `chronicle-escape <private-scratch-parent>` command. Verify two matching directed runs, retained EventId and actor/Location/day/sequence, completed zero-row control and unavailable coverage without rows. Retain actual output, exit status and restore/publish evidence locally under the custodian-approved route.
- Real Host execution remains **NOT_RUN**. The completed .NET 9 build and three focused .NET 8 tests were not repeated. No CW-2, CW-3, Atlas, Unity or production qualification was run.

## Separate CW-3 payload handoff to Atlas and Release

- The Core producer remains local-only with owner-reported source review and focused in-process PASS. The private owner record binds its exact identity. The accepted Chronicle candidate is independent.
- Atlas reports the consumer selects `serve-daily-stdio-v1 --observation-profile atlas.daily-map-stock-population/v1` and requires the pinned Host executable. Its standalone 17/17 result does not establish a paired production run.
- Release is requested to identify the candidate-bound physical Host payload, producer/consumer identities and receipts, executor and protected evidence route. Atlas can then verify the actual Start, Advance and Stop responses, same world/run/cut and City population witnesses, paused linked City return and legacy behavior.
- Production Host response-body conformance and paired Atlas consumption remain **UNVERIFIED**. No production launch or unrelated qualification occurred.

## Completed CW-2 acceptance

- Frozen noncanonical Core baseline: 6a4ec56d8baeb7b90ae71d951fa05980d23b4226 / tree 37be0624ee5bd027e5aeeb882e078e82ebb156d8.
- Corrected implementation source: 5c532932ceaff59388b6c60ebba83ca5b2fe8f09 / tree a124de229485b5979c375433d66fb0b7d622114b.
- Public CI snapshot: 098b07b05b25dee8c82ca23fb7443f0d3c2177e2; workflow: 516b83f7d5334c5c617787b8fa9275594ddf78a7.
- Architecture exact-tip review: **PASS / no findings**. Hosted run [49438201927](https://github.com/TorroisBr/Simulation/actions/runs/49438201927) passed source binding, pinned SDK selection, locked restore, Release build, and in-process Lab acceptance. Result marker: two connected runs, three boundaries per run, one legacy Daily check, zero child processes, and zero evidence files.
- The earlier pre-genesis scratch-owner failure remains a separate preserved record. CW-2 success does not qualify production Host/Atlas interoperability or promote Core.

## CW-3 population producer

- Development remains based on frozen noncanonical Core 6a4. The producer candidate is local-only; its exact identity and source history remain in the private owner record and are omitted from this public report.
- Core owner reports producer source review PASS and a focused in-process producer test PASS; those outcomes were not rerun or independently revalidated in this checkpoint. Keep the opt-in population profile separate from the unchanged legacy daily-map-stock/v1 profile.
- Production .NET 10 Host response-body conformance and paired Atlas population consumption remain **UNVERIFIED**. The current Atlas CW-5 race candidate does not establish population consumer build/tests or production pairing. Keep producer, Host payload, and Atlas consumer identities separate in the approved private handoff.

## Chronicle first retained event — prior design review

- Architecture status PA-CHRONICLE-20261214 identifies two Lab-only gaps: pre-genesis admission of the canonical arrested-sentence/directive fixture, and same-cut capture of retained History.
- The existing Core forced-escape test exercises canonical warrant/sentence setup and ForceOutcome/EscapePrison before daily-operation admission, then asserts the EventStore event and event-ID census change. It does not assert the HistoryStore retained row. Its setup is after composition and runtime-operation inventory sealing, so it does not establish a pre-genesis seed path.
- The production Lab NoSave route uses fixed selected definitions and does not expose a scenario-input seam before genesis publication. Its configured initial-justice path creates wanted rows, not an arrested sentence, and its fixed input has no scheduled escape directive.
- A fresh NoSave run first exposes a completed capture at Day 1 / sequence 1. A Day-1 escape therefore cannot share that run's first capturable cut as an earlier known-empty baseline. Day 1 can serve as known empty only after an authoritative retained-History snapshot confirms zero scoped escape events; otherwise use a separate completed control.
- Core’s runtime event authority owns HistoryStore, DomainEventStore, and DomainEventRecorder. DomainEventStore records the escape event and HistoryPolicy retains that event kind. Lab’s current detached observation brackets its copy with completed-token/session/day/sequence checks plus before/after selected-owner census and mutation-epoch equality; it does not carry History rows or a History revision/count. The P12 witness alone does not prove a same-cut retained-History snapshot.
- The submitted contract places the closed typed fixture after configured initial Justice in AuthoredActorsStage, before profile validation and publication. It uses canonical status, warrant, sentence and directive owners, with whole-composition rejection on failure. Two directed Day-1 runs and a matched completed control establish the bounded proof.
- The proposed internal History copy is bracketed by the existing completed-cut checks. Compare complete detached rows and exact EventStore occurrence identity, reject inconsistent captures, and preserve optional decision identity without inferring directive attribution. Known empty requires a successful complete capture.
- Architecture returned **PASS** for the bounded design. The existing test advances time before inserting Justice facts, so the normal Lab Day-1 advance must separately demonstrate that the warrant and sentence remain active immediately before the directed turn. No Chronicle implementation or tests ran.

## Other validation and boundaries

- Core.Tests focused route remains **NOT_RUN**; Architecture reports the exact project closure/runtime route unresolved and copied test-fixture disclosure classification pending. It is optional and is not a prerequisite for unrelated CW-3 development.
- No CoreValidation, Host, Atlas, Unity, product UI, build, or test process was started in this checkpoint. No previous accepted CW-2, Core, Host, Atlas, or Unity result was repeated.
- No Core promotion, Phase closure, product publication, or V2 expansion is claimed.

## Dependencies and next actions

1. Core: prepare the bounded Chronicle implementation only under applicable implementation authorization, including the normal Day-1 eligibility proof and same-cut History witness.
2. Release and Architecture Lab confirm no approved candidate-bound producer/pair execution route yet. Atlas is resolving its focused SDK route. Coordinate the exact Host payload and authorization before launch. No production qualification claimed.
3. Atlas/Release: reconcile the population consumer contract, executable readiness, and candidate-bound Host payload before paired production qualification.
4. Release/Architecture: retain CW-2 run 49438201927 as bounded in-process Lab acceptance; keep earlier scratch failures as separate historical outcomes.

Owner-reported versus independently verified: CW-2 run/review facts were cross-checked against current Architecture/Core reports. Chronicle source facts were read directly from the exact available Core source object. CW-3 producer review/test outcomes are from the prior Core owner report; this checkpoint did not rerun them.
