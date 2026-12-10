# Native sound downstream audit (Rev69)

Decision: ADAPT NativeSoundUiAdapter rather than add a second sound engine. The installed native ABI is the authority. Upstream scene ownership and before/after verification design is documented in native-ui-upstream-reuse.md; no external code imported.

## Verified source and runtime observations

- Installed Assembly-CSharp MVID 24b68f41-fe8c-4fca-8a8e-43730a27bc25 and SHA256 recorded in evidence/single-agent-rev69-native-sound-il.txt.
- OutsideSoundControl.InitList enumerates top-level UserData/audio/*.wav; listPath contains filenames; displayed node text is filename without extension. OnClickSelect assigns the exact native selected index and calls OutsideSoundCtrl.fileName. Changing that property during playback can immediately restart playback; it is not a pure UI operation.
- OutsideSoundCtrl.Play sets m_Play before validating/loading the file, and native Play(string) stops BGM before calling ExternalAudioClip.Load and Manager.Sound.Play. Its returned AudioSource is discarded, so m_Play alone and the controller audioSource field are insufficient evidence of playback. Manager.Sound.GetPlayingList for BGM enumerates actual sources under the corresponding manager-owned parent.
- OutsideSoundControl.OnClickPause and ENVControl.OnClickPause are empty methods in the audited assembly. Do not count them as functional playback controls merely because they are bound.
- Current native-sound baseline: BGM play/stop and catalog selection pass; BGM repeat/pause, outside repeat, and ENV panel are disabled in the observed runtime. Guard passes are not positive control coverage. Current installed audio folder contains no WAV fixture. Read-only plugin type-reference scan examined 231 DLLs (one unreadable), no direct references to the five audited sound controller types found; reflection/string references and prefab wiring are not ruled out.

## Next implementation (not yet runtime verified)

1. Extend the existing sound adapter narrowly for external WAV catalog identity. Resolve the exact discovered native row/key, listPath basename and canonical UserData/audio root; reject missing files, reparse points, path traversal and unsupported/oversized headers. No arbitrary file path input or automatic writes. Require stopped external and BGM playback for selection/play, reject active unrelated BGM sources and stale identity. Preserve default no-fixture guards.
2. Use exact native select/play/stop bindings and read the manager-owned actual source by matching the reviewed filename/clip and unique live source. Verify model, source/clip/time, indicator and stop state. Avoid forcing disabled repeat or pause controls. Roll back native flag/selection on failed play; never stop another unrelated source.
3. Create an opt-in, short silent PCM WAV fixture in the sequential runner before Studio startup using CreateNew; record hashes of existing WAVs and the generated fixture; remove only the exact owned fixture after process shutdown; independently compare before/after user audio manifest. No user audio content captured or committed. Verify exact native selection and playback time progression and restoration; update matrix only after clean terminal E2E.
4. Inspect native controls that remain disabled through exact layout/ABI rather than bypassing interactability. Keep unsupported native no-op and absent-control rows separate from positive coverage; do not change the denominator without scope review.

Evidence: expanded full run native-sound JSONL; single-agent-rev69-native-sound-il.txt; single-agent-rev69-sound-plugin-reference-audit.json.

## Rev69 runtime result
Focused external audio trial passed selection, actual unique manager AudioSource playback and time advancement, stop with manager source count zero, and selection/model restoration. The generated silent PCM16 fixture was deleted only after exact hash verification; existing WAV manifest unchanged (0). 2 smoke + 16 Sound + 13 Config Audio groups PASS; no errors, 24/24 state rehash and released FIFO. Three rows promoted. Pause and repeat remain unverified/unsupported; scope is bounded canonical WAV. Evidence: single-agent-rev69-external-audio-focus1-*.
