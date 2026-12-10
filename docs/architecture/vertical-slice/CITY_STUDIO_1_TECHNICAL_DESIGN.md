# City Studio 1 — Technical Design Proposal

**Status:** Successor design candidate addressing the single factual finding from Architecture General and Dungeon Studio Architect's exact-tip `NEEDS_CHANGES` on commit `93e07574a776ac8fd49aa637a7411a0754d1c00f`. The unsupported claim of a separate earlier late-authorization incident is removed. Fresh exact-tip reviews are pending. This document does not authorize implementation; Release authorization remains required.

## Checkpoint and baseline

- **Checkpoint:** City Studio 1 (CS1), offline inspection and navigation of existing City Foundation v1 documents.
- **Source base:** City Foundation v1 candidate commit `75d72047e56339382b10e39bd7fde941bec40291`, full tree `225475d8c8f5a6a3830d4204c10e53dcdebac8b3`; `CityStudio/` subtree `d01ba58e24c9b51dfc6e22854e54d70a75799665`.
- **Prior design tip:** commit `93e07574a776ac8fd49aa637a7411a0754d1c00f`, tree `33daa4744eb2c88b6a3e94c0c1bc6d714f4609e0`; Architecture General and Dungeon Studio Architect returned `NEEDS_CHANGES` for one factual finding. It is the direct parent of this successor.
- **Earlier design tip:** commit `033a816ecc6358b8758969bbdf1906f5225a9bc4`, tree `8726ccc36a8b1e87f745baa7d92d19b709d4822c`; Architecture General returned `NEEDS_CHANGES`. Its findings are carried forward here.
- **Earlier design review:** commit `2d8653720c3194cfdb320061ea3368adebb840fe`, tree `ef7d4523d458240170be7203f2fcb62e3dce1917`; Architecture General and Dungeon Studio Architect returned `NEEDS_CHANGES`. Their findings are carried forward here.
- **Source branch:** `codex/city/studio-foundation-v1`, local tip at the source base. Its source worktree was clean when checked. No origin tracking ref was shown.
- **Design branch:** `codex/city/studio-1-design-20261209`, created from that exact source base in an isolated worktree.
- **Reviewed authorities:** City domain design `86315843d17db1f7016d865ea4898155583c142f`; exact v1 domain blob `af34cd80d8c5898165497873bcd6faeba231d0a5`; host handoff blob `dfda8de924d579c817f3c3444093657773680e6f`; independent v1 review recorded PASS in `CITY_FOUNDATION_V1_REVIEW.md`. Shared Viewport pin is source `b0e6130f44b6be62f4b9f26ea2ece22b47eef4c8`, subtree `8f7b204878c1235b1e0c049762daff537407c92b`.
- **Product direction:** package `9aa6086a175177f24bed52a149ec7cc4573b3155`. Product Architect confirms the CS1 scope fits it; derived labels are allowed, repeated labels must show document context, and authored building/establishment names remain City 2.
- **Reviews:** requested Dungeon Studio Architect domain input is active through Release and pending. Independent exact-tip technical review is pending.

## 1. Outcome and boundaries

Make an existing, validated City v1 document easier to inspect without changing what the document means or how it is stored. In the currently open document, a user can:

1. Find a supported intersection, street, block, lot, or building using derived labels and search.
2. Select the same entity from the map, result/element list, or a related-element link and see that selection reflected in the map, list, and Inspector.
3. Follow only relationships already represented by the v1 City document.
4. Read factual geometry, origin, and validation information in plain language while retaining stable IDs and diagnostics.

Keep one active City snapshot, matching the current Studio session model. Search is local to that snapshot; opening another file continues to use existing Open semantics. Every search result and Inspector identifies its document context. This adds no cross-file library, recent-file index, network lookup, or persisted navigation state.

### Explicit exclusions

- No changes to City.Core, City.ProjectFiles, generator behavior, validator authority, schema, canonical serialization, IDs, origin, result digest, or geometry.
- No authored names, editing tools, city growth, new entity kinds, new profiles, or City 2 semantics.
- No Simulation association, WorldId/CityId/Hex binding, runtime overlay, Atlas dependency, or Atlas UI.
- No changes to Shared Viewport or a general Studio/view-model/search framework.
- No new package references or lockfile edits expected.

## 2. Snapshot identity and interaction state

The authoritative display snapshot remains the existing immutable `CitySnapshot`: its City document and canonical result digest. Display `(documentId, resultSha256)` as document context and identify an element with its existing typed kind and stable ID. For event safety, bind every queued or delayed action to the exact `CitySnapshot` object instance; document ID and digest alone are insufficient because reopening identical bytes creates a new snapshot instance. Each list/search item and navigation entry retains its owning snapshot reference, and the canvas pick event reports the snapshot bound to the document it rendered. Every selection/navigation command accepts that expected snapshot and first requires `ReferenceEquals(expectedSnapshot, session.Current)` before resolving the typed ID or changing selection, history, or camera. These references are UI state only and are never serialized.

Keep selection as one session-owned value. Map picking, list selection, search-result activation, and relationship-link activation all call the same snapshot-bound selection/navigation entry point. That entry point:

1. Rejects a stale action unless its captured snapshot instance is still `CitySession.Current`.
2. Resolves the stable ID and kind against that validated current document.
3. Updates session selection and the in-memory navigation trail.
4. Keeps the selected item exposed in the list and refreshes map highlight and Inspector from that same snapshot.

Existing map hit precedence and geometry remain authoritative. A map click already identifies a point in the visible map. Search/list/link activation may select an existing entity outside the current viewport; selection can ask the City viewport adapter to reveal it using only bounds resolved from the validated active snapshot and existing City map projection. Reveal uses the current Shared Viewport transform's projection and City-specific pan helper, keeps scale unchanged, and pans only far enough to place selected bounds within a small canvas inset. It does not fit, zoom, change geometry, or implement a second transform. If a valid finite bound or usable transform is unavailable, leave the camera unchanged, retain selection and list/Inspector synchronization, and show that the item could not be brought into view. A target that cannot be resolved in the active snapshot fails closed and leaves the current selection and navigation context intact.

Resolve the target record by typed kind and stable ID; do not derive coordinates from ID text. Building, Lot, and Block use their validated `Rect`; Street uses its resolved `FromId`/`ToId` intersections and the same 800 cm street surface and v1 orientation convention already used by City canvas drawing and picking; Intersection uses the existing 800 cm square centered on its validated coordinates. Require resolved references and finite, nonempty projected bounds. Project through `ViewportTransform.TryProject`, then use the existing City `TryPan` operation to minimally expose the bounds with up to 24 device-independent pixels of inset (capped at one quarter of the canvas dimension). If a target is larger than the available inset area, center its projected bounds without changing scale. If projection or pan fails, keep the prior camera.

A related-link activation appends to a session-only breadcrumb/history. Direct selection from map, list, or search starts a new trail at the selected entity. Back returns to the previous resolvable entry. Successful Open or a Generate that publishes a new document snapshot resets selection/history as the current `CitySession.Publish` resets camera and selection. The existing same-seed Generate action verifies with `Regenerate` and does not publish; it preserves the exact snapshot instance, camera, selection, and history. Failed Open/Generate preserves current state. Save does not change it. Nothing in this state enters canonical file bytes.

## 3. Labels, search, and document context

Extend the existing City-specific element projection; do not add display-name fields to domain types.

- Generate a deterministic friendly label from the supported entity kind and its existing structural ID/context. Use invariant formatting and the v1 ID structure only. Keep the verbatim stable ID visible as secondary factual text.
- Use these label templates, with ID indices rendered as one-based ordinals: intersection `n-r-c` → “Intersection, row r+1, column c+1”; horizontal street `h-r-c` → “Horizontal street, row r+1, span c+1”; vertical street `v-r-c` → “Vertical street, column c+1, span r+1”; block `b-r-c` → “Block, row r+1, column c+1”; lot/building `l|f-r-c-band-item` → “Lot/Building item+1, south/north side of block row r+1, column c+1” (band 0 is south, band 1 north). The stable ID remains visible verbatim.
- For lots and buildings, show their existing block/lot context; for blocks and streets, show their existing structural position and linked street context where available. Do not infer authored establishments, neighborhoods, ownership, occupancy, or names.
- Labels are allowed to repeat. Each search/result row and Inspector includes the active `documentId`; include a short result-digest discriminator in the secondary context when needed to distinguish snapshots with the same document ID. The full digest remains available in document facts.
- Search the current immutable snapshot over a bounded, explicit set of derived fields: kind, friendly label, stable ID, and existing relationship IDs/context. Use ordinal case-insensitive matching, independent of current culture. Empty query shows the normal supported-element list. No free-text is written into the City file and no external index is consulted.
- Keep the existing deterministic element order and selection priority; search filters that projection rather than creating a second ordering authority.

Filtering does not hide the current selection. If a map click, related link, or Back action selects an entity that does not match the active query, show it in a clearly separated, keyboard-accessible `Selected (outside search)` row above the filtered matches. Keep the query unchanged and do not count that pinned row as a search result. If the selected entity matches, show it once in the normal sorted results with the selected state. Clearing the query returns it to its ordinary position in the deterministic full list. The Inspector and row retain the same document context in both cases.

## 4. Allowed relationship graph and verification

Build a City-specific, read-only relationship index once for the active validated snapshot. Forward links come only from v1 fields:

| Source | Existing relationship | Target |
| --- | --- | --- |
| Building | `LotId` | Lot |
| Lot | `BlockId` | Block |
| Lot | `FrontStreetId` | Street |
| Block | `SouthStreetId`, `NorthStreetId`, `WestStreetId`, `EastStreetId` | Street |
| Street | `FromId`, `ToId` | Intersection |

Reverse navigation may be projected from those same references for usability: Lot to its Building(s), Block to its Lot(s), Street to referencing Lot(s)/Block(s), and Intersection to incident Street(s). These are indexes over the current document, not new domain edges or serialized facts. Do not infer adjacency, neighborhood membership, access, ownership, or traversability.

Before navigation, resolve the exact target type and ID within the active snapshot and ensure the target is present. The v1 validator already requires valid references for accepted documents; the UI check prevents stale or mismatched view keys from crossing a snapshot boundary. Show only links that resolve. A missing target produces a readable local status and preserves current context.

## 5. Inspector and validation presentation

The Inspector is a projection of the selected entity in the same `CitySnapshot` used by the map and list. It presents stable ID, type, exact dimensions/coordinates already present or derivable from the record, origin/document facts, and the allowed relationship links. Link activation uses the same snapshot-bound selection path.

For validation and action errors, use the existing `CityDiagnostic.Message` as the primary readable explanation. Retain `Code` and `Pointer` as secondary diagnostic detail so users can identify the exact failure without replacing City validation semantics or adding a second validator. Unknown future codes must still display the existing message and code safely.

## 6. Implementation ownership and file boundary

Simulation UI Orchestrator owns the standalone City Studio changes. The expected implementation cut is limited to:

- `CityStudio/src/City.Studio/CitySession.cs`: snapshot-bound selected key and session-only navigation history; preserve current transactional publish/failure behavior.
- `CityStudio/src/City.Studio/CitySelection.cs`: evolve existing typed element projection, retain its owning snapshot reference, and preserve map-picking precedence.
- `CityStudio/src/City.Studio/CityCanvas.cs`: add a bound `CitySnapshot` reference and change `SelectionPicked` to `Action<CitySnapshot, string?>`, passing the exact snapshot bound to the rendered document with the picked ID; preserve existing render geometry and hit precedence.
- `CityStudio/src/City.Studio/CityNavigation.cs` (new): City-specific relationship index and verified navigation resolution, with no UI or persistence dependency.
- `CityStudio/src/City.Studio/CityViewport.cs`: add a City-specific reveal helper that resolves finite bounds from validated City records and uses the existing Shared Viewport transform plus City pan operation without changing scale.
- `CityStudio/src/City.Studio/MainWindow.cs`: local search controls, synchronized list/map/Inspector refresh, link activation, breadcrumb/Back, and readable diagnostics. Follow the existing small Avalonia code-behind host; do not introduce a generic UI framework.
- `CityStudio/tests/City.Studio.Tests/CityStudioHeadlessTests.cs`: focused label, search, relation, selection synchronization, context-preservation, and error-presentation regressions.

`CityCanvas.cs` is explicitly in the owned diff for the snapshot-bearing selection event. No render geometry, map-pick precedence, or Shared Viewport code change is authorized. `City.Core`, `City.ProjectFiles`, golden fixtures, all v1 locks, SharedDesktopUi, Atlas, and Simulation projects remain outside the owned diff. No new packages are needed, so no lockfile changes are expected.

## 7. Dependency and integration order

1. Keep the City v1 source and Shared Viewport pins exact; implementation starts only after this design receives independent review and Release assigns the bounded checkpoint.
2. Implement the City.Studio projections and interaction state in the isolated City branch. Do not wait for Atlas code or shared-shell integration.
3. Run the focused and full standalone qualification below using only CityStudio's own app-local SDK/package configuration and locks.
4. Complete native offline City Studio acceptance. Record the City source/tree, output identity, tests, and acceptance result under the existing evidence policy.
5. Keep any later Atlas Viewer/publishing integration as an Atlas-owned, separately pinned consumer checkpoint.

### Historical restore-gate reconciliation

The relevant restore history is for the combined Atlas City Viewer consumer graph, including candidate `dc68a219f6f704a8477264741208d973c2445732`. Atlas attempt 20 is the documented timing incident: it began before direct authorization and recorded the audit-enabled technical counts `7/7/0` (seven projects audited, zero skipped); later approval did not apply retroactively to that execution. The earlier no-audit diagnostic restore used invocation-scoped `NuGetAudit=false` and demonstrated dependency resolution only. The original `NU1900` cause remains unknown; neither the diagnostic result nor attempt 20's audit counts identify it. These Atlas events are historical consumer/integration facts, not prerequisites for the independent City Studio design or implementation.

Standalone City Studio still has its own real qualification gates: audit-enabled locked restore of `CityStudio/CityStudio.sln` using its pinned SDK and committed locks, Release build/tests, and offline Windows x64 publish. Do not disable audit, import Atlas assets/caches, or treat the Atlas diagnostic restore as City Studio evidence. If the standalone audit-enabled restore itself fails, classify and route that failure as a separate CityStudio environment dependency. The latest Atlas publication/tooling gates remain Release/Atlas-owned and do not serialize this independent Studio track.

## 8. Focused and full test plan

No tests are run as part of this design task.

### Focused additions to `City.Studio.Tests`

- Derived labels are culture-independent, repeatable, retain the stable ID, and never depend on authored or unavailable fields.
- Repeated display labels remain distinguishable through document context and result identity.
- Search returns only supported records from the active snapshot, uses the specified fields and ordinal case-insensitive matching, and does not mutate the snapshot.
- The relationship index contains exactly the forward/reverse links derived from v1 references; every activated target resolves to the expected type and ID. Broken/stale targets fail closed.
- Selecting the same element from map, list, search, and a related link produces the same snapshot-bound selection, map highlight, list selected/scrolled row, and Inspector facts.
- A delayed action captured from one snapshot is rejected after reopening identical bytes into a new `CitySnapshot` instance, even when document ID and digest match; the stale action cannot change the new selection, history, or camera. Same-seed Generate still verifies without publishing and preserves the exact snapshot and context, including a populated navigation trail.
- With an active query, map/link/Back selection of a nonmatching entity remains visible in a separate selected row, keeps the query unchanged, and synchronizes the map and Inspector; a matching selected entity appears only once in the normal results.
- Selecting a validated offscreen target pans its existing City map bounds into the canvas inset through the current Shared Viewport transform without changing scale. If bounds or transform cannot be validated, selection/list/Inspector still update and the camera remains unchanged with a readable status.
- Breadcrumb/Back follows only validated references. Direct selection starts a new trail. Open or Generate resets camera, selection, and trail only when it publishes a replacement snapshot. Same-seed Generate verification returns without publishing and preserves the exact snapshot, camera, selection, and populated trail; Save and failed Open/Generate also preserve that context.
- Diagnostics show the existing readable message while retaining code and JSON Pointer; unknown codes remain safe and visible.
- Existing map pick precedence and fencepost behavior are unchanged.

### Existing regressions and full standalone qualification

Retain the existing City generation vectors/golden-byte and codec/geometry/failure tests in `City.Tests`, plus all existing headless City Studio viewport, Open/Generate preservation, and selection tests. No changes to expected golden bytes or geometry are permitted.

After implementation, run the existing CityStudio locked workflow from the `CityStudio/` directory with audit enabled:

1. `dotnet restore .\CityStudio.sln --locked-mode -m:1 -p:BuildInParallel=false`
2. `dotnet build .\CityStudio.sln --configuration Release --no-restore -p:UseSharedCompilation=false -p:BuildInParallel=false -m:1`
3. `dotnet test .\CityStudio.sln --configuration Release --no-build --no-restore -p:BuildInParallel=false -m:1`
4. `dotnet publish .\src\City.Studio\City.Studio.csproj --configuration Release --runtime win-x64 --self-contained true --no-restore -p:UseSharedCompilation=false -p:BuildInParallel=false -m:1 --output .\.codex-work\publish\win-x64`

Use only the standalone `CityStudio/` restore graph, SDK `10.0.404`, and committed City locks. Offline publish must run after the locked restore and pass without reaching Atlas, Dungeon, Core, Unity, or an external tool cache. Native acceptance covers opening an existing v1 file; finding and navigating to lots/buildings by mouse and keyboard; map/list/Inspector synchronization; document context for repeated labels; validation explanations; Back/breadcrumb and failed-operation preservation; and unchanged save/reopen bytes and digest. This is a test plan only, not execution evidence.

## 9. Readiness and remaining gates

The accepted City v1 schema, stable identifiers, typed references, materialized geometry authority, and CityStudio ownership provide the semantic basis for this follow-on. This proposal makes no new product or architecture claim. Architecture General and Dungeon Studio Architect returned `NEEDS_CHANGES` for the prior exact-tip candidate solely because the restore history asserted a separate earlier incident without an identified source. This successor removes that assertion and records attempt 20 as the documented timing incident. Fresh exact-tip reviews are pending. Only after both are resolved may Release authorize the bounded implementation. No implementation, build, test, restore, or publication is authorized by this proposal.
