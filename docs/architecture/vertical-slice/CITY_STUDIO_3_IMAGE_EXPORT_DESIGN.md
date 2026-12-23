# City Studio 3 — map image export

Design proposal for independent review. Base `4886e1319fc3cfdccb44c4ea96b64de82294f58e`, tree `5be83492100f9319bb942366a1ef0a3f6fc21a14`. City 2 native PASS is owner-reported.

## Boundary

Standalone City.Studio exports one PNG of the active validated City snapshot. Capture the visible map layers (blocks, lots, streets, buildings and background), current viewport transform and output pixel dimensions at export admission. Use the same drawing order, geometry projection and Shared Viewport transform as CityCanvas. Include a legible legend with world units, scale in cm per pixel, City document ID, canonical result digest and generator seed/version. Selection highlight and transient navigation controls are excluded. Proposed defaults are the current canvas dimensions and visible extent; reject invalid or excessive dimensions before allocation. No new City schema, geometry, generator, authoring semantics, Atlas or Shared Viewport changes.

## Ownership

Extract only reusable City drawing operations from CityCanvas into a City.Studio renderer accepting the immutable snapshot and supplied transform. Screen and offscreen PNG use the same renderer. Keep viewport math in Shared Viewport and CityViewport. Add a bounded offscreen Avalonia bitmap adapter and an Export image command in MainWindow. Encode to a user-selected PNG through a new-file temporary sibling and explicit overwrite confirmation; reject the City base or companion path. Failure preserves the source pair and reports an actionable error. No changes to City.ProjectFiles persistence. Export captures the exact snapshot and transform; document replacement during export cancels publication. Dirty annotations remain unsaved and unchanged.

## Validation

Focused tests compare screen/offscreen projected geometry and layer ordering, verify pixel dimensions, scale and provenance, reject invalid dimensions and source destinations, and preserve base/companion bytes and authored IDs on success or failure. Test snapshot replacement and overwrite cancellation. Hosted Windows locked restore, Release build, focused and affected Studio regression suites, separate TRX and self-contained publication follow authorization. Native acceptance separately opens the exported PNG and compares the visible map, scale, provenance and unchanged source pair.

## Gates

Product Architecture recommends City 3. Independent technical review and Release authorization precede implementation and execution. Geometry editing, Atlas, runtime associations and broader UX redesign remain outside scope. No interactive control without explicit session-specific owner consent. No executable validation has been run.
