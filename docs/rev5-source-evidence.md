# Revision 5 source evidence

- jim60105/KK README, default branch KKSunshine: https://github.com/jim60105/KK/blob/KKSunshine/README.md
  The author explicitly moved release distribution to the personal blog.
- Official changelog: https://xn--jgy.tw/Koikatu/plugin-update-logs/
  KK Coordinate Load Option PV 22.05.08.0 (RV 1.1.9), KK Studio Chara Only Load Body PV 23.10.01.0 (RV 1.3.11), Studio Menu Scrolling Text PV 20.12.25.0 (RV 1.2.1). Do not substitute KKS builds. No verified download for those newer KK releases yet.
- GeBo source commit b256245e34856257a7cc2dfbab3e9e1e1b2cc343: installed GeBoAPI 1.2.0.1, StudioSceneInitialCamera 0.7.0.1 and StudioSceneNavigation 1.0.3.0 match source version constants. Several other installed GeBo versions exceed both public historical assets and inspected source constants. Preserve installed binaries.
- RendererEditor: https://github.com/IllusionMods/HSPlugins/blob/ecff1b4143fd47a20dcd66d0f592965da8a8a336/LegacyPlugins/RendererEditor/RendererEditor.cs (version 1.6.0, exact GUID).
- StudioAccessoryNames: https://github.com/Mantas-2155X/StudioAccessoryNames/blob/d8e889516255972ec75614619b232c3f13d7f9d7/KK_StudioAccessoryNames/KK_StudioAccessoryNames.cs ; source declares 1.1.1, but official v1.1.1 KK release asset contains byte-identical installed plugin 1.1.0. Record asset evidence, not source version as installed version.
- StudioPOV and MaterialLink sampled IL/metadata comparison is in rev5-same-version-compatibility.csv. Preserve current compatible binaries; sampled comparison is not a proof of full binary equivalence.