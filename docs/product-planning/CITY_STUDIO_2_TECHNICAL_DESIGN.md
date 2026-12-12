# City Studio 2 — Authored Semantics Technical Design

**Status:** Narrow design successor prepared for fresh exact-tip review. Predecessor `6843cd79006eb3110a654ef0b1ff5b082308729a` received Product Architect and Architecture General `NEEDS_CHANGES` for the missing District metadata edit and the Windows Save race, respectively. This successor addresses both findings. No City 2 implementation or executable validation is authorized or claimed.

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
| EditDistrict(districtId, name, classifications) | Replace the name and complete classification list of an existing District. An empty list clears its optional classifications. Preserve the exact district ID and every membership ID/link; do not recreate the district. Reject invalid values before publishing a revision. |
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
| Save the current pair | Capture the exact active pair and its authored revision. For an existing sidecar, acquire an exclusive destination handle before the final disk checks and keep it through the replacement operation. Revalidate the City and companion against their observed disk baselines. Reject Save if either changed, if the in-memory callback refers to an older pair, or if the sidecar is mismatched/unsupported. Preserve the current displayed pair and unsaved edits and report the conflict. |
| Successful Save | Validate the whole authored profile and write canonical bytes to a unique temporary sibling. If the companion is absent, publish it with a same-volume no-overwrite rename. If it exists, preserve a verified recovery copy and replace it through the held destination guard using `SetFileInformationByHandle(FileRenameInfoEx)` with the documented POSIX replacement flag. Preserve the .city.json bytes. Verify the resulting companion digest before updating its disk baseline; preserve selection, navigation trail, and Undo history for the active pair. |
| Open a replacement pair | Publish only after all applicable validation completes. Assign a new in-memory publication token and clear old selection, navigation trail, and Undo history. If the companion is absent or rejected, publish a new geometry-only pair and expose no authored overlay. |

### Windows Save protocol and guarantee boundary

The old no-sharing destination handle is retained through commit, but the commit API is changed to the Windows rename operation that supports this case. Open the City base with `CreateFileW(OPEN_EXISTING, GENERIC_READ, shareMode: FILE_SHARE_READ)` and hold it through commit; this permits other readers while denying new write/delete opens that would conflict. Open the existing sidecar with `CreateFileW(OPEN_EXISTING, GENERIC_READ, shareMode: 0)`. Its no-sharing handle excludes other ordinary opens of that file until the handle closes. Hash both through their handles, compare them with their observed digests/identities, and retain the handles through commit; never release the sidecar handle after the final check and before replacement.

Write the replacement to a unique same-directory temporary file opened with `CreateFileW(CREATE_NEW, GENERIC_READ | GENERIC_WRITE | DELETE, shareMode: FILE_SHARE_READ)`; flush it and retain its handle. For an existing sidecar, create a unique recovery sibling with `CREATE_NEW`, copy the observed bytes through the guarded destination handle, flush the recovery file, and verify its digest. Re-hash the guarded destination handle immediately before commit. Then call `SetFileInformationByHandle` on the temporary-file handle with `FileRenameInfoEx` and both `FILE_RENAME_REPLACE_IF_EXISTS` and `FILE_RENAME_POSIX_SEMANTICS`. Microsoft's Windows rename contract says this combination replaces the named destination even when it has open handles; handles to the replaced object remain valid, while future opens of the name see the replacement. This lets the destination guard remain held across the same-volume name replacement rather than releasing it for `ReplaceFileW` to reopen the target. Require Windows 10 version 1607 or later and local NTFS for this existing-target path. If the filesystem or operation does not support it, fail closed and retain the old destination and unsaved edits; do not fall back to a check-then-`ReplaceFileW` sequence.

This guard protects the interval against ordinary file opens and replacement APIs that honor Windows sharing modes, including another City Studio writer. If a competing writer acquires the guard first and changes the sidecar, this Save cannot acquire its own guard; after the competing writer closes it, a retry compares the new digest with the captured baseline and rejects without overwriting it. If this Save acquires the guard first, an ordinary competing open/write/delete/replace is rejected by Windows sharing checks until commit completes. The documented POSIX rename flag intentionally permits replacement despite open handles; a non-cooperating actor that deliberately uses that same bypass can still race. Windows does not document a path-based compare-and-swap by digest, so this protocol does not claim protection from such a deliberate bypass or from writes in another mechanism that ignores share modes. The implementation and acceptance tests must state this boundary rather than describe the operation as universal exclusion.

For a missing companion, write and flush a unique temporary sibling using the same source-handle access/share mode, recheck that the destination is still absent, then call `SetFileInformationByHandle` on the temporary handle with `FileRenameInfoEx` and no replacement flags. The same-volume rename is no-overwrite: if another actor creates the destination before this operation, the operation fails and leaves that file untouched. Cross-volume fallback is not allowed.

After either rename attempt, inspect the destination, held handles, and temporary/recovery siblings by digest. For existing-target replacement, success is confirmed by hashing through the still-open temporary handle, which now names the published file; the old destination guard still refers to the replaced object until released. Only then update the sidecar baseline and clean up the recovery sibling. If the rename fails and the destination still has its prior digest, classify Save as failed, retain the active in-memory edits, and keep the previous valid file. If the destination is absent, restore the recovery copy only with a same-volume no-overwrite rename; if another file has appeared, do not replace it. If the destination has any other digest or the operation outcome cannot be classified, preserve the in-memory edits and all recovery siblings, report recovery required, and do not automatically overwrite or delete any candidate. A failure before publication leaves the old destination untouched. A failure during or after replacement never discards the unsaved authored revision; the recovery copy or verified destination preserves the prior valid bytes.

This is a local Windows filesystem protocol, not a generalized transaction manager. It relies on the documented Win32 sharing and rename behavior, same-volume operations, and the stated Windows/NTFS support boundary. It makes no power-loss durability promise beyond the explicit temporary/recovery-file flush. See Microsoft's [CreateFile sharing-mode documentation](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-createfilew), [FILE_RENAME_INFO documentation](https://learn.microsoft.com/en-us/windows/win32/api/winbase/ns-winbase-file_rename_info), [rename flags including POSIX replacement](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/ntifs/ns-ntifs-_file_rename_information), and [SetFileInformationByHandle documentation](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-setfileinformationbyhandle).

An active publication token binds the exact CitySnapshot instance, AuthoringSnapshot instance (or explicit absence), and session publication generation. Selection callbacks, map/list actions, navigation, commands, Save, Undo, and Redo must carry that token and reject if it is no longer active. Opening identical bytes again creates a new token; content hashes alone do not authorize an old callback. Each accepted command, Undo, and Redo publishes a new AuthoringSnapshot generation, so callbacks against the prior authored revision reject. Successful Save updates disk baselines without discarding the current in-memory pair or its undo history.

## 6. Undo, Save/reopen, and data preservation

Undo/Redo stores authored revisions only. It never calls the generator, mutates City v1 geometry, or reconstructs a footprint. Undo of an OperatesAt edit affects only that relation. Removing the last block from a District is rejected; deleting a District with its memberships is one transaction.

The acceptance workflow verifies:

- A named District with an initial block membership, existing BuildingDetails, two distinct Uses, one named shop/tavern Establishment, and one OperatesAt link.
- Edit the District name and classification list, then clear the classifications. Verify the same District ID and exact membership IDs/links remain and the City v1 bytes, digest, origin, geometry, and IDs are unchanged.
- The exact City v1 file bytes, City result digest, document ID, origin, geometry arrays, and existing City v1 element IDs before and after all City 2 operations.
- Close and reopen of the valid pair preserves every authored ID and exact reference without regeneration.
- In the reopened session, unlink one premise and Undo that new edit. The exact relation and authored IDs return; the City v1 file and geometry remain unchanged.
- Additional focused cases for multiple premises, no linked premises, overlapping district groups, duplicate membership rejection, and last-membership rejection.
- A rejected EditDistrict leaves the prior authored revision unchanged; successful name/classification edits and classification clearing preserve all District membership identities and edges.

## 7. Implementation ownership and sequence

Pure domain and codec work can be implemented and tested in an isolated City-only checkpoint after this successor receives the required independent review and Release authorization. It does not need to touch Studio UI or wait on native City 1 qualification:

- City.Core: typed authored IDs/records, immutable AuthoringSnapshot, cardinality/reference rules, commands, and diagnostics. Keep City v1 generator, geometry types, and geometry validator unchanged.
- City.ProjectFiles: closed companion codec, canonical writer/reader, digest validation, and guarded companion Save. Use no-overwrite atomic name publication when the companion is absent; use the reviewed Windows replacement/recovery protocol when it exists. Keep the v1 project codec and fixtures unchanged.
- City.Tests: domain, codec, v1 compatibility, and Save-failure coverage.
- City.Studio and City.Studio.Tests: later integration only, consuming the accepted City 1 selection/navigation API and active pair token. Keep this ownership separate from domain/codec work.
- Shared Viewport, Atlas shell/viewer, Simulation runtime, City v1 generation, and unrelated project/lock files are not owned by this slice.

## 8. Focused verification plan (not executed)

**Domain and identity**

- Caller-provided IDs survive create/edit/link/unlink, reorder, Save/Open, and Undo/Redo. EditDistrict changes only District metadata, including clearing classifications; district and membership IDs/links remain byte-for-byte identical in the authored records.
- CreateDistrict rejects no members, duplicate initial membership IDs, duplicate Block IDs for one District, and unknown blocks. District/Block pair uniqueness and last-membership protection are tested.
- Domain and codec tests prove multiple/overlapping district groups, multiple Uses per Building, many-to-many OperatesAt with unique endpoint pairs, and zero-premise Establishments.
- Rejected commands publish no partial revision. Every action against an old City/Authoring pair token is rejected, including reopening identical base and companion bytes.

**Codec and persistence**

- Golden City v1 documents for seeds 0, -1, 21, and 42 retain exact original bytes, IDs, origin, and geometry through City 2 domain, codec, Save/Open, and Undo tests.
- Companion shape/value tests cover every required and optional field, order, string normalization/limits, all five classification codes plus unclassified, UUID spelling, duplicates, invalid references, unsupported schema, malformed UTF-8/JSON, digest changes to each bound field, noncanonical bytes, byte/depth limits, and stale base ID/result digest.
- Open tests distinguish a new base with a rejected companion (new geometry-only pair) from a failed reload of the current pair (retain last valid authored state and unsaved edits).
- Save tests change the City base or sidecar on disk after Open and verify rejection before replacement, retention of current unsaved edits, and protection of the changed file. Test expected-absent sidecar becoming present before Save.
- Save an absent companion, make another authored edit, and Save again over the existing companion. Verify the second Save succeeds, the City v1 bytes remain unchanged, and the new sidecar digest becomes the disk baseline.
- Open the existing companion with its no-sharing destination handle, pause after the final digest check, and attempt an ordinary competing write, delete, or `ReplaceFileW` operation. Verify the competing operation receives a sharing conflict and leaves the observed target unchanged; then verify `FileRenameInfoEx` with the two specified flags replaces it while the guard remains open. Confirm the old guard still reads the old bytes and the retained source handle reads the new canonical bytes.
- Race a second Studio Save that was opened on the old baseline. Verify it cannot acquire the no-sharing destination handle while the first Save holds it. After the first commit releases the guard, the second Save acquires the handle, observes the changed digest, rejects, preserves its unsaved authored edits, and does not replace the first Save's valid sidecar. In the opposite interleaving, let a competing writer acquire the guard first, change the target, and close it; verify the stale Save then rejects at its final digest check. These two orders exercise the check/commit boundary without releasing the guard.
- Inject rename failure before publication, after the old companion is copied, and at each observable destination/temp/recovery state. Verify the previous valid sidecar remains at the destination or in the recovery sibling, the current in-memory pair and unsaved authored revision remain available, and no unexpected target is automatically overwritten. Expected-absent publication remains atomic and no-overwrite.
- Verify unsupported filesystems/rename flags fail closed with the old companion and unsaved edits preserved; do not fall back to a check-then-replace sequence. A deliberately non-cooperating actor using `FILE_RENAME_POSIX_SEMANTICS` can bypass the open-handle guard and is outside the guarantee; tests and diagnostics must not claim otherwise.

**Studio integration after City 1 consumer qualification**

- Run the first walkthrough above, including return navigation, Save/reopen, unlink, and Undo in the reopened session.
- Confirm map actions use existing City geometry only, district membership highlights existing blocks, and no district boundary or area is fabricated.
- Verify displayed statuses distinguish geometry-only, matching authored pair, stale companion, unsupported companion, failed current-pair reload, and failed Save.
- Exercise multiple and zero premises in focused UI cases.

No implementation, restore, build, tests, publish, Studio launch, or native acceptance was performed for this design revision.

## 9. Review and handoff state

Product Architect’s product-scope recommendations are incorporated; its exact-tip review of predecessor `6843cd79006eb3110a654ef0b1ff5b082308729a` returned NEEDS_CHANGES because District metadata editing was missing. Architecture General’s exact-tip review of that same predecessor returned NEEDS_CHANGES because destination exclusivity conflicted with Windows replacement and releasing it left a race. This successor restores pure EditDistrict and defines a guarded Windows handle-based rename/recovery protocol, its bounded guarantee, and focused acceptance cases. Both reviewers are asked to review this exact successor. City Studio 1 candidate `9191d5ea1b214cea02623fce17eeba54f3617ac0` has Architecture General exact-tip static PASS; its restore/build/tests/publish/native acceptance remain NOT_EXECUTED pending the approved City SDK handoff. Do not request another equivalent City 1 review. The City 1 selection/navigation behavior remains a Studio integration dependency; City 1 executable qualification does not gate pure domain or codec work.

Submit this immutable successor for fresh Architecture General exact-tip review and Product Architect confirmation. City 2 implementation remains unauthorized pending the existing review/Release process. No SIMULATION_ARCHITECTURE.md, City product source, City v1 schema, lockfile, or test has been changed.
