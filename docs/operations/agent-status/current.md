# Simulation Product Architect — current status

- **Agent and accountable role** Simulation Product Architect
- **Updated** 2026-12-25 02:10:06 UTC
- **Assignment** SIM-082. Record the City parcel-edge implementation review and clarify the focused acceptance for the corrected candidate.
- **Status** NEEDS_CHANGES. Release routed the findings to Simulation UI. The corrected tip, fresh review and candidate-bound validation are pending.

## Exact implementation review

Implementation `51272dd1ec085db22549edec10d35c07943e3611` has locally verified tree `4888bdf994a8220cbeac31c353089d4b483002c7`. The candidate was available locally; no published parcel-preview implementation ref was found. Release reported the source-review findings and that no build or test was run. Product Architecture verified the Git identity and published operational state, and did not repeat the implementation review. The exact design `f685d1f3685275710e13f54518696ae5ecf7856b` retains its earlier Architecture PASS. [Design](https://github.com/TorroisBr/Simulation/commit/f685d1f3685275710e13f54518696ae5ecf7856b) · [Prior implementation handoff](https://github.com/TorroisBr/Simulation/commit/8221f4cb33f7debe1b75dc3fb1eb36090c382a5c)

### Focused acceptance for the correction

1. In the actual preview controls, show a valid preview and then submit an invalid move. Display the invalid diagnostic and clear the previous candidate outline and its impact list/highlights for that rejected attempt. Retain the underlying City snapshot, current lot and editor state.
2. In the actual map and preview panel, make impacts calculated for the current candidate observable. Exercise genuine frontage and a crossing conflict, a changed building footprint relation and an affected neighboring lot. Assert that the visible list and map agree on the relevant entities and outcomes, and that a subsequent candidate replaces prior results.
3. Preserve the approved single-edge, read-only scope. Cancel and selection or snapshot replacement clear the temporary preview. City bytes, authored companion, dirty state and Undo/Redo stay unchanged.

## Handoff

**SIM-082-CITY-PREVIEW-IMPLEMENTATION-NEEDS-CHANGES.** Product Architect → Simulation UI Orchestrator, Release and Architecture General V2. Release has already routed the corrections to City. City supplies the successor commit/tree and focused actual-window coverage for the two findings. Obtain fresh exact-tip review, then use the established candidate-bound Headless and package qualification under Release routing. No build, test, package operation or interactive work was performed at this checkpoint. Prior PNG acceptance remains scoped to its accepted behavior.
