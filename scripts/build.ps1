param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot '..\dist'),
    [string]$MakeNsis = 'makensis',
    [switch]$NoRestore
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$compiler = (Get-Command $MakeNsis -CommandType Application).Source
$output = [IO.Directory]::CreateDirectory($OutputDirectory).FullName
$version = (Get-Content -LiteralPath (Join-Path $root 'VERSION') -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') {
    throw "Expected a three-part release version in VERSION, got '$version'."
}

$name = "SteamDeckController-$version-win-x64"
$temp = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ("SteamDeckController-" + [Guid]::NewGuid().ToString('N')))
Push-Location -LiteralPath $root
try {
    $payload = Join-Path $temp.FullName 'app'
    $publishArgs = @(
        'publish', (Join-Path $root 'SteamController\SteamController.csproj'),
        '--configuration', 'Release', '--runtime', 'win-x64', '--self-contained', 'true',
        '--output', $payload, "-p:Version=$version", '-p:PublishSingleFile=true',
        '-p:IncludeNativeLibrariesForSelfExtract=true', '-p:DebugType=None'
    )
    if ($NoRestore) {
        $publishArgs += '--no-restore'
    }
    & dotnet @publishArgs
    if ($LASTEXITCODE -ne 0) {
        throw "Release publish failed (exit code $LASTEXITCODE)."
    }

    Copy-Item -LiteralPath (Join-Path $root 'LICENSE.md'), (Join-Path $root 'THIRD-PARTY-NOTICES.txt'),
        (Join-Path $root 'docs\steam-controller.md'), (Join-Path $root 'docs\shortcuts.md') -Destination $payload

    $setup = Join-Path $temp.FullName "$name-setup.exe"
    & $compiler /V3 "/DVERSION=$version" "/DBUILD_DIR=$payload" "/DOUTPUT_FILE=$setup" (Join-Path $PSScriptRoot 'SteamDeckTools_Setup.nsi')
    if ($LASTEXITCODE -ne 0) {
        throw "Installer compilation failed (exit code $LASTEXITCODE)."
    }

    $archive = Join-Path $temp.FullName "$name-portable.zip"
    Compress-Archive -Path (Join-Path $payload '*') -DestinationPath $archive -CompressionLevel Optimal
    Move-Item -LiteralPath $setup, $archive -Destination $output -Force
}
finally {
    Pop-Location
    Remove-Item -LiteralPath $temp.FullName -Recurse -Force
}
