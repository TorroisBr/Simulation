# City Studio 2 — Authored Semantics Technical Design

**Status:** Design successor submitted for independent review. Product Architect review is PASS for the prior candidate. Architecture General returned NEEDS_CHANGES for the prior candidate. No City 2 implementation or executable validation is authorized or claimed.

**Successor of:** 0280b6f0e71bbe59a2390e3b53e43814c4b0e2c2, tree e6f080e117949e7b71cc644b2c74f1f0c9272173.

**Approved product baseline:** 9aa6086a175177f24bed52a149ec7cc4573b3155, tree 0efb24b2bfe3b6ac4c3f16b831abe76e2163e27f.

## 1. Authority and review disposition

The approved City 2 roadmap asks for a named district and an establishment associated with an existing physical building, typed/stable IDs, reviewed cardinalities, minimal create/edit/link/unlink commands, compatible opening, and Save/reopen/Undo behavior that preserves City v1 geometry and IDs.

The accepted City v1 source baseline is 75d72047e56339382b10e39bd7fde941bec40291, tree 225475d8c8f5a6a3830d4204c10e53dcdebac8b3, with CityStudio subtree d01ba58e24c9b51dfc6e22854e54d70a75799665. Its domain contract is docs/architecture/vertical-slice/CITY_FOUNDATION_V1_DOMAIN.md. City.Core owns the immutable materialized geometry and City.ProjectFiles enforces the closed schema-1 canonical format, origin, IDs, and result digest. City 2 adds no writer path into that geometry contract.

The reviewed City Studio 1 design is 88db09a230e72a7726a251c668214354e3fa41c9, tree d85a9b84c07477e33e3c52a723c6f7ec343b5c95. Its snapshot-aware selection/navigation is an integration dependency for later City Studio UI work. City 1 executable qualification remains NOT_EXECUTED pending the approved consumer toolchain handoff; it does not block pure City 2 domain/codec work.

Product Architect reviewed the prior exact tip and returned PASS for roadmap fit. Its recommended first workflow and clarifications are incorporated here: use a versioned companion; permit overlapping block groups; require at least one block per persisted district; use optional controlled district classifications; keep physical Building, Use, and Establishment distinct; allow zero-to-many establishment premises; and keep title, tenancy, occupancy, and mandatory prices outside this slice. No product-owner decision is requested for those defaults. Reopen a product decision only if a single-file deliverable or exclusive geographic districts become a material requirement.

Architecture General reviewed the prior exact tip and returned NEEDS_CHANGES. This successor addresses its findings:

1. District membership is unique per exact District–Block pair. CreateDistrict receives caller-provided membership IDs and block IDs. Removing the last membership of a surviving district is rejected; deleting a district and its dependent membership edges is atomic.
2. The companion now has closed record shapes, canonical value rules, and a digest over its format/schema version, base identity/digest, authoring identity, and authored object, excluding only the digest field.
3. Selection, commands, Undo/Redo, Open, and Save bind to the exact active City/authoring snapshot pair. A stale companion never supplies an overlay. Save rejects an externally changed base or companion before replacing it.

The reviewed reports are Architecture General branch commit de5cf36bbbcdca6dbafcbf8da733704252230ad0 and Product Architect branch commit 6bf6de1a7698a3aada1d8bd7df76dcaf42f42f72. Fresh review is requested on this exact successor.

## 2. Bounded user workflow

The first walkthrough:

1. Open a saved City v1 file and select an existing block.
2. Create a named district from that selected block; a persisted district must contain at least one block.
3. Select an existing building, add its authored name/description, and add two distinct uses.
4. Create a named shop or tavern and link it to the selected building.
5. Navigate between the building and establishment in both directions. Show other memberships as links.
6. Save the companion, close Studio, and reopen the same City/companion pair.
7. Unlink the establishment’s one premise and Undo that new edit in the reopened session. Verify that IDs, exact links, City v1 bytes, and geometry remain unchanged.

Focused cases also cover multiple premises and an establishment with no linked premises. The first walkthrough uses one establishment-to-building link.

A District is a typed grouping of existing blocks. The map may highlight those existing blocks and the inspector may show overlapping memberships as links, but the application draws no inferred district boundary and reports no computed district area.

## 3. Persistence: versioned companion profile

Keep the City v1 .city.json file byte-for-byte unchanged. Persist authored data in a sibling file named from the City file, for example town.city.authoring.json. The City v1 document remains independently valid and usable. City 2 opens it first and then evaluates the optional companion.

The companion root has this closed shape and field order:

    {
      "format": "simulation.city.authoring",
      "schemaVersion": 1,
      "baseFormat": "simulation.city.project",
      "baseSchemaVersion": 1,
      "baseDocumentId": "city.orthogonal-grid/v1/0",
      "baseResultSha256": "<lowercase City v1 result digest>",
      "authoringDocumentId": "<lowercase canonical UUID>",
      "authored": {
        "districts": [],
        "districtMemberships": [],
        "buildingDetails": [],
        "uses": [],
        "establishments": [],
        "operatesAt": []
      },
      "authoringSha256": "<lowercase digest>"
    }

The exact record shapes and field order are:

| Record | Required fields in order | Optional fields |
| --- | --- | --- |
| District | id:string, name:string, classifications:string[] | None; classifications is always present and may be empty. |
| DistrictMembership | id:string, districtId:string, blockId:string | None. |
| BuildingDetails | buildingId:string | name:string, description:string; at least one must be present. |
| Use | id:string, buildingId:string, purpose:string | description:string. |
| Establishment | id:string, name:string, kind:string | description:string. |
| OperatesAt | id:string, establishmentId:string, buildingId:string | None. |

Optional description fields are omitted when absent or empty; null is never serialized. Unknown fields and duplicate keys are rejected.

### Canonical value rules

- format is exactly simulation.city.authoring; schemaVersion and baseSchemaVersion are integer 1; baseFormat is exactly simulation.city.project.
- baseDocumentId must equal the attached City v1 document ID. baseResultSha256 must equal its 64-character lowercase hexadecimal result digest.
- authoringDocumentId is a lowercase canonical UUID in hyphenated form. Entity and relation IDs are the lowercase exact type prefix plus a lowercase canonical UUID: district/, membership/, use/, establishment/, or operates-at/. Each ID is caller-allocated once and retained.
- City v1 references are exact existing IDs from the attached base file. No new geometry ID is admitted.
- A District name, BuildingDetails name, and Establishment name contain 1–120 Unicode scalar values when present or required. A Use purpose contains 1–80. Optional descriptions contain 1–2048. Text is valid Unicode already normalized to NFC, has no control characters, and has no leading or trailing whitespace. The writer emits non-ASCII characters as UTF-8 and escapes only quotation marks and reverse solidus.
- District classifications are optional unique sorted codes from: residential, commercial, artisan, industrial, administrative. An empty list is valid and means unclassified. Codes are stable data; localized display labels belong to presentation.
- Establishment kind is exactly shop or tavern. Use purpose is independent authored text and is never inferred from the Establishment kind.
- Every record array is sorted by its stable ID using ordinal comparison. Classification codes are ordinal-sorted. Duplicate typed IDs and duplicate District–Block or Establishment–Building edges are rejected.
- JSON is strict UTF-8 without BOM, compact, follows the field orders above, and ends with one LF. The profile v1 limit is 65,536 bytes and JSON depth 8. Duplicate properties, invalid UTF-8, noncanonical bytes, and unknown versions fail closed.

authoringSha256 is SHA-256 over the compact canonical UTF-8 encoding, without trailing LF, of the root object formed from all root fields in their listed order except authoringSha256. It therefore binds format, both schema identities, baseDocumentId, baseResultSha256, authoringDocumentId, and the complete authored object. The final file includes authoringSha256 as the last root field, uses lowercase hexadecimal, and must re-encode byte-for-byte. The digest detects accidental or stale content; it is not an authenticity signature.

### Pairing and compatibility

- The companion is applied only when the City v1 base and both base identity values match. City v1 resultSha256 continues to identify its canonical City object, including generator origin and materialized geometry.
- A City v1 file with no companion opens as a normal geometry-only City. Authoring becomes available through an explicit Create Authored Profile action.
- A mismatched, invalid, or unsupported companion is protected from overwrite and contributes no overlay to the candidate City. The valid City geometry remains browseable with a precise status explaining the companion problem. Authored inspectors and editing commands remain unavailable until a valid pair is attached. Offer an explicit action to open the known matching City/profile pair or select a compatible copy where known.
- The v1 codec remains closed and unchanged. Older City Studio versions can open the base .city.json and will not display the companion.
- A future companion schema version is an explicit migration, never an Open-time rewrite. Build and validate a migrated in-memory candidate first, preserve authoringDocumentId and compatible typed IDs, then atomically replace only after an explicit migration/Save action. On failure, retain the original companion. Older readers leave an unsupported companion untouched and can still open the City v1 base geometry-only.
- Save As, moving/renaming a pair, merging companion files, and automatic repair are outside this slice. Do not implement a second embedded schema-2 format in parallel.

## 4. Typed identity and cardinalities

| Concept / relation | Cardinality and rule |
| --- | --- |
| City profile → District | Zero or more. Each persisted District has a nonempty name and at least one membership. |
| District ↔ Block | One DistrictMembership points to exactly one District and one existing Block. A District has one or more memberships. A Block may belong to zero or more Districts, so authored block groups may overlap. Each exact District–Block pair may appear once. |
| BuildingDetails → Building | Zero or one authored details record per existing CityBuilding ID. The physical Building remains the City v1 footprint and lot reference. |
| Building → Use | A Building may host zero or more Uses. Each Use references exactly one existing Building and has one purpose. A Building may host two distinct uses. |
| Establishment ↔ Building via OperatesAt | An Establishment has zero or more premises; a Building has zero or more linked Establishments. Each OperatesAt row names exactly one existing Establishment and Building. Duplicate endpoint pairs are rejected. |
| Use ↔ Establishment | No direct relation in this slice. Creating or linking an Establishment never adds, removes, or edits a Building Use. |
| Tenancy / Ownership | Not represented or inferred. Party identity, temporal scope, occupancy and title/share rules need a separate contract. |

City v1 Building identity remains (baseDocumentId, CityBuilding ID). Authored identity is (authoringDocumentId, typed authored ID). Names, display order, seed, geometry, and parent IDs never derive authored IDs. Relation IDs remain stable across edits and Undo/Redo.

### Immutable command boundary

Domain commands are pure transformations over an exact CitySnapshot and AuthoringSnapshot. They receive all IDs from the caller; the command never silently allocates or regenerates IDs. Validation completes before publishing a new immutable authored revision. A rejected command leaves the active pair and all prior state intact.

| Command | Contract |
| --- | --- |
| CreateDistrict(districtId, name, classifications, initialMemberships) | initialMemberships is a nonempty sequence of caller-provided (membershipId, existingBlockId) pairs. Reject duplicate membership IDs, duplicate block IDs in this District, or unknown blocks. |
| LinkBlockToDistrict(membershipId, districtId, blockId) | Reject an existing exact District–Block pair, unknown IDs, and reused membership IDs. |
| UnlinkBlockFromDistrict(membershipId) | Reject removal when that membership is the District’s last membership. |
| DeleteDistrict(districtId, membershipIds) | Remove the District and exactly its listed memberships as one validated transaction. A partial edge deletion is rejected. |
| SetBuildingDetails(buildingId, name?, description?) | Add/edit/remove optional authored details for an existing Building only. |
| CreateUse(useId, buildingId, purpose) / EditUse(useId, purpose) / RemoveUse(useId) | Create/edit/remove one stable authored Use. |
| CreateEstablishment(id, name, kind, description?) / EditEstablishment(...) | Create/edit a shop or tavern record. |
| LinkEstablishmentToBuilding(relationId, establishmentId, buildingId) / UnlinkEstablishmentFromBuilding(relationId) | Add/remove one exact OperatesAt edge. No tenancy, title, runtime occupancy, or use mutation follows. |

## 5. Open, Save, stale-pair, and publication behavior

City 1 executable qualification remains a later Studio integration dependency. This semantic/profile and pure-domain/codec design does not wait for that qualification.

| Operation | Required behavior |
| --- | --- |
| Open a different valid City | First resolve unsaved work in the current pair through Save, Discard, or Cancel. Cancel keeps the current pair. If Save fails, abort the switch and keep the current pair and unsaved edits. After the user resolves it, publish the new City with a matching companion, or publish the valid City geometry-only when the companion is missing, stale, invalid, or unsupported. A stale companion never carries the previous authored overlay onto the new base. |
| Open an invalid new City file | Keep the current pair and its unsaved edits; show the City v1 decode error. Do not evaluate the adjacent companion. |
| Reload the current pair | Decode the candidate pair before publication. If City or companion loading fails, retain the last valid displayed pair and all unsaved edits; show an actionable error. Never partially publish. |
| Save the current pair | Capture the exact active pair and its authored revision. Revalidate the City and companion on disk immediately before replacement. Reject Save if the base file or companion changed since Open/last Save, if the in-memory callback refers to an older pair, or if the sidecar is mismatched/unsupported. Preserve the current displayed pair and unsaved edits, protect existing files, and report the conflict. |
| Successful Save | Validate the whole authored profile, write a temporary sibling, then atomically replace/create only the companion. Preserve the .city.json bytes. Update the sidecar’s disk baseline after commit; preserve selection, navigation trail, and Undo history for the active pair. |
| Open a replacement pair | Publish only after all applicable validation completes. Assign a new in-memory publication token and clear old selection, navigation trail, and Undo history. If the companion is absent or rejected, publish a new geometry-only pair and expose no authored overlay. |

Save compares the current base file digest with the digest captured when opened and verifies its City document ID/result digest. It also compares the sidecar’s current file digest with its last observed baseline; for a newly created companion, the expected baseline is absence. Acquire a no-sharing write handle or equivalent guard before the final check and atomic replacement. If another process has the file open in a way that prevents the guard, classify Save as a conflict/failure without replacing it. No automatic merge, rebind, or overwrite is permitted.

An active publication token binds the exact CitySnapshot instance, AuthoringSnapshot instance (or explicit absence), and session publication generation. Selection callbacks, map/list actions, navigation, commands, Save, Undo, and Redo must carry that token and reject if it is no longer active. Opening identical bytes again creates a new token; content hashes alone do not authorize an old callback. Each accepted command, Undo, and Redo publishes a new AuthoringSnapshot generation, so callbacks against the prior authored revision reject. Successful Save updates disk baselines without discarding the current in-memory pair or its undo history.

## 6. Undo, Save/reopen, and data preservation

Undo/Redo stores authored revisions only. It never calls the generator, mutates City v1 geometry, or reconstructs a footprint. Undo of an OperatesAt edit affects only that relation. Removing the last block from a District is rejected; deleting a District with its memberships is one transaction.

The acceptance workflow verifies:

- A named District with an initial block membership, existing BuildingDetails, two distinct Uses, one named shop/tavern Establishment, and one OperatesAt link.
- The exact City v1 file bytes, City result digest, document ID, origin, geometry arrays, and existing City v1 element IDs before and after all City 2 operations.
- Close and reopen of the valid pair preserves every authored ID and exact reference without regeneration.
- In the reopened session, unlink one premise and Undo that new edit. The exact relation and authored IDs return; the City v1 file and geometry remain unchanged.
- Additional focused cases for multiple premises, no linked premises, overlapping district groups, duplicate membership rejection, and last-membership rejection.

## 7. Implementation ownership and sequence

Pure domain and codec work can be implemented and tested in an isolated City-only checkpoint after this successor receives the required independent review and Release authorization. It does not need to touch Studio UI or wait on native City 1 qualification:

- City.Core: typed authored IDs/records, immutable AuthoringSnapshot, cardinality/reference rules, commands, and diagnostics. Keep City v1 generator, geometry types, and geometry validator unchanged.
- City.ProjectFiles: closed companion codec, canonical writer/reader, digest validation, and guarded atomic companion Save. Keep the v1 project codec and fixtures unchanged.
- City.Tests: domain, codec, v1 compatibility, and Save-failure coverage.
- City.Studio and City.Studio.Tests: later integration only, consuming the accepted City 1 selection/navigation API and active pair token. Keep this ownership separate from domain/codec work.
- Shared Viewport, Atlas shell/viewer, Simulation runtime, City v1 generation, and unrelated project/lock files are not owned by this slice.

## 8. Focused verification plan (not executed)

**Domain and identity**

- Caller-provided IDs survive create/edit/link/unlink, reorder, Save/Open, and Undo/Redo.
- CreateDistrict rejects no members, duplicate initial membership IDs, duplicate Block IDs for one District, and unknown blocks. District/Block pair uniqueness and last-membership protection are tested.
- Domain and codec tests prove multiple/overlapping district groups, multiple Uses per Building, many-to-many OperatesAt with unique endpoint pairs, and zero-premise Establishments.
- Rejected commands publish no partial revision. Every action against an old City/Authoring pair token is rejected, including reopening identical base and companion bytes.

**Codec and persistence**

- Golden City v1 documents for seeds 0, -1, 21, and 42 retain exact original bytes, IDs, origin, and geometry through City 2 domain, codec, Save/Open, and Undo tests.
- Companion shape/value tests cover every required and optional field, order, string normalization/limits, all five classification codes plus unclassified, UUID spelling, duplicates, invalid references, unsupported schema, malformed UTF-8/JSON, digest changes to each bound field, noncanonical bytes, byte/depth limits, and stale base ID/result digest.
- Open tests distinguish a new base with a rejected companion (new geometry-only pair) from a failed reload of the current pair (retain last valid authored state and unsaved edits).
- Save tests change the City base or sidecar on disk after Open and verify rejection before replacement, retention of current unsaved edits, and protection of the changed file. Test expected-absent sidecar becoming present before Save.
- Atomic replacement failures preserve the prior sidecar and current pair.

**Studio integration after City 1 consumer qualification**

- Run the first walkthrough above, including return navigation, Save/reopen, unlink, and Undo in the reopened session.
- Confirm map actions use existing City geometry only, district membership highlights existing blocks, and no district boundary or area is fabricated.
- Verify displayed statuses distinguish geometry-only, matching authored pair, stale companion, unsupported companion, failed current-pair reload, and failed Save.
- Exercise multiple and zero premises in focused UI cases.

No implementation, restore, build, tests, publish, Studio launch, or native acceptance was performed for this design revision.

## 9. Review and handoff state

Product Architect’s PASS recommendations are incorporated. Architecture General’s three exact-tip findings on the prior candidate have been addressed. The City 1 selection/navigation behavior remains a Studio integration dependency; City 1 executable qualification does not gate pure domain or codec work.

Submit this immutable successor for fresh Architecture General exact-tip review and Product Architect confirmation. City 2 implementation remains unauthorized pending the existing review/Release process. No SIMULATION_ARCHITECTURE.md, City product source, City v1 schema, lockfile, or test has been changed.
