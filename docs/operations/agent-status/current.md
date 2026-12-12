# Orchestrate Simulation / Core — current status

**Updated:** 2026-12-12 (São Paulo)

**Assignment:** CW-2 shared-Core topology seam design and Architecture review handoff; design review complete, implementation held.

**Status:** The accepted CW-2 design remains bound to frozen noncanonical Core 6a4. Architecture Lab's P8-C exact-plan review and Architecture General's final integrated exact-tip design review are **PASS/no findings** on design commit `f6542c78b0eb8934db0f094388bb0775ffdc5825` / tree `ce4898c8931b20e0c023eac722df3d2b2cb0fb4c`. Implementation remains held pending a separate implementation authorization. No product implementation, build, test, or process launch occurred.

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
- `DailyV1SelectedRuntimeOwnerGraph` requires exact-zero ExplorableSite, LocalPlace, and LocalConnection identities, and the Daily advance path records those owner sections as explicitly empty. Do not weaken those guards. Connected World needs separate closed admission with exact owner-to-topology membership/census validation over the existing Core identity index. The corrected stage/admission and rollback sequence is specified in the immutable successor below and remains subject to fresh Architecture General integration review.

## Architecture disposition and bounded design

Architecture General confirmed:

- P8 owns Locations, anchors, and the typed topology-owner binding.
- P10 owns the authored Ruin, stable site/graph identities, entry points, and directed connections.
- Orchestrate Simulation / Core owns the shared extraction and repairs to the published-state bypasses. The first Connected World profile admits no post-start topology writes; its site roster, anchors, and Ruin graph are sealed at genesis.
- Resolve Unity assets to their existing definition IDs and copy only runtime-used fields into immutable Core values. Reuse P10-A identity derivation and pass the explicit registered Ruin Location from the private draft. Preserve the Unity single-Location wrapper and P10-B compatibility.
- The real same-cut witness binds `SiteInstanceId` and `DefinitionId` to the installed topology owner's kind/runtime ID and registered P8 `LocationId`, with an owner-scoped revision and deterministic inventory/digest of places, parents, entries, and directed connections. Validate before and after copying against the same completed boundary, census, and mutation epoch. The site-store revision alone is insufficient. Any future admitted topology write must advance the topology owner's revision and census at commit.
- P8-C anchor negative: with two otherwise valid, distinct registered Locations, swapping the City and Ruin owner-to-Location bindings must reject. Uniqueness/cardinality alone is insufficient; the selected owner-to-anchor association must match exactly. This is a test predicate only and does not change P8 or Daily-v1.
- Architecture General's final `topologyStamp` decision: use a separate versioned canonical Core encoding; treat the existing diagnostic rows as the field/order reference only and keep their legacy bytes unchanged. Hash one validated sealed site graph. Include encoding version, stable site/definition IDs, registered P8 LocationId, places, parent/entry facts, and directed connections with traversal costs and optional type IDs. Sort place and connection records ordinally by stable semantic ID and use those IDs for parent/endpoint references. Reject invalid, missing, duplicate, or dangling identities before hashing. The private same-cut witness carries installed runtime owner, topology revision, census, and mutation epoch; Atlas receives only `sha256:<64 lowercase hex digits>`.

Architecture Lab's exact-plan P8-C registered-Location and typed City/Site anchor compatibility review is **PASS/no incompatibility**; it specifically accepts rejecting swapped otherwise-valid distinct Locations. Architecture General's P10-A/B domain compatibility disposition is **PASS**, and its integrated exact-tip design review is **PASS/no findings** on `f6542c78b0eb8934db0f094388bb0775ffdc5825`. The shared owner/identity adapter and separate ConnectedWorld membership/census path must preserve P8/P10 contracts and Daily-v1 exact-zero admissions. The design PASS does not authorize implementation.

### Corrected consolidated Core plan successor

**Review chronology:** Architecture General's reviews of predecessor plans `68ca1a3515e36530f7b7475d8021cc67e8259932` and `7c8191ea63628f1eec2bb37de985562c65398f97` were **NEEDS_CHANGES**; the latter requested the ordered owner fields in the stamp header. The final immutable design `f6542c78b0eb8934db0f094388bb0775ffdc5825` / tree `ce4898c8931b20e0c023eac722df3d2b2cb0fb4c` now has Architecture General **PASS/no findings** (review recorded in Architecture status commit `7fcc278c75ff5d0fc0d5c3eb2a211420ebe8dadd`). Architecture Lab's P8-C exact-plan review is **PASS/no incompatibility** (report commit `90d04b62aca3a618d847dca659541407f21e389d`). The accepted plan remains bound to frozen noncanonical Core `6a4ec56d8baeb7b90ae71d951fa05980d23b4226` / tree `37be0624ee5bd027e5aeeb882e078e82ebb156d8`. It changes no product files and does not itself authorize implementation.

#### Pinned owner-to-Location binding at genesis and capture

- Genesis inputs designate the exact existing City owner and authored Ruin owner and their respective registered P8 LocationIds. At genesis, resolve each installed typed owner and require its P8 owner-to-Location binding to equal that owner's designated input. Resolve both through the same P8 authority and require both registered and distinct. Perform these exact comparisons even if both Locations are valid/distinct and the internal indexes agree.
- The City remains the existing unanchored Daily-v1 fixture, but this proof gives it an explicit designated P8 owner-to-Location association. The Ruin Site anchor LocationId must equal both the topology owner's P8 binding and the designated Ruin LocationId.
- Reject missing or wrong owners; missing, unregistered, aliased, or valid-but-wrong Locations; Site-anchor/topology-binding mismatch; and swapping the two valid designated Locations. Uniqueness/cardinality and internally consistent indexes alone do not establish the pinned association.
- Repeat exact owner-to-designated-Location checks at completed-cut capture against the same pinned genesis inputs. A mismatch during genesis discards the whole private draft; a mismatch during capture emits no successor. Existing City anchors may remain null outside this explicit CW-2 association. P8, Daily-v1, and P12 semantics stay unchanged.

#### Exact admission, seal, and rollback stages

- Before seal, reconcile the exact populated `Site`, `LocalPlace`, and `LocalConnection` identity sets against installed typed owners, topology membership, graph references, and the Core identity index. Reject missing, extra, duplicate, wrong-family, wrong-owner, or dangling members.
- Seal the full genesis roster, anchors, and graph only after those checks pass. The Connected World profile rejects post-start topology writes through direct and guarded mutation routes. Keep Daily-v1's existing exact-zero site/topology admission unchanged.
- If the internal P10-B topology-store publication step fails, restore the exact prior graph, member indexes, topology revision, census sections, and seal state. Apply the same restoration if a later outer transaction/journal step fails after topology publication. Successful publication commits graph/index/revision/census/seal coherently. Extend fault-injection coverage for both failure points; the existing journal alone does not prove rollback of newly introduced owner state.

#### Frozen topology-stamp encoding proposal

Freeze and test these canonical bytes before relying on the stamp for evidence. Preserve existing diagnostic serialization bytes; Atlas treats the new field as opaque `sha256:<64 lowercase hex digits>`.

- Prefix: eight ASCII bytes `SIMLTOP\0`, followed by unsigned 16-bit big-endian version `1`.
- Header owner fields: immediately after the version, emit exactly three required, nonempty framed strings in this order: `SiteInstanceId`, `DefinitionId`, registered P8 `LocationId`. The `PlaceCount` follows these three fields.
- String framing: strict UTF-8 bytes, no BOM and no Unicode normalization; each string is unsigned 32-bit big-endian byte length followed by those exact bytes. Required semantic IDs are nonempty. Optional type IDs and root-parent values are empty strings.
- Place section: unsigned 32-bit big-endian count; records ordered ordinally by `SemanticId`. Each record is byte tag `0x50`, framed `SemanticId`, framed optional `TypeDefinitionId`, framed `ParentSemanticId`, then one `IsEntryPoint` byte (`0` or `1`).
- Connection section: unsigned 32-bit big-endian count; records ordered ordinally by `SemanticId`. Each record is byte tag `0x43`, framed `SemanticId`, `OriginSemanticId`, and `DestinationSemanticId`, four big-endian bytes of IEEE-754 binary32 traversal-cost bits, then framed optional `TypeDefinitionId`. Reject nonpositive or nonfinite cost values before encoding.
- Before hashing, reject empty/duplicate semantic IDs, missing or dangling parent/endpoints, parent cycles, malformed encodings, invalid graph structure, and count/length overflow. References resolve only to the exact unique semantic IDs. The private same-cut witness—not the digest—carries installed runtime owner, owner revision, census, and mutation epoch.

Reference vector for the encoder test: SiteInstanceId `site-001`, DefinitionId `definition-ruin-001`, registered LocationId `location-002`; places `entry` (no type, root, entry point) and `interior` (type `room-type`, parent `entry`, not an entry point); one directed connection `edge-entry-interior` from `entry` to `interior`, cost `1.0f`, no type. Expected canonical length is 177 bytes; hex `53494d4c544f5000000100000008736974652d30303100000013646566696e6974696f6e2d7275696e2d3030310000000c6c6f636174696f6e2d303032000000025000000005656e7472790000000000000000015000000008696e746572696f7200000009726f6f6d2d7479706500000005656e74727900000000014300000013656467652d656e7472792d696e746572696f7200000005656e74727900000008696e746572696f723f80000000000000`; expected SHA-256 `c9b5c43a95dec8abb8919fc8f5f7f41d7849268294e1fd743e57846b387900a4`. This vector is a design-time reference, not a product test; freeze it in the implementation tests before relying on the encoder.

#### Focused acceptance sequence

1. Compose the fixed existing unanchored City and one authored P10-A Ruin in a private draft, with their exact designated distinct registered P8 Locations. Cover missing/wrong owner, missing/aliased/unregistered/wrong Location, Ruin Site-anchor mismatch, and the swapped-valid-Location case. Genesis rejection leaves no partial draft.
2. Require directed Ruin-internal entry-to-required-interior reachability. Before seal and at each completed cut, validate exact populated membership, pinned owner-to-Location pairs, same-cut owner/revision/census witness, and topology digest. Post-genesis direct and guarded writes reject.
3. Inject internal P10-B store failure and later outer rollback; verify prior graph, indexes, revision, census, and seal state are restored exactly.
4. Run two pinned fresh sequences through Day 1–3. Equivalent graphs yield the same canonical bytes independent of enumeration order; semantic graph changes change the digest; invalid inventories fail closed. Confirm real same-owner Day 1→2 Market stock progression with matching revision/P12 census and coherent Day 3.
5. Keep the separate nonpersistent profile and its closed `geography/v1`, `cities/v1`, and `explorable-sites/v1` capabilities. Do not modify Daily-v1/P12. City-to-Ruin travel, persistence, population, and broader query infrastructure remain excluded.

**Next action:** begin CW-2 implementation only under a separate explicit implementation assignment, using accepted design `f6542c78b0eb8934db0f094388bb0775ffdc5825` and preserving the exact 6a4 baseline. Any implementation candidate still needs its own focused validation and independent exact-tip review. No build/test/Host/Atlas/Unity execution, promotion, or Phase closure occurred in this design checkpoint.

## Separate CW-3 status

- Population producer candidate: `e00b7146a2a158a2a55a4a061f73e14181d78755` / tree `a6194b13e7fbd8f09d3db9f4231299afb0223231`, based on 6a4. It is separate from CW-2.
- Existing Core report records focused producer validation as owner-reported 2/2; the exact invocation/retained run binding was not independently verified in that report. This does not establish production .NET 10 Host response-body conformance or paired Atlas qualification.
- The legacy daily-map-stock profile remains unchanged/default. Paired population-consumer qualification remains open.

## Validation and next action

- CW-2 build/tests/Host/Atlas execution: **NOT_EXECUTED**. This update is documentation-only.
- No Core product source was changed; no product candidate, promotion, or Phase closure resulted.
- P8-C exact-plan review: **PASS/no incompatibility**. Architecture General integrated exact-tip design review: **PASS/no findings** on `f6542c78b0eb8934db0f094388bb0775ffdc5825` / tree `ce4898c8931b20e0c023eac722df3d2b2cb0fb4c`. CW-2 implementation remains held pending a separate explicit implementation authorization.
