# City Studio owner — current status

**Updated** — 2026-12-16 (BRT)

## City Studio 2 persistence

Release and the product owner authorized the implementation. Source candidate `f2d3740c43fc7c5b3c419bfad95f76eb4f9fe1b6`, tree `3479eba3cb013afc71c45f0254413e42f0fe17bc`, is on `codex/city/studio-2-persistence-20261215`. It descends from validated domain/codec source `600f87e89d9fe6a1d1d2e25bb09977ee8d785a91` and implements approved design `5ff93e2f36a148750c54da8f078389559614738a`.

The five-file diff adds a handle-relative NTFS companion store, staged and verified no-overwrite saves, explicit recovery into an absent destination, and tests for first and second Save, conflicts, recovery, and revision identity. City v1 codec, geometry and Studio sources are unchanged. Local diff checks passed. Independent review was requested through Release and remains pending.

[Focused hosted development run](https://github.com/TorroisBr/Simulation/actions/runs/49718082449) is in progress at this checkpoint. It binds workflow `414d65adf1f745ab7537c694d49fe6168ad995b2` to the exact candidate and selects persistence, revision and City v1 generation tests. The baseline's prior domain/codec result remains [25/25](https://github.com/TorroisBr/Simulation/actions/runs/49370986486).

## City Studio 1 qualification

Corrected source `ac4f55675226013bd5bf88045839a61ffb7e0083` / tree `120ac47c10fd4c436a41d42df7e3031b4e4e42bf` preserves fixture bytes and pumps the Avalonia dispatcher before the existing search assertions. No product search change was needed. Workflow `5a1a1fc675a7c49031853593a47c93d6b56c93b7` / tree `79d76da19505d5412b57437961dcac3ab40597b6` retains separate original per-project TRX and verifies test assembly identities.

[Hosted run 49717890607](https://github.com/TorroisBr/Simulation/actions/runs/49717890607) passed locked restore, Release build, full tests (City.Tests 34/34, City.Studio.Tests 14/14), TRX reconciliation (48/48) and self-contained win-x64 publish. Original TRX artifact 16961748385 contains two reports. Native interactive acceptance remains outstanding. The failed predecessor run and its overwritten-TRX limitation remain in the prior status history.
