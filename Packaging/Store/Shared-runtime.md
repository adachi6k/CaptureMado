# MSIX runtime comparison · CaptureMado 1.0.0 x64

The proposed Store build shares the Windows App Runtime and includes .NET 10. It keeps the existing execution alias and does not require a separate .NET installation. The portable ZIP remains self-contained. The smaller experiment sharing both runtimes is for comparison only.

## Measured local results

The same Windows PC, submission identity, version 1.0.0.0 and WACK 10.0.26100.9457 were used throughout. Each new candidate was installed separately using a test-signed copy. Size figures are bytes in the original unsigned MSIX and the sum of uncompressed entries. The three WACK columns count messages, not failed tests.

| Runtime source | MSIX | Uncompressed | Metadata #58 | Blocked executable references #88 | DPI #92 |
| --- | ---: | ---: | ---: | ---: | ---: |
| [Both bundled](WACK.md) | 73,072,457 | 187,265,336 | 10 | 35 | 2 |
| Shared Windows App Runtime | 49,153,101 | 124,951,918 | 0 | 26 | 2 |
| Shared Windows App Runtime and .NET | 12,847,834 | 44,342,818 | 0 | 8 | 2 |

Both new packages passed 22 of 24 tests. The optional #88 still failed, and #92 still warned. Overall result **WARNING**. The previous result was 21 passes, two optional failures and one warning. There were no new messages compared to the previous run.

- WinUI metadata is now provided by the registered framework. The ten GUID reports disappeared from the app package. The framework binaries themselves were not changed.
- With bundled .NET, #88 reported seven API references and 19 string references. With shared .NET, it reported three API references and five strings. Both apphosts and the SDK bootstrap DLL still account for the three remaining API references in the latter test.
- The kit still reported that the executable could not be processed for DPI. Both live windows returned PerMonitorV2 at 144 DPI. Check additional displays and retain the warning for review.

## Deployment costs and constraints

The MSIX sizes exclude shared runtimes. [Microsoft Store handles framework package dependencies](https://learn.microsoft.com/en-us/windows/msix/msix-troubleshooting-guide). The matching Microsoft.WindowsAppRuntime.2 x64 framework MSIX in the SDK cache was 50,488,827 bytes. A machine without this framework may need a separate download. Adding the two archive sizes is only an illustration, not a measured Store transfer. Test the actual Store install on a clean account.

The lab PC had Microsoft.WindowsAppRuntime.2 2.7.2.0 and Microsoft.NETCore.App x64 10.0.12. Both candidates loaded Microsoft.UI.Xaml.dll from the registered framework. The 49 MB candidate loaded coreclr.dll from the app package. The 13 MB candidate loaded coreclr.dll from the machine's shared .NET installation. Both initialized the installed capturemado-mcp.exe alias at 1.0.0 and displayed the monitor window.

The 13 MB experiment published both programs with --self-contained false in a separate checkout. Only this experimental build omitted the bundled .NET runtime pack checks and pack-specific files. Its runtime configuration requests Microsoft.NETCore.App 10.0.0. The [framework-dependent .NET deployment](https://learn.microsoft.com/en-us/dotnet/core/deploying/deploy-with-cli) requires a compatible .NET runtime. The app manifest does not provision that runtime. The experiment retained the original self-contained consent wording, so it must not be submitted. Review missing-runtime startup, acquisition, notices and consent before pursuing this variant.

## Recheck

Follow the [Store build and installation steps](README.md). Verify the framework version in Get-AppxPackage, inspect the module paths in the installed process and repeat the [full certification procedure](Release-1.0.md). Use the same test machine and package identity for comparisons. Uninstall the test package between variants, remove temporary certificate trust and keep unsigned files separate.

Portable regression coverage included 484 matching entry paths. All dependency files and MCP binaries were identical to the previous build. The two text differences were line endings. The two rebuilt managed binaries had identical method IL across 639 method bodies. The ZIP itself was not byte-identical. No published portable archive was replaced.
