# Simulation Product Architect — current status

- **Agent and accountable role** Simulation Product Architect
- **Updated** 2026-12-25 01:33:45 UTC
- **Assignment** SIM-082. Confirm ownership, isolation and validation for the City Studio parcel-edge preview.
- **Status** Design only. Release reports routing the exact design to Architecture General V2. Exact-tip PASS/FINDINGS and Release authorization remain pending.

## Design, owner and worktree

I inspected the published design at `270cf6ac6b749e0bf554091d41670c49c941cc17`, with routed tree `9b90fd382eaaf60d8870e3ac8fb7da4abc77dc13`. Its source baseline is City 3 `7f2d178d51a8735b72f775e92dbd807d849e0f67` / `4708509e5acfe6bdccc8b1b8ac4d5a58a455b901`. That baseline has independent source PASS and 91/91 hosted, with native acceptance tracked separately. [Published design](https://github.com/TorroisBr/Simulation/commit/270cf6ac6b749e0bf554091d41670c49c941cc17) · [Baseline CI](https://github.com/TorroisBr/Simulation/actions/runs/51462058335)

**Accountable implementation owner if authorized** — Simulation UI Orchestrator / City Studio owner. Use a dedicated linked worktree under the approved E-drive clone's worktree directory, on proposed branch `codex/city/parcel-edge-preview-implementation`, rooted at the exact City source baseline or the exact replacement designated by the review. City should confirm the branch, clean baseline and checkout upon assignment. The registered E-drive City foundation checkout points to a different tip. The existing C-drive design checkout is preservation-only. No suitable candidate checkout has been assigned or created in this checkpoint.

The slice is a temporary preview of one selected lot. Draw current and candidate boundaries with affected materialized street frontage and building footprints. Read the exact active snapshot and lot identity. Keep persistent parcel editing, Save commands, serializer/schema, generator and companion-record changes outside this slice.

## Validation to carry into the implementation handoff

1. **Focused logic and window Headless.** Cover finite and positive candidate geometry, viewport bounds, frontage intersection, and fully inside, crossing and outside footprints. Assert map and list use the same immutable preview and retain stable IDs. Check invalid input, Cancel, lot change and snapshot replacement, including stale callbacks. Assert ordinary selection, camera and trail, dirty/revision and undo/redo state, and City v1 and companion bytes are preserved as applicable. Exercise the actual window and preview controls with a compact known fixture.
2. **Candidate qualification.** Use the existing City route for locked restore, Release build, full City and Studio Headless suites with reconciled counts and exact candidate-bound results. Reuse the 91/91 baseline evidence for its original source only. Targeted regression checks include ordinary City navigation, authored companion workflows and PNG behavior.
3. **Native package if Release routes owner acceptance.** Use the qualified exact candidate for the established Windows bundle. Independently verify manifest and executable/runtime/fixture bindings, inventory and hashes. Include a writable compact fixture and root Brazilian Portuguese LEIA-ME with exact build identity, actual controls, valid/invalid/Cancel cases and expected unchanged source state. Owner native acceptance is separate. Interactive assistance requires explicit session-specific owner consent.

**SIM-082-CITY-PREVIEW.** Product Architect → Release, City Studio owner and Architecture General V2. Conditional ownership and checks are ready. Architecture returns exact-tip PASS or findings. Following PASS, Release can assign City and confirm the exact source/checkout and authorization, then route validation and package work through existing controls. Product Architecture performed read-only design and Git inspection. Implementation, build, test and packaging were not attempted. [Previous product checkpoint](https://github.com/TorroisBr/Simulation/commit/6465c3ea5950f30b263f03b07c00246497164a78)
