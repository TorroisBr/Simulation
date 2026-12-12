# City Studio owner — current status

**Agent/role:** Simulation UI Orchestrator / City Studio owner
**Updated:** 2026-12-12 20:07:24 UTC
**Assignment:** Maintain City Studio candidate status and complete the bounded City Studio 2 design correction.
**Status:** City Studio 1 candidate `9191d5ea` has Architecture General exact-tip static PASS according to the current Release/Architecture reports. Its restore/build/tests/publish/native acceptance remain NOT_EXECUTED pending the approved City consumer handoff. City Studio 2 design successor `3b802800` is published and awaits fresh exact-tip Architecture General and Product Architect reviews. No City 2 implementation or executable validation has occurred.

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
- **Independent exact-tip implementation review:** Architecture General static review is **PASS** for `9191d5ea`, as reported by the current Release and Architecture status records. No equivalent review is being requested again. The review is static only; it does not qualify execution or native acceptance.
- The approved design review is Release-recorded as PASS. It is distinct from implementation review and executable validation.

### Independently verified in this checkpoint

- The implementation branch and remote ref point to candidate `9191d5ea1b214cea02623fce17eeba54f3617ac0` / tree `81d791f806d57c5677fd174c10720e757436814f`; the implementation worktree is clean.
- The cumulative candidate remains within the seven reviewed City Studio files. This successor changes only `CityStudioHeadlessTests.cs`; its commit check passed.
- No restore, Release build, test, publish or native acceptance result was produced.

### Architecture-reported

- Architecture General reports **NEEDS_CHANGES** on `1a83ca0550f55cb5aabd0a1735df6430a7f96a23` / tree `8e416ea4b2da8daed63a70e73989e60229e7d126`, closing the list-clear, breadcrumb-identity and document-ID/digest findings and identifying that coordinates leaked into search. It then reports **NEEDS_CHANGES** on `e358a9aee81de6478f195925e45d66746556d502` / tree `90c2413b5dcf666272b076ea8687d49c565026a8`: the `n-0-0` fixture expected `(0,0)` while the generator produces `(400,400)`. The fixture-only successor `9191d5ea` has static exact-tip **PASS** per the current Architecture/Release reports. Executable gates remain unrun.

### Release-reported

- The direct Release handoff reports both exact-tip design reviews passed and authorizes the bounded CS1 implementation.
- The authorized custodian has not established a City Studio-specific toolchain handoff or owner-operated execution route.
- The direct Release handoff reports Architecture's fixture finding for `e358a9ae` and requests this fixture-only successor. The latest remotely checked Release report is older than that handoff and does not yet record this correction. The earlier direct Release handoff authorizes CS1 after the design reviews passed.

## Dependencies and blockers

- Release and Atlas Orchestrator report that the approved SDK identity exists in custodian records, but no City Studio-specific protected handoff or owner-operated execution route is established. Keep SDK qualification, restore, build, tests, publish and native acceptance unstarted until Release and the authorized custodian establish that route. This is an executor/custody access gap; it is not a claim that the SDK is absent machine-wide.
- CS1 has no product dependency on Atlas, Core, Dungeon, or a Shared Viewport change. Its validation uses the CityStudio-owned solution, configuration and locks once the authorized toolchain route is available.

## Next action and boundaries

Release should coordinate the approved City-specific toolchain handoff. After that handoff, run the reviewed CityStudio locked restore, Release build/tests, offline Windows x64 publish, and native offline acceptance; report each outcome separately. Keep the candidate isolated until the existing validation/acceptance gates are satisfied. Do not promote or distribute it as a product.

## City Studio 2 design track

- **Approved product baseline:** `9aa6086a175177f24bed52a149ec7cc4573b3155` / tree `0efb24b2bfe3b6ac4c3f16b831abe76e2163e27f`.
- **Predecessor review results:** Architecture General exact-tip review of `6843cd79006eb3110a654ef0b1ff5b082308729a` / tree `c9c1da046cb1cf64ef9bb2eea550a351932cb806` was **NEEDS_CHANGES**: ordinary replacement semantics conflicted with the exclusive target handle, while releasing it after digest comparison left a race. Product Architect exact-tip review was **NEEDS_CHANGES** because the design omitted editing a District's name and optional classifications while preserving its identity and memberships.
- **Published successor:** `3b802800fba4a858e2aedb747595a1133565ac43` / tree `40817c2cb5051e9e745929b5680f4c854a30580d`, parent `6843cd79006eb3110a654ef0b1ff5b082308729a`, design blob `0af937d965326b465bbd94754b954fe9fb8cf527`, file `docs/product-planning/CITY_STUDIO_2_TECHNICAL_DESIGN.md`, branch `codex/city/studio-2-design-20261212`. The remote branch was checked at the candidate commit.
- **Design corrections:** added pure `EditDistrict` for name/classification replacement and clearing, preserving exact district and membership IDs/links and City v1 bytes. For existing sidecars, the design retains an exclusive destination handle through commit and uses Windows `FileRenameInfoEx` with `FILE_RENAME_REPLACE_IF_EXISTS | FILE_RENAME_POSIX_SEMANTICS`; it specifies the Windows/NTFS support boundary, recovery-copy/failure behavior, and rejects unsupported fallback. Expected-absent publication remains same-volume and no-overwrite. The design states the POSIX bypass limitation and does not claim universal exclusion or power-loss durability.
- **Independently verified:** this checkpoint changed one design document. `git diff --check` passed; the candidate was committed, pushed, and the remote ref was verified. No City 2 product source, tests, restore, build, publish, Studio launch, or native acceptance was performed.
- **Review state:** predecessor Architecture General and Product Architect dispositions were NEEDS_CHANGES. The successor is ready for fresh exact-tip review, but requests have not been delivered to either reviewer. Direct message attempts were rejected by auto-review, which required explicit user authorization for those specific chats; no review submission or result is claimed. City 2 implementation and executable validation remain unauthorized by this design correction.
- **Dependency:** accepted City 1 selection/navigation remains a later Studio integration dependency. Its static design/implementation review is PASS, while its executable qualification is still NOT_EXECUTED pending the approved City consumer handoff. City 1 native qualification does not block this semantic design review.

## Pending handoffs

| ID | Sender → recipient | Requested action | Dependencies and disposition |
| --- | --- | --- | --- |
| `CS1-IMPL-REVIEW-9191D5EA` | Simulation UI Orchestrator → Release / Architecture General | Exact-tip static review of fixture-only successor `9191d5ea`. | Completed: Architecture General exact-tip static PASS, reported in current Architecture/Release records. No executable validation is claimed. |
| `CS1-SDK-HANDOFF` | Release / authorized custodian → City Studio owner | Establish the approved City-specific consumer toolchain handoff. | Pending; restore/build/tests/publish/native acceptance remain **NOT_EXECUTED**. |
| `CS2-DESIGN-REVIEW-3B802800` | Simulation UI Orchestrator → Release → Architecture General / Product Architect | Review exact commit `3b802800fba4a858e2aedb747595a1133565ac43`, tree `40817c2cb5051e9e745929b5680f4c854a30580d`, design blob `0af937d965326b465bbd94754b954fe9fb8cf527`. Confirm District metadata editing and the guarded Windows Save/recovery contract. | Candidate is published and remote-verified. Direct review messages were blocked before delivery by auto-review; routing remains pending. No implementation or executable validation is authorized. |
