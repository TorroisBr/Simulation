# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-26
**Assignment:** Complete the bounded History 2 same-run two-cut replay and preserve the separate CW-3 handoff state.
**Status:** The latest two-cut source work is uncommitted and unqualified. Exact runtime availability and focused-test evidence remain blocked; earlier candidate results do not qualify this work.

## Chronicle execution handoff

- The pinned .NET 10 SDK and runtime were verified locally. Audited locked win-x64 restore and Release build passed.
- The actual Lab Host invocation exited 0. Two directed runs matched the retained escape event at day 1, sequence 1, with resolved actor and location. The completed control returned zero rows. Released coverage was unavailable with no authoritative rows. Scratch cleanup passed.
- Original output, exit, build logs, source bindings and complete Host inventory are retained under authorized local custody. Integrity checks passed. Independent Lab disposition remains pending.
- Earlier NOT_RUN reports predate the successful invocation. No repeat run or product-source publication was needed.

## Producer Start investigation

- Static inspection confirms the Host returns Start rejection after preparation, private scratch acquisition or runtime startup fails. The producer emits stage diagnostics on stderr. The retained Atlas harness record lacks the response body and specific diagnostic, so the actual failing stage remains unverified.
- No production launch was authorized or performed during this investigation. Capture the response and stderr under a separately authorized headless route before assigning a cause.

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

## Production factory handoff
**SIM-20261221-047 — Core scratch diagnostic source PASS** at `cda277612186f22b3884a17b75d6161d035f1ecd`, tree `0d019f0b6fc7dff5da0ba686a48396852a7b4d01`, parent `e00b7146a2a158a2a55a4a061f73e14181d78755`.

The sole diff separates the five short-circuit rejection codes for handle identity, directory attribute, reparse attribute, path identity and owner-only ACL. The original predicates, order, protected ACL and ownership checks, held handles and cleanup guards remain intact. Codes are fixed strings. Core reports locked audited win-x64 restore and Release build PASS. Architecture reused that evidence and performed source review only. No Host launch or interactive control occurred. Existing Chronicle Host qualification remains separate.



- Production Host inventory and fixed-pin compatibility verified. Exact Core/Atlas identities and factory source, assembly, compile response and runtime inventory hashes are bound in the protected handoff.
- Protected placement and copy verification passed. Architecture and Infrastructure report exact-artifact PASS, including custody and complete Host, consumer and runtime inventories. Production execution remains NOT_RUN. Fresh Release authorization is required for any production execution. Diagnostic evidence remains separate.

## History 2 Location detail

- Core's isolated candidate adds read-only, cut-bound Location detail and return to the exact retained event. Resolution exposes an ID only. Missing references retain the recorded ID without a navigation target.
- Focused Chronicle tests passed 3/3 on .NET 8. Initial restore attempts failed and a testhost attempt lacked the .NET 8 runtime. The successful run used the installed runtime with the existing build.
- Candidate-bound evidence is retained privately for Lab review. Independent review, actor-movement scenario coverage and interactive acceptance remain pending. No Host or GUI launch occurred.

## History 2 successor review

- The successor wires the actual Lab command through Location detail and return to the retained event. The focused regression changes the actor's current location after capture and verifies the recorded relation remains intact.
- Focused tests passed 4/4. The pinned .NET 10 Host build and headless Chronicle invocation passed with Location return and clean scratch release. Candidate-bound logs and the Host inventory are retained under protected custody.
- Lab independent review remains pending. This is ID-level resolution only; historical coordinates and labels are unavailable. Native manual acceptance remains unqualified.

## History 2 two cut replay design

- Private replay design binds the accepted candidate and 4/4 tests. It moves the actor after the Day 1 event, advances the same run, and verifies the retained event still opens its original recorded Location and returns to the same cut.
- Lab review and fresh Release authorization are pending. Accepted tests were not repeated. New execution remains NOT_RUN.

## Producer paired acceptance preparation

- The independently verified diagnostic Start/Stop PASS is retained. The protected plan binds the exact diagnostic Core and Atlas candidates, source blobs and receipts.
- Static inspection confirms the producer copies City population and revision from each City owner and checks the required P12-D aggregate witness before exposing rows. Actual Advance and same-owner linked-City return remain unverified.
- The proposed capture includes Start/Advance response bytes and digests, matching world/run/cut and City witnesses, paused linked-City return, Stop and process reap, and legacy unavailable display. Release must authorize the exact route before launch. The production pin remains unchanged.
- An isolated diagnostic successor implements an opt-in two-cut witness and binds a sanitized stderr attestation to each exact response digest. Review found retained diagnostic references after disposal; the corrected successor clears them on the owner thread. Architecture source review PASS confirms that disposal correction and unchanged diagnostic separation. Runtime continuity remains unverified. No Host launch occurred. Manual acceptance remains unqualified.

## History 2 same-run two-cut candidate

- Earlier source-only review accepted the two-cut design, but the latest local fixture successor is not an exact bound candidate and remains uncommitted. It now seeds JORGE's TravelPlan, matching admitted Travel action slot, and decision record before the owner census so the target event actor and moving actor are the same.
- The latest focused diagnostic invocation executed five Chronicle cases: 1 passed and 4 failed. Directed capture still returned `SourceEvidenceUnavailable`; no Host qualification ran. This result is diagnostic only: the available local runtime was .NET 8.0.28, while the authorized .NET 8.0.34 runtime was absent. The invocation also omitted the repository-required process-scoped `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` setting. Its failed TRX remains in authorized local custody.
- The retained-row rejection diagnostic now reports the individual bounded checks (day, row count, actor, origin, occurrence day, event kind, and resolved decision) without exposing runtime identifiers or relaxing any predicate. It has not been executed. No further test command will run until the exact SDK/runtime route and candidate binding are verified; a Host run remains gated on all five focused cases passing.
- Earlier 3/3 and 4/4 focused results and the .NET 10 Host result belong to prior History 2 candidates. They do not qualify the current two-cut worktree. Architecture review, current exact-tip binding, and fresh Release execution authorization remain pending.
