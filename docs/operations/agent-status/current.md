# Release Orchestrator — current status

**Agent/role:** Simulation Release Orchestrator

**Updated:** 2026-12-09 21:33:54 UTC

**Assignment:** Recover the interrupted Dungeon Studio validation handoff and establish persistent sanitized agent reporting.

**Status:** The reviewed argument guard is preserved. The versioned process-start caller is not yet integrated because the approved result-capture dependency is still being reconciled. The previous attempt stopped before build; no retry is authorized.

## Candidate and accepted results

- **Dungeon candidate:** `f46eb51ef75b2ce21c835e93e7defbe19913ec64`, tree
  `8cd8bda93220553d6cfdb0c921eda038e0586e99`, parent
  `d69dc29011950c81adb5932c64ae14b49502a1d1`. Its change is test-only and its
  exact-tip independent review was reported PASS. Its branch is local-only; no
  matching `origin` branch existed at the last remote check.

### Owner/custodian handoff facts

- Prior d69 test outcome: 99 passed, 2 failed, 0 skipped, 101 total. It remains
  a separate failed run and does not transfer to f46.
- For the f46 authorized attempt, the custodian reports SDK 10.0.404 probe
  exit 0; argument preflight failed before build; build starts 0; test starts
  0; build/test native exits unavailable; product validation `NOT_EXECUTED`.
  The mismatch came from a count-plus-single-index guard. The actual runtime
  array was not captured, so the original shape/indexing cause remains unknown.
  Private execution records remain in their existing custody and were not
  inspected for this report.

## Work completed in this continuation

The separate tooling candidate is
`3945330180588b0e749be7956eca862dcd2acdbf` / tree
`eb1edd9400077d17e41cca620cd4d8a17e791538`, parent
`baaaf9f1388e1f6c3cff69e2b4f9a1a4779e7b83`, based on f46. Its branch is local
only. The module validates the complete one-dimensional argument array with
ordinal token comparisons, rejects scalar and malformed forms, and provides a
create-new diagnostic writer for an already-protected evidence root. The
independent exact-tip review passed for this bounded guard scope.

Independently verified in this continuation: the exact f46 identity/tree, the
tool candidate identity/tree and parent, the tooling-only three-file diff,
115 PowerShell synthetic assertions, zero parser errors, and exact-tip review
PASS for the bounded helper. No `dotnet`, build, product test, or application
process was started. These checks qualify only the helper's synthetic contract,
not Dungeon Studio.

The user has confirmed the full Headless argument vector for the replacement
package:

```text
test .\tests\Dungeon.Studio.Tests\Dungeon.Studio.Tests.csproj --configuration Release --no-build --no-restore --verbosity minimal -m:1 -nr:false
```

The reviewed helper's build vector is
`build .\DungeonStudio.sln --configuration Release --no-restore --verbosity minimal -m:1 -nr:false`.
The prior one-off caller and its runtime argument array are not present in the
reviewed candidate; no historical array shape or mismatch cause is inferred.

The separate `_Garbage` tooling candidate
`1d3e148168968a3d903fcbbf898290d929085532` exposes `Invoke-ToolingNativeStep`
for process start, separate output capture, and native-result recording, but it
is outside the f46/3945 source tree and its synthetic suite was previously
reported unrun. Release requested an owner disposition on its approval and
consumer contract; it is not yet treated as an approved dependency or
integrated caller.

The Dungeon execution owner confirmed the replacement-caller contract: use the
validated argument array for the actual process start; persist process start,
native exit, complete stdout/stderr and result state; drain both streams
concurrently; bind source, toolchain, working directory and argv; and do not
start Headless tests after a failed, timed-out or unknown build result. The
owner also confirmed there is no approved Dungeon `Process.Start` consumer or
general capture contract in the checked documentation. This requirement
handoff is complete; no implementation or execution was delegated to that
owner.

`_Garbage`'s read-only assessment confirms `Invoke-ToolingNativeStep` is the
closest existing capture candidate, but it is Atlas-named, outside the reviewed
Dungeon tree, lacks an ACL check, and has no synthetic qualification recorded
for the current tip. Architecture General conditionally accepts that schema
only as an internal journal behind a Dungeon-specific versioned run record; it
does not approve the unqualified helper for execution. The outer record must
bind candidate, inputs, tool, CWD, argv, and both stages, while preserving the
original records/streams through protected verifiable references.

Architecture General and the Dungeon owner now agree on timeout semantics.
Each stage needs an explicit finite acceptance deadline; if a child remains
alive at that deadline, record `TIMED_OUT_LIVE` / `INCONCLUSIVE`, keep the next
stage `NOT_STARTED`, and do not terminate or detach the child. Retain its
process handle, concurrent stream drains, reservation, and evidence-root
custody until natural exit. The deadline limits acceptance, not cleanup; an
eventual zero exit does not turn a timed-out stage into PASS. A hard return
deadline would require an approved supervisor to inherit those handles, and no
such supervisor is identified. Numeric Build/Headless deadlines remain
unapproved.

Before either process starts, the caller also needs a custodian-issued root
attestation tied to the RunId and the approved consumer checks, with the same
physical root identity verifiable through capture finalization. Missing,
stale, substituted, or invalid attestation must fail preflight with zero
process starts. The existing capture helper waits without a deadline and does
not verify ACLs or issue this attestation. No exact root verifier, DACL
predicate, or timeout values are established; none are inferred here.

`_Garbage`'s current infrastructure report confirms that
`atlas-tooling-process-result-v1` is usable only as a conditional internal
journal behind a Dungeon-specific versioned adapter. The helper's synthetic
suite is unrun, it has no Dungeon caller integration, and it is not approved or
qualified as an execution dependency. Required adapter coverage includes
success before deadline; a live timeout followed by natural reap without
termination; launch failure; nonzero/missing exit; stream/hash and journal
failure; and missing/substituted/invalid root attestation with zero starts.
These checks remain unrun.

## Blocker, authorization and next action

The test-only f46 candidate has not passed its authorized build or Headless
suite. The approved test vector is recorded above. The reviewed guard is not
wired to an actual Process.Start path. The replacement caller must construct
the exact ordered vector, pass only the guard-returned strings to
`ProcessStartInfo.ArgumentList`, persist mismatches through the approved
protected mechanism before launch, bind executable/environment and input
identities, preserve each native exit and complete stdout/stderr/result, and
never start tests after a failed or unknown required build outcome. The package
is not ready until the timeout and custody preflight contracts are resolved,
the helper/adapter integration passes bounded synthetic checks, and the
integrated exact tip is independently reviewed. Only then request fresh direct
execution authorization. No automatic retry is permitted.

This report contains only handoff-level sanitized facts. The native attempt's
private execution records and previous d69 evidence remain in their existing
custody. The report does not replace either record or authorize a run.

## Dependencies and pending handoffs

- **Owner:** Dungeon Studio Orchestrator, for the future bounded build/test
  attempt after receiving direct authorization.
- **Release:** finish consumer integration/review and package readiness before
  requesting a new direct authorization.
- **Resolved handoff:** the user confirmed the exact full Headless-test vector
  shown above. Remaining handoff: provide the actual caller through an approved
  route or integrate the guard in the owning wrapper, then independently review
  the complete execution package. A handoff does not authorize execution.
- **DUNGEON-CALLER-CONTRACT-20261209:** Dungeon Studio Orchestrator → Release;
  requested action: confirm sequential stage, native result and complete stream
  capture requirements. Disposition: received; requirements recorded above.
- **DUNGEON-CAPTURE-API-20261209:** Release → `_Garbage`; requested action:
  clarify the capture API applicability. Disposition: received. Architecture
  conditionally accepts its result schema only as an internal journal;
  `_Garbage` reports the helper itself remains unqualified and not approved for
  execution. No process or product validation authorized.
- **DUNGEON-RUN-PREFLIGHT-20261209:** Release → Dungeon Studio Orchestrator;
  requested action: identify finite stage limits and the approved protected
  root verifier/attestation. Disposition: timeout semantics received, but
  values and root contract remain unresolved; no new roots created.

## Independent delivery snapshot

These are separate owner-reported tracks checked through their remotely
available current reports on 2026-12-09. They continue independently of the
Dungeon validation caller:

- [Architecture General](https://github.com/TorroisBr/Simulation/blob/codex/status/architecture/docs/operations/agent-status/current.md)
  reports Host V4 / Atlas V3 exact-tip review PASS; executable qualification is
  still unverified.
- [`_Garbage` / infrastructure](https://github.com/TorroisBr/Simulation/blob/codex/status/infrastructure/docs/operations/agent-status/current.md)
  reports the capture helper and Dungeon adapter remain unqualified; its
  internal journal schema is conditionally acceptable, while the deadline
  values and protected-root attestation contract remain unresolved.
- [Core](https://github.com/TorroisBr/Simulation/blob/codex/status/core/docs/operations/agent-status/current.md)
  reports the f46 test-only review PASS and preserves the separate CW-3
  producer evidence; production Host response and paired Atlas qualification
  remain unverified.
- [Atlas](https://github.com/TorroisBr/Simulation/blob/codex/status/atlas/docs/operations/agent-status/current.md)
  records the f46 attempt stopped at argument preflight with zero build/test
  starts and no retry.
- [City Studio](https://github.com/TorroisBr/Simulation/blob/codex/status/city/docs/operations/agent-status/current.md)
  reports its City Studio 1 design successor awaiting exact-tip reviews; no
  implementation or executable validation is authorized in that report.
- [Dungeon Studio](https://github.com/TorroisBr/Simulation/blob/codex/status/dungeon/docs/operations/agent-status/current.md)
  reports the reviewed Dungeon Studio 1 design and a separate partial local
  implementation paused before tests; the latest caller handoff supersedes its
  earlier timeout recommendation with a no-termination, natural-exit policy.
- [Dungeon Studio Architect](https://github.com/TorroisBr/Simulation/blob/codex/status/dungeon-architecture/docs/operations/agent-status/current.md)
  reports design PASS and a separate historical implementation review finding;
  no new review or validation is claimed here.

The registry assigns `codex/status/product` to Simulation Product Architect
and `codex/status/infrastructure` to `_Garbage`. The infrastructure report is
now available and linked above; the product report branch was not present in
the remote branch check, so no report or identity is inferred for it.

