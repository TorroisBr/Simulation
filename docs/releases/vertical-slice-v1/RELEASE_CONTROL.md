# Simulation Vertical Slice v1 — Release Control

**Status:** OPEN — functional integration is progressing; the full native demo and distribution gates are not yet complete.
**Last reconciled:** 2026-11-28.
**Scope:** deliver one usable vertical demonstration from the official Simulation observation producer through the .NET Host and World Atlas, with standalone Dungeon and City viewers. City Foundation v1 is sufficient for City generation in this slice. City v2, optional generation expansion, Crypt v2, and unrelated UX polish are out of scope.

This public branch is a sanitized status mirror. The authoritative record remains local. Local-only candidate commits below are identifiers for coordination and are not accessible from this public branch.

## Checkpoint dashboard

| Checkpoint | Current state | Evidence and remaining gate |
| --- | --- | --- |
| LAB-OBS-A producer and encoder | Promoted in Core canonical at 3eaa62d98faf3fb68958588f04ef25a576ccd0a9. | Official producer artifacts are preserved in protected storage. Do not publish observation payloads or hashes. |
| Interactive .NET Host | Local-only candidate 4de1c67df74789b486ad797b59243190ce6023c4; independent exact-tip review PASS. | Locked restore, Release build, self-contained Windows x64 publish, CoreValidation cold/warm 1261/1261, scratch-root 7/7, and separate-process harness passed. Host-to-Atlas conformance also passed. Runtime qualification for the integrated release remains. |
| ATLAS-B / standalone World Atlas | Local-only candidate 7872d06e4359c0746ede80cfc8c964347796279d, tree faa2dabcdeac9e49a39cf87ced5de72d393c1176; independent exact-tip review PASS. | Attempt-18 ordinary-user locked solution restore exited 0; six projects and 75 locked package entries resolved. Release build passed with zero warnings/errors; full suite 54/54; official producer-pair reader check passed. Integrated controls, selected-world return, and native end-to-end acceptance remain. |
| ATLAS-C Dungeon Viewer | Local-only component acceptance PASS. | User opened the approved Comb v1 fixture in World Atlas, verified visual content and integrity, and returned to Demo. Return to the selected live Simulation world is an integrated-flow gate. |
| City Foundation v1 | CLOSED — native acceptance PASS. | User accepted seeds 0, -1, 21, and 42; rendering, zoom, middle-button pan, Fit, map selection, map-to-list synchronization, Save and Load passed. Seeds 0 and -1 were saved and reopened in fresh processes; document identity, canonical result digest, seed, generator/version, origin, and layout were unchanged. List-to-map highlighting is deferred UX. |
| City Viewer | Active in the single serialized Atlas candidate; no implementation commit yet. | Pinned City.Core/City.ProjectFiles trees, inherited build inputs, and four fixtures match the reviewed City Foundation pin 75d72047e56339382b10e39bd7fde941bec40291. A diagnostic restore failed before validation; see current blockers. Locked Windows x64 restore, Release tests/build, independent review, and native acceptance remain. |
| NoSave Genesis evidence profile | Tooling-only candidate 53b5213f8de3926a65a03ba93c6183bbf532ee12 is local-only and under correction. | New focused suite passed 191 assertions and three tooling suites passed on the initial tip. Exact-tip review returned NEEDS_CHANGES; fixes and a fresh review are pending. Real package verification and applicability are unresolved. |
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

City Viewer attempt-01 used the reviewed Atlas base 7872d06e4359c0746ede80cfc8c964347796279d, an isolated-output helper, and a diagnostic solution restore without locked mode or a RID. The native exit was 1 after discovering the eight-project graph, during solution restore-graph filtering. The log contains workload-locator MSB4276 messages but no normal root-cause diagnostic. Seven lock hashes were unchanged; the saved result does not record project-assets or cache deltas. This was not the required City validation pass.

The successful six-project attempt-18 restore did not use the output-redirection helper, while the new City candidate adds two projects. That comparison does not isolate a cause. Atlas is adding the design-required invalid-document and stale-completion tests. After the candidate is complete and committed, one canonical locked Windows x64 solution restore is authorized using the repository’s normal response-file/import behavior and approved SDK/cache, without the custom output-redirection helper. If it fails, preserve the result and stop without another retry. No root cause is claimed.

## NoSave Genesis profile status and applicability

The profile’s initial exact-tip independent review returned NEEDS_CHANGES despite all three tooling suites passing. Findings: exact uniqueness/set checks for source-change bindings, and consistency checks linking recorded SDK/output identities to captured command evidence. The owner is correcting these in a local successor; it still needs a clean commit, required suite rerun, and fresh exact-tip review.

The retained CoreValidation manifest records 584 inputs. The current product checkout matches 583; the one difference is generated src/Simulation.Core/obj/project.assets.json, overwritten by the later accepted NoSave locked restore. The committed source snapshot and tracked-input digest still match the original Core run. Release-control approved a profile-specific supersession record only if it binds both generated-asset identities, the successful later locked restore and its chronology, and the unchanged source snapshot. It must not substitute regenerated bytes, modify the 15-artifact profile, merge source records, or repeat product validation. Until this record is proven and the real package verifies, the evidence profile remains open.

## Current blockers and critical path

1. Finish the profile validator corrections, rerun the required tooling suites, prove the generated-asset supersession record, verify the real retained-artifact package, and obtain exact-tip review PASS.
2. Finish the City Viewer design-required tests, then run the one authorized locked Windows x64 restore on the committed Atlas candidate. Complete Release build/tests and independent exact-tip review.
3. Request Computer Use when the reviewed City Viewer package is ready. Complete native City open/inspection and integrated Atlas return-to-selected-world checks.
4. Qualify the supported runtime for the integrated release and prepare the exact release manifest.
5. Include the required ANGLE BSD-style notice before any distributable package containing that binary.

### Public redistribution restriction

Public promotion of the imported Dungeon.Core and Dungeon.ProjectFiles source trees or binaries remains blocked until the rights holder or authorized representative supplies written rights documentation covering the exact source, public source publication, modification, application redistribution, and required attribution/conditions. Repository history consistent with in-project development is not itself a rights grant. Keep those components local; do not change repository visibility or publish to another remote. Functional local development remains authorized.

No production source, protected observation payload or hash, private evidence/log, workstation or account identity, or unpublished binary is included in this status document.
