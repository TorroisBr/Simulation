# City Studio 2 — Authored Semantics Technical Design

**Status:** Documentation-only Save/recovery successor to `9a05158d3d5302bb8348c438712df8f9ffbd165a`. This revision addresses the remaining verification-handle sharing details while preserving the accepted stable-session/revision, destination, recovery, and City semantic contracts. Prepared for fresh exact-tip Architecture General review. No disk Save implementation or executable validation is authorized or claimed.

**Successor of:** `9a05158d3d5302bb8348c438712df8f9ffbd165a`, tree `2dc60a8016748da6ca0c85305846afca9a927045` (itself a Save/recovery successor to the accepted design at `3b802800fba4a858e2aedb747595a1133565ac43`).

**Approved product baseline:** 9aa6086a175177f24bed52a149ec7cc4573b3155, tree 0efb24b2bfe3b6ac4c3f16b831abe76e2163e27f.

## 1. Authority and review disposition

The approved City 2 roadmap asks for a named district and an establishment associated with an existing physical building, typed/stable IDs, reviewed cardinalities, minimal create/edit/link/unlink commands, compatible opening, and Save/reopen/Undo behavior that preserves City v1 geometry and IDs.

The accepted City v1 source baseline is 75d72047e56339382b10e39bd7fde941bec40291, tree 225475d8c8f5a6a3830d4204c10e53dcdebac8b3, with CityStudio subtree d01ba58e24c9b51dfc6e22854e54d70a75799665. Its domain contract is docs/architecture/vertical-slice/CITY_FOUNDATION_V1_DOMAIN.md. City.Core owns the immutable materialized geometry and City.ProjectFiles enforces the closed schema-1 canonical format, origin, IDs, and result digest. City 2 adds no writer path into that geometry contract.

The reviewed City Studio 1 design is 88db09a230e72a7726a251c668214354e3fa41c9, tree d85a9b84c07477e33e3c52a723c6f7ec343b5c95. Its snapshot-aware selection/navigation is an integration dependency for later City Studio UI work. City 1 executable qualification remains NOT_EXECUTED pending the approved consumer toolchain handoff; it does not block pure City 2 domain/codec work.

Product Architect reviewed the prior exact tip and returned PASS for roadmap fit. Its recommended first workflow and clarifications are incorporated here: use a versioned companion; permit overlapping block groups; require at least one block per persisted district; use optional controlled district classifications; keep physical Building, Use, and Establishment distinct; allow zero-to-many establishment premises; and keep title, tenancy, occupancy, and mandatory prices outside this slice. No product-owner decision is requested for those defaults. Reopen a product decision only if a single-file deliverable or exclusive geographic districts become a material requirement.

Architecture General reviewed the original City Studio 2 design tip `3b802800fba4a858e2aedb747595a1133565ac43` and returned PASS for pure domain/codec design and NEEDS_CHANGES for disk Save/recovery. This documentation-only successor addresses only the Save/recovery findings; it does not reopen the accepted City semantics or codec contract. The prior domain findings remain closed:

1. District membership is unique per exact District–Block pair. CreateDistrict receives caller-provided membership IDs and block IDs. Removing the last membership of a surviving district is rejected; deleting a district and its dependent membership edges is atomic.
2. The companion now has closed record shapes, canonical value rules, and a digest over its format/schema version, base identity/digest, authoring identity, and authored object, excluding only the digest field.
3. Selection, commands, and Undo/Redo bind to the exact active City/authoring snapshot pair. Open/Reload publishes a new document session only after candidate validation. Save captures a stable session/base identity plus an exact authored revision; it rejects external disk changes before replacement but may commit its captured revision while a newer revision is active in that same session.

The reviewed reports are Architecture General branch commit de5cf36bbbcdca6dbafcbf8da733704252230ad0 and Product Architect branch commit 6bf6de1a7698a3aada1d8bd7df76dcaf42f42f72. The later exact-tip codec review is recorded at Architecture report `9e8300981058fc9f24c948d58ccb412ca14b6d56`; Architecture subsequently accepted the independent seed 21/42 fixed references in status commit `f6149be47cff3862cee51e36473637adb56e8dec`. The source test-reference correction and hosted CI continuation remain a separate Release-coordinated assignment. This Save successor is prepared for fresh Architecture General review; prior Product Architect scope recommendations remain accepted and are not reopened.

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
| Save the current pair | Capture the stable open-document session ID, exact active City base identity, captured authored-revision token and canonical bytes, resolved destination-directory identity, and companion disk baseline (absent or volume/file ID plus digest and last-persisted authored-revision token). The active snapshot token is used to reject stale commands and callbacks; it does not make a newer authored revision in the same open session invalidate this Save. Use a held local-directory handle and leaf-relative names. A reparse-point base or companion entry is rejected without following it. When the captured baseline expects a companion, its guarded open must still identify the same file and digest; a missing or changed target never downgrades to an absent baseline. An expected-absent target that is present is a conflict. Preserve the active pair and edits on conflict. |
| Successful Save | Validate the captured authored revision and write its canonical bytes to a unique staging sibling in the bound directory. If the companion existed, move that exact guarded file to a unique recovery sibling using a no-overwrite rename, then publish the staged file to the companion leaf with another no-overwrite rename. The companion name can be briefly absent; the old bytes remain in the recovery sibling until the new target's identity and digest are verified. If publication fails, restore the old file only by no-overwrite rename to an absent target; otherwise enter `RecoveryRequired`. For an initially absent companion, publish with one no-overwrite rename. Only after postverification update the disk baseline and last-persisted authored-revision token to the captured revision, then remove the verified recovery sibling. If a newer revision became active in the same document session during Save, keep it active and unsaved. Preserve selection, navigation trail, and Undo history. |
| Recovery | If the destination is inaccessible, redirected, or cannot be classified by identity and digest, enter `RecoveryRequired`: retain unsaved authored edits, the prior baseline, and verified recovery/staging siblings; do not replace or delete any ambiguous entry. A matching recovery sibling found on a later open also requires explicit recovery handling; never silently discard it or treat it as a clean authored overlay. Restore the exact verified old file only by no-overwrite rename into a confirmed absent destination, then verify identity and digest before reconciling the baseline. |
| Open a replacement pair | Publish only after all applicable validation completes. Assign a new in-memory publication token and clear old selection, navigation trail, and Undo history. If the companion is absent or rejected, publish a new geometry-only pair and expose no authored overlay. |

### Windows Save protocol and guarantee boundary

Resolve the selected parent directory once and bind the open City pair to a retained handle for that resolved directory object, plus its volume serial and 128-bit file ID. Open the directory through `NtCreateFile` and retain that handle; Microsoft's contract for a non-null `OBJECT_ATTRIBUTES.RootDirectory` requires a directory handle obtained by a preceding `NtCreateFile` call. Require a local volume and NTFS file system; establish locality from the resolved volume/path information, not from the file-system name alone. If the selected directory path resolves through a junction or symbolic-link alias, show its final resolved path from `GetFinalPathNameByHandleW` and use only the opened directory object thereafter. Every City, companion, temporary, recovery, and staging name is a single leaf relative to this directory handle; do not rebuild an absolute path and resolve it again during Save. `NtCreateFile` supports a path relative to the directory handle in `OBJECT_ATTRIBUTES.RootDirectory`; `FILE_RENAME_INFO.RootDirectory` provides the corresponding destination directory for `SetFileInformationByHandle`. If the directory cannot be resolved, its identity cannot be queried, or the filesystem is outside the existing local NTFS boundary, fail closed before changing any file. [NtCreateFile relative names](https://learn.microsoft.com/en-us/windows/win32/api/winternl/nf-winternl-ntcreatefile) · [Final path from handle](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-getfinalpathnamebyhandlew) · [Volume information from handle](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-getvolumeinformationbyhandlew) · [FILE_RENAME_INFO RootDirectory](https://learn.microsoft.com/en-us/windows/win32/api/winbase/ns-winbase-file_rename_info)

Open the City base and any existing companion relative to the retained directory handle. Open each target leaf with `FILE_OPEN_REPARSE_POINT` and inspect its attributes without following it. A City base or companion entry that is itself a symbolic link, junction, mount point, or other reparse point is rejected before reading or replacing it. A redirected parent path is resolved once as described above; a redirected file entry is never followed. Retain the resolved directory handle and recheck its volume/file identity at final verification. Compare file identities as the pair `(VolumeSerialNumber, FileId)` returned by `GetFileInformationByHandleEx(FileIdInfo)`; use the identity only for this open transaction, and use the digest to verify content. The existing companion must have exactly one link, so a handle-relative rename cannot ambiguously move one of several names for the same file. [FILE_ID_INFO](https://learn.microsoft.com/en-us/windows/desktop/api/winbase/ns-winbase-file_id_info) · [CreateFile reparse handling](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-createfilew)

Open the City base relative to the directory handle with `OPEN_EXISTING`, `GENERIC_READ`, and `FILE_SHARE_READ`; hold it through commit. Open an existing sidecar relative to the same handle with `OPEN_EXISTING`, `GENERIC_READ | DELETE`, and `FILE_SHARE_READ`. This lets the Studio read and later rename the exact guarded object while denying ordinary new write/delete opens. If an existing handle prevents this open, fail before mutation. Hash both through their handles and compare them with the captured disk baselines. When verification requires reopening the guarded old companion, recovery file, or restored old destination, open the leaf without following reparse points using `GENERIC_READ` and `FILE_SHARE_READ | FILE_SHARE_DELETE` (and no `FILE_SHARE_WRITE`). This is compatible with the retained old-file guard: the verification reopen requests read access allowed by the guard, and its share mode allows the guard's read and delete access. The guard's own share mode still denies ordinary new delete opens, while omission of `FILE_SHARE_WRITE` denies ordinary new writers during these old/recovery-file checks. Verify the reopened name identifies the expected volume/file identity and digest, then close that transient verification handle before renaming, restoring, or deleting the respective file. Retain the actual guard through commit; never release it between final verification and its move. A missing, redirected, inaccessible, multi-link, or identity/digest-mismatched target aborts Save and preserves the current pair and edits.

Create the staged file using `NtCreateFile` relative to the directory handle with create-only disposition `FILE_CREATE`, `GENERIC_READ | GENERIC_WRITE | DELETE`, and `FILE_SHARE_READ`. Write canonical bytes, flush them, and retain the staged handle. For an existing sidecar, choose a unique recovery leaf such as `.<companion>.city2-recovery-<guid>`. Move the exact guarded sidecar handle to that leaf with `SetFileInformationByHandle(FileRenameInfo)` using the retained directory handle as `RootDirectory` and `ReplaceIfExists = FALSE`. If the name already exists, choose another unique leaf; never overwrite it. Reopen the recovery leaf without following reparse points using `GENERIC_READ` and `FILE_SHARE_READ | FILE_SHARE_DELETE`, confirm its identity and digest match the guarded old handle, and close this transient verification handle before the next rename. Then move the staged handle to the companion leaf with the same `FileRenameInfo` operation and `ReplaceIfExists = FALSE`. The no-overwrite rename is the commit boundary: a destination created after the old file was moved makes publication fail and remains untouched. The old bytes remain available in the recovery sibling. This two-rename protocol can leave the companion name briefly absent; it guarantees recoverable old bytes and no-overwrite publication, not uninterrupted visibility of the name. Require the existing Windows 10 version 1607 or later and local NTFS boundary. If the filesystem or operation does not support handle-relative no-overwrite rename, fail closed; do not use `ReplaceFileW`, POSIX replacement flags, or a check-then-replace sequence. [FILE_RENAME_INFO and no-overwrite behavior](https://learn.microsoft.com/en-us/windows/win32/api/winbase/ns-winbase-file_rename_info) · [SetFileInformationByHandle](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-setfileinformationbyhandle)

After staged publication succeeds, reopen the companion leaf relative to the same directory handle with `FILE_OPEN_REPARSE_POINT`, `GENERIC_READ`, and `FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE`. Require that it is a regular non-reparse file, that its `(VolumeSerialNumber, FileId)` equals the identity read through the still-open staged-file handle, and that its digest equals the encoded bytes. This sharing mode permits the verification reopen alongside the staged handle, which retains `GENERIC_READ | GENERIC_WRITE | DELETE`; the staged handle's own `FILE_SHARE_READ` continues to block ordinary new write/delete opens. Re-read the bound directory identity as well, then close the transient destination-verification handle before any recovery cleanup or further rename. Only after every check passes may the application update the companion disk baseline to this destination identity/digest and set the persisted authored-revision token to the revision captured at Save start. Verify the recovery sibling still names the guarded old identity and digest before deleting it by its held file handle. If cleanup fails, retain the recovery sibling and report cleanup pending without changing the confirmed Save result. If the destination name is inaccessible, redirected, resolves to another identity, or has an unexpected digest, enter `RecoveryRequired`; retain the recovery and staging siblings, leave the old baseline unchanged, and preserve all in-memory edits. Do not infer commit success from the staged handle alone.

The guarded handle binds the observed old file while it is moved to recovery. The staged file is then published only if the destination leaf is absent at the rename operation, so an unexpected file that appears at the final-check/commit boundary is not replaced. A cooperating second Studio writer cannot replace the guarded file through ordinary sharing-respecting opens. A deliberate actor using `FILE_RENAME_POSIX_SEMANTICS` or another mechanism that ignores sharing can still race; this protocol does not claim protection against that bypass. Windows does not document a path-based compare-and-swap by digest, so the guarantee is exact-handle preservation plus no-overwrite publication, with the short absent-name interval described above.

For a companion captured as absent, create and flush a unique staged sibling relative to the same directory handle, then publish it to the companion leaf with `FileRenameInfo`, the same `RootDirectory`, and `ReplaceIfExists = FALSE`. This single no-overwrite rename fails if another actor creates the leaf before commit and leaves that entry untouched. A redirected or unexpected entry is never followed or replaced; report the conflict and preserve current in-memory edits. Cross-volume fallback is not allowed.

If failure occurs before the old file is moved, the old destination remains in place. If staged publication fails after that move and the destination is confirmed absent, restore the exact old recovery file to the destination with `FileRenameInfo`, the bound directory handle, and `ReplaceIfExists = FALSE`. Reopen the restored destination without following reparse points using `GENERIC_READ` and `FILE_SHARE_READ | FILE_SHARE_DELETE`; verify the original `(VolumeSerialNumber, FileId)` and digest against the retained recovery guard, then close the transient verification handle before any later rename or delete. On verified recovery, reconcile the baseline to that original identity/digest and retain the pre-Save persisted authored-revision token. If the target appears before restore, or any destination/recovery identity or digest is inaccessible or ambiguous, report `RecoveryRequired`, retain the recovery and staging siblings, preserve current edits, and do not update the baseline or delete another file. If staged publication succeeded but postverification failed, keep the old recovery file and report `RecoveryRequired`; do not overwrite the destination to force a rollback. At startup, any surviving `.<companion>.city2-recovery-*` sibling is surfaced as recovery required rather than silently discarded or treated as a clean companion. A failure never discards the unsaved authored revision.

Keep four identities distinct. The **open-document session ID** is stable for one loaded City document session and changes only when Open/Reload replaces that session. The **active snapshot token** identifies the exact currently published City/authoring snapshot pair and changes whenever a command, Undo, Redo, Open, or Reload publishes a new snapshot; it authorizes UI actions and rejects stale commands. The **captured authored-revision token** and canonical bytes identify the immutable revision selected when Save begins. The **last-persisted authored-revision token** records which authored revision the verified disk baseline contains. Save captures the session ID, City base identity, captured revision token/bytes, and disk baseline. Commands may publish revision B while Save is writing revision A. A short session commit gate serializes only the stable session/base check, old-file move/new-file no-overwrite rename, postverification, and baseline update against Open/Reload replacing the session; bulk encoding and staging happen outside it. Commands, Undo, and Redo may publish newer snapshots while this gate is held. At the gate, require the same open-document session ID and City base identity; do not require the active snapshot token or authored revision to remain unchanged. A successful A commit records A's file identity, digest, and token as the disk baseline/last-persisted revision. If B is current, leave B active and unsaved. Dirty state is `active authored-revision token != last-persisted authored-revision token` within the same session/base. A stale command still rejects unless its exact active snapshot token is current. A successful recovery restores the previous disk baseline and last-persisted token because it restores the prior bytes; it does not mark the attempted Save revision clean.

This is a local Windows filesystem protocol, not a generalized transaction manager. It relies on documented Win32 sharing and same-volume no-overwrite rename behavior under the stated Windows/NTFS boundary. It does not claim that the companion name remains continuously present during the existing-file save, or make a power-loss durability promise beyond the explicit staged/recovery-file flush. See Microsoft's [CreateFile sharing-mode documentation](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-createfilew), [FILE_RENAME_INFO documentation](https://learn.microsoft.com/en-us/windows/win32/api/winbase/ns-winbase-file_rename_info), [SetFileInformationByHandle documentation](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-setfileinformationbyhandle), and [NTFS rename information](https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-fscc/4217551b-d2c0-42cb-9dc1-69a716cf6d0c).

An active publication token binds the exact CitySnapshot instance, AuthoringSnapshot instance (or explicit absence), and publication generation. Selection callbacks, map/list actions, navigation, commands, Undo, and Redo carry that token and reject if it is no longer active. Opening identical bytes again creates a new token; content hashes alone do not authorize an old callback. Each accepted command, Undo, and Redo publishes a new AuthoringSnapshot generation, so callbacks against the prior authored revision reject. Save instead captures the stable open-document session ID, exact City base, authored-revision token, canonical bytes, and disk baseline; a newer authored publication in that same session does not stale the captured Save. Successful Save updates the disk baseline for its captured revision without discarding the current in-memory pair or its undo history.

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

The pure domain and in-memory codec candidate is already isolated at `4e1849b7a0c10a89c1fde261290d87fbc63aec45`; Architecture General accepted its source corrections, and the independent seed 21/42 fixed references were subsequently accepted in status commit `f6149be47cff3862cee51e36473637adb56e8dec`. Preserve the accepted codec behavior without further changes. This successor designs a separate disk Save/recovery implementation boundary and does not authorize that implementation:

- City.Core: typed authored IDs/records, immutable AuthoringSnapshot, cardinality/reference rules, commands, and diagnostics. Keep City v1 generator, geometry types, and geometry validator unchanged.
- City.ProjectFiles: the existing candidate owns the closed in-memory companion codec, canonical writer/reader, digest validation, and City pairing. A later separately authorized disk Save component may use one same-directory no-overwrite rename for an absent companion and the reviewed Windows recovery protocol for an existing companion. Keep the v1 project codec and fixtures unchanged.
- City.Tests: the existing candidate owns domain, codec, and City v1 compatibility tests. A later disk Save checkpoint owns focused file-identity, replacement, recovery, and revision-state tests.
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
- Save tests change the City base or sidecar on disk after Open and verify rejection before moving the old companion, retention of current unsaved edits, and protection of the changed file. Test expected-absent sidecar becoming present before Save, and an expected-present sidecar becoming absent; neither case may silently change the captured baseline.
- Save an absent companion, make another authored edit, and Save again over the existing companion. Verify the second Save succeeds, the City v1 bytes remain unchanged, the new sidecar identity/digest becomes the disk baseline, and the old verified recovery sibling is removed only after postverification.
- Resolve a selected parent directory through a junction/symlink alias and verify the displayed final path and retained `NtCreateFile` directory handle identify the same local NTFS directory used for every sibling operation. A sidecar or City base leaf that is itself a reparse point is rejected without reading or following it. A multi-link sidecar is rejected before moving it. An unresolved, inaccessible, non-local, or non-NTFS directory fails before any mutation.
- After the old companion is moved to recovery and the staged file is published, verify the no-follow destination handle has the same volume serial and 128-bit file ID as the staged handle and the exact staged digest. Inject a name/identity mismatch and verify `RecoveryRequired`, unchanged disk baseline, retained old recovery bytes, and preserved authored edits.
- Begin Save at authored revision A, publish a newer revision B while staging is in progress, and complete A's commit in the same open-document session. Verify the disk baseline records A's file ID, digest, and revision token while the exact active snapshot for B remains active and unsaved. The changed active snapshot token must not abort Save A; stale user commands carrying A's token must still reject. Verify Open/Reload cannot replace the stable document session during the gated rename, verification, and baseline update, and that a different session/base detected before the gate aborts before moving the old companion.
- While the existing old-companion guard is held, reopen its leaf for verification using `GENERIC_READ` and `FILE_SHARE_READ | FILE_SHARE_DELETE`. Verify the reopen succeeds, sees the same file identity and bytes, and ordinary write/delete/replace opens remain blocked by the combined sharing checks; close the transient handle before moving the guard to recovery. Apply the same sharing and close-before-next-operation rule to recovery-file and restored-old-destination verification.
- While the staged handle remains open after publication with `GENERIC_READ | GENERIC_WRITE | DELETE` access and `FILE_SHARE_READ`, reopen the destination without following reparse points using `GENERIC_READ` and `FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE`. Verify the identity/digest, confirm the verification reopen succeeds while ordinary new write/delete opens remain blocked by the staged handle's restrictive share mode, and close the transient verification handle before recovery cleanup. Do not apply the no-`FILE_SHARE_WRITE` assertion to this staged-destination reopen.
- When staged publication fails after the old companion was moved and the destination is confirmed absent, restore the exact recovery file with a no-overwrite rename. Verify the original destination identity/digest and pre-Save persisted revision token are reconciled before the recovery sibling is considered resolved.
- Inject a file at the destination after the old file moves to recovery but before the staged no-overwrite rename. Verify publication fails, the unexpected destination is untouched, old bytes remain in recovery, the baseline does not advance, and authored edits remain unsaved. Also cover the old target changing at the final identity check before it is moved.
- Reopen a directory containing a matching recovery sibling from an interrupted Save. Verify City geometry remains browseable, no authored overlay is treated as clean, and recovery is surfaced for explicit resolution without overwriting or deleting either candidate.
- Inject recovery failures: destination reappears before no-overwrite restore, the destination is inaccessible, or the restored destination's identity/digest differs from the retained recovery handle. Verify recovery remains required, the original recovery sibling and current unsaved edits remain, and neither baseline nor persisted revision token advances.
- Race two Studio Saves. A second Save opened on the old baseline must either fail to acquire the guarded file before the first move, or observe the expected-present destination missing/changed during the move; it must never downgrade its baseline to absent or replace the first Save's new sidecar. In the opposite order, let the competing writer update the target before the stale Save acquires its guard; verify the stale Save rejects on identity/digest mismatch.
- Inject failure before the old file is moved, after it is moved to recovery, after staged publication, during postverification, and during recovery cleanup. Verify the old valid bytes remain at the destination or recovery sibling; the disk baseline changes only after destination identity/digest verification; cleanup failure leaves the recovery sibling; and current unsaved edits remain available. Expected-absent publication uses one no-overwrite rename.
- Verify unsupported filesystems or handle-relative rename fail closed with the old companion and unsaved edits preserved; do not use POSIX replacement flags or fall back to a check-then-replace sequence. A deliberately non-cooperating actor that uses `FILE_RENAME_POSIX_SEMANTICS` remains outside the sharing guarantee; tests and diagnostics must not claim otherwise.

**Studio integration after City 1 consumer qualification**

- Run the first walkthrough above, including return navigation, Save/reopen, unlink, and Undo in the reopened session.
- Confirm map actions use existing City geometry only, district membership highlights existing blocks, and no district boundary or area is fabricated.
- Verify displayed statuses distinguish geometry-only, matching authored pair, stale companion, unsupported companion, failed current-pair reload, and failed Save.
- Exercise multiple and zero premises in focused UI cases.

This revision changes only the technical-design document. No disk Save implementation, native filesystem operation, restore, build, test, product publication, Studio launch, or native acceptance was performed.

## 9. Review and handoff state

Product Architect’s product-scope recommendations and pure City semantics remain accepted. The pure domain/codec implementation candidate is `4e1849b7a0c10a89c1fde261290d87fbc63aec45`; Architecture General accepted its codec correction, and the independent seed 21/42 references were subsequently accepted in status commit `f6149be47cff3862cee51e36473637adb56e8dec`. The source test-reference correction and hosted CI continuation are separate from this Save design. Architecture General’s Save review of `3b802800fba4a858e2aedb747595a1133565ac43` identified destination-directory/entry binding, post-replacement file-identity verification, recovery baseline reconciliation, and exact authored-revision dirty-state findings. This documentation-only successor addresses those points and retains the prior local Windows/NTFS and sharing-bypass boundary. Submit this exact document successor for Architecture General review; no Product Architect semantic re-review is requested. City Studio 1 candidate `9191d5ea1b214cea02623fce17eeba54f3617ac0` has Architecture General exact-tip static PASS; its executable qualification remains pending the separate approved City SDK handoff. Do not request an equivalent City 1 review. City 1 selection/navigation remains an eventual Studio integration dependency; it is not part of this disk Save design.

Submit this immutable successor for fresh Architecture General exact-tip review; do not request an equivalent Product Architect semantic review. The current authorization covers only this documentation successor and the separately coordinated status/reference handoffs. Disk Save implementation, native filesystem operations, executable validation, City Studio integration, promotion, and product publication remain outside this assignment. No `SIMULATION_ARCHITECTURE.md`, City product source, City v1 schema, lockfile, or test has been changed.

