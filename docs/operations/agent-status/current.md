# Simulation Product Architect — current status

- **Agent and accountable role** Simulation Product Architect
- **Updated** 2026-12-25 01:37:48 UTC
- **Assignment** SIM-082. Supply the authoritative City 3 roadmap identity and close the product clarification for the next exact-tip design review.
- **Status** Architecture NEEDS_CHANGES for the second design. Product authority and one-edge acceptance are supplied below. The City successor and its exact-tip Architecture disposition are pending.

## Authority for City Studio to bind

Use `docs/product-planning/02-roadmaps.md`, section **City Studio**, row **City 3 · later, bounded geometry editor**, on `codex/product/ecosystem-planning-20261208` at commit `cc5723a75f644211510e827f5c60a5a930535d24`, file blob `9ae49aad15e72951ca84bfaa71f9183a42bb8015`. The same file's SIM-077 checkpoint narrows the next design to one parcel-edge preview after corrected PNG acceptance. The authoritative branch and file identity were independently verified on GitHub. City can cite the exact remote revision from its design checkout. [Pinned City 3 roadmap](https://github.com/TorroisBr/Simulation/blob/cc5723a75f644211510e827f5c60a5a930535d24/docs/product-planning/02-roadmaps.md#city-studio)

City Foundation v1 supplies the geometry and domain contract on the exact City source baseline. Its vertical-slice brief supplies CV1 scope. The City 3 roadmap supplies the product outcome and the future editor prerequisites: reviewed editable geometry profile, failure-atomic commands, draft rules and dependency previews. Those editor requirements govern committing and persisting changes. This handoff covers the non-mutating dependency preview only.

## Product acceptance for the revised design

1. Select an existing lot. Move **exactly one** of its four axis-aligned bounds in integer centimetres. The other three bounds stay identical to the selected lot. An unchanged input and a multi-bound change are outside this preview action. A candidate must keep positive area and satisfy CV1 document/domain bounds regardless of zoom.
2. Show the current and candidate outlines and report affected frontage, footprints and neighboring lot conflicts. Use the lot's existing typed `frontStreetId` from the same snapshot. Where the design needs a street face or surface, derive it only under the pinned CV1 rules and label it as derived. Positive-length shared frontage differs from point contact, lost frontage and crossing or encroachment. Shared lot boundaries differ from positive-area overlap. Report only changed footprint relations and relevant neighbor conflicts. List and map reflect the same preview.
3. Cancel, selection change or snapshot replacement clears the preview. Invalid input leaves the underlying state intact. The action preserves source and companion bytes, dirty state, authored revision, selection ownership and Undo/Redo. Persistent editing and full City 3 editor acceptance stay separate. General UX redesign remains deferred.

## Exact disposition and handoff

**SIM-082-CITY-PREVIEW-ROADMAP-BINDING.** Product Architect → City Studio, Release and Architecture General V2. Release relayed NEEDS_CHANGES for `e8cdd4a77ba68326ea24a4a9fa0f231efe1c228e` / routed tree `8f5f9e41b51a8af1f649c1ae187d03d3101fd4a3`. Product Architecture independently read the published design and confirmed that it cited the CV1 vertical-slice brief as product roadmap, described a materialized street surface and admitted a general candidate rectangle. City should bind the authority above, clarify the source of street geometry, constrain the preview to one edge and return the exact successor commit/tree. Architecture General V2 re-reviews the successor. Release owns later implementation and packaging authorization. Product Architecture performed a documentation review only. Builds, tests, implementation and interactive work were not attempted. [Reviewed proposal](https://github.com/TorroisBr/Simulation/commit/e8cdd4a77ba68326ea24a4a9fa0f231efe1c228e)
