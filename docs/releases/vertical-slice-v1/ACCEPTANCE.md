# Simulation Vertical Slice v1 — Acceptance

## Release gate

Accept the Vertical Slice only after one integrated local demonstration and the required component-native checks. Build/test success and isolated component acceptance do not by themselves establish the integrated experience or distribution readiness.

## Integrated demonstration requirements

### 1. World Atlas and authoritative Simulation

- Launch the exact qualified World Atlas package from the release manifest.
- Start a fresh supported Daily-v1 world through Atlas. Do not initialize or advance the demo with an external Simulation command.
- Verify the initial real world view is paused after its first completed observation.
- Use Atlas Step once and verify one supported day advances through actual Core execution.
- Verify Pause/Resume and Slow/Normal/Fast scheduling. Speed changes scheduling only; one accepted step advances one supported day.
- Verify safe shutdown, child-host termination, and cleanup of only owned scratch state.
- Do not use fixtures, synthetic observations, prerecorded animation, or fabricated results as proof of the live demo.

**Current status:** real producer → Host → Atlas conformance is PASS. Atlas live-session controls, the integrated Day 1/Day 2 demonstration, and safe shutdown acceptance remain.

### 2. Dungeon Studio and Atlas Dungeon Viewer

- Generate or edit an Atlas-supported Dungeon document in Studio, validate it, save it, close Studio, and reopen the saved file.
- Open the unchanged document in Atlas and verify its document identities and local coordinates are displayed as file facts.
- Verify the standalone document is not presented as bound to a Simulation world, City, site, or Location.
- Verify the integrated flow returns to the selected live Simulation world.

**Current status:** ATLAS-C component open/display/integrity and Return-to-Demo are PASS for the approved Comb v1 fixture. Returning to the selected live Simulation world remains open. A supported Comb v1 document is sufficient for the first demonstration; Crypt v1 native closeout and Crypt v2 are not prerequisites.

### 3. City Studio and Atlas City Viewer

- Generate and save City documents for seeds 0 and -1; close Studio and reopen each unchanged document in a new process.
- Verify each document’s identity, canonical result digest, recorded origin, and layout match its saved state without regeneration.
- Open each validated document in the Atlas City Viewer and display document origin, identities, and local coordinates as file facts.
- Do not infer a Simulation identity, world association, settlement ownership, Location binding, or runtime geometry from the standalone file.
- Do not leave City Studio open while Atlas simulates.

**City Foundation v1 status:** CLOSED / PASS at pin 75d72047e56339382b10e39bd7fde941bec40291. The user confirmed native generation for seeds 0, -1, 21, and 42; rendering, zoom, middle-button pan, Fit, map selection, map-to-list synchronization, Save and Load passed. Fresh-process Save/Reopen checks for seeds 0 and -1 preserved document ID, canonical result digest, seed, generator/version, origin, and layout without regeneration. Selecting a list item to highlight geometry remains deferred UX; it is not required by the approved Foundation contract.

**City Viewer status:** local-only candidate 4806f31b3eb5174000f13aaa558799523e179068 / tree 2c725c91b28783ecaacb02466cb99c9a1159d80d. Its single authorized locked win-x64 restore failed at restore-graph filtering without a root-cause diagnostic; no build, tests, publish, independent review, or native acceptance followed. A new restore route needs separate evidence-based authorization.

### 4. Release manifest and runtime

Before release, record the exact accepted branch/commit and review/validation identities, qualified executable/package, launch requirements, supported OS/architecture/runtime, file-schema compatibility, viewer limits, and known limitations. Identify the exact components used in the integrated demo. Do not call the package distributable until the reviewed supported-runtime qualification is complete.

## Current component acceptance queue

| Component | Current evidence | Remaining acceptance |
| --- | --- | --- |
| LAB-OBS-A producer/encoder | Promoted in Core canonical; official producer is the sole source for approved real observations. | Preserve protected source artifacts; no payload or observation hashes belong in this document. |
| Interactive .NET Host | Local-only candidate 4de1c67df74789b486ad797b59243190ce6023c4; exact-tip review PASS. Locked restore, Release build, self-contained Windows x64 publish, 1261/1261 cold/warm CoreValidation, scratch-root 7/7, and separate-process harness passed. | Integrated Atlas live controls and supported-runtime qualification. |
| ATLAS-B reader/comparer | Local-only successor 7872d06e4359c0746ede80cfc8c964347796279d; exact-tip review PASS. Attempt-18 locked restore passed on predecessor a28b1c26379ccbd148d3829b35a3322b2274a20e with unchanged restore inputs; successor no-restore Release build, 54/54 tests, and producer-pair reader test passed. | Integrated controls, native live-session flow, and selected-world return. |
| ATLAS-C Dungeon Viewer | Local-only candidate 68a4c1f760da3c65ce5211b82fd999baf9f0a6df; component acceptance and Return-to-Demo PASS. | Return to the selected live Simulation world in the integrated flow; public source/binary promotion remains rights-gated. |
| City Foundation v1 | CLOSED / user native acceptance PASS. | None for Foundation. List-to-map highlighting is deferred UX. |
| Atlas City Viewer | Local-only candidate 4806f31b3eb5174000f13aaa558799523e179068; source pins and fixtures match the reviewed City Foundation pin. | The sole authorized locked win-x64 restore failed at graph filtering. Build/tests/review/native acceptance remain blocked pending a separately authorized recovery route. |
| NoSave Genesis evidence profile | Corrected local-only tooling tip 003a375f7b3e915c9753b240d5fcfb50a331f2a9; source-root binding correction in progress. Product candidate 4de1c67df74789b486ad797b59243190ce6023c4 remains independently reviewed and validated. | Committed tip passed 204/18/69 assertions. A provenance binding correction, retained package verification, and fresh exact-tip review remain. Product validation is not being repeated. |
| Integrated release | OPEN. | Complete live demonstration, native acceptance, supported-runtime qualification, release manifest, and packaging notices. |

## Acceptance boundaries

- Native acceptance, automated tests, independent review, runtime qualification, promotion, and final product acceptance are separate gates.
- Do not infer user actions or acceptance results from screenshots that do not show those actions.
- Do not promote local-only candidates as public dependencies.
- Public promotion of imported Dungeon source trees or binaries requires written rights-holder authorization covering public source publication, modification, application redistribution, and attribution/conditions.
- Include the ANGLE BSD-style notice in any distributable package containing that binary.
