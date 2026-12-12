# City Studio owner — current status

**Agent/role:** Simulation UI Orchestrator / City Studio owner
**Updated:** 2026-12-12 15:59:02 UTC
**Assignment:** Complete the bounded City Studio 1 review correction and prepare the separately authorized City Studio 2 design-only candidate.
**Status:** City Studio 1 fixture correction is published and awaiting exact-tip implementation review; restore/build/tests/publish/native acceptance remain NOT_EXECUTED pending the approved City consumer handoff. City Studio 2 design successor 6843cd79 is published and ready for fresh exact-tip review after Architecture General returned NEEDS_CHANGES on its predecessor and Product Architect returned PASS. No City 2 implementation or executable validation has occurred.

## Candidate and source identity

- **City source base:** `75d72047e56339382b10e39bd7fde941bec40291`, tree `225475d8c8f5a6a3830d4204c10e53dcdebac8b3`; CityStudio subtree `d01ba58e24c9b51dfc6e22854e54d70a75799665`.
- **Reviewed design base:** `88db09a230e72a7726a251c668214354e3fa41c9`, tree `d85a9b84c07477e33e3c52a723c6f7ec343b5c95`.
- **Implementation candidate:** `9191d5ea1b214cea02623fce17eeba54f3617ac0`, tree `81d791f806d57c5677fd174c10720e757436814f`, parent `e358a9aee81de6478f195925e45d66746556d502`.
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
- Architecture identified a stale `n-0-0` coordinate fixture: the test expected `(0,0)` while the generator produces `(400,400)`. Changed only the two expected coordinate strings in `CityStudioHeadlessTests.cs`; no product source changed.
- `git show --check`: **PASS** for the new successor commit. The candidate worktree is clean and its remote branch ref matches the published commit.

## Validation and review

- **Locked restore, Release build, City tests, offline win-x64 publish:** **NOT_EXECUTED**.
- **Native offline acceptance:** **NOT_EXECUTED**.
- **Independent exact-tip implementation review:** pending for `9191d5ea`. Architecture General's review of prior tip `e358a9ae` was **NEEDS_CHANGES**; no review has been received for the fixture-only successor.
- The approved design review is Release-recorded as PASS. It is distinct from implementation review and executable validation.

### Independently verified in this checkpoint

- The implementation branch and remote ref point to candidate `9191d5ea1b214cea02623fce17eeba54f3617ac0` / tree `81d791f806d57c5677fd174c10720e757436814f`; the implementation worktree is clean.
- The cumulative candidate remains within the seven reviewed City Studio files. This successor changes only `CityStudioHeadlessTests.cs`; its commit check passed.
- No restore, Release build, test, publish or native acceptance result was produced.

### Architecture-reported

- Architecture General reports **NEEDS_CHANGES** on `1a83ca0550f55cb5aabd0a1735df6430a7f96a23` / tree `8e416ea4b2da8daed63a70e73989e60229e7d126`, closing the list-clear, breadcrumb-identity and document-ID/digest findings and identifying that coordinates leaked into search. It then reports **NEEDS_CHANGES** on `e358a9aee81de6478f195925e45d66746556d502` / tree `90c2413b5dcf666272b076ea8687d49c565026a8`: the `n-0-0` fixture expected `(0,0)` while the generator produces `(400,400)`. The successor changes only those test expectations. Architecture General has not yet reviewed the new tip.

### Release-reported

- The direct Release handoff reports both exact-tip design reviews passed and authorizes the bounded CS1 implementation.
- The authorized custodian has not established a City Studio-specific toolchain handoff or owner-operated execution route.
- The direct Release handoff reports Architecture's fixture finding for `e358a9ae` and requests this fixture-only successor. The latest remotely checked Release report is older than that handoff and does not yet record this correction. The earlier direct Release handoff authorizes CS1 after the design reviews passed.

## Dependencies and blockers

- Release and Atlas Orchestrator report that the approved SDK identity exists in custodian records, but no City Studio-specific protected handoff or owner-operated execution route is established. Keep SDK qualification, restore, build, tests, publish and native acceptance unstarted until Release and the authorized custodian establish that route. This is an executor/custody access gap; it is not a claim that the SDK is absent machine-wide.
- CS1 has no product dependency on Atlas, Core, Dungeon, or a Shared Viewport change. Its validation uses the CityStudio-owned solution, configuration and locks once the authorized toolchain route is available.

## Next action and boundaries

Release should route the exact-tip review of `9191d5ea` and coordinate the approved City-specific toolchain handoff. After that handoff, run the reviewed CityStudio locked restore, Release build/tests, offline Windows x64 publish, and native offline acceptance; report each outcome separately. Keep the candidate isolated until the existing review and acceptance gates are satisfied. Do not promote or distribute it as a product.

## City Studio 2 design track

- **Previous exact-tip reviews:** Product Architect reported PASS for roadmap fit on 0280b6f0e71bbe59a2390e3b53e43814c4b0e2c2 / tree e6f080e117949e7b71cc644b2c74f1f0c9272173. Architecture General reported NEEDS_CHANGES on that same tip. Its findings were unique District–Block membership and caller-provided initial membership IDs; closed record shapes/canonical values with a digest binding the full profile identity; and exact active-pair binding for callbacks/commands/Undo/Redo with safe Open/Save behavior. The Product Architect defaults are incorporated.
- **Successor candidate:** 6843cd79006eb3110a654ef0b1ff5b082308729a / tree c9c1da046cb1cf64ef9bb2eea550a351932cb806, parent 0280b6f0e71bbe59a2390e3b53e43814c4b0e2c2. It remains based on approved product-planning commit 9aa6086a175177f24bed52a149ec7cc4573b3155 / tree 0efb24b2bfe3b6ac4c3f16b831abe76e2163e27f. Design blob fe28d6ef6e169fb82ab9ad45e1d09a1d926c3933 at docs/product-planning/CITY_STUDIO_2_TECHNICAL_DESIGN.md. Branch codex/city/studio-2-design-20261212 is pushed and remote availability was verified.
- **Changes:** one documentation file only. The design now defines pair uniqueness, initial membership IDs, last-member protection/atomic district deletion, exact closed record and canonical rules, a full profile-identity digest, active-pair tokens, distinct switch/reload/save outcomes, and the Product Architect workflow and classification defaults.
- **Independently verified:** staged and committed diff checks passed; the successor worktree is clean and the remote branch points to this exact commit. No City 2 code, tests, restore, build, publish, Studio launch, or native acceptance occurred.
- **Review:** ready for fresh Architecture General exact-tip review and Product Architect confirmation. No City 2 implementation or execution is authorized by this design assignment.
- **Dependency:** City 1 selection/navigation remains a later Studio integration dependency. Its executable qualification remains NOT_EXECUTED pending the approved consumer toolchain handoff; pure domain and codec work do not depend on native City 1 qualification.

## Pending handoffs

| ID | Sender → recipient | Requested action | Dependencies and disposition |
| --- | --- | --- | --- |
| `CS1-IMPL-REVIEW-9191D5EA` | Simulation UI Orchestrator → Release / Architecture General | Route a fresh exact-tip review of the fixture-only correction to candidate `9191d5ea`. | Candidate is published; review routing/result pending. No executable validation is claimed. |
| `CS1-SDK-HANDOFF` | Release / authorized custodian → City Studio owner | Establish the approved City-specific consumer toolchain handoff. | Pending; restore/build/tests/publish/native acceptance remain **NOT_EXECUTED**. |
| CS2-DESIGN-REVIEW-6843CD79 | Simulation UI Orchestrator → Release → Architecture General / Product Architect | Review commit 6843cd79006eb3110a654ef0b1ff5b082308729a, tree c9c1da046cb1cf64ef9bb2eea550a351932cb806, branch codex/city/studio-2-design-20261212, file docs/product-planning/CITY_STUDIO_2_TECHNICAL_DESIGN.md, blob fe28d6ef6e169fb82ab9ad45e1d09a1d926c3933. Confirm the three Architecture findings are closed and the Product Architect recommendations are incorporated. | Candidate published and review requested; implementation/validation remain unauthorized. |
