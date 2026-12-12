# City Studio 2 — Authored Semantics Technical Design

**Status:** Design candidate for review. No City 2 product implementation or executable validation is authorized or claimed by this document.

**Candidate base:** approved product-planning commit 9aa6086a175177f24bed52a149ec7cc4573b3155.

**Scope:** a standalone, offline authoring workflow that adds a named district and a named shop or tavern operating at an existing City v1 building. It adds no City geometry and makes no Simulation, Atlas, Dungeon, or runtime association.

## 1. Authority and verified constraints

This design follows the approved product planning package at 9aa6086a175177f24bed52a149ec7cc4573b3155:

- docs/product-planning/02-roadmaps.md, City 2: name a district; associate an establishment with an existing building; use stable IDs and reviewed cardinalities; add minimal create/edit/link/unlink commands; preserve City v1 and generator provenance; permit multiple establishments in a building and changes of use without changing building identity; save/reopen and undo an association edit without changing footprint or IDs.
- docs/product-planning/03-inspectors-and-navigation.md: CV1 denotes the closed City project schema 1; CA is a proposed authored profile. District membership is typed authored data. A building footprint remains City v1 data. Map placement for districts is shown only when supported by validated geometry.
- docs/product-planning/04-product-contracts-and-gaps.md: a building may host multiple uses; an establishment may operate at several places or have no fixed premises. “Hosts”, “operates at”, and “owns” are separate, time-scoped concepts in any future world model.
- docs/product-planning/05-review-handoffs.md: Architecture General must review stable local IDs, district/building associations, cardinalities, compatibility, migration, commands, and undo.
- Accepted City v1 contract at source commit 75d72047e56339382b10e39bd7fde941bec40291: docs/architecture/vertical-slice/CITY_FOUNDATION_V1_DOMAIN.md. The closed v1 codec rejects unknown fields and schema versions. Its resultSha256 identifies the canonical city object, including its origin and materialized geometry. City structural IDs and generator provenance are part of that contract.
- City v1 implementation at the same source commit: CityStudio/src/City.Core/CityTypes.cs and CityStudio/src/City.ProjectFiles/CityProjectCodec.cs. The immutable CityBuilding already owns a lot reference and rectangle; City 2 must reference that entity rather than create a second physical-building authority.
- The simulation architecture keeps ownership distinct from custody/control and jurisdiction (sections 41–42). City 2 authors no runtime ownership, occupancy, or control fact.

The City 1 design is reviewed at 88db09a230e72a7726a251c668214354e3fa41c9. Its selection/navigation behavior is a later implementation integration dependency: City 2 should consume the selected typed City reference and active-snapshot-bound actions. City 1 executable qualification is currently reported NOT_EXECUTED pending its approved consumer toolchain handoff. That qualification does not block this semantic design.

## 2. Bounded product contract

A City 2 profile supports:

1. Creating a named district associated with existing City blocks.
2. Adding authored display details to an existing City building.
3. Recording one or more uses hosted by an existing building.
4. Creating a named shop or tavern establishment and linking it to one or more existing buildings with an explicitly typed operates-at relation.
5. Editing and unlinking those authored records, navigating each reference in both directions, and saving/reopening without changing the City v1 file.

This workflow is offline. Authored records describe the document; they are not observations about a running simulation and do not become Simulation entities.

### Explicit exclusions

- New streets, blocks, lots, buildings, footprints, or geometry editing.
- Generator, rules, seed, City v1 IDs, origin fields, or canonical City v1 bytes changing as a side effect of semantic authoring.
- Runtime Building or Establishment stores, population, ownership, tenancy, activity, occupancy, Simulation IDs, WorldId, Atlas bindings, or live observations.
- A generic relationship graph or universal building component.
- District polygons, area estimates, or map extents derived from membership. A district is an authored grouping of existing references, not new geometry.
- Authored establishment names and associations in City 1.
- Save As, cross-file project relocation, profile synchronization, merge, or collaborative editing. These need a separate pairing/identity contract.

## 3. Persistence recommendation: versioned companion profile

### Recommendation for review

Keep the .city.json file byte-for-byte City v1 and persist authored data in a sibling versioned file, conventionally name.city.authoring.json. The City 2 Studio opens the City v1 file first, then discovers and validates its optional companion. A City v1 file without a companion remains a complete and usable City v1 document.

The companion envelope is proposed as follows, with fields in this order:

    {
      "format": "simulation.city.authoring",
      "schemaVersion": 1,
      "baseFormat": "simulation.city.project",
      "baseSchemaVersion": 1,
      "baseDocumentId": "city.orthogonal-grid/v1/0",
      "baseResultSha256": "<City v1 result digest>",
      "authoringDocumentId": "<persisted UUID>",
      "authoringSha256": "<SHA-256 of canonical authored object>",
      "authored": {
        "districts": [],
        "districtMemberships": [],
        "buildingDetails": [],
        "uses": [],
        "establishments": [],
        "operatesAt": []
      }
    }

The exact City v1 documentId and resultSha256 pair binds the companion to the geometry it references. authoringSha256 covers the canonical UTF-8 bytes of the authored object from { through }, excluding a trailing LF. The whole companion must also re-encode to the exact canonical bytes accepted by its versioned codec. Unknown fields, duplicate keys, malformed IDs, unsupported versions, and noncanonical bytes fail closed.

The companion arrays are sorted by stable ID using ordinal comparison; reference arrays are sorted ordinally and contain no duplicates. JSON is UTF-8 without BOM, compact, uses the profile’s fixed field order, and ends in one LF. Apply a finite byte/depth limit in the profile contract, with City v1’s existing 65,536-byte and depth-8 limits as the initial recommendation.

The sidecar is the only file City 2 changes during semantic Save. It is written to a temporary sibling and atomically replaces the companion only after validation and complete write. The City v1 source file is never rewritten by City 2. Existing overwrite confirmation remains required when replacing an existing companion. If the City file’s ID or result digest no longer matches, the companion is not applied or rewritten; City 2 keeps the City visible and reports a stale-profile diagnostic. It must not regenerate, silently rebind, or discard authored content.

### Alternatives considered

| Option | Benefits | Costs and compatibility |
| --- | --- | --- |
| Versioned companion profile (recommended) | City v1 bytes, digest, origin, and IDs remain untouched. Existing City v1 Studio can continue opening the base file. Semantic Save is a single-file atomic replacement. | Two files must remain paired. A missing or mismatched companion is an explicit state. Old City Studio does not display the companion. |
| Embed authoring in project schema 2 | One-file copy and atomic Save; all authored facts travel with the geometry. | City v1 readers reject the new schema. The migration must introduce a second project codec/version and a clear downgrade boundary. A schema 2 writer must preserve the v1 City subobject and its resultSha256 exactly. |

Product/Architecture should confirm that the companion-file tradeoff is acceptable. If a single-file deliverable is required, choose a versioned project schema before implementation; do not support both persistence models in the first City 2 slice.

### Open, migration, and downgrade behavior

- Opening a valid City v1 file with no companion opens it unchanged. Creating authored data is an explicit action that creates authoringDocumentId once and marks a new companion as pending Save.
- Opening a companion validates its version, canonical bytes, content digest, base format/schema, baseDocumentId, and baseResultSha256 before attaching any authored state.
- A missing, invalid, unsupported, or stale companion never prevents the valid City v1 geometry from remaining visible. It is not silently overwritten.
- A future companion version is reported as unsupported and remains untouched. No automatic downgrade or lossy rewrite is permitted.
- City 2 does not change generator identity, rules, seed, origin, City document ID, materialized arrays, geometry digest, or City v1 bytes during profile creation, editing, Save, Open, or Undo.
- City 1’s current codec remains closed schema 1 and does not learn about companion fields. Opening the base file in City 1 remains supported; the authored companion is intentionally invisible there.
- Save As and moving/renaming a pair are excluded. A later handoff must define their transaction and orphan-recovery behavior before those actions are implemented.

## 4. Authored identity and typed relationships

### Identity rules

- The City v1 physical building remains CityBuilding, identified inside its source geometry by (baseDocumentId, buildingId). It is never copied into an authored Building record.
- authoringDocumentId is a UUID created once for the companion and persists across edits and reopen. Authored identity is (authoringDocumentId, typed authored ID).
- District, membership, use, establishment, and operates-at IDs are opaque, persisted, type-prefixed UUIDs, for example district/<uuid> and operates-at/<uuid>. IDs are supplied to the pure domain command; the Studio allocates them once at command creation. IDs are not derived from names, list positions, geometry, seed, or mutable parent IDs.
- Renaming, reclassification, relinking, array reorder, Save, Open, and Undo do not regenerate retained IDs. Each typed ID and each relation ID is unique within its type in one authored profile.
- Geometry references use the exact City v1 building or block ID, validated against the attached base document. No geometry ID is minted or reidentified by City 2.

### Data distinctions

| Concept | City 2 meaning | Persisted in the first profile? |
| --- | --- | --- |
| **Building** | The existing physical footprint and lot reference in City v1. | Geometry only in .city.json; optional authored name/description keyed by its v1 ID in the companion. |
| **Use** | An authored function/purpose hosted by one existing building. A building can host several distinct uses. | Yes; each use has its own stable ID and one required buildingId. |
| **Establishment** | An authored business or institution, such as a shop or tavern, with its own name and category. It is not a building or a use. | Yes; shop and tavern are the first supported category codes. |
| **OperatesAt** | An authored statement that one establishment operates at one existing building. It is not a lease, title, or runtime occupancy fact. | Yes; a typed relation with its own stable ID. |
| **Tenancy** | A separate party-to-place occupancy/contract relation with its own temporal semantics. It does not follow from operatesAt. | No. Party identity, scope, interval, and concurrent-tenancy rules need a separate decision. |
| **Ownership** | A separate title relation. It does not follow from use, operation, possession, control, or jurisdiction. | No. Owner identity, time intervals, and any co-ownership/share semantics need a separate decision. |

City 2 creates no party identity model. It cannot encode tenancy or ownership as free-text fields or infer them from an establishment link.

### Proposed records and cardinalities

| Record / edge | Cardinality and validation |
| --- | --- |
| City profile → District | Zero or more districts. A persisted district has a nonempty name and at least one block membership. |
| District ↔ Block membership | One membership record points to exactly one District ID and one existing Block ID. A District has one or more memberships; a Block may belong to zero or more districts. Membership is non-exclusive in this proposal and creates no boundary geometry. |
| Building details → Building | Zero or one detail record per existing Building ID. It contains optional authored display name and description. There is no second Building identity. |
| Building → Use | A Building may host zero or more Uses; each Use belongs to exactly one existing Building and has one nonempty purpose code/label. |
| Establishment ↔ Building via OperatesAt | An Establishment may operate at zero or more Buildings; a Building may have zero or more Establishments. Each relation points to exactly one existing Establishment and Building. Duplicate identical endpoint pairs are rejected. |
| Use ↔ Establishment | No direct edge in the first profile. A building’s uses and an establishment’s operating locations remain separate facts; implementation must not silently equate them. |
| Tenancy / Ownership | No City 2 cardinality is admitted. Their endpoints and time/share cardinalities remain open for a later owner-reviewed contract. |

**Product decision requested:** confirm whether district membership may overlap as above. If districts must partition City space, that is a different semantic and geometry contract and is outside this checkpoint.

Classifications are optional authored codes on a District. The first profile should use documented, case-sensitive codes (not display labels) with a short allowed set approved by Product. The precise initial vocabulary and localization/display labels remain to be selected; unknown future codes must not be silently relabeled. Names and descriptions are presentation text, never identifiers.

## 5. Minimal command boundary

Commands are pure, immutable transformations over (CitySnapshot, AuthoringSnapshot). They validate all references and cardinalities before publication. A rejected command returns diagnostics and leaves both prior snapshots unchanged. Each successful command emits one new authored revision; the City v1 snapshot and geometry object remain the same.

| Command | Effect |
| --- | --- |
| CreateDistrict(id, name, classifications, blockIds) | Create a named District and its initial typed block-membership records. Require at least one existing block for a saved valid profile. |
| EditDistrict(id, name, classifications) | Change authored text/classification only. |
| LinkBlockToDistrict(membershipId, districtId, blockId) / UnlinkBlockFromDistrict(membershipId) | Add/remove one exact typed membership. No geometry is created or changed. |
| SetBuildingDetails(buildingId, name?, description?) | Add, edit, or remove the optional authored detail for that existing footprint. |
| CreateUse(id, buildingId, purpose) / EditUse(id, purpose) / RemoveUse(id) | Add or change one typed building use. |
| CreateEstablishment(id, name, kind, description?) / EditEstablishment(...) | Create or edit a shop or tavern record without creating a physical building. |
| LinkEstablishmentToBuilding(relationId, establishmentId, buildingId) / UnlinkEstablishmentFromBuilding(relationId) | Add/remove one exact OperatesAt edge. It does not change Use, Tenancy, Ownership, or runtime occupancy. |

Delete commands for District, Use, or Establishment are permitted only when their relations are removed in the same validated transaction or already absent. Every removal is explicit. City geometry cannot be deleted or edited through City 2 commands.

The Studio’s map and list continue to navigate existing typed City references. City 2 does not change Shared Viewport. A selected district reveals its existing member blocks using their existing rectangles only; it has no generated district outline or fabricated area. Selecting a linked Building or Establishment uses the City 1 active-snapshot selection/navigation contract. The authored source is labelled as such in inspectors.

## 6. Undo, Save, and reopen invariants

- Undo/Redo records authored revisions only. It restores prior authored IDs and relations exactly; it never calls the generator or reconstructs geometry.
- Undoing a link removes only that relation. The City snapshot, geometry, v1 element IDs, generator origin, City file bytes, and City result digest remain identical.
- Save validates the current City v1 base and authored profile, then atomically writes/replaces only the sidecar. A failed validation or pre-commit I/O error preserves the prior sidecar and current in-memory snapshots.
- Reopen validates the original .city.json with the City v1 codec, then validates and binds the sidecar by document ID and result digest. It does not regenerate.
- The acceptance case creates a district, a use, an establishment, and an OperatesAt link to an existing building; saves; closes; reopens both files; and verifies all authored IDs, references, City v1 IDs, origin, digest, geometry arrays, and source .city.json bytes. It then unlinks and undoes the association edit and verifies that only the authored revision changes.
- A mismatch, unsupported sidecar, or failed Save preserves the last valid displayed City and authored snapshot and reports the exact diagnostic. There is no automatic rebind, regenerate, partial save, or silent discard.

## 7. Implementation ownership and review sequence

If this design passes review and persistence choice is accepted, the bounded implementation should own only:

- City.Core: typed authored IDs/records, immutable authored snapshot, command validation, reference/cardinality diagnostics. Keep geometry generation and v1 geometry validation unchanged.
- City.ProjectFiles: the versioned companion codec and atomic single-file sidecar Save. Keep the City v1 codec and canonical fixtures unchanged.
- City.Studio: authored-session commands, district/establishment/use list and inspectors, association navigation, authored-source labels, and Undo/Redo over authored revisions.
- City.Tests, City.Studio.Tests, and applicable project lockfiles only if implementation adds a package (no package is proposed).
- A later City 1 integration step consumes its snapshot-aware selection/navigation API. No Atlas shell, Atlas Viewer, Shared Viewport source, Simulation runtime, or unrelated project/locks are part of this file cut.

Implementation order: freeze reviewed profile and cardinalities; add pure domain types/commands and focused tests; add codec and compatibility/failure tests; wire Studio selection/inspectors/Undo; then perform integrated City 1 consumer and native acceptance. The City 1 executable gate is an integration prerequisite for the UI-consumer claim, not for City 2 domain semantics or codec development.

## 8. Focused verification plan (not executed)

**Domain**

- Stable typed IDs survive edit, link/unlink, reorder, Save/Open, and Undo; names and order never produce IDs.
- Every cardinality and duplicate-edge rule above has valid and invalid cases. Unknown target IDs and cross-base references fail without publishing a partial revision.
- Multiple establishments can link to one existing Building; one establishment can link to multiple Buildings; multiple Uses remain separately identified.
- No City command changes geometry, v1 IDs, document identity, origin, or digest.

**Codec and persistence**

- Golden City v1 files for seeds 0, -1, 21, and 42 open unchanged. Hash their source bytes before and after City 2 operations; the values must match exactly.
- Canonical companion roundtrip preserves IDs and stable ordering. Negative cases cover malformed UTF-8/JSON, duplicate fields/IDs, unsupported version, noncanonical order/bytes, digest mismatch, invalid references, invalid cardinalities, size/depth limits, stale baseDocumentId/digest, and interrupted atomic replacement.
- Missing companion opens as City v1 only. Invalid, stale, or future companion is diagnosed without hiding the valid City or overwriting the companion.
- Failed commands and failed Save preserve the prior valid in-memory snapshots and existing companion bytes.

**Studio**

- Create and inspect a District, select its member block, navigate from Building to linked Establishment and back, and preserve focus/selection through supported City 1 navigation.
- Verify map selection uses only existing City geometry and never draws district or building geometry beyond the City v1 footprint.
- Save/reopen and undo a link; assert all City v1 identities, origin, digest, geometry, and source bytes remain unchanged.

No tests, restore, build, publish, Studio launch, or native acceptance were run for this design candidate.

## 9. Decisions and gates

Before City 2 implementation begins, Product/Architecture review must settle:

1. Whether a sibling companion is acceptable, or a single-file schema 2 is required.
2. Whether District membership may overlap; this candidate permits it and restricts members to existing Blocks.
3. The first District classification vocabulary and whether classifications are free-form or controlled codes.
4. Whether the proposed typed Use and OperatesAt distinction fits the intended shop/tavern workflow. Tenancy and Ownership remain excluded either way.
5. The supported City 1 consumer selection/navigation API and its executable qualification for Studio integration.

This is a reviewable design candidate, not an implementation approval. No SIMULATION_ARCHITECTURE.md, City product source, schema, lockfile, or test has been changed by this design task.
