# Store 1.0.0 release review

**Hold publication.** This is a candidate, not an authorization to tag, publish a GitHub release, submit or publish in Partner Center. Record the exact commit and artifact digests with the release run. Never reuse a previous build's test report for a changed binary.

See the [WACK comparison and remaining findings](WACK.md) for the revised candidate.

## Evidence and open items

| Issue | Evidence | Remaining before publication |
| --- | --- | --- |
| [#2](https://github.com/adachi6k/CaptureMado/issues/2) | Partner Center identity supplied by the owner | Confirm account status, reserved name, displayed publisher, markets, pricing and support details |
| [#3](https://github.com/adachi6k/CaptureMado/issues/3) | Windows CI builds a portable ZIP and a development MSIX | Check the separate submission identity below |
| [#4](https://github.com/adachi6k/CaptureMado/issues/4) | Installed development alias, update and removal previously tested | Verify the release alias under the intended family |
| [#5](https://github.com/adachi6k/CaptureMado/issues/5) | [Audio tests and recovery](../../docs/ms2109-audio.md) | Repeat smoke tests on release hardware |
| [#6](https://github.com/adachi6k/CaptureMado/issues/6) | [MS2109 checks](../../docs/compatibility.md) | Clean Windows x64 without SDK, second capture chipset, USB removal and sleep/resume, permission and input edge cases |
| [#7](https://github.com/adachi6k/CaptureMado/issues/7) | [Unpacked tests](https://github.com/adachi6k/CaptureMado/pull/14) and [privacy notice](../../PRIVACY.md) | Repeat the permission lifecycle installed and verify final disclosures |
| [#8](https://github.com/adachi6k/CaptureMado/issues/8) | [Japanese and English listing kit](Listing/README.md) and [support](../../SUPPORT.md) | Check both Partner Center previews and final UI against the images |

## Candidate run

1. Use a clean checkout and record git rev-parse HEAD, git rev-parse HEAD^{tree}, the Windows CI run and OS/SDK versions. Run the Consent, Audio and Language projects under Tests with dotnet run -c Release --project for each.
2. Follow the [build instructions](README.md). Build the unsigned submission MSIX (1.0.0.0, x64) with the external Partner Center identity and the portable ZIP (1.0.0). The development package is 2.0.0.0 and must never be submitted. Keep the release pair and SHA256SUMS.txt files together. Hash the MCP apphost and DLL inside each archive separately. The two apphosts resolve different paths.
3. Review [certification notes](Certification.md). For a local install sign only a copy, using a temporary certificate matching the publisher. Check no existing install or execution alias will be displaced. Use a dedicated test account when possible. Export only the public certificate and remove temporary trust after the test. Verify alias removal.
4. Run the [Windows App Certification Kit](https://learn.microsoft.com/en-us/windows/uwp/debug-test-perf/windows-app-certification-kit) on the installed candidate from an elevated console. Use appcert.exe test -packagefullname followed by the exact package full name and -reportoutputpath with an absolute XML path. Keep the report and signed-copy hash separate. Review every failure and warning, document action and repeat after corrections. Keep raw machine-specific reports private.
5. Require the owner to review the [third-party terms](../../THIRD-PARTY-NOTICES.md), including Windows runtime distribution, and resolve outstanding risks. A successful CI build, a WACK pass or a license prompt alone does not establish readiness.

## Partner Center proposal — not applied

- All eligible markets and free pricing. Review geographic restrictions, support coverage and English fallback for markets outside Japan.
- Complete the IARC questionnaire based on actual functionality, including user-selected external input and optional client sharing. Record the returned regional ratings without assuming a rating.
- Recheck the privacy URL, support URL, access to camera and audio, sharing before mute, external client retention, diagnostic files and the sole restricted capability runFullTrust. Copy the reviewer instructions separately from the listing.
- Verify desktop x64, Windows 11 build 26100 minimum, both localizations, category and screenshots. Leave the initial What's new field empty.
- Select manual publication after certification and verify that selection before submission. Reconfirm release approval and package checksums before publishing.
