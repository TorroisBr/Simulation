# Simulation — repository working rules

This repository implements a persistent-world simulation. Do not infer permission to begin a phase or promote a candidate merely because its roadmap entry exists.

## Read the current authorities

Before architecture, technical design, implementation, or promotion work, read the current `docs/SIMULATION_ARCHITECTURE.md` from the target checkout. Read the relevant `docs/ROADMAP.md`, `docs/phases/PHASE*_BRIEF.md`, and `docs/PHASE*_STATE.md`; inspect current code/tests when the task depends on implemented behavior. Historical State text can describe an earlier “next” task: use the latest formal closure/promotion record and actual canonical code for delivered status.

- Architecture defines long-lived domain meaning and invariants.
- Roadmap and Briefs define approved planning scope and dependencies, subordinate to architecture.
- Phase States record factual canonical delivery, validation, limitations, and closure.
- Code/tests show what is actually implemented; a future architectural direction is not an existing capability.
- This file defines repository operations. Skills define repeatable workflows, not domain truth.

## Engineering knowledge index

Use [`docs/engineering/README.md`](docs/engineering/README.md) to find the current cross-cutting runbooks and component owners. It is a navigation summary, not a new authority; follow the linked architecture, State, code, tests, contracts, and owner-repository guidance. For Windows launch/environment failures or worktree and temporary-path setup, consult the `windows-environment-health` skill, start with read-only checks, and distinguish PATH from the full process environment. Set `DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false` in the launching process before the first SDK command of every isolated .NET validation. Keep overrides process-scoped; never change persistent PATH without explicit user authorization.

## Persistent operational status reports

At assignment start, inspect the applicable incoming handoff and current owner
report listed in [`AGENT_STATUS_REPORTING.md`](docs/operations/AGENT_STATUS_REPORTING.md).
Maintain the role's predictable `codex/status/<role>` report branch and update
its current-status document at meaningful checkpoints. Publish only sanitized
operational summaries; reports do not replace authoritative State, reviews,
contracts, or private evidence. A status update never grants execution or
promotion authorization.

If these disagree materially, report the mismatch. Do not silently choose a new semantic answer. Phase-specific historical instructions in older States do not govern unrelated future phases.
Existing `.codex/agents/phase5_*` and `phase6_*` roles remain scoped to those historical phases; do not reuse them as phase-neutral workers by name.

## Separate design from implementation

Architectural readiness does not imply implementation readiness. A checkpoint may require bounded technical design and review before an implementation worker starts. Technical design may choose ownership, interfaces, migration, tests, and integration sequence within accepted semantics. An unresolved semantic or product choice blocks the affected track; independent safe work may continue.

Do not implement a roadmap item, start an orchestration run, or change `docs/SIMULATION_ARCHITECTURE.md` merely because related documentation is being edited. Architecture changes need explicit human/Architecture Lab approval. Product-intent decisions belong to the user.

## Before a work wave

1. Verify the named canonical branch, local/remote HEAD, expected baseline, and worktree status. Stop on unexpected advancement until its impact is classified.
2. Reconstruct checkpoint readiness from current architecture, roadmap, Briefs, States, and canonical code; distinguish a closed contract from a promoted capability.
3. Classify work as `MUST WAIT`, `PARALLEL WITH ISOLATION`, or `PARALLEL SAFE`, considering semantic and Git/file conflicts.
4. Give each worker a bounded objective, closure criterion, baseline SHA, relevant context, dependency evidence, exclusion list, and owned hotspots.
5. Use isolated branches/worktrees for concurrent writers. Never have two writers modify the same checkout or own the same semantic hotspot without an agreed boundary.

Typical hotspots include `SimulationRuntime`, `AdvanceDay`, spatial/travel and Knowledge authorities, diagnostics, command capture, persistence composition, and shared domain stores. Prefer explicit integration order to a general lock framework. Read-only exploration/review can be parallel when useful.

## Agent and model economy

Follow the established Luna-first, cost-effective agent policy: use Luna for ordinary exploration, implementation, testing, and review; prefer more focused Luna attempts or safe parallelism before escalating to Sol for a concrete difficult ambiguity. Terra is exceptional where available. Task size alone is not a reason to escalate. Keep independent review independent.

## Candidates, review, and validation

Worker completion is not a validated candidate; a validated candidate is not canonical. Review the full candidate diff against its actual base, including architecture, mutation authority, stale-state handling, atomicity, determinism, replay/fork sensitivity, scope, and shared hotspots. A worker does not approve its own work. Green tests alone do not approve a change.

Run focused tests during implementation, affected regressions at checkpoint/integration, and the promotion gate appropriate to risk and the current Brief/State. A change to daily-loop or long-horizon causal behavior requires corresponding long-run validation. Run `git diff --check`. Diagnose failed tests rather than treating every failure as a product decision. Documentation-only changes do not need Unity tests unless they unexpectedly affect executable content.

## Standing Git authority

Within the active user objective and runtime permissions, the Master Orchestrator may autonomously inspect/fetch refs; create, update, and switch isolated branches/worktrees; commit and push candidate, design, review, validation, and State evidence; refresh candidates against newer canonical tips; and merge, rebase, or cherry-pick isolated candidates after dependency and semantic review. Resolve ordinary conflicts when repository evidence makes the correct resolution unambiguous. Remove disposable local worktrees or temporary branches only after confirming their work is pushed or saved in a recoverable snapshot. Do not ask for conversational confirmation for these routine mechanics.

This Git authority alone does not grant canonical or formal Phase-closure approval or authorize architecture/product decisions. Routine bounded numbered-phase promotions are separately authorized without another human approval only when every `AUTONOMOUS_BOUNDED_PROMOTION` condition in `docs/EXECUTION_MODEL.md` passes. Formal Phase closure and the other listed human gates remain separate. Never force-push, rewrite shared history, delete a remote branch with unintegrated work, discard unrelated user changes, or reset/clean work that is not explicitly disposable. Prefer additive commits and durable evidence. If the runtime requires sandbox approval, request only the minimum technical permission and continue.

For concurrent branches, establish their common base, inspect both diffs and semantic overlap, select integration order, and rerun affected validation after integration. Do not discard either branch silently.

## Promotion and closure

Routine bounded checkpoint promotion is autonomous when every condition in the `AUTONOMOUS_BOUNDED_PROMOTION` section of `docs/EXECUTION_MODEL.md` passes. Immediately before promotion, refresh remote refs and verify clean fast-forward ancestry, unchanged reviewed code tree, exact-tip review and validation evidence, current-canonical compatibility, accurate State, and safe non-destructive integration. If a condition fails or remains uncertain, resolve it or stop at the specific genuine gate; do not request routine promotion approval. Never force-push, rewrite shared history, delete tags/main, merge or modify main, or discard user changes. Preserve blocked/stale candidate work for diagnosis or recovery.

After each bounded promotion, record the final SHA and evidence in the owning Phase State, push the intended canonical branch, verify local/remote synchronization, and recompute readiness. Formal Phase closure is separate and remains a human gate after a complete audit of its objective, required promoted checkpoints, regressions, known limitations, and deferred consumers; a state-only closure commit may be appropriate.

## Workflow skills

These files are reusable procedures, not new architecture or authorization. Read the relevant skill when starting the matching workflow:

- Approved implementation-ready checkpoint: `.agents/skills/phase-checkpoint-implementation/SKILL.md`; then use `.agents/skills/candidate-review/SKILL.md` for independent exact-tip review.
- Candidate ready for canonical consideration: `.agents/skills/canonical-promotion/SKILL.md`; perform the refreshed preflight, promote autonomously when every bounded-promotion condition passes, then update State and rebuild the DAG. Surface only a genuine unresolved gate.
- All mandatory checkpoints canonical: `.agents/skills/phase-closure/SKILL.md`; prepare the independently reviewed closure candidate and stop at its formal gate.
- Architecture, Roadmap, State, or canonical baseline changed: `.agents/skills/dependency-refresh/SKILL.md`; compare completed and in-flight work before scheduling. Use `.agents/skills/architecture-blocker-report/SKILL.md` for a genuine unresolved decision.
- A run or task was interrupted: `.agents/skills/interrupted-run-recovery/SKILL.md`, followed by dependency refresh.
- An implementation-ready checkpoint still lacks a technical boundary: `.agents/skills/checkpoint-technical-design/SKILL.md`.

Routine read/search, Git, and relevant Unity validation operations may be performed within the active task and permission policy. If the sandbox requires technical approval, request the minimum permission. No operational rule here overrides a user's explicit read-only or narrower scope.

For Windows GitHub HTTPS authentication with multiple saved accounts, follow `docs/operations/GIT_AUTHENTICATION_WINDOWS.md`. Never inspect or print credential values.

## Windows validation environment health

For Windows process-launch or resource issues, read the reusable windows-environment-health skill under $HOME/.agents/skills when available and follow docs/operations/VALIDATION_ENVIRONMENT_HEALTH.md. Treat PATH as one hypothesis; keep raw environment values private.

Every isolated .NET validation must set DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false in its launching PowerShell process before the first SDK command. Until that rule is integrated into an official wrapper, the caller must set and restore it in process scope. Capture sanitized environment preflight and postflight only at validation boundaries; do not scan every ordinary command or use Codex hooks as the enforcement boundary.

Keep environment findings separate from tool launch, build/restore, product test, and reporting-wrapper outcomes. Never change persistent PATH/environment values, delete caches/temp data, or stop unrelated processes as automatic remediation. Persistent changes require explicit authorization, exact backup, reviewed reversible steps, and unchanged-baseline checks.

During preparation, inspect PowerShell scripts passively with text search or static parsing; never dot-source or invoke a runner/harness merely to inspect its declarations or determine its behavior. Dot-sourcing executes top-level statements. Before requesting authorization for a live run, fix and present the exact executable, argument vector, working directory, process environment, inputs, and output paths. Record setup/preflight failure separately from runner invocation and target-process launch, exit result, product outcome, and evidence/reporting outcome; use `notAttempted` for stages not reached. A `ValidateOnly` mode is still an invocation and qualifies as non-launching only when its contract and result prove zero target-process starts. New scratch and evidence directories must be unique and empty, then pass the actual consumer's ACL checks before launch. Do not infer their safety from a parent directory's ACL or presumed inheritance.

## Simulation storage defaults

The preferred development clone is `E:\GitHub\GeneralSimulation\MainSimulation`. The root checkout has its own user-owned branch, edits, and untracked files; preserve them. Create new Simulation linked worktrees only below its `.worktrees` directory using Git worktree commands from that E: clone. Do not create new Simulation clones, worktrees, Unity validation projects, build outputs, or project temporary files on C:. The repository `.codex/config.toml` currently configures agent concurrency only; it has no supported worktree-root setting, so follow this explicit path policy.

For a worktree under E:, keep process-local temporary and .NET cache state on E:. Set these in the PowerShell process that launches the official runner; do not change machine-wide environment variables. Deep linked worktree paths can exceed Windows' legacy path limit when test names, XML files, or logs are appended, so use a unique short run directory directly on E: rather than nesting TEMP or validation evidence below the worktree:

```powershell
$repoRoot = (Resolve-Path .).Path
$allowedRoot = 'E:\GitHub\GeneralSimulation\MainSimulation'
if ($repoRoot -ne $allowedRoot -and -not $repoRoot.StartsWith($allowedRoot + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Use an E: Simulation worktree.' }
$runId = [guid]::NewGuid().ToString('N')
$runRoot = "E:\t\$runId"
$tmp = Join-Path $runRoot 'tmp'
$evidenceRoot = "E:\ev\$runId"
New-Item -ItemType Directory -Force -Path $tmp, (Join-Path $runRoot 'dotnet-home'), (Join-Path $runRoot 'nuget-packages'), $evidenceRoot | Out-Null
$env:TEMP = $tmp
$env:TMP = $tmp
$env:DOTNET_CLI_HOME = Join-Path $runRoot 'dotnet-home'
$env:NUGET_PACKAGES = Join-Path $runRoot 'nuget-packages'
```

Keep .NET `bin`/`obj` outputs and each Unity `Library` cache inside its E: worktree. Use a separate Unity worktree and Library per concurrent validation run. Pass the unique short `$evidenceRoot` to the supported runners (`-EvidenceRoot $evidenceRoot`); `Tools/CoreValidation/Invoke-CoreValidation.ps1` and `Tools/UnityValidation/Invoke-UnityValidationWithEvidence.ps1` create and verify the required owner-only evidence ACLs. Before a run, account for the full generated XML, log, and test temporary-file names and keep resulting paths comfortably below 260 characters (preferably at most 240); shorten the E: run roots further if needed. Do not change Windows long-path settings, relocate SDKs or Unity installations, or change machine-wide caches. Keep run directories isolated; do not share a mutable TEMP directory or Unity Library concurrently.

Existing C: checkouts, worktrees, private evidence, and user changes remain preservation-only until a complete destination copy is verified for Git identity, file hashes, ignored/untracked data, and ACL boundaries. Never relax ACLs or guess mappings for unresolved security principals. If ACL-safe migration is unavailable, retain the source and report the exact blocker. The current E: root checkout is not a migration target; use a new child worktree.

The lifecycle and dependency vocabulary is in `docs/EXECUTION_MODEL.md`; it does not grant permission to execute the roadmap.

## Native acceptance delivery

Every native acceptance package must include a Brazilian Portuguese `LEIA-ME.txt` at the package root. Record the exact candidate commit and build/workflow identity, changes and limitations, executable and writable fixture locations, and applicable run and artifact links. Give numbered manual steps using actual UI labels, explicit values and observable expected results. Distinguish mandatory and optional checks. Include Save/reopen verification where applicable, safe fixture reset and a PASS/FAIL template.

Verify executable and fixture existence, identities and write access before delivering the guide. Preserve original fixtures and evidence. Use the approved protected local route when public disclosure is not authorized. Documentation-only guide updates can reuse accepted executable evidence without repeating builds or tests. Native owner acceptance remains separate from automated validation.

## Registered conversation routing

Use registered active conversation IDs for all assignments and direct agent communications; never fall back to names or send to superseded IDs. Architecture General V2, Orchestrate Simulation V2 and _Garbage replace their legacy counterparts. If a registered recipient is unavailable, record the actionable handoff for Dispatcher rather than sending to a legacy conversation.

## Interactive computer control

Before any interactive computer control, explain the application, intended actions and estimated duration, then obtain explicit affirmative owner permission for that specific session. Wait for approval. This includes Computer Use, mouse or keyboard simulation, desktop or window automation, interactive browser automation, native interactive test launches, focus changes, screenshots and screen inspection. Silence, prior approvals, Release authorization and general development autonomy do not count. Apply this rule to direct communications and assignments. Authorized non-interactive builds, Git, headless tests and isolated CI may continue.

## Remote status synchronization

After each completed checkpoint, publish the corresponding sanitized status update to the designated remote status branch and verify the remote content. Explicitly report local-only commits as unpublished and explain the blocker. Preserve protected evidence and unrelated user changes.
