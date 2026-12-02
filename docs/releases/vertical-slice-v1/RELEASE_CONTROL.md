# Simulation Vertical Slice v1 — Release Control

**Status:** OPEN — functional integration is progressing; the full native demo and distribution gates are not yet complete.
**Last reconciled:** 2026-12-02.
**Scope:** deliver one usable vertical demonstration from the official Simulation observation producer through the .NET Host and World Atlas, with standalone Dungeon and City viewers. City Foundation v1 is sufficient for City generation in this slice. City v2, optional generation expansion, Crypt v2, and unrelated UX polish are out of scope.

This public branch is a sanitized status mirror. The authoritative record remains local. Local-only candidate commits below are identifiers for coordination and are not accessible from this public branch.

## Checkpoint dashboard

| Checkpoint | Current state | Evidence and remaining gate |
| --- | --- | --- |
| LAB-OBS-A producer and encoder | Promoted in Core canonical at 3eaa62d98faf3fb68958588f04ef25a576ccd0a9. | Official producer artifacts are preserved in protected storage. Do not publish observation payloads or hashes. |
| Interactive .NET Host and Atlas live controls | The separately authorized headless DayTenOnly RunOnce passed one continuous Day 1–10 exchange with identity and predecessor continuity, acknowledged Stop, exit 0, graceful reaping, stderr drain, and cleanup. The earlier Day 5→6 fault remains unexplained; native Atlas UI acceptance is still incomplete. | Core product candidate `0d19f91094beff0313f1234b1e5a5e1bed0fdc53` / tree `9e83c97f5baefc4a48bf69c6a5e80c3d7015b182` and reviewed harness-only candidate `f37922b34f8e3939593f7e5067e68b64a2a7c172` / tree `9fa8bf60f68a33c479f5a8ca667c093c0c597b3b` remain local-only. Exact-tip review, 98 synthetic harness cases, real no-launch ValidateOnly, and publication/inventory checks passed. Earlier Genesis-response attempts were inconclusive and are retained as history; the latest RunOnce is the Day 1–10 pass. Core promotion remains held; Unity EditMode/Smoke are deferred; no further Host launch is authorized. | Complete native live-controls/shutdown acceptance, then open the serialized City Viewer integration slot. |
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

1. Atlas live-controls candidate `453f631d383c51cd5174a4a830f42b26ef8c5088` has Release build, focused 3/3, full 69/69 and exact-tip review PASS; verified local Host composition is confirmed. Native Start and manual Step reached Day 2 TRIGO 450→480, but Resume ran to Day 5 then faulted with `advance-unsuccessful`; the UI reported stale last-validated state. The root cause is unknown and no promotion occurred.
2. The earlier direct Host run progressed through Day 5, then failed on the attempted Day 6 advance with `advance-unsuccessful` / `RuntimeFaulted`; the cause remains unknown. A separate authorized DayTenOnly run with reviewed harness `f3d079261b284caa619853bcd6ad9695a50c8b66` stopped at GenesisResponse before a daily boundary, recording only generic RunFailure and empty stderr; the child exited 0 and was reaped, with no Stop or observation. The newer reviewed harness `a7a4c02ccba9116115d43574985fed0ce85d5be5` passed its 43-case privacy SelfTest and exact-tip review. One invocation stopped before Process.Start because the fresh evidence/scratch child DACLs were inherited but not protected. A subsequent authorized run passed with explicitly protected roots, then validated Genesis framing, ID, status and body presence but returned Day 1 `BoundaryMismatch`. The closed category covers observationIndex parse failure or mismatch in absoluteDay, completedSequence, previousDigest, or observationIndex; the exact predicate is unknown. No daily boundary, Day 10 progression or Stop was captured. The child exited 0 and was reaped, stderr draining completed without raw persistence, and scratch cleanup passed. This does not establish whether the produced body or expected contract is wrong and does not resolve the earlier Day 5→6 fault. The run authorization is consumed; further launch needs fresh direct user authorization. Core promotion remains held.
3. Producer, Host, and Atlas reader conformance remains PASS for the accepted real observation path. The native session still must demonstrate stable daily progression and return to the selected live world.
4. City Viewer candidate `4806f31b3eb5174000f13aaa558799523e179068` remains parked after attempt-03 NU1004. The reviewed lock/RID resolution requires its own bounded authorization before another restore or lock change.
5. Complete supported-runtime qualification and the release manifest; include the ANGLE BSD-style notice before a distributable package. Public redistribution of the imported Dungeon source trees remains rights-gated.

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

1. Obtain separate bounded authorization for an instrumented reproduction of the Resume fault, capturing per-advance request identity/boundary/status, Host stderr tail, child PID/exit, and close/disposal timing; the root cause remains unknown.
2. After a separately authorized native run, complete Pause/Resume, safe Stop, close-during-live-request, and return-to-selected-world acceptance. The prior launch verified Start and one manual Step only.
3. Resume the serialized City Viewer slot only after live controls are ready, with a separately reviewed lock/RID route and the required consumer validation.
4. Complete supported-runtime qualification, release manifest and ANGLE notice packaging; keep public Dungeon redistribution blocked until written rights documentation is obtained.

## Current execution update — 2026-11-28

The first attempt-03 user launch stopped at preflight before the confirmation prompt; no restore process started, and the one-shot restore remains unconsumed. Its response-file check was defective: a 63-character raw-hash pin was compared against a Git checkout whose CRLF bytes normalize to the reviewed candidate's LF Git blob. Read-only comparison confirmed no candidate drift. The corrected script checks canonical candidate blob identity, records raw-byte details, and passed syntax parsing plus a separate `-PreflightOnly` run with exit 0. That run verified SDK 10.0.404, the complete eight-project graph, all lock hashes, approved cache and existing assets without starting restore. It also limits the RID-boundary assertion to the reviewed direct Atlas Desktop references and handles an empty process list. The locked `win-x64` restore is still pending; the earlier restore-graph failure remains unexplained.

After a reconciled successful restore, Atlas owns the next serialized validation steps: Release build, focused City tests, full Atlas regression, exact-tip review, package/publish qualification and native City document open/return acceptance. Existing producer → Host → Atlas reader conformance remains applicable to the unchanged reader path, but live session controls and native integrated demonstration remain unimplemented/untested. The Atlas shell still needs Host-backed initialization, daily Step, Pause/Resume, Slow/Normal/Fast scheduling, safe shutdown, and return from each document viewer to the selected live world.

The NoSave Genesis profile is now locally validated with independent exact-tip PASS and official retained-package PASS; all 17 originals remain unchanged. `_Garbage` completed this tooling assignment and is idle. The product candidate and its accepted validation remain unchanged; no product validation, push or promotion occurred.



## Current execution update — 2026-11-29

The user completed City Viewer attempt-03 on local candidate `4806f31b3eb5174000f13aaa558799523e179068` / tree `2c725c91b28783ecaacb02466cb99c9a1159d80d`. Native restore exited 1 after the complete eight-project graph reached NuGet RestoreTask. NU1004 establishes that the locked project inputs are inconsistent: Atlas Desktop/Tests locks do not include the newly added City references, and the global `win-x64` restore requests runtime targets absent from the RID-neutral City locks. This identifies the direct attempt-03 failure, not the root cause of earlier restore-graph failures.

The native exit and streams were recorded before a separate post-processing error in the report's asset-coverage calculation. Reconciliation confirmed eight unchanged lockfiles, unchanged approved package-cache inventory, four project.assets files created or updated, and all eight current assets matching their recorded post-attempt states. The tracked candidate source is unchanged. No build, tests, review, or restore retry was run.

Architecture reviewed a possible lock/RID correction route: evaluate the complete graph without a global RID, propose only the necessary Atlas Desktop/Tests lock updates while preserving RID-neutral City locks, review the exact delta, then validate the generic locked solution and the RID-scoped `win-x64` Desktop consumer. This route is not yet authorized or run.

Release authorized the sole Atlas owner to integrate the reviewed Host-backed live controls on validated local baseline `7872d06e4359c0746ede80cfc8c964347796279d`, leaving City parked. Candidate `7b426726fa9362e4b25510b0c0446ef596375aff` / tree `c4f10209008251158f07d9694466b92cae85b377` passed locked restore and Release build (0 warnings/errors), focused tests 12/12, the full suite at 65 passed/0 failed/1 conditional case not run, and separate producer-reader conformance 1/1. The independent review found no source defect but remains NEEDS_CHANGES pending actual Host child-process integration and native desktop acceptance. The approved Host publication has passed read-only source binding, runtime, inventory, and executable-identity checks; its 194-file publish is not yet composed in the fixed Atlas `LabHost/` location. The user authorized only the minimum private artifact handoff; no files have been copied yet. The Host candidate `4de1c67df74789b486ad797b59243190ce6023c4`, official LAB-OBS-A producer, real producer/reader/Host conformance, and NoSave profile candidate `356b8e4ef2e87dd8798b848f8e82cebc6916de50` retain their accepted or validated status. No accepted product validation was repeated; no push or promotion occurred.

City Foundation remains CLOSED/PASS; ATLAS-C component acceptance remains PASS. A supported Comb v1 document is sufficient for the first demo, so pending Crypt v1 native checks do not block execution. Public redistribution of imported Dungeon source remains rights-gated, and the ANGLE BSD-style notice is required before distributable packaging. This public status contains no source payloads, private run files, or workstation details.


## Host and NoSave source promotion gates — 2026-11-29

The locally validated Host candidate 4de1c67df74789b486ad797b59243190ce6023c4 and NoSave evidence-profile candidate 356b8e4ef2e87dd8798b848f8e82cebc6916de50 share current public Core canonical base 02051d1f971f131cc73b1c50976bbd96860c057b; their committed changes are disjoint (24 Host paths, five tooling paths). The Host worktree contains unrelated local settings and generated output that must stay outside a clean integration.

Architecture review found a specific Unity validation gap for the Host changes: full EditMode and official Smoke must be run on the candidate inputs because shared Unity Core source and assembly metadata changed. Earlier EditMode/Smoke runs cover different inputs. The accepted Host .NET restore/build, CoreValidation cold/warm, scratch-root tests, self-contained publish, and separate-process harness remain applicable; do not repeat them without an input change or concrete review finding. The evidence profile is tooling-only, so Unity EditMode/Smoke do not apply to its files.

Before promotion, the combined tip still needs the real NoSave package verifier with legacy profile coverage preserved, the documented generated-assets binding, diff-check, independent exact-tip review, a factual State update, and refreshed canonical ancestry. No combined candidate, those Unity runs, combined package verification, push, or promotion is claimed yet. The Host and profile diffs contain no Dungeon source, restricted binary, or ANGLE; the separate Dungeon rights hold does not block these source changes. The Host binary remains local.

## Current release update — 2026-11-29

The combined .NET 10 Host and NoSave profile Core candidate is local-only at `373df3c9de96a0190ffa64d13cbe57bc1490dacd` / tree `7ad917c2977e104af43b7b26bb4e8b097bc81332`, based on Core canonical `02051d1f971f131cc73b1c50976bbd96860c057b`. Independent exact-tip review passed. Matching-input Unity EditMode passed 3,327/3,327, official Smoke passed 5/5, and the retained NoSave package verifier passed; tooling suites passed 220 TRX, 69 packager, and 18 Atlas-A assertions. Accepted Host product validation was not repeated. No push or promotion occurred.

Atlas shutdown successor `453f631d383c51cd5174a4a830f42b26ef8c5088` / tree `b753804dc6502fb0d14b275495c3dc63aae5da44` is local-only, with build, focused 3/3, full 69/69 and independent exact-tip review PASS. The user-authorized private composition check confirmed the pinned Host identity at the reviewed package location; exact machine paths and binary digests remain private. Native Start returned paused Day 1; manual Step showed Day 2 TRIGO 450→480. Resume began automatic progression, reached Day 5, and faulted with `advance-unsuccessful`; the UI marked the last validated observation stale. The window closed after the fault, and a later Computer Use inventory no longer reported the Atlas app. That inventory did not capture the Host child PID or exit, so child reaping is unresolved. Atlas's existing protocol accepts `advance-unsuccessful`; its controller faults on any advance status other than `captured`, marks the last validated cut stale, and Resume continues issuing advances while Running. This explains the UI transition and progression, not the Host-side failure. The protocol reply contains no failure detail, and this native run captured no Host stderr, per-advance trace, PID/exit or close/disposal timing. Closing during an in-flight request and the underlying cause remain unverified. No relaunch, source change, push, or promotion is claimed.

LAB-OBS-A producer/encoder, ATLAS-B reader and real producer/reader/Host conformance remain accepted as recorded. City Foundation v1 is CLOSED/PASS; ATLAS-C component acceptance and Return-to-Demo are PASS. City Viewer remains parked behind the serial Atlas slot and its separate locked-restore/RID contract. Public promotion remains blocked for imported Dungeon source pending written redistribution rights; include the ANGLE BSD-style notice before distribution. No protected observations, hashes, private evidence, workstation paths, binaries, or restricted source were published.


## Bounded Host diagnostic disposition — 2026-11-29

The corrected direct Host reproduction reached valid Days/sequences 1/1 through 5/5. The next request from the accepted 5/5 boundary toward Day 6 returned `advance-unsuccessful` without a cut. The Host exited 1 with empty stderr and was reaped without a forced kill. This confirms the failure is in the direct Host/Core path rather than solely in Atlas UI handling; it does not identify the underlying runtime cause or establish a Day 6 state.

Architecture General's exact applicability review confirms Host `4de1c67df74789b486ad797b59243190ce6023c4` is a direct parent of combined Core candidate `373df3c9de96a0190ffa64d13cbe57bc1490dacd`; the combined candidate adds only the five NoSave evidence-tooling paths relative to the faulting Host. The fault applies to the combined Host implementation. Core promotion remains on hold. Previously accepted Unity/EditMode, Smoke, retained-package, and exact-tip evidence remains applicable only within its exercised scope; no rollback or publishable Day 6 observation may be inferred.

Architecture accepted Core's bounded diagnostic design for a separate implementation checkpoint: an explicit .NET 10 opt-in emits one bounded stderr line using closed diagnostic/failure enum names, without context identifiers. It preserves the wire response, empty body, exit/disposal behavior, and accepted inputs; .NET 8 stderr remains unchanged. The focused regression must verify one disposal, no replay, unchanged terminal result, and that diagnostic-write failure cannot replace that result. A deeper stage marker requires separate evidence-based scope.

At the close of the prior cycle, the disposition was **DESIGN-READY; IMPLEMENTATION AUTHORIZATION PENDING**. That status was superseded by the user's direct authorization recorded below.


## Diagnostic successor authorization and execution — 2026-11-29

The user authorized Orchestrate Simulation to implement the independently reviewed bounded .NET 10 diagnostic successor on combined Core candidate `373df3c9de96a0190ffa64d13cbe57bc1490dacd`, preserving Host `4de1c67df74789b486ad797b59243190ce6023c4` and both candidates. The validated and independently reviewed local successor is `2a207fd7b963c8b5f7d39647a242df4dc7a1a257` / tree `b1976b63ce29a03caab5bbdd4044008ca3b96576`; it has no production promotion.

The scope is an explicit .NET 10 opt-in that writes one bounded stderr line containing only closed `DiagnosticCode` and `AdvanceFailure` names. Preserve the public protocol, terminal status/body, exit and disposal behavior, accepted inputs, .NET 8 behavior, and P12 compatibility. Diagnostic-write failure must not replace the terminal result. Required focused regressions cover enabled and disabled behavior, unchanged response, one disposal/no replay, write failure, privacy, and unchanged .NET 8 behavior. Complete the required build and publication, applicable regressions, and independent exact-tip review; reuse earlier validation only where input identity proves applicability. Core promotion remains held.

After exact-tip validation and independent PASS, Atlas owns the single authorized direct Host reproduction using the corrected harness and verified diagnostic binary. Start from fresh Genesis, capture diagnostic names and child lifecycle in protected evidence, and stop at the first terminal failure. No UI, Atlas repin, observation publication, or inference of rollback/Day 6 is authorized. At this update no diagnostic-enabled launch has been reported; Atlas has the released single-run window and is resolving the protected publish locally by its candidate-bound manifest.

A bounded root-cause correction is authorized only if the diagnostic evidence identifies a concrete actionable condition; architecture approval and independent review apply where required. If the two enum values are insufficient, report the missing information and propose only the smallest justified instrumentation. After a reviewed correction, add a reusable deterministic regression through at least Day 10 for day/sequence continuity, authoritative state, observation capture, and safe shutdown. Atlas remains pending complete native acceptance; City Foundation remains closed/pass and City Viewer remains parked. Redistribution restrictions are unchanged.


## Diagnostic successor validation and review — 2026-11-29

Orchestrate Simulation completed the diagnostic-only successor locally at commit `2a207fd7b963c8b5f7d39647a242df4dc7a1a257`, tree `b1976b63ce29a03caab5bbdd4044008ca3b96576`, parent `373df3c9de96a0190ffa64d13cbe57bc1490dacd`. Its diff is limited to the .NET 10 entry point, shared stdio Host, and focused Host tests. There was no Core promotion or Atlas repin.

Validation passed: focused Host regressions 17/17; official CoreValidation 1,267/1,267 cold and warm with the library-independent gate passing; pinned .NET 10 locked restore, Release build, and self-contained win-x64 publish all exited 0. The 194-file publish inventory reconciled. Independent exact-tip review returned PASS/no findings. Earlier Unity and P12 inputs are unchanged and remain applicable within their prior scope.

The user-authorized single direct diagnostic reproduction is released to Atlas after this exact-tip PASS. Atlas is resolving the publish locally through its candidate-bound manifest and the normal local permission/custody route; the private path and binary digest are not included in this mirror. No diagnostic-enabled launch has been reported yet. The run must start from fresh Genesis, stop at the first terminal failure, and keep diagnostics/process lifecycle in protected evidence. Do not retry, publish observations, infer rollback/Day 6, or promote Core. Root-cause correction and the reusable Day-10 regression remain conditional on an actionable diagnostic and reviewed correction.


## Diagnostic run release — 2026-11-30

The diagnostic-only Core candidate `2a207fd7b963c8b5f7d39647a242df4dc7a1a257` / tree `b1976b63ce29a03caab5bbdd4044008ca3b96576` remains local-only. It passed independent exact-tip review. Focused Host tests passed 17/17; CoreValidation passed 1,267/1,267 cold and warm; the pinned .NET 10 locked restore, Release build and self-contained win-x64 publish reported exit 0. The 194-file publish inventory reconciled.

Read-only review of the retained command records found the SDK 9.0.315 NuGet resolver message only in the Release build gate's stderr. That gate's main SDK 10.0.404 process reported exit 0, “Build succeeded,” and zero warnings/errors; publish independently exited 0. The records lack a process tree, so the SDK 9 request's parent is unknown. This provenance limitation is retained; no validation was repeated and the original runtime fault's cause is still unestablished.

Historical Unity results remain EditMode 3,327/3,327 and Smoke 5/5. The candidate changes none of their input paths; 1,997 of 1,999 inputs match its snapshot, with differences limited to `ProjectSettings/EditorBuildSettings.asset` and `ProjectSettings/ShaderGraphSettings.asset`. The candidate changes no P12 inputs. These results are applicable within their recorded scope, not a claim of full byte-for-byte input identity.

The temporary hold is lifted. Atlas has the user's one-run authorization for a direct diagnostic Host reproduction from fresh Genesis, using protected evidence custody and stopping at the first terminal failure. The result is pending. No retry, UI action, Atlas repin, observation publication, or Core promotion is authorized.


## Diagnostic artifact custody status — 2026-11-30

The bounded local custody check did not resolve the publication manifest's relative output to the candidate-bound Host package and inventory. Atlas did not request execution permission or launch a binary. The user's single-run authorization remains unconsumed, and the candidate and protected evidence remain unchanged. Resume only after the approved custody route makes the package and its inventory locally resolvable, then verify ACL and executable identity before the run. Do not broaden the search or substitute another artifact.


## Producer handoff status — 2026-11-30

The original producer verified the candidate-bound diagnostic publication, executable identity, runtime, all 194 inventory entries, and owner-only custody. It added a minimal descriptor in the existing protected evidence location; no binary was copied, no ACL changed, and the original publication was not modified.

Delivery of the minimum local locator to Atlas was blocked by the approval layer. Atlas did not receive the pointer and has stopped searching. No Host process was launched; the single authorized reproduction remains unconsumed. Continuation requires an approved private delivery route for the minimum executable and manifest/inventory identity, followed by Atlas's independent checks before launch. No artifact will be substituted.


## Atlas publication preflight — 2026-11-30

Atlas's bounded check matched the candidate/executable and manifest identities and the expected 194-file publication count and byte total. It could not independently verify ACL or canonical inventory-digest proof from the available descriptor; runtime identity is not yet confirmed. Atlas stopped before launch and did not search further. The single authorized run remains unconsumed. Continue only after an approved private route supplies the missing verification data and Atlas rechecks the package.


## Diagnostic publication and harness preparation — 2026-11-30

After explicit one-to-one authorization, Atlas received the minimum publication locator privately and independently verified candidate/executable/manifest binding, the complete 194-file publication and canonical inventory digest, the owner-only ACL chain, and the bundled .NET 10 / win-x64 / runtime 10.0.15 identity. The published artifact and ACLs were not changed.

The previously qualified harness remains intact. A one-off candidate-bound copy has not yet passed preparation: transformation commands stopped on syntax and anchor-matching errors before producing a successor. No Host process was launched, and the single authorized reproduction remains unused. No production source, package, or accepted validation was changed or repeated. Next gate: a minimal harness copy must pass syntax and non-launch preflight, then receive Release review before the already-authorized run.


## Diagnostic harness preflight and launch gate — 2026-11-30

Atlas prepared a protected one-off copy of the previously qualified harness. A single comparison was corrected to normalize hexadecimal letter case for the inventory digest; the original harness and earlier copy remain unchanged. Syntax and non-launch preflight passed, including candidate, executable, manifest, 194-file inventory, runtime, owner-only ACL, and fresh evidence-root checks.

The one RunOnce launch was blocked by the application's approval review before process creation. It required direct user confirmation in the Atlas conversation; authorization relayed through Release was not accepted. No alternate launcher or retry was attempted, and the single execution remains unconsumed. The Host fault is still undiagnosed. Next gate: direct user confirmation in the Atlas conversation, then the one planned fresh-Genesis reproduction. No production source, package, or accepted validation was changed or repeated.


## Diagnostic Host RunOnce result — 2026-11-30

The user confirmed the action in the Atlas conversation, and the single diagnostic run completed from fresh Genesis. Start captured Day 1, manual Step captured Day 2, and Resume captured Days 3–5 with continuous sequence progression. The next advance from Day 5 returned advance-unsuccessful with AdvanceFailure=RuntimeFaulted. No DiagnosticCode was present in the captured stderr tail, and no Day 6 observation was captured.

The Host exited with native code 1 and was reaped gracefully within five seconds without a kill; no process remains. The outer summary wrapper had a locale DateTime parse error after the run record was written; Atlas recovered the result by read-only inspection. No retry, UI launch, observation publication, production change, or repeat validation occurred. The single-run authorization is consumed; the underlying cause remains unknown.

Orchestrate Simulation is conducting a read-only Core source/test-path assessment to explain why no DiagnosticCode was captured and identify the earliest failure stage supported by existing evidence. No correction or additional Host run is planned until that assessment proposes a bounded next step.


## Diagnostic code reconciliation — 2026-11-30

Atlas verified the existing protected stderr without disclosing its contents. It contains the expected enum values under the field labels diagnostic=RuntimeAdvanceFailed and advanceFailure=RuntimeFaulted; the earlier note that no literal DiagnosticCode label appeared was incomplete, because the Host uses the label diagnostic. No rerun occurred.

Core's read-only review confirms this enum pair can result from either a returned RuntimeFaulted outcome or an exception during the advance attempt. The available evidence does not distinguish a preflight/operation-boundary rejection, daily execution failure, or exception. No Day 6 state or partial mutation is inferred. Architecture General is reviewing the smallest internal-only stage marker and required regression boundary; no code change or further Host run is underway.


## Failure-stage diagnostic design recommendation — 2026-11-30

Architecture General's read-only review concluded that RuntimeAdvanceFailed / RuntimeFaulted is too broad to identify the underlying cause. The smallest recommended successor is an opt-in, .NET 10-only internal failureStage=<phase>.<origin> marker, carried through an internal result without persistent state, callbacks, or public API. Suggested phases are Preflight, OperationEnter, DailyPrepare, DailyExecute, CompletedBoundary, and OperationExit; origin distinguishes Returned from Threw. Existing wire response, terminal status/body, exit/disposal behavior, no-replay guarantee, privacy, and .NET 8 behavior must remain unchanged.

Required regressions would distinguish boundary returns, preparation/execution exceptions, completed-boundary failure, and cleanup precedence; verify closed marker values without identifiers or exception text; and preserve behavior when diagnostics are disabled or stderr writing fails. Another direct Host run would be needed after exact-tip review unless a focused regression reproduces and identifies the same condition.

This is a design recommendation, not implementation authorization. The cause remains unknown; no source change, tests, or additional Host launch is authorized by the current evidence. Core promotion remains held and Atlas native acceptance is incomplete. Await separate dispatch authority before implementation.


## Failure-stage diagnosis work authorized — 2026-11-30

The user authorized a bounded follow-up on the local-only diagnostic candidate 2a207fd7b963c8b5f7d39647a242df4dc7a1a257. Orchestrate Simulation will first attempt the Day 5→6 boundary through the supported Genesis/CoreValidation/Daily-v1 composition, compare its population, dependencies, ordering and lifecycle to the real Host, and then implement the reviewed internal failureStage=<phase>.<origin> marker and focused tests. A direct test must use the actual supported composition; a simplified surrogate is excluded. If it reproduces and identifies the cause, prioritize a reviewed causal correction; otherwise document composition differences and continue the diagnostic route.

Atlas Orchestrator is correcting and culture-testing the locale-sensitive reporting wrapper, preserving the qualified harness and evidence. Architecture General will independently review the exact implementation tip. If a new external Host publication is needed, it must carry its candidate-bound custody descriptor and use the existing private handoff. The previous RunOnce is consumed; no further Host launch is authorized until exact-tip review and separate direct user confirmation. No source, binaries, protected evidence, or observations were published.

## Direct Core reproduction and diagnostic handoff — 2026-11-30

A focused test through the supported Core Daily-v1 advance path reproduced the same Day 5→6 boundary: Days 1–5 captured successfully, and the next advance returned `AdvanceUnsuccessful / RuntimeAdvanceFailed / RuntimeFaulted`. This confirms the failure on the authoritative Core path but does not identify the stage or cause. The test route uses the .NET 8/P12 host and differs from the production .NET 10 NoSave Genesis startup and runtime identity. No Day 6 state, partial mutation, rollback, or root cause is inferred.

The reviewed stage-marker implementation is active on the local-only diagnostic candidate based on `2a207fd7b963c8b5f7d39647a242df4dc7a1a257`; no successor commit or validation verdict is claimed yet. The marker remains opt-in and internal, with no .NET 8/public protocol/API or execution-semantic change intended.

Atlas completed non-launch preflight for the corrected report wrapper: synthetic timestamp parsing passed under four cultures, and the saved checks passed candidate and 194-file inventory/runtime binding, owner-only ACL, fresh roots, and static lifecycle safeguards. No child was launched. These checks are bound to the earlier diagnostic publication, which predates the stage marker. If the Host route remains necessary, the successor publication must include a candidate-bound custody descriptor, be independently verified, and receive a new direct user confirmation before RunOnce.

Architecture General retains exact-tip independent review. Core promotion remains held, Atlas native acceptance is incomplete, and City Viewer remains parked. The next gates are the focused implementation regressions and exact-tip review; the Host cause remains undiagnosed.

## Core failure stage localized — 2026-11-30

The no-injection `FixedReferenceCoreRun` regression completed Days 1–5 and reproduced the same failed Day 6 advance. Its call-local result classifies the transition as `DailyExecute.Threw`; no Day 6 observation is published. The focused .NET 8 regression build/test run passed 9/9, including stage-return/throw, cleanup precedence, .NET 8 diagnostic-off behavior, and the Day 6 Core reproduction. A CS0649 warning was emitted from an unrelated test fixture.

This localizes the failure to a thrown exception during selected daily execution, but does not identify the exception or root cause. The test uses the .NET 8/P12 host and remains distinct from the production .NET 10 NoSave Genesis startup/runtime identity. Orchestrate is narrowing investigation within the same supported execution path; no causal correction, Host relaunch, exact-tip review, or promotion is claimed. The stage-marker candidate remains local and under implementation.

## Core causal condition identified — 2026-11-30

Orchestrate's temporary direct Core test identified the Day 5→6 exception source in `DailyV1SelectedActorActionExecutionStage.TryExecuteInstalledAction`: an autonomous merchant action reaches the selected action path without an available Core owner-operation boundary. This corresponds to the observed `DailyExecute.Threw` classification. The direct test used the supported NoSave application startup and selected daily advance path, bypassing only the read-only observation wrapper. The private test captured the exception locally; no entity ID, exception text, stack, or private path is included here.

Architecture General's review confirms that autonomous selected sales require a Core-owned operation boundary. The supported Core reproduction now establishes the exact failure: an Autonomous decision installed a PlannedNpcSale while a merchant plan was active, but the non-Unity composition lacks the Core boundary to dispatch that sale. The three required slot facts are confirmed; the temporary probe is removed. Architecture's bounded correction reuses NpcTrade for the two bound NPC accounts/inventories and the seller plan update, and uses existing MarketSale only for a commercial-rejection fallback without partial commit. Direct planned-to-market sales stay out of scope. The candidate must test the authoritative Day 6 transaction, progression through at least Day 10, rejection/partial-commit paths, and coherent census, revisions and epochs. Implementation and validation are in progress; no corrected candidate, exact-tip review, Host relaunch, or promotion is yet claimed.

## PlannedNpcSale regression remains failing — 2026-11-30

The focused supported-Core Day 1–10 regression still fails on Day 6 with AdvanceUnsuccessful / RuntimeAdvanceFailed / RuntimeFaulted / DailyExecute.Threw before the correction. Test-only probes established first/terminal `NpcTradeDispose`, `FinalStateValidationRejected`, successful operation-scope close, and no earlier `TryBegin`/`NotifyMutation` exception. Architecture General's independent source trace found the concrete defect: each successful `TryAdvanceExpectedEpoch` already advances the mutable expected epoch, while the final `MutationEpochMatchesNotifications` check adds the same mutation count to that moving value, requiring `initial + 2k`. The reviewed correction is to preserve an immutable starting epoch and compare the final authoritative epoch with the count of effective write notifications exactly once. Orchestrate is implementing that bounded fix and the Day 1–10 regression plus mutation-boundary coverage. The original cause remains the Autonomous PlannedNpcSale path lacking a Core-owned operation boundary; neither the adapter nor the epoch correction has passed the Day 10 gate yet. The protected TRX confirms the pre-fix Day 6 failure; its runner summary had a blank caseOutcome due to parsing, and the TRX is authoritative. No Day 6 observation or Day 10 baseline is claimed. No Host launch, exact-tip review, or promotion has occurred.


## Core Day 7 preparation follow-up — 2026-11-30

The first post-correction Core run completed the Day 6 PlannedNpcSale, then failed on the next advance at Day 7 during DailyPrepare. The epoch double-count defect is therefore corrected in the exercised path, but the Day 1–10 stability gate remains open.

The next-day preparation validates installed action slots after the sale plan has completed. Architecture General accepts a narrowly scoped retained-intent compatibility rule in principle, but requires it to bind the exact same-plan revision transition produced by TryRegisterSale; a generic positive revision is insufficient. Reset, plan replacement, or any later revision change must invalidate the match. The exception must be read-only after census validation, active-DailyAdvance-only, and must not make the completed slot executable; Genesis remains strict. Negative tests must cover reset/replacement, later revision changes and mismatched decision/payload, and the regression must show one Day 6 sale with no further mutation from the retained slot. Applicability to durable P12 capture/restore is being assessed.

A retry preflight detected the preceding dotnet test process still starting and did not launch another test; no process was stopped. Exact transition binding, static checks and applicability assessment remain pending before the next regression. No Host relaunch, Core promotion, or public component promotion occurred.

## Exact sale-transition receipt and P12 boundary — 2026-11-30

The Core candidate now carries a transient receipt for the exact completed PlannedNpcSale transition, binding both participants, the action/payload and autonomous decision identities, and the plan revision transition. Later plan installation clears the receipt. Negative tests have been added for reset, replacement, later revision changes, mismatched decision/payload, and replay rejection. Static review is ongoing; the Day 1–10 regression has not yet been rerun after these changes.

P12 v2 encodes the merchant-plan and current-action rows separately, but its strict detached-start validation runs before atomic write and the profile has no transition-receipt field. The Day 6 completed-sale state is therefore not accepted for durable restore under unchanged P12 v2. Architecture General is confirming whether that establishes non-applicability for this transient rule. No P12 schema change, Host launch, Day 10 pass, or Core promotion is claimed.

## P12 applicability remains open — 2026-11-30

Architecture General confirmed that unchanged P12 v2 safely rejects the Day 6 post-sale retained-slot image before the atomic write, but that alone does not establish whether the state is reachable in the durable host. The transient receipt remains acceptable for the NoSave path, while P12 applicability is still unresolved. Before closing this gate, Orchestrate must either prove the exact cut unreachable through admitted operations in the durable P12 host, or compare same-host Save → Reopen → T+1/T+2 against uninterrupted execution. If the state is reachable and Save rejects, the shared Core Save/Reopen contract has a gap. The first bounded correction to evaluate is clearing the consumed slot after confirmed sale and before a capturable cut, while preserving census, revision and epoch; no P12 format change is authorized here. No additional test, Host launch, P12 edit, or promotion is claimed.

## P12 Day 6 reachability confirmed — 2026-11-30

Read-only path tracing established that the completed Day 6 state is reachable at the durable host's completed-advance boundary: source-witness capture and the continuation-save operation accept the healthy session and complete census. P12 image composition proceeds, but detached-start validation rejects the image because P12 v2 admits only the existing BuyGoods and TradeTravel retained slots. The completed PlannedNpcSale action slot remains installed until later actor processing. This confirms a Save/Reopen gap under unchanged P12 v2.

An existing graph-owned action-clear seam follows dispatch completion/status handling and publishes through the action-slot owner/P12 path. Architecture General is reviewing whether clearing the confirmed consumed slot there is the bounded correction and what mutation ordering and Save → Reopen → T+1/T+2 coverage are required. No source change, P12 format change, regression run, Host launch, exact-tip review, or promotion has occurred.

## Architecture-approved planned-sale slot cleanup — 2026-11-30

Architecture General approved clearing the consumed PlannedNpcSale action slot as a bounded correction, without a separate design checkpoint or P12 v2 format change. Clear only after dispatch completion/status processing and before the DailyAdvance completion token. Require a confirmed, published sale transition with PlanCompleted; rejected, failed, partial, or still-active sales preserve the slot.

Bind the clear to the exact seller, action-slot owner, action, payload, and admitted revision; revalidate at commit and require revision capacity. A mismatch preserves the current slot and prevents a successful boundary. Reuse the graph-owned action-clear/P12 mutation: clear action and payload together, increment slot revision once, update only its census section, and advance epoch once. Publication failure after commit must fail the advance without a token or replay. Limit this to Core-only autonomous PlannedNpcSale; preserve Genesis, Unity-projected actions, registered decisions and unrelated slots.

Required coverage: the Day 1–10 Core run with one Day 6 sale and no replay; exact revision/epoch/census checks; negative cases for rejected/partial/incomplete sales, replaced slot/revision mismatch and publication failure; and same-host P12 v2 Save Day 6 → Reopen → compare T/T+1/T+2 against uninterrupted execution. Remove the transient receipt/retained-slot allowance if the clear makes them unnecessary. Implementation and validation are pending; no Host launch, exact-tip review or promotion is claimed.

## Direct Core Day 1–10 result; travel boundary remains unresolved — 2026-11-30

One focused run of `FixedReferenceCoreRunCapturesPlannedNpcTradeAndContinuesThroughDayTen` passed 1/1 on the current dirty, local-only Core candidate rooted at `2a207fd7b963c8b5f7d39647a242df4dc7a1a257`. The `Simulation.Core.Tests` net8.0 build completed with zero errors and one pre-existing unrelated CS0649 warning. The test exercised the fixed NoSave Genesis composition and captured adjacent Days 1–10, checking sequence continuity, stable world/input identity, and the observation profile. It does not assert exactly one Day 6 sale, the consumed-slot revision/epoch/census deltas, deterministic repeated progression, or same-host P12 v2 Save → Reopen → T/T+1/T+2 parity. No TRX was retained. Temporary test-only trace text used for this run was removed afterward; the existing implementation remains uncommitted. An earlier reported Day 7 `DailyPrepare.Threw` was not reproduced by this run, so the difference is not yet explained.

Architecture General ruled that a stopped actor outside its trade destination with an installed Travel/Trade action and no committed `TravelPlan` remains invalid; preflight must stay read-only and must not admit the slot from merchant-plan state alone. The next causal trace is to determine whether the slot was installed without its supporting committed plan or whether a later admitted operation invalidated that plan while leaving the exact dependent slot installed. Only the exact invalidated slot may be cleared through its existing mutation path before a capturable boundary. No correction to this separate travel boundary is claimed. The original .NET 10 Host Day 5→6 fault remains without a proven root cause; no Host relaunch, exact-tip review, or promotion occurred. Core promotion remains held, and same-host P12 parity remains an open required gate.

## Core plan and action decision identities clarified — 2026-11-30

The producer trace and Architecture clarification distinguish the merchant plan’s provenance from the selected sale action’s decision. The fixed producer creates the planned local-buyer `SellGoods` payload without an origin decision ID; committing that action binds its slot to a new `Autonomous TradeSale` decision. Bind the merchant plan independently to its exact owner instance, active state, revision, and immutable fields. Bind the action payload independently to its unique matching sale decision and slot. Do not require these two decision IDs to be equal; a transient receipt that does so would reject the supported producer path.

Trade travel uses a separate provenance chain: its action is derived from an already committed `TravelPlan` and reuses that plan’s `OriginDecisionId`. Do not infer it from the merchant plan or sale decision. A stopped actor outside the trade destination with an installed `Travel/Trade` slot but no committed `TravelPlan` remains invalid. The focused trace still needs to determine whether such a slot was installed without its supporting plan or whether a later admitted operation invalidated the exact plan while leaving its dependent slot. Only that exact dependent slot may be cleared through the existing mutation path.

This clarification made no source change and produced no new test or Host result. The Day 5→6 Host failure remains without a proven root cause; the exact Core Day 5–7 trace and same-host P12 Save → Reopen parity remain open. No Host relaunch, exact-tip review, or promotion occurred.

## Core Day 5–7 trace handoff remains unavailable — 2026-11-30

The release coordinator asked Orchestrate Simulation to route the previously authorized focused Day 5–7 trace to the designated Core worktree owner. Orchestrate reports that its current checkout is read-only for this work and it cannot route the trace to the E: owner. An attempted cross-thread notification was rejected by automatic review because the recipient authorization did not match the destination thread. No alternate route was attempted; no source edit, test, or Host launch occurred. The trace is still required to distinguish a Trade/Travel slot installed without its committed `TravelPlan` from a later invalidation of that exact plan while leaving the dependent slot. No causal correction or Core promotion is claimed.

## Core worktree ownership transferred to Orchestrate Simulation — 2026-11-30

The available ownership registry had no task or attachment for the existing local-only correction worktree, and its Git administration metadata had no lock file. Under the user-authorized transfer, Orchestrate Simulation attached the existing checkout and completed a read-only identity/preservation check: branch `codex/core/lab-net10-advance-diagnostic`, HEAD `2a207fd7b963c8b5f7d39647a242df4dc7a1a257`, tree `b1976b63ce29a03caab5bbdd4044008ca3b96576`, parent `373df3c9de96a0190ffa64d13cbe57bc1490dacd`; 14 tracked unstaged modifications, no staged changes, and 213 generated untracked files confined to the existing tool `bin/obj` outputs. `git diff --check` passed. The existing checkout and outputs were not copied, recreated, reset, or cleaned; protected evidence was left untouched.

Orchestrate is the sole implementation owner for this candidate and is reviewing the current authorities and exact trace seam before continuing. At the latest status, the Day 5–7 trace had not run and no source edit, test, Host launch, or promotion had occurred after transfer.

## Direct Core Day 5–7 travel trace — 2026-11-30

The transferred Orchestrate owner ran one filtered `FixedReferenceCoreRunCapturesPlannedNpcTradeAndContinuesThroughDayTen` test; it passed 1/1. The temporary observer was removed and the test source was restored byte-for-byte. The original TRX and sanitized state trace are retained in protected local evidence.

For the traced actor, immediately before Day 2 the merchant plan was active, a committed Trade `TravelPlan` existed, and the Trade travel action slot was absent. Source ordering confirms the selected action/slot is committed while that plan is present; successful solo-travel start follows; Core then clears and publishes the consumed `TravelPlan`. After Day 2, the actor was traveling with the Trade slot retained and the plan cleared. At Day 5 it had reached the target with that retained slot; the slot was cleared by Day 6 for that actor. Two other travel actors reached their targets during Day 6 and still had their slots at the Day 7 pre-boundary. This trace shows supported plan consumption and travel-in-progress/arrival retention, not a slot created without a committed plan or a previously installed dependent slot left behind by later plan invalidation.

The fixed Core test completed through Day 10 and did not reproduce the prior Host Day 5→6 fault. No travel correction, production edit, Host launch, or promotion resulted. The equivalence of this fixed Genesis test composition to the failing Host population and lifecycle remains unproven, so the Host root cause remains unknown. The test still does not prove the exact Day 6 sale counts and mutation deltas or same-host P12 v2 Save Day 6 → Reopen → T/T+1/T+2 parity; those gates remain required.


## Partial planned-sale disposition and actual Day 6 boundary — 2026-11-30

Architecture General superseded the earlier completed-plan-only slot-clear condition. A confirmed successful partial planned NPC sale consumes that selected action attempt: after dispatch and status processing, clear the exact action and payload through the existing graph-owned mutation path, while retaining the active merchant plan with its remaining amount, provenance, and resulting revision. A later sale requires a newly selected and dispatched action. Require positive transferred quantity and a published plan transition; revalidate the exact seller, slot owner, action, payload, decision, and revisions before clearing. The admitted clear advances the action-slot revision once, refreshes its census section, and advances the epoch once. Rejection, failed or partial-commit outcomes, stale/mismatched state, and clear-publication failure must not fabricate a successful boundary or replay the sale. P12 v2 remains unchanged and strict; the corrected Day 6 state is expected to save and reopen with the remaining plan and empty slot.

For exact transaction evidence, Architecture directs the focused internal test to use the existing selected planned-sale result and bind buyer, seller, and item to the installed payload, verifying NPC-sale disposition, successful trade, positive quantity, and immediate inventory/account deltas. Attribute the Day 6 occurrence through an internal observation at dispatch completion in the real Core composition only; do not add public session state or logs.

The latest Day 1–10 fixed-Core regression observed a partial Day 6 plan fulfillment; the plan and action slot remained active. Daily aggregate deltas do not prove exact recipient or transfer. The dedicated Day 6 P12 v2 test then reached Save and was safely rejected with `OwnerGraphRejected` because detached-start validation does not admit the installed `VENDER_MERCADORIA` action. Reopen and T/T+1/T+2 parity were not reached, and no P12 format change was made. This result is an open gate, not a parity pass.

Orchestrate Simulation remains sole owner of the existing local-only candidate rooted at `2a207fd7b963c8b5f7d39647a242df4dc7a1a257`; its worktree has uncommitted implementation/test changes and is preserved. It is continuing the approved correction with exact transfer evidence, consumed-slot clear and mutation accounting, negative atomicity cases, Day 1–10 progression, and unchanged-schema Save/Reopen parity. No commit, exact-tip review, Host relaunch, push, or promotion is claimed. Core promotion and Atlas native acceptance remain held; City Viewer remains parked.

## Core planned-sale regression update — 2026-11-30

The latest focused Core run passed 17/19 cases. Both failures are the continuous Day 7 advance in the Day 1–10 and P12 continuation regressions, classified as `DailyExecute.Threw` after the Day 6 partial sale and consumed action-slot clear. The cause is not yet identified, and no further run is underway until that failure is traced. The Day 6 transaction/clear assertions were reached; Save and Load succeeded, and the reopened T boundary matched its owner facts and complete census.

The P12 test now respects the existing contract: the restored runtime has a fresh process-local mutation epoch, while P12 v2 persists domain headers and owner sections. It compares the saved/reopened state at T and checks progression deltas only when both continuations advance. P12 v2 and its strict admission remain unchanged. The previous isolated Save-rejection and whole-day epoch-sum failures were superseded by this later result; they are retained in local history, not represented as current blockers.

The exact candidate remains local-only at `2a207fd7b963c8b5f7d39647a242df4dc7a1a257`, with uncommitted changes under the sole Core owner. No commit, exact-tip review, Host launch, push, or promotion occurred. Core promotion remains held; Atlas native acceptance remains incomplete; City Viewer remains parked. The original .NET 10 Host failure still has no proven root cause.

## Core planned-sale review result — 2026-12-01

The local-only Core successor 34c46ae722635627dd1b7adb01d456cd571ca1fd (tree 2a4c3c62e7eef1919660cfe64cb72936356a9642) is based on 2a207fd7b963c8b5f7d39647a242df4dc7a1a257; it has not been pushed or promoted. The exact local Day 7 failure was a snapshot predicate that treated the pre-sale plan item as unchanged after a plan-completing sale cleared it, and treated destination wait days as unchanged after a partial sale reset them. The corrected transition check allows only those established outcomes.

The post-cleanup focused Core run passed 101/101 with no skipped or failed tests. It covers fixed Genesis progression through Day 10, the Day 6 partial NPC sale and the same plan’s later distinct sale, transfer and plan/action revision accounting, mutation epoch and census coherence, no replay, and unchanged-schema P12 v2 Save Day 6 → Reopen → compare T/T+1/T+2. It also covers pre-write rejection, partial-commit handling, stale slots, plan reset/replacement/revision mismatch, and failure after action-slot publication. Protected result custody was verified. The full Core cold/warm and Unity EditMode/Smoke gates remain required.

Independent exact-tip review returned NEEDS_CHANGES: a successful plan-completing market fallback after commercial NPC-trade rejection can leave the consumed sale action installed because the clear condition recognizes only NPC sales. Add exact-bound fallback completion and negative non-completion/non-plan regressions before a fresh review. No P12 schema change is proposed. The original external Host Day 5→6 failure remains unexplained by this local Core fix. No Host launch, push, or Core promotion occurred; Atlas native acceptance is incomplete and City Viewer remains parked.

## Architecture disposition: bounded planned-sale fallback clear — 2026-12-01

Architecture General approved clearing the consumed action slot when the existing planned-sale market fallback follows a commercial NPC-trade rejection without partial commit, and the exact fallback market sale succeeds with positive quantity and publishes completion of that same plan. Revalidate the seller, plan, slot owner, action, payload, Autonomous decision, and revisions after dispatch/status processing. Rejected, partial, incomplete, stale, and non-plan market sales preserve the slot.

Reuse the existing graph-owned clear: action and payload together, one slot revision, update only the matching census section, and advance the epoch once. Publish the DailyAdvance token only after coherent market, plan, and slot mutation; a clear-publication failure must not publish a token or replay the sale. P12 v2 schema and strict pre-write validation remain unchanged. The successor must add same-host Save → Reopen → T+1/T+2 parity from the durable completed-fallback cut against uninterrupted execution.

This is design approval only; no files, tests, or Host runs were changed by Architecture. Candidate 34c46ae722635627dd1b7adb01d456cd571ca1fd is still local-only and does not include this fallback correction. Its 101/101 focused result does not cover the newly approved fallback branch; a tested successor and fresh exact-tip review are required. Core promotion remains held. No Host launch, push, source publication, or component promotion occurred.


## Core fallback successor validated; final gates underway — 2026-12-01

The corrected planned-sale market-fallback successor is local-only candidate `a37cdd9b68107d5a1e3ac71a69ba20a91b0105cf`, tree `d180a0b625115bacb9be6e4f5913599b9361bd73`, based on `34c46ae722635627dd1b7adb01d456cd571ca1fd`. After a successful partial market fallback, the exact consumed sale slot is cleared through the existing graph-owned mutation path while the active plan retains its remaining amount; another sale requires a newly selected decision. The focused successor suite passed 5/5 and same-host P12 v2 Save/Reopen/T+2 continuation parity passed without schema changes. The earlier 101/101 result remains attributed only to `34c46ae`.

Architecture review passed. Independent exact-tip review returned `VALIDATED_CANDIDATE` with no actionable findings. The optional injected MarketSale partial-commit case was not added: the existing market boundary faults closed before dispatch can return or clear the slot, an analogous Core partial-commit regression verifies capture refusal, and Architecture accepted that protection for this scope. Core canonical remains `02051d1f971f131cc73b1c50976bbd96860c057b`; `a37cdd9b` is not promoted.

Orchestrate Simulation is authorized to complete official CoreValidation cold/warm, required Unity EditMode and Smoke, P12 compatibility/continuation, Host protocol/lifecycle regressions, and applicable evidence-package verification. Each isolated .NET validation must set `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` in the process environment before invoking the SDK. Reuse accepted evidence only where exact inputs and reviewed applicability match.

The Host launch remains a separate gate. Orchestrate must verify ancestry and produce the exact combined candidate and candidate-bound local self-contained win-x64 package before requesting the user’s direct launch authorization. Fresh Genesis Day 1–10 progression, continuity, Stop/reap, and scratch cleanup are still pending; the previous Host fault is not considered resolved by Core-only validation. No Host launch or Core promotion occurred.

The user also assigned `_Garbage` an isolated operational-environment safeguards candidate covering repository guidance, a reusable skill, lightweight pre/postflight checks, validation-wrapper integration design, recovery documentation, and supported Codex hooks assessment. It must preserve persistent workstation configuration, active Core inputs, shared caches, evidence, and unrelated processes; shared-wrapper adoption is deferred if it risks current validation.

Atlas native acceptance remains incomplete; City Foundation v1 is closed/pass; City Viewer remains parked in its serialized Atlas slot. Public redistribution restrictions and protected evidence custody are unchanged. This status supersedes the earlier interim compile-stop note for the `a37cdd9b` successor; that attempt produced no test result.


## Final validation update — Core cold/warm pass; Unity EditMode issue under trace — 2026-12-01

The official CoreValidation cold and warm runs pass on the exact local-only `a37cdd9b68107d5a1e3ac71a69ba20a91b0105cf` candidate: 1,280/1,280 in each run, all eight runner gates exited 0, and the runner recorded stable candidate inputs with protected evidence. A prior invocation used the conversation checkout as its process working directory, so its relative restore/build/test paths did not target this candidate; that attempt is excluded from validation. Its generated outputs and evidence are preserved, and the tracked checkout remained clean.

Full Unity EditMode on the isolated combined worktree completed with 3,326 passed, 1 failed, and 0 skipped of 3,327 tests. The failure is `SelectedDailyV1PlannedNpcSellDispatchRebuildsProjectionFromExactCoreSlot`, where the new exact transfer/plan-transition guard rejects the fixture. The run also recorded two first-open Unity-generated ProjectSettings changes; these are preserved outside the candidate tree, so the run is not accepted as a stable-input package. Orchestrate Simulation is tracing the failure against the existing Unity composition before classifying it as a product defect or stale expectation. No Smoke run, Host publication/launch, Core promotion, or product correction is claimed yet.


## Unity guard scope defect isolated — 2026-12-01

The exact failing EditMode case is a real scope defect in the new guard, not an obsolete fixture expectation. The Core-only exact-transfer snapshot is created only for `DailyV1CoreSelectedActorTurnExecutionBoundary`; the failing Unity compatibility test uses the host-backed `SelectedDailyV1ActorTurnExecutionBoundary`, which correctly has no Core-only snapshot. The newly added guard was unconditional and threw after the selected NPC sale succeeded. Orchestrate is authorized to scope that guard to the Core-only boundary while retaining its exact-transfer validation there. No corrected successor or rerun result is available yet; Smoke, Host publication/launch, and promotion remain held.


## Core correction and environment-health candidate — 2026-12-01

The Unity EditMode failure on Core candidate `a37cdd9b68107d5a1e3ac71a69ba20a91b0105cf` is a real boundary-scope defect: its Core-only exact-transfer guard was applied to a host-backed Unity boundary that has no Core-only snapshot. The owner has narrowed the predicate to the Core-only boundary. The source correction is still uncommitted; no successor identity, final exact-tip review, or Unity rerun is claimed.

Official CoreValidation cold and warm runs each pass 1,280/1,280 with the corrected file identity included in the protected run manifest. The earlier 5/5 focused result and P12 Save/Reopen/T+2 parity remain attributable only to `a37cdd9b`. The owner reports Core and P12 regressions are covered on the corrected file; their exact counts and final evidence identities will be reconciled on the committed successor. The prior full Unity EditMode run remains 3,326/3,327 and is not accepted as a stable-input package because Unity generated two ProjectSettings changes on first open. Fresh EditMode and Smoke runs remain pending while an unrelated Unity project is open; no processes are being stopped.

A separate local-only environment-health candidate is `69ff341c7b37dff574c45b5967ee83c7de560a97` / tree `b62bc790f8a22cb8b25cae354d871fa59a094d8b`, based on Core canonical `02051d1f971f131cc73b1c50976bbd96860c057b`. Its four-file scope adds concise repository rules, a reusable PowerShell helper, 31 focused assertions, and operational guidance. The helper tests, diff check, and independent exact-tip review pass. It changes no product source or persistent workstation settings. Integration into shared validation wrappers is deferred until the active Core evidence window is complete; this candidate is not promoted.

The original external Host Day 5-to-6 fault remains unresolved. No corrected Host publication, direct Host progression, Core promotion, or Atlas native acceptance has occurred. After the fresh Unity gates and exact-tip review, the next gates are candidate-bound Host publication and a separately confirmed direct run from fresh Genesis through at least Day 10 with safe Stop/reaping and scratch cleanup, followed by native Atlas controls. City Foundation remains CLOSED/PASS; City Viewer remains parked; public Dungeon redistribution remains rights-gated.

## Corrected Core validation and Host preparation — 2026-12-01

The isolated Core/Lab runner has passed all eight gates on the exact one-file Core-only guard-scope correction applied to local-only Core source candidate `a37cdd9b68107d5a1e3ac71a69ba20a91b0105cf`. Cold and warm each passed 1,280/1,280 with stable source and generated inputs. The run covers the fixed-reference Day 1–10 sale regression, P12 v2 Save/Reopen/T+2 parity, and current NoSave .NET 10 stdio/Genesis regressions. This result is bound to the corrected file input. The correction is not yet committed as a new candidate and has no successor exact-tip review. Earlier 5/5 evidence remains attributed only to `a37cdd9b`.

The user confirmed the open Unity editor is actively used for another project and instructed that it not be closed, suspended, or disturbed. Fresh EditMode and Smoke validation are deferred until that session ends; they are not waived. The earlier 3,326/3,327 EditMode run remains non-qualifying because of the host-backed guard failure and first-open generated ProjectSettings changes.

The Core owner is preparing a corrected candidate-bound .NET 10 Host restore/build/publish and custody descriptor. No Host launch or direct Day 1–10 run has occurred. The one launch requires separate direct user confirmation in the executing conversation. Core promotion remains held pending Unity gates, exact-tip review, Host qualification, and applicable evidence packaging.

The separate local-only environment-health candidate is `69ff341c7b37dff574c45b5967ee83c7de560a97` / tree `b62bc790f8a22cb8b25cae354d871fa59a094d8b`, based on Core canonical `02051d1f971f131cc73b1c50976bbd96860c057b`. Its four files add repository guidance, a reusable PowerShell helper, 31 focused assertions, and operations documentation. The helper tests, diff check, and independent exact-tip review pass. Shared validation-wrapper adoption is deferred until the Core evidence window is complete; no persistent workstation settings or product source were changed.

Atlas native controls remain incomplete. City Foundation v1 remains CLOSED/PASS; City Viewer remains parked; Dungeon redistribution remains rights-gated. The next product milestone is a reviewed corrected Host that can be directly qualified through at least Day 10, followed by the remaining native Atlas controls.

## Corrected Core successor and Host package — 2026-12-01

This current status supersedes earlier preparation notes above. Core candidate 0d19f91094beff0313f1234b1e5a5e1bed0fdc53 / tree 9e83c97f5baefc4a48bf69c6a5e80c3d7015b182 is local-only, based directly on a37cdd9b68107d5a1e3ac71a69ba20a91b0105cf. The one-file Core-only guard-scope correction has independent exact-tip review PASS and official CoreValidation PASS across all eight gates, cold and warm at 1,280/1,280. The Day 1–10 planned-sale and P12 v2 continuation regressions are included in the recorded Core suite. No canonical promotion occurred.

The candidate-bound self-contained .NET 10 win-x64 Host publication passed six native restore/build/publish gates and its 194-file inventory was verified locally. The package targets net10.0 and runtime 10.0.15. It remains local; no binary or protected evidence was published. The single direct fresh-Genesis progression through at least Day 10 has not run and requires a fresh user authorization for this exact candidate. The previous Day 5→6 failure is not considered resolved until that run demonstrates progression and safe shutdown.

Fresh Unity EditMode and official Smoke remain deferred while the user is using a separate Unity session; they are pending, not waived. The TRX evidence-tool suite also remains unpassed because the available PowerShell runtime is 7.6.9 while that suite currently requires 7.6.5; no software or persistent environment setting was changed. There is no full TRX package claim for this Host publication. Core promotion, Atlas native acceptance, and the serialized City Viewer integration remain held. City Foundation v1 stays CLOSED/PASS. Public Dungeon redistribution restrictions remain unchanged.


## Host custody preflight: independent per-file pass; accounting open — 2026-12-01

Atlas independently verified the local candidate and publication bindings, apphost identity, SDK/runtime/TFM/RID, and protected access controls. All 194 published files matched their recorded sizes and SHA-256 values, with no extra files. The independent check has not reproduced the aggregate inventory digest using a documented canonicalization rule. The owner-to-consumer handoff also understated the package total by 51,740 bytes versus the descriptor, manifest, and files. The original publisher is reconciling both points from retained publish records. No artifact changed and no Host launched. The direct Day 1–10 run remains held until the accounting is reconciled and fresh user authorization is received.


## Host publication custody verified — direct run awaits authorization — 2026-12-01

Atlas independently verified candidate and apphost identity, SDK/runtime/TFM/RID, protected ACLs, and the full 194-file publication. Every entry matches the recorded size and SHA-256, no extra files exist, and the total is 84,219,594 bytes. The aggregate inventory digest reproduces using the publisher-confirmed recorded-order, tab-separated, UTF-8 without BOM, LF-terminated representation. The earlier 51,740-byte discrepancy was an incorrect handoff summary; the manifest, descriptor, and actual package agree.

No publication artifact was changed and the Host remains unlaunched. A fresh direct user authorization has been requested for one headless run from fresh Genesis through Day 10, including continuity and safe Stop/reap/cleanup checks. Unity EditMode/Smoke and the TRX evidence-tool suite remain pending; Core promotion, Atlas native acceptance, and City Viewer integration remain held.


## One corrected Host RunOnce authorized — 2026-12-01

After Atlas independently reconciled the full candidate-bound publication, including per-file inventory, aggregate digest, runtime binding, and protected ACLs, the user authorized exactly one headless run of the identified package. Authorization was relayed to Atlas with the existing corrected harness, fresh-Genesis Day 1–10 scope, no-save/no-publish/no-UI boundary, graceful stop/reaping and scratch-cleanup checks, and a no-retry rule. The execution result is pending; no acceptance is claimed yet. Unity EditMode/Smoke and the TRX evidence-tool suite remain pending. Core promotion and native Atlas acceptance remain held.


## One-run authorization held: existing harness lacks Day 10 scope — 2026-12-01

Atlas stopped during preflight before launching a process. The candidate-bound harness covers Start through Day 2 and separate child-process scenarios; it does not perform one continuous fresh-Genesis run through Day 10. It therefore cannot satisfy the authorized stability baseline. The one-run authorization remains unused, and the local package and harness are unchanged. The Core owner is identifying an already-reviewed continuous runner or preparing the smallest bounded harness-only successor. No production source change, package rebuild, retry, or Host launch has occurred.

## Host RunOnce stopped at GenesisResponse — 2026-12-01

The subsequently authorized single-child run used the verified publication for local-only Core candidate `0d19f91094beff0313f1234b1e5a5e1bed0fdc53` and reviewed harness-only successor `f3d079261b284caa619853bcd6ad9695a50c8b66`. The harness failed at `GenesisResponse` before capturing a daily boundary; Day 1, the Day 5→6 transition, and the Day 10 baseline were not reached. Its protected result recorded only generic `RunFailure`, without the initial response status, parsing/validation exception, or Core diagnostic. Host stderr was empty and fully drained. Existing evidence cannot distinguish a Host response failure from harness response parsing/validation, so the product cause remains unknown.

The single child exited natively with code 0 and was reaped without forced termination. Stop was not acknowledged after the Genesis response failure, and scratch cleanup passed. No observation was captured or published. A separate outer summary wrapper failed after the harness completed while parsing its JSON summary; the protected run record remained available. The one-run authorization is consumed. No retry, promotion, or Atlas native acceptance resulted. Unity EditMode/Smoke remain deferred, City Viewer remains parked, and redistribution restrictions are unchanged.

## GenesisResponse harness diagnostics reviewed — 2026-12-01

To distinguish a future Genesis-response framing/parsing, envelope, or Day 1 body-validation failure without retaining response contents, Atlas prepared the harness-only candidate `a7a4c02ccba9116115d43574985fed0ce85d5be5`, tree `b5abbeebee66320d30d64353ea9c7c1ccd8b269d`, parent `f3d079261b284caa619853bcd6ad9695a50c8b66`. Its only changed path is `tests/Simulation.Core.Tests/DailyV1NoSaveGenesisDayTenProcessHarness.ps1`. Independent exact-tip review returned PASS/no actionable findings. PowerShell syntax passed with zero errors; the opt-in in-memory SelfTest passed 43 cases, reported zero child processes and zero Host processes before/after, and passed privacy assertions; `git diff --check` passed. The default harness mode is unchanged, and the new closed-category reporting is limited to DayTenOnly GenesisResponse failures; raw stderr is not persisted at that stage. No Host launch, product validation, package rebuild, or republish occurred. This tool candidate does not classify the consumed run retroactively or establish Day 1–10 Host acceptance. Atlas is preparing a fresh no-launch preflight for the same verified package; any next Host run requires a new direct user authorization. Core promotion and Atlas native acceptance remain held.

## Reviewed harness successor package preflight — 2026-12-01

Atlas completed a separate read-only verification of the existing publication for product candidate `0d19f91094beff0313f1234b1e5a5e1bed0fdc53` against reviewed harness successor `a7a4c02ccba9116115d43574985fed0ce85d5be5`. Candidate, binding and descriptor identities pass; the apphost SHA-256 and PE machine type `0x8664` (AMD64) match; all 194 inventory entries, file sizes, total bytes and canonical inventory digest match; the runtime configuration binds `net10.0`, `win-x64` and `Microsoft.NETCore.App` 10.0.15, with required runtime files present in the verified inventory. Protected ACL checks, harness identity and the no-conflicting-process guard pass. An initial ad hoc check falsely reported apphost/runtime mismatches because it expected a textual `AMD64` machine label and treated `coreclr.dll`'s internal file-version build number as the runtime patch. Corrected checks against the recorded PE machine value, runtimeconfig and inventoried files pass; no package discrepancy was found. The harness has no safe `ValidateOnly` mode, so Atlas did not invoke it. The preflight was performed with read-only checks and created or modified no files; no Host was launched.

The first GenesisResponse run remains generic and unclassified. The later classified run passed framing and envelope checks but returned Day 1 BoundaryMismatch; its protected category does not identify the specific boundary predicate. It did not capture a daily boundary or establish Day 10, and the product root cause remains unknown. The RunOnce authorization is consumed; no retry, package rebuild, Core promotion, or Atlas native acceptance is claimed. Unity EditMode/Smoke remain deferred; City Viewer remains parked.

## DayTenOnly attempt stopped at protected-DACL preflight — 2026-12-01

Atlas's next DayTenOnly invocation with reviewed harness successor `a7a4c02ccba9116115d43574985fed0ce85d5be5` returned failure before `Process.Start`. The immediate summary records zero child processes and zero captured boundaries; native exit and reaped fields are null; scratch cleanup is true. No preflight result, run result, body, or stderr artifact was created. The evidence and scratch roots remain empty, and no Host process remains. The invocation did not reach GenesisResponse and produced no new product or acceptance result.

The exact gate requires each evidence/scratch directory itself to have a protected DACL. The parent DACL was protected, but the new child directories inherited owner/SYSTEM-only access without the protected-DACL flag, so `AreAccessRulesProtected` was false and the harness correctly stopped. This is an operational preflight failure, not a product test failure. No ACL, package, source, observation, or Unity state was changed. The invocation is consumed; no retry occurred. A later attempt would first need fresh empty child roots with explicitly protected DACLs, verified before launch, and new direct user authorization.

## Day 1 boundary classified — 2026-12-01

After a later RunOnce preflight passed with explicitly protected fresh evidence/scratch DACLs, Atlas launched exactly one Host child using the existing verified publication and reviewed harness. It reached `GenesisResponse`: request write completed; frame read was complete; response ID matched; status was expected; and a body was present. The bounded Day 1 body validator returned `BoundaryMismatch`. The response did not satisfy a capturable Day 1 boundary, so zero daily boundaries were recorded; no Day 1–10 progression, continuity, or Stop request was exercised.

The closed `BoundaryMismatch` category is intentionally coarse. The harness source shows it covers either failure to parse `observationIndex` as an integer or a mismatch in `absoluteDay`, `completedSequence`, `previousDigest`, or `observationIndex`. Reaching this category establishes that body type, schema, and profile checks passed, but the protected result does not identify which boundary predicate failed. No raw observation body or stderr was persisted. This narrows the failure to the initial boundary contract but does not establish whether the produced body or the expected contract is at fault.

The child exited natively with code 0, was reaped without force termination, stderr draining completed, scratch cleanup passed, and no Host remains. No observation was accepted or published. This is not a Day 10 stability pass and does not reproduce or resolve the earlier Day 5→6 `RuntimeFaulted` fault. The RunOnce authorization is consumed; no retry, rebuild, republish, or UI launch occurred. Any further Host run requires fresh direct user authorization. Core promotion remains held; Atlas native acceptance is incomplete; City Viewer remains parked.

## Day 1 harness contract mismatch verified — 2026-12-01

Read-only comparison of reviewed harness `a7a4c02ccba9116115d43574985fed0ce85d5be5` with the supported producer and its existing real-child regression confirms a concrete harness expectation defect. A fresh session emits its first observation with `observationIndex=0` and `previousDigest=null`; the producer increments the index only after writing that cut. The existing real-child test asserts this first-cut contract and then expects index `1` with the first-body digest on Day 2. DayTenOnly instead requires index `1` on the first Day 1 response.

The protected RunOnce retained only coarse `BoundaryMismatch` and no response body, so it does not prove which predicate failed in that specific run. Treat the run as inconclusive for product behavior: no daily boundary was accepted, no Day 5→6 Host behavior was tested, and no Day 10 baseline exists. The child exited normally and was reaped; scratch cleanup passed. The RunOnce authorization is consumed. No product defect or correction is claimed; a future Host run requires fresh direct user authorization.

## DayTenOnly harness correction reviewed — 2026-12-01

Core prepared harness-only successor `a485f66443baf28e8ea2f0b6411f9ab64cfe5f3b` (tree `dc71ab5d0640e9aa1b1af1abf133338b849d1825`, parent `a7a4c02ccba9116115d43574985fed0ce85d5be5`). Its only change is the DayTenOnly PowerShell harness. The first Day 1 body now requires string `observationIndex="0"` with a null predecessor; synthetic cases reject `"1"`, a numeric value, and a missing index. Independent exact-tip review passed with no findings. The author-reported parser and synthetic checks passed (46 cases); the review did not rerun them and launched no process.

The review applies only to the harness. The consumed protected `BoundaryMismatch` result remains inconclusive about the actual failed predicate; Day 1 acceptance, the Day 5→6 Host behavior, and the Day 10 baseline remain unproven. The RunOnce authorization is consumed and a future Host launch requires fresh direct user authorization. No product source, publication, or promotion changed.

## Unintended Host launch during passive preflight — 2026-12-01

Atlas reports that dot-sourcing the runner for a passive preflight entered its default mode and unintentionally started one Host child after the prior RunOnce authorization was consumed. It returned `start-rejected` at scratch validation and exited with code 1; no daily boundary or observation was captured. Atlas reports no remaining Host process or scratch residue. This is an operational invocation error, not product acceptance or a demonstrated product failure. No retry, rebuild, or republish followed. Future Host launches remain held pending fresh direct user authorization.

## Harness execution-safety correction authorized — 2026-12-01

A bounded correction of the reviewed DayTenOnly harness (`a485f66443baf28e8ea2f0b6411f9ab64cfe5f3b`) is authorized. It will require explicit SelfTest, ValidateOnly, and RunOnce modes; loading/importing/dot-sourcing and missing or invalid modes must never launch Host. ValidateOnly must share the actual RunOnce preflight predicates and return before process creation. Required tests cover all non-launch modes, failed preflight, an in-memory Day 1–10 exchange, and representative protocol/lifecycle rejection cases. Core owns implementation; Architecture General reviews the boundary; `_Garbage` updates the narrow operations guidance; Atlas is holding all runner invocations.

The product candidate and verified publication remain unchanged. No corrected harness, review, or ValidateOnly PASS exists yet, and this checkpoint authorizes no Host launch. After exact-tip review Atlas may execute only the non-launch ValidateOnly; any RunOnce needs fresh direct user authorization. Unity gates remain deferred, Core promotion held, Atlas native acceptance incomplete, and City Viewer parked.

## Execution-mode design reviewed — 2026-12-01

Architecture General approved explicit SelfTest, ValidateOnly and RunOnce modes, conditioned on making the legacy implicit multi-process path unreachable. Load/import/dot-source and absent or invalid modes must not preflight or start processes; ValidateOnly shares production preflight, returns before Host creation, and emits a sanitized result that the caller may retain separately from RunOnce evidence. RunOnce is one explicit DayTenOnly attempt, repeats preflight immediately before launch, and never retries.

`_Garbage`'s operations-guidance candidate `02e26f44510c4afbca080180d75d052e298bc04c` received independent documentation review PASS. It records the actual distinction between fixed-local-drive preparation and the consumer's ACL checker, along with passive inspection and launch/accounting safeguards. It remains local-only pending integration.

## Harness execution-safety candidate reviewed; ValidateOnly passed — 2026-12-02

Core prepared harness-only successor `f37922b34f8e3939593f7e5067e68b64a2a7c172` / tree `9fa8bf60f68a33c479f5a8ca667c093c0c597b3b`, parent `a485f66443baf28e8ea2f0b6411f9ab64cfe5f3b`. Its exact committed diff is one PowerShell harness path; the product remains the separate local-only candidate `0d19f91094beff0313f1234b1e5a5e1bed0fdc53` / tree `9e83c97f5baefc4a48bf69c6a5e80c3d7015b182`. Current Core canonical `02051d1f971f131cc73b1c50976bbd96860c057b` is an ancestor of the harness candidate. No product source or publication changed.

Independent exact-tip review returned PASS/no findings. The harness requires explicit SelfTest, ValidateOnly, or RunOnce; dot-source/import and missing/invalid modes exit before preflight or process creation; the legacy multi-process start path is inaccessible. Only the guarded DayTenOnly RunOnce path can start a Host, after repeated preflight. On PowerShell 7.6.9, parser validation had zero errors and SelfTest passed 98 synthetic cases with zero Host start attempts/processes. Direct missing/invalid CLI invocations returned `NO_LAUNCH` and did not change the zero Host process count. The in-memory exchange covers Start/Day 1, nine sequential advances through Day 10, identity and sequence continuity, predecessor-body digests, and Stop, with representative protocol and body rejection cases. The author reports the same SelfTest also passes under `pt-BR`.

The user-authorized real ValidateOnly passed against the existing candidate-bound .NET 10 publication: exit 0, `HostStartAttempts=0`, binding to the product candidate above, and all 194 inventory entries verified. Fresh protected evidence and scratch roots passed the consumer ACL checks and remained empty; the sanitized result was retained in a separate protected local record. Host process count remained zero. This is not a live Host or product acceptance result.

At the time this preflight record was written, the RunOnce authorization was pending; it was later granted and the successful result is recorded below. The earlier Day 1 `BoundaryMismatch` remains inconclusive about its exact predicate and does not establish the Day 5→6 cause or a Day 10 baseline. Core promotion remains held, Atlas native acceptance incomplete, Unity EditMode/Smoke deferred, and City Viewer parked. `_Garbage` is coordinating adoption of the operational safety lessons; redistribution restrictions are unchanged.

## DayTenOnly RunOnce passed — 2026-12-02

After the reviewed harness passed exact-tip review and real no-launch ValidateOnly, Atlas received fresh direct user authorization for one RunOnce in its executing conversation. It used local-only Core candidate `0d19f91094beff0313f1234b1e5a5e1bed0fdc53` / tree `9e83c97f5baefc4a48bf69c6a5e80c3d7015b182`, reviewed harness `f37922b34f8e3939593f7e5067e68b64a2a7c172` / tree `9fa8bf60f68a33c479f5a8ca667c093c0c597b3b`, and the unchanged verified publication.

One child started from Genesis and captured Days/sequences 1–10 with indices 0–9, stable run/world/build identity, and exact predecessor-body continuity. Stop was acknowledged; exit was 0; the child was reaped without force; stderr drained and scratch cleanup passed. Evidence remains protected and local. No observation content or hashes are published.

The earlier Day 5→6 failure was not reproduced, but its original cause remains unestablished. This headless run does not complete native Atlas UI acceptance. The one-run authorization is consumed. No retry, rebuild, republish, UI launch, or change to the user's Unity session occurred. Core promotion remains held; Unity EditMode/Smoke remain deferred; City Viewer remains parked; rights restrictions are unchanged. `_Garbage`'s docs-only successor `7f147238965f7b69dfaf51e6220c10c3b3d96875` / tree `4a9b0e1eb9f7b0b55f1d7a08a4cc6194a11450b1` passed independent review and remains local-only pending integration.
