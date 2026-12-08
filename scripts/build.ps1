param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot '..\dist'),
    [Parameter(Mandatory)]
    [string]$ViGEmSetup,
    [switch]$NoRestore
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$driverSource = (Resolve-Path -LiteralPath $ViGEmSetup).Path
$driverHash = '89220A7865076B342892F98865F3499FB7C4CFD673159E89D352C360FD014C6A'
if ((Get-FileHash -LiteralPath $driverSource -Algorithm SHA256).Hash -ne $driverHash) {
    throw 'ViGEmBus setup does not match the official v1.22.0 SHA-256.'
}
$signature = Get-AuthenticodeSignature -LiteralPath $driverSource
if ($signature.Status -ne 'Valid' -or
    $signature.SignerCertificate.Thumbprint -ne '1F431092EC96A80B41AB5317F53AC02EA6F9B89B') {
    throw 'ViGEmBus setup must have the valid release signature from Nefarius Software Solutions e.U.'
}
$output = [IO.Directory]::CreateDirectory($OutputDirectory).FullName
$version = (Get-Content -LiteralPath (Join-Path $root 'VERSION') -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') {
    throw "Expected a three-part release version in VERSION, got '$version'."
}

$name = "SteamDeckController-$version-win-x64"
$scratch = [IO.Directory]::CreateDirectory((Join-Path $root '.tmp')).FullName
$temp = New-Item -ItemType Directory -Path (Join-Path $scratch ("SteamDeckController-" + [Guid]::NewGuid().ToString('N')))
Push-Location -LiteralPath $root
try {
    $driver = Join-Path $temp.FullName 'ViGEmBus-Setup.exe'
    Copy-Item -LiteralPath $driverSource -Destination $driver
    if ((Get-FileHash -LiteralPath $driver -Algorithm SHA256).Hash -ne $driverHash) {
        throw 'ViGEmBus setup changed while being staged.'
    }
    $compiler = & (Join-Path $PSScriptRoot 'build-installer-tools.ps1') -BuildDirectory $temp.FullName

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
    Copy-Item -LiteralPath (Join-Path $root 'third_party\ViGEmBus\LICENSE') -Destination (Join-Path $payload 'Notices\ViGEmBus-LICENSE.txt')
    Copy-Item -LiteralPath (Join-Path $root 'third_party\ViGEmBus\sdk\LICENSE') -Destination (Join-Path $payload 'Notices\ViGEmClient-LICENSE.txt')
    Copy-Item -LiteralPath (Join-Path $root 'third_party\nefcon\LICENSE') -Destination (Join-Path $payload 'Notices\Nefcon-LICENSE.txt')
    Copy-Item -LiteralPath (Join-Path $root 'third_party\nsis\COPYING') -Destination (Join-Path $payload 'Notices\NSIS-LICENSE.txt')
    Copy-Item -LiteralPath (Join-Path $root 'third_party\zlib\LICENSE') -Destination (Join-Path $payload 'Notices\zlib-LICENSE.txt')

    $setup = Join-Path $temp.FullName "$name-setup.exe"
    & $compiler /V3 "/DVERSION=$version" "/DBUILD_DIR=$payload" "/DOUTPUT_FILE=$setup" "/DVIGEM_SETUP=$driver" (Join-Path $PSScriptRoot 'SteamDeckTools_Setup.nsi')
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
