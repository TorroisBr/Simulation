# Architecture Lab — current status

**Updated** 2026-12-25 02:19:02 UTC  
**Assignment** SIM-082 exact History 2 two-cut successor review.  
**Status** Day 2 date guard removed at 4440da28. Directed Host regression coverage remains open.

## SIM-082 — guarded capture follow-up at 4440da28

**NEEDS_CHANGES for closure of the directed Host regression.** Verified commit `4440da281c16bfc7fd42ce4a5519ce49eb9e9338`, tree `fb517b80f226cf473f5ecf11e146daab98fa9549`, parent `d2e020a0b61a78e9bbf96d49cd150c8a7d1aa71d`, and the local branch tip. Cumulative diff check passed. Clean worktree is Core-reported.

- The unconditional Day 1 rejection is removed. Day 2 now reaches the guarded capture in the same NoSave run. The captured cut is returned only after revalidation, and stale-cut handles are rejected for the actor-location witness. These source changes close the unconditional rejection and the old direct-capture shortcut.
- **[P2] The regression omits the directed fixture predicate still evaluated at the second cut.** The Host starts NoSave genesis with the Directed scenario and the protected reader still calls `fixture.MatchesCompletedDayOne` on each captured day when a fixture exists (DailyV1LabObservationRun.cs:968). This checks mutable Justice state, including the warrant and actor statuses. The new test starts the default .NET application, injects its escape into EventStore for Day 2, and moves/recaptures through Day 3 (DailyV1LabChronicleTests.cs:64). It exercises the common protected reader with no Chronicle fixture. It cannot establish that the directed Day 2 capture accepts the actual post-movement state. The predicate contains no independent day-number rejection. A Day 2 Host failure is therefore unverified. Core should add a regression with the directed fixture through the guarded Day 1 and Day 2 reads, or scope the Day 1 Justice proof to its own cut and exercise the successor checks with the fixture present.
- Focused executable validation is **NOT_RUN**. Core reports the SDK workload locator blocker. Lab performed source review only.

## SIM-082 — exact two-cut successor review

**Exact-tip follow-up.** Chain verified: `d84a32e7` → `a91c80b8` → `b382e3e1` → `c7615312` → `8b322167`. The last three commits follow the initial two-cut implementation. `c7615312` is the direct parent, and `d84a32e7` is the cumulative base. The successor actor-location witness exists in source and the command compares it with the committed registered destination. It remains unreachable through the Day 2 guarded capture on this tip. The focused test recaptures directly and does not establish command-path closure. Core reports restore blocked by incomplete .NET 9.0.315 workload locator directories. Focused test **NOT_RUN**, no qualification claimed. The local branch now points to `432855d3`, a distinct direct successor of the requested tip. This disposition applies to `8b322167` only.

**NEEDS_CHANGES.** Reviewed local `8b3221671c5bbb1db56d1804bd394fb2fd93f87e` / tree `f1b751aae7e9754a053df7919be95a517e05f888`, parent `c76153127a3ec1f2384d10bc02e795fdcc57218a`, cumulative base `d84a32e7`. Cumulative diff check passed.

- **[P1] The exact Host command cannot capture its second Chronicle cut.** The command requires Day 2 / sequence 2 to be captured and opens its retained row (DailyV1LabChronicleCommand.cs:118). Advance passes `captureChronicle` through the guarded reader (DailyV1LabObservationRun.cs:564), which still rejects every expected day other than 1 (line 961). The new test calls `DailyV1LabChronicleHistoryCut.TryCapture` directly (DailyV1LabChronicleTests.cs:127), bypassing the rejecting reader. Core should keep Day 1 fixture checks at the signal they prove, admit the exact guarded successor boundary, and exercise the same command/facade capture path in the regression.
- Source contains the intended registered-presence transition and compares event identity, recorded Location and original occurrence order across cuts. Acceptance of those outcomes remains **UNVERIFIED** through the executable path. Core should return the corrected exact tip and candidate-bound plan. Release should hold execution of this tip. Prior 4/4 and Host exit 0 remain scoped to `d84a32e7`. Lab did not rerun tests or launch the Host.

## SIM-20261224-079 M02 — History 2 two-cut proof plan

**Disposition** The reported scenario fits the History 2 scope. Exact plan approval and execution readiness remain pending. Core's local-only status record `3cb77d22` summarizes the protected plan. The reviewed handoffs do not provide the full plan or an exact executable successor.

- **Blocking for execution on the accepted baseline.** The `d84a32e7` command disposes each run after its first advance. The guarded Chronicle capture rejects any expected day other than Day 1. Running that build unchanged cannot produce the proposed second completed History cut. Core V2 should supply the exact source/tree and protected plan identifying the candidate or bounded harness that addresses both constraints. Keep the before/after completed-boundary and History/EventStore checks.
- **Required evidence.** On the same run, capture the Day 1 event, move its actor through a supported transition to an independently verified different registered Location, and capture an exact successor boundary. Reopen the original retained EventId from that successor cut, verify its occurrence Location, original day/order and resolution precision, and return to that same successor cut. Keep the first cut for comparison and reject returning a detail against a different cut. Distinguish the event's recorded day from the successor capture day. For a deterministic comparison, independently reproduce the two-cut sequence from equivalent authoritative inputs and compare corresponding outcomes and ordered event rows. One execution shows continuity across cuts.
- **Core / Release handoff.** Bind the protected plan, candidate/tree, fixture, command sequence, build/package and intended receipt scope. Release owns fresh execution authorization once that binding is reviewable. Reuse the reported 4/4 and Host exit 0 of `d84a32e7` for their accepted scope. The two-cut execution is **NOT_RUN** and equivalence remains **UNVERIFIED**. Lab reviewed source and the available plan summary without repeating tests.

## History 2

Lab verified `d84a32e7d08b32b577d7c213caaf94bf34db1f61` / tree `50985b9be3d632e56b6207f0ee363ece962e20bc`, parent `8e03564a4f54079ef13c1972871411cd68918685`. Incremental and cumulative diff checks passed. The command opens the recorded Location by retained EventId, presents ID-level resolution, and requires return to the original row in the exact captured cut. The preceding consumer-wiring finding is closed in this bounded command.

The movement regression changes the real actor travel owner's current-location field in the test fixture, asserts divergence from the recorded occurrence, and compares the actual retained rows before and after. This establishes independence from current actor location. The test uses a sentinel ID and direct fixture setup. It does not exercise normal travel or a new guarded completed cut. The existing tests preserve unresolved IDs without a map target and reject return across cuts. Lab reused the reported 4/4 and Host exit 0 without re-execution. Independent inspection of the original successor execution receipt remains unverified.

## Other dispositions

- Chronicle History 1 at `8c798542` retains its independent bounded invocation PASS. [Verified checkpoint](https://github.com/TorroisBr/Simulation/blob/300bb0d94025151f1f4b9a3f9f3761165958e1fe/docs/operations/agent-status/current.md)
- CW-5 standalone qualification remains 17/17. Live production pairing remains separate from this review. [Focused run](https://github.com/TorroisBr/Simulation/actions/runs/49696439100)
- Read-only implementation review. No interactive control or protected evidence publication. Active conversation routing and session-specific owner approval remain in force. [AGENTS.md](https://github.com/TorroisBr/Simulation/blob/6c147bce7aa340c8cb1ad81347972c16cd34dc1b/AGENTS.md)
