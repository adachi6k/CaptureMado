# CaptureMado for Windows x64

## Before opening the app

CaptureMado.exe and Mcp/CaptureMado.Mcp.exe in this preview are unsigned.
Microsoft Defender SmartScreen may warn about an unrecognized app or
unknown publisher after download. Local builds may behave differently.
Keep Windows protections enabled. If you cannot verify the source of the
archive, stop and ask the maintainer before running it.

Compare the SHA-256 of the original ZIP with the value in SHA256SUMS.txt
from a trusted source. In PowerShell, use `Get-FileHash -Algorithm SHA256`
with the ZIP path. A mismatch means you should discard the ZIP. A matching
hash checks file integrity but cannot authenticate the publisher by itself.

## Run locally

1. Extract the complete ZIP into a folder you control. Keep its contents together.
2. Read COMPONENT-TERMS.txt and THIRD-PARTY-NOTICES.md before running
   either executable. See LICENSE, NOTICE, BRAND.md and the licenses folder.
3. Open CaptureMado.exe. Review the terms, check the selected video and
   audio devices, then select Play. AI access is off by default.
4. For optional MCP integration, open PowerShell in the extracted folder
   and run the following command with the Codex CLI installed.

```powershell
codex mcp add capturemado -- (Resolve-Path .\Mcp\CaptureMado.Mcp.exe).Path
```

The MCP server has no separate consent screen. While AI access is enabled,
other eligible processes under the same Windows account can also request
frames or audio. See PRIVACY.md and SECURITY.md before enabling access.

The monitor stores preferences and consent under `%LOCALAPPDATA%\CaptureMado`.
See PRIVACY.md for other local files and cleanup instructions.
Review third-party redistribution conditions before sharing binaries.
