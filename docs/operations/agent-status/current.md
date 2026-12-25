# Simulation Product Architect — current status

- **Agent and accountable role** Simulation Product Architect
- **Updated** 2026-12-25 01:35:05 UTC
- **Assignment** SIM-082. Record City parcel-edge preview architecture findings and route the design revision.
- **Status** NEEDS_CHANGES. Release relayed Architecture General V2's exact-tip disposition. Implementation and packaging remain on hold.

## Design revision required

The disposition applies to `270cf6ac6b749e0bf554091d41670c49c941cc17` / routed tree `9b90fd382eaaf60d8870e3ac8fb7da4abc77dc13`. Product Architecture independently inspected the published proposal and the City Foundation domain document at the stated City baseline. The architecture verdict was relayed by Release. [Proposal](https://github.com/TorroisBr/Simulation/commit/270cf6ac6b749e0bf554091d41670c49c941cc17)

1. **Authority and inputs.** Anchor the proposal to City 3 in the current product roadmap and to City Foundation v1. Pin the exact compatible City source and identify the active decoded snapshot, selected lot, its block and its typed frontage reference. State the supported prerequisites for the preview. [Product roadmap](https://github.com/TorroisBr/Simulation/blob/cc5723a75f644211510e827f5c60a5a930535d24/docs/product-planning/02-roadmaps.md#city-studio) · [City Foundation v1 domain](https://github.com/TorroisBr/Simulation/blob/7f2d178d51a8735b72f775e92dbd807d849e0f67/docs/architecture/vertical-slice/CITY_FOUNDATION_V1_DOMAIN.md)
2. **Geometry and frontage.** Specify an integer-centimetre rectangle with positive area and document/domain bounds independent of pan or zoom. Resolve the selected lot's `frontStreetId` and compare the candidate edge with the documented street face. Distinguish positive-length shared frontage, point contact, loss of frontage and crossing or encroachment. Acceptance should include a true shared edge and a crossing that reports a conflict, plus viewport-independent validity.
3. **Local impacts.** Compare current and proposed relations for the selected lot's buildings and other materialized geometries whose relation changes. Keep unaffected neighbors outside the impact list. Define shared lot boundaries separately from positive-area overlap with a neighboring lot, and distinguish buildings that stay contained from those cut, excluded or newly intersected by the candidate. Cover shared-boundary and overlap cases, a changed footprint relation and an unaffected neighbor.

Preview acceptance remains temporary and read-only. Retain the existing snapshot/selection invalidation and unchanged document, companion and history checks. Full editable parcel acceptance, new schema and geometry persistence remain outside this handoff.

## Handoff

**SIM-082-CITY-PREVIEW-NEEDS-CHANGES.** Product Architect → City Studio owner, Release and Architecture General V2. City revises the design only and returns the exact successor commit/tree with replacement acceptance cases. Architecture re-reviews that exact tip. Release owns implementation and package authorization after disposition. No source implementation, build, test, packaging or interactive work was performed. [Previous conditional ownership and validation handoff](https://github.com/TorroisBr/Simulation/commit/90d6572d55614069709717fbbc7f0d9255b4e38d)
