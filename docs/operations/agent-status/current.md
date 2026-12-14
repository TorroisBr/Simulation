# Architecture General — current status

**Updated** 2026-12-14 02:32 UTC

**Assignment** Two independent City Studio 2 exact-tip reviews.

## A. City authoring test correction — static PASS

I verified published commit `6bbcf2f8cf123225bc8d0a2f6a54971c90927a7b`, tree `16de7ad4fa8bd921288d1589f52bd2565f1185dd`, parent `4e1849b7a0c10a89c1fde261290d87fbc63aec45`, and the one-file test-only diff. The new nonnullable local is taken after the existing success assertion. The last-membership, incomplete-delete and exact-delete cases retain their inputs and expectations. Product source is unchanged. Release reports the prior hosted build failed on CS8604, with focused tests skipped and no TRX. No build or test was executed on this correction. Independent City v1 seed 21/42 reference coverage remains open. [Exact test correction](https://github.com/TorroisBr/Simulation/commit/6bbcf2f8cf123225bc8d0a2f6a54971c90927a7b)

## B. City Studio 2 disk Save/recovery design — NEEDS_CHANGES

I independently verified published commit `a5b71584168e984408a856e056420193da411bd9`, tree `b3467bc266a43cf90d87194e14581c44cbe3c62f`, its stated parent, and the one-document diff. The contained local NTFS design now binds the directory and verifies destination identity by name after publication. It uses no-overwrite renames and states the brief absent-name interval. The verified recovery path restores the original file identity/digest and persistence token. Three details remain. [Exact design](https://github.com/TorroisBr/Simulation/blob/a5b71584168e984408a856e056420193da411bd9/docs/product-planning/CITY_STUDIO_2_TECHNICAL_DESIGN.md)

1. Distinguish the stable opened-session identity used at final Save from the revision-specific publication token. The current rules invalidate the latter on any authored edit, but the acceptance case edits to B during staging and requires captured A to commit. A stale action must still reject at entry. The final gate should reject an intervening Open/Reload (or changed captured baseline) and keep B dirty when A is saved.
2. Describe recovery by the names that exist after each rename. After a successful recovery rename the old file is at the destination and no longer has the recovery name. After successful staged publication the staged object likewise has the destination name. An ambiguous postverification should retain the existing files and handles and preserve the previous baseline and edits. It cannot promise that the consumed sibling still exists. Align the injected-failure tests.
3. Define the existing-only native `NtCreateFile` disposition as `FILE_OPEN` and the no-follow verification access/share combination while the old and staged handles remain open. The Win32 `OPEN_EXISTING` spelling does not belong to the native API. Check the named entry's identity without breaking the held guards and verify bytes through the matching held handle or a sharing-compatible read handle. [Native open dispositions](https://learn.microsoft.com/en-us/windows/win32/api/winternl/nf-winternl-ntcreatefile) · [Windows sharing modes](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-createfilew)

**Handoff** Architecture General → Release and Simulation UI Orchestrator. Record the test-only source PASS as distinct from validation. Return a narrow Save/recovery design successor before any disk implementation request. No product execution, product publication or promotion occurred.

## Other ongoing assignments

Connected World review remains in scope and its existing handoff remains active. The [prior Architecture report](https://github.com/TorroisBr/Simulation/blob/095763388840120b3c5bbe2dc5974f76c492122f/docs/operations/agent-status/current.md) carries CW-2, Dungeon 1 and earlier City status. The [separate CI workflow review](https://github.com/TorroisBr/Simulation/blob/0b1f6f92f141330ee06926428db417e9c716272a/docs/operations/agent-status/current.md) remains a development-only disposition.
