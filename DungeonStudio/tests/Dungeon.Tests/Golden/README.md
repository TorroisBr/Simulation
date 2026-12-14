# studio.comb/v1 golden vectors

Canonical UTF-8 project bytes are stored as one file per seed. Each fixture freezes all persisted IDs, semantic fields, room and corridor rings, door endpoints and provenance. The project SHA-256 covers the complete canonical document.

The frozen keys are `spine/count`, `leaf/NNNN/enabled`, `leaf/NNNN/side`, `room/{roomKey}/half-width`, and `room/{roomKey}/half-height`. Draw one enable bit for each non-exit spine slot. Evaluate side draws only for materialized leaves; the all-disabled fallback materializes `leaf/0000` and uses `leaf/0000/side`. Evaluate dimensions only for materialized rooms. Room keys are `spine/NNNN` and `leaf/NNNN`.

Use ordinal UTF-8 byte order for semantic room keys. The undirected edge member key is `Frame("studio-edge/v1", lowerRoomKey, higherRoomKey)`. A door member key is `Frame("studio-door/v1", edgeKeyBytes, owningRoomKey)`. Persisted IDs use `kind-v1-lowerhex(SHA256(Frame("studio-member/v1", requestDigestBytes, kind, memberKeyBytes)))`. Each framed field has an unsigned big-endian 32-bit byte length.

| Seed | Project SHA-256 | Request digest | Generation result digest | Project ID |
|---|---|---|---|---|
| 42 | `abbb58fa5f4a0c7ed3eb4acc7051fa1fb296f40261b529bf7a255c8524cd6306` | `bd38da8f561b03596a5530995d29d8002f687f56085c4ff385674cb19f31d2b7` | `caa0e87a0be7f6d8853d20ef1d5697102f3bcedfbecbe1c9850432d17d50b038` | `project-v1-4868963db073e0bd9a3cca8f63a3dfaf2b022fc2e9b366cfd553bfc1ac0ea92b` |
| -42 | `14c348dc4856e2d02d0a30ee18b099c57f91e3fa7105e535ea66a1abafe614a5` | `dea90cf469f547c86230f93522834079498c28914111afd3b9554f1d7d1f2e0a` | `7a29e46542166f0901767f1ec966ffcd9c3a44e50811b1234d65184dd83dcd65` | `project-v1-2015c780ddde2c4b7dd2716fc18c32219561406a35f363ba4eb9e71949bdb254` |
| 0 | `1a2adc726b2b52484785da94e7c6e52537ef3ebfa87438ddbb7cbc7f2413b1f0` | `175dc8f07b1776d63f06fa43cf22accdc72c1605b56bd6fce1afd9e5f7a5a221` | `b1bd61dbeded51027cb87406a3912ce465f570540347992b20eec4e4c1742fef` | `project-v1-5b5d5481ecc55d60cfa5807f1e831153e163071dbb59eef6ec5662067a88939b` |
| -9223372036854775808 | `d9b10b3a9721b01f47ccd2d3a1d50bc1a6827e2624261291a2d7444bb5771c13` | `89532ccce97d5abcd8e80dc14932601996faa87bbca6ec3bddcb0aae30250a38` | `e9d5ff4ac5f732986e4e20d9b21c28c56a0285383d60dc05dbb88bb3e9bb6f61` | `project-v1-a6b715206867687727e8f8b251f7626b929bf7bff3efa137b8756a774ed1ba4f` |
| 9223372036854775807 | `4139bc0078fe739a0e769f423414d64d494377dbd1f8daeb9348c510e6b78bdb` | `ca2602d14de7fd91a4709640958a80a0a1e190877cd290ffe4cddcb6e5e8b210` | `b608ae12b1c5037119f35b817a55216e532a4187cf1c5807163253be3543db50` | `project-v1-3266e705b8c146db74f018bf3c027e538fbf4cecd0af456d81002b2a84db3fd4` |

Bundled payload SHA-256: `9898b070d63dd93aad4e019ff3febbf3c3bfa6fbf90b34672df8a83b637acf58`. The full pack hash and lock fingerprint are inside each fixture.
