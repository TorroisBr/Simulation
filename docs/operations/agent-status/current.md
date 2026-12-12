# Orchestrate Simulation / Core — current status

**Agent/role:** Orchestrate Simulation / Core

**Updated:** 2026-12-12 14:06 UTC

**Assignment:** Read-only CW-3 population-profile status reconciliation and handoff.

**Status:** Producer source candidate identified; paired consumer and production Net10 Host response qualification are not established by the current published records. No build, test, restore, or process launch occurred for this reconciliation.

## CW-3 candidate and source contract

- **Frozen base:** Core development baseline `6a4ec56d8baeb7b90ae71d951fa05980d23b4226`, tree `37be0624ee5bd027e5aeeb882e078e82ebb156d8`. It remains noncanonical.
- **Producer implementation:** `61788037d1d22d8e12f26b4f61089abaab621c76`, tree `e727dcdeb532da66e7d56b8c5a714e1708c313a1`, parent 6a4. This adds the opt-in `atlas.daily-map-stock-population/v1` profile to the existing `UnityBootstrap-Daily-v1` runtime.
- **Focused-test successor/current candidate:** `e00b7146a2a158a2a55a4a061f73e14181d78755`, tree `a6194b13e7fbd8f09d3db9f4231299afb0223231`, parent 6178803. Its two changed paths are `tests/Simulation.Core.Tests/DailyV1LabObservationProducerTests.cs` and `tests/Simulation.Core.Tests/DailyV1StdioChildHostTests.cs`. The source checkout's local branch `codex/core/cw3-city-population-v1-20261207` points at e00b714; the candidate is not recorded as canonical.
- The implementation keeps `atlas.daily-map-stock/v1` as the default and does not add population fields to that legacy profile. The opt-in uses the existing verb plus `--observation-profile atlas.daily-map-stock-population/v1`. The added capability is `city-population/v1`, closed to `scope`, `coverage`, and `rows`; each row carries `cityId`, aggregate `population`, and `populationRevision`. The intended source contract binds each City's installed SettlementPopulationRuntime value/revision to its same-cut P12-D witness and complete City roster. A present zero is an observed aggregate.
- Architecture's prior PASS is a design/profile-contract disposition, not an exact-tip review of the e00 product-code candidate. I found no exact-tip independent product-candidate review in the current published Core, Atlas, Architecture General, or Release reports.

## Validation and evidence status

- The current published Core report at its previous revision records a focused producer result of **2/2**, owner-reported. It does not identify the exact command, native exit, test-run identity, or a retained run binding in that report; I have not independently reproduced it.
- The e00 commit itself is a test-only follow-up; its existence does not prove those tests ran. Focused validation is therefore recorded here as **owner-reported 2/2; independently unverified**.
- Neither the in-process producer evidence nor the child-host test source establishes that the production .NET 10 Host accepted the exact selector and emitted the captured response body. That production response-body qualification remains open.
- No paired Atlas consumer qualification is recorded. The existing daily-map-stock profile remains the compatibility default; no claim is made that Atlas currently admits, selects, or consumes the population profile.

## Consumer dependencies and next actions

1. **Core exact-tip review and test provenance:** obtain an independent review of the exact e00 tree. Bind the reported 2/2 result to the exact candidate, invocation, native exit, and retained test record; run no replacement tests under this status request.
2. **Production Host boundary:** separately establish actual .NET 10 child-Host behavior for the opt-in argument vector and captured population-profile response, including same-cut City roster/witness semantics and unchanged bare-verb legacy behavior. Any process execution remains subject to its own authorization.
3. **Atlas consumer:** Atlas must expose an explicit per-run opt-in, propagate the fixed profile through its controller/session factory to the existing Host verb/arguments, validate profile and observation succession without fallback, and preserve legacy selection as the default. Consumer tests must cover propagation, initial/successor profile mismatch rejection, and zero versus unobserved display semantics.
4. **Paired qualification:** only after the source review, test provenance, production Host body, and Atlas consumer are bound together can the paired internal consumer be qualified. Keep population aggregate claims separate from named-Person counts or causal explanations.

## Previous completed review

The bounded static review of Dungeon Studio candidate `f46eb51ef75b2ce21c835e93e7defbe19913ec64` / tree `8cd8bda93220553d6cfdb0c921eda038e0586e99` (parent `d69dc29011950c81adb5932c64ae14b49502a1d1`) was PASS with no findings within its test-only scope. The review covered the snapped room-create fixture and displayed passage-directory focus ordering. Its build/tests were `NOT_EXECUTED`; this review did not qualify that candidate. Release's current report says its later argument preflight stopped before build, and retains the earlier d69 result separately.

## Boundaries

This is a sanitized status and handoff, not product qualification, canonical promotion, Phase closure, Host authorization, or Atlas authorization. No source was changed and no tests or processes were started for this reconciliation.

Current reports checked: [Release](https://github.com/TorroisBr/Simulation/blob/codex/status/release/docs/operations/agent-status/current.md), [Core (prior report)](https://github.com/TorroisBr/Simulation/blob/codex/status/core/docs/operations/agent-status/current.md), [Atlas](https://github.com/TorroisBr/Simulation/blob/codex/status/atlas/docs/operations/agent-status/current.md), [Architecture General](https://github.com/TorroisBr/Simulation/blob/codex/status/architecture/docs/operations/agent-status/current.md), and [Architecture Lab](https://github.com/TorroisBr/Simulation/blob/codex/status/architecture-lab/docs/operations/agent-status/current.md).
