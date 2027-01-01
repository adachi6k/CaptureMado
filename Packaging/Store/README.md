# CaptureMado for Microsoft Store

Use an x64 Windows 11 machine, x64 PowerShell 7.2+, the .NET 10 SDK and NuGet access. From a clean checkout, run the following in the repository root. Restore supplies MakePri and MakeAppx through the monitor's pinned Microsoft.Windows.SDK.BuildTools reference.

~~~powershell
pwsh -NoProfile -File ./scripts/New-Store.ps1 -Development
pwsh -NoProfile -File ./scripts/New-Portable.ps1
~~~

Each run writes a new directory under `artifacts/store/` or `artifacts/portable/` with the unsigned package and SHA256SUMS.txt. MSIX working files and SDK logs are under `build/store/`. These commands do not install, sign or submit anything.

See the [1.0.0 release review](Release-1.0.md) and [reviewer instructions](Certification.md).

## Identity and versions

Both programs use `Source/Directory.Build.props`. Each identity has its own upgrade sequence. Development adds one to the major number so pre-1.0 builds have a nonzero major. Submission uses the release version. The fourth component stays zero for [Store versioning](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-package-requirements).

| Source and ZIP | CaptureMado.Development | Partner Center identity |
| --- | --- | --- |
| 0.9.3 | 1.9.3.0 | blocked |
| 1.0.0 | 2.0.0.0 | 1.0.0.0 |
| 1.0.1 | 2.0.1.0 | 1.0.1.0 |

## Shared runtime for MSIX

See the [size and WACK comparison](Shared-runtime.md).

The MSIX declares Microsoft.WindowsAppRuntime.2 x64, minimum 2.7.2.0. The [Store handles declared framework dependencies](https://learn.microsoft.com/en-us/windows/msix/msix-troubleshooting-guide). The installer may need a separate download on first use. The runtime and Store delivery costs are excluded from the app file size. The app and bridge still include .NET 10. The standalone ZIP retains both runtimes.

## Local installation test only

Check Get-AppxPackage Microsoft.WindowsAppRuntime.2 for an x64 package at 2.7.2.0 or later. If absent, install the matching Microsoft-signed [Windows App Runtime](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/downloads) or supply the appropriate framework MSIX using Add-AppxPackage -DependencyPath. Test the installed app through Start. Running the extracted EXE does not establish the framework dependency graph.

On a disposable test machine with an already trusted code-signing certificate for `CN=CaptureMado Development` in CurrentUser/My, use the Windows SDK SignTool on a **copy** of the development file. Set the two environment variables to the generated file path and certificate thumbprint. Keep private keys outside the repository and CI.

~~~powershell
Copy-Item -LiteralPath $env:DEV_MSIX -Destination ./build/test.msix
signtool sign /fd SHA256 /sha1 $env:DEV_THUMBPRINT ./build/test.msix
if ($LASTEXITCODE) { throw 'Signing failed' }
signtool verify /pa /v ./build/test.msix
if ($LASTEXITCODE) { throw 'Verification failed' }
Add-AppxPackage -Path (Resolve-Path ./build/test.msix)
~~~

Open CaptureMado Dev from Start. Check first-run consent, restart, both languages, device playback, AI consent and reconnection. Test updates and uninstall separately (#6). The unsigned checksum no longer applies after signing.

## Submission build after #2

Use the reviewed release source (1.0.0 or later). Store this JSON outside the checkout. Replace every value with the exact Partner Center product identity, reserved name and publisher display name. Name is Package/Identity/Name, separate from the Store product ID.

~~~json
{
  "Name": "REPLACE_ME",
  "Publisher": "REPLACE_ME",
  "DisplayName": "REPLACE_ME",
  "PublisherDisplayName": "REPLACE_ME"
}
~~~

~~~powershell
pwsh -NoProfile -File ./scripts/New-Store.ps1 -Submission -IdentityFile C:\private\CaptureMado.json
~~~

Review the generated manifest against Partner Center and complete the [Store checklist](https://learn.microsoft.com/en-us/windows/apps/publish/store-readiness-checklist) before uploading the unsigned submission build. Never upload the locally signed copy or a development package.

## Package layout and permissions

- Windows.Desktop x64, minimum 10.0.26100.0 (Windows 11 24H2), matching the monitor target. English and Japanese. The 44, 50 and 150 pixel logos come from Brand/Goma-Visor.png.
- The monitor and stdio MCP host share self-contained .NET files at the package root. WinUI comes from the registered Windows App Runtime framework. WinUI XBF and image paths stay relative to that root. The package resource index imports the monitor PRI once. The portable launcher and portable-only MCP apphost stay in the ZIP build.
- The sole capability, `runFullTrust`, launches the existing WinUI desktop process at user privilege. It uses MediaCapture, WASAPI and a local named pipe to the MCP bridge. Windows device privacy settings and the monitor's explicit AI access control still apply. The console execution alias launches the MCP host, independently of the monitor window.
- Treat the package as read-only. Preferences and consent use per-user storage. Packaged `--verify` writes verify.txt and frame PNGs under LocalApplicationData/CaptureMado/Verification (subject to Windows package redirection). Portable diagnostics stay beside the monitor.
- Windows CI checks both archives, required dependencies, licenses, component terms, MCP initialization and SHA-256 of every staged file. MSIX checks include manifest identity, version, architecture, OS, languages, capabilities, entry point and icons. The MCP check runs from the staged payload without a device. Installed activation, signing and Store certification require separate checks.

## Connect Codex to the installed monitor

Open the installed monitor from Start, review the component terms and start playback. To grant access, turn on AI access in the monitor settings. Permission ends when playback stops or the monitor exits. A client can list tools even while access is denied.

In PowerShell on Windows, check the existing registration with `codex mcp get capturemado`. If switching from a portable installation, record its executable path and remove the old registration with `codex mcp remove capturemado` first. Register only one monitor at a time.

~~~powershell
$aliasPath = Join-Path $env:LOCALAPPDATA 'Microsoft\WindowsApps\capturemado-mcp.exe'
Get-Item -LiteralPath $aliasPath -ErrorAction Stop
codex mcp add capturemado -- $aliasPath
codex mcp get capturemado
~~~

Open a new Codex session and ask for `get_status`. The absolute alias path avoids dependence on PATH, the working directory and the versioned installation folder. Keep that registration across MSIX updates. Close existing clients before updating, restart the monitor and explicitly re-enable AI access.

### Diagnostics and removal

- If the alias is absent, check `Get-AppxPackage *CaptureMado*` for the current user. In Windows Settings → Apps → Advanced app settings → App execution aliases, enable capturemado-mcp.exe for the intended app. Restart the terminal and Codex. Check `Get-Command capturemado-mcp.exe -All` for conflicts. The development and Store packages request the same alias. Keep only the intended provider enabled.
- To test stdio from any directory, use the following command after setting $aliasPath above. It requires no device access.

~~~powershell
'{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"check","version":"1"}}}' | & $aliasPath
~~~

- If initialization succeeds but the monitor is unavailable, open the matching edition as the same Windows user and complete the first-run screen. The package uses a pipe keyed by user SID and package family. A missing endpoint never falls back to the portable pipe. The portable host retains the original per-user pipe. Keep a single window of each edition open and stop the other player before switching the capture device. If access is denied, start playback and grant permission in that window.
- Uninstalling removes the execution alias but leaves client configuration. Run `codex mcp remove capturemado` in the profile where it was registered. To return to the portable edition, follow the [portable instructions](../../README.md#connect-codex) and restart Codex.

## Store listing

[Japanese and English copy, screenshots, tile, public links and submission checks](Listing/README.md)

## Privacy declaration and verification

Use the [public privacy policy](https://github.com/adachi6k/CaptureMado/blob/main/PRIVACY.md) in Partner Center. Before submission, check it in a signed-out browser and compare the text with the packaged PRIVACY.md. Review the [Store checklist](https://learn.microsoft.com/en-us/windows/apps/publish/store-readiness-checklist) against the final binary. Suggested disclosure for the listing and reviewer notes follows.

> CaptureMado uses the selected camera or capture device and audio input locally to preview video, play audio and display levels. It does not upload media to the developer. Optional AI access lets apps running under the same Windows account repeatedly obtain still images, short audio clips and levels, even when muted. External clients may retain or forward the results. Click the AI badge to cancel sharing. Access starts off and must be enabled again after a disconnect, audio failure or restart.

Declare device access and optional sharing consistently with the final Partner Center questions. Disclose the local diagnostic files and optional verification images described in the policy. Review the bundled [third-party notices](../../THIRD-PARTY-NOTICES.md), runtime diagnostics and license links separately. Accepting component terms must never enable sharing.

### Interactive permission test

Use an authorized, non-sensitive input with audio. Close other monitors. First start normally without configuring an MCP client and check local playback. Then start the monitor with --check-ai from a writable portable test build or via installed package activation with arguments. This starts muted, opens settings and writes only stages and checks to ai-check.txt in the diagnostic folder. Each manual step times out after ten minutes. Use PowerShell 7.2+ with the matching bridge executable path (or installed execution alias) as $bridge.

1. Run ./scripts/Test-AiAccess.ps1 -Bridge $bridge -Phase Denied before touching the switch. All four requests must be refused.
2. Enable AI access manually. Run the same command with -Phase Capture and check the orange activity indicator. The script checks one PNG, one second of PCM and one level response in memory.
3. Run with -Phase Cancel and click the badge during the five-second audio request. Expect a text-only cancellation and four denials.
4. As settings reappear, enable access once per stage. The monitor stops its audio input, requests video reconnection and finally disconnects and starts playback again. Wait for recovery before each new grant. Check the report and repeat Denied after each recovery.
5. Enable once more, run Granted, close while allowed, restart with --check-ai and repeat Denied. Exit the test. Do not count an unpacked MSIX as an installed package or a simulated reconnect as a physical USB removal.
