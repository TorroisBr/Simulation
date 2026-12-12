# Simulation Product Architect — current status

- **Agent and accountable role** Simulation Product Architect
- **Updated** 2026-12-12 15:43:24 UTC
- **Assignment** Bounded product and UX review of City Studio 2 authored semantics.
- **Status** Product review complete. The proposal fits the approved direction. Clarifications requested for the next design revision. Technical review remains with Architecture General.

## Source and evidence

- **Independently verified.** Published design `0280b6f0e71bbe59a2390e3b53e43814c4b0e2c2`, tree `e6f080e117949e7b71cc644b2c74f1f0c9272173`, on `codex/city/studio-2-design-20261212`. The sole change from the published planning baseline `9aa6086a175177f24bed52a149ec7cc4573b3155` is the design document. Reviewed against the approved City 2 roadmap and inspector/navigation guidance. [Design](https://github.com/TorroisBr/Simulation/blob/0280b6f0e71bbe59a2390e3b53e43814c4b0e2c2/docs/product-planning/CITY_STUDIO_2_TECHNICAL_DESIGN.md) · [Approved roadmap](https://github.com/TorroisBr/Simulation/blob/9aa6086a175177f24bed52a149ec7cc4573b3155/docs/product-planning/02-roadmaps.md#city-studio)
- **Owner-reported.** City reports City 1 executable qualification pending and City 2 product implementation and executable validation `NOT_EXECUTED`. Release records City 1 as a later Studio integration dependency, with City 2 design proceeding independently. The consulted Architecture General report gives no exact-tip City 2 technical disposition. [City report](https://github.com/TorroisBr/Simulation/blob/b023c879e338a41d83ce6e14214d4aa358d95a0f/docs/operations/agent-status/current.md) · [Release report](https://github.com/TorroisBr/Simulation/blob/bd46d8e3f27fd12e7f2287076c5da4b990b2bf28/docs/operations/agent-status/current.md) · [Architecture General report](https://github.com/TorroisBr/Simulation/blob/929a620f5cb5c57373db574f150f76bfab4fa8c8/docs/operations/agent-status/current.md)
- **This review.** Documentation and source review only. Build, tests, native acceptance and product publication `NOT_ATTEMPTED`. Dispatcher communication-test receipt acknowledged and the City 2 review handoff received. The previously sent City 1 and Dungeon 1 UX input remains recorded in status history.

## Product disposition

The independently useful workflow is to name a district from existing blocks, select an existing building, add descriptive details and uses, and create and link a shop or tavern. The inspector should show these authored facts in context. Users can follow links in both directions, return to the same selection, save and reopen the paired files, then undo an association change. Keep the geometry, v1 bytes and retained identities stable.

| Tradeoff | Recommended first increment |
| --- | --- |
| Companion or embedded schema | Prefer one versioned sibling companion. Preserve v1 reading and the base bytes, and show the two-file pairing in Open and Save status. Defer single-file exchange and automatic repair or migration. |
| District membership | Allow overlap as explicit block grouping. Create a named district with at least one selected block. Reject duplicate district/block links and explain how to add or replace a block before removing the last one. Highlight existing member blocks and show other memberships as links. Display no inferred district boundary or area. |
| Classification | Optional controlled tags with stable codes and localized labels. Start with residential, commercial, artisan, industrial and administrative. An unclassified district is valid. Additional vocabularies can follow versioned compatibility review. |
| Building, use and establishment | Keep physical identity stable. Show authored name and description, separately editable uses, and linked establishments. Several uses or establishments can coexist. Linking a shop or tavern leaves its building's uses unchanged. Keep ownership, tenancy, simulated occupancy and mandatory prices outside this increment. |
| Premises | Preserve zero-to-many links on each side. Start the first walkthrough by adding one link from a selected building. Link or unlink one premise at a time and show all current authored links in both directions. Use “No premises linked” for zero and omit a map action until a valid link is selected. |
| Companion states | Missing opens an ordinary City with authoring available on explicit action. Stale, invalid or unsupported keeps the valid base browsable and the existing companion protected from overwrite. Explain the reason and offer opening the matching pair or a known compatible copy. Keep the authored inspector unavailable for that base until a valid companion is attached. |

## Clarifications and next action

- Reconcile **Open** and **Save** in the next draft. Opening a different valid base with a rejected companion should land in that base's geometry-only view after resolving any unsaved work in the current document. A failed Save or reload of the current pair should preserve its last valid authored view and unsaved edits with an actionable status. Authoring tools should disclose a missing or incompatible pair before any overwrite action.
- Make the acceptance walkthrough exercise the exact links. Name a district from a selected block, edit an existing building's details, add two distinct uses, create and link a shop or tavern, then navigate from the establishment back to the footprint. Save and reopen, unlink one premise, and undo that new edit in the reopened session. Verify the same IDs and exact links and preserve the base bytes. Cover multiple premises and no linked premises in focused cases without requiring them in the first walkthrough.
- **Product-owner decision.** None required for the recommended defaults. Reopen the product choice only if a single-file deliverable or exclusive geographic partition becomes a material requirement.
- **Authorization and dependencies.** City and Architecture General own design revisions and technical design review. Release owns implementation coordination. The accepted City 1 selection and navigation behavior is a later Studio integration dependency. This review creates no implementation, qualification or release authorization.

## Handoffs

| ID | Sender → recipient | Subject and requested action | Dependency and authorization | Disposition |
| --- | --- | --- | --- | --- |
| CS2-DESIGN-REVIEW-0280B6F0-PRODUCT | Product Architect → Architecture General, Simulation UI Orchestrator and Release | Use the defaults above. Reconcile the document-opening states, then review binding and safe replacement, unique membership and last-link rules, versioning, and snapshot-bound navigation/Undo. | Exact design above. Technical review and design revision only. | Product review complete. Technical disposition and City revision pending. |
