param(
    [Parameter(Mandatory)]
    [string]$BuildDirectory
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$python = (Get-Command python -CommandType Application | Select-Object -First 1).Source
$cmake = (Get-Command cmake -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1).Source
if (!$cmake) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    $vs = & $vswhere -latest -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
    if (!$vs) {
        throw 'Install Visual Studio C++ Build Tools with the Windows SDK and CMake.'
    }
    $cmake = Join-Path $vs 'Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe'
}

function Invoke-Tool($Tool, [string[]]$Arguments) {
    & $Tool @Arguments | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw "$Tool failed (exit code $LASTEXITCODE)."
    }
}

foreach ($source in 'nsis', 'zlib') {
    $checkout = Join-Path $root "third_party\$source"
    $tree = Join-Path $BuildDirectory $source
    if (!(Test-Path -LiteralPath (Join-Path $checkout '.git'))) {
        throw "Source checkout '$source' is missing. Run git submodule update --init --recursive."
    }
    $archive = Join-Path $BuildDirectory "$source.tar"
    Invoke-Tool git @('-C', $checkout, 'archive', '--format=tar', "--output=$archive", 'HEAD')
    $null = New-Item -ItemType Directory -Path $tree
    Invoke-Tool tar.exe @('-xf', $archive, '-C', $tree)
}

$zlib = Join-Path $BuildDirectory 'zlib-install'
$zlibBuild = Join-Path $BuildDirectory 'zlib-build'
Invoke-Tool $cmake @('-S', (Join-Path $BuildDirectory 'zlib'), '-B', $zlibBuild, '-A', 'Win32',
    '-DZLIB_BUILD_SHARED=OFF', '-DZLIB_BUILD_TESTING=OFF',
    '-DCMAKE_MSVC_RUNTIME_LIBRARY=MultiThreaded', "-DCMAKE_INSTALL_PREFIX=$zlib")
Invoke-Tool $cmake @('--build', $zlibBuild, '--config', 'Release', '--target', 'install')
$zlibLibrary = @(Get-ChildItem -LiteralPath (Join-Path $zlib 'lib') -Filter '*.lib')
if ($zlibLibrary.Count -ne 1) {
    throw 'Expected exactly one source-built zlib static library.'
}
Copy-Item -LiteralPath $zlibLibrary[0].FullName -Destination (Join-Path $zlib 'lib\zdll.lib')

$nsis = Join-Path $BuildDirectory 'nsis-install'
Invoke-Tool $python @('-m', 'SCons', '-C', (Join-Path $BuildDirectory 'nsis'), '-j', '4',
    'VERSION=3.13', 'TARGET_ARCH=x86', "ZLIB_W32=$zlib", "PREFIX=$nsis",
    'SKIPUTILS=Library/RegTool,MakeLangId,Makensisw,NSIS Menu,SubStart,VPatch/Source/GenPat,zip2exe',
    'SKIPMISC=MultiUser,Modern UI,VPatch',
    'SKIPPLUGINS=AdvSplash,Banner,BgImage,Dialer,InstallOptions,LangDLL,Library/TypeLib,Math,nsExec,NSISdl,Splash,StartMenu,UserInfo,VPatch/Source/Plugin',
    'install-data', 'install-conf')

$compiler = Join-Path $nsis 'Bin\makensis.exe'
if (!(Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw 'The NSIS source build did not produce makensis.exe.'
}
$compiler
