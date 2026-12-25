# City Studio parcel-edge preview v1

Status: proposed for Architecture review. Design only. No persistent parcel editing.

## Authority and baseline

Local authoritative checkout: `31f0df6972bdd843aa7bd8c16867a7a8dc04328f`.
Roadmap: `docs/ROADMAP.md`, blob `f50ff29b66788b4762042b05d5ff0f10e69ea9c1`.
Architecture: `docs/SIMULATION_ARCHITECTURE.md`, blob `6ce481b403dd742bc9a0bb5989f071bdfa5c3ebc`.
City baseline: accepted City 3 source `7f2d178d51a8735b72f775e92dbd807d849e0f67`, tree `4708509e5acfe6bdccc8b1b8ac4d5a58a455b901`.

## Purpose

Preview proposed lot-edge geometry in the standalone City Studio. Show the current lot and candidate boundary together with affected street frontage and existing building footprints. The preview is temporary and does not change City v1 documents, authored companions, canonical bytes, Save state, or undo history.

## Inputs and identity

Bind the preview to the exact active City snapshot instance and selected lot ID. Candidate edges are explicit finite coordinates in City world units. Reject invalid rectangles, non-positive area, and coordinates outside the existing viewport-supported domain. Discard the preview when its source snapshot is replaced or selected lot changes.

## Derived display

Render the current lot outline and candidate outline as distinct overlays. Show existing street segments intersecting the candidate boundary as affected frontage. Show existing building footprints intersecting or outside the proposed lot as affected buildings. Use only materialized City v1 street, lot, and building geometry. Do not infer a new street, modify a footprint, create parcel records, or imply ownership or occupancy.

The preview panel lists affected entity stable IDs and derived labels. Map overlay and list are derived from one immutable preview result. Search and ordinary selection keep their existing behavior. The candidate overlay is display-only and does not become an active City selection.

## Failure and lifecycle

Invalid candidate geometry returns a diagnostic and leaves the last accepted City snapshot, camera, selection and trail unchanged. Cancel clears the preview. Opening or generating a replacement City snapshot clears it. Revalidation against a different snapshot is required before showing a preview. No file writes occur.

## Acceptance cases

- A candidate lot edge intersects a materialized street and reports that street frontage.
- Existing building footprint fully inside the candidate is shown as unaffected.
- Footprints crossing or outside the candidate are listed and visibly highlighted.
- Invalid or degenerate geometry is rejected with no snapshot, bytes, or authored revision change.
- Snapshot replacement discards the preview and its callbacks cannot reactivate it.
- Cancel removes overlays and leaves City v1 and companion bytes unchanged.
- Current and candidate outlines, frontage highlights, and footprint highlights match the same preview result.

## Implementation boundary

Candidate geometry calculation, preview model, temporary map overlay and focused tests only. Persistent lot editing, serialization/schema changes, generator changes, and City 2 authored record changes are excluded.