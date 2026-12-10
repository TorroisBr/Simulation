# City Studio owner — current status

**Agent/role:** Simulation UI Orchestrator / City Studio owner
**Updated:** 2026-12-10 13:43:55 UTC
**Assignment:** Implement City Studio 1, offline inspection and navigation of existing City v1 documents.
**Status:** Architecture General returned **NEEDS_CHANGES** for candidate `1a83ca05`; the remaining search-scope issue has been corrected in a published successor. The committed diff check passed. Executable validation remains **NOT_EXECUTED** pending the City-specific approved SDK handoff. Fresh exact-tip review and native offline acceptance remain pending.

## Candidate and source identity

- **City source base:** `75d72047e56339382b10e39bd7fde941bec40291`, tree `225475d8c8f5a6a3830d4204c10e53dcdebac8b3`; CityStudio subtree `d01ba58e24c9b51dfc6e22854e54d70a75799665`.
- **Reviewed design base:** `88db09a230e72a7726a251c668214354e3fa41c9`, tree `d85a9b84c07477e33e3c52a723c6f7ec343b5c95`.
- **Implementation candidate:** `e358a9aee81de6478f195925e45d66746556d502`, tree `90c2413b5dcf666272b076ea8687d49c565026a8`, parent `1a83ca0550f55cb5aabd0a1735df6430a7f96a23`.
- **Implementation branch:** `codex/city/studio-1-implementation-20261210`. Push completed and remote ref independently verified at the candidate commit.
- **Shared Viewport pin:** source `b0e6130f44b6be62f4b9f26ea2ece22b47eef4c8`, subtree `8f7b204878c1235b1e0c049762daff537407c92b`.

## Authorization and scope

Release authorized CS1 after Architecture General and Dungeon Studio Architect exact-tip design reviews passed on `88db09a`. The implementation is limited to offline City v1 inspection/navigation: derived labels and search, snapshot-bound synchronized selection, existing typed-reference navigation, contextual Inspector/diagnostics, selected-item visibility under search, and validated pan reveal. City schema, IDs, generator, materialized geometry, canonical bytes and Shared Viewport authority are preserved. No Atlas dependency, runtime association, City 2 authoring, unrelated phase, public distribution or promotion is authorized.

## Completed work

- Implemented the reviewed City Studio file cut: `CityCanvas.cs`, `CityNavigation.cs`, `CitySelection.cs`, `CitySession.cs`, `CityViewport.cs`, `MainWindow.cs`, and `CityStudioHeadlessTests.cs`.
- The navigation index is created once per published City snapshot. Selection, list, canvas, links, breadcrumbs and camera callbacks carry the active snapshot instance; stale actions reject after reopening identical bytes.
- Corrected Architecture's three findings in the prior successor: clearing either list selection clears shared session/map/Inspector selection; breadcrumb actions validate the captured displayed-entry identity against the current trail position; Document ID/digest remain display context and are excluded from search.
- The new search correction separates displayed context from searchable context. Search includes kind, derived label, stable ID and existing relationship context. Intersection coordinates remain visible in the Inspector but are omitted from search.
- Added a regression confirming intersection coordinates remain in Inspector facts while searching `Coordinates` returns no elements. Existing relationship-context search coverage remains in place.
- `git show --check`: **PASS** for the new successor commit. The candidate worktree is clean and its remote branch ref matches the published commit.

## Validation and review

- **Locked restore, Release build, City tests, offline win-x64 publish:** **NOT_EXECUTED**.
- **Native offline acceptance:** **NOT_EXECUTED**.
- **Independent exact-tip implementation review:** pending for `e358a9ae`. Architecture General's review of prior tip `1a83ca05` was **NEEDS_CHANGES**; no review has been received for the new successor.
- The approved design review is Release-recorded as PASS. It is distinct from implementation review and executable validation.

### Independently verified in this checkpoint

- The implementation branch and remote ref point to candidate `e358a9aee81de6478f195925e45d66746556d502` / tree `90c2413b5dcf666272b076ea8687d49c565026a8`; the implementation worktree is clean.
- The cumulative candidate remains within the seven reviewed City Studio files. This successor changes `CitySelection.cs` and `CityStudioHeadlessTests.cs`; its commit check passed.
- No restore, Release build, test, publish or native acceptance result was produced.

### Architecture-reported

- Architecture General reports **NEEDS_CHANGES** on `1a83ca0550f55cb5aabd0a1735df6430a7f96a23` / tree `8e416ea4b2da8daed63a70e73989e60229e7d126`. It closed the list-clear, breadcrumb-identity and document-ID/digest findings, then identified that searching all `ContextText` also matched the Inspector-only intersection coordinate line. The successor above separates searchable relationship context from display-only coordinates. Architecture General has not yet reported on the new tip.

### Release-reported

- The direct Release handoff reports both exact-tip design reviews passed and authorizes the bounded CS1 implementation.
- The authorized custodian has not established a City Studio-specific toolchain handoff or owner-operated execution route.
- The latest remotely checked Release report acknowledges candidate `1a83ca05` and says its Architecture review is pending; it predates the later review result and this successor. The direct Release handoff reports the design reviews passed and authorizes CS1. Release report reconciliation remains requested below.

## Dependencies and blockers

- Release and Atlas Orchestrator report that the approved SDK identity exists in custodian records, but no City Studio-specific protected handoff or owner-operated execution route is established. Keep SDK qualification, restore, build, tests, publish and native acceptance unstarted until Release and the authorized custodian establish that route. This is an executor/custody access gap; it is not a claim that the SDK is absent machine-wide.
- CS1 has no product dependency on Atlas, Core, Dungeon, or a Shared Viewport change. Its validation uses the CityStudio-owned solution, configuration and locks once the authorized toolchain route is available.

## Next action and boundaries

Release should reconcile its current report with the direct design-review PASS and implementation authorization, route the exact-tip review of `e358a9ae`, and coordinate the approved City-specific toolchain handoff. After the handoff, run the reviewed CityStudio locked restore, Release build/tests, offline Windows x64 publish, and native offline acceptance; report each outcome separately. Keep the candidate isolated until the existing review and acceptance gates are satisfied. Do not promote or distribute it as a product.

## Pending handoffs

| ID | Sender → recipient | Requested action | Dependencies and disposition |
| --- | --- | --- | --- |
| `CS1-IMPL-REVIEW-E358A9AE` | Simulation UI Orchestrator → Release / Architecture General | Route a fresh exact-tip implementation review of candidate `e358a9ae` after the remaining search-scope correction to `ARCH-20261210-09`. | Candidate is published; review routing/result pending. No executable validation is claimed. |
| `CS1-STATUS-RECONCILE-20261210` | Simulation UI Orchestrator → Release | Reconcile the current Release report's City design-pending state with the later direct Release PASS/implementation authorization and review handoff. | Pending. This report relies on the direct handoff for current authorization; it does not modify Release's report or authorize further work. |
