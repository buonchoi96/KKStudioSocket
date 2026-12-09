# Native System effects and exit modal — next implementation map

Source: installed KK Assembly-CSharp, SHA256 902B9A237337B17A64514BDB0D857B460ECE4FB6A57C658375DD32C5FA504C45. This is source mapping only.

## System effects

Use native SystemButtonCtrl.commonInfo and select with OnClickSelect(int). The callback disables the previously selected CanvasGroup, toggles the chosen index, calls Studio.SaveOption when leaving index 2, and closes the palette. Discover actual active panel buttons and CanvasGroup state before assigning semantic tab names; do not guess indices. Nested EffectInfo.active/OnClickActive control each effect section. Verify expansion through actual GameObject state.

| Controller | Native UI members | Independent readback |
|---|---|---|
| AmplifyColorEffectInfo | dropdownLut, icBlend | SceneInfo.aceNo/aceBlend; AmplifyColorBase.BlendAmount; native LUT selection |
| AmplifyOcculusionEffectInfo | toggleEnable, buttonColor, icRadius | SceneInfo.enableAOE, aoeColor, aoeRadius; actual AmplifyOcclusionEffect.enabled/Radius |
| BloomInfo | toggleEnable, icIntensity, icThreshold, icBlur | SceneInfo.enableBloom and bloom fields; BloomAndFlares fields |
| DOFInfo | toggleEnable, icFocalSize, icAperture | SceneInfo.enableDepth, depthFocalSize, depthAperture; DepthOfField fields |
| VignetteInfo | toggleEnable | SceneInfo.enableVignette and actual VignetteAndChromaticAberration.enabled |
| FogInfo | toggleEnable, buttonColor, icHeight, icStartDistance | SceneInfo.enableFog, fogColor, fogHeight, fogStartDistance; GlobalFog and RenderSettings |
| SunShaftsInfo | toggleEnable, buttonThresholdColor, buttonShaftsColor, selectorCaster | SceneInfo plus SunShafts effect and caster selection |
| SelfShadowInfo | toggleEnable | QualitySettings.GetQualityLevel parity and SceneInfo.enableShadow; compare both |
| EtcInfo | toggleFaceNormal, toggleFaceShadow, dropdownRamp, icAmbientShadow, icLineColor, icLineWidth, buttonAmbientShadow | SceneInfo fields plus configured shader state, native palette and actual dropdown |

InputCombination holds actual slider, input and default button. Use validated finite slider range and live interactability, native Unity events, native text/end-edit only when explicitly requested, and native reset callbacks. Read back the actual model and UI values independently. Default values from native IL include ACE blend 0, AOE radius 0.1, bloom intensity 0.4, threshold 0.6, DOF aperture 0.6, fog height 1 and start distance 0; Etc defaults are runtime config-dependent. Do not hard-code slider limits from default values.

Potential native consistency defects: AOE UpdateInfo reads enableAOE while OnValueChangedEnable writes enableVignette and changes AOE Behaviour.enabled. SelfShadowInfo.Set adjusts quality-level parity and does not directly store enableShadow. Investigate installed plugin hooks and test actual runtime behavior before deciding whether an adapter or compatibility patch is needed. Do not silently force the field into agreement or count a UI-only change as PASS.

Use explicit controller/member whitelist (not general arbitrary reflection), compact control IDs, discovery/state by panel, bounded pagination, strict supported action schemas. First fixture group should exercise panel open/close and Bloom enable/intensity/threshold/blur/reset, plus exact restoration. Add remaining effects incrementally, verify scene serialization persistence, and isolate QualitySettings/config effects. Do not modify a user scene during E2E.

## Native exit modal

SystemButtonCtrl.OnClickEnd hides ColorPalette and calls Manager.Scene.GameEnd(true). Studio.ExitScene (not the global ExitScene type) has VoiceNode yes/no and captures/restores Time.timeScale in Awake/OnDestroy. Start binds two callbacks per button: Yes calls GameEnd(false), sets isSkipGameExit=false and plays decision sound; No unloads additive scene, sets isGameEndCheck=true and isSkipGameExit=false, then plays cancel sound. Identify actual active fully qualified modal and button identity, use per-modal token and explicit bool; require complete current scene object IDs for confirm. Cancel and timeScale restoration can run in ordinary fixture suite; actual Yes must be the terminal test in a dedicated runner-owned process, with process exit and port closure verified externally. Never confirm exit on an operator-owned process or assume WebSocket acknowledgement if the process exits before reply. Preserve exact config/cache and scene manifests. Native exit is not implemented or PASS yet.
