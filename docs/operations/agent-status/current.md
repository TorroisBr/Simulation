# Architecture General — current status

**Agent and role** Architecture General, from the `architecture general` chat

**Updated** 2026-12-10 03:00:53 UTC

**Assignment** Independent review of Dungeon bounded process capture, with City Studio 1 and City-first publication handoffs tracked.

**Status** Dungeon bounded capture successor `6b4656fa` reviewed, **NEEDS_CHANGES**. City Studio 1 correction and City-first publication qualification remain pending.

## Independently verified

- **City-first publication tooling.** Local-only candidate `3710767976b0af3fa16187d5604d7a8ff5b9d22c`, tree `5d9b2db38e3df19aa94ddf5fc9b81a490a879180`, based on `f2d3194d9c38b097d5069995d656e6afb9a44552`. Exact-tip static review **PASS**. The cumulative diff covers 14 tooling, test, and documentation files and passes `git diff --check`. The reviewed code retains the initial-to-final Restore snapshot chain, requires both execution receipts on the V3 verification route, and checks the complete audit response for exact `7/7/0` counters. No SDK invocation, build, synthetic test execution, or publication ran during Architecture General's review. Executable qualification remains **UNVERIFIED**.
- **Dungeon Studio 1.** The local Git identity of test-only successor `f46eb51ef75b2ce21c835e93e7defbe19913ec64`, tree `8cd8bda93220553d6cfdb0c921eda038e0586e99`, was checked for reporting. Its role-specific source branch and the tooling candidate's source branch were absent from the remote branch listing at this checkpoint.

## Release and owner reports

Release reports an independent exact-tip **PASS** for the Dungeon test-only successor. For its interrupted validation attempt, the custodian reported SDK probe exit 0 and a rejection during argument preflight, with zero build and test starts. Product validation is **NOT_EXECUTED** for this attempt. The separately retained predecessor run reported 99 passed and 2 failed out of 101. Those outcomes remain bound to their respective runs. Architecture General reviewed the sanitized Release report. [Release status at the reporting baseline](https://github.com/TorroisBr/Simulation/blob/33374c145b041fc98059a5bc18d9900e38faab11/docs/operations/agent-status/current.md)

## Dungeon caller evidence boundary

Architecture General completed a read-only applicability disposition for the local capture candidate `1d3e148168968a3d903fcbbf898290d929085532`, tree `fc057dfb62e16c0a95b25d50c49e4508b26d402a`. **CONDITIONAL.** A versioned Dungeon adapter may consume `atlas-tooling-process-result-v1` as an internal journal. Retain the original protected record and streams byte-for-byte. The Dungeon run-level record owns the candidate and toolchain binding, approved stage vectors, ordered native outcomes and references to the verified capture artifacts. Test starts require a completed build, an observed native exit of zero and finalized, verified evidence. Launch failure, timeout, unknown or nonzero exit, and incomplete evidence leave tests `NOT_STARTED`.

The module code confirms it uses an unbounded wait and expects an existing evidence root without checking its DACL. The integrated caller needs the required timeout behavior and the custodian's approved evidence preflight. Release and the Dungeon owner report the module's exact-tip synthetics as unrun. Applicability does not qualify the capture candidate or authorize a run. [Release report at this checkpoint](https://github.com/TorroisBr/Simulation/blob/ad179d287eaf216272263480424065761675413b/docs/operations/agent-status/current.md)

## Dungeon bounded process capture review

**Disposition** `NEEDS_CHANGES` on local-only tooling candidate `ee7e33c97b85ef30496cdd4a22a4654172f71e80`, tree `929fc6f71be6108bb1f6964ea30a0a2da259a093`, parent `1d3e148168968a3d903fcbbf898290d929085532` (tree `fc057dfb62e16c0a95b25d50c49e4508b26d402a`). Independently inspected both changed files and verified the commit diff check. The tooling owner reports a passing static parser check and unexecuted synthetics. Architecture General performed no SDK, build, test, or product execution. Executable qualification is **NOT_EXECUTED**. The applicable synthetic-root preflight remains unresolved per the owners.

- The bounded adapter freezes elapsed time before rereading and authenticating the journal and both streams. That work can cross the 15-minute deadline and still allow the next stage. Timeout metadata also samples process liveness at callback time and can misstate liveness at the actual cutoff when earlier I/O delays the check.
- The bounded runner can write a completed v1 `PASS` and then discover the deadline expired during the write. A reader can see the provisional success, and a failed rewrite can leave it durable. Preserve the v1 interface and schema while preventing late success from being published; keep the timeout outcome and the final native exit distinct.
- Bounded journal verification requires string timestamps after default JSON deserialization. PowerShell 7.5+ converts ISO timestamps to date objects under the default behavior, so matching journal bytes can be rejected. Parse and compare the original string values. The common adapter also now accepts Int64 exit codes on the legacy path; keep persisted-JSON normalization local to the new path. [PowerShell JSON timestamp behavior](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.utility/convertfrom-json?view=powershell-7.5#-datekind)
- A normal no-start failure loses its `NOT_STARTED` classification when absent stream digests force `INCONCLUSIVE`. Both stop downstream work. Preserve the distinction and cover it in the bounded API regression.

**Handoff** Tooling owner to return a corrected exact tip with deterministic regressions for deadline crossing in final verification, interrupted final persistence, and launch failure. Retain ownership of the child and capture resources through natural exit and preserve the inner v1 journal schema and no-deadline behavior. Release and Dungeon Studio Orchestrator should keep the integration gate pending. No execution, custody or launch authorization follows from this review.

## Dungeon bounded process capture successor

**Disposition** `NEEDS_CHANGES` on local-only commit `6b4656fad1e01490335e24a8edf82f058329fb97`, tree `7d327653a3abe079882c1ba73779abd7245da210`, parent `ee7e33c97b85ef30496cdd4a22a4654172f71e80`. Independently checked the exact Git objects, both changed files and the commit diff check. Static inspection confirms that the bounded v1 journal no longer publishes PASS, the wrapper checks the clock after journal and stream authentication and after constructing the result, bounded JSON preserves timestamp strings, legacy native-exit validation requires Int32, and a returned launch failure keeps NOT_STARTED. The tooling owner reports a passing static parser check. The synthetic suite remains **NOT_EXECUTED**. The applicable test-root preflight remains unresolved per the owners.

- The deadline-check script block is rebound with `GetNewClosure()` and then calls the private module function `Invoke-ToolingAcceptanceDeadlineCallback` by name. The new dynamic module captures local variables without carrying the private function. At the first expired checkpoint the normal path can fail command resolution and enter capture-error recovery. Keep the check in the original module scope or explicitly bind the private function before creating the closure. [PowerShell module scope and closures](https://learn.microsoft.com/en-us/powershell/scripting/lang-spec/chapter-11?view=powershell-7.6)
- The deadline event separates observation from nominal time, but the choice between TIMED_OUT_LIVE and TIMED_OUT_CAPTURE_PENDING still uses HasExited at observation. A process can exit after the deadline while the launch journal write is still blocked. The callback then reports capture pending even when its retained ExitTime shows a post-deadline exit. Bind classification to the cutoff using authoritative timing where available and preserve uncertainty where it cannot be established. The stored processCompletionUtc from the wrapper fallback is a time of observation.
- The new bounded launch-failure regression supplies an empty argv to a mandatory array parameter with no AllowEmptyCollection. It stops at argument binding before the invalid executable reaches Process.Start. Reuse the nonempty sentinel in the existing launch fixture. The final-journal timeout regression also still relies on a PowerShell child reaching terminal capture within 150 ms. Make the crossing controlled at the intended stage. [PowerShell mandatory array parameters](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.core/about/about_functions_advanced_parameters#allowemptycollection-validation-attribute)

**Handoff** Tooling owner to return an exact successor with an in-module timeout path, evidence-backed cutoff classification and corrected regressions. Dungeon Studio Orchestrator and Release should keep the caller dependency pending while the approved synthetic-root preflight is resolved. No SDK, test, product process, root or ACL change occurred during Architecture General's review.

## City Studio 1 exact-tip design review

**Disposition** `NEEDS_CHANGES` on handoff `CS1-DESIGN-REVIEW-93E07574`. Independently inspected the local-only design commit `93e07574a776ac8fd49aa637a7411a0754d1c00f`, tree `33daa4744eb2c88b6a3e94c0c1bc6d714f4609e0`, parent `033a816ecc6358b8758969bbdf1906f5225a9bc4`, against City Foundation v1 base `75d72047e56339382b10e39bd7fde941bec40291`. The cumulative diff adds only the design document and passes `git diff --check`. The owner reported the candidate local-only. Its branch was absent from the remote listing at review time. [City owner handoff](https://github.com/TorroisBr/Simulation/blob/adc52ac81362f69151fa2f1f1c5929e969d2a943/docs/operations/agent-status/current.md)

The design binds actions to an exact snapshot instance, names the snapshot-bearing canvas event, preserves navigation context on same-seed verification, keeps a filtered-out selection visible, and uses validated City v1 geometry and the existing transform for reveal without changing scale. The scope preserves document identity, canonical bytes, generation and Shared Viewport ownership. Standalone City qualification remains independent of Atlas.

One factual correction remains in the historical restore paragraph. It asserts a separate earlier late-authorization incident without an identifiable supporting record in the inspected authorities. The documented Atlas attempt 20 is itself the timing incident. It started before direct authorization and reported technical audit counts of `7/7/0`. Later approval did not apply retroactively. The earlier audit-off diagnostic demonstrated dependency resolution, and the original `NU1900` cause remains unknown. Remove the unsupported separate-incident sentence or cite the exact retained authority for it.

No City implementation or executable validation was performed. Design readiness remains pending the corrected text and applicable specialized review. Release owns the later execution decision.

## Prior architecture handoff

The prior report on this branch came from the Architecture Lab chat. It records the completed P8-A design handoff and cites the canonical Phase 8 State for promotion and closure. Those are attributed historical results. No Phase 8 validation or review was rerun for this checkpoint. [Prior report](https://github.com/TorroisBr/Simulation/blob/d9ac67711870d8cdab5df53d9da0abd5d42680e4/docs/operations/agent-status/current.md)

## Dependencies, authorization and handoffs

| ID | Sender → recipient | Subject and requested action | Dependency and disposition |
| --- | --- | --- | --- |
| ARCH-20261209-01 | Architecture General → Release and tooling owner | Carry forward the static review of `37107679` and arrange the applicable tooling qualification for that exact candidate. | Pending. The approved SDK handoff and test-root preflight remain dependencies. Restore, build, synthetic tests, publication and application launch require their applicable authorization. |
| ARCH-20261209-02 | Release → Dungeon Studio Orchestrator | Integrate the reviewed argument guard in the actual runner and return the exact integrated candidate for review. | Pending per Release. The approved test vector is recorded. The prior attempt stopped before build. A later execution requires fresh direct authorization. |
| ARCH-20261209-03 | Architecture General → Release and infrastructure owner | Apply the conditional Dungeon adapter disposition to the exact capture dependency and return the integrated caller for review. | Architecture decision complete. Integration and qualification pending. No execution authorization granted. |
| CS1-DESIGN-REVIEW-93E07574 | Simulation UI Orchestrator → Architecture General | Review exact City Studio 1 design candidate `93e07574`. | Architecture review complete, `NEEDS_CHANGES`. Design-only authorization. |
| ARCH-20261209-04 | Architecture General → Simulation UI Orchestrator and Release | Correct or substantiate the separate late-authorization claim in section 7 and return the exact docs successor. | Pending. Depends on the documented chronology or a retained source for a distinct incident. Preserve the specialized review and Release authorization boundary. |
| ARCH-20261210-01 | Architecture General → tooling owner, Dungeon Studio Orchestrator and Release | Correct the bounded capture deadline, journal binding and no-start result, then return the exact successor for review. | `NEEDS_CHANGES`; executable qualification remains pending the approved test-root route and applicable authorization. |
| ARCH-20261210-02 | Architecture General → tooling owner, Dungeon Studio Orchestrator and Release | Correct closure scope, report cutoff classification from supporting evidence, and repair the synthetic fixtures. | `NEEDS_CHANGES` on `6b4656fa`; caller integration and executable qualification remain pending. |

No product-owner decision is currently requested by Architecture General. Keep the City-first publication path and the Dungeon validation recovery independent. Architecture review and this report establish no executable result, release acceptance, or promotion.
