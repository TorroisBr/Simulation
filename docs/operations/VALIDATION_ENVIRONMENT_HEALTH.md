# Validation environment health

## Purpose and boundary

This repository guide applies the general Windows environment-health procedure to Simulation development and validation. It is a short project reference, not a duplicate PATH-repair manual. For a Windows process-launch or environment-growth investigation, first read the reusable skill at $HOME/.agents/skills/windows-environment-health/SKILL.md when available, then use its read-only diagnostics.

The skill treats PATH as one possible contributor, not proof of cause. User-supplied PATH measurements and the absence of a recurrence in a later run are observations; they do not establish that PATH caused an earlier launch failure.

## Default launch rules

- Every isolated .NET validation sets DOTNET_ADD_GLOBAL_TOOLS_TO_PATH=false in the launching PowerShell process before its first SDK command. Use Set-SimulationDotNetValidationEnvironment from Tools/ValidationEnvironment/ValidationEnvironment.psm1; save the prior process value and restore it in finally. Never write this setting to User or Machine scope.
- Keep TEMP, TMP, DOTNET_CLI_HOME, NuGet package/cache variables, and any tool-specific overrides process-scoped and inside the approved run/worktree locations. Follow the cache lifecycle lease and offline-retention policy where applicable.
- Capture one sanitized preflight and one postflight at an official validation boundary. Do not run the process-tree or run-temp scan for every shell/tool call. Use the same PowerShell runspace for both snapshots and their comparison.
- Do not print, persist, or publish raw PATH entries, full environment values, command lines, credentials, or local evidence locations. The helper keeps path/environment fingerprints only in runspace memory; its returned summary contains counts, lengths, statuses, and deltas.
- The helper is read-only except for the process-scoped .NET setting function. It never edits registry values, cleans temporary files, changes ACLs, or stops processes. A telemetry failure is reported as unavailable; it is not evidence that no process exists.
- Thresholds are configurable. PATH bands (20,000/25,000/30,000 characters) are preventive heuristics from the general skill, not OS-wide limits. The 8 GiB storage floor is an operational stop condition. Memory and run-temp thresholds are warnings unless a reviewed runner contract makes them a stop condition.

The current Core and Unity wrappers have not yet been wired to this helper. The Core final validation window was active when this candidate was prepared, so wrapper changes are deferred. Until a separately reviewed integration lands, the caller must set the process-scoped .NET variable before directly invoking Core/Lab validation. Do not claim wrapper-level enforcement from this candidate alone.

## SDK identity, reuse, and recovery

A repository `global.json` selects an SDK version; it does not identify or prove
the integrity of the `dotnet.exe` installation that supplies it. Before reusing
an SDK, the infrastructure owner must approve an identity record containing
the executable root and `dotnet.exe` identity, pinned SDK version, executable
SHA-256 and trusted package/signature provenance where available. Keep local
roots and hashes in protected records, not public summaries. Record the actual
selected SDK, MSBuild version, SDK host/runtime, and application runtime/TFM/RID
separately; the SDK's host runtime is not the application's runtime.

Before another component owner reuses a validated isolated SDK, make its
reusable handoff available through the approved protected custody route. The
handoff must identify the exact executable and architecture, SDK version and
trusted archive/signature verification, selected `global.json` and working
directory, MSBuild and runtime inventory, workload/locator checks, and the
process-scoped environment requirements. It must also name the exact project
and typed invocation settings used to verify selection and evaluation. Keep
absolute locators, hashes, ACL details, and only allowlisted process-scoped SDK
settings needed to reproduce selection in the protected manifest. Never put
raw PATH, full environment dumps, or credentials in the handoff. Verify source
protection and source-owner access at the original location. For an approved
transfer, verify destination protection and intended consumer access
separately; the consumer needs access to the original only when reusing it
directly there. A protected installation directory alone does not make its
identity record available to another owner.

Use the approved absolute executable path from the target repository's working
directory so its `global.json` applies; do not resolve an arbitrary `dotnet`
from PATH. Verify the executable hash and SDK tree against the owner-approved
installation manifest or trusted distribution archive provenance (and its
signature where available). Check that the selected SDK root contains the
expected SDK and workload locator files for that release. The executable hash,
tree/file checks, and trusted provenance establish installation integrity;
presence of `dotnet.exe` or a version string does not.

Then use `dotnet --version`, `dotnet --info`, `dotnet --list-sdks`,
`dotnet --list-runtimes`, and `dotnet msbuild -version` from that working
directory to confirm SDK selection, installed SDK/runtime inventory, and
MSBuild version against the project pin and intended operation. These probes
do not prove SDK-tree integrity or identify the runtime actually used by an
application; record application runtime from its own process/package evidence.

Determine whether `MSBuildSDKsPath` is unset and resolved by the selected SDK,
or is supplied through process environment, command arguments, a response file,
or another approved build property. Record the source category and the bound
SDK root in private run metadata without publishing their values. Reject an
unexpected override or one that points to an incomplete or different SDK tree;
do not infer its source from a restore error or silently inherit it.

Treat installation verification, dependency restore, and product validation as
separate gates. SDK CLI probes establish SDK selection and inventory only;
trusted provenance and manifest/file checks establish
installation integrity. A locked restore establishes only the dependency-graph
result for its recorded root and settings. Product validation requires its own
applicable build/test or application evidence. Do not claim one gate from
another.

If the approved executable is missing, mismatched, or incomplete, stop before
restore. Ask the infrastructure owner to repair or provision the approved
reusable root from its trusted distribution source, record the new executable
identity, and repeat the installation checks before any restore or product
validation. Do not copy an SDK tree from an arbitrary worktree, patch an
incomplete SDK in place, change persistent PATH, or point `MSBuildSDKsPath` at
an unverified root.

If an environment was used but its exact executable identity record cannot be
retrieved by a dependent owner, record the SDK version and successful gates
only as scoped to the evidence that actually retained them. Mark executable
identity and cross-owner reuse as unavailable/unverified for that consumer;
record MSBuild, runtime, signature, and workload facts only when directly
captured. This is a handoff/evidence gap, not proof that the originating
installation was invalid. Preserve existing run results, do not infer missing
identity from a version string or historical run, and request a new
owner-approved protected handoff before dependent reuse. Do not search
unapproved locations or reconstruct the private manifest.

## Safe preparation and live-run boundary

- Treat a PowerShell script as executable code. For passive inspection, read/search its text or use a static parser; never dot-source or invoke a runner or harness merely to inspect declarations or learn its behavior. Dot-sourcing executes top-level statements and can launch a child process.
- Keep preparation and execution outcomes separate. Record setup/preflight failures as `notAttempted` when the runner was not invoked. Distinguish the runner invocation from any target/product child-process start. If a child did launch and then rejected its scratch/evidence setup, record that launch and initialization failure separately; it is not automatically a product result. Preserve native exit status and stdout/stderr where available, and distinguish later product and evidence/reporting outcomes.
- A harness `ValidateOnly` or dry-run mode is an explicit invocation, not passive inspection. Use it as no-launch evidence only when its contract guarantees no target/product process and the result records zero starts (for example, `HostStartAttempts=0`); bind any claimed unchanged input or publication state to the check. A passing `ValidateOnly` check is not a live-run result and does not authorize one.
- Before requesting authorization for a live run, freeze the exact executable and ordered argument vector, working directory, process-scoped environment, input identities, scratch path, and evidence destination. Present the exact invocation, not a mutable command template. Prefer an explicit argument-list API where available. If any invocation value changes after authorization, stop and obtain authorization for the revised invocation.
- Before launch, require each new scratch and evidence directory to be unique, absent before creation, and empty after creation. Check each path against the actual consumer's preflight/verifier; do not infer its ACL from a parent or presumed inheritance. For evidence handled by `UnityValidationEvidence`, `Set-ProtectedEvidenceDirectory` currently requires a fixed local drive when creating/protecting the directory. `Test-ProtectedEvidenceDirectory` verifies Windows, existence, non-reparse status, protected DACL/no inheritance, current-account ownership, and exactly one Allow FullControl rule for that account; its PASS does not establish local-volume placement. Check any location policy separately. Other consumers may impose different predicates; use their checker and stop if it cannot be satisfied.
- Treat directory preparation and verification as a prerequisite, not as evidence that a live process ran. Do not dot-source as a shortcut for ACL setup, do not relax ACLs to make a run proceed, and do not report a clean validation when preparation prevented the intended process from starting.

## Preflight and postflight API

The module returns sanitized facts. It never returns PATH entries, registry path contents, environment values, executable paths, or CIM command lines.

`RequiredCommands` accepts simple executable names only (for example `git` or `dotnet`); path-like values are rejected with a generic error before they can become summary keys. Comparison output separates `pathAndOwnershipStatus` from process-environment, run-temp, and storage-resource deltas, so a clean PATH/owned-child status is not an overall clean-run claim.

    Import-Module .\Tools\ValidationEnvironment\ValidationEnvironment.psm1 -Force

    $previousDotnetSetting = Set-SimulationDotNetValidationEnvironment
    try {
        # Create/verify the run-scoped TEMP/TMP and protected evidence directory first.
        $before = Get-SimulationValidationEnvironmentSnapshot -RunTempRoot $env:TEMP -ExpectedTempRoot $env:TEMP -MeasureRunTemp -IncludeProcessTree -RequiredCommands @('git', 'pwsh', 'dotnet')
        $null = Assert-SimulationValidationPreflight -Snapshot $before -RequiredCommands @('git', 'pwsh', 'dotnet') -RequireDotNet

        # Invoke the already-approved official runner here. Do not weaken its gates.

        $after = Get-SimulationValidationEnvironmentSnapshot -RunTempRoot $env:TEMP -ExpectedTempRoot $env:TEMP -MeasureRunTemp -IncludeProcessTree -RequiredCommands @('git', 'pwsh', 'dotnet')
        $delta = Compare-SimulationValidationEnvironmentSnapshots -BeforeSnapshot $before -AfterSnapshot $after

        [ordered]@{ preflight = $before; postflight = $after; comparison = $delta } | ConvertTo-Json -Depth 8
    }
    finally {
        Restore-SimulationDotNetValidationEnvironment -PreviousValue $previousDotnetSetting
    }

Keep both snapshots in the same runspace. Returned snapshots contain only sanitized summary fields; the helper retains comparison fingerprints and process identities in memory, keyed by opaque IDs.

The preflight assertion fails closed unless TEMP, TMP, and the measured run-temp root resolve to the same existing directory and the bounded run-temp scan completes. A missing, unmeasured, partial, or reparse-point temp root blocks validation before the first tool command. If the process exits before postflight, preserve the run evidence and report postflight as unavailable; do not synthesize a clean result.

For disk checks, pass StoragePaths with safe labels when TEMP, worktree output, and protected evidence are on different volumes; the report contains only each label and free-space value, not its path. The comparison reports per-label free-space deltas.

The process-tree check uses process ID plus creation time to compare descendants of the validation launcher and never terminates them. Its scope is limited to descendants visible at the two snapshots. If CIM process visibility is unavailable, report that limitation. The run-temp scan is limited to the exact run-specific directory supplied by the caller; it skips reparse points and reports a partial result on access errors. It does not scan the global TEMP folder, NuGet caches, worktrees, or Unity Libraries.

## Focused helper check

Run the deterministic checks from the repository root:

    pwsh -NoProfile -File .\Tools\ValidationEnvironment\tests\Invoke-ValidationEnvironmentHealthTests.ps1

The checks use synthetic facts and the existing test directory as their bounded temp-scan sample. They do not invoke .NET, Unity, restore, build, or product tests; they briefly change only their own PowerShell process environment and restore it.

## Safe integration points

After the active Core final validation and its evidence review are complete, a separate exact-tip integration can:

1. In Core and Lab launchers, set the process-scoped .NET variable after cache ownership/environment setup and before the first SDK command (including dotnet --version). Capture the preflight in the same protected run record, then capture postflight after synchronous child work and evidence verification.
2. In the Unity launcher, capture environment/resource/process observations around the existing owned Unity process. Reuse its existing process identity and cleanup behavior; do not add broad process killing or change Unity gates.
3. Record environment status separately from restore/build/test outcomes. A missing tool, low-space preflight, launch failure, product test failure, and evidence/reporting failure are different facts.
4. Leave lifecycle cache ownership, leases, locked restore, offline retention, and evidence ACLs as their existing authorities. This helper does not replace or extend those contracts.

A preflight below the configured storage floor or with a required tool unresolved should stop before launching a validation. A PATH warning, low-memory warning, or unavailable process query should be recorded for review; none may silently edit the environment or change the accepted product gates.

## Failure classification and recovery

Use separate result labels:

| Observation | Classification | Response |
| --- | --- | --- |
| Required tool missing, storage below floor, wrong process-scoped .NET setting, or invalid isolated TEMP/TMP | Environment preflight | Do not start validation. Preserve the sanitized report and resolve the exact setup issue. |
| Process cannot start or exits before the runner reports a tool result | Tool launch | Preserve stdout/stderr, native exit status, and available process identity. Do not label it a product regression. |
| Restore/build/test process starts and returns a failure | Tool/build or product result | Inspect its own diagnostics. A failed test is a product result; a failed host/MSBuild launch is not automatically one. |
| Tool exits successfully but the wrapper cannot parse/verify its report, hashes, or evidence | Reporting wrapper/evidence | Preserve original outputs and wrapper error. Do not rewrite originals or convert this to a product pass. |
| Process PATH/registry PATH changes, inherited user PATH loss, unexpected run-temp growth, or surviving visible child descendants | Postflight environment drift | Preserve evidence and report observed deltas. Attribute only processes proven by PID/start identity. Do not stop unrelated processes. |

For PATH problems, follow the general skill's backup, exact preview, unchanged-baseline, explicit-confirmation, and reversible restore procedure. This repository guide does not authorize persistent PATH remediation. For disk pressure, stop before the next heavy run when below the configured floor; preserve cache/evidence state and coordinate with its owner. Do not delete caches, worktrees, or temp artifacts as an automatic response. When process visibility is incomplete, report unknown ownership and leave processes untouched.

## Codex hooks

Codex hooks are a supported optional mechanism in current Codex. Official documentation lists project hooks under `.codex/hooks.json` for trusted projects, plus user/system hook sources and events such as `SessionStart`, `PreToolUse`, and `PostToolUse`. `PreToolUse` and `PostToolUse` cover shell commands, unified exec, `apply_patch`, MCP calls, and most local function tools; hosted tools are outside that path, and some specialized tool paths can opt out. Hook commands require a trusted/reviewed definition and must exist in the execution environment. A lightweight `SessionStart` hook could remind an agent to read this policy; a `PreToolUse` hook could provide an advisory check for selected tools.

Hooks are not the enforcement boundary for validation: some specialized tool paths can opt out, and running a process scan for every tool call is unnecessary. The official runners remain the durable boundary. The current repository `.codex/config.toml` enables agent concurrency only; this candidate does not add hook configuration. The process remains complete and useful without hooks.

Reference: https://developers.openai.com/codex/hooks.
