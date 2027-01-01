# MS2109 audio recovery checks

The Windows audio engine may deliver all-zero samples while HDMI is silent. A zero peak does not tell the monitor whether delivery has stopped. CaptureMado now tracks the timestamp of the last nonempty NAudio input callback. A signaled input or output stop triggers recovery immediately. With no stop event, the monitor checks the five-second deadline relative to the last delivery.

The previous sample-count comparison ran in fixed five-second windows. A callback early in a window could defer detection until the end of the next window. Waiting out that timeout could also reset retry backoff on an endpoint that had never delivered data. Retry backoff now resets only after delivery at least five seconds into a session. This explains a possible delay in reporting a stall. It does not establish the source of a historical all-zero recording.

## Reproduction

Use the [audio diagnostic commands](../README.md#ms2109-audio-diagnostics). Run automated and interactive checks separately. Save each verify.txt before starting the next run. The interactive run requires the operator to confirm speaker sound and grant AI access separately after each fault. Use get_status, get_audio_level and capture_audio with seconds set to 2. Do not publish the audio.

1. Confirm the log identifies the intended input, input format and corrected format. Verify increasing frame counts with live input.
2. Check the silent window. The test zeros PCM in the capture callback for more than five seconds. The session must stay open and both peaks must be zero.
3. The stall test discards incoming data before the delivery counter without stopping the device. Check the warning, retry, video progress, session replacement and recovered nonzero level with an active source.
4. Input and output tests call the corresponding NAudio stop methods. Check that the affected side is reported and the video reader survives. Times run from fault injection through warning or recovery with playback active and over 4,800 audio frames received.
5. In automatic mode, confirm the missing-input test cannot fall back to another microphone and pending retries stop when cancelled.

## Windows hardware run

The input was USB Digital Audio on MS2109. WASAPI supplied 96 kHz mono float32, interpreted as 48 kHz stereo. The video reader was 1280 × 720 NV12 at a requested 60 fps. Callback counts are nonempty NAudio deliveries and can differ from native WASAPI packet counts.

| Interactive condition | Window | Callbacks | Frames | Absolute peak L / R | Warning / recovery |
| --- | ---: | ---: | ---: | --- | --- |
| Live source | 1 s | 101 | 48,480 | 0.427948 / 0.427765 | — |
| Injected silence | 6.5 s | 651 | 312,480 | 0 / 0 | No retry |
| Stalled delivery, after recovery | 1.016 s | 101 | 48,480 | 0.508209 / 0.506836 | 5046 / 6218 ms |
| Input stop, after recovery | 1 s | 100 | 48,000 | 0.440704 / 0.438934 | 47 / 2219 ms |
| Output stop, after recovery | 1 s | 100 | 48,000 | 0.478729 / 0.486755 | 62 / 1234 ms |

The second consecutive input fault used a two-second retry. The independent muted run recovered from the same faults in 6219, 2234 and 1235 ms. The player also passed the missing-input and retry cancellation checks.

| Fault | One-second level peaks, dBFS L / R | Two-second WAV peaks, dBFS L / R | WAV RMS, dBFS L / R |
| --- | --- | --- | --- |
| Input | -7.23 / -6.99 | -6.77 / -6.54 | -20.22 / -20.14 |
| Output | -6.82 / -7.31 | -7.79 / -7.77 | -20.33 / -20.24 |

The level and WAV calls sampled consecutive intervals. Recomputed WAV peaks and RMS matched their own metadata. Each PCM16 WAV contained 96,000 stereo frames with no sample at either digital rail and no simultaneous zero pair. These short checks cannot exclude every audible glitch. The operator confirmed speaker playback after both recoveries. The input-side WAV was captured before speaker gain while muted.

The software test applies 1 kHz on the left only, then 1.5 kHz on the right only, and checks the exported WAV and levels. Live HDMI had uncontrolled program audio. Physical left/right orientation, actual cable loss and the cause of the original silent recording remain unverified.
