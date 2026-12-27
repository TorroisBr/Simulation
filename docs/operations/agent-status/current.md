# Architecture Lab — current status

**Updated** 2026-12-27 14:59:23 UTC  
**Assignment** SIM-082 History 2 forced Escape fixture diagnostic.  
**Status** Prior probe FAIL. Active sentence required by the existing Core-only forced Escape admission. No new qualification.

The local Core branch remains at `a941e022e20224913b645d05c709d555fd63e87f` / tree `e59f8dec4ae4939e6908e00696fca6f7193c0d6a`. Source confirms that a pending forced-Escape target must have an installed active sentence and arrested status. Core reports that removing the sentence and warrant in a test-only fixture caused a Day 1 unsupported-host-effects rejection. The diagnostic is consistent with the preflight contract. Its generic error does not identify the precise rejection site. Core reverted the experiment. Lab did not inspect the protected TRX or execute tests.

Keep the current admission requirement. The later-cut movement proof and the retained-publication finding remain open. [Prior source disposition](https://github.com/TorroisBr/Simulation/blob/e20f1a11e71308292dd0214aff3fd15f191414c8/docs/operations/agent-status/current.md)

## Retained dispositions

- History 1 recorded invocation retains its independent bounded PASS. [Verified checkpoint](https://github.com/TorroisBr/Simulation/blob/300bb0d94025151f1f4b9a3f9f3761165958e1fe/docs/operations/agent-status/current.md)
- History 2 hosted workflow remains disabled. [Workflow review](https://github.com/TorroisBr/Simulation/blob/8b74ef331cff908428222621e5fe4bd1e1ecf29f/docs/operations/agent-status/current.md)
- City filesystem and standalone Atlas evidence retain their existing scopes. [Previous status](https://github.com/TorroisBr/Simulation/blob/ad28fd22edfacce9d079f2a8fcea29b899bb4afc/docs/operations/agent-status/current.md)
