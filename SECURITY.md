# CaptureMado security policy

## Reporting a problem

Please report concerns about the Windows monitor or the MCP bridge privately. Do not post a recording, private device details, logs or technical details of a suspected security problem in a public issue, pull request or discussion.

1. If **Report a vulnerability** is available under the repository's **Security** tab, use [GitHub's private reporting form](https://github.com/adachi6k/CaptureMado/security/advisories/new).
2. Otherwise, use your existing private contact with the maintainer. If you have no private channel, open a [contact request](https://github.com/adachi6k/CaptureMado/issues/new) addressed to @adachi6k with only this message: “Please provide a private security contact for CaptureMado.” Wait for a private channel before sharing details. A repository issue is not a confidential reporting channel.

In private, include the affected version or commit, Windows version, component, expected and observed behavior, impact, and whether AI access was enabled. Use synthetic media and remove personal information. Do not send credentials or material you do not have permission to share. Please coordinate disclosure with the maintainer.

## Versions

CaptureMado is in development. Use the latest commit on `main` as the reference for reports. Include the original affected version even if you cannot retest. There is no published schedule for older branches, backports or response times.

## What the access switch protects

- The monitor opens a local named pipe after the component terms have been accepted. The bridge uses standard input and output with an MCP client and a local pipe to the monitor. CaptureMado does not provide a network listener for MCP.
- The pipe is restricted to the current Windows user. **Access is shared across eligible local processes under that account.** There is no separate approval for each client or request. Only enable access when you trust other software running as that user.
- AI access starts off. While it is off, all four tools, including status, are denied. While it is on, repeated requests are possible. The bridge does not expose a tool to grant access or control playback.
- During playback, click the AI badge to revoke access. Disconnecting, reconnecting, an audio fault or exiting clears permission. Recovery does not grant access. Re-enable it explicitly in Settings if needed. Revocation requests cancellation of pending transfers. It cannot recall bytes already delivered.
- Holding video leaves the displayed frame available. Speaker mute and volume do not control the audio sent to clients. Turn off AI access to stop sharing.
- This switch does not govern other screen capture, microphone or recording software, or what a client does after receiving data.

## Safe operation

Check both selected inputs before enabling AI access. Treat text and sound from the input as untrusted content. Verify instructions independently before letting an agent act on them. Keep executable files, the MCP launch path and bundled libraries in a folder you control. Close the monitor and disable the client integration if unexpected access occurs.

Treat diagnostic output as sensitive. In particular, the standard --verify mode saves input images. For privacy questions, use the same contact process above and request a private privacy contact without posting details.

See [PRIVACY.md](PRIVACY.md) for data flows, local files and cleanup. For ordinary usability problems, use a regular issue with any identifying information removed.
