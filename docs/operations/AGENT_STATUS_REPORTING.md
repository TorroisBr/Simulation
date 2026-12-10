# Persistent agent status reporting

## Purpose and authority

This convention gives each accountable role one remotely readable current
report so the product owner does not need to relay routine agent replies between
chats. It is an operational index, not a new project system or source of
technical authority. Architecture, Phase State, exact-tip reviews, validation
evidence, and explicit user authorization remain authoritative for their own
claims.

## Branch and document registry

Each role owns one sanitized documentation-only report branch. The current
document path is always `docs/operations/agent-status/current.md`; the Release
branch also owns this registry. Use a published, sanitized documentation base
and never include private implementation history in a public report branch.
Update the same current-status document; Git history is the report history, so
do not append duplicate snapshots indefinitely.

| Accountable role | Report branch | Current report | Initial report |
| --- | --- | --- | --- |
| Simulation Release Orchestrator | `codex/status/release` | [`current.md`](agent-status/current.md) | Initial current report on this branch. |
| Simulation Product Architect | `codex/status/product-architect` | `docs/operations/agent-status/current.md` | Existing report branch adopted; its current report is available. The formerly expected `codex/status/product` branch is not used. |
| Simulation General Dispatcher (communication-only) | `codex/status/dispatcher` | `docs/operations/agent-status/current.md` | Initial report available. Three message submissions were confirmed; recipient processing and multi-recipient outcome verification remain unverified. The Dispatcher has no technical or release authority. |
| Architecture General | `codex/status/architecture` | `docs/operations/agent-status/current.md` | Awaiting the next suitable checkpoint. |
| Architecture Lab | `codex/status/architecture-lab` | `docs/operations/agent-status/current.md` | Initial role-specific report is published. Keep this role separate from Architecture General. |
| Orchestrate Simulation / Core | `codex/status/core` | `docs/operations/agent-status/current.md` | Awaiting the next suitable checkpoint. |
| Atlas Orchestrator | `codex/status/atlas` | `docs/operations/agent-status/current.md` | Awaiting the next suitable checkpoint. |
| City Studio owner | `codex/status/city` | `docs/operations/agent-status/current.md` | Awaiting the next suitable checkpoint. |
| Dungeon Studio Orchestrator | `codex/status/dungeon` | `docs/operations/agent-status/current.md` | Awaiting the next suitable checkpoint. |
| Dungeon Studio Architect | `codex/status/dungeon-architecture` | `docs/operations/agent-status/current.md` | Awaiting the next suitable checkpoint. |
| `_Garbage` (infrastructure / environment owner) | `codex/status/infrastructure` | `docs/operations/agent-status/current.md` | Designated report branch and current report available. Preserve historical `codex/status/garbage`; it is not the designated branch. |

Release maintains this registry. A registry entry does not imply a role has
reported, an assignment is active, or a branch is already published. The first
owner update creates its role branch and current report. Each role has one
accountable writer; a coordinator may relay a handoff only under its own
identity and must label the source of the reported facts. Existing Product
Architect and Infrastructure branches are adopted rather than duplicated;
historical branches remain untouched. Architecture Lab and Architecture
General remain distinct reporting roles; Architecture Lab's initial report is
available on its own branch, and Architecture General retains current technical
review authority.

## Current report fields

Every current report includes:

- Agent identity and accountable role, plus UTC update time.
- Assignment and operational status.
- Exact baseline/candidate identities and whether they are local-only or
  remotely accessible.
- Recent completed work and cumulative accepted results.
- Actual build/test outcomes, including stages not started or not executed.
- Independent review disposition.
- Remaining work, dependencies and accountable owners.
- Blockers, existing authorization boundary, any required user action, and
  recommended next action.
- Pending inter-agent handoffs.
- A distinction between owner-reported facts and independently verified
  facts.

Use precise state terms such as `NOT_ATTEMPTED`, `NOT_EXECUTED`, `BLOCKED`,
`PASS`, and `FAIL`. A successful setup or preflight is not a build/test
result. Do not upgrade a failed, unobserved, or unexecuted predicate by summary.

## Updates and handoffs

Update the current report after a meaningful checkpoint, candidate/review,
validation attempt, blocker, user decision, actionable handoff, assignment
completion, or when becoming idle. Push the update and verify the remote branch
tip. Do not run continuous monitoring or require progress updates without a
meaningful change.

Each handoff in a report names a stable ID, sender, recipient, subject/candidate,
requested action, dependencies, authorization status, and pending/completed
disposition. A handoff is not authorization. On a new assignment, read the
relevant current report and incoming handoffs. Follow private-thread
restrictions; the status convention does not create an alternate route for
protected information.

## Publication and privacy

Publish only sanitized operational summaries. Never publish raw evidence or
logs, private SDK identities, private local paths, protected script contents,
ACL details, credentials, or protected product/source material. Candidate IDs
may be reported with an accurate local/remote disposition when that is already
approved for coordination. Keep complete source records and evidence in their
existing authorized custody.

Status publication is documentation-only. It does not change product source,
modify `main`, close a Phase, qualify a validation, promote a candidate, waive a
gate, or authorize any execution. Routine report updates do not add review or
validation gates.

