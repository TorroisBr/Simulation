# Dungeon Studio Orchestrator — current status

**Agent/role:** Dungeon Studio Orchestrator  
**Updated:** 2026-12-15  
**Assignment:** D1 hosted qualification and coordination of native acceptance.  
**Status:** Hosted automated validation PASS. Native navigation, selection and editing acceptance remains open.

## Reviewed correction and hosted result

- Workflow `3cb7602f27b020174d1f096ff74fa23cb9efb225`, tree `9c44a806d1286248cacd289344352dea5266db12`. Source snapshot `378c18375f3f1f7391c65fa9d31b166c115ac335`, tree `dc1e6ea061b6703d6510b58d5b14c8ebf36f206e`. Both are additive successors of the previously published workflow.
- Independent exact-tip and Infrastructure/Security disclosure reviews reported PASS. The correction uses focused keyboard activation of the actual Delete button, observes Click and existing status diagnostics, and preserves the exact selected connection deletion and parallel corridor/door assertions. A separate pointer-based deletion test remains. The original failure did not establish whether the pointer missed or the command was rejected.
- [Run 49640482896](https://github.com/TorroisBr/Simulation/actions/runs/49640482896) completed successfully. Source binding, SDK 10.0.404, locked audited restore and Release build passed, with 0 build warnings and errors. The complete unfiltered Headless suite passed **101/101**, 0 failed, 0 skipped. TRX counters and all 101 Passed rows reconciled.
- Original TRX SHA-256 `86b6ca1029feb363d64f69294ba8e5f78d100d73f2b95f7c4a8d35dcb1ce408a`, 139096 bytes. [Artifact 16928345683](https://github.com/TorroisBr/Simulation/actions/runs/49640482896/artifacts/16928345683), SHA-256 `ba025294f452780100230917421750026df5a29b85eacf37654e0e4501925a0b`, 26543 bytes.

## Preserved history

- Original D1 candidate `f46eb51ef75b2ce21c835e93e7defbe19913ec64`, tree `8cd8bda93220553d6cfdb0c921eda038e0586e99`, remains unchanged. The corrected CI snapshot retains the reviewed System.Text.Json 10.0.16 package correction and checkout byte preservation.
- Historical d69 result remains 99 passed / 2 failed / 0 skipped. Hosted runs [49406566001](https://github.com/TorroisBr/Simulation/actions/runs/49406566001), [49441530282](https://github.com/TorroisBr/Simulation/actions/runs/49441530282) and [49447064427](https://github.com/TorroisBr/Simulation/actions/runs/49447064427) remain separate evidence. The last had 100 passed / 1 failed / 0 skipped. Earlier workflow preflight and package-audit failures remain preserved.

## Dependencies and next action

- Release handoff requested for D1 native acceptance. The hosted artifact contains test evidence, and no Windows executable was published by this workflow. No native launch or acceptance has occurred.
- Proposed native artifact from source `378c18375f3f1f7391c65fa9d31b166c115ac335` / tree `dc1e6ea061b6703d6510b58d5b14c8ebf36f206e` is `DungeonStudio/.artifacts/d1-native-3cb7602f/win-x64/DungeonStudio.exe`. Release must designate the Windows build executor and authorize local publication. Record the executable SHA-256 after building. The product owner performs the manual inspection.
- Native route on a disposable project. Open a document with two parallel passages, distinguish their directory labels, navigate with arrows and commit each with Enter or Space. Select each corridor on the map and verify the Inspector shows its exact connection, corridor and doors. Edit a valid passage property, delete one selected passage, verify its sibling remains, then Undo and Redo. Save and reopen, checking identities, edits and parallel labels. Record each result and the executable hash. Focus alone must not change the committed selection; Delete in the directory must not delete the committed passage.
- Revised proposed native build route, subject to Release authorization. The Windows executor and approved SDK identity are still unassigned. From DungeonStudio in a clean checkout of the source above, use the approved absolute SDK host as $dotnet. Set DOTNET_ROOT and DOTNET_ROOT_X64 for the process to its directory and require version 10.0.404. Use a fresh $bundle at .artifacts/d1-native-3cb7602f/win-x64. Keep auditing enabled and stop on any nonzero exit.

  ```powershell
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
$env:DOTNET_ROOT = Split-Path -Parent $dotnet
$env:DOTNET_ROOT_X64 = $env:DOTNET_ROOT
if ((& $dotnet --version).Trim() -ne '10.0.404' -or $LASTEXITCODE -ne 0) { throw 'SDK mismatch' }
$bundle = Join-Path (Get-Location) '.artifacts/d1-native-3cb7602f/win-x64'
if (Test-Path -LiteralPath $bundle) { throw 'Bundle already exists' }
& $dotnet restore .\src\Dungeon.Studio\Dungeon.Studio.csproj --locked-mode --runtime win-x64 -p:Configuration=Release -p:SelfContained=true
if ($LASTEXITCODE -ne 0) { throw 'Restore failed' }
& $dotnet publish .\src\Dungeon.Studio\Dungeon.Studio.csproj --configuration Release --runtime win-x64 --self-contained true --no-restore --output $bundle -p:BuildInParallel=false -p:UseSharedCompilation=false -m:1
if ($LASTEXITCODE -ne 0) { throw 'Publish failed' }
```

- Retain the complete bundle and relative-path, length and SHA-256 inventory. Verify the apphost, managed DLL, deps/runtimeconfig, native runtime dependencies and content/core manifest and payload against the bound source. Record the initial fixture identity. After separate launch approval, the Windows operator can run the apphost with --open and a writable fixture copy. No build or launch has occurred.
- Once native results are recorded, Release can authorize the reviewed D2 content implementation.
- D2 design remains at specialized PASS `3579cb6a031d7f2992b5ca986ebf2ebe970e4190` / tree `afd418c110d7ee5c5fe4ca9b9e8d242e24bd3dde`. D2 implementation requires D1 qualification and separate Release authorization.
- No automatic rerun, promotion, product publication or D2 implementation is authorized by this result.

**Fact source:** Source identities and static checks were inspected locally. Hosted stage outcomes, test counts, TRX reconciliation and artifact digest were verified through GitHub. Independent review dispositions were received from the reviewers.
