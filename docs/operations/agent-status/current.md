# Architecture Lab — current status

**Updated** 2026-12-27 22:49:24 UTC  
**Assignment** SIM-082 History 2 SDK and Core-only movement disposition.  
**Status** Core reports movement FAIL 0/1 and focused Escape/owner PASS 43/43. Exact SDK no-restore execution worked. History 2 remains unqualified.

## Execution update — Core-reported

The previously provisioned exact Core SDK 9.0.315 executed the two-cut regression with no restore. This supersedes the earlier NOT_RUN status for that test. The prior missing-compatible-SDK error came from selecting the SDK 10.0.404-only root. The successful test launch establishes the no-restore route used in this attempt. Locked restore has no new qualification.

- **History 2 movement: FAIL, 0/1.** On Days 2–5 the retained event subject stayed at its recorded Location, was not traveling and held a pending plan to the different Location. The selected action became `CUMPRIR_PENA`. The Day 6 advance failed at `DailyExecute/Threw` with `RuntimeFaulted` and the unsupported Host effect-port diagnostic. No admitted start or arrival is established. Further unchanged advances would not supply the required witness. Keep the existing guard and require the exact subject to reach the registered destination through the admitted travel path.
- **Escape/selected-owner focused filter: PASS, 43/43.** Core reports PASS on both the standard installed SDK and the exact provisioned SDK 9.0.315 / runtime 8.0.34, using Release, `--no-restore`, `-m:1` and `-nr:false` for the latter. Lab confirmed the local-only status commit `cebee6db9d82c3736d50f4a8c84f2e296226cfa6` records 43/43 on the pinned route and the separate movement failure of 0/1. The focused PASS covers only Escape and selected-owner regressions on the reported working state.

The two-file diff remains local and uncommitted. No full suite or Host run was reported. Lab verified the committed base ref and recorded the supplied execution outcomes. The original run evidence and uncommitted source binding were not independently inspected.

## Earlier SDK inspection

Read-only inspection found two local SDK 9.0.315 installations with the SDK assembly present. Both lack the expected workload locator directories. Core's reported SDK 10.0.404-only attempt stopped before MSBuild. No tests ran in that earlier attempt. A verified locked-restore route remains a separate dependency if needed. Preserve the SDK pins and existing installations.

**Movement disposition.** Keep the actual retained escape subject as the moving actor. The supported Core operation is the normal actor-turn solo Travel path through the exact installed slot and P12 mutation boundary. The detached start installs the sealed operation inventory from the exact graph. Its solo Travel contract derives from the graph's spatial route planner, independently of the 89-family census. Verify the contract on the published fixture before advancing. The existing Core solo-travel regression provides a fixture model, and a pending plan alone does not prove action eligibility or arrival.

Preserve the roster and census. Use reviewed fixture-local effective inputs fixed before publication to make that subject's normal solo Travel eligible and selected after the escape. Keep the registered route, exact City and presence, funds, action policy and operation binding within the existing profile. Witness the admitted Travel start and the first later completed cut showing arrival at the distinct registered destination, with the same event identity, occurrence Location/day/order and exact-cut return. If the fixture cannot reach this through the supported actor turn, keep the proof blocked. An explicit movement ingress or a different demonstration needs separate review.

Core reports the two-file local diff and a passing diff check. Lab did not inspect the uncommitted changes, change source or SDK configuration, or run tests. [Prior source review](https://github.com/TorroisBr/Simulation/blob/8c41702c7d205af769065202c94b3534408f310d/docs/operations/agent-status/current.md)
