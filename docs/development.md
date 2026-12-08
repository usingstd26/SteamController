# Build

Use Windows x64, the stable .NET 10 LTS SDK (10.0.404 or newer in that series), Visual Studio
C++ Build Tools with the Windows SDK and CMake, Git, and Python 3. `global.json` keeps builds
on stable .NET 10.
To compile the application directly:

```powershell
dotnet build .\SteamDeckTools.sln
```

Prepare the release inputs from the repository root:

```powershell
git submodule update --init --recursive
python -m pip install -r .\scripts\requirements-build.txt
dotnet restore .\SteamController\SteamController.csproj --runtime win-x64 -p:SelfContained=true -p:PublishSingleFile=true
```

Get `ViGEmBus_1.22.0_x64_x86_arm64.exe` from the
[official release](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0) and store it under
`.tmp`. The build verifies its Authenticode certificate and the exact SHA-256 listed in the
[Windows Package Manager manifest](https://github.com/microsoft/winget-pkgs/blob/master/manifests/v/ViGEm/ViGEmBus/1.22.0/ViGEm.ViGEmBus.installer.yaml).

```powershell
.\scripts\build.ps1 -ViGEmSetup .\.tmp\ViGEmBus_1.22.0_x64_x86_arm64.exe -NoRestore
```

The build script compiles NSIS and zlib from the pinned source checkouts and uses that compiler
to make the offline installer. It publishes the self-contained app and writes setup and the
portable ZIP under `dist`. The driver's source and SDK are checked out under
`third_party\ViGEmBus`; the driver installer's Nefcon v1.6.0 helper source is under
`third_party\nefcon`. Setup uses the original signed driver release so Windows does not need
test signing or a change to Secure Boot. The driver binary is not checked into Git.
