#requires -Version 5.1
# Collect only Windows and capture driver details. Do not export endpoint IDs or serial numbers.
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$os = Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion'
$hardware = Get-PnpDevice -PresentOnly | Where-Object {
    $_.Class -in 'Camera','Image','MEDIA' -and $_.InstanceId -like 'USB\*'
}
$drivers = Get-CimInstance Win32_PnPSignedDriver
$devices = foreach ($device in $hardware) {
    $driver = $drivers | Where-Object DeviceID -eq $device.InstanceId | Select-Object -First 1
    [pscustomobject]@{
        Name = $device.FriendlyName
        Class = $device.Class
        Usb = [regex]::Match($device.InstanceId, '(?i)VID_[0-9A-F]{4}&PID_[0-9A-F]{4}').Value
        Status = $device.Status
        Provider = if ($driver) { $driver.DriverProviderName }
        Driver = if ($driver) { $driver.DriverVersion }
    }
}
[pscustomobject]@{
    Edition = $os.EditionID
    Release = $os.DisplayVersion
    Build = "$($os.CurrentBuild).$($os.UBR)"
    OSArchitecture = (Get-CimInstance Win32_OperatingSystem).OSArchitecture
    Devices = @($devices)
    Packages = @(Get-AppxPackage -Name '*CaptureMado*' | ForEach-Object { "$($_.Name) $($_.Version)" })
} | ConvertTo-Json -Depth 4
