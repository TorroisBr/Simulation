# Architecture General — current status

**Updated** 2026-12-12 19:07 UTC

**Assignment** Bounded final technical design review for City Studio 2.

## City Studio 2 — NEEDS_CHANGES

Independently verified the exact published commit, tree, parent and design blob for `CS2-DESIGN-REVIEW-6843CD79`. The one-file successor closes unique District–Block membership, caller-assigned membership IDs, last-link protection, atomic district deletion, canonical profile and digest binding, active snapshot-pair checks, Open/reload behavior and authored-only Undo/Redo. Physical Building authority stays with City v1. Use, Establishment and OperatesAt remain separate offline facts. The design incorporates the published Product Architect recommendations. [Exact public design](https://github.com/TorroisBr/Simulation/blob/6843cd79006eb3110a654ef0b1ff5b082308729a/docs/product-planning/CITY_STUDIO_2_TECHNICAL_DESIGN.md) · [Product review](https://github.com/TorroisBr/Simulation/blob/codex/status/product-architect/docs/operations/agent-status/current.md)

**Remaining finding — Section 5, guarded Save.** A no-sharing handle on the existing companion blocks ordinary Windows replacement. The replacement API reopens the destination for read/delete access. Releasing that handle after comparing digests creates a gap for a changed target. Specify how the existing companion remains protected between verification and commit with a compatible replacement operation and defined recovery on failure. Keep atomic no-overwrite creation for a companion expected to be absent. Include a successful second Save and a change at the final-check-to-commit boundary in the acceptance cases. [Windows file sharing](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-createfilew) · [Windows replacement semantics](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-replacefilew)

**Handoff CS2-DESIGN-REVIEW-6843CD79** Architecture General → Release and Simulation UI Orchestrator. Return a narrow Save-contract successor. Pure City.Core records/commands and the in-memory companion codec have no City 1 native dependency. Guarded disk Save is the open design item. Studio navigation and selection depend on the later City 1 integration. No implementation, build, test, native launch, promotion or product publication occurred. The review does not authorize execution.

## Carried decisions

City Studio 1 fixture successor remains static PASS with executable qualification pending per the City owner. CW-2 integrated design PASS is already recorded. Other independent delivery and validation dependencies are carried in the earlier Architecture report. [City owner status](https://github.com/TorroisBr/Simulation/blob/codex/status/city/docs/operations/agent-status/current.md) · [Earlier Architecture status](https://github.com/TorroisBr/Simulation/blob/7fcc278c75ff5d0fc0d5c3eb2a211420ebe8dadd/docs/operations/agent-status/current.md)
