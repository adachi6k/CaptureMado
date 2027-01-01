#requires -Version 7.2
param(
    [Parameter(Mandatory)][string]$Package,
    [Parameter(Mandatory)][string]$Payload,
    [Parameter(Mandatory)][version]$Version,
    [Parameter(Mandatory)][string]$ExpectedIdentity,
    [Parameter(Mandatory)][string]$ExpectedPublisher
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Publish-Pair.ps1')
$files = @(Test-CaptureMadoPair $Payload $Payload (Join-Path $Payload 'CaptureMado.Mcp.exe') $Version.ToString() -Store)
$archive = [IO.Compression.ZipFile]::OpenRead($Package)
try {
    foreach ($path in 'AppxBlockMap.xml','[Content_Types].xml','AppxManifest.xml','resources.pri') {
        if (!$archive.GetEntry($path).Length) { throw "Missing or empty $path" }
    }
    $stream = $archive.GetEntry('AppxManifest.xml').Open()
    $xml = [xml]::new()
    try { $xml.Load($stream) } finally { $stream.Dispose() }
    $pkg = $xml.Package
    $id = $pkg.Identity
    $major = $Version.Major
    if ($ExpectedIdentity -eq 'CaptureMado.Development') { $major++ }
    if ($id.Name -cne $ExpectedIdentity -or $id.Publisher -cne $ExpectedPublisher -or
        $id.ProcessorArchitecture -ne 'x64' -or $id.Version -ne "$major.$($Version.Minor).$($Version.Build).0") {
        throw 'Unexpected package identity, architecture or version'
    }
    $deps = @($pkg.Dependencies.PackageDependency)
    if ($deps.Count -ne 1 -or $deps[0].Name -cne 'Microsoft.WindowsAppRuntime.2' -or
        $deps[0].MinVersion -ne '2.7.2.0' -or
        $deps[0].Publisher -cne 'CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US') {
        throw 'Unexpected Windows App Runtime dependency'
    }
    $target = $pkg.Dependencies.TargetDeviceFamily
    $application = $pkg.Applications.Application
    if ($target.Name -ne 'Windows.Desktop' -or $target.MinVersion -ne '10.0.26100.0' -or
        $pkg.Capabilities.ChildNodes.Count -ne 1 -or $pkg.Capabilities.Capability.Name -ne 'runFullTrust' -or
        $application.Executable -ne 'CaptureMado.exe' -or $application.EntryPoint -ne 'Windows.FullTrustApplication' -or
        ($pkg.Resources.Resource.Language -join ',') -ne 'en-US,ja-JP') { throw 'Unexpected MSIX configuration' }
    $extension = $application.Extensions.Extension
    if ($application.SupportsMultipleInstances -ne "true" -or $extension.Category -ne "windows.appExecutionAlias" -or $extension.Executable -ne "CaptureMado.Mcp.exe" -or
        $extension.EntryPoint -ne "Windows.FullTrustApplication" -or $extension.AppExecutionAlias.Subsystem -ne "console" -or
        $extension.AppExecutionAlias.ExecutionAlias.Alias -cne "capturemado-mcp.exe") { throw "Unexpected MCP alias" }
    $visual = $application.VisualElements
    foreach ($logo in $pkg.Properties.Logo,$visual.Square44x44Logo,$visual.Square150x150Logo) {
        if (!$archive.GetEntry($logo.Replace('\','/')).Length) { throw "Missing logo: $logo" }
    }
    foreach ($file in $files) {
        $path = [IO.Path]::GetRelativePath($Payload,$file.FullName).Replace('\','/')
        $entry = $archive.GetEntry($path)
        if (!$entry -or $entry.Length -ne $file.Length) { throw "MSIX entry mismatch: $path" }
        $stream = $entry.Open()
        try { $actual = (Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
        if ($actual -ne (Get-FileHash -LiteralPath $file.FullName).Hash) { throw "MSIX content mismatch: $path" }
    }
    Write-Host "Verified $($files.Count) MSIX payload files and MCP initialization."
} finally { $archive.Dispose() }
