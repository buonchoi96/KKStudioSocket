# Revision 10 source and runtime evidence

## Material Editor Studio 4.1

Upstream source pinned to commit 0deaba75e38a3904156ad00ebfdc451d60fcf197:

- https://github.com/IllusionMods/KK_Plugins/blob/0deaba75e38a3904156ad00ebfdc451d60fcf197/src/MaterialEditor.Core.Studio/Core.MaterialEditor.Studio.cs
- https://github.com/IllusionMods/KK_Plugins/blob/0deaba75e38a3904156ad00ebfdc451d60fcf197/src/MaterialEditor.Core.Studio/Core.MaterialEditor.SceneController.cs
- https://github.com/IllusionMods/KK_Plugins/blob/0deaba75e38a3904156ad00ebfdc451d60fcf197/src/MaterialEditor.Base/UI/UI.cs
- https://github.com/IllusionMods/KK_Plugins/blob/0deaba75e38a3904156ad00ebfdc451d60fcf197/src/MaterialEditor.Base/UI/UI.SelectListPanel.cs
- https://github.com/IllusionMods/KK_Plugins/blob/0deaba75e38a3904156ad00ebfdc451d60fcf197/src/MaterialEditor.Base/UI/UI.VirtualList.cs
- https://github.com/IllusionMods/KK_Plugins/blob/0deaba75e38a3904156ad00ebfdc451d60fcf197/src/MaterialEditor.Base/MaterialAPI.cs

Mono.Cecil inspection confirmed the installed KK_MaterialEditor.dll version 4.1: MEStudio.UpdateUI/GetSceneController, inherited MaterialEditorUI.Visible, CurrentGameObject/CurrentData, native static selection panel fields, VirtualList._items/_cachedEntries/_lastItemsAboveViewRect, MaterialEditorAPI.ItemInfo typed row callbacks, SceneController getters and setters, MaterialAPI.GetRendererList/GetMaterials and Extensions.NameFormatted, LoadedShaders/XMLShaderProperties, CopyData and rename controls.

The adapter resolves only explicit ordinary OCIItem objects without projectors, exact current native object context, exact row identity and uniquely formatted material/renderer names. It uses fixed reflection and native callbacks rather than simulated input or arbitrary member execution. Native filtering uses underscores for property filtering: a no-match property filter retains seven renderer/material/shader header/control rows, while an unmatched ordinary name filter yields zero. Initial E2E assertion incorrectly assumed both gave zero; corrected after inspecting source and live rows. Initial clipboard test treated CopyContainer.IsEmpty as a method; corrected to property.

## Runtime results

- Stock Cube (General) renderer acs_O_cube and material m_koi_stu_kihon01_02; 54 native rows. Verified open/close, focus, selection toggles, list filters, main filter and pagination. Main scroll top firstRow=0/renderedCount=15, bottom firstRow=39/renderedCount=15.
- Renderer Enabled, Receive Shadows, Shadow Casting Mode, Render Queue (4907->2450), alpha (1->0.37), Color RGBA, AnotherRamp Offset/Scale each verified live Unity value, native SceneController saved override and refreshed native row; invalid value/stale identity rejected and original value/reset record checked.
- Native loaded shader registry options verified. Shader Forge/main_item_studio_alpha -> Shader Forge/main_item_studio -> original identity. Unknown shader and active render queue override rejected. Native shader switch can apply defaults; no full shader-dependent snapshot restoration claim. Registry did not yield positive non-hidden keyword metadata for loaded shader fixture; keyword operations implemented but unverified.
- Bounded static PNG base64 import on ColorMask, 16x8, actual Unity texture instance equals SceneController texture reference. Invalid base64, oversize dimensions and truncated PNG rejected before mutation. Native reset removes override, live texture remains imported, reloadRequired=true. Save/reload original asset restoration has not been tested.
- Two disposable cubes: copy/paste alpha=.42 and Color=(.2,.4,.6,1), independent live/saved readback, target reset; duplicate m_koi_stu_kihon01_02.MECopy1 inherits overrides and native copy record; removal verified. Native rename panel, one renderer selection, input validation and rename to KKSocketFixtureMaterial then original, including override removal. All fixtures deleted; no scene file serialization claim.
- Final eleven-script regression 159 PASS assertion groups (39 Material Editor ordinary UI, 10 clipboard/rename/copy). Zero matched error/fatal/missing-method/type-load log diagnostics. Five QuickAccessBox cache/config file states restored exactly. No visual screenshot or KKS verification claim.

Coverage is fixture-specific: character and projector models, keyword positive fixture, side scroll views, other clipboard types, material export, skinned renderer controls, geometry, color palette, and real scene serialization remain unverified or unimplemented.
