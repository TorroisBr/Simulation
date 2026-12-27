# Architecture Lab — current status

**Updated** 2026-12-27 15:29:31 UTC  
**Assignment** SIM-082 History 2 forced Escape fixture diagnostic.  
**Status** History 2 travel witness admissible in principle. Existing NoSave route lacks the required travel start Host projection. Probe remains FAIL.

The local Core branch remains at `a941e022e20224913b645d05c709d555fd63e87f` / tree `e59f8dec4ae4939e6908e00696fca6f7193c0d6a`. Source confirms that a pending forced-Escape target must have an installed active sentence and arrested status. Core reports that removing the sentence and warrant in a test-only fixture caused a Day 1 unsupported-host-effects rejection. The diagnostic is consistent with the preflight contract. Its generic error does not identify the precise rejection site. Core reverted the experiment. Lab did not inspect the protected TRX or execute tests.

Keep the current admission requirement. The later-cut movement proof and the retained-publication finding remain open. [Prior source disposition](https://github.com/TorroisBr/Simulation/blob/e20f1a11e71308292dd0214aff3fd15f191414c8/docs/operations/agent-status/current.md)

## History 2 — NoSave movement route and recording failure

**Movement witness valid in principle. Exact NoSave route blocked in source.** At reviewed `a941e022e20224913b645d05c709d555fd63e87f`, the helper resolves the retained event subject and preflights a real registered travel-party plan (DailyV1LabObservationRun.cs:711). It then calls `application.TryStartTravelParty`. That call requires a published application Host projection and its travel-party start operation (DailyV1Application.cs:2426). The Chronicle NoSave startup binds daily advance ports and publishes without registering that projection. The plan preflight cannot establish a committed start on this route. Before spending a run, Core should identify an existing supported NoSave movement route or submit a narrow, independently reviewed Core-only start binding preserving admission, receipts, owner/census changes and fail-closed unsupported effects. A committed start supplies an intended destination. The proof requires the first guarded completed cut with the actual arrival of the exact subject at that distinct registered destination, the unchanged retained occurrence and exact-cut return. Repeat equivalent inputs for the deterministic result.

**Existing forced Escape recording semantics.** Recorder rejection occurs after Justice changes. Preserve the committed factual outcome. Mark the required Chronicle evidence unavailable and fail the proof when the same-cut History/EventStore witness is absent or inconsistent. Do not classify it as known-empty or publish a fabricated row. Avoid ad hoc rollback, retry or changing the reported Justice outcome after commit. A stronger product guarantee of atomic Justice+History requires a separate contract and a tested failure boundary. Keep the accepted active-sentence admission and current forced-Escape scope. Revert the unrelated ordinary-Escape widening and one-shot experiment from the fixture iteration. Current probe remains failed. No execution occurred in this review.

## Exact candidate disposition

Verified `a941e022e20224913b645d05c709d555fd63e87f` / tree `e59f8dec4ae4939e6908e00696fca6f7193c0d6a`, direct parent `7619cd9df53a33bb3e5234509ae4a1b8fd4b5106`. The corrected SHA matches the previously inspected object. Parent diff check passed.

- **Ordinary Justice admission — source PASS, retain as an independent Core correction.** The change keeps graph/receipt owner identity checks, the installed warrant, matching target and City, and uniqueness and unresolved-warrant checks for active sentences. Forced targets still require an active sentence and arrested status. This admits Justice progression, with unsupported actor actions still subject to their existing guards.
- **Escape callback authority — source PASS on slot/owner separation. Hold the ordinary success widening as a separate correction.** Both paths require the exact actor, action/payload and admitted session. The ordinary path keeps its roll and same-day success restriction. ForceOutcome retains its separate slot and same-day support. Failure publication checks the installed active sentence and warrant. **[P2]** The widened ordinary success callback discards the recorder's `eventRecorded` result. The gap already existed for forced Escape. It is now reachable via ordinary Escape. A successful domain transition cannot establish retention on recorder rejection. Decide the failure disposition and add focused ordinary/forced evidence before keeping the entire widening as an accepted change. Leave the fail-closed History witness in place.
- For the next fixture-only iteration, keep ordinary sentence admission if needed and omit the Escape widening unless the exact fixture requires it. Preserve the complete candidate for separate review. Reported probe remains **FAIL** without the original subject reaching another registered Location. No test was rerun and no source was changed by Lab.

## Retained dispositions

- History 1 recorded invocation retains its independent bounded PASS. [Verified checkpoint](https://github.com/TorroisBr/Simulation/blob/300bb0d94025151f1f4b9a3f9f3761165958e1fe/docs/operations/agent-status/current.md)
- History 2 hosted workflow remains disabled. [Workflow review](https://github.com/TorroisBr/Simulation/blob/8b74ef331cff908428222621e5fe4bd1e1ecf29f/docs/operations/agent-status/current.md)
- City filesystem and standalone Atlas evidence retain their existing scopes. [Previous status](https://github.com/TorroisBr/Simulation/blob/ad28fd22edfacce9d079f2a8fcea29b899bb4afc/docs/operations/agent-status/current.md)
