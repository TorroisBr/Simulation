# City Studio owner — current status

**Agent/role:** Simulation UI Orchestrator / City Studio owner
**Updated:** 2026-12-13 17:10:34 UTC
**Assignment:** Narrow correction to the authorized City Studio 2 pure domain/codec candidate.
**Status:** Correction successor `4e1849b7a0c10a89c1fde261290d87fbc63aec45` / tree `f29e7b5699195e4b2e339d585797c265bf899c1c` is committed, pushed, and remote-verified on `codex/city/studio-2-domain-codec-20261213`, parent `f48b281e80ac812e20849c2bb91ad9061c50ab63`. Architecture General exact-tip implementation review is pending; direct delivery could not reach its unloaded chat, so the actionable review handoff is recorded below. Restore, build, and tests are **NOT_EXECUTED** under the correction assignment. Independent fixed City v1 byte references for seeds 21 and 42 remain a pending dependency.

## Source and design identities

- **Approved source base:** `75d72047e56339382b10e39bd7fde941bec40291` / tree `225475d8c8f5a6a3830d4204c10e53dcdebac8b3`; CityStudio subtree `d01ba58e24c9b51dfc6e22854e54d70a75799665`.
- **Reviewed design:** `3b802800fba4a858e2aedb747595a1133565ac43` / tree `40817c2cb5051e9e745929b5680f4c854a30580d`.
- **Correction successor:** `4e1849b7a0c10a89c1fde261290d87fbc63aec45` / tree `f29e7b5699195e4b2e339d585797c265bf899c1c`, parent `f48b281e80ac812e20849c2bb91ad9061c50ab63`; original base remains `75d72047e56339382b10e39bd7fde941bec40291`.
- **Reviewed predecessor:** `f48b281e80ac812e20849c2bb91ad9061c50ab63` / tree `bc548f4e4836878402ee672caa1effabed74ca9e`.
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
- Corrected canonical writer output so valid non-ASCII scalar values are emitted as UTF-8 while quotes, reverse solidi, and required control escapes remain escaped. Added a fixed nonempty bytes/digest vector covering U+3000, U+2000B, quote, and reverse solidus.
- Converted escaped invalid Unicode materialization failures into a rejected codec result. Added negative cases for an unpaired high surrogate in a property name and an unpaired low surrogate in a string value, asserting no snapshot is returned.
- Added focused tests for authored identities/values, record shapes, IDs/references/cardinalities, rejection atomicity, canonical companion bytes/digest, and City v1 preservation cases for seeds 0, -1, 21, and 42.

## Validation and review

- **Independently verified:** exact successor/tree/parent, remote branch head, clean candidate worktree, six-path cumulative scope (two correction paths), and `git diff --check` PASS.
- **Restore / Release build / tests:** **NOT_EXECUTED**. No SDK command, product executable, or test process was started for this correction. The existing approved City consumer route remains unavailable; no SDK substitution was used.
- **Test-vector limitation:** the source baseline has fixed City v1 byte fixtures for seeds 0, -1, `long.MaxValue`, and `long.MinValue`, but none for 21 or 42. Existing pair tests for 21/42 compare before and after the same implementation and are not independent golden evidence. Acquiring fixed expectations requires an independent source artifact or separately authorized bounded reference generation; the correction assignment did not authorize generation, SDK, build, or test execution. This dependency remains open.
- **Design reviews:** Architecture General status reports pure City 2 domain/codec design **PASS** and disk Save **NEEDS_CHANGES**. Product Architect status reports design **PASS**. These are design dispositions, not implementation review.
- **Implementation review:** Architecture General review of predecessor `f48b281e80ac812e20849c2bb91ad9061c50ab63` returned **NEEDS_CHANGES**. The current successor addresses canonical Unicode emission and invalid-surrogate rejection. Exact-tip review of `4e1849b7a0c10a89c1fde261290d87fbc63aec45` is pending; direct thread delivery attempts failed because the Architecture General chat was unavailable/unloaded. No successor review result is claimed.

## Dependencies, handoffs, and next action

| ID | Sender → recipient | Requested action | Disposition |
| --- | --- | --- | --- |
| `CS2-DOMAIN-CODEC-IMPL-REVIEW-4E1849B7` | City Studio owner → Architecture General | Independently review correction candidate `4e1849b7a0c10a89c1fde261290d87fbc63aec45` / tree `f29e7b5699195e4b2e339d585797c265bf899c1c` against design `3b802800`, including canonical Unicode output and invalid escaped-surrogate rejection. | Pending delivery/review. Direct thread calls could not reach the unloaded chat; Release has been asked to route/re-enable the Architecture channel. Candidate is remotely available; review requires no SDK execution. |
| `CS2-CITY-V1-GOLDEN-21-42` | City Studio owner → Product Owner / Release | Provide an existing independent fixed-byte reference for City v1 seeds 21 and 42, or authorize a bounded independent fixture acquisition with a designated execution route. | Pending. Current correction assignment forbids generator/SDK/build/test execution; no reference bytes were available in the source baseline. |
| `CS2-DOMAIN-CODEC-REVIEW-ROUTE-4E1849B7` | City Studio owner → Release Orchestrator | Route the exact-tip Architecture General review request after the direct Architecture thread was unavailable. | Submitted; awaiting routing/recipient disposition. |
| `CS2-DOMAIN-CODEC-SDK-ROUTE` | Release / authorized custodian → City Studio owner | Establish the approved City consumer SDK/executor route before locked restore, Release build, and focused test execution. | Pending. No alternate SDK or execution route will be substituted. |

After implementation review, continue only with the existing approved project SDK/executor route for locked restore, Release build, and focused tests. Preserve the separate disk Save and later Studio integration boundaries. City Studio 1 selection/navigation remains a dependency for later Studio UI integration only; its executable qualification does not block this pure domain/codec candidate.

## Attribution

- **Independently verified in this checkpoint:** Git identities and remote availability, worktree cleanliness, changed-path inventory, and `git diff --check` PASS. The nonempty expected digest was calculated from the fixed schema-literal reference bytes independently of the codec; this was not a product execution.
- **Reviewer-reported and verified against current role reports:** Architecture General pure-design PASS/disk-Save NEEDS_CHANGES and Product Architect design PASS.
- **Owner-reported:** narrow correction authorization, exclusion of SDK/build/test execution without separate authorization, and the requirement to record the seed 21/42 reference dependency if fixture acquisition needs separate execution. No execution outcome is owner-reported as PASS.

