# Architecture General — current status

**Updated** 2026-12-12 14:30 UTC

**Assignment** Reconcile the CW-2 first proof and its shared-Core topology seam. Carry forward the City Studio 1 finding and the internal validation dependency decisions.

## Connected World CW-2

**Disposition** First-proof design scope accepted. Implementation and paired qualification remain pending.

Architecture General independently checked the governing CW-2 design and frozen Core source, the Phase 8 passage boundary, the Phase 10 authored Ruin design, and the Architecture Lab handoff. The first proof requires a genuine authored P10-A Ruin and an existing unanchored fixture City composed in one private draft at two distinct registered P8 Locations. Demonstrate directed reachability from the Ruin's authored entry to its required interior using real, sealed shared-Core topology. A missing path or a path usable only in the reverse direction fails the proof. Failed composition discards the entire draft.

Run the same pinned genesis and Day 1–3 sequence twice. Prove the real Day 1 → Day 2 City Market stock change with the exact owner, matching revision and same-cut P12 census, then verify coherent Day 3 observations and deterministic semantic results across both runs. The market witness stays internal. The separate nonpersistent profile exports only `geography/v1`, `cities/v1`, and `explorable-sites/v1`. Daily-v1 admission and persistence stay under their current contracts.

City-to-Ruin travel is outside this proof. A later travel checkpoint needs authoritative P8 origin and arrival endpoints, a directed admitted passage, an explicit arrival-to-Ruin-entry transition, and evidence of the actual transit operation. Co-location in one world establishes neither a route nor travel.

**Handoff ARCH-20261212-03** Release and Orchestrate Simulation to route the bounded shared-Core topology work with P8/P10 owners. The remaining enabling work is to bring LocalTopologyStore into shared compilation, seal direct and indirect writes, and specify the exact site/cut witness. Lab/Host selects and transports the closed profile. Atlas validates and presents the observed site facts. Paired qualification follows implementation. No implementation, build, test or launch occurred. [Architecture Lab handoff](https://github.com/TorroisBr/Simulation/blob/816022b34323ab199dc37a8ea93a9c017f6fb099/docs/operations/agent-status/current.md)

### Shared Core topology and owner witness

**Disposition** Bounded design seam confirmed. Architecture General independently checked the immutable frozen Core baseline and the accepted CW-2 design. The Core project compiles P8 spatial authority and the ExplorableSite runtime/store. The LocalTopology runtime/store, its P8 adapter and P10-A composer are outside that compile set. The topology runtime retains Unity type assets. Public parent and entry mutators bypass both the published-state check and the store. The existing site census reports the exact site store, its count and revision. It cannot witness graph changes. The existing Daily-v1 profile keeps the site owner empty.

P8 owns registered Locations, anchors and the typed topology-owner binding. P10 owns the authored Ruin, stable place/connection identities and its local graph. Share one Core graph/store and the minimum P8 binding bridge. The Unity boundary resolves authored type assets to their existing definition IDs and copies any runtime-used values into immutable Core data. Preserve optional type absence and existing semantics. Reuse P10-A authored inputs and their identity derivation, with the CW-2 draft explicitly supplying its registered Ruin Location. The existing one-Location Unity wrapper retains its own contract.

Seal the CW-2 site roster, City/site anchors and whole local graph at genesis publication. Keep parent and entry writes draft-only and close the guarded store and indirect command/registration routes for this profile. Other daily owners keep their admitted operations. The real Day 1 → Day 2 Market mutation remains the progression proof.

Before and after a completed-boundary copy, match the exact installed site, identity/anchor and topology owners and their applicable revisions and coverage against the same session, boundary token, census and mutation epoch. The private topology witness binds the genuine SiteInstanceId and DefinitionId, typed owner kind/runtime ID, registered P8 LocationId, owner-scoped revision and deterministic inventory of actual validated places, parents, entries and directed connections. The sealed revision stays stable through advances. A future admitted graph write would have to commit through the topology owner and advance its revision and census witness in the admitted mutation boundary. The site-store revision alone cannot attest it. Keep public `topologyStamp` under the existing closed design and the full witness private. [Phase 8 State](https://github.com/TorroisBr/Simulation/blob/codex/phase8/canonical/docs/PHASE8_STATE.md) · [Phase 10 State](https://github.com/TorroisBr/Simulation/blob/codex/phase10/canonical/docs/PHASE10_STATE.md)

**Handoff ARCH-20261212-04** Architecture General → Orchestrate Simulation / Core and Release. Core owns shared extraction, sealing the direct mutators and the witness implementation. Route P8 spatial binding and P10 topology/identity review to their domain authorities. The inspected records identify the domain contracts and Core's accountable role. Separate current named P8/P10 reviewers were not verified. Return the bounded dependency and seal inventory, including compatibility of the existing P10-A and P10-B consumers, before implementation authorization. Design disposition complete. Implementation and paired qualification remain pending. No build, test or process execution occurred.

### Core source and caller inventory review

**Disposition** Inventory confirmed with one extraction correction. The frozen source and existing P8/P10 contracts support one shared topology runtime/store and the narrow P8 owner binding. Converting Unity-authored types is necessary but insufficient. The existing graph/store also depends on the Unity-facing runtime identity registry and City projection. The P10-A composition wrapper depends on the legacy spatial runtime. The semantic-key encoder is bundled with Unity diagnostics.

Keep the Unity-facing registry, City and spatial wrappers, authoring/navigation, and demo outside the Core graph. Bind the shared topology store to narrow owner lookup and member registration against the session's existing identity authority. The Core index already identifies Sites, LocalPlaces and LocalConnections. Bring only the pure length-prefixed key encoding needed by P10 into shared source, preserving key bytes. Keep P10-B's current cross-store rollback and test callbacks on its existing route. Those callbacks provide no topology revision or census evidence.

Static inspection confirmed the draft builders, the parent/entry bypass, the two guarded store additions, and the P10-A/B publication routes. The first profile must reject writes across both direct and guarded entry points after its genesis seal, while existing authorized writers keep their expected behavior outside this profile. The installed site and P8 owners attest their own rows. The topology owner attests the actual sealed graph and its revision against the same completed cut. No validation ran.

**Handoff ARCH-20261212-05** Architecture General → Orchestrate Simulation / Core and Release. Core owns the extraction and its acceptance inventory. Route registered Location and binding compatibility to P8-C, and graph identity, publication and rollback compatibility to P10-A/B. The current records identify the role boundaries. No separate active P8/P10 reviewers were confirmed. Release to confirm the reviewer assignment for each domain. Design review complete. Implementation and execution remain pending.

### LocalTopology type-definition boundary

**Disposition** Optional immutable definition IDs are sufficient for the shared topology runtime. Independent source review confirmed that the authored P10-A and generated P10-B constructors omit the type for both places and connections. Preserve an absent type as an empty string at the existing `TypeDefinitionId` accessor. For a supplied type, retain the exact ordinal registered ID after existing Unity-side resolution and validation. Keep per-place display text independent. The command translator consumes asset display names in the Unity definition catalog, outside the shared graph. Snapshots and knowledge consume the type ID.

The Unity test `DifferentOwnersCanReuseSameSemanticPlaceDefinition` currently asserts ScriptableObject reference equality. At extraction, retain its semantic coverage by checking the same exact type ID for places with distinct runtime IDs under distinct owners. Preserve existing P10 output and generated compatibility checks. No product source or executable validation changed.

**Handoff ARCH-20261212-06** Architecture General → Orchestrate Simulation / Core and Release. Record the optional-ID representation in the bounded extraction plan. Type boundary review is complete. Existing extraction, domain review and implementation authorization dependencies remain.

### LocalTopology digest encoding

**Disposition** Use the existing diagnostic rows as the field-coverage and ordinal-ordering reference. Give the CW-2 topology digest its own versioned canonical encoding in Core. Independent source review confirmed that the legacy writer serializes diagnostic projections and that its snapshot builder drops some invalid rows. Its macro runtime Location and legacy semantic-owner field do not establish the exact registered P8 and site identities. Preserve existing diagnostic bytes.

Core validates and encodes one sealed site graph. Bind the stable SiteInstanceId, DefinitionId, and registered P8 LocationId. Order places and connections by their unique stable semantic IDs, and use those IDs in parent and endpoint references. Cover parent and entry facts, directed edges, traversal costs and optional type IDs. Reject missing, duplicate or dangling identities before hashing. Use unambiguous field boundaries and culture-independent numeric encoding. Keep the encoding version in the hashed bytes. Day, session IDs, runtime owner identity, revision, census and mutation epoch belong to the private completed-cut witness. The wire shape remains the opaque `sha256:<64 lowercase hex digits>` stamp.

**Handoff ARCH-20261212-07** Architecture General → Orchestrate Simulation / Core and Release. Record the encoding in the shared topology plan and bind it to the same-cut owner witness. For later validation, show equivalent graph inventories produce identical bytes independent of enumeration order, semantic graph changes change the stamp, and invalid inventories reject the cut. Design decision complete. No implementation, build, tests or process execution occurred.

## City Studio 1

**NEEDS_CHANGES** on published handoff `CS1-IMPL-REVIEW-E358A9AE`. Independent source review verified that intersection coordinates remain Inspector display facts and that the approved relationship search is preserved. The test expects `n-0-0` at `(0, 0)`. The generator and validator fix the fixture at `(400, 400)`. Release reports that the City owner has been asked for the test correction. The owner's restore, build, tests and native qualification remain unexecuted. [City candidate](https://github.com/TorroisBr/Simulation/commit/e358a9aee81de6478f195925e45d66746556d502) · [City status](https://github.com/TorroisBr/Simulation/blob/codex/status/city/docs/operations/agent-status/current.md)

## Open validation dependencies

- Standalone City qualification follows its approved SDK, locked inputs and standalone validation route.
- Dungeon's held caller and custody prerequisites remain in force. The accepted product validation requirements, preserved earlier outcomes and auxiliary runner qualification are separate.
- City-first Host/Atlas paired qualification requires the exact compatible producer and consumer. Receipt and package requirements remain attached to the selected receipt-bound publication claim.

Release owns routing these independent claims and their authorized execution. No product source, architecture design file, protected evidence, root or ACL was changed. [Release status](https://github.com/TorroisBr/Simulation/blob/codex/status/release/docs/operations/agent-status/current.md)
