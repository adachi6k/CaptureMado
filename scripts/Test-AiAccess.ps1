#requires -Version 7.2
# Use only with an authorized source. No client registration, media files or network calls.
param(
    [Parameter(Mandatory)][string]$Bridge,
    [Parameter(Mandatory)][ValidateSet('Denied','Capture','Cancel','Granted')][string]$Phase
)
$ErrorActionPreference = 'Stop'
$start = [Diagnostics.ProcessStartInfo]::new((Get-Command $Bridge -CommandType Application -ErrorAction Stop).Source)
$start.UseShellExecute = $false
$start.RedirectStandardInput = $true
$start.RedirectStandardOutput = $true
$start.CreateNoWindow = $true
$p = [Diagnostics.Process]::Start($start)
function Invoke-MonitorRequest([string]$name, [int]$seconds = 1) {
    $params = @{ name=$name; arguments=@{} }
    if ($name -eq 'capture_audio') { $params.arguments.seconds = $seconds }
    $request = @{jsonrpc='2.0'; id=1; method='tools/call'; params=$params}
    $p.StandardInput.WriteLine(($request | ConvertTo-Json -Compress -Depth 5))
    $line = $p.StandardOutput.ReadLineAsync().WaitAsync([TimeSpan]::FromSeconds(16)).GetAwaiter().GetResult()
    if (!$line) { throw "No bridge response for $name" }
    $response = $line | ConvertFrom-Json
    if (!$response.result.content) { throw "Invalid response for $name" }
    return $response.result
}
function Assert-Denied {
    foreach ($name in 'get_status','capture_frame','get_audio_level','capture_audio') {
        $result = Invoke-MonitorRequest $name
        if (!$result.isError -or $result.content.Count -ne 1 -or $result.content[0].type -ne 'text' -or
            $result.content[0].text -notlike 'AI_ACCESS_DENIED:*') { throw "Expected denial for $name" }
        Write-Host "PASS denied $name"
    }
}
try {
    if ($Phase -eq 'Denied') { Assert-Denied; return }
    $status = Invoke-MonitorRequest get_status
    if ($status.isError -or !($status.content[0].text | ConvertFrom-Json).allowed) { throw 'Expected manual grant' }
    Write-Host 'PASS manual grant'
    if ($Phase -eq 'Granted') { return }
    if ($Phase -eq 'Cancel') {
        Write-Host 'Revoke using the AI badge now'
        $cancel = Invoke-MonitorRequest capture_audio 5
        if (!$cancel.isError -or $cancel.content.Count -ne 1 -or $cancel.content[0].type -ne 'text' -or
            $cancel.content[0].text -notlike 'AI_ACCESS_DENIED:*revoked*') { throw 'Expected cancellation during capture' }
        Write-Host 'PASS cancelled without media'
        Assert-Denied
        return
    }
    if (!($status.content[0].text | ConvertFrom-Json).muted) { throw 'Expected muted playback' }
    foreach ($name in 'capture_frame','capture_audio','get_audio_level') {
        $result = Invoke-MonitorRequest $name
        if ($result.isError) { throw "Capture failed for $name" }
        $meta = $result.content[0].text | ConvertFrom-Json
        if ($name -eq 'capture_frame') {
            $png = [Convert]::FromBase64String($result.content[1].data)
            if ($result.content[1].mimeType -ne 'image/png' -or [Convert]::ToHexString($png,0,8) -ne '89504E470D0A1A0A' -or
                [Net.IPAddress]::NetworkToHostOrder([BitConverter]::ToInt32($png,16)) -ne $meta.width -or
                [Net.IPAddress]::NetworkToHostOrder([BitConverter]::ToInt32($png,20)) -ne $meta.height) { throw 'Invalid PNG' }
            Write-Host "PASS PNG $($meta.width)x$($meta.height)"
            continue
        }
        if ($meta.seconds -ne 1 -or $meta.channels -lt 1 -or $meta.rate -le 0 -or
            $meta.rms_dBFS.Count -ne $meta.channels -or $meta.peak_dBFS.Count -ne $meta.channels) { throw 'Invalid levels' }
        if ($name -eq 'capture_audio') {
            $wav = [Convert]::FromBase64String($result.content[1].data)
            if ($result.content[1].mimeType -ne 'audio/wav' -or [Text.Encoding]::ASCII.GetString($wav,0,4) -ne 'RIFF' -or
                [Text.Encoding]::ASCII.GetString($wav,8,4) -ne 'WAVE' -or [BitConverter]::ToInt16($wav,20) -ne 1 -or
                [BitConverter]::ToInt16($wav,22) -ne $meta.channels -or [BitConverter]::ToInt32($wav,24) -ne $meta.rate -or
                [BitConverter]::ToInt16($wav,34) -ne 16 -or $wav.Length -ne 44+2*$meta.channels*$meta.rate) { throw 'Invalid PCM' }
            Write-Host "PASS PCM16 $($meta.rate) Hz $($meta.channels) channels"
        } elseif ($result.content.Count -ne 1) { throw 'Unexpected level payload' }
        else { Write-Host 'PASS levels only' }
    }
} finally {
    $p.StandardInput.Close()
    $null = $p.WaitForExit(2000)
    $p.Dispose()
}
