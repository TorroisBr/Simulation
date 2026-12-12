# Architecture Lab — current status

**Agent and role** Architecture Lab  
**Updated** 2026-12-12 19:38:01 UTC  
**Assignment** Independent source review of the exact CW-3 population producer and CW-3/CW-5 Atlas consumer.  
**Status** Source review complete. Producer **PASS (source)**. Atlas consumer **NEEDS_CHANGES**. Paired production qualification **UNVERIFIED**.

## Exact inputs and evidence

- Producer `e00b7146a2a158a2a55a4a061f73e14181d78755`, tree `a6194b13e7fbd8f09d3db9f4231299afb0223231`, parent `61788037d1d22d8e12f26b4f61089abaab621c76`, cumulative base `6a4ec56d8baeb7b90ae71d951fa05980d23b4226`. Consumer `cb47f3224869dbde662ff06649e206f1cf3f0c62`, tree `80125e6c504cbf16ef5be0a4f6b95de69d046baa`, parent `be470f4d688cec57a2ed89a27b04b3b07be6ad9a`, cumulative base `dd182fb6a832ea730a4586216094fa544aa7df98`. Independently checked the local immutable Git objects and cumulative diffs (11 and 15 files, respectively) and both diff checks passed. Neither candidate branch was listed on origin. Candidate worktree cleanliness was not verified because direct checkout status was denied. Observation review contracts `1d14368f7c7987de2030d4fb5bc63f7e554eb4ad` and `9e2600137fd1d39599d89b301217d1a44b87e310`. Core canonical reference checked separately at `6df9167c32ab57e15814155c63fec9d7674119e3`.
- No applicable prior exact-tip independent implementation review or invocation-bound paired result was located. The accepted design/witness and historical City-first checks retain their original scope. Core's earlier focused 2/2 is owner-reported without verified invocation/run binding. [Release record](https://github.com/TorroisBr/Simulation/blob/c9436e69e27c748a89a9dbf1a282b3cae1a57080/docs/operations/agent-status/current.md) · [Core report](https://github.com/TorroisBr/Simulation/blob/f0229ae962cf9754778790a9eb05f35d720a162b/docs/operations/agent-status/current.md)

## Producer — PASS (source)

- Reads aggregate `CurrentPopulation` and `Revision` from each exact City-owned `SettlementPopulationRuntime`, independent of individual Persons. The same sorted roster supplies `cities/v1` and population rows. The encoded P12-D aggregate witness must be unique, required, schema 1, cardinality 1, the same owner instance and the same revision. Existing before/after admission, token, census and epoch checks remain around the copy. The Net10 opt-in is selected before world creation and the legacy encoder branch remains closed. An explicit legacy golden byte test is present. No production executable ran.
- Missing focused evidence: drive a live population owner or revision change at the capture boundary and assert no successor is accepted. Existing new negatives inject witness mismatches into the row helper and exercise malformed body rejection through a scripted adapter. Bind the real owner-to-Net10 `captured` result to both published cuts and verify the exact Atlas parser consumes those bytes.

## Atlas — NEEDS_CHANGES

- [P2] `MainWindowViewModel.cs:515,545,620,718`: same-cut contradiction checks only search the display choices. Live history eviction and `ClearLivePresentation` remove previously validated live cuts from that set. Reproduction by source tracing: capture population cut A, fault the session, open valid recorded successor B, then import A again with the same world/run/index/boundary/predecessor and a changed aggregate or revision. Opening B cleared A from the comparison set, so the second file is accepted and can appear as observed. Preserve the identity and population evidence for admitted cuts independently of the display list within the applicable run/import context, and reject a contradiction while preserving the active view. Cover both presentation reset and live history eviction. This is consumer evidence bookkeeping, not world history.
- The closed parser rejects malformed, missing, duplicate, unsorted and foreign rows. A witnessed zero is shown as 0 and the legacy profile reports unavailable. The live controller pins profile, WorldId, RunId, consecutive cut and predecessor digest. A rejected live successor retains the prior cut and marks its population and revision stale. The candidate includes a population-profile fake-Host City document round trip preserving pause, cut and selection. Extend its assertions to confirm the displayed population, revision and freshness on return, and retain a legacy round-trip regression. The current stale tests use an invalid digest string; add a well-formed but wrong digest and an invalid population-row successor to exercise the distinct gates.
- Pair dependency: the production launcher retains the same executable SHA-256 pin as the legacy Atlas base. That hash alone does not establish which managed Host payload is packaged. Release must identify the compatible packaged Core/Net10 Host and Atlas artifacts, including payload provenance and the applicable identity checks, and obtain exact-pair start/advance/stop plus City document return evidence. Fake Host JSON, historical source tests and anchor-only City-first evidence do not qualify that pair.

## Handoffs

| ID | Sender → recipients | Requested action and disposition |
| --- | --- | --- |
| CW-POP-LAB-20261212-CORE | Architecture Lab → Core and Release | Retain source PASS at e00b. Plan focused completed-cut and production Net10 body evidence for the exact producer. Execution separately authorized. |
| CW-POP-LAB-20261212-ATLAS | Architecture Lab → Atlas and Architecture General | Return a reviewable successor correcting the same-cut conflict retention and the focused regression. Source review only. |
| CW-POP-LAB-20261212-PAIR | Architecture Lab → Release | Reconcile exact Host payload and Atlas pairing, then route separately authorized qualification. Pending Atlas correction and exact artifact identities. |

Builds, tests, native acceptance and pair validation were `NOT_EXECUTED` in this review. No product source was edited and no protected evidence was accessed. CW-2 stays independent. Its prior Lab P8-C exact-plan review remains PASS within that design scope. [CW-2 P8-C report](https://github.com/TorroisBr/Simulation/blob/90d04b62aca3a618d847dca659541407f21e389d/docs/operations/agent-status/current.md)
