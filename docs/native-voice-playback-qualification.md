# Native voice playback qualification (Rev72 source review)

Decision: ADAPT existing exact VoiceRows and registration ownership checks. Do not import external code. Searches for PlayVoice in tomTom1010-IEE/KK_StudioMCP, VoiceControl in Jotorola-scv/KK_StudioMCP, and VoiceCtrl in SenjuWoo/illusion-forge returned no exact matches. Local installed native IL is authoritative.

## Verified source observations

- VoiceControl.OnClickPlay calls OCIChar.PlayVoice(select), then sets imagePlayNow.enabled from its result. Stop calls OCIChar.StopVoice. PlayAll/StopAll enumerate the GuideObjectManager selected object keys and filter OCIChar; require exact complete character and guide selection before invoking these callbacks.
- OCIChar forwards to VoiceCtrl.Play/Stop. VoiceCtrl resolves exact group/category/no, calls Manager.Voice.Play and stores the returned transVoice. Its isPlay getter calls Manager.Voice.IsVoiceCheck(personality,transHead,...); that is not proof of an actual progressing AudioSource.
- Manager.Voice.Play adds LoadVoice, manages voiceDic and delegates source parenting/initialization to Manager.Sound.SetParent. LoadVoice.Start and LoadAudioBase._Init/Play are coroutine-based. Do not equate a successful immediate native callback with completed loading or playback.
- Previous registration fixtures intentionally used opaque metadata IDs and did not resolve or play audio. Reuse file ownership/selection checks, not the assumption that those IDs are appropriate for audio testing.

## Candidate test and adapter

Use exact bound buttons and stable list identities from CaptureVoiceRows. For selected and all-character actions confirm exact object IDs, live selected index/model and list key, complete guide selection, modal and enabled state. Return compact pending/playing/stop observation tied to exact native character, transHead, transVoice and manager-owned LoadVoice/AudioSource identity. Poll bounded coroutine completion; verify actual clip length/time progression and exact source removal after Stop, as well as UI indicator and model index. Reject ambiguous ownership, unknown hooks or stale list keys.

Use an isolated neutral or silent test-owned clip with verified provenance; do not play opaque game voice IDs or export user media. If the fixture requires a test-only loader substitution, qualify the exact installed AssetLoader/LoadAudioBase call site, restrict it to the specific disposable voice source and fixture, preserve the actual Manager.Voice creation/play/stop behavior, and prove hook and source cleanup. Such a fixture would verify callback/audio lifecycle, not unmodified game-asset decoding. Do not count playback PASS until a suitable verified runtime fixture exists.

Evidence: docs/evidence/single-agent-rev72-voice-playback-il.txt, single-agent-rev72-voice-manager-il.txt, single-agent-rev72-voice-loader-il.txt. Source review only; no playback mutation, no new coverage.
