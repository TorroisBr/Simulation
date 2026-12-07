# Engineering knowledge index

This page is a compact map of current engineering practice and component
ownership. It does not grant permission to start roadmap work, replace a
contract, or establish that a capability is canonical. Confirm the target
checkout's architecture, relevant State, code, tests, and owner guidance before
acting.

## Authorities and workflow

- [Simulation architecture](../SIMULATION_ARCHITECTURE.md) defines long-lived
  domain meaning. [Roadmap](../ROADMAP.md) and the current phase Brief define
  approved scope; [Core State](../CORE_STATE.md) and phase States record what is
  delivered and what remains open. The current code and tests establish actual
  behavior.
- [Execution model](../EXECUTION_MODEL.md) defines readiness, dependency,
  evidence, and bounded-promotion rules. [AGENTS.md](../../AGENTS.md) defines
  repository operations and storage/worktree policy.
- For an implementation-ready checkpoint, use the relevant repository skill
  linked from AGENTS.md. Keep implementation, validation, exact-tip review, and
  promotion as distinct claims. Do not treat a passing test or a roadmap entry
  as approval.

## .NET, Unity, and dependency validation

### Core and Lab

The Core repository root pins .NET SDK `9.0.315` in `global.json` with roll
forward disabled. Frameworks are intentionally not uniform: `Simulation.Core`
targets `netstandard2.1`, while its test and current Lab/CalendarDemo projects
target `net8.0`. A target framework or historical run is not, by itself, a
distribution-support declaration. Keep SDK, runtime, TFM, and RID claims scoped
to the project and operation that recorded them.

Use [the Core validation runner](../../Tools/CoreValidation/README.md) for its
locked restores, Release test gates, input snapshot checks, and cold/warm Lab
comparison. Its default mode includes the Lab gates; `-SkipLab` is for the
standard Core TRX shape, and the standalone Lab runner is documented there.
Valid failed test output remains a failure; the runner does not retry it.

### Unity

Use [the Unity validation guide](../../Tools/UnityValidation/README.md). The
runner selects the exact editor version declared by the project and does not
fall back to an arbitrary `Unity.exe` on PATH. XML and coherent case counts,
not process exit alone, determine the test result. Operational retries do not
turn a valid failing report into a pass; cleanup is limited to processes owned
by that invocation.

This Simulation project pins Unity Editor `6000.3.9f1` in
[`ProjectVersion.txt`](../../ProjectSettings/ProjectVersion.txt); each run must
record the actual resolved Editor binary/version. Unity's
[`Simulation.Core.asmdef`](../../Packages/com.simulation.core/Runtime/Simulation.Core.asmdef)
declares `noEngineReferences`. The .NET
[`Simulation.Core.csproj`](../../src/Simulation.Core/Simulation.Core.csproj)
links selected shared C# source files from that package tree. Shared source is
not the same assembly or runtime, so .NET and Unity gates remain distinct.
Runtime identities are also scope-specific: historical CoreValidation evidence
records CLR `8.0.28`, while the owner-reported self-contained Atlas package
bundled runtime `10.0.15`. Neither value is a universal product-support claim;
record the actual SDK, TFM, RID, host, and runtime for each run or package.

For new authorized runs, the Unity evidence wrapper and packager retain original
reports and raw logs privately and publish only their declared normalized
result entries. The packager is pinned to PowerShell Core `7.6.5` with .NET
`10.0.11`; that is an evidence-tool requirement, not the Unity project runtime.
Keep the original evidence immutable, verify packages with the approved tool,
and do not treat packaging or verification as publication.

### Restore, target frameworks, RIDs, and audit

- Use committed lockfiles and locked restore for validation. When dependency
  resolution changes, update lockfiles through the owning project's approved
  lock-generation/restore workflow, review the change, then run locked restore
  for validation. Locked mode validates an existing lock; it does not generate
  lockfile updates. Do not hand-edit lockfiles. Record the SDK and project TFM.
- Do not propagate a global RID to a restore graph unless the owning project
  requires it. A project can declare its own `RuntimeIdentifier` while its
  referenced projects remain RID-neutral. For publish, use the project's
  reviewed RID-specific route and preserve the `--no-restore`/build ordering
  that route requires.
- **World Atlas owner guidance:** the reviewed Atlas workflow uses SDK
  `10.0.404`. It first performs locked solution-root restore without a global
  RID across eight projects, including Tests. It then performs locked audited
  Desktop-root restore, also without `--runtime`; that graph contains seven
  projects, all seven audited, none skipped. Desktop declares
  `RuntimeIdentifiers=win-x64`, while City.Core and City.ProjectFiles stay
  RID-neutral. Build and test use `--no-restore`. Before publishing, build
  Viewport and Observations for `win-x64`, then publish Desktop self-contained
  `win-x64` with `--no-restore` and `BuildProjectReferences=false`. The audited
  run kept `NuGetAudit=true` and retrieved vulnerability data. A global
  `--runtime win-x64` on Desktop restore was rejected after causing City
  `NU1004`/RID target incompatibility; do not use it on these restore roots. A
  historical `NU1900` audit retrieval failure has no established root cause.
  Do not disable audit and call the result a pass. `WorldAtlas.Tests.csproj` is
  not the reviewed restore root. Check the current owner README, project graph,
  and lockfiles before reuse. Historical Atlas run records report SDK
  `10.0.404`, MSBuild `18.9.15`, and runtime `10.0.15`; these are run-scoped
  identities, not proof of a currently reusable installation. A V2 City-first
  binding preflight reported missing workload locator files in its selected
  SDK tree. Atlas later reported using the approved isolated SDK `10.0.404`,
  but the exact executable identity manifest was unavailable to the dependent
  Core/Host consumer through the approved custody route and could not be
  retrieved by the current owner. Treat this as an incomplete cross-owner
  handoff: it does not invalidate the originating run, but it does not prove
  the consumer's executable identity or authorize reuse. Preserve any run
  result at its recorded scope; do not infer a missing executable hash,
  runtime, or signature from a version string or historical report. Follow the
  [SDK handoff and recovery procedure](../operations/VALIDATION_ENVIRONMENT_HEALTH.md).
- **Dungeon Studio owner guidance:** `DungeonStudio/scripts/build-win-x64.ps1`
  pins SDK `10.0.404`, restores its solution in locked mode for `win-x64`, runs
  Release build and its deterministic, NUnit, Headless, and Integration gates,
  then publishes self-contained `win-x64`. The app/test TFM is `net10.0`; Core
  and ProjectFiles target `netstandard2.1`. For NUnit tests, omit the RID so the
  command uses the intended output directory. Its optional `-OfflineAudit`
  explicitly skips vulnerability auditing; report that audit as not performed,
  never as PASS.

Atlas and Dungeon procedures above are owner-supplied references from their
separate repositories, not scripts in this checkout. Start from each owner's
current README and project files before running them.

## Windows environment and worktrees

For Windows process-launch failures, worktree setup, or temporary development
paths, consult the `windows-environment-health` skill named in AGENTS.md. Start
read-only; distinguish PATH length from total process-environment size; redact
raw PATH values and private environment details from public records. Isolated
.NET validation sets `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` in the launcher
process before its first SDK command. Keep TEMP/TMP, CLI homes, caches, and
other overrides process-scoped and isolated per run. Do not edit persistent
environment settings or terminate unrelated processes.

The in-repository [validation environment health procedure](../operations/VALIDATION_ENVIRONMENT_HEALTH.md)
defines the sanitized preflight, postflight, and recovery boundaries. Use it
alongside the skill; neither replaces the official validation runner contract.

Create Simulation linked worktrees only under the approved E: clone's
`.worktrees` directory, using its Git worktree commands. Preserve the root
checkout and all existing user data. Keep .NET `bin`/`obj`, Unity `Library`, and
per-run scratch on the approved volume; do not share mutable TEMP or Unity
Library state between concurrent validations. The detailed path and runner
rules remain in [AGENTS.md](../../AGENTS.md#simulation-storage-defaults).

## Evidence, custody, and release

[Validation evidence policy](../operations/VALIDATION_EVIDENCE_POLICY.md) and
the [TRX evidence contract](../operations/DOTNET_TRX_EVIDENCE_CONTRACT.md) are
the authorities for durable validation records. A promotion record needs the
tested source and complete effective-input identity, invocation and toolchain,
actual per-case result evidence, retained originals/package identity,
independent review, and owning State update. A green summary, hash, or package
integrity check alone does not prove the original run's applicability.

Keep raw reports, logs, local paths, credentials, and protected provenance in
their approved private custody. Public packages contain only the entries
allowed by their closed profile. Never move or relax evidence ACLs to satisfy a
consumer; use an approved custody route and the exact ACL predicates required
by that consumer. Packaging does not upload, publish, or delete originals.

Release gates are separate: validation, publication inventory, rights/notice
clearance, independent review, and canonical promotion each need their own
evidence. Follow the [execution model](../EXECUTION_MODEL.md) and the
[Windows Git authentication guide](../operations/GIT_AUTHENTICATION_WINDOWS.md);
never inspect or print credential values.

### Validation tooling and artifact lifecycle

For new or materially changed complex validation and automation tooling, keep
parsing, policy, and lifecycle decisions in C#/.NET; use PowerShell as thin
orchestration for explicit modes, process-scoped setup, and launching a pinned
executable. Extend the existing runners and contracts before considering new
shared tooling. UI automation should expose stable `AutomationId`s and recognize
controls by their semantic role and state, not screen coordinates. Test the
executable boundary for the modes and claims affected by a change; helper-level
tests supplement that coverage. This guidance does not require a blanket
migration or add a V1 gate.

Assign one accountable owner to each artifact/evidence lifecycle from creation
through verification, retention, and recovery. Create sensitive outputs in
approved protected custody. Before a transfer or derived copy, check the source
and destination protection predicates independently; protection of one does
not establish protection of the other. Use recoverable, versioned manifests to
bind artifacts to their producer, inputs, invocation, and result, and explicitly
supersede obsolete procedures. The [evidence policy](../operations/VALIDATION_EVIDENCE_POLICY.md)
and [TRX contract](../operations/DOTNET_TRX_EVIDENCE_CONTRACT.md) remain the
authorities for custody and manifest details.

For a launched process, distinguish preparation failures from process outcomes.
Capture and retain executable identity, typed invocation, timing, native exit,
and stdout/stderr as required to substantiate the result and by the
[evidence policy](../operations/VALIDATION_EVIDENCE_POLICY.md); keep retained
diagnostics actionable and protected. Public summaries should remain sanitized.
Report development, functional,
integration, canonical, and distribution gates separately so one kind of
evidence is not mistaken for another. Apply the gates required by the current
contract; this reporting distinction adds no V1 closure gate.

### Native acceptance sequence

The following is an evidence procedure, not launch authorization. Each run still
needs its own explicit authorization, and the user drives the UI:

1. **Session A:** record RunId/session identity, WorldId, day, completed
   sequence, selected entity identity, and the Live/Core source badge. After
   each City and Dungeon open/return, verify that RunId/session identity,
   WorldId, day, completed sequence, selected entity identity, and Live/Core
   source badge are unchanged. The user then issues Stop and observes its
   normal acknowledgement. A separately authorized non-interactive check
   binds the exact owned Host PID/process tree, confirms reaping, and checks
   scratch cleanup; never use a name-wide process kill.
2. **Session B:** start a distinct fresh run. Attempt Close only while a request
   is in flight. The expected first Close is canceled while the operation
   settles, and the UI remains responsive; then accept the Stop-and-close
   confirmation and verify graceful stop, owned-process reaping, and scratch
   cleanup. If the request settles before Close is attempted, record that case
   as unexercised; do not retry or imply that it passed.

Keep the two sessions and their claims separate. A missing window, unobserved
acknowledgement, or unexercised action is not a passing acceptance result.

## Component boundaries

The persistent simulation's semantic authority remains in Core and is governed
by [the architecture](../SIMULATION_ARCHITECTURE.md) and the
[Core extraction guide](../architecture/SIMULATION_CORE_EXTRACTION.md). Desktop
applications are independent producers, viewers, or tools; their frameworks,
lockfiles, cache needs, publication, and validation gates are application
specific. Do not infer shared ownership from a common package or file format.

**City and Shared Viewport — owner guidance.** City documents use the
`simulation.city.project` schema v1 format and `.city.json` extension. Their
root has `format`, `schemaVersion`, `resultSha256`, and `city` properties.
`resultSha256` is the digest of canonical bytes for the `city` object;
`city.documentId` scopes entity IDs as `(documentId,id)`. Coordinates are local
integer centimeters. Opening validates canonical bytes, the digest, and
materialized geometry without regeneration. A City file has no Simulation
WorldId, Hex, occupancy, or mutation authority. Atlas displays a standalone
snapshot and does not associate it with a live world. Shared Viewport owns
projection/inverse and pointer-reanchoring math; the consumer owns fitting,
gestures, geometry, rendering, snapping, and selection. Coordinate schema,
codec, identity, producer pins, or viewport-math changes with the affected
consumers. Owner references in the application repository are
`docs/architecture/vertical-slice/CITY_FOUNDATION_V1_DOMAIN.md`,
`docs/architecture/vertical-slice/CITY_FOUNDATION_V1_HANDOFF.md`, and
`docs/architecture/shared-ui/SHARED_DESKTOP_UI_FOUNDATIONS.md`.

When Atlas consumes a producer contract or version-pin change, update
`ProjectReference` or solution membership only if the effective project graph
changes. If dependency resolution changes, use the owning project's approved
lock-generation/restore process to update lockfiles, then use locked restore for
validation. A contract/schema change may require consumer code, fixtures, and
tests without changing those graph files. Run the applicable locked restore,
Release build/tests, and publish gates. Editor-only camera, controls, rendering,
or local selection can remain standalone-owned while the wire/schema contract
remains stable.

**World Atlas — owner guidance.** Atlas is a read-only viewer for one standalone
document at a time. It does not infer world associations, generate documents,
or reconstruct history. Headless interaction tests do not establish native
live-session acceptance.

**Dungeon Studio — owner guidance.** The editor and Atlas viewer have separate
responsibilities. Viewer admission requires strict validation and an admitted
profile; readable schema alone is not validity. Its document reader matrix covers
schemas 1–5 but admits only allowlisted Comb v1 and Network Branching/Looped v1–v2
origins; Crypt and unlisted origins require consumer coordination. Document
identity is `projectId` plus the SHA-256 of canonical
`ProjectJsonCodec.WriteCanonical` bytes, distinct from the transport hash and
generation-result digest. The viewer requires `ReadAndValidate` and
`DocumentState == Validated`. Crossings do not imply graph junctions, and
standalone schema-5 Draft persistence does not imply physical validity or
Simulation readiness. Preserve explicit room, connection, corridor, and door
IDs. See `DungeonStudio/README.md`, `DungeonStudio/TESTING_FOUNDATION.md`, and
`docs/dungeon/ATLAS_DUNGEON_VIEWER_HANDOFF.md` (relative to the DungeonStudio
repository root) for current producer/viewer details.

## Known failures and limits

These are bounded findings, not a complete incident history. “Resolved” means
the recorded condition has a documented correction; “unresolved” means no
cause or broader acceptance is inferred. Check the linked owner source for the
current status before applying a recovery.

| Classification | Finding | Status and source |
| --- | --- | --- |
| Product regression | Core `NpcTrade` predicate notifications were counted twice after the expected mutation epoch advanced. | **Resolved** by the validated correction in the Vertical Slice v1 Core candidate and its candidate-bound evidence, with Day 1–10/P12 regression coverage. |
| Runtime incident | A historical Host Day 5→6 run recorded diagnostic `RuntimeAdvanceFailed` and advanceFailure `RuntimeFaulted`, with no Day 6 observation. | **Root cause unresolved.** These details are from candidate-bound Vertical Slice v1 evidence; later Day 1–10 acceptance is separate and does not explain the event. |
| Harness defect | A DayTenOnly harness assertion treated Genesis's zero-based day index as one-based. | **Resolved as a harness expectation defect**; do not infer a product off-by-one. See the Host harness and its owning State. |
| Harness boundary defect | A publication harness allowed a dot-source/passive inspection path to reach executable launch. | **Resolved** by explicit `SelfTest`/`ValidateOnly`/`RunOnce` dispatch; inspection, import, dot-source, and no-mode use remain passive. The harness tests passed after correction. |
| Test fixture defect | Atlas shutdown tests used `ping.exe` as a presumed long-lived child; it exited too early for the liveness checks. | **Resolved as a fixture defect** with a deterministic managed sleep child while retaining shutdown assertions; focused 3/3 and full 69/69 passed after correction. |
| Execution-control incident | An audited restore passed technically, but process start preceded the required direct authorization. | **Control failure, not a restore/product failure.** Later authorization is not retroactive; future recovery requires authorization before spawning the process. |
| Audit/retrieval failure | Atlas restore reported `NU1900` while retrieving vulnerability data. | **Cause not established.** A later owner-validated route completed with audit enabled; do not generalize the earlier failure or disable audit to claim success. See World Atlas owner guidance. |
| Restore-root/toolchain setup | The V2 City-first binding series had three numbered, locked restore attempts directly from `WorldAtlas.Tests.csproj`; attempt 03 also supplied `MSBuildSDKsPath` from an incomplete SDK tree. | **Setup failures, not product validation.** The public record does not establish the override's source category (process environment, arguments, response file, or other property); record and verify that provenance before reuse. Follow only the reviewed solution-root then Desktop-root locked restore sequence above. |
| SDK handoff | Atlas used an approved isolated SDK `10.0.404`, but its exact executable identity manifest was not available to the dependent Core/Host consumer through approved custody and could not be retrieved by the current owner. | **Handoff incomplete for the consumer.** Preserve the originating run's separately recorded outcome; mark the consumer's executable identity/reuse as unavailable rather than inferring it from the version. Before dependent reuse, provide the protected handoff defined in [the environment guide](../operations/VALIDATION_ENVIRONMENT_HEALTH.md); keep private locators and hashes out of public records. |
| Native acceptance | After a single Atlas live-session Start action, no targetable window or Atlas/Host process remained. | **Inconclusive at initialization; cause unknown.** City/Dungeon restoration and normal Stop were not verified. This is not a diagnosed product defect; see the current Atlas release record. |
| Filesystem/test environment | Dungeon Save/Reopen failed with TEMP/TMP inherited from an AppContainer location because Windows `File.Replace` could not replace the fixture there. | **Resolved for that case** by worktree-local TEMP/TMP. The diagnosis was not a UI-dispatcher deadlock; see Dungeon `TESTING_FOUNDATION.md`. |

Owner-held source references not present in this checkout:

- World Atlas: `WorldAtlas/README.md`, `WorldAtlas/Directory.Build.rsp`,
  `WorldAtlas/src/WorldAtlas.Desktop/WorldAtlas.Desktop.csproj`,
  `WorldAtlas/tests/WorldAtlas.Tests/WorldAtlas.Tests.csproj`.
- Dungeon Studio combined-source references: `DungeonStudio/README.md` and
  `DungeonStudio/TESTING_FOUNDATION.md`. Under the DungeonStudio repository
  root: `docs/dungeon/ARCHITECTURE.md`.

No tracked Dungeon `LICENSE`, `NOTICE`, `COPYING`, `THIRD_PARTY` inventory, or
maintained rights authority was found, and no completed external distribution
clearance is recorded. Distribution of `Dungeon.Core`, `Dungeon.ProjectFiles`,
or Atlas packages incorporating them is a distinct release gate requiring
explicit applicable terms and dependency/font/runtime notice review; no
clearance is implied. Importing or redistributing Dungeon documents with Atlas
is a separate rights/compatibility/notice decision: Atlas reader support alone
does not authorize it. Source publication is separately blocked pending the
documented security classification of protected internal architecture
documents and approval of a publication plan. The inspected Atlas ANGLE
dependency has its own BSD notice requirement, independent of both Dungeon
gates. These statements do not impose a blanket binary prohibition or declare
release clearance. A successful local build or publish satisfies none of these
gates.

## Ongoing knowledge maintenance

`_Garbage` is the primary operational knowledge owner for this guide and its
cross-cutting runbook links. Record newly confirmed operational failures with
the observed symptom, confirmed cause (or explicit unknown), evidence status,
and validated recovery. Preserve recovery procedures that have passed their
applicable checks; when a procedure becomes obsolete, mark it superseded and
identify its replacement and reason. Update affected guidance when supported
toolchains or integration contracts change, consulting Architecture and the
relevant domain owner when their technical authority is needed.

At release closure, conduct a bounded retrospective on new failures, recovery
lessons, and guidance that changed. Keep the record proportional to demonstrated
needs and link to existing authorities instead of copying them. Extend this
guide while it remains maintainable; split it only if its size or upkeep
justifies another file. This is ongoing documentation maintenance, not an
additional V1 closure gate, and it must not delay V1 closure.
