# Native desktop acceptance packages

The reusable workflow `.github/workflows/native-desktop-package.yml` packages
City, Dungeon or Atlas on a Windows x64 runner. It does not launch an application,
run qualification tests, publish source, or promote a candidate. Reuse the
candidate's independently accepted test evidence and retain the original run
links separately. A package is a development acceptance deliverable.

## Before calling

1. Review the exact candidate, its complete newly exposed ancestry and selected
   source closure. Use a minimal snapshot on an already public parent when public
   CI is authorized. A previous candidate's disclosure approval does not cover
   a new candidate. Obtain owner approval for the precise source and artifacts.
   Check repository visibility and artifact access and retention policy.
2. Confirm the candidate uses SDK 10.0.404, committed lock files and the reviewed
   win-x64 runtime 10.0.15. The workflow performs locked, audited restore and
   self-contained publish without modifying project configuration. City and
   Atlas restore their solution without a global RID to preserve the referenced
   City lock graphs. Dungeon restores the application with the win-x64 RID.
   A lock or runtime mismatch fails the job.
3. Pin the reusable workflow and tooling checkout to the same reviewed commit.
   The caller must run at the exact candidate SHA. Keep the caller on a dedicated
   development CI branch with minimal permissions. Do not use pull-request
   contexts that execute unreviewed source with privileged credentials.
4. For Atlas, obtain the reviewed, separately produced Host artifact described
   below. Its source and output require their own disclosure approval.

## Caller

Add a reviewed caller workflow to the isolated candidate. Replace the example
SHA with the reviewed tooling commit in both locations. The repository variable
must contain the exact approved source SHA for public or internal repositories.
Leave it unset until the corresponding disclosure decision exists.

```yaml
name: City native acceptance package
on:
  push:
    branches: [codex/ci/city-native-reviewed]
permissions:
  contents: read
  actions: read
jobs:
  native:
    uses: TorroisBr/Simulation/.github/workflows/native-desktop-package.yml@REVIEWED_TOOLING_SHA
    with:
      product: City
      source_sha: ${{ github.sha }}
      tooling_sha: REVIEWED_TOOLING_SHA
      disclosure_sha: ${{ vars.APPROVED_PUBLIC_SOURCE_SHA }}
```

Use `Dungeon` or `Atlas` for the other profiles. Atlas additionally requires
`host_run_id`, `host_artifact_id`, `host_source_sha`,
`host_manifest_sha256`, `host_exe_sha256` and, for public or internal
repositories, `host_disclosure_sha`. These are reviewed values, not values
derived automatically from the downloaded artifact. The producer must be a
successful run in the same repository with the specified head SHA. The
artifact root must contain `native-manifest.json` and the inventoried
self-contained Host files. The manifest schema is
`simulation-host-native/v1`, with `sourceCommit`, `runtimeMode` equal to
`self-contained-win-x64` or `portable-win-x64`, and `files` rows containing
relative `path`, `length` and lowercase `sha256`. Include
`Simulation.Lab.GenesisNet10.exe`, its managed assembly, dependency and runtime
configuration files at the root. For the self-contained mode include the
runtime there. For portable mode include the approved .NET 10.0.15 installation
under `runtime/`, with `dotnet.exe`, `host/fxr/10.0.15/` and
`shared/Microsoft.NETCore.App/10.0.15/`.
The consumer verifies the manifest and executable pins and every file before
copying to `win-x64/LabHost`. It also checks the supplied executable pin against
the exact Atlas candidate's tracked `PinnedLiveHostSessionFactory` constant.
The source blob identity is recorded in the package manifest. Portable mode
adds a root `Abrir.ps1` that sets
the runtime location only for the launched process. Existing framework-dependent
Host receipts need a reviewed producer adapter and portable runtime inventory,
or a self-contained producer package. Do not silently reinterpret an existing
receipt or replace a fixed apphost pin.

## Outputs and verification

The artifact contains `win-x64/`, editable copies under `fixtures/`, a
Brazilian Portuguese `LEIA-ME.txt` and `native-manifest.json`. The manifest
records source commit/tree, SDK, runtime, RID, executable hash, Host pins where
applicable, and each file's size and SHA-256. It excludes itself. The job checks
the x64 PE header, required runtime files, fixture Git blobs and published
content where applicable, then re-reads every inventory entry before upload.
The workflow returns the artifact ID and URL to the caller. Use the original
Actions run and artifact URL as the delivery reference.

Download and extract the entire artifact. Verify the manifest, executable and
fixture hashes against the reviewed run before manual acceptance. Preserve
originals and use writable fixture copies. Interactive testing requires explicit
owner consent for that session. A successful package does not establish manual
acceptance or production interoperability.

## Boundaries

The visibility check is a guardrail. It cannot establish disclosure rights or
inspect repository history for private material. The owner and independent
reviewers must approve the exact snapshot and any Host payload before the
caller is pushed. Do not upload private locators, credentials, protected
receipts, or unrelated history. GitHub artifact links require the access
permitted by the repository. If public disclosure is unavailable, use the
existing authorized local build route or obtain an approved private Actions
destination. Do not create a repository or transfer source without authority.
