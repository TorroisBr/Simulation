# City Studio owner — current status

**Agent/role:** Simulation UI Orchestrator / City Studio owner
**Updated:** 2026-12-13 16:34:24 UTC
**Assignment:** Bounded City Studio 2 pure domain/codec implementation and focused test candidate.
**Status:** Candidate `f48b281e80ac812e20849c2bb91ad9061c50ab63` / tree `bc548f4e4836878402ee672caa1effabed74ca9e` is committed, pushed, and remote-verified on `codex/city/studio-2-domain-codec-20261213`. The exact-tip implementation review request has been sent to Architecture General; verdict is pending. Restore, Release build, and tests are **NOT_EXECUTED** because the approved City SDK/executor route is not established.

## Source and design identities

- **Approved source base:** `75d72047e56339382b10e39bd7fde941bec40291` / tree `225475d8c8f5a6a3830d4204c10e53dcdebac8b3`; CityStudio subtree `d01ba58e24c9b51dfc6e22854e54d70a75799665`.
- **Reviewed design:** `3b802800fba4a858e2aedb747595a1133565ac43` / tree `40817c2cb5051e9e745929b5680f4c854a30580d`.
- **Candidate:** `f48b281e80ac812e20849c2bb91ad9061c50ab63` / tree `bc548f4e4836878402ee672caa1effabed74ca9e`, parent `75d72047e56339382b10e39bd7fde941bec40291`.
- **Branch:** `codex/city/studio-2-domain-codec-20261213`. The remote ref was independently checked at the candidate commit. The isolated worktree is clean.

## Authorization and bounded scope

The product owner directly authorized the isolated City.Core, City.ProjectFiles, and City.Tests slice after the applicable City 2 design reviews. The authorization covers typed authored IDs/records, immutable snapshots, closed reference/cardinality validation, caller-ID pure commands including EditDistrict, and an in-memory schema-1 companion codec with canonical bytes/digest and City v1 pair validation.

Changed paths are `City.Core/AssemblyInfo.cs`, `City.Core/CityAuthoring.cs`, `City.Core/CityAuthoringCommands.cs`, `City.ProjectFiles/CityAuthoringCodec.cs`, `City.Tests/CityAuthoringTests.cs`, and `City.Tests/CityAuthoringCodecTests.cs`. No project file, package lock, City v1 generator/type/validator/codec, City Studio UI, or Shared Viewport file changed.

Disk Save, Windows rename/recovery, Studio UI/interaction, City v1 geometry/generation changes, Atlas, Simulation runtime, migration beyond companion schema 1, promotion, and release qualification remain excluded. Architecture General's disk Save `NEEDS_CHANGES` remains open and was not altered by this slice.

## Completed work

- Added typed stable IDs and closed authored records for District, DistrictMembership, BuildingDetails, Use, Establishment, and OperatesAt.
- Added an immutable authoring snapshot bound to the exact City document instance and canonical City result digest.
- Added pure create/edit/link/unlink/delete commands with caller-provided IDs, validated references/cardinalities, revision advancement on success, and unchanged prior snapshot on rejection. EditDistrict retains its District and membership IDs/edges while changing or clearing metadata.
- Added canonical in-memory encode/decode, lowercase SHA-256 binding, schema/shape/value checks, duplicate/unknown property rejection, size/depth limits, and City base identity/digest pairing. The codec contains no filesystem Save or native rename path.
- Added focused tests for authored identities/values, record shapes, IDs/references/cardinalities, rejection atomicity, canonical companion bytes/digest, and City v1 preservation cases for seeds 0, -1, 21, and 42.

## Validation and review

- **Independently verified:** exact commit/tree/base, clean candidate worktree, pushed remote ref, six-path scope, and staged `git diff --check` PASS.
- **Restore / Release build / tests:** **NOT_EXECUTED**. No SDK command or product process was started. Current Release/Infrastructure reports identify no City-specific approved consumer SDK/executor handoff. This is a custody/access gap, not evidence of machine-wide SDK absence. The source base pins its CityStudio SDK in `global.json`; no substitute was used.
- **Test-vector limitation:** the source baseline contains checked-in City v1 byte fixtures for seeds 0 and -1. The new tests compare those two against the fixtures. Seeds 21 and 42 are included in City v1 pairing/byte-preservation test cases, but this baseline has no separate fixed byte fixtures for those seeds; their independent golden-byte comparison is not claimed.
- **Design reviews:** Architecture General status reports pure City 2 domain/codec design **PASS** and disk Save **NEEDS_CHANGES**. Product Architect status reports design **PASS**. These are design dispositions, not implementation review.
- **Implementation review:** Architecture General exact-tip review of `f48b281e80ac812e20849c2bb91ad9061c50ab63` is pending. No implementation review result is claimed.

## Dependencies, handoffs, and next action

| ID | Sender → recipient | Requested action | Disposition |
| --- | --- | --- | --- |
| `CS2-DOMAIN-CODEC-IMPL-REVIEW-F48B281E` | City Studio owner → Architecture General | Independently review the exact candidate/tree against design `3b802800`, limited to City.Core records/commands/snapshot, the in-memory companion codec, and focused test source. | Request sent; review verdict pending. Candidate is remotely available; review requires no SDK execution. |
| `CS2-DOMAIN-CODEC-SDK-ROUTE` | Release / authorized custodian → City Studio owner | Establish the approved City consumer SDK/executor route before locked restore, Release build, and focused test execution. | Pending. No alternate SDK or execution route will be substituted. |

After implementation review, continue only with the existing approved project SDK/executor route for locked restore, Release build, and focused tests. Preserve the separate disk Save and later Studio integration boundaries. City Studio 1 selection/navigation remains a dependency for later Studio UI integration only; its executable qualification does not block this pure domain/codec candidate.

## Attribution

- **Independently verified in this checkpoint:** Git identities and remote availability, worktree cleanliness, changed-path inventory, and `git diff --check` result.
- **Reviewer-reported and verified against current role reports:** Architecture General pure-design PASS/disk-Save NEEDS_CHANGES and Product Architect design PASS.
- **Owner-reported:** direct implementation authorization and the instruction to use only an existing approved project SDK/executor route. No execution outcome is owner-reported as PASS.

