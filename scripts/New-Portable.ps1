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

function Publish-CaptureMadoProject([string]$Project, [string]$Destination, [string[]]$Options = @()) {
    dotnet publish (Join-Path $root "Source/$Project") -c Release -r win-x64 --self-contained true -o $Destination @Options
    if ($LASTEXITCODE -ne 0) { throw "Publish failed for $Project" }
}

# Only package fresh publish outputs. Never read a running app's directory.
New-Item -ItemType Directory -Path $stage | Out-Null
try {
    $runtime = Join-Path $app 'Runtime'
    $bridge = Join-Path $stage 'bridge'
    $mcp = Join-Path $app 'Mcp'
    Publish-CaptureMadoProject 'CaptureMado' $runtime
    Publish-CaptureMadoProject 'Bridge' $bridge @("-p:PortableMcpDir=$mcp")
    # Compare independent publishes before sharing dependencies. Never overwrite a different build.
    foreach ($file in Get-ChildItem -LiteralPath $bridge -Recurse -File -Force) {
        $relative = [IO.Path]::GetRelativePath($bridge, $file.FullName)
        if ($relative -eq 'CaptureMado.Mcp.exe') { continue } # Replaced by the portable apphost.
        $target = Join-Path $runtime $relative
        if (Test-Path -LiteralPath $target) {
            if ((Get-FileHash -LiteralPath $file.FullName).Hash -ne (Get-FileHash -LiteralPath $target).Hash) {
                throw "Cannot share different runtime files: $relative"
            }
        } else {
            [IO.Directory]::CreateDirectory((Split-Path -Parent $target)) | Out-Null
            Copy-Item -LiteralPath $file.FullName -Destination $target
        }
    }
    if (@(Get-ChildItem -LiteralPath $mcp -Force).Count -ne 1) { throw 'Expected only the portable MCP host in Mcp' }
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
    $required += @('App.ico', 'Goma.png', 'App.xbf', 'MainWindow.xbf',
        'CaptureMado.pri', 'Microsoft.WindowsAppRuntime.dll', 'Microsoft.ui.xaml.dll',
        'Microsoft.Graphics.Canvas.dll', 'Microsoft.Graphics.Canvas.Interop.dll',
        'COMPONENT-TERMS.txt', 'licenses/NAudio-2.2.1.txt', 'licenses/Win2D-source.txt',
        'licenses/WindowsAppSDK/license.txt', 'licenses/WindowsAppSDK-ML/license.txt',
        'licenses/WindowsML-Runtime/license.txt', 'licenses/WindowsSDK-BuildTools-MSIX/sdk_license.txt',
        'licenses/WebView2/LICENSE.txt') | ForEach-Object { "Runtime/$_" }
    $required += 'Runtime/CaptureMado.exe', 'Mcp/CaptureMado.Mcp.exe'
    foreach ($prefix in 'Runtime/CaptureMado', 'Runtime/CaptureMado.Mcp') {
        foreach ($ext in 'dll','deps.json','runtimeconfig.json') { $required += "$prefix.$ext" }
    }
    foreach ($item in 'LICENSE','NOTICE','BRAND.md','PRIVACY.md','SECURITY.md','THIRD-PARTY-NOTICES.md',
                 'coreclr.dll','Microsoft.DiaSymReader.Native.amd64.dll','licenses/dotnet/LICENSE.TXT',
                 'licenses/dotnet/THIRD-PARTY-NOTICES.TXT','licenses/dotnet/Library-Notice.txt') {
        $required += "Runtime/$item"
    }
    foreach ($file in $required) {
        if ((Get-Item -LiteralPath (Join-Path $app $file)).Length -eq 0) { throw "Empty file: $file" }
    }
    # Run via the public path from an unrelated working directory. No monitor or device access.
    $request = '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"package-check","version":"1"}}}'
    $reply = $request | & (Join-Path $mcp 'CaptureMado.Mcp.exe') | ConvertFrom-Json
    if ($LASTEXITCODE -ne 0 -or $reply.id -ne 1 -or $reply.result.serverInfo.name -ne 'capturemado' -or
        $reply.result.serverInfo.version -ne $version) { throw 'Portable MCP initialization failed' }
    $files = @(Get-ChildItem -LiteralPath $app -Recurse -File -Force)
    foreach ($file in $files) {
        if ($file.Name -match '^(terms\.accepted|\.env(\..*)?|frame\d+\.png)$|\.(pdb|log|user|wav|pfx|key)$') {
            throw "Unexpected file in publish output: $($file.Name)"
        }
    }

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
