#requires -Version 7.2
[CmdletBinding(DefaultParameterSetName='Development')]
param(
    [Parameter(ParameterSetName='Submission',Mandatory)][string]$IdentityFile,
    [Parameter(ParameterSetName='Submission',Mandatory)][switch]$Submission,
    [Parameter(ParameterSetName='Development')][switch]$Development
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if (!$IsWindows -or ![Environment]::Is64BitProcess) { throw 'Use x64 PowerShell on Windows' }
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'Publish-Pair.ps1')
$props = [xml](Get-Content (Join-Path $root 'Source/Directory.Build.props') -Raw)
$version = [version]$props.Project.PropertyGroup.Version
if ($version.Build -lt 0 -or $version.Revision -ne -1) { throw 'Expected major.minor.patch' }
$manifest = [xml](Get-Content (Join-Path $root 'Packaging/Store/AppxManifest.xml') -Raw)
$pkg = $manifest.Package
$flavor = 'Development'
if ($IdentityFile -and !$Submission) { throw 'Specify -Submission' }
if ($Submission) {
    if ($version.Major -lt 1) { throw 'Submission requires a 1.x or later product version' }
    $product = Get-Content -LiteralPath $IdentityFile -Raw | ConvertFrom-Json
    foreach ($key in 'Name','Publisher','DisplayName','PublisherDisplayName') {
        if ([string]::IsNullOrWhiteSpace($product.$key) -or $product.$key -match 'CaptureMado Development|CaptureMado\.Development|REPLACE_ME|^CaptureMado Dev$') {
            throw "Missing or development value for $key"
        }
    }
    $pkg.Identity.Name = $product.Name
    $pkg.Identity.Publisher = $product.Publisher
    $pkg.Properties.DisplayName = $product.DisplayName
    $pkg.Properties.PublisherDisplayName = $product.PublisherDisplayName
    $pkg.Applications.Application.VisualElements.DisplayName = $product.DisplayName
    $flavor = 'Submission'
}
# Offset development builds by one major version so 0.x upgrades cleanly to 1.x.
$pkg.Identity.Version = "$($version.Major + [int](!$Submission)).$($version.Minor).$($version.Build).0"
$run = (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [guid]::NewGuid().ToString('N').Substring(0,8)
$stage = Join-Path $root "build/store/$run"
$app = Join-Path $stage 'payload'
$out = Join-Path $root "artifacts/store/$run"
New-Item -ItemType Directory -Path $stage | Out-Null
Publish-CaptureMadoPair $app $stage -Store
$assets = Get-Content (Join-Path $stage 'dotnet/obj/CaptureMado/project.assets.json') -Raw | ConvertFrom-Json -AsHashtable
$runtimePackage = @($assets.libraries.Keys | Where-Object { $_ -like 'Microsoft.WindowsAppSDK.Runtime/*' })
if ($runtimePackage.Count -ne 1) { throw 'Expected one Windows App SDK runtime package' }
$runtimeRoot = Join-Path $assets.project.restore.packagesPath $assets.libraries[$runtimePackage[0]].path
$runtimeProps = [xml](Get-Content (Join-Path $runtimeRoot 'buildTransitive/MicrosoftWindowsAppSDKFoundationAppXVersion.props') -Raw)
if ($pkg.Dependencies.PackageDependency.MinVersion -ne $runtimeProps.Project.PropertyGroup.MicrosoftWindowsAppSDKFoundationAppXVersion) {
    throw 'Windows App Runtime dependency must match the restored SDK'
}
$sdkPackage = $assets.libraries.Keys | Where-Object { $_ -like 'Microsoft.Windows.SDK.BuildTools/*' } | Select-Object -First 1
$sdk = Join-Path $assets.project.restore.packagesPath $assets.libraries[$sdkPackage].path 'bin/10.0.26100.0/x64'
# Inspect the published Win32 resource, including the SDK merged manifest.
$embedded = Join-Path $stage 'monitor.manifest'
& "$sdk/mt.exe" -nologo "-inputresource:$app\CaptureMado.exe;#1" "-out:$embedded"
if ($LASTEXITCODE) { throw 'Could not extract the monitor manifest' }
$settings = ([xml](Get-Content -LiteralPath $embedded -Raw)).assembly.application.windowsSettings
if ($settings.dpiAwareness.NamespaceURI -cne 'http://schemas.microsoft.com/SMI/2016/WindowsSettings' -or
    $settings.dpiAwareness.InnerText -cne 'PerMonitorV2' -or
    $settings.dpiAware.NamespaceURI -cne 'http://schemas.microsoft.com/SMI/2005/WindowsSettings' -or
    $settings.dpiAware.InnerText -cne 'true/pm') { throw 'Unexpected monitor DPI settings' }
$manifest.Save((Join-Path $app 'AppxManifest.xml'))
Add-Type -AssemblyName System.Drawing
$art = [Drawing.Image]::FromFile((Join-Path $root 'Brand/Goma-Visor.png'))
try {
    New-Item -ItemType Directory -Path (Join-Path $app 'Assets') | Out-Null
    foreach ($size in 44,50,150) {
        $logo = if ($size -eq 50) { 'StoreLogo' } else { "Square$($size)x$($size)Logo" }
        $bitmap = [Drawing.Bitmap]::new($size,$size)
        $g = [Drawing.Graphics]::FromImage($bitmap)
        try {
            $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $g.DrawImage($art,0,0,$size,$size)
            $bitmap.Save((Join-Path $app "Assets/$logo.png"),[Drawing.Imaging.ImageFormat]::Png)
        } finally { $g.Dispose(); $bitmap.Dispose() }
    }
} finally { $art.Dispose() }

$priConfig = Join-Path $stage 'pri.xml'
& "$sdk/makepri.exe" createconfig /cf $priConfig /dq en-US /pv 10.0.0 /o > (Join-Path $stage 'createconfig.log')
if ($LASTEXITCODE) { throw 'MakePri createconfig failed' }
# One x64 package, no separate language or scale packs.
$config = [xml](Get-Content $priConfig -Raw)
$null = $config.resources.RemoveChild($config.resources.packaging)
$config.Save($priConfig)
# The published PRI already indexes XBF and Goma.png. Scanning them twice causes PRI277.
$index = New-Item -ItemType Directory -Path (Join-Path $stage 'index')
Copy-Item "$app/CaptureMado.pri","$app/Assets" -Destination $index.FullName -Recurse
& "$sdk/makepri.exe" new /pr $index.FullName /cf $priConfig /mn (Join-Path $app 'AppxManifest.xml') /of (Join-Path $app 'resources.pri') /o > (Join-Path $stage 'index.log')
if ($LASTEXITCODE) { throw 'MakePri indexing failed' }

$name = "CaptureMado-$flavor-$($pkg.Identity.Version)-x64.msix"
$file = Join-Path $stage $name
& "$sdk/makeappx.exe" pack /d $app /p $file /h SHA256 /o > (Join-Path $stage 'makeappx.log')
if ($LASTEXITCODE) { throw "MakeAppx failed. See $stage/makeappx.log" }
& (Join-Path $PSScriptRoot 'Test-Store.ps1') -Package $file -Payload $app -Version $version -ExpectedIdentity $pkg.Identity.Name -ExpectedPublisher $pkg.Identity.Publisher
New-Item -ItemType Directory -Path $out | Out-Null
Copy-Item -LiteralPath $file -Destination $out
$hash = (Get-FileHash -LiteralPath $file).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $out 'SHA256SUMS.txt'),"$hash  $name" + [Environment]::NewLine)
Write-Host "Verified unsigned package: $out\$name"
