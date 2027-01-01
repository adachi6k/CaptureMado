function Publish-CaptureMadoProject([string]$Project, [string]$Destination, [string[]]$Options = @()) {
    dotnet publish (Join-Path $root "Source/$Project") -c Release -r win-x64 --self-contained true -o $Destination @Options
    if ($LASTEXITCODE -ne 0) { throw "Publish failed for $Project" }
}

function Publish-CaptureMadoPair([string]$app, [string]$stage, [switch]$Store) {
    $runtime = if ($Store) { $app } else { Join-Path $app 'Runtime' }
    $bridge = Join-Path $stage 'bridge'
    $mcp = Join-Path $app 'Mcp'
    if ($Store) {
        # The MSIX dependency graph loads WinUI. Do not bootstrap the unpackaged runtime.
        Publish-CaptureMadoProject 'CaptureMado' $runtime @(
            '--artifacts-path', (Join-Path $stage 'dotnet'),
            '-p:WindowsAppSDKSelfContained=false',
            '-p:WindowsAppSdkBootstrapInitialize=false',
            '-p:WindowsAppSdkUndockedRegFreeWinRTInitialize=false')
        Publish-CaptureMadoProject 'Bridge' $bridge
    } else {
        Publish-CaptureMadoProject 'CaptureMado' $runtime
        Publish-CaptureMadoProject 'Bridge' $bridge @("-p:PortableMcpDir=$mcp")
    }
    # Compare independent publishes before sharing dependencies. Never overwrite a different build.
    foreach ($file in Get-ChildItem -LiteralPath $bridge -Recurse -File -Force) {
        $relative = [IO.Path]::GetRelativePath($bridge, $file.FullName)
        if (!$Store -and $relative -eq 'CaptureMado.Mcp.exe') { continue } # Replaced by the portable apphost.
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
    if (!$Store -and @(Get-ChildItem -LiteralPath $mcp -Force).Count -ne 1) { throw 'Expected only the portable MCP host in Mcp' }
}

function Test-CaptureMadoPair([string]$app, [string]$runtime, [string]$hostPath, [string]$version, [switch]$Store) {
    $required = @('App.ico', 'Goma.png', 'App.xbf', 'MainWindow.xbf',
        'CaptureMado.pri',
        'NAudio.Wasapi.dll', 'Microsoft.Graphics.Canvas.dll', 'Microsoft.Graphics.Canvas.Interop.dll',
        'COMPONENT-TERMS.txt', 'licenses/NAudio-2.2.1.txt', 'licenses/Win2D-source.txt',
        'licenses/WindowsAppSDK/license.txt',
        'licenses/WindowsSDK-BuildTools-MSIX/sdk_license.txt',
        'licenses/WebView2/LICENSE.txt')
    $required += 'CaptureMado.exe'
    $frameworkFiles = @('Microsoft.WindowsAppRuntime.dll', 'Microsoft.ui.xaml.dll', 'Microsoft.Web.WebView2.Core.winmd')
    if ($Store) {
        foreach ($item in $frameworkFiles) {
            if (Test-Path -LiteralPath (Join-Path $runtime $item)) { throw "Unexpected local framework component: $item" }
        }
    } else { $required += $frameworkFiles }
    foreach ($prefix in 'CaptureMado', 'CaptureMado.Mcp') {
        foreach ($ext in 'dll','deps.json','runtimeconfig.json') { $required += "$prefix.$ext" }
    }
    foreach ($item in 'LICENSE','NOTICE','BRAND.md','PRIVACY.md','SECURITY.md','THIRD-PARTY-NOTICES.md',
                 'coreclr.dll','Microsoft.DiaSymReader.Native.amd64.dll','licenses/dotnet/LICENSE.TXT',
                 'licenses/dotnet/THIRD-PARTY-NOTICES.TXT','licenses/dotnet/Library-Notice.txt') {
        $required += "$item"
    }
    foreach ($file in $required) {
        if ((Get-Item -LiteralPath (Join-Path $runtime $file)).Length -eq 0) { throw "Empty file: $file" }
    }
    if (!(Get-Item -LiteralPath $hostPath).Length) { throw "Empty MCP host" }
    # Run via the public path from an unrelated working directory. No monitor or device access.
    $request = '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"package-check","version":"1"}}}'
    $reply = $request | & $hostPath | ConvertFrom-Json
    if ($LASTEXITCODE -ne 0 -or $reply.id -ne 1 -or $reply.result.serverInfo.name -ne 'capturemado' -or
        $reply.result.serverInfo.version -ne $version) { throw 'Packaged MCP initialization failed' }
    $files = @(Get-ChildItem -LiteralPath $app -Recurse -File -Force)
    foreach ($file in $files) {
        if ($file.Name -match '^(verify\.txt|terms\.accepted|\.env(\..*)?|frame\d+\.png)$|\.(pdb|log|user|wav|pfx|key)$') {
            throw "Unexpected file in publish output: $($file.Name)"
        }
    }
    return $files
}
