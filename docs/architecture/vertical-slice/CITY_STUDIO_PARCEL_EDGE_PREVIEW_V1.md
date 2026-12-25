# City Studio parcel-edge preview v1

Status: design proposal for exact-tip Architecture review. Preview only. Persistent editing and editor acceptance are separate checkpoints.

## Authorities

Product roadmap: ProductPlanning `docs/product-planning/02-roadmaps.md`, City Studio section, commit `cc5723a75f644211510e827f5c60a5a930535d24`, blob `9ae49aad15e72951ca84bfaa71f9183a42bb8015`.
CV1 scope baseline: `docs/architecture/vertical-slice/VERTICAL_SLICE_V1_CITY_FOUNDATION.md` at accepted City source baseline `7f2d178d51a8735b72f775e92dbd807d849e0f67` / tree `4708509e5acfe6bdccc8b1b8ac4d5a58a455b901`.
Domain contract: `docs/architecture/vertical-slice/CITY_FOUNDATION_V1_DOMAIN.md`, blob `af34cd80d8c5898165497873bcd6faeba231d0a5`.
The phase roadmap `docs/ROADMAP.md` is not used as City product scope.

## Preview contract

The user selects one existing lot and moves exactly one of its four edges to an integer-centimetre coordinate. The other three bounds are preserved. Reject invalid extents and candidates outside City document/domain bounds. Viewport visibility and zoom do not determine validity.

The preview is an immutable, ephemeral value bound to the exact active CitySnapshot instance and selected typed lot reference. It does not mutate City v1, companion data, authored revisions, save state, Undo/Redo, or canonical bytes. Snapshot replacement, lot change, or cancellation discards it.

## Typed geometry relations

Use typed lot and street references from the same snapshot. Use the selected lot's existing typed `frontStreetId` and pinned CV1 street/lot rules to classify frontage and crossing. Do not add an authoritative frontage reference or materialized street-surface field. Shared frontage follows the existing front street relation and CV1 boundary rules. Report a candidate crossing of the front street separately as a conflict, not as frontage. Point contact alone is not frontage.

## Affected buildings and neighbors

Evaluate existing building footprints only when their geometric relationship to the selected lot changes between its current rectangle and the candidate rectangle. List the typed building reference and classify current/candidate relation as contained, intersecting, or outside. A building wholly outside both rectangles is unaffected.

Compare existing neighboring lots only for overlap involving the selected lot. Positive-area intersection with another lot is a conflict. Boundary-only contact is allowed and is not an overlap. Do not report unrelated pre-existing overlaps between other lots or buildings.

## Presentation

Overlay current and candidate lot outlines distinctly. Draw shared frontage with its own style and street crossings/conflicts separately. Highlight only affected building footprints and neighboring lots from the rules above. The list and map are materialized from one immutable preview result. Keep normal selection semantics; the candidate is not a City entity or selection.

## Focused acceptance

- Integer-centimetre candidate within document bounds is previewed at different zooms with identical domain relations.
- Fractional, degenerate, and out-of-domain candidates are rejected.
- Positive-length boundary overlap is shared frontage; point contact is not.
- Street-surface crossing is reported as conflict, not frontage.
- Buildings contained, intersecting, or outside are classified only when their relation changes.
- Positive-area neighbor-lot overlap is a conflict; boundary-only contact is allowed.
- Snapshot or selected-lot replacement invalidates callbacks and clears the preview.
- Cancel clears map/list preview. City v1 bytes, companion bytes, authored revision and Undo/Redo remain unchanged.

No persistent parcel editing, schema/codec change, generator change, new topology, or inference of occupancy, ownership or establishment is included.