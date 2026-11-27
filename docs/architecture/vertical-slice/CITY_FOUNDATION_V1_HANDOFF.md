# City Foundation v1 · Build, desktop host and handoff

Baseline `d496af79a35bec9c9632c146579fa62f3d6eb76e`. The [normative domain contract](CITY_FOUNDATION_V1_DOMAIN.md) was authored by **Dungeon Studio Arquiteto** through the user-authorized delegation. General Architecture owns integration. **Simulation UI Orchestrator** has confirmed isolated implementation capacity after completing the viewport mandate and is the City implementation owner. **Dungeon Studio Orchestrator** retains Crypt closure and its validation reproducibility work.

## Exact implementation cut

Add a standalone solution under `CityStudio/` from the reviewed architecture. Match the SharedDesktopUi tree `8f7b204878c1235b1e0c049762daff537407c92b` at `b0e6130f44b6be62f4b9f26ea2ece22b47eef4c8`. Consume it by project reference and preserve its bytes.

| Project | Scope |
| --- | --- |
| `src/City.Core` | `netstandard2.1`, no packages. Immutable City values, generator and strict validation. No SDK-only host, simulation, Dungeon, UI or file dependency. |
| `src/City.ProjectFiles` | `net10.0`, reference City.Core. Use platform System.Text.Json for strict decode, one canonical UTF-8 writer, bounded read and atomic local file publication. |
| `src/City.Studio` | `net10.0` Windows x64 Avalonia. Reference only City libraries and Shared Viewport. Generate, Open, Save, standalone 2D view, selection and facts, Fit, pan and zoom. |
| `tests/City.Tests` and `tests/City.Studio.Tests` | Pure generator/codec/save/validation tests, plus Avalonia Headless NUnit desktop behavior. Test fixtures stay out of the shipping app. |

Use .NET SDK `10.0.404` and the pinned Atlas Avalonia `12.2.0` family as the initial project/package baseline. Carry the matching headless runner. Keep app-local SDK/package configuration, committed restore locks, offline-capable Windows publish and current repository evidence workflow. Add no geometry dependency or shared Studio framework. Existing Atlas, Dungeon, Core, Shared Viewport and other operators' caches remain outside this cut.

## Desktop behavior

The Generate seed defaults to 0 and accepts the canonical signed decimal Int64 text. Publish a new immutable view only on a complete successful generation. Pressing Generate again is the explicit regeneration action. Open never regenerates. An invalid input or cancelled/failed action keeps the current view, camera, selection and any previous saved bytes. No geometry editing or separate regeneration UI belongs in this scope.

Open reads one local native file with a cap of 65,536 bytes plus one oversize sentinel. Verify strict bounds and canonical bytes before publication. Use the tuple of document ID and canonical result digest as the displayed snapshot identity. A reopened file validates materialized geometry and hashes. Report the recorded origin. Seed reproduction is proven by generation vectors, not by labeling reopened metadata as authenticated. Save writes canonical bytes to an exclusive same-directory temporary path, flushes before an atomic local move/replace and requires explicit user confirmation to replace an existing file. Record the actual commit point so postcommit cleanup/reporting failure cannot be reported as rollback.

Fit the whole map plane with local bounds midpoint, Up Y direction and zero pan. Use control DIPs, 24 DIP padding per side capped at one quarter of each available extent, and the minimum positive uniform fit scale capped at 0.5 DIP/cm. Defer until both viewport extents are positive. Wheel zoom uses factor 1.12 and range `1e-9..0.8` using shared pointer reanchor at the actual clamp. Middle-button pan in DIPs releases capture on release, cancel or capture loss. Invalid transforms keep the current view. Match the domain selection precedence using closed rectangles for the accepted fills/surfaces, with equal-layer ordinal ID ties. Expose a keyboard-accessible element list and factual Inspector from the same displayed snapshot. Canvas, view preferences and file paths do not enter canonical bytes.

## Validation and downstream use

Require exact four seed vectors and golden file hashes, byte equality across separate processes/cultures/directories, confirmed graph and entity order, exact Save/Reopen, invalid boundary and malformed file cases, fencepost picking, no partial UI publication, file replacement failure tests, locked and offline Windows x64 builds, and independent exact-tip implementation review. Native path generates seeds 0 and −1, inspects street/lot/footprint, uses pan/zoom/Fit, saves, exits and reopens in a fresh process. Report source/build/file identities, exact tests and native status under repository policy. No Unity Library needed.

Atlas City Viewer is a later Atlas-owned read-only consumer of a reviewed City.Core/City.ProjectFiles pin and immutable file. No City Studio process, generation, Atlas code or world association is required here. Web and Unity can consume the document facts through qualified readers or adapters. An engine-neutral domain TFM does not on its own qualify a Unity host. Before starting verify the exact design/validation pins, approved isolated workspace and serialized desktop validation window. Preserve Crypt, ATLAS-C and LAB-OBS-A continuation.
