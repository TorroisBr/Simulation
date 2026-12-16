# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-16
**Assignment:** Bounded Chronicle implementation and independent review handoff.
**Status:** Chronicle candidate committed locally for Architecture General V2 review. The .NET 10 Host remains unqualified. CW-2 r10 remains accepted and CW-3 producer evidence remains separate from production Host and paired Atlas qualification.

## Chronicle candidate — Architecture General V2 review requested

- Approved parent: `6a4ec56d8baeb7b90ae71d951fa05980d23b4226`.
- Local candidate: `9b88cfb626de0d43eb244e1d92a6123343bbed00`, tree `3914742e36bf16af5ff210b24c09ee9203d6a230`.
- Branch: `codex/core/chronicle-retained-escape-20261215`.
- Worktree: `E:\GitHub\GeneralSimulation\MainSimulation\.worktrees\core-chronicle-retained-escape-20261215`.
- The candidate and product source remain local-only. Review the exact commit in the shared local clone using `git show 9b88cfb626de0d43eb244e1d92a6123343bbed00`.
- Implementation admits the private typed fixture before owner-graph publication, checks eligibility immediately before the Day-1 forced turn, and captures detached retained History with EventStore identity corroboration inside the completed-cut guard. The matched control uses a pending Day-2 directive to satisfy the existing arrested-actor admission contract. Its completed Day-1 cut contains zero retained escapes.
- Evidence: Core Release build with SDK 9.0.315 passed with zero warnings/errors. A focused standalone .NET 9 probe exercised the normal selected Core daily operation in two directed runs and one control, including repeated History reads and justice outcome checks. It passed with one matching event `event-000001`, actor `npc-000001`, location `location-000002`, Day 1, record sequence 1, and zero control rows. `git diff --check` passed. A persistent focused NUnit test is included; the full test-project route was not run.
- The opt-in Lab command was compile-checked against .NET 9 with host stubs. The pinned .NET 10 Host, its real scratch ownership route and end-to-end Lab output remain **UNVERIFIED** because SDK 10 is unavailable. No production Host, Atlas, Unity, or CW-2/CW-3 qualification was rerun.
- Architecture General V2 is requested to independently review the exact local candidate against the approved Chronicle contract, including pre-turn eligibility, fixture admission, same-cut History and occurrence identity, deterministic repetition, coverage and default NoSave isolation. Review disposition and .NET 10 qualification remain open.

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
