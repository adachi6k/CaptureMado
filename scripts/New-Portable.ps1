#requires -Version 7.2
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'Use Windows x64 with the .NET 10 SDK.' }

$root = Split-Path -Parent $PSScriptRoot
$props = [xml](Get-Content -LiteralPath (Join-Path $root 'Source/Directory.Build.props') -Raw)
$version = $props.Project.PropertyGroup.Version
if ($version -notmatch '^[0-9]+\.[0-9]+\.[0-9]+$') { throw "Unexpected version: $version" }
$name = "CaptureMado-v$version-win-x64-portable"
$parent = [IO.Directory]::CreateDirectory((Join-Path $root 'artifacts/portable')).FullName
$run = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [guid]::NewGuid().ToString('N').Substring(0,8)
$stage = Join-Path $parent ".tmp-$run"
$result = Join-Path $parent $run
$app = Join-Path $stage $name
$out = Join-Path $stage 'out'

. (Join-Path $PSScriptRoot 'Publish-Pair.ps1')

# Only package fresh publish outputs. Never read a running app's directory.
New-Item -ItemType Directory -Path $stage | Out-Null
try {
    Publish-CaptureMadoPair $app $stage
    # Use the Windows .NET Framework compiler so the launcher needs no sidecar DLLs.
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
    $info = Join-Path $stage 'Version.cs'
    Set-Content -LiteralPath $info -Value ('[assembly: System.Reflection.AssemblyVersion("' + $version + '.0")]')
    & $compiler /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 "/out:$app\CaptureMado.exe" "/win32icon:$app\Runtime\App.ico" $info (Join-Path $PSScriptRoot 'PortableLauncher.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Portable launcher build failed' }
    Copy-Item -LiteralPath (Join-Path $root 'PORTABLE.md') -Destination $app

    $required = @('CaptureMado.exe', 'PORTABLE.md')
    foreach ($entry in Get-ChildItem -LiteralPath $app -Force) {
        if ($entry.Name -notin ($required + @('Runtime','Mcp'))) { throw "Unexpected root entry: $entry" }
    }
    foreach ($file in $required) {
        if (!(Get-Item -LiteralPath (Join-Path $app $file)).Length) { throw "Empty file: $file" }
    }
    $files = @(Test-CaptureMadoPair $app (Join-Path $app 'Runtime') (Join-Path $app 'Mcp/CaptureMado.Mcp.exe') $version)

    [IO.Directory]::CreateDirectory($out) | Out-Null
    $zip = Join-Path $out "$name.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($app, $zip, [IO.Compression.CompressionLevel]::Optimal, $true)
    $archive = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
        foreach ($file in $files) {
            $path = [IO.Path]::GetRelativePath($stage, $file.FullName).Replace('\','/')
            $entry = $archive.GetEntry($path)
            if (!$entry -or $entry.Length -ne $file.Length) { throw "ZIP entry mismatch: $path" }
            $stream = $entry.Open()
            try { $actual = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash }
            finally { $stream.Dispose() }
            if ($actual -ne (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash) {
                throw "ZIP content mismatch: $path"
            }
        }
    } finally { $archive.Dispose() }

    $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText((Join-Path $out 'SHA256SUMS.txt'), "$hash  $name.zip`n", [Text.Encoding]::ASCII)
    # Make the pair visible together, without overwriting a previous build.
    [IO.Directory]::Move($out, $result)
    Write-Host "Verified $($files.Count) files. Output: $result"
    Write-Host "$hash  $name.zip"
} finally {
    $resolved = (Resolve-Path -LiteralPath $stage).ProviderPath
    if ((Split-Path -Parent $resolved) -eq $parent -and (Split-Path -Leaf $resolved) -eq ".tmp-$run") {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
