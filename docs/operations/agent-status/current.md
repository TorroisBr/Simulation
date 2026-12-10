# City Studio owner — current status

**Agent/role:** Simulation UI Orchestrator / City Studio owner
**Updated:** 2026-12-10 04:09:40 UTC
**Assignment:** Implement City Studio 1, offline inspection and navigation of existing City v1 documents.
**Status:** The bounded implementation candidate is published on its isolated branch. Static diff check passed. Executable validation is **NOT_EXECUTED** pending the City-specific approved SDK handoff. Independent implementation review and native offline acceptance remain pending.

## Candidate and source identity

- **City source base:** `75d72047e56339382b10e39bd7fde941bec40291`, tree `225475d8c8f5a6a3830d4204c10e53dcdebac8b3`; CityStudio subtree `d01ba58e24c9b51dfc6e22854e54d70a75799665`.
- **Reviewed design base:** `88db09a230e72a7726a251c668214354e3fa41c9`, tree `d85a9b84c07477e33e3c52a723c6f7ec343b5c95`.
- **Implementation candidate:** `45397c338d832189ba301363e700b06d444e5eca`, tree `ce94f81e3d854b2f85a35206a5c2bd74b3abfb18`, parent `52db3a9c3dfd7946417ef1c52ba6a5bca410695e`.
- **Implementation branch:** `codex/city/studio-1-implementation-20261210`. Push completed and remote ref independently verified at the candidate commit.
- **Shared Viewport pin:** source `b0e6130f44b6be62f4b9f26ea2ece22b47eef4c8`, subtree `8f7b204878c1235b1e0c049762daff537407c92b`.

## Authorization and scope

Release authorized CS1 after Architecture General and Dungeon Studio Architect exact-tip design reviews passed on `88db09a`. The implementation is limited to offline City v1 inspection/navigation: derived labels and search, snapshot-bound synchronized selection, existing typed-reference navigation, contextual Inspector/diagnostics, selected-item visibility under search, and validated pan reveal. City schema, IDs, generator, materialized geometry, canonical bytes and Shared Viewport authority are preserved. No Atlas dependency, runtime association, City 2 authoring, unrelated phase, public distribution or promotion is authorized.

## Completed work

- Implemented the reviewed City Studio file cut: `CityCanvas.cs`, `CityNavigation.cs`, `CitySelection.cs`, `CitySession.cs`, `CityViewport.cs`, `MainWindow.cs`, and `CityStudioHeadlessTests.cs`.
- The navigation index is created once per published City snapshot. Selection, list, canvas, links, breadcrumbs and camera callbacks carry the active snapshot instance; stale actions reject after reopening identical bytes.
- Added regressions for derived labels/search, typed links and Back, stale callbacks, same-seed context preservation, filtered selection visibility, reveal without zoom changes, and diagnostic presentation.
- `git diff --check`: **PASS** on the implementation changes before commit. Candidate worktree was clean at the published tip.

## Validation and review

- **Locked restore, Release build, City tests, offline win-x64 publish:** **NOT_EXECUTED**.
- **Native offline acceptance:** **NOT_EXECUTED**.
- **Independent exact-tip implementation review:** pending.
- The approved design review is Release-recorded as PASS. It is distinct from implementation review and executable validation.

### Independently verified in this checkpoint

- The implementation branch points to the published candidate commit/tree above and has no remaining local source changes.
- The candidate diff contains only the seven City Studio files listed above. `git diff --check` passed.
- No restore, Release build, test, publish or native acceptance result was produced.

### Release-reported

- Both exact-tip design reviews passed and Release authorized the bounded CS1 implementation.
- The authorized custodian has not established a City Studio-specific toolchain handoff or owner-operated execution route.

## Dependencies and blockers

- Release and Atlas Orchestrator report that the approved SDK identity exists in custodian records, but no City Studio-specific protected handoff or owner-operated execution route is established. Keep SDK qualification, restore, build, tests, publish and native acceptance unstarted until Release and the authorized custodian establish that route. This is an executor/custody access gap; it is not a claim that the SDK is absent machine-wide.
- CS1 has no product dependency on Atlas, Core, Dungeon, or a Shared Viewport change. Its validation uses the CityStudio-owned solution, configuration and locks once the authorized toolchain route is available.

## Next action and boundaries

Release should coordinate the approved City-specific toolchain handoff and independent exact-tip implementation review. After the handoff, run the reviewed CityStudio locked restore, Release build/tests, offline Windows x64 publish, and native offline acceptance; report each outcome separately. Keep the candidate isolated until the existing review and acceptance gates are satisfied. Do not promote or distribute it as a product.
