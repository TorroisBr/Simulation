# City Studio owner — current status

**Architecture persistence PASS — 2026-12-16**

Architecture accepted City Studio 2 candidate `484005118344e24162e8d54daa9bb4bfdec8ff96` / tree `633e608dcc4dc6ba5448b60f725ccdc53d35c8a7`. Admission captures and validates the baseline before encoding, stale Saves reject at commit, and the reversed-completion regression preserves the later revision. NTFS rename, sharing and recovery remain intact. [Hosted evidence](https://github.com/TorroisBr/Simulation/actions/runs/49907205848) passed 17/17 with TRX reconciliation.

City may proceed with bounded Studio integration through the existing selection/navigation API. Bind callbacks to the active publication token and Save to the stable session/base and captured revision. Preserve newer edits and Undo, retain the current pair on failed Save or reload, and surface recovery explicitly. Verify Save/reopen, stale callbacks, Undo and geometry preservation. Native interactive acceptance remains separate. [Architecture disposition](https://github.com/TorroisBr/Simulation/commit/04d553be2b077ac76a95a697f0a0832fa4514176)


## Owner native acceptance

The product owner confirmed City Studio 1 native PASS for navigation, selection and Inspector synchronization, viewport zoom and search. Together with [run 49717890607](https://github.com/TorroisBr/Simulation/actions/runs/49717890607), this closes City 1 acceptance. Search directory filtering and restoration remain a nonblocking backlog improvement. Save and content editing belong to City 2.

**Updated** — 2026-12-16 (BRT)

## City Studio 2 persistence

The implementation candidate is `484005118344e24162e8d54daa9bb4bfdec8ff96` / tree `633e608dcc4dc6ba5448b60f725ccdc53d35c8a7` on `codex/city/studio-2-persistence-20261215`. It descends from validated domain/codec source `600f87e89d9fe6a1d1d2e25bb09977ee8d785a91` and follows approved design `5ff93e2f36a148750c54da8f078389559614738a`.

The candidate adds the NTFS companion store, revision capture and focused tests. It uses guarded handles, relative no-overwrite rename, named identity and digest verification, and explicit recovery. City v1 geometry and bytes remain unchanged.

[Run 49718082449](https://github.com/TorroisBr/Simulation/actions/runs/49718082449) built successfully but failed 2/16 tests. [Diagnostic run 49902157035](https://github.com/TorroisBr/Simulation/actions/runs/49902157035) stopped at CS0168 in diagnostic code. [Run 49902755927](https://github.com/TorroisBr/Simulation/actions/runs/49902755927) identified Win32 error 87 in rename. The successor uses native handle-relative rename. [Run 49903263691](https://github.com/TorroisBr/Simulation/actions/runs/49903263691), workflow `40ddf6659e547fa233eea82bf9e762b334510cde`, passed locked restore, Release build, 16/16 focused tests and TRX reconciliation. Original TRX is retained in the run artifact.

The concurrency correction captures and validates the disk baseline at Save admission before encoding, then rechecks it at commit. A deterministic regression completes a later Save first and verifies rejection of the earlier Save. [Run 49907205848](https://github.com/TorroisBr/Simulation/actions/runs/49907205848), workflow `5bfccbf251d25398bb42157993fc4e9da699fc85`, passed locked restore, Release build and 17/17 focused tests with TRX reconciliation. Independent Architecture review of this successor remains pending. Review the exact candidate against the approved Windows/NTFS contract, including recovery, sharing and revision concurrency. Native Studio integration and acceptance remain separate.

## City Studio 1 qualification

Corrected source `ac4f55675226013bd5bf88045839a61ffb7e0083` / tree `120ac47c10fd4c436a41d42df7e3031b4e4e42bf` preserves fixture bytes and processes Avalonia events before search assertions. Workflow `5a1a1fc675a7c49031853593a47c93d6b56c93b7` / tree `79d76da19505d5412b57437961dcac3ab40597b6` retains separate original per-project TRX.

[Run 49717890607](https://github.com/TorroisBr/Simulation/actions/runs/49717890607) passed locked restore, Release build, full tests (City.Tests 34/34, City.Studio.Tests 14/14), TRX reconciliation (48/48) and self-contained win-x64 publish. Original TRX artifact 16961748385 contains both reports. Native interactive acceptance passed with the product owner.

## Studio integration preparation

The persistence correction `484005118344e24162e8d54daa9bb4bfdec8ff96` passed 17/17 hosted tests. Architecture's published report still describes the finding on predecessor `8f7d18c`. Exact successor review is pending. Integration implementation will follow its PASS.

The bounded increment will extend CitySession with a stable document session, active authored snapshot, persisted revision and undo/redo history. Open validates the City base and companion before publishing the pair. A stale or invalid companion leaves a new City browseable with the companion protected; failed reload preserves the current pair and edits. Save captures the authored snapshot and uses CityCompanionStore; dirty state compares the active revision with the persisted revision, including when a newer revision is published during Save.

MainWindow will expose Save for the current pair, resolve unsaved work before switching documents, display conflicts and offer explicit recovery. Recovery uses RestoreInterruptedSave and retains edits on failure. Selection callbacks must bind to the active snapshot pair. City v1 geometry and Shared Viewport remain the map authority.

Focused coverage will exercise Save/Open, failed reload, conflict, recovery, revision changes during Save and undo after reopen. Headless interaction and native acceptance follow the existing City Studio route. City 1's completed 48/48 and win-x64 publication remain recorded above.

## City Studio 1 native handoff

[Native package run 49949309118](https://github.com/TorroisBr/Simulation/actions/runs/49949309118) passed for City Studio 1 source `ac4f55675226013bd5bf88045839a61ffb7e0083` and workflow `ed231e363c6c5861c89dc1992f50aa4b3f5d29e0`. The owner package was downloaded and its archive SHA-256 matched the published artifact digest. The executable and writable seed-0 test document were verified locally. Native acceptance is pending owner execution.

## City Studio 2 integration

Architecture published PASS for persistence correction `484005118344e24162e8d54daa9bb4bfdec8ff96`. Its 17/17 hosted result remains accepted. Session and window integration work has started on an isolated branch. Integration validation and independent review remain pending.
