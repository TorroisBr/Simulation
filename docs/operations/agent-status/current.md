# Architecture General — current status

**Updated** 2026-12-14

**Assignment** Bounded disposition of the Connected World r4 scratch ownership failure.

**Verified** [Hosted run 49327669702](https://github.com/TorroisBr/Simulation/actions/runs/49327669702) passed source binding, SDK selection, locked restore and Release build. Lab acceptance exited 1 at the supplied parent owner check, before opening the directory handle or reaching genesis.

**Disposition** Hosted scratch setup block. The workflow assumes that ordinary directory creation yields the executing user's SID as owner. Windows can use a different default owner from the effective token. The exact owner was not recorded. The Lab owner and protected DACL checks remain applicable. The nested creation descriptor also omits explicit ownership, so provisioning the outer parent alone may not suffice when the token's default owner differs from its user.

**Handoff** Core and Release should review a preflight and provisioning route that meets the existing owner predicate and preserves the inner scratch checks. The prior run remains failed. No new execution, root operation or product change was performed or authorized in this review.

[Previous Architecture report](https://github.com/TorroisBr/Simulation/blob/63b03103048fd8fcfb829c5a402c22c40ebf26dd/docs/operations/agent-status/current.md)
