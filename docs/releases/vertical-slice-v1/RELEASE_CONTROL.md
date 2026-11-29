# Simulation Vertical Slice v1 — Release Control

**Status:** OPEN — functional integration is progressing; the full native demo and distribution gates are not yet complete.
**Last reconciled:** 2026-11-29.
**Scope:** deliver one usable vertical demonstration from the official Simulation observation producer through the .NET Host and World Atlas, with standalone Dungeon and City viewers. City Foundation v1 is sufficient for City generation in this slice. City v2, optional generation expansion, Crypt v2, and unrelated UX polish are out of scope.

This public branch is a sanitized status mirror. The authoritative record remains local. Local-only candidate commits below are identifiers for coordination and are not accessible from this public branch.

## Checkpoint dashboard

| Checkpoint | Current state | Evidence and remaining gate |
| --- | --- | --- |
| LAB-OBS-A producer and encoder | Promoted in Core canonical at 3eaa62d98faf3fb68958588f04ef25a576ccd0a9. | Official producer artifacts are preserved in protected storage. Do not publish observation payloads or hashes. |
| Interactive .NET Host | Local-only candidate 4de1c67df74789b486ad797b59243190ce6023c4; independent exact-tip review PASS. | Locked restore, Release build, self-contained Windows x64 publish, CoreValidation cold/warm 1261/1261, scratch-root 7/7, and separate-process harness passed. Host-to-Atlas conformance also passed. Runtime qualification for the integrated release remains. |
| ATLAS-B / standalone World Atlas | Local-only candidate 7872d06e4359c0746ede80cfc8c964347796279d, tree faa2dabcdeac9e49a39cf87ced5de72d393c1176; independent exact-tip review PASS. | Attempt-18 locked solution restore passed on predecessor a28b1c26379ccbd148d3829b35a3322b2274a20e; six projects and 75 locked package entries resolved. Successor 7872d06e4359c0746ede80cfc8c964347796279d changes no restore inputs; its no-restore Release build passed with zero warnings/errors, full suite 54/54, official producer-pair reader test, and exact-tip review PASS. Integrated controls, selected-world return, and native end-to-end acceptance remain. |
| ATLAS-C Dungeon Viewer | Local-only component acceptance PASS. | User opened the approved Comb v1 fixture in World Atlas, verified visual content and integrity, and returned to Demo. Return to the selected live Simulation world is an integrated-flow gate. |
| City Foundation v1 | CLOSED — native acceptance PASS. | User accepted seeds 0, -1, 21, and 42; rendering, zoom, middle-button pan, Fit, map selection, map-to-list synchronization, Save and Load passed. Seeds 0 and -1 were saved and reopened in fresh processes; document identity, canonical result digest, seed, generator/version, origin, and layout were unchanged. List-to-map highlighting is deferred UX. |
| City Viewer | Local-only candidate `4806f31b3eb5174000f13aaa558799523e179068` / tree `2c725c91b28783ecaacb02466cb99c9a1159d80d`; design review PASS. | User-run attempt-03 reached NuGet RestoreTask across the eight-project graph, then native exit 1 with NU1004: Atlas Desktop/Tests locks omit the new City references, and global `win-x64` requests runtime targets absent from the RID-neutral City locks. All eight lockfiles and the approved package-cache inventory were unchanged; four project.assets files were created or updated and reconciled. No build/tests/review followed. The evidence-based lock/RID route remains pending separate bounded authorization; City is parked behind the active live-controls checkpoint. |
| NoSave Genesis evidence profile | Local-only tooling candidate `356b8e4ef2e87dd8798b848f8e82cebc6916de50` / tree `5de53c820b69cbd8b1178384b5b64f19f0b74ba9`; exact-tip review PASS / VALIDATED_CANDIDATE. | Focused suites passed 220 profile assertions, 18 Atlas-A tests and 69 package assertions. The official retained-package verifier passed integrity/source comparison/gates with two TRXs and all 17 originals unchanged; cold/warm each passed 1,261/1,261, with six profile gates and 194 inventory files. Product validation was not repeated; no push or promotion occurred. |
| Dungeon Crypt v1 | Native checks remain open and do not block the first demonstration. | A supported Comb v1 document already satisfies the initial Dungeon demonstration. Crypt v2 and optional Dungeon improvements remain deferred. |

## Architecture and ownership

- The official observation producer is the only source of approved real observations. The .NET Host captures each response body as bytes and passes those exact bytes to the Atlas reader/comparer for conformance.
- Host-to-Atlas conformance passed for Host 4de1c67df74789b486ad797b59243190ce6023c4, promoted producer 3eaa62d98faf3fb68958588f04ef25a576ccd0a9, and reviewed Atlas 7872d06e4359c0746ede80cfc8c964347796279d. The focused reader check passed 1/1; two sequential results preserved run identity, valid progression, and predecessor linkage; semantic output matched the producer control; Stop was acknowledged and the Host exited 0. Payloads, private manifests, and protected evidence remain private.
- Atlas Orchestrator is the sole owner of WorldAtlas source, projects, tests, fixtures, references, and lockfiles. City Viewer is implemented in the existing Atlas candidate; it is not a separate project or parallel Atlas worktree.
- Atlas consumes the exact pinned City.Core and City.ProjectFiles source trees plus required inherited build inputs. It does not import City Studio UI or its test project. Simulation UI Orchestrator retains City Foundation ownership.
- The NoSave Genesis population profile is additive and separate. CoreValidation/VSTest remains the TRX producer; the .NET 10 Host adds complementary gate and harness context. Existing Unity, Core/Lab 15-artifact, and Atlas profiles remain unchanged. The public profile names the population/protocol rather than a fixed commit.

## ATLAS-B recovery history and current disposition

The first recovery attempts did not establish a cause: some were wrapper/argument defects, and later attempts reached MSBuild restore-graph processing but returned exit 1 without a normal MSB/NU diagnostic. The existing attempt-17 binary log was replayed with native MSBuild and its structured replay API; that added project-context relationships but no root cause.

The user-operated attempt-18 script then ran the ordinary solution-level locked restore with SDK 10.0.404. Native restore exit was 0, all expected graph markers and six solution projects were recorded, and all 75 locked package entries were resolved. Seven lockfiles, six project-assets files, and the approved package-cache inventory remained unchanged. The script printed a property lookup error after recording the successful result: its report asked for a nonexistent marker name, while the correct marker was saved. No restore was repeated. This success does not explain the earlier failures.

Candidate a28b1c26379ccbd148d3829b35a3322b2274a20e initially had a review finding on the selected World label. The correction is local-only successor 7872d06e4359c0746ede80cfc8c964347796279d; the no-restore Release build, focused regression, full 54/54 suite, producer-pair test, and exact-tip review all passed. No product candidate was pushed or publicly promoted.

## Current City Viewer diagnostic

The City Viewer candidate is local-only at `4806f31b3eb5174000f13aaa558799523e179068` / tree `2c725c91b28783ecaacb02466cb99c9a1159d80d`. It preserves the exact pinned City.Core and City.ProjectFiles trees and approved fixtures. The sole authorized locked `win-x64` solution restore used the approved SDK, cache, and normal repository response-file/import path, without the prior output-redirection helper. It exited 1 at `_FilterRestoreGraphProjectInputItems`, before project restores materialized, and produced no MSB/NU root-cause diagnostic.

The original result and a separate read-only reconciliation are preserved locally. Seven lockfiles and eight project.assets states were unchanged or absent as before; the approved package cache and 42 pre-existing Dungeon `bin/obj` outputs were unchanged. The reconciliation corrected a wrapper inventory calculation and did not alter the original result. No Release build, tests, publish, independent exact-tip review, or City Viewer native acceptance occurred. At that checkpoint no further restore was authorized; the bounded user-assisted route is described in the later update below. Earlier City attempt-01 and ATLAS-B attempt-18 remain separate and do not explain this failure.

The first user launch of the prepared attempt-03 script stopped before its confirmation prompt because its `Directory.Build.rsp` check compared a bad raw-hash pin. Read-only comparison established that the working CRLF file normalizes to the exact reviewed candidate Git blob; there is no candidate drift. The corrected script checks the candidate and working Git blob identities, records the raw encoding/newline details, and retains the normal automatic MSBuild response-file behavior. Syntax validation and a separate non-restoring preflight passed for SDK 10.0.404, the exact candidate, the full eight-project graph, all lock hashes, approved package cache, and existing asset state. No restore was launched; attempt-03 remains unconsumed and the earlier restore failure is unexplained.

## NoSave Genesis profile status and applicability

The population-specific NoSave Genesis profile is validated locally at `356b8e4ef2e87dd8798b848f8e82cebc6916de50` / tree `5de53c820b69cbd8b1178384b5b64f19f0b74ba9`, based on `02051d1f971f131cc73b1c50976bbd96860c057b`. Independent exact-tip review returned PASS / VALIDATED_CANDIDATE. The correction binds the generated-asset transition to the same source tree and the successful locked restore, with strict asset → restore capture → Release-build capture order; invalid, missing or out-of-order bindings reject. Focused suites passed 220 profile assertions, 18 Atlas-A tests, 69 package assertions and `git diff --check`. The official retained-package verifier passed integrity, source comparison and gates with two TRXs; all 17 originals remain unchanged. Cold and warm records each passed 1,261/1,261; six profile gates passed and the inventory contains 194 files. No NoSave product validation was repeated, and there was no push or promotion. Existing Unity, Core/Lab 15-artifact and Atlas profiles remain unchanged.

The retained CoreValidation run manifest records 584 inputs; the generated `project.assets.json` change is handled by the reviewed profile-specific supersession record, bound to the unchanged tracked source snapshot and the later successful locked restore. The original and superseding identities remain distinct; the historical 15-artifact profile was not changed. Retained-package verification and independent review have passed for this profile.

## Current blockers and critical path

1. Atlas Orchestrator is preparing the isolated candidate for reviewed live controls on validated local baseline `7872d06e4359c0746ede80cfc8c964347796279d`, with the City Viewer candidate parked. Focused transitions, full regressions, exact-tip review, and native integrated acceptance remain.
2. The accepted Host, official producer, Atlas reader, and real producer/reader/Host conformance are ready inputs. The native integrated demonstration must show Day 1 paused, Day 2 TRIGO 450→480, Pause/Resume/speed, safe Stop, and return to the selected live world.
3. City Viewer attempt-03 exited 1 with NU1004. Architecture recommends reviewing a no-global-RID graph and narrowly updating only Atlas Desktop/Tests consumer locks, then validating the `win-x64` Desktop restore with RID removed from City ProjectReferences. No further restore or lock edit is authorized yet.
4. After live controls, resume the single-owner City integration slot, resolve the lock/RID contract, and complete locked restore, Release build/tests, exact-tip review, and native City open/return acceptance.
5. Finish supported-runtime qualification, the exact release manifest, and the required ANGLE notice. Public promotion of imported Dungeon source remains held for written redistribution rights.

### Public redistribution restriction

Public promotion of the imported Dungeon.Core and Dungeon.ProjectFiles source trees or binaries remains blocked until the rights holder or authorized representative supplies written rights documentation covering the exact source, public source publication, modification, application redistribution, and required attribution/conditions. Repository history consistent with in-project development is not itself a rights grant. Keep those components local; do not change repository visibility or publish to another remote. Functional local development remains authorized.

No production source, protected observation payload or hash, private evidence/log, workstation or account identity, or unpublished binary is included in this status document.

## City Viewer recovery and Atlas live session status — 2026-11-28

The City Viewer remains local-only at candidate 4806f31b3eb5174000f13aaa558799523e179068 / tree 2c725c91b28783ecaacb02466cb99c9a1159d80d, based on validated Atlas candidate 7872d06e4359c0746ede80cfc8c964347796279d. The addition contains City sources, fixtures, viewer code, solution references, shell transitions, and focused tests. WorldAtlas.Observations reader/comparer code is unchanged, so the prior exact-byte producer → Host → Atlas conformance remains applicable to that reader path. This does not accept City UI or live session controls.

The prior canonical locked win-x64 solution restore exited 1 at restore-graph filtering without a diagnostic MSB/NU cause. Locks and pre-existing assets remained unchanged; the approved package-cache inventory and Dungeon build outputs were preserved. No root cause is established, and no repeat restore has started.

A bounded PowerShell 7.6.9 user-session procedure is prepared but not executed. It verifies the exact candidate, SDK host identity, normal response file, eight-project solution/reference closure, City source pins and all eight lockfile hashes. It performs one locked win-x64 solution restore using the approved package cache and process-scoped temp/CLI-home values; it records the native exit before post-run reporting. It requires explicit user confirmation. The user action remains pending. Only a successful restore with complete locked assets and unchanged locks permits the candidate's Release build, focused City tests, full Atlas regression, exact-tip review, and native City Viewer acceptance.

Atlas currently provides recorded-observation selection/comparison, workspace navigation, map/entity selection, pan/zoom/Fit, and standalone City/Dungeon viewers. It has no live session start, Step, Pause, Resume/Play, speed, or Stop control. Existing tests cover readers, comparison projections, viewer selection and navigation; they do not cover a Host-driven live operation. After consumer validation, the single Atlas owner must connect the reviewed Host child protocol, implement the approved daily controls and safe shutdown, test transitions and regressions, and complete native integrated acceptance. No parallel City project or optional viewer work is authorized.

The accepted NoSave Genesis product candidate remains 4de1c67df74789b486ad797b59243190ce6023c4, with its product validation and independent review unchanged. Its separate population-profile tooling is being corrected after the package validator found machine-specific absolute paths in captured TRX stdout. A profile-only privacy projection is planned; existing profiles remain unchanged. The prior 211 TRX, 18 Atlas-A and 69 packager assertions predate this privacy edit. Corrected tests, retained-package verification and exact-tip review remain pending.

City Foundation is CLOSED/PASS, ATLAS-C component acceptance is PASS, and the first Dungeon demonstration can use an already-supported Comb v1 document. Crypt v1 native closeout is not on the first-demo critical path. Public promotion remains rights-gated for the imported Dungeon source trees; this status update contains no source, binary, private evidence, machine path, or protected observation data.

## Current next steps

1. User runs the prepared locked restore procedure at a safe time and provides its saved result.
2. If restore evidence reconciles, complete City candidate validation and exact-tip review.
3. Implement and validate Atlas live Host controls, then perform the real producer → Host → Atlas daily demonstration, selected-world return and safe shutdown.
4. Complete native City Viewer checks, supported-runtime qualification, release manifest, and required ANGLE notice.

## Current execution update — 2026-11-28

The first attempt-03 user launch stopped at preflight before the confirmation prompt; no restore process started, and the one-shot restore remains unconsumed. Its response-file check was defective: a 63-character raw-hash pin was compared against a Git checkout whose CRLF bytes normalize to the reviewed candidate's LF Git blob. Read-only comparison confirmed no candidate drift. The corrected script checks canonical candidate blob identity, records raw-byte details, and passed syntax parsing plus a separate `-PreflightOnly` run with exit 0. That run verified SDK 10.0.404, the complete eight-project graph, all lock hashes, approved cache and existing assets without starting restore. It also limits the RID-boundary assertion to the reviewed direct Atlas Desktop references and handles an empty process list. The locked `win-x64` restore is still pending; the earlier restore-graph failure remains unexplained.

After a reconciled successful restore, Atlas owns the next serialized validation steps: Release build, focused City tests, full Atlas regression, exact-tip review, package/publish qualification and native City document open/return acceptance. Existing producer → Host → Atlas reader conformance remains applicable to the unchanged reader path, but live session controls and native integrated demonstration remain unimplemented/untested. The Atlas shell still needs Host-backed initialization, daily Step, Pause/Resume, Slow/Normal/Fast scheduling, safe shutdown, and return from each document viewer to the selected live world.

The NoSave Genesis profile is now locally validated with independent exact-tip PASS and official retained-package PASS; all 17 originals remain unchanged. `_Garbage` completed this tooling assignment and is idle. The product candidate and its accepted validation remain unchanged; no product validation, push or promotion occurred.



## Current execution update — 2026-11-29

The user completed City Viewer attempt-03 on local candidate `4806f31b3eb5174000f13aaa558799523e179068` / tree `2c725c91b28783ecaacb02466cb99c9a1159d80d`. Native restore exited 1 after the complete eight-project graph reached NuGet RestoreTask. NU1004 establishes that the locked project inputs are inconsistent: Atlas Desktop/Tests locks do not include the newly added City references, and the global `win-x64` restore requests runtime targets absent from the RID-neutral City locks. This identifies the direct attempt-03 failure, not the root cause of earlier restore-graph failures.

The native exit and streams were recorded before a separate post-processing error in the report's asset-coverage calculation. Reconciliation confirmed eight unchanged lockfiles, unchanged approved package-cache inventory, four project.assets files created or updated, and all eight current assets matching their recorded post-attempt states. The tracked candidate source is unchanged. No build, tests, review, or restore retry was run.

Architecture reviewed a possible lock/RID correction route: evaluate the complete graph without a global RID, propose only the necessary Atlas Desktop/Tests lock updates while preserving RID-neutral City locks, review the exact delta, then validate the generic locked solution and the RID-scoped `win-x64` Desktop consumer. This route is not yet authorized or run.

To maintain progress, Release authorized the sole Atlas owner for the reviewed Host-backed live-controls checkpoint on validated local baseline `7872d06e4359c0746ede80cfc8c964347796279d`, leaving City parked. The assignment is active; at the latest report the owner was preparing the isolated checkout and preflight, and no implementation result is claimed yet. The Host candidate `4de1c67df74789b486ad797b59243190ce6023c4`, the official LAB-OBS-A producer, real producer/reader/Host conformance, and the NoSave profile candidate `356b8e4ef2e87dd8798b848f8e82cebc6916de50` retain their accepted or validated status. The NoSave profile's package verification and independent review passed; no accepted product validation was repeated. No push or promotion of these local-only candidates occurred.

City Foundation remains CLOSED/PASS; ATLAS-C component acceptance remains PASS. A supported Comb v1 document is sufficient for the first demo, so pending Crypt v1 native checks do not block execution. Public redistribution of imported Dungeon source remains rights-gated, and the ANGLE BSD-style notice is required before distributable packaging. This public status contains no source payloads, private run files, or workstation details.
