# Build

On Windows x64, use the stable .NET 10 SDK (10.0.404 or newer in that series, as set in
[`global.json`](../global.json)):

```powershell
dotnet build .\SteamDeckTools.sln
```

## Offline release

Install Visual Studio C++ Build Tools with the Windows SDK and CMake, Git, and Python 3.
From the repository root:

```powershell
git submodule update --init --recursive
python -m pip install -r .\scripts\requirements-build.txt
dotnet restore .\SteamController\SteamController.csproj --runtime win-x64 -p:SelfContained=true -p:PublishSingleFile=true
```

Save [ViGEmBus_1.22.0_x64_x86_arm64.exe](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0)
under `.tmp`. The build checks its Authenticode certificate and
[SHA-256](https://github.com/microsoft/winget-pkgs/blob/master/manifests/v/ViGEm/ViGEmBus/1.22.0/ViGEm.ViGEmBus.installer.yaml).

```powershell
.\scripts\build.ps1 -ViGEmSetup .\.tmp\ViGEmBus_1.22.0_x64_x86_arm64.exe -NoRestore
```

The script builds NSIS and zlib from pinned source, then writes setup and a self-contained ZIP
to `dist` using the version in [`VERSION`](../VERSION). The driver source and SDK are under
`third_party\ViGEmBus`; the driver's Nefcon v1.6.0 helper source is under `third_party\nefcon`.
Setup bundles the original signed driver, which is not checked into Git and needs no changes
to Windows test signing or Secure Boot.
