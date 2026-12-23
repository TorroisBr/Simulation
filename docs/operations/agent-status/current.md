# Simulation Product Architect — current status

- **Agent and accountable role** Simulation Product Architect
- **Updated** 2026-12-23 03:54:43 UTC
- **Assignment** SIM-20261223-049 next independent Dungeon functional increment following exercised Dungeon Studio 2 acceptance.
- **Status** Product recommendation ready for Release to route as isolated design.

## Recommended increment

**Dungeon Studio 3 — read-only route inspection.** In an existing single-floor document, select two rooms and inspect one route through their authored connections. Show the ordered rooms and the exact passage identities, with selection and highlighting through the existing directory and map. A route reports document connectivity. Authored door restrictions retain their own meaning. Use the existing snapshot, room and passage IDs, and topology. Start with one reproducible route, using fewest passages and stable passage identity to break ties. [Approved Dungeon roadmap](https://github.com/TorroisBr/Simulation/blob/9aa6086a175177f24bed52a149ec7cc4573b3155/docs/product-planning/02-roadmaps.md#dungeon-studio)

**Independently inspected.** Hosted D2 source snapshot `4f74107b6ff8575364c030791c0845bd0a40a768` / tree `8250b1e50de893bf9ab889b2e01868f28a845203` supplies existing room/passage selection and distinct parallel graph edges. Its topology helper calculates cycle rank, and its validator checks physical adjacency and requires entrance reachability for validated documents. The new user capability is the room-to-room query and its explanation. [Hosted source](https://github.com/TorroisBr/Simulation/commit/4f74107b6ff8575364c030791c0845bd0a40a768) · [Topology source](https://github.com/TorroisBr/Simulation/blob/4f74107b6ff8575364c030791c0845bd0a40a768/DungeonStudio/src/Dungeon.Core/DungeonGraphTopology.cs)

### Acceptance and dependencies

1. An existing document yields an ordered route between selected rooms. In a fixture with parallel passages, the reported and highlighted passage is the exact selected edge, with a stable result on repeat.
2. A disconnected Draft produces a clear no-route result, preserves its Draft status, and keeps its validation diagnostics visible. Unresolved endpoints or unavailable topology have an explicit unavailable result. A document replacement clears a route tied to the previous snapshot.
3. Route inspection preserves document bytes, schema-6 content, geometry, and the existing authoring and Undo state.

Dungeon Studio owner selects an eligible exact source and fixtures from the accepted line. Dungeon architecture reviews reuse of current topology, Draft behavior and selection ownership. Release coordinates assignment and execution authorization. This route design is independent of City 3, Atlas/Connected World, new floors and new geometry. The separate D2 owner check for item containment remains open.

## Existing evidence and backlog

- **Owner-reported.** Dungeon 2 native PASS applies to exercised functions. Item-to-container assignment remains manually unverified. The 110/110 hosted result applies to the isolated published snapshot. Original D2 source `7c6fe531` is reported local-only. Disclosure covered the isolated snapshot. Retain the existing UX backlog to make item ownership easier to discover and verify. The separate manual check is assignment to the chosen container and verification after Save/reopen. [Dungeon status](https://github.com/TorroisBr/Simulation/blob/3af9ea05d0ebcf10890aad35f67786ad90291aa5/docs/operations/agent-status/current.md)
- **Release status.** City 3 is authorized at `fb9e7f06` and proceeding on its separate track. This recommendation does not change its priority. [Release status](https://github.com/TorroisBr/Simulation/blob/1d1249ff0c6b037b1b640c67a7f6e2053c79fe98/docs/operations/agent-status/current.md)
- **This checkpoint.** Documentation and source review. Implementation, interactive control, build, tests and native validation were `NOT_ATTEMPTED`. The recommended design can be routed through Release. There is no product-owner decision pending for this scope.

| ID | Sender → recipient | Requested action | Authorization and disposition |
| --- | --- | --- | --- |
| SIM-20261223-049-DUNGEON-ROUTE | Product Architect → Release and Dungeon Studio Orchestrator | Route the single-floor, read-only room-to-room design, bind the accepted source and fixtures, and preserve the separate containment check and UX backlog. | Product recommendation published. Design routing, technical review and implementation authorization remain separate. |
