# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-12 (São Paulo)

**Assignment:** Bounded read-only Core seam and owner reconciliation for Connected World CW-2.

**Status:** The source inventory and consolidated extraction/seal/compatibility/acceptance plan are complete. Architecture General has assigned Architecture Lab to review P8-C Location/City-Site binding compatibility and retained P10-A/B identity, graph, publication and rollback review. Those dispositions are pending. Implementation is held until both reviews and the Architecture integration disposition are complete. No product implementation, build, test, or process launch occurred.

## Baseline and authority

- Frozen development baseline: Core commit `6a4ec56d8baeb7b90ae71d951fa05980d23b4226`, tree `37be0624ee5bd027e5aeeb882e078e82ebb156d8`. It remains noncanonical.
- The approved first proof is the existing unanchored City plus one authored P10-A Ruin in a private draft at two distinct registered P8 Locations; prove directed Ruin-internal entry-to-interior reachability; discard the whole draft on any failure; run two pinned fresh Day 1–3 sequences, prove the actual Day 1→2 same-owner Market stock change with matching revision/P12 census, then a coherent Day 3 cut. City-to-Ruin travel, persistence, and population are outside this handoff.
- The read-only inspection checkout is not byte-identical to 6a4 in `Simulation.Core.csproj`: it removes two unrelated DailyV1NoSave compile entries. The exact 6a4 project includes them but still has no LocalTopology/P10 compile entries. Every other listed topology, adapter, P10, spatial-authority, site-store, diagnostic snapshot/writer, and published-mutation test path compared byte-for-byte identical to 6a4.
- The separate nonpersistent profile exports only `geography/v1`, `cities/v1`, and `explorable-sites/v1`. Daily-v1 admission and P12 remain unchanged.

## Source-backed Core findings

- `src/Simulation.Core/Simulation.Core.csproj` compiles the P8 `SpatialAuthority` and `ExplorableSiteRuntime/Store`, but does not include `Assets/_Project/Scripts/LocalTopologyFoundation.cs`, `SpatialAuthorityTopologyAdapter.cs`, or P10-A/B composition.
- The topology runtime currently retains Unity `LocalPlaceTypeData` and `LocalConnectionTypeData` ScriptableObject references (`Assets/_Project/Scripts/Data/LocalTopologyData.cs`). Architecture General confirmed the smallest shared form is an optional immutable `DefinitionId` string: preserve absent type as `string.Empty` at the existing `TypeDefinitionId` accessor; Unity resolves and validates any supplied asset ID at the authoring/command boundary. Asset display names remain in Unity authoring/translation, and `LocalPlaceRuntime.DisplayName` stays independent. P10-A/B omit type definitions. When extracting, update the existing Unity test that compares ScriptableObject reference identity to assert distinct runtime IDs with the shared definition ID instead.
- Published direct `AddPlace` and `AddConnection` reject writes. Public `TrySetParent` and `AddEntryPoint` still mutate a published graph without the store or mutation guard. No LocalTopology owner revision/census exists. Store-mediated additions do use the mutation guard and identity/store indexes, but do not advance a topology revision.
- Writer inventory: private-draft construction in `P10RuinLocalTopologyGenesis`, `P10BGeneratedRuinGenesis`, `LocalTopologyNavigation`, and `WorldObserverDemoBootstrap`; post-start AddLocalPlace/AddLocalConnection world commands route through `LocalTopologyStore.TryAddPlace/TryAddConnection`; P10-B publishes through a cross-store undo journal. Existing Unity tests cover published AddPlace/AddConnection rejection, mediated store mutations, publication rollback, and P10-A/B genesis. I found no published-state rejection test for TrySetParent/AddEntryPoint.
- P8 `SpatialAuthorityStore` owns registered Locations, typed topology-owner-to-LocationId bindings, and its own revision. P8-C owns the site-anchor compatibility contract. P10-A owns the LocationId-neutral topology seam and authored Ruin/site graph identity; P10-B owns staged generated-Ruin publication. `ExplorableSiteStore.Revision` does not witness graph changes.

## Additional identity/admission constraint

- `LocalTopologyFoundation.cs` also depends on Assets `CityRuntime`, `RuntimeIdentityRegistry`, and the diagnostic stable-key helper. The Unity registry wraps the shared Core `DailyV1RuntimeIdentityIndex` but adds typed object lookup/registration. The shared boundary must resolve installed City/Site owners and atomically register/remove local member identities without taking Assets types as dependencies; preserve stable-key bytes.
- `DailyV1SelectedRuntimeOwnerGraph` requires exact-zero ExplorableSite, LocalPlace, and LocalConnection identities, and the Daily advance path records those owner sections as explicitly empty. Do not weaken those guards. Connected World needs separate closed admission with exact owner-to-topology membership/census validation over the existing Core identity index. The specific stage/admission composition is part of the pending P10-A/B plus Architecture integration review.

## Architecture disposition and bounded design

Architecture General confirmed:

- P8 owns Locations, anchors, and the typed topology-owner binding.
- P10 owns the authored Ruin, stable site/graph identities, entry points, and directed connections.
- Orchestrate Simulation / Core owns the shared extraction and repairs to the published-state bypasses. The first Connected World profile admits no post-start topology writes; its site roster, anchors, and Ruin graph are sealed at genesis.
- Resolve Unity assets to their existing definition IDs and copy only runtime-used fields into immutable Core values. Reuse P10-A identity derivation and pass the explicit registered Ruin Location from the private draft. Preserve the Unity single-Location wrapper and P10-B compatibility.
- The real same-cut witness binds `SiteInstanceId` and `DefinitionId` to the installed topology owner's kind/runtime ID and registered P8 `LocationId`, with an owner-scoped revision and deterministic inventory/digest of places, parents, entries, and directed connections. Validate before and after copying against the same completed boundary, census, and mutation epoch. The site-store revision alone is insufficient. Any future admitted topology write must advance the topology owner's revision and census at commit.
- P8-C anchor negative: with two otherwise valid, distinct registered Locations, swapping the City and Ruin owner-to-Location bindings must reject. Uniqueness/cardinality alone is insufficient; the selected owner-to-anchor association must match exactly. This is a test predicate only and does not change P8 or Daily-v1.
- Architecture General's final `topologyStamp` decision: use a separate versioned canonical Core encoding; treat the existing diagnostic rows as the field/order reference only and keep their legacy bytes unchanged. Hash one validated sealed site graph. Include encoding version, stable site/definition IDs, registered P8 LocationId, places, parent/entry facts, and directed connections with traversal costs and optional type IDs. Sort place and connection records ordinally by stable semantic ID and use those IDs for parent/endpoint references. Reject invalid, missing, duplicate, or dangling identities before hashing. The private same-cut witness carries installed runtime owner, topology revision, census, and mutation epoch; Atlas receives only `sha256:<64 lowercase hex digits>`.

Architecture General assigned Architecture Lab to review P8-C registered Location and typed City/Site anchor compatibility, and assigned itself to review P10-A/B authored identity, directed graph, publication/rollback, and existing-caller compatibility. Those exact-tip domain dispositions are pending. The shared owner/identity adapter and the separate ConnectedWorld membership/census path must preserve P8/P10 contracts and Daily-v1 exact-zero admissions.

## Separate CW-3 status

- Population producer candidate: `e00b7146a2a158a2a55a4a061f73e14181d78755` / tree `a6194b13e7fbd8f09d3db9f4231299afb0223231`, based on 6a4. It is separate from CW-2.
- Existing Core report records focused producer validation as owner-reported 2/2; the exact invocation/retained run binding was not independently verified in that report. This does not establish production .NET 10 Host response-body conformance or paired Atlas qualification.
- The legacy daily-map-stock profile remains unchanged/default. Paired population-consumer qualification remains open.

## Validation and next action

- CW-2 build/tests/Host/Atlas execution: **NOT_EXECUTED** for this read-only audit.
- No Core product source was changed; no candidate, promotion, or Phase closure resulted.
- Next: complete P8/P10 source-owner review of the sent mutation-route and shared-source inventory, then return the bounded design handoff and any incompatibility before implementation planning. No implementation or execution is authorized by this checkpoint.
