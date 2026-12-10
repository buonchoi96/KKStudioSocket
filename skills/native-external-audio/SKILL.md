---
name: native-external-audio
description: Verify native CharaStudio external WAV selection, playback, stop and restoration using an owned fixture and actual manager AudioSource state.
---

## When to Use

Use for the installed KK native Sound outside panel and bounded canonical WAV playback. Do not infer external pause/repeat support or generalize to other decoders or native layouts.

## Procedure

1. Review NativeSoundUiAdapter.External.cs and the exact installed native IL evidence. Use native catalog listPath basenames and row/key identity, not arbitrary filesystem paths.
2. Verify the file is a top-level non-reparse WAV in UserData/audio with canonical bounded PCM16 header (mono/stereo, 8-48 kHz, <=16 MiB). Ensure external and BGM models and actual manager source list are idle before selection/play.
3. Run scripts/Invoke-UiRegression.ps1 with FocusNativeSound and KKSTUDIOSOCKET_VERIFY_EXTERNAL_AUDIO=1. The sequential runner creates a silent five-second WAV with CreateNew and records its SHA256 before launching Studio.
4. Discover nativeSound catalog; verify exact selected row and filename; play via the native callback, read actual Manager.Sound source identity, clip length and time advancement. Stop and verify manager source count zero. Restore selection and filename using the reviewed clear route. Preserve disabled-control and stale-key guards.
5. Require terminal runner success, exact owned fixture cleanup, unchanged WAV/media/scene manifests, preference/cache rehash, zero runtime diagnostics and released FIFO before promoting coverage.

## Pitfalls

- Native OutsideSoundCtrl.Play sets m_Play before decoding and discards the returned AudioSource; neither flag nor its own audioSource field is proof of playback.
- Native selection can restart an active clip; do not select while BGM or outside playback is active.
- Outside and ENV pause callbacks are empty in the audited installed assembly; a successful invocation would not prove pause.
- Native callbacks and manager source behavior are qualified for the audited module only. Reject unknown patch sets and ambiguous ownership.

## Verification

Rev69 focus1: 2 smoke +16 Sound +13 Config Audio groups PASS; actual 5.0-second clip advanced to 0.256 s; native select/play/stop and clear/restore, no remaining manager source. Owned WAV SHA256 checked on removal; 0 existing WAVs unchanged, 17 media/130 scenes unchanged, 24/24 independently rehashed states, no errors, Studio/listener closed and FIFO released. Evidence: docs/evidence/single-agent-rev69-external-audio-focus1-native-sound.jsonl and companion runner/cache logs. Source audit: docs/evidence/single-agent-rev69-native-sound-il.txt.
