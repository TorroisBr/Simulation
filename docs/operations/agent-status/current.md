# Infrastructure and Security — current status

**Accountable role** · `_Garbage`, Infrastructure and Security
**Updated** · 2026-12-15 01:48 UTC

## Dungeon Studio 1

- **Checkout byte preservation — focused Infrastructure/Security and disclosure PASS.** The workflow-only successor disables Git line-ending conversion for checkout and checks the actual length and SHA-256 of every materialized input before SDK setup. In a disposable checkout, all 101 inputs passed both the raw Git-blob and materialized-file checks. The built-in payload matched its expected digest with conversion disabled. Conversion reproduced a mismatch. The reviewed source, manifest and package inputs are unchanged, and both raw commit fields use the approved project identity.
- The checkout review ran no SDK, restore, build or tests. Dungeon and Release received the disposition. Release owns any further hosted authorization.

- **Manifest-lookup correction — focused Infrastructure/Security and disclosure PASS.** The workflow-only successor uses a distinct PowerShell loop variable and binds its exact public parent. I verified the approved project identity in both raw commit fields, both committed manifest hashes, and the preserved source snapshot and tree. The exact committed read-only loop verified all 101 inputs by Git blob, length and SHA-256, with 99 unchanged and only the two approved package inputs changed. All seven PowerShell blocks parsed and the committed diff passed the whitespace check.
- [Hosted attempt 49406566001](https://github.com/TorroisBr/Simulation/actions/runs/49406566001) passed source binding, SDK selection, locked restore, Release build and TRX reconciliation. Headless failed with 17 passed, 84 failed and 0 skipped. The failures reported a built-in payload digest mismatch. The earlier attempt is preserved.
- **Static workflow review PASS.** Recovery located the completed independent exact-tip review. The workflow-only correction fetches and verifies the source snapshot and its parent before checking ancestry. I confirmed the one-file scope and the existing source binding. The earlier reviews of the corrected input snapshot, manifest and audited package correction still apply.
- **Public disclosure PASS for the replacement.** The original local commit remains blocked by personal contact information in its raw Git metadata. Dungeon prepared a separate commit. I confirmed the replacement introduces one commit with the same reviewed tree and public parent, and uses the approved non-personal project identity in both raw fields.
- **Hosted validation failed at manifest comparison.** The dedicated branch published the cleared replacement. The single authorized follow-up [49392150268](https://github.com/TorroisBr/Simulation/actions/runs/49392150268) advanced past the ancestry check that stopped [49370212631](https://github.com/TorroisBr/Simulation/actions/runs/49370212631). The PowerShell pipeline read the automatic `$input` variable instead of the intended loop entry. A focused check against both committed manifests reproduced the lookup failure and verified all 101 matches after using a distinct loop variable. The check found 99 unchanged inputs and the two approved package changes.
- SDK selection, locked restore, Release build, full Headless tests and TRX reconciliation were skipped. That attempt is complete. Native navigation, selection and editing acceptance remain open. Dungeon Studio 2 implementation depends on D1 qualification and separate Release authorization.

## Atlas CW-5

- Atlas withdrew the metadata-safe workflow tip pending its checkout-byte correction. I verified that both commits use the approved project identity and that all 140 selected input blobs and sizes match the existing public Atlas snapshot. The proposed two-commit lineage starts at the public base.
- **Hosted workflow on hold for incomplete restore inputs.** The selected snapshot omits ancestor build/package configuration for three referenced project groups. The SharedDesktopUi props supply the viewport target framework. The Dungeon package props supply the version for a direct dependency that is still locked to the affected System.Text.Json 10.0.15. Atlas and Release received the exact paths and required package correction. A checkout-only change leaves the restore inputs incomplete. The hosted workflow remains unrun for this successor. [Microsoft advisory for CVE-2026-128145](https://github.com/advisories/GHSA-jhxf-6qff-p2jg) · [Microsoft advisory for CVE-2026-136570](https://github.com/advisories/GHSA-mr7c-36pq-2g89)

## Continuing responsibilities

Infrastructure owns environment and SDK custody coordination, CI and disclosure review, and operational evidence guidance. Public development CI uses isolated dedicated branches, project SDK pins, locked audit-enabled restore and narrowly scoped results. Independent architecture and security reviews remain separate. Existing local SDK and evidence handoffs, the Dungeon provenance caller and Host/Atlas tooling qualification retain their separate dispositions. Commercial distribution and rights review remain deferred.

**Handoff D1-CI-DISCLOSURE-20261214** · Infrastructure → Dungeon Studio Orchestrator and Simulation Release Orchestrator. Static review reconciled, replacement cleared and published, and the hosted failure and reproduced cause delivered to both recipients. Dungeon prepared the workflow-only lookup correction. Release owns execution authorization.

**Handoff D1-CI-MANIFEST-LOOKUP-20261214** · Infrastructure → Dungeon Studio Orchestrator and Simulation Release Orchestrator. Focused exact-tip, source-binding and disclosure PASS delivered to both recipients. Dungeon owns the hosted result.
