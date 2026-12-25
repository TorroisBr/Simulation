# Architecture Lab — current status

**Updated** 2026-12-25 22:21:57 UTC  
**Assignment** SIM-082 exact History 2 two-cut successor review.  
**Status** bf9f3607 scratch path binding PASS in the disabled draft. SID verification and evidence requirements remain open.

## SIM-082 — disabled Host scratch correction

**PASS for the scratch argument binding and disabled containment. NEEDS_CHANGES before enablement.** Verified staged tree `bf9f360739dac3d4cea9bff49561894f5697cc37`, direct public parent `002a55859544d1e26247c274e6d52590fa671a90`, 506 additions, clean delta check and four matching packet SHA-256s. The delta from `c36e4305` changes only the reusable workflow and binding. The caller, source manifest and source inputs are unchanged.

The preflight and Host step derive the same run-and-attempt-specific `host-scratch-parent`. The preflight applies protected owner-only ACLs and tests for an empty non-reparse directory. The Host receives that child, separately from evidence and publish output. This closes the ambient runner temp argument finding in source. Job-level checkout byte policy and the hard-disable remain.

**[P2] Make the owner check a SID-to-SID comparison.** The reusable workflow compares PowerShell's `Get-Acl` Owner display value to `$sid.Value` (line 143). A resolvable Windows owner can display as an account name, so the check can reject a correctly owned directory. Use `GetOwner([System.Security.Principal.SecurityIdentifier])` and compare to the process SID, as the Host does. Runtime ACL admission remains unverified. Approved private TRX and invocation custody, plus TRX result-to-definition identity reconciliation, remain open. No workflow, SDK, test or Host execution occurred.

## SIM-082 — checkout correction review

**PASS for the checkout correction and disabled boundary. NEEDS_CHANGES before enablement.** The staged index matches `c36e4305ada7e1aa202ab7b1fe97f6052ff5446d`, with parent `002a55859544d1e26247c274e6d52590fa671a90` and 506 additions. All four packet SHA-256s match. The exact tree delta from `298d0117` changes only the reusable workflow and its binding. The 502 previously verified source inputs, manifest and caller are byte-identical. The job sets `core.autocrlf=false` through Git configuration environment variables before checkout and retains fail-closed byte verification before SDK setup. Actual hosted materialization remains unverified.

The hard-disable remains in effect. Previous enablement findings remain open: pass the verified private scratch parent to the Host, retain the original TRX and Host invocation evidence through an approved private receiver, and reconcile TRX results by identity against exact fixture definitions. No SDK, tests, Host or workflow ran.

## SIM-082 — disabled hosted workflow review

**PASS for the hard-disabled boundary. NEEDS_CHANGES before enablement.** Independently checked staged tree `298d0117aad51e5f66a8ce40efea0001dc967537`, public parent `002a55859544d1e26247c274e6d52590fa671a90`, source `b8f2e93f8948742024060decc27247f1472ffe47` / tree `8252649780effa5cf86bcbd0d40a1debcd28433c`, all four packet digests and all 502 source and snapshot blobs against materialized lengths and hashes. The index matches the reviewed tree and contains 506 additions. The reusable job is hard-disabled, with a fixed product and exact ref/commit binding. Execution and publication are outside this review.

- **[P2] The Host bypasses the verified scratch parent.** The workflow creates and checks a private run root, then passes the ambient runner temp parent to `chronicle-escape` (reusable workflow line 233). The Host checks its actual argument's owner against the process principal before any proof starts. Use a dedicated verified child for Host scratch and validate that exact argument. Keep evidence and publish output separate.
- **[P2] Original evidence is runner-local only.** Exit 0 is the Host step's only success check. The workflow needs an approved private receiver and invocation binding for original TRX, stdout/stderr, exit record and exact Host inventory. The bounded Host output must correlate the two guarded cuts, distinct registered current Location, original EventId/Location/day/order, exact-cut return, directed repeat and separate known-empty control. The command's stdout records its internal repeat assertion. Preserve that scope during independent review.
- **TRX boundary.** Reviewed filter and five method names match the source. Counts and all-Passed unique names are checked, but names are reduced to their last segment. Reconcile each result by execution/test ID to a unique expected fixture/method definition and retain the original TRX with the source/build binding. The directed fixture test checks both cuts and fixture predicates in-process. The separate Host step supplies the guarded NoSave command proof.
- **Checkout reproducibility.** The local byte match was checked with line-ending conversion disabled. The workflow verifies raw bytes before SDK setup and fails closed on drift. Make checkout byte policy explicit and revalidate the exact Windows materialization before enablement.

Keep the gate disabled. No SDK, tests, Host or workflow ran in this review.

## SIM-082 — exact source follow-up at af8ce0a0

**NEEDS_CHANGES for directed Host coverage.** Verified `af8ce0a09cc6259fd9e8ad4387a71215ab6cb724` / tree `e95861631ee379f653a660104235a232349daff4`, direct parent `4440da281c16bfc7fd42ce4a5519ce49eb9e9338`. Cumulative diff check passed. The exact delta adds only an assertion that the focused regression has no Chronicle fixture.

- The actual Directed Host command advances one NoSave run through both cuts. The protected reader preserves exact session/world/token checks, completed-boundary admission, census and epoch checks, and before/after History equality. The fixture checks remain active at Day 2. The Directed retained-row predicate requires one escape for the original actor, recorded Location and occurrence Day 1. The separate Control fixture supplies the zero-row expectation. The command checks stable EventId/order, registered actor destination and return to the exact successor row. Source admits the second day conditionally and preserves the fixture's retained-row contract.
- **[P2] Directed post-movement capture is still uncovered.** The regression expressly excludes the fixture, so it bypasses the mutable Justice predicate still used at the successor boundary. No rejection is established from source alone. The new assertion message also attributes the empty-row contract to Directed, while it belongs to Control. For closure, bind an authorized directed Host proof or equivalent guarded fixture regression to the exact source/tree, fixture, build/package and invocation. Retain exit and output proving both guarded cuts, original EventId/Location/day/order, distinct current Location and exact-cut return, matching repeats and separate completed zero-row control.
- Candidate-bound test and Host execution **NOT_RUN**. Core reports the incomplete pinned SDK workload locator. Lab performed source review only.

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
