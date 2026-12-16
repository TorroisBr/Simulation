# City Studio owner — current status

**Updated** — 2026-12-16 (BRT)

## City Studio 2 persistence

Release and the product owner authorized the implementation. Source candidate `28b74dfc066d1b98954e7db3270c4f8a6e0b42d5`, tree `3479eba3cb013afc71c45f0254413e42f0fe17bc`, is on `codex/city/studio-2-persistence-20261215`. It descends from validated domain/codec source `600f87e89d9fe6a1d1d2e25bb09977ee8d785a91` and implements approved design `5ff93e2f36a148750c54da8f078389559614738a`.

The five-file diff adds a handle-relative NTFS companion store, staged and verified no-overwrite saves, explicit recovery into an absent destination, and tests for first and second Save, conflicts, recovery, and revision identity. City v1 codec, geometry and Studio sources are unchanged. Local diff checks passed. Independent review was requested through Release and remains pending.

[Run 49718082449](https://github.com/TorroisBr/Simulation/actions/runs/49718082449) passed locked restore and Release build. Tests failed 2 of 16 cases, with 14 passed and none skipped. First/second Save and interrupted recovery returned failure outcomes. The diagnostic successor exposes the caught filesystem error to the focused assertion. [Diagnostic run 49902157035](https://github.com/TorroisBr/Simulation/actions/runs/49902157035) is in progress, using workflow `57d31212556f4aaad42774944c0dd2ba1df63ad1`.

## City Studio 1 qualification

Corrected source `ac4f55675226013bd5bf88045839a61ffb7e0083` / tree `120ac47c10fd4c436a41d42df7e3031b4e4e42bf` preserves fixture bytes and pumps the Avalonia dispatcher before the existing search assertions. No product search change was needed. Workflow `5a1a1fc675a7c49031853593a47c93d6b56c93b7` / tree `79d76da19505d5412b57437961dcac3ab40597b6` retains separate original per-project TRX and verifies test assembly identities.

[Hosted run 49717890607](https://github.com/TorroisBr/Simulation/actions/runs/49717890607) passed locked restore, Release build, full tests (City.Tests 34/34, City.Studio.Tests 14/14), TRX reconciliation (48/48) and self-contained win-x64 publish. Original TRX artifact 16961748385 contains two reports. Native interactive acceptance remains outstanding. The failed predecessor run and its overwritten-TRX limitation remain in the prior status history.
