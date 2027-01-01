# Third-party components in CaptureMado

This inventory covers the CaptureMado 1.0.0 self-contained Windows x64 build. Each component retains its own license. The original terms govern. This file is a guide to those terms and does not grant permission to redistribute third-party files.

## Monitor and MCP server

Both executables use the [.NET runtime](https://github.com/dotnet/runtime). Each publish directory includes the MIT license and third-party notices from the selected `Microsoft.NETCore.App.Runtime.win-x64` pack under `licenses/dotnet/`. See the runtime pack entry in the corresponding `.deps.json` for its version.

### .NET Library License on Windows

Microsoft identifies the following exceptions to the runtime pack's general MIT terms in its [Windows binary license mapping](https://github.com/dotnet/core/blob/main/license-information-windows.md). The [Microsoft .NET Library License](https://dotnet.microsoft.com/en-us/dotnet_library_license.htm) applies to both files in each Windows x64 publish directory.

The table shows standalone source builds. In the portable ZIP, both processes load these files from a single Runtime directory. The shared notices are under Runtime/licenses/dotnet/. In the MSIX both processes use the package root and share licenses/dotnet/.

| File | Monitor | MCP server |
| --- | --- | --- |
| Runtime engine | `App/coreclr.dll` | `App/Mcp/coreclr.dll` |
| Native symbol reader | `App/Microsoft.DiaSymReader.Native.amd64.dll` | `App/Mcp/Microsoft.DiaSymReader.Native.amd64.dll` |

Both directories include a [bilingual scope notice](licenses/dotnet/Library-Notice.txt) alongside the runtime notices. Microsoft's full terms are online. Review section 3 before distributing either executable, including restrictions on standalone distribution, agreements with distributors and external users, and indemnification. The monitor's local acceptance record does not establish downstream agreement. The MCP server runs independently with no consent UI.

This inventory covers separate-file publishes of .NET 10.0.12 for Windows x64. Recheck the mapping when changing the runtime, architecture, deployment model or desktop framework. Microsoft's WPF-specific exceptions were absent from both outputs.

The MCP server implements the protocol over standard input and output. The UI and audio dependencies below are specific to the monitor.

## Monitor dependencies

Paths below are relative to the published monitor's `licenses/` directory. The publish target copies package notices from the restored NuGet packages. Identical texts are grouped together.

| Component | Terms and location |
| --- | --- |
| NAudio.Core and NAudio.Wasapi 2.2.1 | Copyright 2020 Mark Heath. [MIT license](https://github.com/naudio/NAudio/blob/v2.2.1/license.txt), `NAudio-2.2.1.txt` |
| System.Numerics.Tensors 9.0.0 | MIT license and third-party notices in `Tensors/` |
| Microsoft.Web.WebView2 1.0.3719.77 | [SDK terms](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.3719.77/License) and notices in `WebView2/` |
| Microsoft.WindowsAppSDK 2.7.2 | [Microsoft terms](https://www.nuget.org/packages/Microsoft.WindowsAppSDK/2.7.2/License) and notices in `WindowsAppSDK/` |
| WindowsAppSDK.AI, Base, DWrite, Foundation, InteractiveExperiences, Runtime, Search, Widgets and WinUI 2.7.2 | Same license text as the main package in `WindowsAppSDK/`. The additional WinUI notice is in `WinUI/`. |
| WindowsAppSDK.ML 2.7.2 | Separate license in `WindowsAppSDK-ML/` |
| Microsoft.Windows.AI.MachineLearning 2.5.103 | Windows ML Runtime terms and third-party notices in `WindowsML-Runtime/` |
| Microsoft.Graphics.Win2D 1.4.0 | The [upstream source license](https://github.com/microsoft/Win2D/blob/winappsdk/main/LICENSE.txt) is reproduced in `Win2D-source.txt`. See below for the [NuGet binaries](https://www.nuget.org/packages/Microsoft.Graphics.Win2D/1.4.0). |
| Microsoft.Windows.SDK.NET.Ref 10.0.26100.57 in the reviewed build | [Windows SDK terms](https://learn.microsoft.com/en-us/legal/windows-sdk/license) and [redistributable list](https://learn.microsoft.com/en-us/legal/windows-sdk/redist). Check the actual version in the published build. |

Build tools include Microsoft.Windows.SDK.BuildTools 10.0.26100.4654 and BuildTools.MSIX 1.7.251221100. The latter's SDK terms and notice are included for reference in `WindowsSDK-BuildTools-MSIX/`. This does not grant permission to redistribute the tools themselves.

## Before distributing binaries

The monitor presents `COMPONENT-TERMS.txt` and linked terms on first use, before device discovery. The WinUI runtime is already loaded at this point. This local step does not cover distributors who never run the app or establish compliance on its own. Check the following before distributing a monitor ZIP, including an unmodified mirror.

1. **Win2D.** The 1.4.0 package metadata points to a [legacy Microsoft URL](https://www.microsoft.com/web/webpi/eula/eula_win2d_10012014.htm) that now redirects elsewhere. Section 2(a) of the [archived Microsoft Win2D terms](https://web.archive.org/web/20250313073221/http://www.microsoft.com/web/webpi/eula/eula_win2d_10012014.htm) permits conditional object-code distribution with Windows applications. Confirm that these terms apply to the shipped `Microsoft.Graphics.Canvas.dll` and `Microsoft.Graphics.Canvas.Interop.dll`. The source MIT notice alone does not establish that point.
2. **Windows App SDK.** Review section 3 of the bundled terms and the separate component terms. The package permits redistribution of files it places alongside the application, subject to conditions that also apply to self-contained builds.
3. **Windows SDK.** Check section 2(a) and the REDIST list separately for `Microsoft.Windows.SDK.NET.dll` and `WinRT.Runtime.dll`. Verify the files against the relevant SDK version.
4. **Acceptance and notices.** Review the requirements for substantial application functionality, copyright display, preservation of notices, indemnification and distribution restrictions. Require external end users and distributors to agree to appropriately protective terms for the Microsoft components. Address distributors who may never run the program. Keep these terms separate from the Apache-2.0 grant for CaptureMado's own code. Confirm the applicable terms and acceptance process before release.
5. **Updates.** After dependency changes, compare restored packages with the published files. Update this inventory and the package paths in `Source/Directory.Build.targets`. Publish to an empty directory and check the notices in both output folders.
