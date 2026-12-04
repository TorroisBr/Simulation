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

The earlier Day 5→6 failure was not reproduced, but its original cause remains unestablished. This headless run does not complete native Atlas UI acceptance. The one-run authorization is consumed. No retry, rebuild, republish, UI launch, or change to the user's Unity session occurred. Core promotion remains held; Unity EditMode/Smoke remain deferred; City Viewer remains parked; rights restrictions are unchanged. `_Garbage`'s operational-policy successor `7f147238965f7b69dfaf51e6220c10c3b3d96875` / tree `4a9b0e1eb9f7b0b55f1d7a08a4cc6194a11450b1` passed independent review and remains local-only pending integration.

## Atlas live-controls package prepared — native launch held for shutdown-test investigation — 2026-12-02

Atlas prepared local-only candidate `c116fbd41b3412157832720ac7f10d5455eb4b84` / tree `825e7d09f89141b22171cb8a3b11a0f406654729`, parent `453f631d383c51cd5174a4a830f42b26ef8c5088`. The only source change updates the pinned Host apphost identity to the already validated Core publication `0d19f91094beff0313f1234b1e5a5e1bed0fdc53` / tree `9e83c97f5baefc4a48bf69c6a5e80c3d7015b182`. Independent exact-tip static review returned PASS/no findings for the pin-only diff. The candidate has not been pushed or promoted.

Atlas composed the existing verified self-contained `win-x64` Host publication into the relative `LabHost` directory and completed a Release build with `--no-restore` (native exit 0); restore and tests were not run in that build. A read-only package comparison found 194/194 files, 84,219,594 total bytes, and identical per-file path, size, and SHA-256 records between the verified publication and Atlas output. The Host apphost pin matches the composed binary; the Host bundles .NET runtime 10.0.15, while Atlas targets `net10.0`. The resulting Atlas executable is local-only and has not been launched.

Automated validation is not green: two preserved full-suite captures each report 66 passed, 2 failed, and 1 not executed out of 69 discovered. The same two child-shutdown tests fail in both captures; their controlled `ping.exe` child had exited before the assertions. The protected-producer-pair test was not executed because its required input was not configured. The cause of the two failures is unestablished; they were not rerun or resolved during package composition. The post-composition Release build does not clear these test gates.

The bounded native acceptance plan covers fresh Live/Core Genesis at paused Day 1, Step to Day 2 and the Campo Verde TRIGO 450→480 update, Slow/Normal/Fast and Pause/Resume controls, authoritative progression beyond Day 6, world selection, Dungeon Viewer return to the same Live world, Stop/reaping/cleanup, and a separate fresh Live session closed during an in-flight request. The user has explicitly held fresh launch authorization until the two child-shutdown test failures are investigated and resolved, and the executable is qualified. No Host or UI has been launched in this cycle. The prior headless Day 1–10 RunOnce remains a separate PASS and does not satisfy native acceptance.

`_Garbage` sent Atlas a workflow handoff covering passive inspection, explicit execution modes, separate preparation and process results, exact invocation before authorization, and validation of the actual evidence/scratch directory ACLs. The reviewed operational-policy candidate remains local-only; it was not integrated or promoted. Its evidence workflow requires the approved PowerShell 7.6.5 and .NET 10.0.11 pairing; the retained executable must be identity-checked before future use, with no installation or persistent environment change. Core promotion remains held; Unity EditMode/official Smoke remain deferred while the user uses another Unity Editor; City Viewer remains parked; City Foundation and ATLAS-C acceptances remain closed/PASS; redistribution restrictions are unchanged.

## Atlas shutdown-test investigation authorized — 2026-12-02

The user authorized Atlas to investigate the preserved child-shutdown failures on candidate `c116fbd41b3412157832720ac7f10d5455eb4b84` before any native launch. Existing TRXs from two full-suite captures show the child was already exited at the 100 ms `WaitForExit` check in `DisposeTerminatesOnlyAfterGracePeriodWhenChildIgnoresStdinEof` and at the 150 ms dispatcher probe in `FaultDisposalKeepsDispatcherResponsiveAndReapsOwnedChild`. Both tests use a finite `ping.exe -n 30 127.0.0.1` child, but the saved TRXs do not include its native exit code, output, or elapsed time. The evidence therefore does not yet distinguish an invalid/timing-dependent fixture from an environment-specific immediate child exit; it does not establish a product child-lifecycle defect.

Atlas is measuring that exact fixture invocation once, then will correct only the demonstrated cause. If the ping fixture is responsible, the preferred correction is a deterministic controlled child process, not arbitrary delays or retries. All grace-window, dispatcher-responsiveness, pending-operation, timeout, exact-process ownership, reaping, and cleanup assertions must remain. Required follow-up is focused shutdown regressions, the applicable full Atlas suite, and the protected producer-pair test using the already approved local evidence, followed by independent exact-tip review. Atlas/Host UI launch is held; no Core rebuild or accepted headless Day 1–10 rerun is authorized. The verified Host publication and accepted Day 1–10 result remain preserved.

In parallel, `_Garbage` is continuing the reviewed operational-policy adoption and will verify the retained approved PowerShell 7.6.5 executable identity before resolving the TRX evidence-tool requirement under the approved PowerShell/.NET pairing. Software installation and persistent workstation settings changes remain excluded. The prior policy candidate is not represented as integrated until its adoption is reconciled.

## Atlas shutdown-test fixture correction reviewed - 2026-12-02

Atlas candidate c116fbd41b3412157832720ac7f10d5455eb4b84 / tree 825e7d09f89141b22171cb8a3b11a0f406654729 remains local-only. The test-only successor is babb588a31e06ef809594187d95bf6589eaade3f / tree 15c21e2bc1fe3420be502693509ecfd6fbe62b89, parented directly on c116fbd. The recorded Atlas canonical remote-tracking ref 2abb1a9c3c8e82d5adc3262562112ff86c3b1353 is an ancestor of the candidate base. The exact diff adds one shared controlled-child test helper and replaces the child setup at two test call sites; no production code changed. The candidate has not been pushed or promoted.

The preserved prior TRXs show both failures occurred because the test child had exited before the liveness probes (100 ms and 150 ms). One measurement of the exact ping.exe -n 30 127.0.0.1 fixture exited with code 1 after 22 ms; its message was not retained, so the specific reason for that ping exit is unknown. The test fixture was unsuitable in this environment; the evidence does not establish an Atlas child-lifecycle defect. The replacement Windows-only fixture runs a no-profile, noninteractive Windows PowerShell child blocked in an infinite managed sleep, independent of network and timer completion, and does not exit on redirected stdin EOF. Grace-period, dispatcher responsiveness, state, timeout, process ownership/tree termination, reaping, and cleanup assertions remain intact.

Focused shutdown tests passed 3/3 (native exit 0). The full Atlas suite passed 69/69 (native exit 0), including ReadsTheOfficialProtectedProducerPairWhenConfigured. No restore, Core build or repeat of the accepted Core Day 1-10 run occurred. Seven lockfiles, project assets, Dungeon outputs, composed Host package, Atlas executable, and protected producer pair were unchanged. No Atlas UI, product Host, or Unity Editor was launched.

Independent exact-tip review returned PASS / VALIDATED_CANDIDATE with no actionable findings. The preserved test-run metadata records the unchanged product base c116fbd; the execution record shows the exact three-file working diff was staged unchanged after the runs and then committed as babb588, with no intervening source edits. No push or promotion occurred. The prior Release build and verified composed executable remain unchanged; automated qualification is green, but native Atlas acceptance still requires fresh direct user authorization for up to two Host sessions. Unity EditMode/Smoke remain deferred, Core promotion remains held, and City Viewer remains parked. The reviewed operations-policy candidate remains local-only pending a refreshed canonical-integration preflight; the approved PowerShell 7.6.5 identity and evidence-tool tests (182 TRX assertions, 69 package assertions) passed without installation or persistent workstation changes.

## Non-interactive continuation: City ordering and launch hold — 2026-12-02

The user intentionally stopped Computer Use and requested no further desktop interaction in this checkpoint. No Atlas or Host launch was performed after that instruction. A non-interactive Get-Process check found no WorldAtlas.Desktop or Simulation.Lab.GenesisNet10 process; no process was terminated. Native acceptance remains pending and unclassified.

Atlas test-only candidate babb588a31e06ef809594187d95bf6589eaade3f / tree 15c21e2bc1fe3420be502693509ecfd6fbe62b89 remains validated, local-only, and unchanged. Its 3/3 focused shutdown tests and 69/69 full Atlas suite (including the official protected producer-pair case) remain PASS. The prior composed executable and Host publication remain the recovery baseline; the accepted headless Host Day 1-10 result is unchanged.

Architecture General determined that City Viewer may safely precede native acceptance if Atlas performs a new non-interactive restore/build/test and exact-tip independent review, followed by one consolidated native acceptance on the integrated package. The component checks and integrated return-to-world checks must be reported separately. Integration conflicts on MainWindow.axaml, MainWindow.axaml.cs and WorldAtlas.Desktop.csproj must preserve the existing live Host binding, Pause/Step/Stop, last-valid observation, child cleanup and City/Dungeon return state.

The serialized City slot is released to the sole Atlas owner to integrate existing candidate 4806f31b3eb5174000f13aaa558799523e179068 on the validated babb588 lineage. Before replacing any output, Atlas must preserve and verify a recoverable copy of the previous composed package/executable. The approved NU1004 route is a graph restore without a global RID, update only Atlas Desktop/Tests locks if needed with no package-version churn, keep City.Core and City.ProjectFiles lockfiles byte-identical and RID-neutral, then validate locked solution restore without RID and a separate locked win-x64 Desktop consumer restore. The previously failing global-RID locked solution restore is explicitly excluded. During this record update Atlas is performing read-only candidate and failure-evidence checks; no new restore, source edit, build, test, launch, push or promotion is claimed.

The environment-health policy candidate 7f147238965f7b69dfaf51e6220c10c3b3d96875 / tree 4a9b0e1eb9f7b0b55f1d7a08a4cc6194a11450b1 remains independently reviewed and locally preserved. The approved PowerShell 7.6.5 identity is verified; evidence-tool suites passed 182 TRX assertions and 69 package assertions. Canonical integration is blocked because the available GitHub connector identity differs from the authorized push identity; no remote ref changed and no interactive sign-in was attempted. The applicability of evidence packaging to the retained Atlas TRXs is being checked read-only; no accepted product validation will be repeated for packaging.

Unity EditMode and Smoke remain deferred, not waived. Core promotion remains subject to its existing gates. City Foundation and ATLAS-C acceptance remain closed/PASS. Redistribution restrictions and the City Viewer reservation are preserved.

## City Viewer integration and evidence status — 2026-12-02

Architecture General approved City Viewer integration before native desktop acceptance, provided the integrated package receives its own applicable non-interactive validation and independent exact-tip review, followed by consolidated native acceptance. Atlas remains the sole owner of the serialized Atlas integration.

The existing validated Atlas fallback was preserved before integration work. Its 297-file output snapshot matches the prior package by path, size, and SHA-256, totals 673,875,826 bytes, and passed the protected ACL checks. No Atlas or Host launch occurred.

The reviewed City candidate was applied to the validated Atlas lineage and preserved as local-only commit `ab4576258f44a55b1c3d7135c0efd7c66b80c4e7`, tree `0de57d7cb0bb9be817485e3ee47af4e7e959c4d9`, with parents `babb588a31e06ef809594187d95bf6589eaade3f` and `4806f31b3eb5174000f13aaa558799523e179068`. The 32 staged paths were limited to intended source, build configuration, and fixtures; no generated or evidence files were staged. The candidate is UNVALIDATED. Independent source-only exact-tip review was requested; no review result is yet recorded.

The first restore invocation was malformed during command construction and passed `.WorldAtlas.sln`; MSB1009 confirmed the solution graph was not reached. A corrected no-global-RID solution restore from the WorldAtlas working directory used the approved SDK and package cache, but exited 1 during `_FilterRestoreGraphProjectInputItems` without a coded MSBuild or NuGet error. The workload-locator MSB4276 messages also appeared in prior successful restores and do not establish a cause. All nine tracked lockfiles and the approved package-cache inventory remained unchanged. Six existing project asset files were regenerated and their originals were preserved; no City asset files were produced. No build or tests were run, and no further restore was started. The cause remains unresolved; this is a restore execution blocker, not evidence of a City product defect.

The 3/3 focused shutdown and 69/69 full Atlas results, including the official protected producer-pair case, remain accepted within their original scope. No currently approved normalized TRX profile covers this 69-test Atlas population: the Atlas profile is limited to the 29-test ATLAS-A run, and the generic and Core/Lab profiles are bound to different runner populations. The originals remain preserved but are not package-verified; no product validation was repeated for packaging.

The reviewed environment-health policy candidate and evidence-tool tests remain locally preserved. The approved PowerShell 7.6.5 identity was verified and the evidence-tool tests passed 182 TRX assertions and 69 package assertions without installation or persistent environment changes. Canonical adoption and public status synchronization remain pending an authorized Git identity; no remote ref changed.

Native acceptance remains pending and unclassified after the user stopped desktop interaction. Non-interactive process inspection found no Atlas or Host process. Unity EditMode and Smoke remain deferred, Core promotion remains held, City Foundation and ATLAS-C remain CLOSED/PASS, and redistribution restrictions remain in force.

## City README review closure — 2026-12-02

The integrated implementation remains UNVALIDATED at `ab4576258f44a55b1c3d7135c0efd7c66b80c4e7` / tree `0de57d7cb0bb9be817485e3ee47af4e7e959c4d9`. Independent exact-tip source review found no blocking implementation issue and identified README documentation drift. A documentation-only successor, `dc68a219f6f704a8477264741208d973c2445732` / tree `c9413cbeef001e1157359c07a6371783a3ab04f5`, changes only `WorldAtlas/README.md`; it documents the City Viewer and the separate locked Desktop win-x64 restore, and states that the solution graph restore remains unvalidated. Independent exact-tip review of this README successor passed, as did `git diff --check`.

The restore blocker remains unresolved at `_FilterRestoreGraphProjectInputItems`; no City assets were produced. No build, test, publish, producer-pair conformance, UI launch, push, or promotion followed. The README correction does not alter the validation status or substitute for a successful restore and integrated validation.

## Non-interactive continuation: current release disposition — 2026-12-02

The validated Atlas shutdown candidate babb588a31e06ef809594187d95bf6589eaade3f remains preserved: focused shutdown regressions 3/3, full suite 69/69 including the official producer-pair test, and independent exact-tip review PASS. Its verified Host publication and accepted headless Day 1–10 result remain unchanged. No Atlas or Host process remained after the user's interrupted desktop action; the action is not classified as a product failure. Native desktop acceptance remains pending and unclassified.

City Viewer source integration is local-only at ab4576258f44a55b1c3d7135c0efd7c66b80c4e7, with README successor dc68a219f6f704a8477264741208d973c2445732 / tree c9413cbeef001e1157359c07a6371783a3ab04f5. The source review found no blocking implementation issue and the README-only exact-tip review passed. The integration is still UNVALIDATED: attempt-03's no-global-RID solution lock-generation restore was unlocked and exited 1 during graph filtering without a root-cause diagnostic; the later locked restore was never reached. The earlier malformed invocation stopped before graph evaluation. Nine locks and the package cache remained unchanged; six existing assets were regenerated and prior copies preserved; no City assets were produced. Existing evidence is insufficient for a safe retry, and the global-RID solution route remains excluded. Next gate: a materially distinct evidence-backed restore route, then locked solution and separate win-x64 Desktop restores, build/tests, independent review, and later consolidated native acceptance.

No approved normalized evidence profile covers the 69-test Atlas population. Original Atlas TRXs remain protected and are not package-verified. The evidence-tool tests passed 182 TRX and 69 package assertions using the already approved PowerShell 7.6.5 executable, without installation or persistent workstation changes.

The reviewed operations-safety candidate 7f147238965f7b69dfaf51e6220c10c3b3d96875 was fast-forwarded from remote canonical base 02051d1f971f131cc73b1c50976bbd96860c057b onto local-only adoption branch codex/core/environment-health-adoption-20261202 at the same candidate tip/tree. Its exact four-file scope is clean; no State files changed and validation was not repeated. The preserved local canonical worktree remains at 08f6700, and remote canonical remains at 02051d1. The sanitized update is committed locally on this documentation-only branch. The GitHub status branch remains at 19064a6e3e1371f45480784f76d1425df5ebf2c1 because the available publisher identity is unauthorized; no alternate identity was used.

Unity EditMode and Smoke remain deferred. Core promotion remains held; City Foundation and ATLAS-C remain CLOSED/PASS. No production source, binaries, protected evidence, observation content, or unrelated component is included in this documentation update.

## City restore recovery: graph diagnostic and lock-generation preflight — 2026-12-02

The user-authorized attempt-04 graph-only evaluation on City integration candidate `dc68a219f6f704a8477264741208d973c2445732` / tree `c9413cbeef001e1157359c07a6371783a3ab04f5` completed with native MSBuild exit 0. It enumerated the expected eight-project solution graph, including the Atlas Desktop/Tests references to City.Core and City.ProjectFiles and the City.ProjectFiles reference to City.Core. No global RID was supplied; neither City graph node contained `win-x64`. Nine lockfiles, six existing assets, the approved package-cache inventory and candidate remained unchanged. This proves graph evaluation only; it is not a restore/build/test result.

Architecture General approved one solution-root lock-generation restore with no global RID, preserving locked mode for every project except the exact Atlas Desktop and Tests consumers, through a temporary project-scoped targets file. City.Core and City.ProjectFiles locks must remain byte-identical and RID-neutral; all other existing package versions and content hashes must remain unchanged. Only after reviewing the exact lock delta may Atlas run the separate locked no-RID solution restore and locked `win-x64` Desktop restore.

Attempt-05 did not reach MSBuild. Its PowerShell runner failed in preflight because a double-quoted target-condition check expanded `$(MSBuildProjectFullPath)` as PowerShell command substitution. Reconciliation found no restore process or restore outputs; candidate, locks, assets and cache remained unchanged. The failed runner was preserved. The single restore authorization remains unused; Atlas is correcting only this quoting defect, then will recheck syntax and all non-launch preconditions before the one approved attempt. No restore, build, test, publish or UI launch is currently claimed for the City candidate.

The validated Atlas shutdown candidate `babb588a31e06ef809594187d95bf6589eaade3f` / tree `15c21e2bc1fe3420be502693509ecfd6fbe62b89` and the previously composed Host publication remain preserved. Its focused 3/3 and full 69/69 results, including the protected producer-pair case, and accepted headless Host Day 1–10 run remain applicable to their original inputs; none was repeated. Native acceptance remains pending, and no Atlas, Host or Unity process was launched in this cycle.

## City consumer lock-generation result — 2026-12-02

The single authorized attempt-05 lock-generation restore on candidate `dc68a219f6f704a8477264741208d973c2445732` / tree `c9413cbeef001e1157359c07a6371783a3ab04f5` completed with native exit 0. A first launcher invocation failed in the runner's PowerShell preflight before MSBuild started; that preserved runner copy was not a restore attempt. The corrected runner passed its non-launch checks and ran the one approved restore with no global RID and a ten-minute process cap.

Independent review of all nine lockfiles confirms exactly two changed: Atlas Desktop and WorldAtlas.Tests. Both gained only City.Core and City.ProjectFiles project entries; the Tests lock's WorldAtlas.Desktop project entry now includes those City references. Existing package versions/content hashes had no churn. City.Core and City.ProjectFiles lockfiles remain byte-identical and RID-neutral. The cache inventory and candidate tree remained unchanged.

The runner's asset-reference predicate returned false because it searched the wrong project.assets.json field. Read-only inspection confirmed the expected City project dependencies/libraries in Desktop and Tests assets and City.Core in City.ProjectFiles assets. The City assets contain no RID target; Desktop retains its expected win-x64 target. No build/test ran. With the lock delta reviewed, Atlas is authorized to continue only with the locked no-RID solution restore followed by the separate locked win-x64 Desktop restore, checking the lock and asset invariants after each. No global-RID solution restore is in scope.

## City locked restore gates — 2026-12-02

The attempt-06 locked no-global-RID solution restore passed with native exit 0. All nine lockfiles and the package-cache inventory remained unchanged; the candidate remained exact. Only the expected Desktop and Tests project.assets.json files changed. Read-only checks confirmed City project libraries in the Atlas assets, RID-neutral City assets, and the expected Desktop `win-x64` target. No build or tests followed yet.

The separate locked `win-x64` Desktop restore remains pending. Two attempt-07 launches passed the non-launch checks but were blocked by the runner's immediate process guard before `Process.Start`; neither wrote an invocation/native-exit record or changed locks, assets, source, or cache. The observed dotnet/MSBuild process was not terminated or interacted with; subsequent read-only Get-Process snapshots were clear, while CIM command-line access was unavailable. The approved SDK/cache identities remain verified. Atlas will preserve attempt-07 and make at most one fresh protected attempt in a later clear process window, rechecking all inputs and the prior solution gate. If the immediate guard blocks again, stop this route. No win-x64 restore, Release build, or test run is claimed.

## City locked win-x64 Desktop restore — attempt-08 — 2026-12-02

This entry supersedes the prior pending wording for the separate Desktop consumer restore. The City integration source candidate remains local-only at `dc68a219f6f704a8477264741208d973c2445732` / tree `c9413cbeef001e1157359c07a6371783a3ab04f5`; its working tree carries the previously reviewed, uncommitted lock deltas limited to Atlas Desktop and WorldAtlas.Tests. City.Core and City.ProjectFiles lockfiles remain byte-identical and RID-neutral.

Several attempt-08 setup and read-only preflight commands failed before `Process.Start` because of PowerShell wrapper defects (reserved `$HOME` variable use and malformed inline expressions). Those were preparation failures, not restore attempts; each is preserved. The final non-launch preflight passed candidate, prior locked-solution restore, nine lockfiles, eight assets, cache, pinned SDK/response file, exact arguments, protected attempt directories, and runner hash checks. The runner has an immediate dotnet/MSBuild process guard adjacent to `Process.Start`.

The single authorized locked `win-x64` Desktop restore then ran once and exited 1 without timeout; the child was reaped. Captured diagnostics contain four `NU1004` errors, two for City.Core and two for City.ProjectFiles, requiring `win-x64` targets absent from their unchanged RID-neutral locks. Read-only post-state confirms actual RID propagation into the generated City assets (`netstandard2.1/win-x64` for City.Core and `net10.0/win-x64` for City.ProjectFiles), so the reported City RID-neutrality failure is not a wrapper predicate issue. Desktop retains its expected `win-x64` target and both City project references. All nine locks, candidate tree, and approved cache inventory remain unchanged; no source, lock, or cache edit followed. The generated City assets now contain the failed restore's RID targets and are not treated as passing evidence.

This attempt consumes the authorized Desktop restore. No build, test, publish, retry, UI launch, or Unity action followed. The locked no-RID solution restore remains PASS; the separate locked win-x64 consumer gate is FAIL/pending a newly reviewed route that preserves the City RID-neutral lock contract. Do not repeat the known global-RID solution restore or weaken the City lock requirement. The integrated candidate remains UNVALIDATED; Atlas build/tests and independent exact-tip review remain downstream gates.

## Operational-safety adoption and TRX tool runtime — 2026-12-02

The reviewed four-file environment-health/execution-safety candidate is `7f147238965f7b69dfaf51e6220c10c3b3d96875` / tree `4a9b0e1eb9f7b0b55f1d7a08a4cc6194a11450b1`, based on fetched remote Core canonical `02051d1f971f131cc73b1c50976bbd96860c057b`. It is a clean fast-forward candidate (six commits ahead, zero behind), with exact-tip review PASS and accepted focused validation of 182 TRX assertions and 69 package assertions. The approved retained PowerShell 7.6.5 executable identity was verified and used without installation or persistent workstation changes. No product inputs changed and no product validation was repeated.

Canonical integration/publication remains blocked because the connected GitHub account is not the authorized publisher. No push or alternate identity was used. The candidate remains local-only on `codex/core/environment-health-adoption-20261202`; the old canonical worktree/ref was preserved. The evidence-tool runtime requirement is resolved locally, but canonical adoption is not claimed. The public status mirror has a sanitized local update; remote synchronization remains blocked by the same publisher identity mismatch.

## City RID propagation cause — read-only source trace — 2026-12-02

This section corrects an earlier read-only report that incorrectly said the City project references lacked RID-removal metadata. The report inspected XML child nodes and missed attributes. The exact candidate's Desktop→City.Core and Desktop→City.ProjectFiles ProjectReference elements already have `GlobalPropertiesToRemove="RuntimeIdentifier"`. The attempt-08 diagnostic log shows that `--runtime win-x64` supplied the plural global property `RuntimeIdentifiers=win-x64`; the existing edge metadata removes only the singular `RuntimeIdentifier`, so the plural property flowed into both City projects and through City.ProjectFiles→City.Core. This matches the generated City RID targets and four `NU1004` errors. The attempt-08 failure mechanism is therefore established; the project-reference metadata was not missing.

The corrected route was a locked Desktop-root restore with no `--runtime` or global RID, using the project's declared `RuntimeIdentifiers=win-x64`. Architecture General reviewed the attempt-09 graph/property and runtime-pack evidence and approved one such restore. Attempt-10 is recorded below; it reached MSBuild and failed on NuGet vulnerability-data access, not on the City RID graph.

## City Desktop-root RID-neutral graph preflight — attempt-09 — 2026-12-02

The protected, non-restoring attempt-09 preflight ran against the unchanged City candidate `dc68a219f6f704a8477264741208d973c2445732` / tree `c9413cbeef001e1157359c07a6371783a3ab04f5`. Pinned SDK 10.0.404 evaluated the Desktop project as the restore-graph root with the active response file, `RestoreRecursive=true`, one MSBuild node and node reuse disabled. The command supplied no `--runtime` and no RID global-property assignment. Native `GenerateRestoreGraphFile` exit was 0; the child was reaped without timeout.

The seven-node graph contains Desktop, Observations, Viewport, Dungeon.Core, Dungeon.ProjectFiles, City.Core and City.ProjectFiles. Desktop has `net10.0` and `net10.0/win-x64` graph targets, with its project-declared `RuntimeIdentifiers=win-x64`; City.Core (`netstandard2.1`) and City.ProjectFiles (`net10.0`) have no RID targets. The three required .NET 10.0.15 self-contained runtime-pack archives are already in the approved cache and each archive's SHA-512 matches its `.nupkg.sha512` sidecar. The cache `.nupkg.metadata` content hash is NuGet's package-content hash, which excludes the signature file for signed packages; it is not expected to equal the raw archive hash ([NuGet metadata design](https://github.com/NuGet/Home/wiki/Nupkg-Metadata-File), [NuGet PackageArchiveReader](https://github.com/NuGet/NuGet.Client/blob/dev/src/NuGet.Core/NuGet.Packaging/PackageArchiveReader.cs)).

All nine lockfiles, eight existing assets, graph inputs, candidate, and runtime-pack cache files remained unchanged. Protected evidence/temp/CLI-home roots passed owner/SYSTEM ACL checks; no dotnet/MSBuild process remained after graph generation. This is graph/property and package-availability evidence only, not a restore/build/test/publish result. Architecture General accepted the route. Atlas then preserved attempt-08/09 and prepared attempt-10; runner preparation hit pre-launch quoting/pattern/binding errors, all before MSBuild and without a process launch. The final attempt-10 static checks passed and the native restore result is recorded below. No UI, product Host or Unity process was launched.

## Corrected locked Desktop-root restore — attempt-10 — 2026-12-02

On the exact City candidate `dc68a219f6f704a8477264741208d973c2445732` / tree `c9413cbeef001e1157359c07a6371783a3ab04f5`, Architecture-approved attempt-10 ran a locked restore with WorldAtlas.Desktop as root and no `--runtime` or RID global property. Final static preflight passed the pinned SDK/response-file/cache bindings, exact target/arguments, candidate, nine lock baselines, eight asset baselines, protected directories, and clear process guard. The one native restore exited 1 after 3.9 seconds; it did not time out and the process was reaped.

MSBuild reported two `NU1900` errors, for City.Core and WorldAtlas.Desktop: NuGet could not retrieve vulnerability data because access to a path was denied, and the existing warnings-as-errors policy promoted the audit failures to errors. The `MSB4276` workload-locator messages were nonfatal and are not the cause. This is an audit-data access blocker; it does not demonstrate a City RID graph failure.

Post-restore checks: candidate and source unchanged; all nine lockfiles byte-identical; approved package-cache inventory unchanged. Desktop assets include `net10.0` and `net10.0/win-x64` with both City project references. City.Core and City.ProjectFiles assets are RID-neutral. Only WorldAtlas.Desktop, City.Core and City.ProjectFiles project.assets.json changed; the other five were unchanged. No build, tests, publish, UI launch, or Unity action followed. The corrected restore authorization is consumed; no retry occurred. The integrated City candidate remains UNVALIDATED pending a separately reviewed resolution of vulnerability-audit data access and then the build/test/review gates.

Read-only Architecture and operations triage confirms `NuGetAudit=true`, `TreatWarningsAsErrors=true`, nuget.org as the package source, and no explicit audit source or source credentials. The log records a successful request to the vulnerability resource and no HTTP/TLS/DNS failure, but omits the denied pathname and inner exception. Attempt-10 also did not record `NUGET_HTTP_CACHE_PATH`, `NUGET_SCRATCH`, or the effective NuGet HTTP-cache/scratch paths, so no path can be tied to the denial. The failure is therefore an unresolved local-path access problem during audit retrieval; its exact cause is not established. No cache, ACL, source, project setting, or environment change was made. Any further diagnostic/restore requires a separately bounded, privacy-safe authorization that captures the denied path; do not disable vulnerability auditing or repeat this restore blindly.


## NuGet audit denial — bounded CDB diagnostic proposed — 2026-12-02

The attempt-10 locked Desktop-root restore failed with NU1900 because vulnerability-data retrieval encountered an access-denied filesystem path. The original log does not identify the path or inner exception, so the exact cause remains unestablished. The restore attempt is consumed; no retry is authorized by this record.

Architecture General accepts a narrow user-mode CDB investigation in principle. The proposed capture is limited to STATUS_ACCESS_DENIED file operations from the pinned dotnet restore process and its spawned MSBuild child, retaining the exact path, operation, process/thread identity, and only the minimal stack needed to correlate the denial with NU1900. The preflight must also record whether NuGet HTTP-cache and scratch settings are explicit or default, and the effective locations. The run must be time-bounded and write only to protected evidence. No global tracing, unrelated process inspection, dumps, configuration changes, cache/ACL changes, or audit bypass are in scope.

Atlas Orchestrator is preparing a candidate-bound diagnostic runner for static inspection. No CDB diagnostic or restore has run. A fresh direct user authorization is required before any instrumented restore execution. The candidate, locks, approved cache, and existing evidence remain preserved; no build or tests followed attempt-10.


## CDB diagnostic runner preflight — path-resolution gap — 2026-12-02

Atlas prepared a static-only runner for the attempt-10 NU1900 investigation. Its parser check passed, it binds the exact local City candidate and restore inputs, limits file-operation hooks to four native path calls, filters for STATUS_ACCESS_DENIED, captures operation/process/thread and a bounded stack, and applies a ten-minute timeout. The evidence parent is protected. No debugger, restore, build, test, cache operation, or product/UI process was started; no fresh run directories were created.

Static review found one material gap: the hooks capture ObjectName and RootDirectory, but do not resolve a non-null RootDirectory handle. When ObjectName is relative, the current record cannot establish the exact fully qualified denied path required by this diagnosis. The runner is not yet ready for independent review or execution. Architecture General has been asked whether the handle must be resolved and, if so, which narrowly scoped method is acceptable.

Preserve the existing runner. Do not execute the debugger or restore. After Architecture disposition, any enhancement remains static-only and must establish the exact path and protect evidence. Then obtain independent review and real preflight. A fresh direct user authorization is required before any instrumented restore. This diagnostic state does not change the City candidate, locks, cache, accepted Atlas validations, or deferred Unity gates.


## Architecture disposition — resolve RootDirectory at call entry — 2026-12-02

Architecture General accepts the documented CDB `!handle <handle> 4` query for the relative-name gap, subject to call-lifetime safeguards. Resolve each non-null RootDirectory handle at entry while the exact debuggee is selected and stopped; bind the resolved name and ObjectName to the same PID/thread/call, then correlate the return. Persist the composed path only when that call returns STATUS_ACCESS_DENIED. A null RootDirectory uses the supplied absolute ObjectName. If the handle name, call binding, or correlation is absent or ambiguous, record the path as unresolved.

Before independent review, the static successor must demonstrate exact-process handle lookup, entry/return correlation, protected-only persistence, and synthetic cases for absolute paths, equal relative names under different roots, closed/reused handles, missing names, and successful calls that emit no record. Atlas is preparing this narrow change to the existing runner. No CDB, restore, build, test, or product process has run. The command-file behavior remains unexecuted. A fresh direct user authorization remains required before any instrumented restore.


## CDB hook successor draft incomplete — 2026-12-02

Atlas prepared an additive hook/startup draft and runner successor, preserving the original runner and command files. The successor parses with zero PowerShell errors, but the entry/return correlation integration did not apply. The synthetic cases and static checks for exact-path correlation and denial-only persistence have therefore not run; the files remain incomplete drafts and are not ready for independent review or execution.

No fresh run roots were created and no ACLs changed. No CDB, restore, build, test, cache operation, or product process started. Atlas is continuing only the parser-correlation/static-verification correction. No diagnostic execution is authorized here; a fresh direct user authorization remains required after independent review and real preflight.


## CDB runner v3 prepared — independent review pending — 2026-12-02

Atlas completed an additive static successor while preserving the original runner and prior drafts. PowerShell parsing reports zero errors. Explicit non-launch SelfTest passes 9 synthetic cases and 10 static correlation/persistence checks; HostStartAttempts=0. The final process snapshot contains no CDB, dotnet, or MSBuild process. No fresh run directories were created and no ACLs changed. The entry hook resolves non-null RootDirectory names while the call is active, correlates the return by operation and thread/process call identity, and persists a path only for the matching STATUS_ACCESS_DENIED result. Missing, ambiguous, or mismatched data remains unresolved; successful returns discard pending state.

Independent exact-file review is pending. CDB command-file syntax and live extension output are not runtime-confirmed; synthetic tests do not exercise a real debugger output stream. No CDB, restore, build, test, cache operation, or product process has run. Fresh direct user authorization is still required before any instrumented restore.


## CDB runner v3 independent review — changes required — 2026-12-02

The independent exact-file review verified the candidate/SDK/response/locked-restore bindings, nine lockfiles, parser result, and static SelfTest report. No CDB or restore ran during review.

The review found four gaps: return-hook processing may be skipped because the breakpoint command resumes too early; the handle-name flags and type parser disagree and do not cover filesystem-directory handles; the result does not correlate a sanitized NU1900 occurrence and dotnet exit with the denied operation; and queue/stream draining and owned-child exit checks are not fully bounded.

Atlas is preparing a narrow static successor while preserving earlier drafts. It needs another independent review and non-launch checks. A controlled CDB fixture and the actual instrumented restore both remain unexecuted; any CDB execution requires fresh direct user authorization after the exact route is reviewed. The failure cause is still unknown.


## CDB runner v5 submitted for independent review — 2026-12-02

Atlas prepared an additive v5 runner while preserving earlier drafts. Owner-reported checks: PowerShell parsing has zero errors; SelfTest passes 30 synthetic/static assertions and reports HostStartAttempts=0. No CDB, restore, build, test, or product process was started; no new run roots or ACL changes. v5 is submitted for independent exact-file review. CDB command-file semantics and actual process-exit output remain unverified pending a separately authorized controlled fixture/run. The NU1900 filesystem-access cause remains unknown. No diagnostic restore is authorized by this record.


## CDB runner v5 independent review — changes required — 2026-12-02

The exact runner files and static bindings were verified. The independent review found four remaining issues: breakpoint IDs may be allocated differently from the IDs later removed, command quoting is unsafe and the ID counter can exhaust; CDB emits an unprefixed hexadecimal PID that the parser misreads; NU1900 and dotnet exit are not linked to the denied operation/process tree; and process tracking can mark completion without exit evidence for every target child.

Atlas is preparing a static correction. No CDB fixture or restore is authorized. Actual debugger command behavior and process-exit output remain unverified, and the NU1900 cause is still unknown.


## CDB runner v6 independent review — changes required — 2026-12-02

The static runner review confirmed corrections to breakpoint ID handling, hexadecimal process identifiers, fail-closed process-query classification, and bounded output processing. Four actionable gaps remain: the startup loads a different hook file from the one v6 verifies; entry/return stack-pointer keys do not match; per-target exit/reaping evidence is not populated; and NU1900 occurrences are not bound to the denied process operation. The runner is not ready for execution.

Atlas is preparing a narrow successor. No CDB fixture or restore ran during review, and the access-denied cause remains unknown. Any debugger fixture or instrumented restore requires direct user authorization after exact review and preflight. Product source and package inputs remain unchanged.


## CDB runner v7 prepared — independent review pending — 2026-12-02

Atlas prepared a static-only successor that addresses the previous review findings. Its PowerShell parser check passed and 43 synthetic assertions passed with zero Host starts. It aligns the loaded and verified hook files, uses consistent entry/return correlation, tracks process status per target, and keeps NU1900 attribution explicitly inconclusive when process ancestry is not verified. Exit codes remain unavailable. Independent exact-file review is pending.

No CDB, restore, build, test, or product process ran. Actual debugger command behavior and process-exit output remain unverified. The access-denied cause is unknown; product source and package inputs remain unchanged.


## CDB runner v7 independent review — changes required — 2026-12-02

The review accepted the prior fixes but found three remaining issues: the runner may report success after CDB command errors or unmatched calls; denial evidence can contain unvalidated interleaved stderr; and preflight allows evidence, scratch, and CLI-home roots to be identical. The runner is not ready for execution.

NU1900 bookkeeping is explicitly invocation-bound and leaves PID/cause attribution inconclusive, which does not establish causation. No CDB, restore, build, test, or product process ran. A controlled debugger fixture and instrumented restore remain gated by direct user authorization; the underlying access-denied cause is unknown.


## CDB runner v8 prepared — independent review pending — 2026-12-02

Atlas prepared a static-only v8 successor. PowerShell parsing passed and 52 synthetic assertions passed with zero Host starts. The draft rejects colliding protected roots, filters denial evidence to validated bounded debugger frames, and fails closed when capture is incomplete or command/correlation errors occur. Independent exact-file review is pending.

No CDB, restore, build, test, or product process ran. Real debugger command behavior remains unverified. NU1900 attribution is invocation-bound but does not establish causation; the access-denied cause remains unknown. A controlled CDB fixture and instrumented restore require separate direct user authorization.


## CDB runner v8 independent review — NEEDS_CHANGES — 2026-12-02

Architecture General reviewed the exact v8 runner. The owner-reported PowerShell parser check had zero errors and 52 synthetic SelfTest assertions passed with no Host start. The reviewer performed no CDB, restore, or product-process execution.

Two blockers remain. First, the hook runs `kb 6`, which includes arguments in stack output, while the parser accepts only a reduced synthetic frame shape; actual denial frames may be rejected and make capture incomplete. Second, a run with no observed entry/return calls can still be marked `DebuggerCaptureComplete=true`; completion must require at least one correctly correlated call in the root dotnet restore target. Atlas is preparing a narrow static successor with matching documented-format fixtures and a no-call rejection case.

No CDB command semantics or actual debugger output has been exercised. No restore, build, test, or product process ran. The NU1900 cause remains unknown, and this diagnostic cannot yet be considered executable-ready. Any later CDB fixture and instrumented restore remain subject to their separate direct user authorizations after exact review and preflight. Product source, locks, cache, and publication remain unchanged.


## CDB runner v9 prepared — independent exact-file review pending — 2026-12-02

Atlas submitted an additive static-only v9 runner for the unchanged City integration candidate. Owner-reported PowerShell parsing has zero errors; 54 synthetic SelfTest assertions passed with no Host starts; a read-only process snapshot found no CDB, dotnet, or MSBuild process.

The v9 draft changes the stack command to `knL 6` and filters numbered `frame / Child-SP / RetAddr / Call Site` output, with synthetic accept/reject cases. Capture completion now requires at least one fully matched entry/return pair for the root dotnet restore target and canonical native-call key; armed/no-call, non-root, or mismatched pairs remain incomplete. The v8 fail-closed assessment, validated-frame-only evidence persistence, and distinct protected-root checks remain.

Independent exact-file review is pending. No CDB fixture/run, restore, build, product test, or process was executed. Actual CDB command/output behavior remains unverified, and the NU1900 access-denied cause and any causal relation remain unknown. This runner is not executable-ready. Any later CDB fixture and instrumented restore require their own direct user authorization after exact review and preflight.


## CDB runner v9 independent review — static PASS; debugger fixture pending — 2026-12-02

Architecture General independently reviewed the exact v9 runner with no findings. It confirmed the `knL 6` stack command/filter shape and that capture closure requires a confirmed entry/return pair for the root dotnet restore process with one canonical native-call key. A marker without a call, non-root or mismatched calls, pending calls, and capture errors cannot pass. Protected evidence persistence and distinct-root checks remain fail-closed. The reviewer verified the candidate, SDK/CDB/response/restore bindings, nine lockfiles, eight assets, and the reviewed hook file in both startup routes.

The owner-reported static checks were 54 synthetic SelfTest assertions passed with no Host starts. No file was changed by review; no SelfTest, CDB, restore, product test, or process ran during independent review.

This is static runner review only. A separately authorized controlled CDB fixture is still required to verify actual frame formatting, breakpoint reuse, root-process identification, and child-exit output. The instrumented locked restore remains a separate execution gate. NU1900 cause and any causal link to an access denial remain unknown. No CDB fixture or restore is authorized by this review.


## Operational-safety adoption and evidence-tool runtime — preflight complete, promotion blocked — 2026-12-02

The reviewed environment-health/execution-safety adoption candidate `7f147238965f7b69dfaf51e6220c10c3b3d96875` / tree `4a9b0e1eb9f7b0b55f1d7a08a4cc6194a11450b1` was reconciled against live Core canonical `02051d1f971f131cc73b1c50976bbd96860c057b`. It remains a clean local-only candidate, six commits ahead and zero behind, with its reviewed four-path diff and exact-tip review intact. The approved helper test has 31 assertions; already accepted evidence-tool suites remain 182 TRX assertions and 69 package assertions. Relevant tooling/test files are byte-identical to current canonical, so product validation was not repeated.

The retained PowerShell 7.6.5 runtime was identity-checked without execution and has a valid Microsoft Authenticode signature. No software installation, persistent environment change, or product/cache/evidence modification occurred.

Promotion and the associated `CORE_STATE.md` delivery record remain blocked because the active GitHub publisher identity does not match the authorized publisher. No push or alternate identity was used; the local candidate and stale canonical worktree remain preserved.


## Authorized CDB command-semantics fixture — prelaunch wrapper failed; no CDB run — 2026-12-02

The user authorized one bounded fixture against the pinned x64 debugger and controlled `cmd.exe` target. Preflight identity and exact-argument validation passed, and the fresh protected evidence/scratch/temp directories were checked. Several command-wrapper defects then stopped execution before `Process.Start`; the final corrected wrapper exited nonzero with no output before writing its start-intent record.

Read-only reconciliation found no launch, native-exit, result, stdout/stderr records, or CDB/target process. The protected command file, preflight records, directories, and ACLs were preserved. The exact final wrapper predicate cannot be recovered, so this is an inconclusive operational prelaunch failure, not evidence of debugger or product failure.

No CDB run occurred, so actual debugger semantics remain untested. No City restore, build, test, product/UI/Unity execution, retry, or publication occurred. The fixture was stopped; a further execution requires fresh direct authorization for a corrected exact invocation. The NU1900 cause remains unknown.


## NU1900 supported recovery reassessment — diagnostic proposal ready, no restore run — 2026-12-02

The City integration candidate remains `dc68a219f6f704a8477264741208d973c2445732` / tree `c9413cbeef001e1157359c07a6371783a3ab04f5`. No restore, build, test, CDB, product process, or UI ran in this reassessment. The failed attempt-18 fixture and prior diagnostic artifacts remain preserved.

Attempt-06 passed a locked no-global-RID restore rooted at the WorldAtlas solution. Attempt-10 failed a locked no-global-RID restore rooted at the Desktop project with four NU1900 diagnostic occurrences across City.Core and WorldAtlas.Desktop. Both records bind the same candidate, SDK, working directory, active response file, lock set, package-cache inventory, and recorded current SID. Their root/arguments differ. Attempt-local CLI-home/TEMP/TMP values differ, and only attempt-10 records an explicit NUGET_PACKAGES override. The complete inherited environment, token elevation, HTTP-cache/scratch paths, effective audit-source list, and per-user config contents/hash were not retained. The denied path and native operation remain unidentified; the evidence does not establish an ACL cause.

The versioned WorldAtlas NuGet.Config clears package sources and defines nuget.org as the sole package source; it has no auditSources. Attempt-10 records nuget.org as the effective RestoreSources. NuGet configuration is hierarchical, so the saved evidence cannot determine whether another level supplied audit settings. Attempt-10 recorded NuGetAudit=true and TreatWarningsAsErrors=true. No HTTP/TLS/DNS failure was reported.

The supported next discriminator, after fresh direct user authorization, is one locked Desktop-root Restore on the same candidate, pinned SDK, working directory, active response file, and approved cache, with no global RID and only invocation-scoped `NuGetAudit=false` added:

```text
dotnet msbuild .\src\WorldAtlas.Desktop\WorldAtlas.Desktop.csproj -target:Restore -property:RestoreLockedMode=true -property:NuGetInteractive=false -property:NuGetAudit=false -maxcpucount:1 -nodeReuse:false -verbosity:diagnostic
```

A pass would establish dependency resolution with audit skipped, not an audit/security qualification or the root cause. Preserve and compare the candidate, nine locks, eight assets, and cache; do not clear or replace caches. Do not retry this bounded diagnostic.

The NuGet-only `https://data.nuget.org/v3/index.json` audit endpoint is documented but not attempted; the saved diagnostics do not show a network failure, and effective audit sources are unknown. The .NET 10 `dotnet package list --vulnerable --include-transitive --no-restore --format json` route is supported for a separate audit, but it is not accepted as equivalent to restore-time coverage until all project/framework/RID graphs, source freshness, severity handling, and incomplete-result behavior are independently reviewed. The normal locked restore with audit enabled remains the release gate. [NuGet Audit](https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages), [NuGet configuration hierarchy](https://learn.microsoft.com/en-us/nuget/consume-packages/configuring-nuget-behavior), [dotnet package list](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-package-list).

No candidate, source, lock, cache, ACL, persistent environment, or CDB artifact changed. The NU1900 cause remains unknown; the proposed diagnostic is not authorized or executed.

## NU1900 diagnostic restore — dependency resolution passes with audit disabled — 2026-12-02

Atlas Orchestrator completed the single user-authorized diagnostic restore on the unchanged local-only City integration candidate dc68a219f6f704a8477264741208d973c2445732 / tree c9413cbeef001e1157359c07a6371783a3ab04f5. The effective inputs were pinned .NET SDK 10.0.404, the existing WorldAtlas automatic response file, a locked Desktop-root Restore, no global RID, and the invocation-only NuGetAudit=false property. The approved package cache and current process-scoped temporary roots were retained; no persistent environment or NuGet configuration changed.

Native exit was 0, the process was reaped without timeout, and the diagnostic log reports success with zero warnings/errors. NuGetAudit=false was effective across the restore graph; no NU1900 or NU1004 was reported. Seven projects were resolved: WorldAtlas.Desktop, WorldAtlas.Observations, Simulation.Ui.Viewport, Dungeon.Core, Dungeon.ProjectFiles, City.Core, and City.ProjectFiles. Desktop assets contain both City project libraries and net10.0/win-x64 targets; City.Core remains netstandard2.1-only and City.ProjectFiles net10.0-only, both without a win-x64 target.

All nine lockfiles remained byte-identical to the pre-run state; the two already-reviewed Desktop/Tests lock deltas were present before execution. Candidate identity and automatic response file remained unchanged. The approved global package cache inventory remained at 2,449 files and 1,708,894,538 bytes with the same recorded inventory fingerprint. Eight pre-restore project.assets files were copied and hash-verified before execution; seven graph assets were regenerated and the original bytes remain available. Protected invocation, output, result, and backup records are retained under the private attempt-19 evidence set.

This is a dependency-resolution diagnostic PASS only. It shows the graph can restore with vulnerability auditing disabled and narrows the earlier failure to the audit-enabled path, but does not identify whether the denied operation involved source retrieval, local access, configuration, or another audit-specific condition. No VulnerabilityInfo retrieval was performed in this diagnostic. The repository NuGet.Config clears inherited package sources and selects nuget.org; no auditSources entry exists in the inspected configuration hierarchy, so audit sources fall back to effective packageSources. Audit-enabled locked restore remains mandatory for qualification. No build, tests, CDB, product process, UI, or Unity action was run.

Next gate: resolve the audit-enabled NU1900 access failure through a supported, reviewed mechanism, then complete the normal locked restore, build, tests, and independent review for the City integration. Do not repeat the no-audit diagnostic or the known-invalid global-RID restore.

## NU1900 recovery — audit-enabled locked restore passes — 2026-12-02

Atlas Orchestrator completed one directly authorized, audit-enabled locked Desktop-root restore for the local-only City integration candidate `dc68a219f6f704a8477264741208d973c2445732` / tree `c9413cbeef001e1157359c07a6371783a3ab04f5`. The pinned .NET SDK 10.0.404, active automatic response file, approved global package cache, and no-global-RID project graph were retained. The invocation used `RestoreLockedMode=true`, `RestoreForce=true`, `RestoreForceEvaluate=false`, `NuGetAudit=true`, `NuGetAuditMode=all`, and `NuGetAuditLevel=low`, with fresh protected process-scoped HTTP-cache, scratch, temp, and CLI-home directories. No canonical or user NuGet configuration changed.

The native restore exited 0 and was reaped without timeout or forced termination. Restore counters were 7 projects, 7 audited, and 0 skipped. The effective audit source was `nuget.org`; audit mode and severity were `all` and `low`; no `NU1900` occurred. The fresh HTTP cache was empty before the invocation. Afterward it contained the nuget.org service index advertising a `VulnerabilityInfo` resource, a vulnerability index, and a nonempty vulnerability-data response containing advisory records. This corroborates successful audit-data retrieval for the 7/7 audited projects. The original result's `VulnerabilityInfoRetrieved=false` flag was a detector false negative: it searched standard output for a diagnostic marker, while MSBuild emitted only the requested counter-property JSON. The original result remains preserved; a separate protected reconciliation records the cache evidence and this limitation.

All nine lockfiles remained unchanged, and the approved global package cache inventory was unchanged. The seven projects in the Desktop-root restore had their assets refreshed and verified against the recorded post-state; the backed-up `WorldAtlas.Tests` assets were outside that graph and remained unchanged. Desktop assets include `net10.0/win-x64`; `City.Core` and `City.ProjectFiles` remain RID-neutral. The protected pre-run asset copies remain available. No source or configuration changed.

Architecture General confirmed the earlier locked no-global-RID solution restore (attempt-06) applies to this candidate's exact source/lock identity, and attempt-20 satisfies the locked `win-x64` Desktop restore gate. No further restore is required for those gates. The historical attempt-10 `NU1900` cause remains unknown; success with fresh process-scoped paths does not establish which earlier path or operation was denied.

This completes the audited restore gate only. Release build, focused City Viewer tests, full applicable Atlas regression with the approved protected producer pair, exact-tip independent review, and integrated executable preparation remain pending. No product Host, Atlas UI, CDB, Computer Use, or Unity process ran.

## City Viewer lock integration — qualification in progress — 2026-12-02

Atlas committed the two reviewed consumer lock updates on the local-only City candidate: `caff69264230e7b65c38a78e80b0cbcbf8d614b3`, tree `59a5b9ac373e11aadf59a9e3f29deda1002c156c`, parent `dc68a219f6f704a8477264741208d973c2445732`. The only changed paths are `WorldAtlas/src/WorldAtlas.Desktop/packages.lock.json` and `WorldAtlas/tests/WorldAtlas.Tests/packages.lock.json`; existing resolved package versions/content hashes were retained, and the approved locked restore completed without modifying any of the nine lockfiles. The earlier no-global-RID solution restore and the audited `win-x64` Desktop restore were accepted by Architecture for this exact source/lock lineage, so no restore is repeated.

The approved producer pair was recovered from the retained protected test setup and reconciled against the earlier successful attempt-04 preflight and attempt-22/23 identity records. The current files match that binding; the distinct attempt-26 pair was excluded. The pair remains protected and unchanged, and its values are not published.

The first Release solution build on this lock successor ran with `--no-restore` and reached compilation, but exited 1 on `CS0121` at `WorldAtlas/tests/WorldAtlas.Tests/CityDocumentReaderTests.cs`: an NUnit `CollectionOrderedConstraint.Using` call is ambiguous between the non-generic and generic comparer overloads. The nine locks and existing assets remained unchanged; the process was reaped. No City test or full suite ran after this build failure. The initial source-edit request was rejected by automatic approval review as outside the then-authorized scope; the user subsequently authorized a minimal disambiguation at the failing test assertion. Atlas is preparing that bounded one-file correction, followed by no-restore build and focused City tests. No package/restore/configuration or production-source change is authorized. The full Atlas regression remains gated on successful build/focused tests and the verified protected pair. No product Host, Atlas UI, CDB, Computer Use, or Unity process is authorized or has run. The candidate remains local-only; no push or promotion occurred.

## City Viewer responsive toolbar correction — qualification passes; exact-tip review pending — 2026-12-03

The lock-integrated candidate `caff69264230e7b65c38a78e80b0cbcbf8d614b3` required a minimal NUnit comparer overload disambiguation after the initial no-restore Release build exposed `CS0121`; that test-only correction was committed at `cd8a528d7f6b874d9d35c1d114068c365228f5ba`. The Release build then passed with `--no-restore`, and the focused City Viewer tests passed 16/16.

The first full Atlas run on that candidate passed 81/82 with the official protected producer-pair case passing. Read-only source comparison established that one test still compared the Demo badge and Dungeon button after the approved City integration had moved those controls to different rows. Correcting the two stale same-row comparisons exposed a separate real overflow: at a 1280-pixel window width, the scale selector extended to 1302 pixels. The bounded correction compacts only the toolbar labels/spacing/padding while retaining the City, Dungeon, file-open and scale controls, their accessible names/tooltips, and the existing window-containment assertions. The tests now compare elements within their actual rows and include a 1280×720 regression across all four supported scales.

The resulting local-only candidate is `cdfa6c1f63d2536658ad02f4a0491254e767a4ba`, tree `212901faaad97b63e78b191f50003aeabea04a68`, parent `d44b9b51cedf0a35566adeae015144774f3a4b18`. Its final implementation delta is limited to the Atlas main-window XAML and two tests (NUnit overload and presentation/scale assertions). Release build `--no-restore` passed with native exit 0 and no warning/error diagnostics; focused layout tests passed 2/2; the full Atlas suite passed 83/83 with zero failures or skips, including the official protected producer-pair test. The pair and project assets remained unchanged. One initial focused-test invocation stopped before tests because of a malformed logger argument; the corrected invocation passed 2/2. No restore was repeated.

Independent exact-tip review is pending. The corrected UI was built and tested but not launched. Native Atlas acceptance, Host launch, Unity EditMode/Smoke, promotion, and publication remain pending or deferred; no CoreValidation or accepted headless Host run was repeated. The candidate and sanitized status mirror remain local-only; no push occurred.

## City Viewer integration qualification — exact reviews PASS; executable prepared — 2026-12-03

The exact Atlas implementation tip `cdfa6c1f63d2536658ad02f4a0491254e767a4ba` / tree `212901faaad97b63e78b191f50003aeabea04a68` passed independent exact-tip code review. Its README-only successor `73a4953e8777c2d022b2b244ce0ee03565f1ece9` / tree `cb3c75b04224ebb2d26cc56f390e3c5bd6036ebe` also passed exact-tip documentation review without findings. The approved parent/lock lineage remains `caff69264230e7b65c38a78e80b0cbcbf8d614b3`.

Qualification results remain applicable to the reviewed source: the approved no-global-RID locked solution restore and the audit-enabled locked Desktop-root restore passed (7 projects audited, 0 skipped, vulnerability data retrieved); Release build passed without restore; focused City tests passed 16/16; layout tests passed 2/2; and the complete Atlas suite passed 83/83 with no skips, including the official protected producer-pair test. No restore, test, CoreValidation or accepted headless Host run was repeated during final review.

A first Release publish failed because two RID-specific reference assemblies were absent while ProjectReference builds were disabled. Targeted Release `win-x64` builds of `Simulation.Ui.Viewport` and `WorldAtlas.Observations` then passed without restore or ProjectReference builds; neither project references Simulation Core. The subsequent Desktop self-contained `win-x64` publish passed with `BuildProjectReferences=false` and no restore. The protected local package contains 451 files / 299,283,563 bytes, targets `net10.0/win-x64`, and bundles runtime 10.0.15. Its relative LabHost matches the approved pin; all 194 Host files match the verified 84,219,594-byte source inventory.

The publish changed four generated `*.assets.cache` intermediates in Observations, Viewport, Dungeon.Core and Dungeon.ProjectFiles. It did not change or add/remove any ProjectReference DLL/PDB. All nine lockfiles, eight `project.assets.json` files, and approved global package-cache metadata remained unchanged; no Simulation Core build occurred. The package remains in protected local custody; the aggregate inventory identity is recorded, while a complete per-file manifest remains a closure item. No package binary is included in this record.

This is a locally prepared, reviewed and headless-validated integrated candidate, not native desktop acceptance. Atlas and Host were not launched; native acceptance remains pending fresh direct user authorization. Unity EditMode/Smoke remain deferred. No promotion or push occurred; the sanitized status mirror is a local-only branch pending the authorized publisher connection.

## Final integrated acceptance readiness - local package qualified; native user check pending - 2026-12-03

Reviewed Atlas implementation: cdfa6c1f63d2536658ad02f4a0491254e767a4ba / tree 212901faaad97b63e78b191f50003aeabea04a68. README-only successor: 73a4953e8777c2d022b2b244ce0ee03565f1ece9 / tree cb3c75b04224ebb2d26cc56f390e3c5bd6036ebe. Both exact-tip reviews passed.

The local integrated net10.0/win-x64 package is 451 files / 299,283,563 bytes, inventory SHA-256 6827FF4592A82C2FD8FB567E8BEEF6C58571BA4C542A42FB7834375AB0775429. Atlas executable SHA-256 ECDC63F28B7AA3D2CFC568B2192D72CEA15063CB600033828E465DA56F368ECF. The bundled LabHost matches its approved identity and 194-file source inventory. The binary remains in protected local custody; a complete per-file manifest remains a closure item. This mirror omits private locators, per-file artifact manifests, and protected evidence fingerprints.

Completed qualification: audited locked Desktop restore (7 audited, 0 skipped, vulnerability data retrieved); Release build PASS; City tests 16/16; layout 2/2; full Atlas suite 83/83 with no skips and official protected-pair PASS; final local publish PASS. Four generated obj assets-cache files changed; locks, project.assets, approved global package cache metadata and ProjectReference binaries remained unchanged. No Core rebuild or product launch occurred. Historical NU1900 denied operation remains unidentified.

Execution-control incident: the preserved orchestrator sequence records attempt-20 restore start and native exit 0 before the direct response to the attempt-20 authorization prompt arrived. The response was received later and is not retroactive permission. Preserve the technical result while recording no contemporaneous authorization receipt in the execution turn. No further execution is authorized. Future runs must bind exact arguments and direct authorization before process start.

Remaining: manual native acceptance; Unity EditMode and official Smoke (deferred, not waived); closed normalized evidence profile/package for the distinct 83-test population (original TRX is protected locally); Core candidate promotion and Unity gates; operational-safety adoption canonical promotion plus CORE_STATE record; complete per-file package manifest alongside the aggregate inventory identity. The original Day 5-to-6 cause was not conclusively established; current corrected Core and Day 1-10 evidence does not prove that historical cause.

Imported Dungeon source redistribution rights remain unresolved; the applicable ANGLE BSD-style notice is required before distribution. The local package is not public. The sanitized status branch is local-only because the previously observed active GitHub identity did not match the authorized publisher. No private path, binary, raw TRX, protected pair, or protected evidence hash was published. No push, promotion, formal phase closure or public release is claimed. User acceptance instructions and exact local package locator remain in the authoritative local record.


## User functional acceptance - reported scope accepted - 2026-12-03

The user reports manually exercising the integrated Atlas application; the supplied screenshot shows Day 431 and sequence 431. The reported functional scope is accepted: startup; Pause, Resume and Stop controls; single-day advancement; adjustable speed; progression through hundreds of days without an observed freeze; visible wheat-stock progression; opening both City and Dungeon documents; navigation, selection and property inspection; and return to Atlas.

This supersedes the earlier pending status for those demonstrated actions only. The user report/screenshot is the acceptance evidence; no application was launched by the agent. This does not establish the exact Day 2 stock values, process reaping, scratch cleanup, close-during-request behavior, or other unreported predicates. Stop-control functionality is not proof of graceful Host exit. City and Dungeon remain standalone documents without authoritative world associations.

Remaining v1 gates: Host reaping/scratch cleanup/close-in-flight remain unverified; Unity EditMode and official Smoke remain deferred, not waived; no closed normalized evidence profile/package covers the distinct 83-test Atlas population; a complete per-file manifest for the 451-file package is not verified; Core and operational-safety canonical promotions/State gates remain open; Dungeon redistribution rights and the ANGLE notice block public distribution. The attempt-20 authorization-timing incident remains recorded; later authorization was not retroactive. No formal release closure or public distribution is claimed.

### Proposed Vertical Slice v2 priorities - not implementation-authorized

The user proposes architecture/design evaluation of stable authoritative City/Dungeon associations; reuse of validated documents; opening a City from its selected world entity and equivalent Dungeon navigation; returning to the same world context; later zoom-driven transitions; and better visibility of real simulation activity. Do not use name-based hardcoding or fabricate simulation facts. These remain proposed priorities requiring architectural design and separate release authorization. V1 scope remains frozen.

No test, restore, build, publish, product launch, push, or promotion occurred in this update.


## V1 closure execution — final gates coordinated — 2026-12-03

The user’s reported functional acceptance remains accepted: startup and controls, single-day advancement and adjustable speed, sustained progression through hundreds of days without an observed freeze, visible wheat-stock progression, and opening/navigating/selecting/inspecting the standalone City and Dungeon documents before returning to Atlas. The supplied screenshot shows Day 431 / sequence 431. No unreported process-reaping, scratch-cleanup, close-in-flight, exact-value, or context-restoration predicate is inferred.

V1 is feature-frozen. No product or Unity execution occurred in this checkpoint.

Existing owners are handling bounded closure work: full per-file verification of the 451-file package and a minimal native lifecycle procedure; a separate normalized evidence profile/package for the retained final 83-test TRX plus operational-policy/CORE_STATE promotion readiness; Architecture’s Core applicability and historical-fault disposition; and the exact Unity EditMode/official Smoke procedure and evidence requirements. No test rerun, product launch, Unity interaction, promotion, or publication is authorized by this status update.

Attempt-20 remains an execution-control incident: preserve the technical restore result, but the authorization response arrived after process start and is not retroactive. The full package manifest, 83-test evidence package, remaining native lifecycle predicates, Unity gates, Core/operational-policy canonical and State gates remain open. Public distribution remains blocked by unresolved Dungeon redistribution rights and the applicable ANGLE notice. The status mirror is local-only because the active publisher does not match the authorized publisher. Proposed V2 priorities do not expand V1 scope.

This update does not claim formal release closure or public distribution approval.


## Architecture disposition — historical Core failure — 2026-12-03

Architecture General reviewed corrected Core candidate 0d19f91094beff0313f1234b1e5a5e1bed0fdc53 / tree 9e83c97f5baefc4a48bf69c6a5e80c3d7015b182. The original Day 5-to-6 cause remains unknown, but is a documented residual limitation rather than a concrete release blocker for the corrected candidate. Reopen the investigation only if the corrected candidate reproduces the failure or a specific contract violation appears.

The review considered the exact-tip review, CoreValidation cold/warm 1,280/1,280 including the Day 6 sale and P12 v2 continuation regressions, corrected Host Day 1–10 result, integrated Atlas 83/83 and user-reported Day 431 / sequence 431. Those results support current behavior in their exercised scope; they do not identify the historic cause.

Core promotion still requires full Unity EditMode, official Smoke, applicable evidence and canonical preflight. The final Atlas normalized evidence package and full package manifest remain open. No tests, launches, promotion or publication occurred.


## Integrated package manifest and remaining native lifecycle procedure — 2026-12-03

Atlas Orchestrator completed read-only verification of the final integrated package manifest: 451 unique paths, all files and sizes match, with no missing or extra entries; the recomputed count/bytes match the preserved inventory. The bundled 194-file LabHost subinventory matches its approved candidate binding. The package is tied to the reviewed implementation, documentation successor, and executable identity; the full manifest remains in protected local custody.

Only unverified native predicates remain:
- In a fresh Genesis session, record Live source, WorldId, day/sequence and selected entity identity. Open City and return; verify the same world, selected entity, day/sequence and Live source. Repeat for Dungeon. Stop normally and verify acknowledgement, exact owned Host process/tree reaping and session scratch cleanup.
- In a separate fresh Genesis session, attempt window close only while a Step is visibly in flight. Verify the initial close is canceled, the app remains responsive, then confirm Stop-and-close and verify acknowledgement, owned Host reaping and scratch cleanup. If the Step completes before the close attempt, mark the predicate not exercised; do not retry.

No product execution is authorized by this prepared procedure. Any future session requires fresh direct authorization; desktop control also requires normal Computer Use approval. No application was launched during manifest verification.


## Unity qualification procedure prepared — input applicability unresolved — 2026-12-03

The Unity target is Core candidate 0d19f91094beff0313f1234b1e5a5e1bed0fdc53 / tree 9e83c97f5baefc4a48bf69c6a5e80c3d7015b182. Atlas is a separately composed .NET application, not a shared cross-repository Git tip.

The candidate-bound CoreInputSnapshot, ProjectSettings entries and current Unity test identities are not yet established. Historical totals of 3,327 EditMode and 5 Smoke are comparison baselines only; they are not the confirmed current population. No Unity execution is ready.

Prepared sequence after identity reconciliation: use an isolated candidate worktree and its own Library; pin Unity to the candidate's ProjectVersion.txt; run full unfiltered EditMode and official PlayMode Smoke (GMConsolePlayModeSmokeTests) separately, once each, with separate protected evidence roots. Verify source/test inputs are unchanged before and after; retain original XML/logs/manifests under owner-only ACL; package and verify each against its original private manifest; compare test identities, not counts alone. Do not edit XML or retry if packaging rejects a run.

Unity remains deferred while the user’s separate editor is in use. No validation or promotion occurred.


## Core Unity evidence applicability — unresolved — 2026-12-03

The nearest retained CoreValidation and Unity records bind to base a37cdd9b/tree d180a0b, not corrected candidate 0d19f910/tree 9e83c97. The Core record has a stable 580-input set and 1,280 discovered tests. The preserved Unity run has inputStable=false and 3,326/3,327 passed (exit 2). Separate historical 3,327/3,327 EditMode and 5/5 Smoke results belong to another tip and are not substitutes.

No candidate-bound CoreInputSnapshot, ProjectSettings inventory, or current Unity test population has been established for 0d19. Unity remains deferred and Core promotion stays held until exact input applicability is reconciled. No tests or Unity execution occurred.


## Superseding Core promotion disposition — candidate evidence gap — 2026-12-03

Retained-artifact review shows the cited CoreValidation 1,280/1,280 result binds only to parent a37cdd9b/tree d180a0b. Corrected candidate 0d19f910/tree 9e83c97 changes executable Core code, and no candidate-bound input snapshot or verifiable input equivalence has been established. The parent result therefore does not prove the sale/P12 regression gates for 0d19.

Core promotion is blocked by this candidate-evidence gap and by full Unity EditMode/official Smoke with stable candidate inputs, plus canonical preflight. The original Day 5-to-6 cause remains unknown but is a documented residual limitation, not a separate blocker if the corrected candidate passes required gates. The Host Day 1–10 result and user-reported Day 431 behavior remain valid within their scopes and do not replace CoreValidation/Unity evidence. This supersedes earlier wording that treated parent validation as exact-tip evidence. No validation or promotion occurred.


## Final Atlas TRX package and policy handoff — disposition — 2026-12-03

The original final-suite TRX and run records remain preserved; no product tests were rerun. No normalized 83-test package was created or verified. Automatic review rejected complete invocation-record deserialization because it could expose protected producer-pair fields; no approved allowlisted projection exists in the current packager, and no alternative access path was attempted. Original-comparison packaging remains open until invocation, native exit, effective inputs and original TRX can be safely bound. Producer-pair custody linkage is unverified; it remains a separate conformance gate.

The local policy/State handoff is on codex/core/environment-health-adoption-20261202, commit 22d25ef40e52e718429b9e1b16fe1131c1e07e06 / tree 3d5af069139732bedcac4d9d36c7cb5e957b2f70, parent 7f147238965f7b69dfaf51e6220c10c3b3d96875. It changes only docs/CORE_STATE.md, records the Core evidence gap and policy handoff, is clean and passes diff-check; the State-only successor has not had exact-tip review.

The underlying policy candidate retains independent review and its 31-assertion PASS; remote canonical remains 02051d1. No push or promotion occurred. The authorized publisher gate remains unresolved. Core 0d19f910 is not promotion-ready because the retained 1,280/1,280 validation binds to its parent, without verified input equivalence or exact-tip validation. Evidence packaging, Core/policy promotion and Unity gates remain open.


## Final evidence reconciliation — Core input binding and closure handoff — 2026-12-03

Architecture General independently compared the retained CoreValidation input manifest against the parent and corrected candidate. The retained 580-input run matches the parent `a37cdd9b68107d5a1e3ac71a69ba20a91b0105cf` / tree `d180a0b625115bacb9be6e4f5913599b9361bd73`. It does not match corrected candidate `0d19f91094beff0313f1234b1e5a5e1bed0fdc53` / tree `9e83c97f5baefc4a48bf69c6a5e80c3d7015b182`: 579 of 580 inputs match, and the sole difference is the corrected executable Core action-stage source. The retained 1,280/1,280 cold/warm result therefore cannot be reused as exact-candidate validation. Orchestrate Simulation is preparing the official candidate-bound cold/warm procedure; no CoreValidation was rerun, and execution still requires direct authorization. The accepted headless Day 1–10 result was not repeated.

Architecture General independently reviewed the operational-policy `CORE_STATE.md` successor `22d25ef40e52e718429b9e1b16fe1131c1e07e06` / tree `3d5af069139732bedcac4d9d36c7cb5e957b2f70`, parent `7f147238965f7b69dfaf51e6220c10c3b3d96875`: PASS, no findings. The reviewed policy candidate retains its 31-assertion PASS and local fast-forward readiness against the recorded remote canonical. No promotion or push occurred; the authorized publisher identity is still unavailable. The CORE_STATE handoff correctly records the Core evidence gap and does not claim promotion.

The final Atlas 83/83 result remains accepted within its run scope, but the normalized evidence package and original-report comparison remain incomplete. The original TRX is preserved. Atlas is preparing an owner-produced allowlisted metadata projection that excludes protected producer-pair values; the projection and private custody attestation have not yet been delivered for independent review. Pair conformance remains unverified in the package workflow. No product test was rerun and no protected invocation content was opened in this reconciliation.

Unity EditMode and official Smoke remain deferred, not waived. The exact candidate-bound Core input snapshot, settings inventory and discovered test identities are still unavailable, so historical counts remain comparison baselines only. No Unity process or unrelated editor was touched. The prepared two-session native lifecycle procedure remains unexecuted and requires fresh direct authorization. The verified 451-file publication and manual functional acceptance remain preserved.

Current closure status distinguishes internal evidence from promotion and distribution: CoreValidation applicability is not established; Core and operational-policy canonical promotions have not occurred; the sanitized mirror remains local-only; and public distribution remains blocked by unresolved Dungeon redistribution rights and the applicable ANGLE notice. V1 stays feature-frozen; V2 remains proposed only. No product, Unity, restore, build, test, publish, promotion or external publication occurred in this reconciliation.
## CoreValidation exact-input applicability — Architecture PASS CONDITIONED — 2026-12-03

Architecture General’s final independent review distinguishes two retained 1,280-case records. The older record binds to parent `a37cdd9b68107d5a1e3ac71a69ba20a91b0105cf` / tree `d180a0b625115bacb9be6e4f5913599b9361bd73` and remains parent-only. A second cold/warm record has historical source.commit/tree metadata `a37cdd9b` / `d180a0b`, but its complete 580-input snapshot matches corrected candidate `0d19f91094beff0313f1234b1e5a5e1bed0fdc53` / tree `9e83c97f5baefc4a48bf69c6a5e80c3d7015b182`. The only apparent path discrepancy was `Tools/` versus `tools/` on the Windows checkout; it resolves to the same tracked file and identical bytes. The corrected action-stage source is in the compiled Core graph. Preserve the historical execution metadata and record applicability to 0d19 by input equivalence; do not rewrite the original manifest or claim it ran with HEAD=0d19.

Architecture accepted reuse of the second execution by full effective-input equivalence. It covers all eight gates, discovery of 1,280 cases, cold and warm results of 1,280 passed each with no other outcomes, three lockfiles, four generated assets with stable inputs, SDK 9.0.315, x64, selected CLR 8.0.28, and matching cold/warm CalendarDemo and Lab outputs. The PowerShell host version was not captured; Architecture says this does not block CoreValidation applicability. The evidence packager’s own approved PowerShell runtime remains a separate packaging requirement. No new CoreValidation or headless Day 1–10 run was performed.

This resolves the previously recorded CoreValidation exact-input gap for candidate 0d19. Core promotion remains held for stable candidate-bound Unity EditMode and official Smoke, applicable evidence packaging and canonical preflight. The historical Day 5-to-6 cause remains unknown and documented as a residual limitation, not a separate blocker.
## Core retained snapshot and Unity boundary — 2026-12-03

The independently reviewed second CoreValidation run records effective-input snapshot digest held in protected evidence across 580 stable source/compile inputs and four stable generated project.assets inputs. Discovery found 1,280 names; the sorted set matches both cold and warm TRX case sets. Each run has 1,280 distinct IDs, 1,280 Passed, and no other outcomes. The cold/warm case-identity digest is held in protected evidence. Preserve the historical source.commit/tree fields as a37/d180 and the Architecture input-equivalence applicability ruling to 0d19.

The preserved manifest is not a fresh inventory of the current E: candidate checkout. Current HEAD/status, a newly computed input snapshot, and current project.assets hashes have not been verified. Those remain a separate current-checkout preflight item before any promotion.

Unity applicability remains unresolved: the Core manifest and discovery are not a Unity project inventory or Unity test-discovery capture. The exact 0d19 CoreInputSnapshot for the Unity project and its current test identities remain unavailable. Historical EditMode/Smoke counts are baselines only; Unity remains deferred, not waived, and no Editor was touched.


## Atlas 83-test allowlisted projection delivered — package verification pending — 2026-12-03

Atlas Orchestrator delivered the protected owner-produced metadata projection for the retained 83-test final run through the approved private route. It binds the implementation candidate and README applicability successor separately, the run/input/toolchain/assembly references, native result, original TRX reference, and the 83 per-case outcomes. The original TRX is unchanged. The projection excludes producer-pair values, raw logs, payloads and local paths; its protected DACL was checked by the owner. A first JSON projection build failed in memory before creating output; the corrected build succeeded and superseded that draft.

The projection sets pairBinding=unverified. Existing run metadata records the official pair test passed and a PairUnchanged result, but there is no independently verified protected attestation linking the ordered pair identity and pre/post integrity to that exact run. Preserve the 83/83 test result; do not claim the separate pair-custody gate passed.

Architecture approved the closed profile design atlas-city-83-tests-v1 and its allowlist. The normalized package must contain only the normalized TRX and must compare the immutable original report case-by-case across the full semantic tree, counts, joins, outcomes and durations, bound to the exact source, assembly, inputs and tool/policy identities. _Garbage is adapting the isolated profile/verifier to the delivered projection. Synthetic pass/reject coverage, original comparison, package verification and independent exact-tip review are not yet reported. No product test was rerun.


## Atlas 83-test profile passes tooling review; package ACL gate remains — 2026-12-03

The additive profile candidate is `bccd8b769e63b3bc51eab767c8dafb785aa7401f` / tree `99445d98b2de97ed6a90799115c66fc3a704e912`, based on `02051d1f971f131cc73b1c50976bbd96860c057b`. It adds the closed `atlas-city-83-tests-v1` profile and leaves existing profiles unchanged. Exact-tip independent review: PASS/no findings. Synthetic/tooling results: Atlas-83 40 assertions, Atlas-A 18, shared TRX verifier 182; pinned PowerShell parser passed for all three files; diff-check passed. The profile enforces unique consistent 1:1 joins for all 83 definitions, entries and results, and keeps pair custody `unverified`.

The real package preflight did not pass. It stopped before reading projection contents or the original TRX because the owner projection directory has two protected Allow FullControl rules (owner and SYSTEM) while the existing evidence verifier requires exactly one. No normalized report, archive, package manifest, or original-comparison result was created. The original TRX and existing projection were preserved; no product test was rerun. The verifier and existing ACL were not changed. Atlas is checking whether a fresh owner-produced projection can be generated in approved custody with the verifier-required DACL; until then, the 83-test normalized evidence package and original comparison remain open. The original official pair test passed in the retained run, but its separate custody linkage remains unverified.

## Atlas 83-test package — profile PASS, original-evidence ACL approval pending — 2026-12-03

The final additive profile candidate is a0f15bf45a44d5149ceac3533e0374c5b4be310c / tree c8673b35268cd763b0e6c291607882e8886cad83. It validates the owner-projected private case index (nonnegative, unique) without publishing the index in normalized results, and recomputes the aggregate input digest from the 26 allowlisted records. Exact-tip independent review passed. Tooling results: Atlas-City profile 46 assertions, Atlas-A 18, shared TRX verifier 182; approved PowerShell parser and diff-check passed. No product test was rerun.

Owner projection v9 passed the closed schema, candidate/run/input binding, aggregate digest recomputation, 83 duration checks, and its owner-only DACL check. Pair custody remains unverified; the retained run's official pair test pass is not an independent custody attestation.

Packaging has not started. The original TRX evidence root and file have owner+SYSTEM FullControl entries, which fail the existing evidence contract's owner-only ACL predicate. No TRX bytes or producer-pair data were read, no ACL was changed, no copy was made, and no normalized report/archive/manifest or original-comparison result exists. Architecture General confirms that a staging copy alone is insufficient while the known original remains outside the owner-only contract. An authorized evidence custodian may tighten the ACL only after confirming a dedicated isolated run root, ownership, and absence of reparse points/unrelated files, while preserving and verifying all evidence bytes. Atlas has not applied this change because the prior execution authorization did not cover mutation of existing evidence ACLs. Await narrow direct user authorization or an already-approved owner-only original locator; do not relax the checker.

Core 1,280 cold/warm applicability remains Architecture PASS CONDITIONED by the reviewed 580-input equivalence to Core 0d19; historical execution metadata remains a37/d180. Unity input identity and discovery remain unresolved/deferred. Native lifecycle checks remain unrun and require separate authorization. No promotion, push, public publication, product launch, or Unity interaction occurred.
## Atlas 83-test normalized package — verified — 2026-12-03

The exact additive evidence-tooling candidate is `f9fa57f4bcd3a1605d999eca49569513270ba47f` / tree `cb7354c1b65823266431e6a3bc2bbbae7a815657`, based on `a8d427e3a3189b878ac04ea4aeb856358717d4ac`. It adds only the reviewed `atlas-city-83-tests-v1` profile/verifier correction and its tests/contract documentation. Exact-tip independent review: PASS. Tooling tests: Atlas-City profile 53 assertions, Atlas-A 18, shared TRX 182, package verifier 69; pinned PowerShell parser and `git diff --check` passed. No product tests were rerun.

The package binds Atlas implementation `cdfa6c1f63d2536658ad02f4a0491254e767a4ba` / tree `212901faaad97b63e78b191f50003aeabea04a68`, its README-only documentation successor, retained run, allowlisted inputs/toolchain/assembly, and all 83 test outcomes. The owner projection's private aggregate digest is recomputed from its 26 allowlisted records. The original TRX was moved by the authorized custodian into an isolated owner-only directory; its pre/post size and SHA-256 match, while the mixed evidence parent and unrelated records remained unchanged.

Official packaging verification passes integrity and original-report comparison (`originalComparisonVerified`): one run, one normalized TRX entry, 83 completed passing results. The ZIP contains only the normalized TRX; the owner-only package directory contains the ZIP and manifest. The archive and manifest remain in owner-only evidence custody; their fingerprints are omitted from this mirror.

Producer-pair custody remains `unverified`: the retained test passed, but no independent protected attestation binds the ordered pair and pre/post integrity to that run. The evidence package therefore makes no pair-conformance claim; that separate gate remains open. No producer-pair content was accessed. No product rerun, UI/Host launch, Unity interaction, promotion, or external publication occurred.

Previously recorded gates remain: the two-session native lifecycle checks require new exact authorization; Unity EditMode/official Smoke remain deferred pending candidate input/population identity; Core and operational-policy canonical promotions remain pending their applicable final preflights; GitHub publication remains blocked until the authorized MartinsHenrique publisher identity is active; public distribution remains blocked by Dungeon redistribution rights and the applicable ANGLE notice. The attempt-20 execution-control incident remains recorded; its later authorization was not retroactive.

## Core checkout preflight — Unity applicability remains open — 2026-12-03

A read-only check of the existing Core/Host worktree found HEAD `f37922b34f8e3939593f7e5067e68b64a2a7c172` / tree `9fa8bf60f68a33c479f5a8ca667c093c0c597b3b`; it descends from product candidate `0d19f91094beff0313f1234b1e5a5e1bed0fdc53`. The only tracked delta from 0d19 is an additive DayTen process-harness file; no production-source path differs, and `git diff --check` passes. Existing untracked GenesisNet10 `bin/obj` outputs were preserved. This is not a fresh CoreInputSnapshot and the checkout is not a Unity project checkout; it does not establish the Unity input inventory or current EditMode/Smoke population. No Unity Editor or test runner was launched.

## Unity source-candidate reconciliation — correction — 2026-12-03

Correction: candidate tree `0d19f91094beff0313f1234b1e5a5e1bed0fdc53` / tree `9e83c97f5baefc4a48bf69c6a5e80c3d7015b182` does contain the Unity project roots (`Assets`, `Packages`, `ProjectSettings`) and `Tools/UnityValidation`; its `ProjectVersion.txt` pins Editor `6000.3.9f1` (revision `7a9955a4f2fa`). The earlier statement that the checkout was not a Unity project checkout was inaccurate. What remains unavailable is a retained exact-0d19 Unity input-before/after snapshot, discovered EditMode and official Smoke case identities for that snapshot, and a candidate-bound Unity run manifest. The historical 3,327 EditMode / 5 Smoke result remains comparison-only; the separate unstable 3,326/3,327 run is not an exact-candidate binding. No Unity Editor or test runner was launched. Unity gates remain deferred until the user’s unrelated Editor session is available and an isolated candidate checkout with its own Library can be prepared and qualified.

## Native lifecycle Session A — inconclusive at initialization — 2026-12-03

The manifest-bound Atlas executable identity passed its prelaunch check, followed by the one authorized Start-live-Lab action. The UI tool response was truncated before a session result could be inspected. Subsequent app/window enumeration found no targetable Atlas window; a read-only query found neither WorldAtlas.Desktop nor Simulation.Lab.GenesisNet10 active. No relaunch or second Start action occurred. Same-world/selection restoration, normal Stop acknowledgement, owned Host reaping, and scratch cleanup were not reached or verified. Session A is recorded as inconclusive at live-session initialization; no product cause is established. Session B was not run.
## GitHub publisher identity correction — sanitized mirror ready — 2026-12-03

The earlier publisher blocker confused commit author metadata with GitHub authentication. The repository commit author remains `MartinsHenrique`; the authenticated GitHub account is `TorroisBr`, which the user explicitly authorized for this repository. Read-only checks confirmed the GitHub connection login, Git Credential Manager account, repository-local credential username, and repository push/admin permission. No credential or Git configuration was changed.

The release-status remote was refreshed before this update. Its recorded tip was an ancestor of the local sanitized status branch, whose outgoing net change is confined to this release-control document. Protected Core input/case fingerprints and the Atlas normalized-report archive/manifest fingerprints remain in owner-only evidence custody and are omitted from the published mirror; no evidence files, product binaries, private artifact locators, or protected producer-pair contents are included.

The integrated Atlas package remains locally qualified: its 451-file publish inventory and executable identity were checked against the preserved package record; the bundled Host identity remains bound to the accepted publication. The normalized 83-test report has original-comparison verification, while producer-pair custody remains unverified and no pair-conformance claim is made. The user’s functional acceptance remains accepted. Native lifecycle Session A is inconclusive at initialization; Session B and all lifecycle predicates not observed there remain outstanding.

The operational-safety/engineering candidate `4dc3f2a25d9fdaebf15d877a325ee70b8cb02eec` remains an independently reviewed, locally prepared candidate. Its `CORE_STATE.md` reconciliation and refreshed canonical-promotion preflight are being completed; canonical promotion is not claimed. Core product candidate `0d19f91094beff0313f1234b1e5a5e1bed0fdc53` remains unpromoted pending Unity EditMode/official Smoke qualification. The historical Day 5-to-6 failure remains an unresolved residual limitation, not a separate blocker after the accepted corrected Core regressions, Host Day 1–10 result, and user-observed sustained progression.

Public distribution remains distinct from internal technical completion and canonical promotion. Dungeon rights/redistribution clearance is not recorded; applicable third-party notices, including the ANGLE notice, remain required before any distribution. Unity and native lifecycle gates remain open. V1 remains feature-frozen and V2 deferred.
## Operational-policy canonical adoption — State synchronized — 2026-12-03

The independently reviewed engineering and operational-safety integration `4dc3f2a25d9fdaebf15d877a325ee70b8cb02eec` / tree `a94934b92476684d187a491c636245a0cfb1a60f`, together with the reviewed State successor `793992646e2189f5345c31961ab1fe41d91e38d0` / tree `53e70da62a81e658f709ca5368cddd331452e9ed`, was fast-forwarded to `codex/core/canonical` from `02051d1f971f131cc73b1c50976bbd96860c057b`. A reviewed State-only follow-up `46063cd8761c03a8cc30021fe2eee5624d6f0a26` / tree `a2e753dfff5d19246d9a50346d8b6cabd374c0c6` records the promotion; the canonical remote was verified at that exact SHA. Both pushes were normal fast-forwards using the authorized `TorroisBr` GitHub account. Commit authorship remains `MartinsHenrique`. The original Core product candidate `0d19f91094beff0313f1234b1e5a5e1bed0fdc53` remains unpromoted; candidate-bound Unity EditMode/official Smoke qualification is still required. No Core, Host, Atlas or Unity product validation was repeated for the policy adoption.

This adoption changes engineering and operational-safety guidance/tooling only; it does not establish Core product readiness, waive native Atlas lifecycle acceptance, or change V1 distribution restrictions. Session A remains inconclusive, Session B remains pending. Unity remains deferred. Dungeon external distribution clearance and applicable notices remain outstanding.

## Unity EditMode raw pass; input-stability qualification failed — 2026-12-03

The isolated Unity candidate is `7b2d2df18a399a7127185887a240282f39d25dd5` / tree `c33293e79e65ee4d53ae3d0e79d8e49bd3fd1814`, combining canonical State `46063cd8761c03a8cc30021fe2eee5624d6f0a26` and Core product candidate `0d19f91094beff0313f1234b1e5a5e1bed0fdc53`. Architecture’s independent merge review passed with no findings. The official unfiltered EditMode invocation completed with native Unity exit 0 and coherent results: 3,327 passed, zero failed, skipped, or inconclusive. Protected manifest, XML, and log integrity checks passed.

This is a raw test pass, not a candidate-qualified Unity pass. The official manifest records `inputStable=false`: Unity normalized raw line endings in `ProjectSettings/EditorBuildSettings.asset` (414 to 401 bytes; 13 CRLF sequences to LF) and `ProjectSettings/ShaderGraphSettings.asset` (575 to 556 bytes; 19 CRLF sequences to LF). UTF-8 BOM state was unchanged, and cleaned Git blob identities still match the candidate, but the evidence contract binds raw input bytes. The official packager rejected the unstable-input manifest; no evidence package or package verification is claimed. PlayMode Smoke was not launched. No retry, promotion, V2 work, CoreValidation, Host, or Atlas rerun occurred. A stable-input EditMode run, official Smoke, package verification, and final independent evidence review remain outstanding.

## Unity raw-input recovery candidate — review pending — 2026-12-03

The proposed Unity input-stability recovery is isolated at candidate `de5ccb5645f00783f2aa8df6a80069b7ea7421a9` / tree `4fa03f743ff16b4836a6217b86c33d01f9a884b5`, parent integrated candidate `7b2d2df18a399a7127185887a240282f39d25dd5`. It changes only `.gitattributes`, the Unity evidence pre-capture verifier, and focused PowerShell tests. The attributes scope LF handling to the two affected ProjectSettings files; the verifier checks effective attributes, raw bytes against candidate blobs, UTF-8 without BOM, and LF-only before evidence creation or Unity launch. The candidate owner reports 20 focused assertions passed, fresh-worktree attribute/preflight checks passed, and `git diff --check` passed. Independent exact-tip review is pending. This is a recovery proposal, not an implemented or validated Unity qualification fix. No Unity, Smoke, package, merge, promotion, or further product validation is claimed or authorized by this record.

## Unity raw-input recovery reviewed — qualification still pending — 2026-12-03

The recovery successor is `cec43a460ec2b7116953408530918f586f66e969` / tree `5a1d9a43f2901787025bc4daccd47551dfde7e76`, parent `de5ccb5645f00783f2aa8df6a80069b7ea7421a9`. Architecture’s independent exact-tip review passed with no actionable findings. The candidate binds LF attributes for only the two affected ProjectSettings files and checks the effective attributes and committed raw bytes separately. Its focused no-Unity test child exited 0 with 22 passing assertions.

An initial evidence wrapper exited 1 after its test work because its ACL comparison had a type mismatch. Preserved outputs were not rewritten; a separate SID-normalized access check verified the existing evidence directories and files as owner-only. This does not establish a Unity evidence package or qualify the prior run. The only official EditMode result remains 3,327/3,327 raw tests passed with `inputStable=false`, and the official packager rejected that manifest. No Unity/Smoke execution, package, Core promotion, or product validation occurred for the recovery successor. Candidate-bound stable-input EditMode, official Smoke, package verification, and final evidence review remain outstanding; no new launch is authorized by this status update.

## Unity input guidance docs review — PASS; local only — 2026-12-03

The docs-only guidance successor `b4f54725e92003bcbe51f31f7d432bed0cc4ddc9` / tree `e7cbf84d7c29edfd637d754b22305624417eb082`, based on `44d480e40e0efe8ff67ca669966df72e4347911d`, received Architecture exact-tip review PASS with no findings. It changes only the engineering guide and Unity validation README. The reviewed wording scopes the preflight to the recovery candidate, bounds its claims to the two affected files, preserves the historical 3,327/3,327 raw pass with `inputStable=false` and no package emitted, and keeps qualification pending. The docs candidate remains local and unpromoted; no product test or Unity execution occurred.

## Candidate-bound Unity EditMode pass; Smoke not qualified — 2026-12-03

Orchestrate Simulation reports the reviewed recovery candidate `cec43a460ec2b7116953408530918f586f66e969` / tree `5a1d9a43f2901787025bc4daccd47551dfde7e76` completed one official unfiltered EditMode run: wrapper and native Unity exit 0, 3,327 discovered and passed, zero failed/skipped/inconclusive, `inputStable=true`, and matching 2,000-file before/after snapshots. The official evidence package and separate Verify action both exited 0; Verify returned VALID for one run and one XML entry. This qualifies the EditMode gate only.

The same orchestration report records one official PlayMode invocation with the documented `GMConsolePlayModeSmokeTests` filter and no retry. Wrapper and native Unity exited 0, but the run discovered zero tests and all outcome counts were zero; its manifest also records `inputStable=false`. The sole changed input was `ProjectSettings/ProjectSettings.asset`, whose bytes changed from 21,227 to 20,527 through CRLF-to-LF normalization (700 line endings); the pre-run representation matched the candidate worktree materialization and the post-run bytes matched the raw Git blob. No semantic content change was found. Therefore Smoke is not a pass and no Smoke package/verification is claimed. The authorized attempt is consumed; the raw result and verified EditMode package remain preserved. No retry, Core/Host/Atlas validation, promotion, or V2 work occurred. A candidate-bound fix and independent review are pending, and any replacement Smoke run requires fresh direct user authorization.

## Third Unity input representation correction reviewed — 2026-12-03

The reviewed recovery successor is `88d43e641644a0c54eb43347ba6a989e4bacc5b8` / tree `91d66b4996e8c926ef7359ef9057ada9219dd871`, parent `cec43a460ec2b7116953408530918f586f66e969`. Its bounded correction adds an LF rule for `ProjectSettings/ProjectSettings.asset`, extends the candidate-blob/effective-attribute preflight to all three affected settings files, and adds synthetic cases for exact paths, missing rules, attribute overrides, byte rejection, and fresh-worktree materialization. Architecture exact-tip review passed with no findings; the owner reports PowerShell parse and diff checks passed and 30 synthetic assertions passed. No Unity process was launched. The prior Smoke result remains non-qualifying and preserved; this recovery candidate is not yet validated by official Smoke. Any replacement run requires fresh direct user authorization. No package or promotion is claimed.

## Three-input Unity guidance review — PASS; implementation qualification pending — 2026-12-03

The docs-only successor `f36ab74abdeb31d4b593038f07e364dce283583a` / tree `98d900c4a150a98749041f5fbca3133b520fd0c0`, based on `52a04d4e7428b3a209b45174c9b890c12976c55`, received fresh Architecture exact-tip review PASS with no findings. It changes only `Tools/UnityValidation/README.md` and `docs/engineering/README.md`. The guidance separates the stable 3,327/3,327 EditMode result and verified package on two-input predecessor `cec43a46` from the three-input recovery successor `88d43e64`, which remains unqualified. It records the zero-test, unstable-input Smoke as non-qualifying with no package and documents the official evidence-wrapper invocation for the five-case Smoke population. Any replacement Smoke execution still requires fresh direct user authorization. The docs candidate remains local and unpromoted; no tests or Unity process were run for it.

## Smoke selection correction — 2026-12-03

Read-only selection reconciliation found that the non-qualifying zero-test invocation used `Mode=PlayMode` with filter `GMConsolePlayModeSmokeTests`. The five expected Smoke test identities are in the EditMode test assembly; two UnityTests explicitly enter PlayMode. Preserved official five-case Smoke manifests use `Mode=EditMode` with `TestFilter=Smoke`. Thus the zero discovery was caused by the wrong platform/filter selection. The same failed invocation independently had `inputStable=false` from the `ProjectSettings/ProjectSettings.asset` line-ending rewrite, so it remains non-qualifying regardless of selection. No Smoke package was produced. The corrected official selection must not be launched without fresh direct user authorization.

## Candidate-bound Unity Smoke pass; package verification blocked — 2026-12-04

On reviewed recovery candidate `88d43e641644a0c54eb43347ba6a989e4bacc5b8` / tree `91d66b4996e8c926ef7359ef9057ada9219dd871`, one official `Mode=EditMode`, `TestFilter=Smoke` invocation completed with wrapper and native Unity exit 0. All five expected tests passed, with no failed, skipped, or inconclusive results. The official manifest records `inputStable=true`; the 2,000-file before/after input inventories match. This establishes the filtered Smoke test result for this candidate only. The earlier zero-test PlayMode invocation remains non-qualifying, and the predecessor's full EditMode package is not applicable to this candidate.

The official evidence Package action was attempted once and rejected the retained NUnit XML because top-level suite `Simulation` reports 3,327 testcases while its filtered descendants contain five; the assembly suite has the same 3,327-versus-five mismatch. The package output directory is empty. Package verification did not run, and no verified Smoke evidence package is claimed. This is a packaging/schema qualification blocker, not a test failure. No tooling or source correction, package retry, Unity relaunch, or promotion followed. Architecture’s read-only disposition accepts a separately reviewed, versioned filtered-Smoke profile that preserves declared suite counts while validating the five exact executed test identities, their outcomes, selection, snapshot, and protected original XML through both Package and Verify. Once implemented and reviewed, that profile may reprocess this retained run without another Unity launch; this design disposition does not qualify the current report or authorize tooling edits. Candidate-bound unfiltered EditMode and the remaining Core promotion preflight remain outstanding. The Core product candidate remains unpromoted; Unity qualification is not complete.

## Filtered Smoke profile reviewed; retained package pending — 2026-12-04

The bounded profile implementation is frozen at `6a4ec56d8baeb7b90ae71d951fa05980d23b4226` / tree `37be0624ee5bd027e5aeeb882e078e82ebb156d8`, descended from product candidate `88d43e641644a0c54eb43347ba6a989e4bacc5b8` / tree `91d66b4996e8c926ef7359ef9057ada9219dd871`. It adds the versioned `unity-editmode-smoke-5-v1` report profile and documentation. Independent exact-tip review passed with no findings. At the reviewed tip, the filtered-profile suite passed 32 assertions; existing strict Unity package tests passed 69, generic TRX tests passed 220, and Atlas-A profile tests passed 18. These are evidence-tooling checks; no Unity or product test was repeated.

The profile keeps declared NUnit suite counts separate from executed descendants and validates the exact five Smoke identities, `Mode=EditMode`, `TestFilter=Smoke`, outcomes, candidate/input/runtime bindings, and original report comparison. Existing unfiltered validation remains strict. The retained producer run remains bound to `88d43e64`: Unity 6000.3.9f1, evidence PowerShell 7.6.5 / .NET 10.0.11, 2,000 stable input records, native exit 0, and five passed results. Architecture General’s applicability ruling is conditional PASS: this result may qualify Smoke for `6a4ec56d` only after official Package and separate Verify pass against the protected original and independent review confirms carry-forward. Keep `88d43e64` as the test-time identity and `6a4ec56d` as the later package-consumer identity.

The official Package action was attempted once against the protected original and the reviewed profile; its child returned nonzero, but the wrapper did not retain the numeric exit or diagnostic text. No normalized package was created, and separate Verify did not run. The owner’s read-only post-failure check confirms the original report still matches its run manifest and the package output directory is empty. A single diagnostic Package invocation was then authorized to capture its exit/stdout/stderr, but it did not start because the custodian lacked the required protected run-manifest, package-output, and diagnostic-record locators. The Orchestrator’s separate attempt to execute the diagnostic command was declined by automatic review; the returned record contained no more specific rejection rationale. No alternate execution route was used, and no report or evidence file was changed. The package cause therefore remains unclassified, and the evidence-owner locator handoff is the current blocker; no package or Smoke carry-forward PASS is claimed.

The profile candidate `6a4ec56d` / tree `37be0624` remains the frozen target for one final official unfiltered EditMode run, but that Unity launch requires fresh direct user authorization. Expected population is 3,327 cases; qualification requires exact candidate/toolchain binding, all expected cases passing, stable before/after inputs, and successful official Package and Verify. No Unity launch or Core promotion is authorized by this status entry.
