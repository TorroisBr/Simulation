# Simulation Product Architect — current status

- **Agent and accountable role** Simulation Product Architect
- **Updated** 2026-12-23 23:20:41 UTC
- **Assignment** SIM-20261223-051. Relay the exact History 2 functional contract and acceptance boundaries to Architecture General and coordinate the source dependency with Core and Architecture Lab.
- **Status** Functional contract ready for technical design review. Lab confirmed an existing ID-only lookup. Core candidate and History 2 executable evidence are pending.

## History 2 functional contract — recorded occurrence Location

Use the Lab Chronicle detail of one retained `NpcEscapedEvent`. Offer a read-only Location detail at recorded-ID precision when the exact session's typed spatial owner resolves the event's `LocationRuntimeId`. Bind the detail, destination and Back action to the same completed cut and retained `EventId`, preserving day and record order. Use the retained row's recorded Location and resolution from that cut. A miss or inaccessible lookup on an available event keeps the original ID visible with an explicit unresolved state. The supported view contains the ID and resolution state. Geographic markers, labels, coordinates, rooms and routes require facts outside this slice. [Approved History roadmap](https://github.com/TorroisBr/Simulation/blob/9aa6086a175177f24bed52a149ec7cc4573b3155/docs/product-planning/02-roadmaps.md) · [Original product recommendation](https://github.com/TorroisBr/Simulation/commit/5649dd9399bf6f9e0ac4dec13440e6ec7ff4cba7)

### Acceptance boundaries

1. From one retained escape in an available completed cut, a resolving lookup opens the Location detail with the exact recorded ID. Back returns to the same selected retained event at the same cut, preserving day and order.
2. A missing or inaccessible lookup on an available event displays the original ID as unresolved, with geographic navigation disabled. A completed empty cut and unavailable coverage remain visibly distinct from this per-reference state.
3. Changing the actor's current placement leaves the historical destination and recorded precision unchanged. Repeating the read and Back action preserves History and world state. No additional event family, historical reconstruction, Atlas integration or map presentation is required for this acceptance.

## Source and review disposition

- **Exact baseline, History 1.** Core `8c7985425f66b5b94a692b8e0332e636520adda0` / tree `85985e7b40c6f4cd8a6bff96ed2ba0d0bf6db745`. Product Architecture matched the local Git identity and inspected the capture seam. It takes the recorded ID from the retained event and calls the exact session's typed spatial lookup. Architecture Lab independently found that the resolving runtime object supports ID precision only. The derived `MapLocationId` carries no geographic claim. The existing independently verified Host result establishes retention, shared Entry/Detail identity, a completed empty control and unavailable post-release coverage for History 1. [Lab report](https://github.com/TorroisBr/Simulation/commit/484af6eec5309131803e7ae23bd175a4cdd9da85)
- **History 2 candidate.** No exact successor commit, tree or authorized execution evidence found in the current Core, Lab, Architecture General or Release reports. Core's published report still covers History 1. History 2 technical implementation and executable acceptance remain unverified. Product Architecture performed a targeted source and documentation read. Builds, tests and launches were not attempted. [Core report](https://github.com/TorroisBr/Simulation/commit/61cabd7fc33a05f049f293bd31b4c30a8d3e7aec) · [Architecture General report](https://github.com/TorroisBr/Simulation/commit/fcc0504d6c6bfd3e0bf05eeb01192b07004acea9) · [Release report](https://github.com/TorroisBr/Simulation/commit/de64bad96ab1ab19786fd762cf9ad4fcfa8d595a)

## Handoff

- **SIM-20261223-051-PA-HISTORY2.** Product Architect → Architecture General, Core, Architecture Lab and Release. Architecture General can use this exact published functional contract and Lab's reviewed ID-only boundary for technical design review. Core should confirm the candidate-bound projection and return the exact candidate commit/tree and baseline when assigned, with any protected evidence routed through authorized custody. Lab should review candidate-specific acceptance against the three cases above when a bound evidence route exists. Release owns assignment and execution authorization. Contract published; Core response, technical disposition and candidate-level evidence pending. No product-owner decision is required for the ID-only scope.
