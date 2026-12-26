# City Foundation v1

Standalone local City geometry authoring and project file tooling. The domain is an immutable local-centimetre model; it has no Simulation, WorldId, Atlas, Dungeon, or Unity authority. The application consumes the pinned `SharedDesktopUi` viewport source by project reference.

The app-local SDK is pinned to .NET 10.0.404. Package versions are centralized and each package-bearing project commits a lock file. After locked restore, builds and Windows publish run with `--no-restore` so packaging can be repeated offline.

From this directory:

```powershell
dotnet restore .\CityStudio.sln --locked-mode -m:1 -p:BuildInParallel=false
dotnet build .\CityStudio.sln --configuration Release --no-restore -p:UseSharedCompilation=false -p:BuildInParallel=false -m:1
dotnet test .\CityStudio.sln --configuration Release --no-build --no-restore -p:BuildInParallel=false -m:1
dotnet publish .\src\City.Studio\City.Studio.csproj --configuration Release --runtime win-x64 --self-contained true --no-restore -p:UseSharedCompilation=false -p:BuildInParallel=false -m:1 --output .\.codex-work\publish\win-x64
```

The domain project targets `netstandard2.1` and has no package references. Project file handling targets `net10.0`; the Studio is a small Avalonia Windows x64 host. Test fixtures and evidence are not copied into the shipping application.
