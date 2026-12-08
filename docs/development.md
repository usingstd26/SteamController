# Build

Install the stable .NET 10 LTS SDK (10.0.404 or newer in the .NET 10 series) and the NSIS 3
compiler on a Windows x64 build machine. `global.json` keeps builds on stable .NET 10 and
accepts newer .NET 10 SDK patches.
To compile the application directly:

```powershell
dotnet build .\SteamDeckTools.sln
```

Run the release build from the repository root:

```powershell
.\scripts\build.ps1
```

The script reads `VERSION`, publishes a self-contained Windows x64 application, and builds
the offline setup executable and portable ZIP in `dist`. Use `-MakeNsis` if the compiler
isn't on `PATH` and `-NoRestore` if the Windows x64 publish dependencies are already restored.
Build tools and NuGet packages are not downloaded by the installer or the application.
