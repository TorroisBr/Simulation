# Simulation Core extraction state

This file tracks unnumbered Core infrastructure checkpoints. It does not
change numbered Phase State or imply Phase readiness.

Architecture approval: `32358d2a0faf511e098c4f295a5132a4bfb8cfb2`.
Production base for CORE-A: `codex/phase12/canonical` at
`4cc31073f0ec6ba5c718084e4cebd6e914931d5d`.

## CORE-A — Calendar Shared Assembly

**Current status (2026-10-14):** the promoted TRX packager produced and privately compared the cold/warm .NET package; package integrity and privacy checks passed. The original candidate `f0bcb3e873fcf32df92c9dc3bc1a1ad20dae77d4` received exact-tip `NEEDS_CHANGES` because its validation record named a manifest hash matching neither the committed blob nor the Windows checkout. The current-base integration branch `codex/core/COREA-calendar-current-integration` was refreshed onto Core canonical `570b9f7c2718b79519b9a84b18e55748cc95ee35`, including the verifier correction. It corrects the representation-specific manifest hash while preserving CORE-A implementation, Unity test source, original run results and package bytes. The promoted CLI correction verifies both retained archives. The source-context comparison remains the recorded result from tool `c68ca7a9`; verification under the newer tool is archive-only because the package provenance identifies `c68ca7a9`. Exact-tip integration review passed at `3edc40af75eb4c442b55c398c9cf9309f474c1de`, and candidate `96135eb6a87e5217d169a56414a20d21e6649af6` (tree `51d0f26e90804fedf6e9dae7379342ac4e5c2405`) was promoted to `codex/core/canonical` on 2026-10-14. See the [CORE-A validation record](validation/COREA_CalendarSharedAssembly/VALIDATION.md) and [normalized TRX evidence record](validation/COREA_TRX_EVIDENCE_V1/VALIDATION.md).

- Preserved source candidate: `codex/core/CORE-A-calendar` at `f0bcb3e873fcf32df92c9dc3bc1a1ad20dae77d4`.
- Current-base integration branch: `codex/core/COREA-calendar-current-integration`, promoted from `codex/core/canonical` base `570b9f7c2718b79519b9a84b18e55748cc95ee35` as `96135eb6a87e5217d169a56414a20d21e6649af6` (tree `51d0f26e90804fedf6e9dae7379342ac4e5c2405`). Exact-tip integration review: `3edc40af75eb4c442b55c398c9cf9309f474c1de`.
- Calendar implementation commit: `e702cdf196703ead98d8d37ff818bd1c0d0219e4`.
- Parser remediation commit: `f725fa87c6d1259d822180b84856b747c9e02980`.
- Parser remediation tree: `bdb6b9b63532e780661477430099a835d2b4f086`.
- Scope: one engine-free `Simulation.Core` assembly for the existing calendar,
  date and age capability; Unity and .NET compile the same source.
- Promotion target: `codex/core/canonical`, promoted to `96135eb6a87e5217d169a56414a20d21e6649af6` after exact-tip review PASS.
- Numbered Phase canonicals were not changed.

The calendar implementation and test source remain unchanged by the parser
remediation. The first exact-tip review of `78011db2` found missing TRX run
identity/summary binding and an absent durable raw-report bundle. The parser
now requires and persists those fields; focused self-tests and a clean .NET
validation rerun pass. The first review's record is
`c4c73bae26ecbacdb9e761821f408534610622a2`. The fresh exact-tip review of
`2062e616` passed at `ad4d141d0ec00dee6b776d9373187173a330f0cc` and confirms
that the parser finding is resolved. The original reports remain protected locally because publication would disclose private run metadata. The normalized privacy-safe package recorded below provides complete public result evidence; its package-record hash correction remains under exact-tip review. The raw reports remain unmodified and private.

## CORE-B — Deterministic and Temporal primitives

Technical design candidate `d20c2352887184ccc964d7f9586407d00a727d32` received
independent PASS. Review record `96a7df8c2ebad6cf5ce3bfe2bde140f98c6e46dc`
is pushed. CORE-A is promoted in `codex/core/canonical` at
`96135eb6a87e5217d169a56414a20d21e6649af6`; the canonical used for CORE-B
current-baseline design was `c95752846a0ce0e1ebf985c4d79e0e17b02bb7af`.
After CORE-B promotion, the current remote Core canonical advanced to
`bb82446c279ef47cf0d18a371f4728b2be4090e3`. Current-baseline design
revalidation passed at review record
[`CORE_B_CURRENT_BASELINE_REVALIDATION_C957528.md`](reviews/CORE_B_CURRENT_BASELINE_REVALIDATION_C957528.md)
(`3eb18a6a09ee430e15b2d479c02031b221443fd8`). It confirmed the CORE-A
calendar/date dependency and no semantic drift, and authorized bounded CORE-B
implementation from c957. Its evidence-wording clarification is explicitly
nonblocking: complete privacy-safe normalized public reports and immutable raw
reports retained in protected storage satisfy the existing evidence policy.

Implementation candidate `codex/core/CORE-B-deterministic-temporal-c957` is
based on c957 and includes the durable current-baseline review record. The
DeterministicRandom and LogicalTimeline source moves, shared stable-key encoder,
SDK compile ownership, conserved shared tests and narrow P12 snapshot bridge are
implemented. SDK source-closure build passed; shared .NET suite passed 97/97
with cold/warm CoreValidation; focused Unity RNG/snapshot passed 17/17, focused
LogicalTimeline passed 38/38, ALL EditMode 3,085/3,085 and official Smoke 5/5.
The normalized ALL EditMode evidence package is verified. Filtered Smoke
remains privately retained because the supported packager rejects its
incoherent aggregate suite counts; its raw report was not modified. See
[`validation/COREB_DeterministicTemporal/VALIDATION.md`](validation/COREB_DeterministicTemporal/VALIDATION.md).
Independent exact-tip review passed for implementation/tooling candidate `15833b01830d0a8789803af0e28e0e5529ddf916` (tree `163c296a530c477a968f2326166cf62a7a26366f`). The review record is `79460dbffef35eeaa85f814e11e2a7b6a6bc894f` on `codex/core/COREB-CoreValidation-15833b-review`. A later docs-only correction aligned the committed archive and manifest filenames with the manifest's declared archive basename; exact-tip package review passed at `cea14011ea630f008b80b3d4f01968afe5546ca6` on `codex/core/COREB-ArchiveName-4276bc9-review`. It verified unchanged archive and manifest bytes and kept archive-only verification distinct from the earlier private original comparison.

CORE-B was promoted to `codex/core/canonical` on 2026-10-14 by fast-forward from `c95752846a0ce0e1ebf985c4d79e0e17b02bb7af` to `4276bc931c2119e22a0bebcec26b90c085aa9483` (tree `9c574eca02c85eba08096a94612e999ebfeb4aae`). Remote synchronization was verified at that exact SHA. The promoted checkpoint adds the reviewed CoreValidation evidence-directory/runtime-trace tooling to the reviewed CORE-B implementation; production and test source trees remain identical to candidate `3560f395`. The final cold/warm TRX package is `coreb-coldwarm-74920c53a6894ab1a1b7d942748a02b2.zip` (SHA-256 `b3c745f1c45acaf88397d325c6cc09ae45bfd37d11a2222b757b0b35ec7779a3`); its manifest is `coreb-coldwarm-74920c53a6894ab1a1b7d942748a02b2.manifest.json` (SHA-256 `16f6331cc36c0c01f953e2cda09d71139824bf4ef92ab710287e8e4d9f3e3044`).
## CORE-C — Market numerical capability

Technical design candidate `e80ae27cdf597e9f551fe94dd22827f59636712a` received
independent PASS after correcting the prepared-route callback count. Durable
review record `cb98d3e99c9491ce2c34278516272763333b271e` is pushed. CORE-C's
bounded implementation follows the documented CORE-A and P14-B dependencies.
Its candidate and exact validation are recorded in
[`validation/COREC_FiniteSource/VALIDATION.md`](validation/COREC_FiniteSource/VALIDATION.md).

## Historical readiness boundary before CORE-C implementation

**Historical snapshot:** the following readiness statements describe the
period after CORE-B promotion and before CORE-C implementation/promotion. They
are retained for traceability and are superseded by the later CORE-C and
CORE-D status sections below.

CORE-A and CORE-B are promoted. CORE-B passed design review,
current-baseline revalidation, cold/warm validation, package verification,
independent exact-tip implementation/evidence review, final docs-only package
review, and canonical fast-forward. It does not claim P12 readiness, capture
eligibility, or persistence compatibility.
CORE-C has an exact design PASS and current-baseline applicability PASS at
`8fa0408e481f457c153d7552eaed8ed5551cc612` (design PASS record
`cb98d3e99c9491ce2c34278516272763333b271e`). It can be scheduled after CORE-B
to serialize the shared Core package, test-project, Market and City integration
hotspots; CORE-B is sequencing, not a design or dependency blocker. The older
`WAIT_DEPENDENCY` and pending-review wording in the CORE-C design is superseded
by its current review records and this State. CORE-A and P14-B are promoted;
CORE-B is now promoted and the serialized integration window is clear. The
CORE-C checkpoint was `READY_FOR_IMPLEMENTATION` within the exact reviewed
P14-B extraction boundary. Its implementation candidate is
`codex/core/CORE-C-P14B-finite-source` at
`114e3a7ec9f794b2996305eb1d640a8a58ab1083` (full tree
`2359e06c25dc9f244fe48b653eb5ace9d9930583`), based on Core canonical
`bb82446c279ef47cf0d18a371f4728b2be4090e3` and P14 canonical
`09fcbe46ffb5a7d80377185692d550310debc110`. The tested source/input tip was
`b33a302f9b78e8f35ba0ea94bf7168e6ee94f86f` (tree
`170d95b3fa7fc73a069a472f029261e880680415`); later candidate commits add only
the validation record and evidence packages. The implementation commit is
`6355d37f416f88f90eb11ce6c8283c23d8acfb51` (tree
`b5ad86fd6114db106d7223e6e70da3bd5ff2b62c`).

Focused validation passed, .NET cold/warm passed 104/104 each, ALL EditMode
passed 3110/3110, official Smoke passed 5/5, and `git diff --check` passed.
The normalized .NET package was privately compared against the protected
originals; its archive and manifest hashes are recorded in the linked
validation record. The ALL EditMode package verified against its protected
source run. The separate Smoke package was rejected for an inconsistent XML
aggregate count; its original remains private and unchanged, and all five Smoke
cases are present in the verified ALL EditMode report.

Independent exact-tip implementation review passed with no actionable findings
for candidate `114e3a7ec9f794b2996305eb1d640a8a58ab1083` and tree
`2359e06c25dc9f244fe48b653eb5ace9d9930583`. Durable review record
`c04ec332eef29387463937c7153387d9b8728c75` is published on
`codex/core/CORE-C-implementation-review-114e3a7`; the record commit is a direct
child of the reviewed candidate and adds only the review document. The review
checked the complete base-to-candidate diff and exact validation references;
tests were not rerun during review. CORE-C was promoted to `codex/core/canonical`
on 2026-10-14 by fast-forward from `bb82446c279ef47cf0d18a371f4728b2be4090e3`
to `0e400bcf333ae7bfdb2d28287d2d40929b5774cf` (promotion-record tree
`cd0dbb289b21bcf6edb1782494f7e18536e93a0a`). The promoted code remains the
reviewed candidate `114e3a7ec9f794b2996305eb1d640a8a58ab1083`; the promoted
integration adds only the review record and factual State/validation updates.
Remote synchronization was verified. CORE-C extracts the bounded existing
Market price calculation and prepared finite-source production kernel; it does
not route P14-C mixed-source production through the Core kernel. No claim is
made about P12 readiness, equivalent .NET P12 continuation, P13, full world
hosting, or broader simulation hosting.

## TRX-EVIDENCE-v1 — shared .NET evidence packaging

**Status:** promoted as shared Core infrastructure. The latest reviewed
implementation commit is `b7535041a8aeb6e341fe35c6fcc465da48ce313e` (tree
`67b595da4c1337f4da29116cb4d3e791ada54d91`), promoted to
`codex/core/canonical` together with its review record at
`ba7c5c463a4754fe1f2b174b47fb6d79cdb30df5`. This is an additive correction to
the earlier promoted implementation `c555eb21c6f0f658dd851fbeda8d12ac59ddd18c`
(tree `274cb87538ca0038fd31c35457fd3f99d29ba48d`). The Core line remains based
on P12 production history. The bounded architecture and contract documentation
delta is from architecture canonical
`63d3b8352a450b27b9a5f593c4ea166c0343c59e`; the applicable validation policy
is the independently promoted `58157f9ac7bf573e9a4ed1b2d485a2db190e7c4f`.
The exact-tip independent review record is
[`INDEPENDENT_REVIEW_TRX_EVIDENCE_V1_B7535041.md`](../Tools/UnityValidation/INDEPENDENT_REVIEW_TRX_EVIDENCE_V1_B7535041.md)
on `codex/tools/trx-evidence-v1-review-b7535041`.

The latest correction requires cold then warm attempt order in both packaging
and archive verification, with a regression rejecting reversed equal-duration,
equal-exit attempts. Exact-tip validation passed: TRX synthetic tests 144
assertions, shared packager tests 64 assertions, Unity runner self-tests 33/33,
and `git diff --check`. Independent review reran those checks. Unity
EditMode/Smoke and .NET domain runs were not repeated because the change is
limited to evidence packaging and tests and does not change domain code, runner
behavior, fixtures, or execution inputs.

The reviewed pre-promotion package trial for CORE-A has archive SHA-256
`540026a1fe878a927bd2ba70c51dc5e03b87526f43f474467f60eb68cb5a43ed` (13,867
bytes). Exact-context comparison reported `originalComparisonVerified`; a
separate archive-only verification reported
`originalComparisonNotPerformed`, as required without private source context.
This trial was made before canonical promotion and is not the final CORE-A
evidence package.

**CORE-A evidence update:** the promoted TRX tool generated and privately compared the final cold/warm package. Its source identities, results and privacy boundary are recorded in `validation/COREA_TRX_EVIDENCE_V1/VALIDATION.md`. The old-base package candidate received `NEEDS_CHANGES` at `451ba62b1419a3936abcc28bc60f14eaa17eecfc` because its manifest-hash label matched neither the committed UTF-8/LF blob nor the Windows CRLF checkout. The current-base integration corrected the label to the committed blob hash and preserved the normalized report and archive bytes. Unity and TRX archive-only CLI verification passed under the promoted verifier correction. The prior private comparison under tool `c68ca7a9` remains the applicable source-comparison result; no comparison under the newer tool is claimed. Exact-tip review passed at `3edc40af75eb4c442b55c398c9cf9309f474c1de`, and the reviewed integration was promoted at `96135eb6a87e5217d169a56414a20d21e6649af6`. CORE-A makes no P12-A, P13, cross-build compatibility, or broader .NET hosting claim. CORE-B current-baseline revalidation passed; CORE-C current-baseline applicability passed at the cited review record and it is sequenced after CORE-B for shared integration hotspots.

### Unity CLI verifier import-order correction

**Status:** promoted to `codex/core/canonical` by commit `fb2189e41b4ebfe51146be5c4f85fc5c58270a75`.

The exact implementation candidate is `2bda6341f3c5e599064e10ccda569237b9aea445` (tree `f1d69e18dcf52e4f686116575fceb1729f53b59b`). It loads the TRX adapter before the Unity adapter so the shared CLI retains both command sets, and adds a subprocess regression that invokes the Unity `Verify` entry point. Independent exact-tip review passed at `7f0aeed1a036fe07dc6cd87f91b1c1652c099e8a` on `codex/core/TRXUnityVerifierImportFix-review-2bda6341`.

Exact-tip validation passed: TRX evidence suite 144 assertions, Unity evidence packager suite 65 assertions (including the real CLI regression), Unity runner self-tests 33/33, and `git diff --check`. Archive-only CLI verification of the retained Unity package passed with archive SHA-256 `ad99dea856aac26d94fec35c970ab8e9142dc77f9f7e95a3bcc0a89ffdd0c614`. The retained TRX package also passed archive-only CLI verification with `originalComparisonNotPerformed`. The earlier `originalComparisonVerified` result belongs to the promoted `c68ca7a9` tool and remains a separate preserved result. This correction does not alter simulation behavior or package contents.

## CORE-D — shared finite-source runtime and Lab host

**Status:** promoted to `codex/core/canonical` at candidate commit
`45f80689acceebdbe7e56565640a970142ec43a3` (tree
`1ddae66b757fb44466d0581afb5be3f9faf43f57`) on 2026-10-14. This is the bounded
shared finite-source runtime and Lab-host slice described below.

The candidate branch is `codex/core/CORE-D-implementation`. Its implementation
commit is `e83ea3ba7c9cbddf76280f20e12785ce82383e43`; the exact validated
source/tooling commit is `e53857e3f157def116136001e78af97e64ff50cb` (tree
`cf63c3db6054f749a82c631ea85c7e216001cf04`). The final candidate tip adds
validation records and corrected manifest digest labels only. The `Assets`, Core package,
`src`, `tests`, and `tools/Simulation.Lab` trees remain identical between those
commits. The implementation composes the promoted CORE-C finite-source kernel
through one immutable Core scenario runtime, reuses it from the Unity adapter
and fixed .NET Lab host, and keeps P12 Daily-v1 and P14-B admission boundaries
unchanged.

Exact-source validation passed .NET Core cold/warm 113/113, the combined Lab
cold/warm deterministic scenario, the standalone locked Lab runner, focused
Unity `FiniteSource` 41/41, ALL EditMode 3,120/3,120, official Smoke 5/5, and
the existing Core validation self-tests. The `.NET` cold/warm reports were
packaged and privately compared under the promoted TRX evidence tool;
context-bound and archive-only verification passed. ALL EditMode was packaged
and verified with the existing Unity evidence tool. The initial exact-tip
implementation review found only stale prose hashes for the two committed JSON
manifests; its record is `8ff0e76a45b482e28d79dafe177c51c17d529021`. The
corrected documentation-only successor `45f80689acceebdbe7e56565640a970142ec43a3`
received independent exact-tip applicability PASS at review record
`271bdfff6327e4568045531a411a421f8e46f463`. Run IDs, source identities,
hashes, and exact Lab output are recorded in
[`CORE-D validation evidence`](validation/CORE_D_ScenarioLab/VALIDATION.md).
The previous ALL EditMode package and manifest remain preserved unchanged.

These results do not claim an equivalent P12 continuation host, P12/P13
readiness, full P14-B City daily economy, persistence, cross-build compatibility,
or a public extension surface. The P12 Daily-v1 owner inventory and admission
contract are unchanged; this does not create a .NET continuation host or reopen
the closed P12 profile.

## Current Core extraction readiness — 2026-10-14

At the verified `codex/core/canonical` base
`158cc6f5663c5561a04ddafc623bac7bb41f6c38`, CORE-A through CORE-D were
promoted. CORE-D adds the bounded shared finite-source runtime and fixed Lab
host described above.

CORE-E remains the architecture-defined collection of individually reviewed
domain closures. The current canonical history contains no next CORE-E
checkpoint handoff or candidate design, so no additional domain extraction is
implementation-ready from this State alone. CORE-F remains blocked on the exact
selected Daily-v1 owner/definition/runtime closure and its own host design;
P12 closure and CORE-D do not satisfy those prerequisites. CORE-X remains
deferred pending an explicit compatibility scope and design. These extraction
readiness limits do not change numbered Phase status or authorize profile growth.

## CORE-F current-base owner and asset audit — 2026-10-14

The CORE-F Daily-v1 host design was authored against Core canonical
`6950f596cab9f96921290e24a9aeb091229dcc6d`. Its current-base review classifies
the change to `032259b4177a24ee4c0c536919f65e052cef9572` as
`BASE_DRIFT_ONLY`: CORE-E adds the bounded `PersonId` and demographic-policy
sources, but does not change the selected P12 owner-family inventory,
cardinality rules, codecs, staged restore, or admission contract. The design
requires docs-only baseline and dependency corrections followed by a fresh
independent review; the original old-base branch is not itself a current-base
candidate.

The current owner-family inventory contains 89 family rows: 61 fixed families
(48 Required and 13 ExplicitlyEmpty), plus 28 dynamic families (22 per-NPC,
four per-City, one non-Person-NPC residence, and one Person life/residence).
The 39 authored asset Git blobs in the existing
inventory match the inventory's recorded source identities. These counts and
blob matches establish contract-key and authored-source provenance only. They
do not prove post-resolution effective Unity values, a complete owner-to-live
instance map, or parity between Unity-resolved definitions and a .NET input.

The refreshed SDK project explicitly compiles 14 shared Core sources: the
previous 10 CORE-A through CORE-D sources, `PersonId`, and the three promoted
CORE-E demographic-policy sources. The selected Daily-v1 owner codecs,
SimulationRuntime, bootstrap graph, effective-definition resolver, and staged
restoration host remain Unity-owned; the current Core project is not a .NET
Daily-v1 host.

Implementation readiness remains `WAIT_DEPENDENCY`. The audit found existing
owner providers, revision sources, runtime operation boundaries, and Unity P12
capture/restore behavior, but their presence does not establish complete
supported-writer coverage, direct/nested mutation-to-revision mapping, or
runtime-wide epoch invalidation for every admitted owner. Effective-value
parity, complete live owner/cardinality binding, dynamic membership closure,
the complete writer/revision/epoch matrix, Core-owned runtime composition, and
same-build .NET restore/continuation validation remain unproven or absent.
The Unity P12 implementation and its evidence remain valid for Unity; they are
not relabeled as .NET host evidence. No P12 profile expansion or numbered
Phase status change is implied. CORE-X remains deferred.

## CORE-E — deterministic demographic policy (promoted 2026-10-14)

**Status:** the bounded deterministic demographic-policy closure is promoted to
`codex/core/canonical`. The canonical fast-forward was from
`6950f596cab9f96921290e24a9aeb091229dcc6d` to the exact-tip review record
`032259b4177a24ee4c0c536919f65e052cef9572`; the reviewed implementation and
validation candidate is `12d5b203eec15dd70909e0e16093b77d92650622` (tree
`ac50869d65b35228c7c8b927fc56e466f9a9a7e4`). Its tested implementation commit
is `2dcd4933f214d797d4e064b6cea26cdbe5bd5cba` (tree
`17543d1f9f318a77b5e6155f64c62d769e6b6557`). The independent exact-tip
implementation/evidence review is recorded in
[`CORE-E review`](reviews/CORE_E_DEMOGRAPHIC_POLICY_IMPLEMENTATION_REVIEW_12D5B20.md).
The implementation validation is recorded in
[`CORE-E validation`](architecture/SIMULATION_CORE_E_IMPLEMENTATION_VALIDATION.md).

The slice moves the existing deterministic demographic sampler and aggregate
birth/death policy, their required contracts, and `PersonId` into the shared
engine-free Core assembly; Unity calls the same moved implementation. The narrow
`AggregateDemographyContext` constructor accessibility change is the only
behavior-facing API change. Population mutation, receipts, daily coordination,
owner state, and P12 continuation authorities remain in Unity and unchanged.
CORE-E remains a collection of separately bounded closures, not a claim that
all demographic or population systems are portable.

Validation passed the required shared characterization and Unity regressions:
ALL EditMode 3,132/3,132, official Smoke 5/5, and the unchanged LongRun suite
7/7 (including the original 100-, 1,000-, and 5,000-day cases). The normalized
.NET cold/warm package passed 125/125 in each attempt and was privately
source-compared with `originalComparisonVerified`; the locked Lab cold/warm
regression passed. The result-only archive SHA-256 is
`4b74838a29be7fbe63eb83aaff2dc8e015e54931c6011a4cd09dae89d827628f`; its
manifest SHA-256 is
`72bdcb177ca05af1caa5f51a7e9dfe2e928e7fc51842ee668dd3a17f051f91e1`.
Protected Unity originals and private .NET source context remain outside the
public package.

This promotion does not deliver a population owner, natural-mortality query,
headless world advance, full Daily-v1 .NET host, new save profile, or cross-host
save compatibility. It does not change any numbered Phase or P12/P13 readiness.

## Current Core extraction readiness — refreshed after CORE-E

This entry supersedes the older readiness snapshot above. At the promotion record
`032259b4177a24ee4c0c536919f65e052cef9572`, CORE-A through CORE-E have their
recorded bounded promotions; CORE-E is only the demographic-policy slice
described above. The promoted architecture baseline is
`7166ed088483c69d37300b4f12528ebb4b27be84`. CORE-F remains
`WAIT_DEPENDENCY` on the exact selected Daily-v1 owner, effective-definition,
and runtime closure, despite its authorized technical-design work; live owner
bindings and complete supported-writer/revision/epoch evidence remain
prerequisites to implementation readiness. CORE-E does not close that
dependency. CORE-X remains deferred until
its separate compatibility scope and design are approved. This refresh changes
no numbered Phase status and authorizes no profile growth.


## CORE-F WP2-Persistence bounded delivery — 2026-10-15

**Status:** VALIDATED_CANDIDATE, eligible for immediate autonomous bounded
promotion after refreshed remote/fast-forward preflight. This entry is the
factual preflight record; canonical delivery is established by the canonical
ref containing the reviewed candidate and this documentation-only successor.

- Production base: `8ea3b47e9ab1be9ab3fe6261a73dc33fece8cd8f`.
- Approved prerequisite architecture: `4da844dee0c69fdf66562590fa96cc728fc86bf7`.
- Independently validated integration candidate:
  `fb48bea45ee2425fa706e356641d768b9d29f278`.
- Exact tested production/test source:
  `50976a358e3563be3dcd37404ccd9d511d6855ff`.
- Independent review: `reviews/CORE_F_WP2_PERSISTENCE_FINAL_REVIEW.md`.
- Validation: `validation/CORE_F_Persistence/VALIDATION.md`, complete final
  taxonomy ALL and cold/warm result packages, protected unchanged originals.
- Gates: .NET 153/153 cold/warm, locked Lab PASS, Unity focused269/269,
  ALL3163/3163 including seven original LongRun cases, official Smoke5/5,
  base diff-check PASS. No nonpassing cases; source/input identities verified.

The package supplies shared descriptor-v1/wire, the approved bounded v2 value
and admission taxonomy, numeric probe identity and one atomic byte-slot kernel.
Unity retains v1 same-build/current-host wrapper authority and its existing
slot/signatures/results. Canonical v2 rejection is exercised before owner staging.
No owner/runtime host or cross-host compatibility is claimed.

Dependency refresh: WP2 delivery satisfies Values' persistence integration edge;
Values still needs its complete independently constructed164-field value parity,
final two-host gates and independent review. WP1-Owners remains an independently
executable test/evidence package with no new owner implementations. Concrete
selected-owner/runtime/restore source closure and real .NET continuation remain
CORE-F dependencies. Full CORE-F remains WAIT_DEPENDENCY; CORE-X DEFERRED;
closed P12 contracts and all numbered canonical branches remain unchanged.


## CORE-F prerequisite promotion refresh — 2026-10-15

WP2-Persistence is **PROMOTED** at Core canonical
`84b66da69be896f0db347b940d9e464cfaa1c4f2`; local/remote synchronization was
verified. This factual marker supersedes the conditional WP2 preflight status
above. Its exact source, review and complete final packages are unchanged.

WP1-Owners is **VALIDATED_CANDIDATE**, eligible for autonomous bounded promotion
following immediate refreshed-ref/fast-forward preflight and docs-only applicability.

- Independently reviewed candidate:
  `026ebf82f5bb8164036238bc2878bb30f5c2e379`.
- Tested source: `6441c18374eb2b6bacb7238be442ac52d73e0b8f`.
- Review: `reviews/CORE_F_WP1_OWNERS_FINAL_REVIEW.md`.
- Evidence: `validation/CORE_F_OwnerClosure/VALIDATION.md`, complete normalized
  ALL archive and unchanged protected originals.
- Gates: focused owner1/1, ALL3164/3164 including original seven LongRun cases,
  official Smoke5/5, diff-check PASS. Unchanged91 SDK inputs preserve WP2
  .NET153/153 cold/warm and locked Lab applicability; no .NET live graph claim.

The package closes the selected89-family owner-binding/writer/capture/target
migration evidence baseline and24 currently composed operation-route mapping.
It changes no production owner, scope, P12 guarantee or profile. The source-bound
P8 witness was captured before Values production changes from the existing runtime.

Current dependency DAG: A-E promoted -> Values; closed P12 -> Owners and
Persistence; Persistence promoted -> Values canonical integration edge satisfied;
Values plus Owners plus Persistence -> concrete selected-owner/runtime/restore
source closure -> real .NET host/continuation/parity -> full CORE-F. Values still
requires independent fixed164-field fixture parity, final two-host gates and final
review. The source-closure design can be prepared from actual APIs but cannot be
marked executable from a guessed transitive source list. Full CORE-F remains
WAIT_DEPENDENCY; CORE-X DEFERRED; numbered canonical branches remain unchanged.


## CORE-F WP1-Values validated completion — 2026-10-15

WP1-Owners is **PROMOTED** at `8fc975631db0d4e53fa58c490c752fb79d209b0e`;
WP2-Persistence remains **PROMOTED** at
`84b66da69be896f0db347b940d9e464cfaa1c4f2`. Local/remote sync was verified.
These actual deliveries supersede the earlier conditional promotion entries.

WP1-Values is **VALIDATED_CANDIDATE**, eligible for autonomous bounded promotion
once the immediate refreshed-ref/fast-forward and docs-only applicability gates pass.

- Reviewed candidate: `925c58d9cb529db5a7a62f3746a38c9d8ce32481`.
- Executed source: `e2184090f0803a2b0ede16d00da0742189fab9be`.
- Review: `reviews/CORE_F_WP1_VALUES_FINAL_REVIEW.md`.
- Full final evidence: `validation/CORE_F_Values/VALIDATION.md`, aligned cold/warm
  and typed ALL packages,132-row source ledger and protected unchanged originals.
- .NET169/169 cold/warm, fresh locked Lab PASS, actual typed2/2, focused340/340,
  ALL3169/3169 including7 original LongRun cases, official Smoke5/5, diff-check PASS.
- Independent exact source verification:132 SDK inputs,107/107 shared raw hashes,
  all1,635 Unity inputs and both exact typed case results verified.

The package supplies the five-file engine-free configuration closure, complete
copied164-field selected definitions, independent constructor/value parity,
shared P9 identity and shared closed P12 catalog encoding with Unity adapters.
The real WP2 dependency is satisfied; no P12/profile/host compatibility expansion.

DAG refresh: A-E and Persistence -> Values (delivery ready); closed P12 -> Owners
(delivered); Values + Owners + Persistence -> exact shared owner/runtime/restore
source migration -> actual net8 host -> complete same-host .NET continuation and
matched authoritative cross-host execution proof. Full CORE-F remains
WAIT_DEPENDENCY on those actual capabilities, not another abstract owner inventory.
A bound compile graph identifies303 runtime+restore source nodes including a
191-file runtime/domain/census SCC; it is source design evidence, not permission
to move303 files unchanged or admit unselected state. CORE-X stays DEFERRED.
No numbered canonical branch or unrelated worktree was changed.


## CORE-F prerequisites promoted — final factual marker (2026-10-15)

All three approved prerequisites are **PROMOTED** on `codex/core/canonical`:

| Package | Exact bounded promotion SHA |
|---|---|
| WP2-Persistence | `84b66da69be896f0db347b940d9e464cfaa1c4f2` |
| WP1-Owners | `8fc975631db0d4e53fa58c490c752fb79d209b0e` |
| WP1-Values | `c69fcf471be7c73c3b63b539d0ae5e659cb9e029` |

Each was independently reviewed, passed its required gates, and was promoted by
an additive fast-forward after refreshed preflight. Local/remote equality was
verified at each SHA. This actual delivery marker supersedes earlier conditional
eligibility entries; historical records, diagnostics and source identities remain.
The Values promotion includes only its approved implementation and reviewed
validation/review/State successors. Final run sources are unchanged by this marker.

Effective-value parity and the selected Unity owner evidence baseline are now
delivered, as are shared descriptor/wire/atomic storage. Full CORE-F remains
**WAIT_DEPENDENCY** on actual shared selected-owner/runtime/restore source closure
and the real net8 host continuation/comparison proof. The bound303-file source
closure and precise Unity/numeric/serialization inversions inform the next bounded
technical design; static compilation alone is not a .NET execution result.
No new product/architecture choice has been identified. No arbitrary profile,
P12 guarantee, cross-host save or CORE-X scope is admitted by these promotions.
P12 canonical remains `4cc31073f0ec6ba5c718084e4cebd6e914931d5d`;
architecture policy remains `4da844dee0c69fdf66562590fa96cc728fc86bf7`.


## CORE-F source-preparation architecture adopted — 2026-10-15

Production base: `fff5cca0297ce5af346a264b7fa2e2e37be587b0`.
Promoted architecture: `758d4eaf7022e09f4b106ef25b390d14d6b55f7a`.
This successor imports only the new reviewed documentation/evidence delta and
refreshes planning; it changes no executable source or validation input. The three
prerequisite promotions and their final exact-source reviews/packages above remain
current: Persistence84b66da6, Owners8fc97563, Valuesc69fcf47, all PROMOTED.

[Exact Master design handoff](architecture/CORE_F_SHARED_RUNTIME_SOURCE_MASTER_HANDOFF.md)
and [independent assessment](architecture/CORE_F_SHARED_RUNTIME_SOURCE_REVIEW.md)
are canonical architecture and imported here. The source/readiness assessment
passed independent review; only the finite next compatibility design/evidence wave
is READY_FOR_TECHNICAL_DESIGN. Full CORE-F and production runtime/restore source
migration remain WAIT_DEPENDENCY, not READY_FOR_IMPLEMENTATION.

The next authorized work captures original Unity frozen-payload and numeric
compatibility evidence, fixes exact engine-free APIs/access/source cuts and receives
independent technical review before port dispatch. The329-node application graph
and separate Core API/source-reference inventories identify real dependencies;
they are not303 unchanged source moves, owner/profile admission or .NET runtime
proof. No original implementation source or evidence is invalidated by this
compatible documentation-only refresh.

DAG: A-E + promoted Values/Owners/Persistence -> bounded compatibility/source-cut
design -> reviewed actual selected owner/runtime/restore migration -> fixed net8
host using the same runtime -> complete same-host T/T+1/T+2 continuation and
authoritative execution comparison -> CORE-F bounded promotion. The required
89-family/24-route matrix, completed token/epoch/lease and failure atomicity
remain intact. CORE-X stays DEFERRED; no cross-host/build save promise, new P12
scope, P13 readiness or numbered-phase reopening/lock follows.

The architecture promotion was docs/evidence-only and fast-forward, independently
reviewed at758d4eaf and verified local/remote. This Core adoption requires the normal
independent exact-tip docs-only applicability, diff/link/privacy check and fresh
fast-forward preflight. Existing final .NET169/169 cold/warm, locked Lab PASS,
Unity typed2/2, focused340/340, ALL3169/3169 including7 original LongRun cases,
and Smoke5/5 remain their original run results; they are not new host evidence.
No routine human decision remains for the next bounded technical-design wave.


### Core source-preparation adoption — independent applicability

Independent Luna reviewer `/root/wp2_final_review` passed exact Core adoption
`e8b2343e525a1965cc1064c09a92d5b646606041`:13 imported artifact blobs match
promoted architecture758d4eaf exactly, and all16 changed paths are documentation.
The reviewer confirmed no executable-input differences between executed source
e2184090, production basefff5cca0 and this adoption in the relevant source/test/
Tools/profile roots. All original final validation remains applicable; no new run
or .NET full-world proof is claimed. Diff-check and handoff/review links passed.
This State-only successor records that independent PASS and requires unchanged
metadata applicability plus immediate safe fast-forward preflight, without another
routine user gate. Exact canonical delivery is established by the containing
commit on `codex/core/canonical`; architecture and numbered-phase refs are separate.


## CORE-F Shared Runtime Source design adoption — 2026-10-15

This State successor adopts the independently reviewed compatibility design into
Core canonical. The architecture design promotion is current at
[`codex/architecture/world-identity-projection` `bec3998f697f362944aa5b551d45998145f4e67e`](https://github.com/TorroisBr/Simulation/tree/bec3998f697f362944aa5b551d45998145f4e67e).
The Core design/evidence candidate is `codex/core/CORE-F-Shared-Runtime-Design-652ac7b`
at `781cfb71f43bd80d781aaf7a678495ad4e7cdc46`, based on the current Core canonical
`652ac7bf02943cf6160fd27f271a781db70657c5`. The reviewed technical-design SHA-256
is `36137D97DDBB633ECDE6C82E5EE1F7B60ED98F5457781B506531E254DECDE2FE`; its
independent design review is `PASS` in
[`TECHNICAL_DESIGN_REVIEW.md`](validation/CORE_F_SharedRuntimeSource/TECHNICAL_DESIGN_REVIEW.md).
The exact-tip candidate review and its docs-only successor review are recorded in
[`CANDIDATE_REVIEW.md`](validation/CORE_F_SharedRuntimeSource/CANDIDATE_REVIEW.md).

The accepted Unity oracle is run `d8b4c40e04ab466a9c56fdf6e5f5361d`: Unity
6000.3.9f1, Test Framework 1.6.0, unfiltered EditMode 3,173/3,173 with zero
failures/skips/inconclusive. The integrated Editor fixture SHA-256 is
`B0713750A006BBF1A5B75AD70EE183CF3CD0A2581D940DF49335B2037B70D5B5`. Current
public evidence rehashes to the reviewed identities: manifest
`75652F63593191509DFC9E5E3B2F2C277657BAD4BF33B33D2E3D581CDC2AC80B`, archive
`D930CA6E929ABBBDF14508C245363FE700F519CE4A6032CEB895233596520B9B`, capture
records `95E3912A43712693CF6EF68CF22E306A770B53A51818B0D6123842F6FA1D7A44`,
and the 172 numeric vectors `2A5D2C653CEC82421936939A0FFBABABBB2F12B8834AFA645B890D884DEAF2F1`.
The prior independent design review verified the original XML/log comparison
against the protected run manifest and the 247 captured outputs. This adoption
relies on that existing attestation and the unchanged, hash-verified public
package; the protected raw XML/log were not reopened in this orchestration run,
so this record does not claim a new original-report comparison.

The reviewed design's readiness matrix records its status at design review time
(`CORE_CANONICAL_ADOPTION_PENDING`) and is superseded by this current State. The
active Master instruction explicitly authorizes the next bounded compatibility
extraction after this Core adoption; implementation authority comes from that
instruction, not from architecture promotion alone.

- **READY_FOR_IMPLEMENTATION:** the closed typed P18-D `Plan`/`Edge` Core codec
  values/API and golden tests, using the exact captured JSON bytes and reader
  outcomes; and the selected numeric compatibility helper overloads with the
  complete reviewed 172-vector/domain set. Keep each implementation within the
  shared `Simulation.Core` package and existing explicit .NET source/test links.
- **WAIT_DEPENDENCY:** switching `P18DCommercialSharingBoundaryStepProvider`
  to the shared codec until the Core codec candidate passes its .NET and Unity
  parity/rejection gates and independent exact-tip review.
- **WAIT_DEPENDENCY:** selected owner migration, shared runtime/restore, and a
  real .NET Daily-v1 host until the full per-owner source/writer/epoch/export/
  hydration/relationship closure and serialized composition gates are satisfied.

The first implementation does not change P12's same-build/current-host
`UnityBootstrap-Daily-v1` contract or add a save format. It does not move owners,
rewrite causal bytes, close full CORE-F, establish CORE-X or P13 readiness, or
change numbered-phase branches. Full CORE-F remains **WAIT_DEPENDENCY** on the
actual selected owner/runtime/restore source closure, host composition, detached
restoration, and exact .NET continuation/parity proof. CORE-X remains **DEFERRED**.

## CORE-F — Shared Runtime Source compatibility extraction (2026-10-15)

The Core-canonical adopted design has implementation candidate `6431fad3bc94263d2db5699706bdf185683b0f76` (source tree `4cdae296cc2fa84e26d48b38636ed9a9647cab06`), based on Core canonical `b8962cbc8a390c735858ac77b6fdf8e50cfaea8b`. It extracts the approved typed payload codec and selected numeric compatibility helpers into the shared engine-free Core source path with Unity/.NET tests. Scope excludes provider switching, owner migration, runtime, P12 persistence changes, restoration, and host composition. Full evidence is in [`CORE-F compatibility validation`](validation/CORE_F_SharedRuntimeSource/IMPLEMENTATION_VALIDATION.md).

.NET cold/warm validation passed 171/171 each. Unity 6000.3.9f1 / Test Framework 1.6.0 unfiltered ALL EditMode passed 3,175/3,175 with stable complete inputs. The final input-bound Unity package is `core-f-compat-6431fad3-unity-all-inputbound.zip` (SHA-256 `ee56efbee92816320dd681911764e1418ba02815d95313bd2d8d070c7421aa13`); the .NET TRX package is `core-f-compat-6431fad3-cold-warm.zip` (SHA-256 `6917029217d029e4bf7c8f752aced893bdf0a4a476cd242eec5ab539d05ec878`). The complete Unity report includes the two focused parity cases and all five Smoke cases. Filtered executions also passed, but their standalone XMLs are not packaged because the fail-closed verifier detects stale parent-suite aggregate counts; no XML was changed or accepted as normalized evidence.

The implementation candidate received independent exact-tip review PASS at candidate tip `1057f52eb2165421f05d8c9f0b25403719de6c83`, against Core canonical base `b8962cbc8a390c735858ac77b6fdf8e50cfaea8b`. The reviewed code remains `6431fad3bc94263d2db5699706bdf185683b0f76` / tree `4cdae296cc2fa84e26d48b38636ed9a9647cab06`; subsequent candidate changes are documentation/evidence only. The first review finding about omitted CSV fixture inputs was resolved by the extra-input sidecar and final full run, then independently rechecked. The durable review record is [`IMPLEMENTATION_REVIEW.md`](validation/CORE_F_SharedRuntimeSource/IMPLEMENTATION_REVIEW.md). The candidate is a validated bounded checkpoint awaiting canonical promotion preflight. CORE-F remains WAIT_DEPENDENCY for provider switch, selected-owner extraction, shared runtime/restore, and .NET host. This candidate does not close CORE-F, change P12, or establish CORE-X/P13 readiness.

The reviewed design contains one prose discrepancy about null object rows in the runtime roster versus the hash-bound Unity capture. This candidate follows the captured output and leaves provider behavior unchanged; reconcile the design prose and verify the capture before a provider switch.

### Unity fixture-input identity remediation

An initial independent review found the Unity snapshot omitted the three CSV oracle fixtures consumed by the new parity tests. The finding was addressed without changing code/tests: final run `17bfb6a506ee456f8aeb7d8ed77f5b45` passed ALL EditMode 3,175/3,175 with stable inputs, and the committed extra-input sidecar binds each fixture's pre/post hashes and Git identity to the run. The final verified result archive is `core-f-compat-6431fad3-unity-all-inputbound.zip` (SHA-256 `ee56efbee92816320dd681911764e1418ba02815d95313bd2d8d070c7421aa13`). Independent exact-tip review then passed as recorded above. No provider switch or broader CORE-F readiness is claimed.

## CORE-F compatibility slice promotion — 2026-10-15

The bounded codec and numeric-helper implementation/evidence candidate was
promoted to `codex/core/canonical` by fast-forward from
`b8962cbc8a390c735858ac77b6fdf8e50cfaea8b` through
`6b2364cc500a32a68cef7edc39ff508a0d68dff0`. Remote refs were refreshed before
promotion; candidate ancestry, exact source tree, package hashes, and
`git diff --check` passed. The exact implementation is `6431fad3bc94263d2db5699706bdf185683b0f76`, tree
`4cdae296cc2fa84e26d48b38636ed9a9647cab06`. Independent implementation review
passed for exact candidate `1057f52eb2165421f05d8c9f0b25403719de6c83`; the
independent review of docs-only successor `6b2364cc500a32a68cef7edc39ff508a0d68dff0`
also passed and verified unchanged code/test blobs, evidence identities, scope,
and protected-file boundaries. See
[`implementation review`](validation/CORE_F_SharedRuntimeSource/IMPLEMENTATION_REVIEW.md).

The final evidence remains .NET CoreValidation cold/warm 171/171 each and Unity
6000.3.9f1 / Test Framework 1.6.0 ALL EditMode 3,175/3,175. The Unity full
report contains the two codec/numeric parity cases and all five Smoke case
identities. Final package hashes are recorded in the linked validation and
review records; the input-bound Unity archive is
`core-f-compat-6431fad3-unity-all-inputbound.zip` and the .NET archive is
`core-f-compat-6431fad3-cold-warm.zip`. No new test run or original-XML
comparison is claimed by this docs-only promotion record.

This promotion delivers only the shared typed frozen P18-D `Plan`/`Edge` codec,
selected Unity-compatible numeric helpers, and their shared .NET/Unity tests.
The Unity provider, owner authorities, `SimulationRuntime`, P12 persistence,
restore, and host composition are unchanged. P12 remains closed only for its
accepted same-build/current-host `UnityBootstrap-Daily-v1` profile; this slice
adds no P12 profile/save guarantee. CORE-F remains open and
`WAIT_DEPENDENCY`.

## CORE-F readiness refresh after compatibility promotion — 2026-10-15

- **PROMOTED:** the reviewed codec and numeric-helper compatibility foundation
  above.
- **WAIT_ARCHITECTURE_RECONCILIATION:** the P18-D provider call-site switch.
  The canonical design says a JSON null element in `runtimeRoster` remains a
  null row (`docs/design/CORE_F_SHARED_RUNTIME_SOURCE_TECHNICAL_DESIGN.md`,
  “Frozen P18-D payload codec”). The hash-bound capture CSV for run
  `d8b4c40e04ab466a9c56fdf6e5f5361d` instead records sequence 18 as
  `roster=len=1[runtimeId=~,personId=~]`; the current Core codec intentionally
  matches that captured default-object behavior, and the existing provider
  rejects the incomplete row before owner mutation. The capture row and source
  were inspected here; this is not a new claim of raw-report comparison. The
  design owner must reconcile the prose before provider switching. No production
  behavior or design meaning was changed by this promotion.
- **WAIT_DEPENDENCY:** owner-group extraction, shared runtime/restore
  composition, and the .NET Daily-v1 host still require complete selected-owner
  source/writer/epoch/export/hydration/relation closure and serialized
  composition evidence. Full CORE-F remains `WAIT_DEPENDENCY`; CORE-X remains
  `DEFERRED`.

The dependency edges are unchanged: promoted Persistence/Owners/Values plus the
closed P12 contract support the compatibility foundation; the provider switch
depends on design reconciliation; selected owner/runtime/restore extraction
depends on complete owner-group closure; and the .NET host, detached restoration,
and exact T/T+1/T+2 continuation parity follow that source closure. No numbered
Phase, P12, or P13 readiness changed. Protected ProjectSettings edits and the
untracked superseded oracle package remain untouched.

## CORE-F null-roster reconciliation adopted; provider switch ready — 2026-10-15

The current architecture canonical is
`4b69e43516b3fc548611ce704ef45af9e54e3d0e`. Its independently reviewed
reconciliation is imported in
[`CORE_F_NULL_ROSTER_PROVIDER_SWITCH_MASTER_HANDOFF.md`](architecture/CORE_F_NULL_ROSTER_PROVIDER_SWITCH_MASTER_HANDOFF.md)
and [`CORE_F_NULL_ROSTER_PROVIDER_SWITCH_REVIEW.md`](architecture/CORE_F_NULL_ROSTER_PROVIDER_SWITCH_REVIEW.md).
The Core technical design now records the hash-bound Unity observation for
`runtimeRoster:[null]`: decode succeeds with one non-null roster member whose
two IDs are null, and the provider separately rejects that incomplete member
before preparation or authoritative mutation. This supersedes the earlier
`WAIT_ARCHITECTURE_RECONCILIATION` status above; it does not change the codec,
admission rule, or original oracle evidence. The amended Core technical design
has SHA-256 `91bbeabf249a5ec77d47fa7c975c6ad9ed9eff01c97ecefff1c60fa59fd21b6f`;
the original adopted design/review and protected Unity oracle identities remain
unchanged historical evidence.

**READY_FOR_IMPLEMENTATION** on Core canonical
`64610d6c4a5cfaec2c9e14fdb70b5e7ed5d5aeaa`: switch only the P18-D Unity
provider's frozen Plan/Edge encoding and decoding call sites to the promoted
`P18DCommercialSharingCodec`, using lossless private DTO conversions. Preserve
raw activation-payload comparisons, provider validation order, owners, commit
boundaries, replay, identities, and failure behavior. The bounded implementation
and validation gates are specified in the imported handoff. No provider switch
has yet been promoted by this readiness record.

Selected-owner migration, shared runtime/restore composition, and the real
Daily-v1 .NET host/continuation remain separately dependency-gated; full CORE-F
remains `WAIT_DEPENDENCY`, and CORE-X remains `DEFERRED`.

## CORE-F null-roster provider switch candidate — 2026-10-15

Implementation candidate `6a1e3a5f49284152159086e2bb22aa50cda510ad` (tree
`4aae462cfee091705bf3e84a5611ee39202507ea`) switches only the frozen P18-D
Plan/Edge codec call sites and decouples the oracle fixture from provider-private
types. It preserves the `runtimeRoster:[null]` decode result and rejects the
incomplete member before preparation or authoritative mutation. The exact
implementation and evidence are recorded in
[`CORE-F null-roster provider-switch validation`](validation/CORE_F_NullRosterProviderSwitch/VALIDATION.md).

Unity focused provider/parity/consumer/daily-boundary suites and official Smoke
passed; unfiltered ALL EditMode passed 3,176/3,176 with stable candidate/input
identities. The normalized report archive and additional-input sidecar verify
the full run. Fresh CoreValidation passed cold/warm 171/171 each; its 142-file
effective .NET input inventory is byte-identical to the already reviewed and
packaged compatibility run. `git diff --check` passed. Independent exact-tip
implementation review and Core-canonical promotion were pending when this
candidate record was written; the following promotion record supersedes that
status. The provider switch does not close CORE-F; selected-owner migration,
shared runtime/restore, detached restoration, and .NET host continuation remain
dependency-gated.

## CORE-F null-roster provider switch promoted — 2026-10-15

The bounded P18-D provider call-site switch was fast-forwarded to
`codex/core/canonical` at `3e817bf14c2d4e9e0f5fc30e48d14197d4450875`, from
`64610d6c4a5cfaec2c9e14fdb70b5e7ed5d5aeaa`. The promoted implementation is
`6a1e3a5f49284152159086e2bb22aa50cda510ad`, tree
`4aae462cfee091705bf3e84a5611ee39202507ea`. The independent exact-tip review
returned `VALIDATED_CANDIDATE` at evidence tip
`cc7c579c64097ec90eac8356e8f6ea61483b62f7`; its durable record is
[`IMPLEMENTATION_REVIEW.md`](validation/CORE_F_NullRosterProviderSwitch/IMPLEMENTATION_REVIEW.md).

Final promotion preflight confirmed the architecture canonical remained
`4b69e43516b3fc548611ce704ef45af9e54e3d0e`, the candidate was a clean
fast-forward, production/test source was unchanged after review, the Unity
package verified against its protected original, the .NET effective input
inventory still matched the reviewed package, and `git diff --check` passed.
The focused provider/parity/consumer/daily-boundary suites, Smoke 5/5, ALL
EditMode 3,176/3,176, and fresh CoreValidation cold/warm 171/171 each remain
bound to the reviewed implementation and input identities in the validation
record.

The refreshed CORE-F graph has no new implementation-ready owner/runtime/host
slice from this promotion. Selected-owner source/writer/epoch closure, shared
runtime and restore composition, detached restoration, and the .NET host with
deterministic continuation remain separately dependency-gated. Full CORE-F
remains `WAIT_DEPENDENCY`; this promotion changes no P12/P13 or CORE-X status.

## CORE-F institution and claim owners promoted — 2026-10-15

The bounded institution and political-claim owner extraction was promoted to
`codex/core/canonical` by fast-forward from
`b2c2c0e94c7a8dd9175a8db3fab4fb9d78dcfb2a` to
`06b0e4f047923bbaeee7080a8657981ab4e10ee0` (tree
`dd38559ee53a694ff82f4866f724f009366f2260`). The reviewed implementation and
test source is `ca55c3f9fa4d9c99e6a47a25adbbd1956ea04a1d` (tree
`e0d3de22bdc7bcc16e16a925f6f8c38f6a6397a5`); the candidate validation and
evidence are at `c5d6babf15480b9ac44174ce43d11e1a2eabc397`. Independent
exact-tip review returned `VALIDATED_CANDIDATE`; its durable record is
[`CORE_F_INSTITUTION_CLAIM_OWNERS_REVIEW_C5D6BAB.md`](reviews/CORE_F_INSTITUTION_CLAIM_OWNERS_REVIEW_C5D6BAB.md).
The review-record successor changes no production or test source. Local and
remote `codex/core/canonical` synchronization was verified at the promotion
tip.

Final evidence: Unity focused `P12GPoliticalBindingRestoreTests` 11/11, ALL
EditMode 3179/3179, official Smoke 5/5, .NET CoreValidation 188/188 cold and
188/188 warm, and `git diff --check` PASS. Normalized Unity and .NET package
hashes and exact runner identities are recorded in
[`CORE-F Institution and Claim Owners validation`](validation/CORE_F_InstitutionClaimOwners/VALIDATION.md).
The standalone focused and Smoke filtered XML reports remain privately
retained because the strict packager rejects their full-discovery parent-suite
counts; no XML was modified. All five Smoke identities and pass outcomes are
present in the verified full EditMode report.

This promotion extracts only the approved institution and political-claim
owner sources, the shared property contracts required by that slice, adapters,
and required runtime call-site changes, including the reviewed restored-clone
revision correction. It does not complete CORE-F,
close the full selected Daily-v1 owner/runtime graph, authorize detached .NET
hosting or continuation, or change P12/P13, CORE-X, or any numbered Phase
status. Recompute the member/source/access ledger against this promoted graph
before treating the dependent shared runtime/restore design as implementation
ready; it remains `WAIT_DEPENDENCY` until that complete closure is proven.

## CORE-F source closure refreshed after institution/claim promotion — 2026-10-15

The post-promotion source graph is recorded in
[`CORE_F_SourceClosure_PostInstitution`](validation/CORE_F_SourceClosure_PostInstitution/POST_INSTITUTION_CURRENT_BASE_REVALIDATION.md)
and its row-level inventories. It uses the unchanged production source
`ca55c3f9fa4d9c99e6a47a25adbbd1956ea04a1d` (tree
`e0d3de22bdc7bcc16e16a925f6f8c38f6a6397a5`) now present in Core canonical
`2764b50b49c0773328ebcc56b2c668a2c609b7ff`, under architecture canonical
`797eb02f06fc5ca759a7e47283589d97a5efe73d`. The graph was regenerated from the
matching Unity 6000.3.9f1 compiler response and current Core project source list;
all 315 Unity source and 53 Core compile-input blob rows match the production
source commit. It reports 2,837 Unity source edges, 116 SCCs, a largest SCC of
190 files, 220 runtime-reachable and 289 restore-reachable Unity source files,
plus separate Core/Unity symbol-edge inventories. This is compile/declaration
evidence, not an owner or behavioral proof.

The source crosswalk accounts for 15 prior Unity application files moved to the
Core compile set and the one new Unity genealogy guard-binding source. The
promoted owner packages remain bounded. The 89-family owner/capture/target and
24-operation matrices still need exact current-source joins for each live
owner, constructor, supported writer/epoch, capture, stage, and test identity.
The remaining definition-bound owner graph, internal member/access cut, shared
application/session gate, v1 persistence integration for host-kind-v2,
detached .NET restore, fixed host fixture, and .NET T/T+1/T+2 proof remain
unimplemented or unproven as specified by the dependent design.

The source-closure artifact set and current-base revalidation passed
independent exact-tip review at `9a7117037ab418e041bd41296a700a1dc2c3b34d`;
the durable review is
[`CORE_F_SOURCE_CLOSURE_POST_INSTITUTION_REVIEW_9A711703.md`](reviews/CORE_F_SOURCE_CLOSURE_POST_INSTITUTION_REVIEW_9A711703.md).
The review confirms the inventory/blob joins and graph derivations, while
retaining the evidence boundary below.

The first post-promotion owner/member/access join is recorded in
[`POST_INSTITUTION_OWNER_MEMBER_ACCESS_JOIN.md`](validation/CORE_F_SourceClosure_PostInstitution/POST_INSTITUTION_OWNER_MEMBER_ACCESS_JOIN.md).
It resolves all 1,660 cited source references across the existing 89-family and
24-operation matrices to the exact promoted code tree and projects the current
selected Core/Unity symbol edges. Its generator verifies the complete Unity
source/symbol multiset, and a same-count substitution is rejected. The existing
matrices still do not directly bind each family to its post-migration owner
declaration, member, constructor, live instance, and writer/hydrator path. This is partial
source identity evidence, not semantic closure.

Accordingly, `CORE-F-Shared-DailyV1-Application-and-Host` remains
`WAIT_DEPENDENCY`; this refresh does not make it `READY_FOR_IMPLEMENTATION`.
The next authorized technical task is to finish the family-to-declaration,
member, constructor, live-instance, writer/epoch, and restore-target mapping,
then obtain independent review of that completed join before implementation
readiness. No P12 profile, numbered Phase, or CORE-X status changes. At that
earlier docs-only evidence refresh, no production or test source changed.

## CORE-F current selected-owner source/access closure audit — 2026-10-16

Core canonical remains `1998974515b6357c308d861fb608f2db5071a63a`; the
production/test source identity is unchanged at `ca55c3f9fa4d9c99e6a47a25adbbd1956ea04a1d`
(tree `e0d3de22bdc7bcc16e16a925f6f8c38f6a6397a5`). The current closure
addendum and corrections are in
[`CORE_F_SourceClosure_PostInstitution`](validation/CORE_F_SourceClosure_PostInstitution/POST_INSTITUTION_OWNER_MEMBER_ACCESS_JOIN.md).
The historical owner matrices remain intact; the current 89-family section
anchors are in `owner-current-source-anchors.csv`, and stale/wrong joins are
corrected additively in `OWNER_CURRENT_JOIN_CORRECTIONS.md`.

The refreshed executable evidence check reports 89 matching owner inventory,
writer, and capture/target keys; 24 unique operation IDs; 1,660 source
references across 142 paths with no unresolved blob; and a passing selected
Daily-v1 live-owner identity assertion. That assertion compares every
registered section ID with an independently assembled owner map and checks the
exact live owner instance by reference identity. The earlier validation applied
to the unchanged `ca55c3f` source/test tree at the time; the selected-profile
test was subsequently strengthened and rerun as recorded below.

The 89-family inventory/capture key joins, current source/blob anchors, and
selected-profile section-to-live-owner identity are evidenced. This does not
close every runtime-member/constructor/access join. Shared runtime/restore
remains `WAIT_DEPENDENCY` because the member-level
compiler/access cut is still open and 18 Required owner families have no
normal selected Daily-v1 writer or approved exact-empty disposition: eight
P16/P17-gated armed-force/manpower/conflict/war/battle rows; the two political
knowledge/decision rows whose only populated evidence is synthetic P12-G
restore; seven per-NPC site/local-topology/adventure knowledge views; and the
Expedition row, whose contract explicitly preserves payload without a hard-zero
or invented operation. No producer or false epoch claim is added.

The specific typed-definition/source gap is current and executable: the
selected Unity startup constructs `SimulationRuntime` from Unity-side
`CityRuntime`/`NpcRuntime` and authoring data, while the existing
`DailyV1DefinitionAdapter` is called from `SimulationGenesisPipeline` to create
`DailyV1EffectiveDefinitions` for profile fingerprinting, but the selected
startup does not pass that graph to `SimulationRuntime` or owner constructors.
Runtime owner constructors continue to use
Unity-dependent model/serialization members. The refreshed compile inventory
contains 315 Unity sources, 53 Core compile inputs, 220 runtime and 289 restore
source files; its selected projections contain 2,582 Core symbol references
(830 distinct symbols) and 288 Unity symbol references in 67 files. A new
Roslyn call-site map binds all 42,625 selected Core/Unity symbol references to
source line, caller member/accessibility and declaration where available. Its
projection exactly reconciles 2,582 Core and 288 Unity source/symbol pairs.
The remaining gap is to assign each callsite in split sources to its approved
same-assembly Core member, Unity adapter, or compatibility-helper destination.

The final call-site integrity/privacy check reproduced 42,625 rows and the
recorded raw SHA-256 with no workstation/home path or credential-like marker.
Tool source SHA-256 is
`2931dab3ea6e16fa00d95fae589c67f7f4f7a8873aab746b41b2978b94fc57f7`, project
SHA-256 is
`ba5fb505ce9124c1cbc443051a2d7f06fcf940d13cee4b1639f85c8def67f41c`, and
manifest SHA-256 is
`c9eaf9b89144d58618b22f2d6d8651547d9d34f63be5de8f991240dc075effad`. The
compressed map SHA-256 is
`2898b762de97b6134ece33f8cdad035a1aa4f30f3026852850b1913e38919e25`; the
decompressed CSV SHA-256 is
`2702d6d14e33fb7da6a56beda6cdecdbf71f1559fc951e48b2ae975536305d47`.

No shared runtime/restore `READY_FOR_IMPLEMENTATION` claim is made. The
approved entry rule requires a writer/epoch path for every admitted owner; 18
selected Required families currently lack a normal Daily-v1 writer, so their
exact-zero baseline evidence does not satisfy that dependency. Do not invent
producers or reclassify owners. Remaining bounded work is to complete the 89
family-to-member/constructor/capture/restore joins, assign the 67 split files'
member-access destinations, and bind typed definitions to selected runtime
constructors. No P12 scope or numbered Phase status changes are introduced.

### CORE-F selected-profile evidence update — candidate `cb31d4d`

Core canonical remains `1998974515b6357c308d861fb608f2db5071a63a`; this is a
local source-closure candidate, not a Core canonical promotion. Production
source remains `ca55c3f9fa4d9c99e6a47a25adbbd1956ea04a1d`. The only
production/test-source delta is an EditMode assertion in
`SimulationBootstrapCompositionTests.cs`, committed at
`cb31d4d6f777a78af25670e3e6d43f01578b8809` (candidate tree
`07a5a406985f83a672007a82fe126048dd30b26d`). No production behavior changed.

The selected `UnityBootstrap-Daily-v1` admission test now asserts exact-zero
cardinality and revision at the initial profile boundary for all seven Required
per-NPC site/local-topology/Adventure Intel views, alongside the existing exact
live-owner identity checks. Those families remain Required and may contain
nonzero restored/later payloads; the new baseline check is not a hard-zero
restore rule or a writer/epoch claim. The source-join checker enforces these
seven assertions. Current generator result: 89/89/89 owner keys, 24 operations,
1,660 source references across 142 paths with zero unresolved blobs, live-owner
identity PASS, and selected Required Knowledge zero-baseline PASS.

Unity validation against the exact candidate tree passed: focused admission
test 1/1; full EditMode 3,179/3,179; filtered Smoke 5/5. The full EditMode
archive verified against its private run manifest and is stored in
[`CORE_F_SourceClosure_PostInstitution/Evidence`](validation/CORE_F_SourceClosure_PostInstitution/Evidence).
The full archive includes the selected-profile case and all five supported
Smoke identities once each, all Passed. `git diff --check` passed, and the
validation input snapshot was stable. Focused and filtered reports/logs remain
in private local retention; no filtered result was edited or published.

The initial exact-zero baseline is now executable for 17 Required families
without a normal Daily-v1 writer (eight P16/P17 armed-force rows, two political
rows, seven per-NPC Knowledge views). The Required Expedition row remains
preserve-only, with no hard-zero claim. This closes an evidence gap but does not
decide whether the existing profile baseline is an approved no-writer
disposition under the runtime/restore entry criterion. The member-level
constructor/access cut and typed-definition consumption gap also remain open;
Shared Daily-v1 Runtime/Restore stays `WAIT_DEPENDENCY` and is not
`READY_FOR_IMPLEMENTATION`.

### CORE-F selected call-site access graph — current evidence

The exact `Assembly-CSharp.rsp` hash matches the preserved Unity compiler
response; all 315 production-source blobs match the pinned source inventory.
The Roslyn output
[`selected-member-access-sites.csv.gz`](validation/CORE_F_SourceClosure_PostInstitution/selected-member-access-sites.csv.gz)
contains 42,625 selected call-site rows (39,305 Core; 3,320 Unity) and
reconciles exactly to the 2,582 Core and 288 Unity file/symbol pairs. It names
the source line, caller member/accessibility, referenced member/accessibility,
and declaration path/line when available. Runtime/restore source inventory
classifies 222 files for `CoreMove` and 67 for `SplitHostDomain`.

This closes the member-level citation gap, but boundary assignment is still
open for the 67 split files. The approved §14 design remains the rule: shared
semantic members move together within Core; Unity calls remain in a thin
adapter or use an already-approved host-neutral helper; public host access is
only through `DailyV1Application`. The complete current join must also bind all
89 owner rows to concrete owner members/constructors, mutation revision/epoch
callbacks, capture/stage/hydrator targets, and the approved no-writer profile
dispositions. Shared Daily-v1 Runtime/Restore therefore remains
`WAIT_DEPENDENCY`; this evidence does not authorize source extraction or widen
the public API.

## CORE-F owner-entry qualification — selected Daily-v1 evidence (promoted)

The refreshed test/source candidate is `350d0aaa44f657379da9e1009838896a3da9ffef`
(tree `ff290a1b6daa6b68a5e4f4b312a32fca467d3aea`), based on Core canonical
`1998974515b6357c308d861fb608f2db5071a63a` and the owner-entry contract at
architecture `512cf5721927a5b3d6766bc4d19cfd62a6729a41`. The reviewable
qualification and validation record is
[`CORE-F Owner Entry Qualification`](validation/CORE_F_OwnerEntryQualification/VALIDATION.md).
The previous candidate and validation packages remain historical evidence;
they are not the current validation baseline. The refreshed test-only candidate
addresses the exact-tip review findings by exercising split-alias rejection at
the integrated G restore boundary and accurately naming the paired P12-D
place/connection exclusion fixture. No production source changed.

The current evidence joins 89/89 owner-entry chains, preserves all 18
dispositions as `Required`, and maps 18,270 row-linked references from 67 split
host files into 3,365 fully assigned destination groups. The member-access
projection contains 42,625 callsites, including 2,582 resolved Core declaration
pairs and 288 Unity-engine pairs. The post-institution source join passes all
89 owner/capture anchors and resolves 1,660 references across 142 paths. The
generated chain ledger now anchors current declarations to the actual Core
canonical source blob/line and retains the prior production-base citation in a
separate historical field. The anchor input contains 89 unique families and is
verified against the canonical baseline, pinned source reference, and candidate
working tree.

Unity `6000.3.9f1` / Test Framework `1.6.0` validation against the exact
candidate tree passed focused restore 15/15, full EditMode 3,184/3,184, and
official filtered Smoke 5/5, with zero failed, skipped, or inconclusive cases.
All three runs share the same stable 1,668-file input digest. The full
normalized result package verifies against its protected original and contains
all focused and Smoke case results. Previously approved CoreValidation
cold/warm evidence is reused because its full 142-input digest exactly matches
the current CoreValidation input set. Exact-tip independent review passed for
evidence candidate `07d1b2c62dccb71f33f1c7beec5db5f65ebc990e` (tree
`e400dca4137314f0307136ae0a5d67f124a9d7ae`), reviewing test/source candidate
`350d0aaa44f657379da9e1009838896a3da9ffef` (tree
`ff290a1b6daa6b68a5e4f4b312a32fca467d3aea`). The durable review is
[`INDEPENDENT_REVIEW.md`](validation/CORE_F_OwnerEntryQualification/INDEPENDENT_REVIEW.md).
It confirms the two prior test-evidence findings are resolved, with no
actionable findings. The review record and this State update do not change the
reviewed production/test tree or packaged validation bytes.

The evidence qualifies the approved owner/source/access and grouped-restore
claims; it does not alter production source, create a writer, widen Daily-v1,
or prove that every selected runtime source is already movable. The promoted
owner-entry contract supersedes historical State wording that treated a normal
writer or unconditional exact-empty disposition as a prerequisite for every
Required family. The 18 families remain Required and are qualified using their
accepted preserve/restrict and supported-operation rules.

The reviewed qualification was promoted to `codex/core/canonical` by clean
fast-forward from `1998974515b6357c308d861fb608f2db5071a63a` to
`7e28028c3bf28e9d7d3ababd57eb3cfa09127828` on 2026-10-16. Remote
synchronization is verified at that SHA. The promoted change adds the exact-tip
review record and State/validation bookkeeping; production and test source
remain the reviewed `350d0aaa44f657379da9e1009838896a3da9ffef` tree. The
qualification remains evidence-only: no production owner, runtime, profile,
codec, or public API changed.

### Post-qualification readiness reassessment

`CORE-F-Shared-DailyV1-Application-and-Host` is now
`READY_FOR_IMPLEMENTATION` as the single bounded shared integration package in
the reviewed runtime/restore design. Its entry gates are satisfied by the
promoted exact 89-family owner chains, all 18 accepted Required dispositions,
the complete row-linked member/access destination ledger with no unresolved
groups, the attached reviewed definition/site/optional-descriptor binding
contracts, and the exact-tip qualification review. This corrects the earlier
pending-reassessment wording above; it does not declare the implementation
delivered.

The package must implement one authoritative shared `DailyV1Application`,
selected owner/runtime construction and P12 detached hydration against the
canonical definition graph, end-to-end v1/v2 continuation header/image/codec/
store behavior, the thin Unity adapter, and the fixed .NET 8 host/fixture. It
must meet the existing same-host restore, exact T/T+1/T+2 continuation, Unity/
.NET parity, atomicity, privacy-safe evidence, and independent review gates.
No profile or P12 scope is expanded. Full CORE-F remains
`WAIT_DEPENDENCY` until this implementation, its detached .NET continuation,
and all required validation are promoted; P13 and CORE-X readiness are not
inferred.

## CORE-F Daily-v1 host and continuation — promoted 2026-11-25

CORE-F is **PROMOTED / DELIVERED within its accepted Daily-v1 scope**. The final implementation-and-evidence candidate `d5cee3655a280414e8187485d6f9597521c4df68` (tree `4c1ce38bd4992781eda265e1681e5ee48ae565da`) was fast-forwarded into `codex/core/canonical` from `a07402faa4739d0bb276d3bc4aa24e6ed7bd6cea`. The reviewed implementation is `a5d5504ab4c5fb1e8b26b61a6d3c6ca1ef533e4f` (tree `44ae90057f501fd154d7cf3d86cf20361e2a3191`); the later candidate changes are evidence and acceptance documentation only.

The final exact-tip review of candidate `d5cee3655a280414e8187485d6f9597521c4df68` / tree `4c1ce38bd4992781eda265e1681e5ee48ae565da` passed with no findings. It verified the reviewed implementation remained unchanged, package hashes and report result counts, source-snapshot applicability, process-separated continuation parity, and the recorded test assertions.

Acceptance evidence is recorded in [`CORE-F Final Acceptance Evidence Reconciliation`](validation/CORE_F_FinalAcceptance_20261125_HostParityFinal/VALIDATION.md):

- Official pinned .NET CoreValidation cold and warm: **1,212/1,212 PASS** each, bound to source `a5d5504` / tree `44ae900`; the worktree had no Unity Library. The verified package manifest SHA-256 is `a5b960dc6fc5fbb477bd152b5910ed99d07eea581075483708491896c8d0c5e8`, and its archive SHA-256 is `9fbbd73acf197aa3aea4987d60765076b890702b41cff3228f91b60d5dbbc0e0`.
- Unity 6000.3.9f1 ALL EditMode: **3,327/3,327 PASS**; LongRun **7/7 PASS** within that run. The final report manifest SHA-256 is `dc17c05b69e1ab69374f06e8a93431a9966cb07d115eeb68ba466bc9cdbe9c2f`, and its archive SHA-256 is `63376e575dfddbf7ba71effa9b9ed9c797396273b2235d819b0e612763bccc53`.
- Official Smoke: **5/5 PASS**. The original filtered Smoke XML and log remain unchanged in protected storage. The filtered XML aggregate-count packaging anomaly is explicitly recorded as reconciled under the accepted CORE-B/CORE-C treatment; all five identified Smoke cases have individual passing results in the final ALL EditMode report. No synthetic or rewritten original report was used.
- The separately process-launched P12 continuation restores and advances T+1/T+2 consistently with the uninterrupted control. Restored mutation-epoch parity is `87 + 92 + 80 = 259`.

The promotion delivers the accepted selected Daily-v1 application, persistence/restoration, and deterministic continuation contract only. It does not establish P13 historical-fork readiness, CORE-X compatibility, broader profiles, or readiness of the separately gated Simulation Lab observation workstream. Existing numbered-phase State and canonical branches are unchanged.

### Post-promotion LAB-OBS-A reassessment — WAIT_DEPENDENCY (2026-11-25)

The reviewed LAB-OBS-A design remains implementation-gated after CORE-F promotion. Its current architecture/source handoff is recorded on `codex/architecture/world-identity-projection` at `1ad2835524fe135c87eeca13f15cd16d4d9cb303`; the technical design requires a promoted suitable Core host, approved official selected-content inputs, and reader-admission/writer-isolation revalidation on that host.

CORE-F now supplies a real Core-owned .NET application and a process-separated verification host. The promoted `Tools/Simulation.Core.DailyV1ProcessHost` is not the official Lab observation path: its project links `DailyV1CapturedSelectedContentFixture` from the test tree, and it exercises genesis/restore, advance, and persistence rather than publishing factual observation cuts. The existing `tools/Simulation.Lab` remains the bounded finite-source scenario and does not hold a published Daily-v1 session. No `observe-daily` command, `DailyV1LabObservationRun`, or `DailyV1AtlasObservationReader` exists in promoted Core.

Remaining LAB-OBS-A dependencies are: a production-owned, promoted reference input provider for the admitted selected definitions; an official Lab adapter using the Core application and exact session; and a revalidated coherent read boundary that binds actual P8 geography/Hex-to-Location facts, the City roster/identity and anchor census, and the scoped Market stock rows/revisions to the same completed cut. The design also requires proving callback-free capture and exclusion of unscoped writers under the held runtime-advance reservation, plus the prescribed adjacent successful observations and a real nonzero stock delta. The current process-continuation/fingerprint evidence does not prove those observation-specific claims.

Therefore LAB-OBS-A remains `WAIT_DEPENDENCY`; CORE-F promotion does not make it implementation-ready. No P8/City/Market contract or CORE-F scope is changed. ATLAS-B is not started and remains dependent on its own ATLAS-A promotion and actual LAB-OBS-A observations.

## ATLAS-A VSTest 18.12.0 evidence profile — independently reviewed candidate (2026-11-25)

The bounded evidence-tooling candidate is `c54bd013ed8efe40b292bbd15d06a997c617698d` (tree `6a32a492452a797a45f333e13bf27d9ef602f32e`), based on current `codex/core/canonical` `145f4bc6534ee69de7915f2c94de798c22627794`. It adds the closed `atlas-a-29-tests-v1` / `dotnet-trx-atlas-a-source-context-v1` profile for the captured Test Platform 18.12.0 run shape. The existing Unity/NUnit and CORE-A VSTest 17.14.1 profiles remain unchanged; this does not claim universal VSTest 18.12.0 support or change Core runtime behavior.

The independent exact-tip review returned **VALIDATED_CANDIDATE**, with no actionable findings. It checked the complete five-file candidate diff, current Core ancestry, source/runner/runsettings and privacy bindings, earlier review fixes, protected-original comparison and public archive hash. It judged the `elapsedMilliseconds` command record correctly sourced from the hash-bound protected runner manifest under the current contract; the separate recapture record does not independently duplicate that diagnostic field. `git diff --check` passed.

The supplied exact-tip validation results are: Atlas profile **18 assertions PASS**, TRX regression **153 assertions PASS**, Unity evidence packager **69 assertions PASS**, and validation driver **33 passed / 0 failed**. The controlled Atlas run is separate from the historical original run and is recorded as **29/29 passed** against the unchanged implementation `3e4ed67aecec74e857f6be080dea0e4f7cad5646` / tree `b0b572257a580570e8d1a36f7c0480ad937d2436`. The package path, complete normalized result, original-comparison record, and exact public hashes are recorded in the owning World Atlas validation ledger; the original TRX remains in protected local retention and is not published.

This is an evidence-profile candidate record pending canonical integration preflight. It does not reopen ATLAS-A application work, alter CORE-F/LAB-OBS-A, or authorize ATLAS-B or another domain implementation.

### Promotion result

The reviewed candidate and this State record were fast-forwarded from refreshed Core canonical `145f4bc6534ee69de7915f2c94de798c22627794` to `d0030542a075a01f0ca025745c172bf0c4e31407` (tree `c02f522c80bb5d3ee298e36154b60fdf14c9fd5d`). Immediately before promotion, the remote was refreshed and remained at the reviewed base; the local branch was its ancestor, the integrated diff was the six expected tooling/contract/State files, the worktree was clean and `git diff --check` passed. The push to `origin/codex/core/canonical` succeeded and `git ls-remote` verified the ref at `d0030542a075a01f0ca025745c172bf0c4e31407`.

This supersedes the earlier pending-integration sentence in this entry. The promoted extension supplies only the closed Atlas VSTest evidence profile; it does not change CORE-F or promote CORE-A. The exact Atlas run package and its original-comparison evidence remain recorded in the separate World Atlas validation ledger.


## LAB-OBS-A Daily-v1 production reference inputs — promoted (2026-11-26)

Core canonical fast-forwarded from `935a958512042a8660d5bb183e959bb9bd430b35` to the reviewed checkpoint `b9a5dca8954db4b3d59de66536b3aba33d93b470` (candidate tree `48939f1e96eb412865592868c43ab6e68173300b`). The checkpoint delivers only the generated, internal Core-owned `DailyV1LabSelectedReferenceInputs` provider for the fixed accepted Daily-v1 proving profile. The provider reproduces the frozen selected-content fixture and the existing 299-row / 89-family owner census, including exact selected definition identities and owner-instance fingerprints. It adds no P8 material-flow binding and does not implement a Lab adapter, observation reader, run facade, or ATLAS-B.

The exact-source official CoreValidation recapture used run `9300a513be1a4ebea53b5917881e2a2b`: cold and warm each passed **1,214/1,214**, with zero failures, skips, errors, timeouts, or aborts. The stable source-input digest was `0075209ab9b433ec2073258a098c23c939bd342f57b67ad894774e31f0699fa5`; the .NET checkout had no Unity `Library`. The real Core-session stock probe observed `CAMPO_VERDE` / `TRIGO` at 420, 450, and 480 over days 0–2 (+60), reproduced by a second WorldId and by both cold and warm runs.

The normalized evidence bundle is `lab-obs-a-daily-v1-core-9300a513be1a4ebea53b5917881e2a2b`: ZIP SHA-256 `fe0f9e1a72145f117bdad186c95808f24e9703f2348393d9933e9608f77ebc8e`; public manifest SHA-256 `e147be2bdb46a8f95fe31db954762d686c6346fde1fcf0158be0d8f46c051768`. The official verifier passed source-context comparison and archive-only verification. Original private TRX/logs remain preserved unchanged under run `6003a873f18646cf8f21bf082194bd91`. Independent exact-tip review returned `VALIDATED_CANDIDATE` with no findings for package candidate `86e7777bf74b7f0578e0da33b149e33686d0d6cf` / tree `0d10b4096b9a5e4a1a559867a0c8e7ad2ba9a6dc`; the promoted `b9a5dca` successor adds only that review record. Unity validation was not applicable because no Unity production, assembly-definition, test, or package input changed.

This promotion supersedes only the earlier statement that the production-owned reference-input provider was missing. LAB-OBS-A remains `WAIT_DEPENDENCY`: its official Lab adapter and coherent read boundary, same-cut P8 geography/Hex-to-Location plus City identity/roster/anchor and Market stock/revision facts, callback-free capture and writer-isolation proof, adjacent successful observations, and real nonzero stock delta obligations remain separate. ATLAS-B is not started and remains dependent on ATLAS-A and actual LAB-OBS-A observations. No broader profile, P8/City/Market contract, CORE-F scope, or architecture authority is changed.

## Core/Lab TRX 15-artifact evidence profile — handoff (2026-11-27)

The bounded Core Tools candidate `733e228e7d8ca5c76cc4b2e3719446bd37210c17` (tree `b4c88459ba29fc39f78318eeed390a12a007ce36`) is based on Core canonical `08f6700edbcb6977ab49f353555ca16693024845`. It adds the closed `core-lab-15-artifacts-v1` profile across `Tools/UnityValidation/README.md`, `Tools/UnityValidation/TrxValidationEvidence.psm1`, `Tools/UnityValidation/tests/TrxValidationEvidenceTests.ps1`, and `docs/operations/DOTNET_TRX_EVIDENCE_CONTRACT.md`. This is validation-evidence tooling only; it changes no simulation runtime or architecture.

The independent exact-tip review of that tooling candidate and its evidence package returned **VALIDATED_CANDIDATE**, with no actionable findings. The reviewer was the LAB-OBS-A Orchestrator's independent reviewer (`lab_obs_a_exact_tip_review`). The review bound the package to the validated Core/Lab source and test tree `f8d8e1c02fe7ea8493019f482adb37af14555b0f` / `e0eaa3ad7ac35de1b96dfce786c68576a35340e1`, input digest `4f589d70acac822214018555d3a7dc5bcbca9ef679ac20096812293d75cad13f`, and the preserved runner manifest. It also confirmed the later LAB-OBS-A tip changed only validation documentation excluded from that source-input inventory.

The official CoreValidation cold and warm reports each completed **1,229/1,229 PASS**, with zero failures, `Completed` outcomes, `gatePassed=true`, and exit code 0. All eight original Core/Lab runner gates exited 0, including the Lab build, cold, and warm gates. The two normalized TRX reports have matching test identities and outcomes; the official package verifier passed integrity and original-comparison checks. The public package contains only the normalized cold and warm TRX reports: archive SHA-256 `58dec316d1de34327bbc91dff5df90ddb3d7c9fa89b37ff0da0b9d9440f7db57`; manifest SHA-256 `4c71ae58b86fd4e23e2966cf0cc6f6c4124896f9ad8fd93c89d2844d6cecfe4f`. All 17 manifest-bound original log/TRX artifacts remained byte-for-byte unchanged. Retained-output integrity, privacy checks, and protected-evidence ACL checks passed.

Focused tooling validation passed: TRX evidence regression **182 assertions**, evidence packager **69 assertions**, Atlas-A compatibility profile **18 assertions**, and CoreValidation driver self-test. `git diff --check` passed. The retained Unity evidence package verifier also passed. The historical retained Core package command-shape failure reproduces on the canonical baseline and is outside this profile's scope; it is recorded as a pre-existing compatibility limitation, not a regression or evidence-package pass.

No separate filtered-Smoke report was captured in the authoritative run. The package makes no filtered-Smoke claim and no XML was synthesized. The original validation reports remain preserved under their existing protected retention. Core or Unity product validation was not rerun for the evidence-tooling integration because its product inputs did not change.

## Core/Lab TRX 15-artifact evidence profile — promoted (2026-11-27)

The reviewed evidence-tooling checkpoint `c0275928ad319f62dc40415d676c21bcdf0eb7a3` / tree `1686f35281bd784cc2d8b89ff077021cc8ed9962` was promoted to `origin/codex/core/canonical` from baseline `08f6700edbcb6977ab49f353555ca16693024845`. The user explicitly authorized this exact candidate and target. The promotion was a normal fast-forward push; the remote moved from `08f6700` to `c0275928` and a subsequent fetch confirmed the remote tip. The clean E: candidate worktree is at the same tip as the remote canonical.

The aggregate change is the four reviewed profile paths documented above plus this factual State entry. All four profile blobs are byte-identical to reviewed implementation commit `733e228e7d8ca5c76cc4b2e3719446bd37210c17`; `c0275928` adds only `docs/CORE_STATE.md`. Independent exact-tip review of the complete c027 tree returned **PASS**, with no findings, and confirmed scope, State accuracy/privacy, ancestry and evidence applicability. The review did not identify private workstation paths or credentials. The promoted diff contains no original raw TRX, runner logs or protected source artifacts; those remain in their existing protected retention.

Required profile validation remains the evidence recorded above: TRX regression 182 assertions, packager 69 assertions, Atlas-A compatibility profile 18 assertions, CoreValidation self-test, retained Unity package verification, and the official cold/warm Core/Lab package with 1,229/1,229 passing each, eight successful runner gates, integrity and original-comparison verification, and 17 preserved source reports. `git diff --check` passed. Product validation was not rerun because no product/runtime or Unity input changed. This promotion resolves the evidence-tooling dependency only; LAB-OBS-A facade, official producer/encoder, ATLAS-B and host gates remain separate.

## LAB-OBS-A Core observation facade — promoted (2026-11-27)

Core canonical fast-forwarded from `363d3646a68ac650a942f649d849739d9ced06e4` to the independently reviewed facade candidate `46503a0a82c0ef514061e0a0836d22d3017f0f08` (tree `f3d159893b7eda40f3e7aabe52d4c1fc0c8847f6`). The candidate was based directly on the previous canonical and changes only the Core application reservation bridge, the fixed `DailyV1LabObservationRun` and its tests/explicit compile entries, plus its validation record. The newer Core/Lab TRX evidence profile and prior State were preserved unchanged.

The Core-owned fixed run starts the promoted selected Daily-v1 profile on a fresh no-save root, retains the exact published Core session, advances through the same application reservation, and exposes detached immutable observations. Its tests cover exact-session binding, owner-thread and reservation behavior, full 299-row/89-family completed-boundary census, P8/City/Market identity and revisions, read-only observation, failure outcomes, adjacent cuts, and deterministic repetition. The measured `CAMPO_VERDE` / `TRIGO` stock is 450 on Day 1 and 480 on Day 2 (+30), from observed session state rather than a synthesized mutation.

Independent exact-tip review returned **VALIDATED_CANDIDATE**, no findings, for candidate `46503a0a` / tree `f3d15989`; durable review commit `bfc98906a7b87b53fea0e31c284052106f6efb0b` is on `codex/review/core/LAB-OBS-A-46503a0a-exact`. The five executable source/project/test blobs match the exact-source validation tip `f8d8e1c02fe7ea8493019f482adb37af14555b0f`. CoreValidation cold/warm each passed 1,229/1,229 with `LibraryAbsent=True` and input digest `4f589d70acac822214018555d3a7dc5bcbca9ef679ac20096812293d75cad13f`; the preserved Core/Lab package is verified with original comparison, ZIP SHA-256 `58dec316d1de34327bbc91dff5df90ddb3d7c9fa89b37ff0da0b9d9440f7db57` and manifest SHA-256 `4c71ae58b86fd4e23e2966cf0cc6f6c4124896f9ad8fd93c89d2844d6cecfe4f`. Unity ALL EditMode 3,327/3,327 and official Smoke 5/5 apply to unchanged Unity input digest `14fd8f877b520a75c3017b629c231494519b9f64acab85a2bf55a7fe504234ac`; they were not rerun for this source-identical base refresh. The filtered-Smoke XML aggregate-count limitation remains explicit; the preserved five cases are present in the full report, and no XML was synthesized.

At the time of this facade checkpoint, LAB-OBS-A remained `WAIT_DEPENDENCY`: the official Lab producer/encoder output and the remaining same-cut/read-isolation evidence were not yet available. The next authorized checkpoint was that producer/encoder using this facade and approved fixed inputs. The later entries below record that checkpoint and its current remaining downstream gates. ATLAS-B and the interactive host remain gated on their own contracts and evidence.

## LAB-OBS-A official Daily-v1 producer and encoder — validated candidate (2026-11-27)

Candidate `3eaa62d98faf3fb68958588f04ef25a576ccd0a9` (tree `904010da94f5b58025c2d1e28caf08fabd0ac477`) is a direct child of Core canonical `4dd2c2db755b5a86e003933e65e0a5bf9b02f3df`. It adds the approved `observe-daily --out <new-directory>` command to the existing .NET Lab host and the canonical `atlas-observation/v1` encoder. The no-argument finite-source demo remains unchanged. The producer uses the promoted Core observation run and its actual session; it does not synthesize domain mutations or add P12 writes.

Independent exact-tip review returned **VALIDATED_CANDIDATE**, no actionable findings, for the complete 12-path candidate. Review commit `0d5795810210214d6b37557b4732edcced0b01ff` is on `codex/review/core/LAB-OBS-A-producer-3eaa62d`. The reviewer confirmed the full diff, clean tree, exact ancestry, output/provenance match, package privacy and `git diff --check`. The reviewed publication guarantee is atomic no-overwrite publication per artifact; the pair is not an all-or-none transaction, and a successfully written first artifact remains if the second publication fails.

Official CoreValidation run `390de45267554676a8ec529dc569eae5` passed cold and warm **1,241/1,241** with `LibraryAbsent=true`, zero failures, and all eight Core/Lab gates passing. Its input digest is `288e0c18dc7bdd59e33f5adecfcf4febebfdd457fe33805f78c2a4aecb73ddb5`; an exact post-commit comparison confirmed all 571 manifest-listed source inputs and four generated dependencies match the candidate. The public Core/Lab package passed original-report comparison; archive SHA-256 `e2f915d872d7a1db09e13f1990c1dc81700f68abe12fdea07495c80b441fb593`, manifest SHA-256 `6d7fd28e66f046838d970d39d909f2f3cc7f724eb50f1c053a663f8f7f452031`. Original TRX/logs remain preserved in protected evidence.

The exact committed CLI run emitted two observations from one world/run/build/effective-input fingerprint: adjacent completed days and sequence, with the second predecessor digest matching the first output. Each cut contains the two selected City rows with null P8 bindings and one geography hex/location; observed `TRIGO` stock changes by +30. Both actual output hashes and byte counts, plus the private provenance match, are recorded in `docs/validation/LAB-OBS-A_OfficialProducer/producer-output-summary.json`; raw observation files and provenance remain protected. Unity validation was not rerun because this checkpoint changes only Core/.NET Lab source, tests, project files, and validation documentation; no Unity source, assembly definition, package, or Unity test input changed.

This record covers the official producer/encoder checkpoint only. It does not mark all LAB-OBS-A or ATLAS-B acceptance complete; any remaining coherent-reader/consumer and contract-specific gates must be reassessed against the promoted source and actual observations. No broader P12, P8, City, Market, or architecture contract is changed.

### Canonical promotion

After the exact implementation and candidate State-entry reviews passed, candidate tip `4dd127c616cc92098c498c91b0363cb8430065bb` was fast-forwarded from `4dd2c2db755b5a86e003933e65e0a5bf9b02f3df` to Core canonical; the remote canonical ref was verified at `4dd127c`. The promoted code implementation remains `3eaa62d98faf3fb68958588f04ef25a576ccd0a9` / tree `904010da94f5b58025c2d1e28caf08fabd0ac477`. Documentation-only successor `9001623d6ffa46270c263f621ed4d7f147267ffc` records the promotion and adds no production source. No force-push or history rewrite occurred.

## Current Core and operational-policy handoff — 2026-12-03

Architecture General returned **PASS CONDITIONED** for applying the retained CoreValidation cold/warm result to corrected Core candidate `0d19f91094beff0313f1234b1e5a5e1bed0fdc53` / tree `9e83c97f5baefc4a48bf69c6a5e80c3d7015b182` by exact Windows-equivalent effective-input identity. Preserve the historical execution source metadata as parent `a37cdd9b68107d5a1e3ac71a69ba20a91b0105cf` / tree `d180a0b625115bacb9be6e4f5913599b9361bd73`; do not rewrite the original run record or claim it executed with `0d19` as HEAD. The applicable 580-input snapshot digest is `9d8f447c3f6195c43d7d13daf0a2f72caab0f516d8a287a57e6831ab9217c056`. Cold and warm each passed 1,280/1,280, and the discovered population matches both reports. Under this applicability ruling, neither CoreValidation nor the accepted headless Day 1–10 run needs to be repeated.

The remaining Core product-promotion validation hold is solely candidate-bound Unity EditMode and official Smoke input and test-population qualification; historical Unity counts are comparison baselines, not candidate evidence. The historical Host Day 5–6 root cause remains unresolved as a residual limitation, not an independent promotion blocker; reopen it if corrected behavior reproduces or a concrete contract violation appears.

The operational-safety and engineering-knowledge integration candidate is `4dc3f2a25d9fdaebf15d877a325ee70b8cb02eec` / tree `a94934b92476684d187a491c636245a0cfb1a60f`, based on Core canonical `02051d1f971f131cc73b1c50976bbd96860c057b`. Its five-path scope is the complementary `AGENTS.md` guidance, the reusable validation-environment module and its tests, the in-repository safety procedure, and the engineering index. Exact-tip independent review returned **PASS** with no findings; the inherited focused environment-health result from policy candidate `7f147238965f7b69dfaf51e6220c10c3b3d96875` remains 31 assertions. The safety implementation and test inputs are unchanged from that reviewed policy candidate. On 2026-12-03, integration commit `4dc3f2a` and reviewed State successor `793992646e2189f5345c31961ab1fe41d91e38d0` were promoted to Core canonical by normal fast-forward from `02051d1f971f131cc73b1c50976bbd96860c057b` to `793992646e2189f5345c31961ab1fe41d91e38d0` (tree `53e70da62a81e658f709ca5368cddd331452e9ed`); the remote canonical ref was verified at that exact commit. No Core or Unity product validation was repeated for this operational-policy adoption; the previously validated environment-health suite remains 31 assertions. See the [engineering knowledge index](engineering/README.md) and [validation environment health procedure](operations/VALIDATION_ENVIRONMENT_HEALTH.md).

This entry supersedes the separate local handoff at `22d25ef4` where exact-input applicability had not yet been established and the approved publisher identity remained unresolved. The user authorized `TorroisBr` as the GitHub publisher; `MartinsHenrique` remains the commit author. The operational-policy promotion above is complete; this post-promotion State successor remains local pending independent review. Operational-policy adoption and Core product promotion are separate decisions: the open Unity qualification for `0d19` remains the Core product hold, and the policy promotion does not establish Core product readiness.
