# CaptureMado 1.0.0 · WACK comparison

Hold submission for review. Windows App Certification Kit 10.0.26100.9457 returned **WARNING** on both installed x64 submission candidates. Each full run reported 21 passes out of 24 tests, two optional failures and one non-optional warning. Read the XML results even when appcert exits with code 0. There were no new messages in the second run.

| Test | Baseline messages | Revised messages | Finding |
| --- | ---: | ---: | --- |
| 58 · General metadata correctness (optional FAIL) | 30 | 10 | Ten duplicate GUID reports in Microsoft.UI.Xaml.winmd and Microsoft.UI.winmd remain. |
| 88 · Blocked executables (optional FAIL) | 48 | 35 | Nine process launch API references and 26 string references remain. |
| 92 · DPI awareness (WARNING) | 2 | 2 | The checker could not process CaptureMado.exe and reported a non-aware package. |

## What changed

- The full Windows App SDK metapackage included AI, ML, search and widget components that this monitor does not use. Referencing Microsoft.WindowsAppSDK.WinUI 2.7.2 directly retains its Base, Foundation and InteractiveExperiences dependencies. This removed four MethodImpl reports in the internal generative AI metadata and 13 string findings in optional components. The bundled terms now reflect the smaller dependency set. Existing users will be prompted again. This does not grant AI access.
- Microsoft.UI.Xaml.winmd refers to WebView2 types. The previous publish shipped the implementation and projection DLLs without the corresponding SDK metadata. Including Microsoft.Web.WebView2.Core.winmd from the same WebView2 package resolved all 16 missing-type reports. Keep the package version and notice paths aligned on updates. The remaining GUID reports concern SDK interfaces shared with Windows. Do not edit vendor metadata or GUIDs. Compare with a newer supported SDK before release.
- Both .NET apphosts contain a ShellExecuteW reference, as does the stock .NET 10.0.12 x64 apphost template. No direct process launch call was found in the monitor or bridge C# sources. Static references alone do not establish runtime behavior. The MCP host and assembly hashes did not change. Review the runtime and framework findings with certification support if needed.
- The original monitor already declared PerMonitorV2. Added the older true/pm fallback and a build check that extracts the published executable's merged manifest with mt.exe. The [Windows manifest rules](https://learn.microsoft.com/en-us/windows/win32/sbscs/application-manifests) give the modern declaration precedence on the supported OS. The installed EXE matched the staged file by SHA-256. Windows reported PerMonitorV2 at 144 DPI using GetWindowDpiAwarenessContext, AreDpiAwarenessContextsEqual and GetDpiForWindow. WACK still threw E_FAIL in IsPerMonitorV2DPIAwarenessSet. The exact reason for the checker exception remains unresolved. Verify mixed-DPI transitions and keep the installed manifest and trace for support.

## Repeat and compare

Use the [release procedure](Release-1.0.md) on a clean checkout. Keep both unsigned archives separate from the signed test copy. Run the [full kit](https://learn.microsoft.com/en-us/windows/uwp/debug-test-perf/windows-app-certification-kit) against the installed package. Compare the TEST elements and their MESSAGES, not only the report summary. Keep raw reports private.

| Artifact | Previous bytes | Revised bytes |
| --- | ---: | ---: |
| Submission MSIX | 99,917,525 | 73,072,457 |
| Portable ZIP | 100,338,527 | 73,605,405 |

The baseline is 730f364. The retest used the same product and package versions and a clean test installation. These results are local checks, not a Microsoft Store approval.
