# KKStudioSocket Model Design Documentation

## Overview

KKStudioSocket facilitates WebSocket communication for sending and receiving request/response data with Koikatsu/KKS Studio API. This document describes the strongly-typed models designed to ensure type safety and API consistency.

## Namespace Structure

```
KKStudioSocket.Models
├── Requests/     # Request models
└── Responses/    # Response models
```

## Request Models (Requests)

### Base Class

```csharp
[Serializable]
public class BaseCommand
{
    public string type;
}
```

### Detailed Request Models

#### PingCommand
| Property | Type | Required | Description | Example |
|----------|------|----------|-------------|---------|
| `type` | string | ○ | Fixed "ping" | "ping" |
| `message` | string | - | Message | "test" |
| `timestamp` | long | - | Timestamp | 1234567890 |

#### UpdateCommand
| Property | Type | Required | Description | Target Objects |
|----------|------|----------|-------------|----------------|
| `type` | string | ○ | Fixed "update" | All |
| `command` | string | ○ | Subcommand | All |
| `id` | int | ○ | Target object ID | All |
| `pos` | float[] | - | Position [x,y,z] | All objects |
| `rot` | float[] | - | Rotation [x,y,z] (degrees) | All objects |
| `scale` | float[] | - | Scale [x,y,z] | All objects |
| `color` | float[] | - | Color [r,g,b] or [r,g,b,a] (0.0-1.0) | Items, Lights |
| `colorIndex` | int | - | Color slot index (0-3) | Items |
| `alpha` | float? | - | Transparency (0.0-1.0) | Items |
| `visible` | bool? | - | Visibility | All objects |
| `intensity` | float? | - | Light intensity (0.1-2.0) | Lights only |
| `range` | float? | - | Light range | Lights only |
| `spotAngle` | float? | - | Spot angle (1-179 degrees) | Spot lights only |
| `enable` | bool? | - | Light enabled/disabled | Lights only |

**UpdateCommand Subcommands:**
- `transform`: Transform updates (pos, rot, scale)
- `color`: Color updates (color, colorIndex, alpha)
- `visibility`: Visibility updates (visible)
- `light`: Light updates (intensity, range, spotAngle, enable)

#### AddCommand
| Property | Type | Required | Description | Target Objects |
|----------|------|----------|-------------|----------------|
| `type` | string | ○ | Fixed "add" | All |
| `command` | string | ○ | Subcommand | All |
| `group` | int | △ | Group ID | item |
| `category` | int | △ | Category ID | item |
| `itemId` | int | △ | Item ID | item |
| `lightId` | int | △ | Light type ID | light |
| `parentId` | int? | - | Parent object ID | item, light |
| `path` | string | △ | File path | character |
| `sex` | string | △ | Gender ("male"/"female") | character |
| `name` | string | △ | Name | folder, camera |

**AddCommand Subcommands:**
- `item`: Add item (group, category, itemId required)
- `light`: Add light (lightId required)
- `character`: Add character (path, sex required)
- `folder`: Add folder (name required)
- `camera`: Add camera (name required)

#### DeleteCommand
| Property | Type | Required | Description | Example |
|----------|------|----------|-------------|---------|
| `type` | string | ○ | Fixed "delete" | "delete" |
| `id` | int | ○ | Target object ID | 123 |

#### HierarchyCommand
| Property | Type | Required | Description | Target Objects |
|----------|------|----------|-------------|----------------|
| `type` | string | ○ | Fixed "hierarchy" | All |
| `command` | string | ○ | Subcommand | All |
| `childId` | int | ○ | Child object ID | All |
| `parentId` | int | △ | Parent object ID | Required for attach |

**HierarchyCommand Subcommands:**
- `attach`: Parent object (parentId required)
- `detach`: Unparent object

#### CameraCommand
| Property | Type | Required | Description | Target Objects |
|----------|------|----------|-------------|----------------|
| `type` | string | ○ | Fixed "camera" | All |
| `command` | string | ○ | Subcommand | All |
| `pos` | float[] | △ | Camera position [x,y,z] | setview |
| `rot` | float[] | △ | Camera rotation [x,y,z] | setview |
| `fov` | float | △ | Field of view | setview |
| `cameraId` | int | △ | Camera object ID | switch |

**CameraCommand Subcommands:**
- `setview`: Set camera view (pos, rot, fov required)
- `switch`: Switch to camera object (cameraId required)
- `getview`: Get current camera info
- `free`: Free camera mode

#### TreeCommand
| Property | Type | Required | Description | Example |
|----------|------|----------|-------------|---------|
| `type` | string | ○ | Fixed "tree" | "tree" |
| `depth` | int? | - | Max depth (null=unlimited) | 2 |
| `id` | int? | - | Start object ID (null=all) | 123 |

#### ItemCommand
| Property | Type | Required | Description | Target Objects |
|----------|------|----------|-------------|----------------|
| `type` | string | ○ | Fixed "item" | All |
| `command` | string | ○ | Subcommand | All |
| `groupId` | int | △ | Group ID | list-group, list-category |
| `categoryId` | int | △ | Category ID | list-category |

**ItemCommand Subcommands:**
- `list-groups`: List all groups
- `list-group`: Get group details (groupId required)
- `list-category`: Get category details (groupId, categoryId required)
- `catalog`: Get complete item catalog

#### ScreenshotCommand
| Property | Type | Required | Description | Default |
|----------|------|----------|-------------|---------|
| `type` | string | ○ | Fixed "screenshot" | "screenshot" |
| `width` | int? | - | Image width | 854 |
| `height` | int? | - | Image height | 480 |
| `transparency` | bool? | - | Include alpha channel | false |
| `mark` | bool? | - | Include capture mark | true |

## Response Models (Responses)

### Base Class Hierarchy

```
BaseResponse (abstract)
├── SuccessResponse
├── ErrorResponse
└── PongResponse
```

### Base Classes

```csharp
[Serializable]
public abstract class BaseResponse
{
    public string type;
}

[Serializable]
public class SuccessResponse : BaseResponse
{
    public string message;

    public SuccessResponse()
    {
        type = "success";
    }
}

[Serializable]
public class ErrorResponse : BaseResponse
{
    public string message;

    public ErrorResponse()
    {
        type = "error";
    }

    public ErrorResponse(string message)
    {
        type = "error";
        this.message = message;
    }
}
```

### Specialized Response Models

#### 1. Tree Related

```csharp
[Serializable]
public class TreeResponse : SuccessResponse
{
    public List<TreeNode> data;
}

[Serializable]
public class TreeNode
{
    public string name;
    public ObjectInfo objectInfo;
    public List<TreeNode> children;
}

[Serializable]
public class ObjectInfo
{
    public int id;
    public string type;
    public Transform transform;
    public ItemDetail itemDetail; // nullable for non-items
}

[Serializable]
public class Transform
{
    public float[] pos; // [x, y, z]
    public float[] rot; // [x, y, z]
    public float[] scale; // [x, y, z]
}

[Serializable]
public class ItemDetail
{
    public int group;
    public int category;
    public int itemId;
}
```

#### 2. Item Command Related

```csharp
[Serializable]
public class ItemCommandResponse : SuccessResponse
{
    public string command;
    public int? groupId;
    public int? categoryId;
}

[Serializable]
public class ItemGroupsResponse : ItemCommandResponse
{
    public List<ItemGroup> data;
}

[Serializable]
public class ItemGroupDetailResponse : ItemCommandResponse
{
    public ItemGroupDetail data;
}

[Serializable]
public class ItemCategoryDetailResponse : ItemCommandResponse
{
    public ItemCategoryDetail data;
}

[Serializable]
public class ItemCatalogResponse : ItemCommandResponse
{
    public List<CatalogGroup> data;
}
```

#### 3. Screenshot Related

```csharp
[Serializable]
public class ScreenshotSuccessResponse : SuccessResponse
{
    public ScreenshotData data;
}

[Serializable]
public class ScreenshotData
{
    public string image;    // Base64 encoded image
    public int width;
    public int height;
    public string format;   // "png"
    public bool transparency;
    public int size;        // Byte count
}
```

#### 4. Camera Related

```csharp
[Serializable]
public class CameraViewResponse : SuccessResponse
{
    public float[] pos;
    public float[] rot;
    public float fov;
    public string mode;        // "free" or "object"
    public int? activeCameraId;
}
```

#### 5. Add Command Related

```csharp
[Serializable]
public class AddSuccessResponse : SuccessResponse
{
    public int objectId;
}
```

## Design Principles

### 1. Type Safety

- **No Anonymous Objects**: Complete elimination of `new { ... }` usage
- **Strong Typing**: Dedicated classes for all responses
- **Compile-time Type Checking**: Detect type inconsistencies at compile time

### 2. Consistency

- **Naming Convention**: 
  - Requests: `{CommandName}Command`
  - Responses: `{CommandName}Response` or `{CommandName}SuccessResponse`
- **Inheritance Hierarchy**: Proper inheritance from base classes
- **Serialization**: All classes have `[Serializable]` attribute

### 3. Extensibility

- **Base Classes**: Common functionality centralized in base classes
- **Namespace Separation**: Clear separation between Requests and Responses
- **Optional Support**: Flexible configuration with nullable types

## Usage Examples

### Request Sending

```csharp
var treeCmd = new TreeCommand 
{ 
    type = "tree", 
    depth = 2, 
    id = 123 
};

var json = JsonConvert.SerializeObject(treeCmd);
webSocket.Send(json);
```

### Response Receiving

```csharp
// Anonymous object (old approach)
var response = new { type = "success", data = nodes };

// Strongly-typed response (new approach)
var response = new TreeResponse { data = nodes };
var json = JsonConvert.SerializeObject(response);
```

## Error Handling

### Unified Error Response

```csharp
private void SendErrorResponse(string message)
{
    var response = new ErrorResponse(message);
    Send(JsonConvert.SerializeObject(response));
}
```

### Success Response

```csharp
private void SendSuccessResponse(string message)
{
    var response = new SuccessResponse { message = message };
    Send(JsonConvert.SerializeObject(response));
}
```

## Migration History

### Before (Dynamic Response)
```csharp
var response = new 
{
    type = "success",
    message = "Operation completed",
    data = new { id = 123, name = "Item" }
};
```

### After (Strongly-typed Response)
```csharp
var response = new ItemSuccessResponse 
{
    message = "Operation completed",
    data = new ItemData { id = 123, name = "Item" }
};
```

## Benefits

1. **Type Safety**: Compile-time type checking
2. **IntelliSense**: IDE assistance for improved development efficiency
3. **Maintainability**: Clear impact scope when types change
4. **Consistency**: Unified API response format
5. **Performance**: Serialization optimization

## Future Extensions

When adding new commands, follow these steps:

1. **Request Model**: Add class to `KKStudioSocket.Models.Requests` namespace
2. **Response Model**: Add class to `KKStudioSocket.Models.Responses` namespace
3. **CommandHandler**: Implement corresponding handler class
4. **Type Safety**: Avoid anonymous objects, use dedicated models

---

*This document describes the model design for KKStudioSocket v1.0.*

## Plugin registry discovery

Request:

    {"type":"plugins","requestId":"optional-correlation-id","guid":"com.joan6694.illusionplugins.timeline","offset":0,"limit":50,"detail":false}

This read-only command enumerates live BepInEx Chainloader plugin instances on the Unity main thread. It is not an on-disk plugin inventory and does not claim UI control coverage.

- requestId: optional client correlation string, echoed in replies.
- guid: optional exact, case-sensitive plugin GUID. Mutually exclusive with query.
- query: optional case-insensitive substring of GUID or display name.
- offset: nonnegative, defaults to 0.
- limit: 1..200, defaults to 50.
- detail: false by default. When true include assembly filename, concrete plugin type and dependencies.
- Results are sorted by ordinal GUID. total is the number of matching instances before pagination; loaded is the total number of live instances before filtering. nextOffset is omitted on the final or empty page.
- enabled reflects the actual Unity MonoBehaviour enabled state, not whether every feature in that plugin is enabled.
- Hard dependency satisfaction compares the live dependency GUID and declared minimum version. Soft dependencies may be absent. This does not guarantee binary/API compatibility or feature correctness.

Compact response:

    {"type":"success","requestId":"optional-correlation-id","command":"plugins","total":1,"loaded":162,"offset":0,"data":[{"guid":"com.joan6694.illusionplugins.timeline","name":"Timeline","version":"1.6","enabled":true}]}

The loaded count in this example is illustrative; it depends on the installed game. A detailed item additionally contains assembly, pluginType and dependencies (array of guid, minimumVersion when available, hard, loaded, version when loaded, and satisfied).

Error responses use type=error, command=plugins, requestId when supplied, code and message. Supported codes are invalid_pagination, invalid_filter, plugin_not_loaded and discovery_failed. Existing commands retain their response schemas.

Run tests/plugin_discovery.py for pagination, filtering, exact GUID, dependency, and validation tests. Run tests/benchmark_plugin_discovery.py to measure local payload bytes and latency.


## Modular UI adapter protocol

All ui requests run on the Unity main thread. The handler dispatches only to registered IUiAdapter implementations. Discover available adapters first:

    {"type":"ui","action":"discover","requestId":"1"}

The initial adapter is configurationManager, verified against the live Configuration Manager 19.1 instance (GUID com.bepis.bepinex.configurationmanager). Unsupported or unloaded plugin versions fail closed. It does not accept arbitrary reflection names or execute user-supplied code.

Common request fields: type="ui", adapter="configurationManager", action, optional requestId, offset (default 0), limit (default 50, range 1..200). Specific actions:

| Action | Additional fields | Semantics |
|---|---|---|
| state | None | Read actual window visibility, search text, three filters, debug flag, collapse default, and group count |
| open / close | None | Use the native DisplayingWindow property |
| scrollState / setScroll | number (vertical pixel position for mutation) | Exact reviewed Configuration Manager 19.1 ABI; actual native scroll position, conservative max and measured group count. Poll scrollState until settled=true and layout fully measured; renderedGroupIds come from native DrawSinglePlugin calls during Repaint. Mutation requires open window, settled layout and no active shortcut capture. No physical wheel/drag/resize claim. |
| windowGeometry / moveWindow | vector [x,y] (for mutation, top-left screen pixel position) | Exact reviewed Configuration Manager 19.1 ABI. Returns position, size, screen, moved, fullscreen, settled, repaintFrame and independent guiOrigin inside native SettingsWindow Repaint. Poll windowGeometry until settled; movement requires current observed rect, matching screen/moved state, recent Repaint and no observed hot control or active shortcut capture. Bounded on-screen position only, preserving size. Native close/open recenters and resets fullscreen. No physical drag or resize claim. |
| search | search (0..256 characters) | Invoke the native SearchString setter; empty clears search |
| filter | filter=normal/shortcuts/advanced, value=boolean | Change native filter and rebuild the filtered list; disabled while searching |
| debug | value=boolean | Change native debug flag and rebuild settings list |
| collapseAll | value=boolean | Set native collapse default and all currently filtered group states |
| groups | optional exact guid, offset, limit | Compact page of currently filtered plugin groups and effective collapse state |
| collapse | exact guid, value=boolean | Set native group Collapsed property; disabled while searching |
| settings | exact guid, offset, limit | Page of category/name/type/booleanWritable metadata for expanded group |
| getBoolean | exact guid, category, name | Read native boolean value |
| setBoolean | exact guid, category, name, value=boolean | Native setting Set followed by Get readback |
| resetBoolean | exact guid, category, name | Use native default value and Set followed by Get readback |

Example:

    {"type":"ui","adapter":"configurationManager","action":"open"}
    {"type":"ui","adapter":"configurationManager","action":"search","search":"FPS Counter"}
    {"type":"ui","adapter":"configurationManager","action":"settings","guid":"MarC0.FPSCounter"}
    {"type":"ui","adapter":"configurationManager","action":"getBoolean","guid":"MarC0.FPSCounter","category":"General","name":"Enable"}

Success envelope: type="success", command="ui", action, optional requestId and adapter, data. Error envelope: type="error", command="ui", action, optional requestId and adapter, code, message. List actions return data.total, data.offset, optional data.nextOffset, and data.items. Null fields are omitted. Group identifiers are exact plugin GUIDs; setting names/categories are exact UI strings and must resolve uniquely.

The window must be open and the group effectively expanded for setting actions. Boolean writes reject read-only or custom-drawn controls. The adapter does not provide arbitrary configuration string reads/writes, custom drawers, keybind editing, color pickers, scrolling, or unsupported plugin windows. Typed ordinary numeric and enum fields are described in the revision 8 extension below. Settings changes can persist through the plugin's native config behavior; clients should restore temporary test values. Keep the existing server bound to loopback unless a separately reviewed authentication and authorization design is implemented.

Runtime E2E: tests/configuration_manager_ui.py takes the path of MarC0.FPSCounter.cfg, reads actual values before changes, checks the independent persisted config readback, and restores the original value/window/filter/debug state and group collapse states. Successful assertions cover the tested native controls only, not all settings of all discovered groups.


### Typed Configuration Manager shortcut, flags and filename tag (revision 27)

Settings discovery additionally returns shortcutWritable, flagsWritable and stringWritable. All typed actions require the exact visible guid/category/name and the ordinary native setting; reject read-only/custom drawers. getShortcut returns value/defaultValue with mainKey, modifiers, serialized and display, plus capturing/captureActive. setShortcut accepts option="F11 + LeftShift + LeftControl" (ordinary named keyboard key, up to four distinct Shift/Control/Alt modifiers); clearShortcut uses native Empty; resetShortcut restores native default when available. No physical input. Mutation while native capture active is rejected.

getFlags returns value (native named string), mask, defaultValue and options (name/mask). setFlags accepts comma-separated exact names in option; use the named zero option alone to clear. resetFlags restores default. Scope: ordinary nonnegative Int32 flags enums, no undefined or numeric names. getString/setString/resetString are intentionally restricted to com.bepis.bepinex.screenshotmanager, General, Filename prefix. option is an empty or at most 64-character ASCII filename tag (letters, digits, hyphen, underscore); other strings, unsafe existing text and custom drawers are rejected. All writes invoke native Set and verify native Get. Positive independent persisted readback fixtures: FPS Counter and Screenshot Manager; no screenshot taken.

### Typed Configuration Manager scalar controls (revision 8)

The ordinary scalar path supports Int32, Single, Double and non-flags named enums (excluding KeyCode). Setting discovery includes scalarWritable. getScalar returns the native value, defaultValue, kind (number or enum), optional min/max and options. setScalar uses number for numeric values or option for an exact enum member name. resetScalar uses the native default. Do not send both. The adapter rejects nonfinite numbers, fractional or overflowing Int32 values, overflow of Single, invalid enum names, native range/list violations, read-only settings and custom drawers. Standard TOML text converters are not invoked by the typed path. Only native Set/Get are used; a persisted setting may still require a game restart for its downstream effect.

    {"type":"ui","adapter":"configurationManager","action":"getScalar","guid":"MarC0.FPSCounter","category":"Interface","name":"Screen position"}
    {"type":"ui","adapter":"configurationManager","action":"setScalar","guid":"MarC0.FPSCounter","category":"Interface","name":"Screen position","option":"UpperLeft"}
    {"type":"ui","adapter":"configurationManager","action":"resetScalar","guid":"MarC0.FPSCounter","category":"Interface","name":"Screen position"}

    {"type":"ui","adapter":"configurationManager","action":"setScalar","guid":"StudioWindowResize","category":"Expand","name":"Amount of height expansion","number":0.4}

Runtime evidence covers TextAnchor, Single and Int32 fixtures, including invalid input and independent on-disk config readback. Double is implemented but not individually E2E-verified. See tests/configuration_manager_scalar.py.

### Timeline adapter (version 1.6)

Discover with ui/discover. adapter="timeline" is registered for the exact live Timeline plugin GUID com.joan6694.illusionplugins.timeline. Version and initialized native canvas are checked before execution. All operations use the Unity main thread. The public Timeline visibility and transport APIs are preferred; version-checked fixed reflection calls native input callbacks and track/keyframe operations. Track IDs are native session-local hash identifiers; do not cache across scene loads or process restarts.

| Action | Extra fields | Semantics |
|---|---|---|
| state | None | Window visibility, playing, cursor time, duration, FPS, block length, divisions, zoom, help, track and selection counts, keyframe editor state |
| open / close | None | Native InterfaceVisible |
| toolbarState / setToolbarVisible | value (boolean for mutation) | Exact reviewed Timeline/KKAPI toolbar right-click subject; paused, active and settled toolbar required for mutation. Read back canvas immediately; poll toolbarState until settled=true to verify native icon. Empty paused scene verified. |
| play / pause / stop | None | Native transport; play is idempotent instead of toggling |
| seek | number (seconds) | Native seek, 0 through duration |
| previousFrame / nextFrame | None | Native frame stepping |
| setDuration | number (seconds, 0.1..3600) | Native duration input callback |
| setFrameRate | number (integer 1..240) | Native FPS input callback |
| setBlockLength | number (0.01..3600 seconds) | Native block length input callback |
| setDivisions | number (integer 1..128) | Native grid divisions input callback |
| zoomIn / zoomOut | None | Native zoom buttons |
| help | value=boolean | Native help toggle |
| tracks | offset, limit | Paginated native track metadata |
| addCameraFovTrack | None | Add one built-in global Camera FOV track, reject duplicate |
| selectTrack | trackId | Native single-track selection |
| clearTrackSelection | None | Native selection clear |
| setTrackEnabled | trackId, value=boolean | Update Camera FOV track's native enabled state and view |
| keyframes | trackId, offset, limit | Paginated key times and selection state; Camera FOV values included |
| addKeyframe | trackId, number (seconds) | Capture current native Camera FOV at time, reject duplicate |
| selectKeyframe | trackId, number (exact time) | Native single-key selection and editor open |
| previousKeyframe / nextKeyframe | None | Native single-key navigation |
| clearKeyframeSelection | None | Native selection clear and editor close |
| moveKeyframe | trackId, number (exact source time), destination (seconds) | Native TryMoveKeyframe; reject occupied destination |
| deleteKeyframe | trackId, number (exact time) | Native delete; deleting final key also removes its track |
| removeTrack | trackId | Native Camera FOV track removal |

Read-only discovery and single selection support other native track types, but **At revision 8, track creation, enable changes, key creation/move/delete, and track removal were restricted to Timeline/cameraFOV.** Revision 9 expands this to verified ordinary root transform tracks below. Arbitrary keyframe object values are not serialized. All actions except state/open/close require an open Timeline window. Editing and stepping require paused playback. The adapter limits duration/block combinations to 2000 grid blocks to prevent excessive allocations and validates finite numeric input. Delete refuses when LeftAlt is held because the native deletion routine can otherwise ripple-shift subsequent keys. Clients must not assume support for every plugin's track model or every UI control; trim, clipboard, curve editors, file operations, search, group operations and other types remain to be mapped. Deleting the last key removes its track by native behavior; the edge case was verified in revision 9.

Example native track workflow in a disposable scene:

    {"type":"ui","adapter":"timeline","action":"open"}
    {"type":"ui","adapter":"timeline","action":"addCameraFovTrack"}
    {"type":"ui","adapter":"timeline","action":"tracks"}

Use trackId from the runtime response. Set Studio camera FOV with the existing camera/setview command; then addKeyframe captures its current value. Seek changes the actual Studio camera according to Timeline interpolation.

Runtime verification: tests/timeline_ui.py uses an empty disposable Studio scene, two FOV keys (30 at 0s, 50 at 2s), independent camera/getview readback (40 at 1s), transport, grid inputs, help, zoom, selection, enable/disable, move/collision rejection, delete, and restoration. Zoom in/out changes zoom multiplicatively; after both operations the session-only zoom was 0.997499943 rather than the original 1.0. The disposable process is closed. This is not a claim of complete Timeline UI coverage.


### Timeline root object transforms and keyframe editor (revision 9)

The native Timeline adapter additionally supports ordinary item and folder root guide transforms. Select the exact live Studio object ID first, wait for state.selectedObjectId to match, then add the desired model. Selection is explicit and may change the native Studio selection. The adapter rejects unavailable tree nodes and mismatched guide selection instead of silently creating a track for another object.

    {"type":"ui","adapter":"timeline","action":"selectObject","objectId":0}
    {"type":"ui","adapter":"timeline","action":"addObjectTransformTrack","objectId":0,"option":"position"}

Allowed options are position, rotation, scale. Tracks expose objectId and writable metadata. Position and scale keyframe values are three-element arrays; rotation values are native quaternion arrays [x,y,z,w], not Euler angles. Built-in Camera FOV values remain numbers. Existing addKeyframe, removeTrack, setTrackEnabled, moveKeyframe and deleteKeyframe now accept supported live root guide tracks; bone/child guides, character-specific models and third-party tracks remain read-only/unverified. Verified fixtures are stock Cube (General) and an ordinary folder. Last-key deletion removing its track is now E2E-verified on both root position tracks and Camera FOV.

The keyframe editor exposes the selected native curve and normalized samples (0, 0.25, 0.5, 0.75, 1):

| Action | Extra fields | Semantics |
|---|---|---|
| keyframeEditorState | None | Read one selected key, value, curve points/tangents and samples |
| useCurrentKeyframeValue | None | Native UseCurrentValue, capture real model value |
| useCurrentKeyframeTime | None | Native UseCurrentTime; reject occupied destination |
| applyCurvePreset | option=line/top/bottom/hermite/stairs | Native preset |
| copyCurve / pasteCurve | None | Native session curve clipboard |
| invertCurve | None | Native inverse curve |

Exactly one live selected keyframe with its editor open is required. Mutations require a paused timeline and a supported writable model. Infinite step tangents are serialized as strings rather than nonfinite JSON numbers. The five presets, copy/paste, invert, current value/time, collision rejection and actual camera interpolation are verified with the Camera FOV fixture. The code permits supported root transform models, but the new editor operations have not each been separately tested on those models. Individual curve point manipulation, multi-keyframe clipboard/selection and other controls remain pending.

### QuickAccessBox adapter (version 3.4.1)

modGroupingState accepts guid (exact nonempty mod GUID), itemKey from current results and category=favorite/hidden. The returned catalogKeys and memberKeys are bounded to 200 exact IDs, including stale stored IDs, with hasEntry, staleCount and a SHA-256 state token. setModGrouping additionally requires value=true/false and option=the latest token. The native AddMod adds all current catalog IDs and preserves stale IDs; native RemoveMod removes the complete acknowledged GUID entry, including stale IDs. Re-read state after any membership/catalog change. Empty stock GUID, stale token, ambiguous catalog and out-of-scope groups are rejected. Use All filter when inspecting or restoring members. No asset loading/spawning.

renderedRowState accepts itemKey from current results and requires the exact row in the settled native rendered range. Returns actual row labels, selected/interactable, background RGBA, thumbnailPresent/thumbnailVisible, thumbnailSize when a native sprite exists and iconRectSize. navigateRow uses itemKey for the exact selected row and option=up/down; follows Unity Selectable native directional resolution only to the adjacent currently rendered row. It rejects stale selection, boundary or out-of-range targets. Use scroll and selectVisible to reach other virtualized ranges; thumbnail generation and cross-range navigation are not implemented by these actions.

toolbarState reads the exact owned KKAPI 1.48.1 toolbar button, toggle value, native canvas/window state, visibility/interactability and RGBA icon color. setToolbarOpen accepts boolean value and invokes the native left-click subject only when state differs; requires the actual active/interactable button and verifies all native readbacks. addMenuState reads QuickSearchBoxBtn in the native Add menu. setAddMenuOpen accepts boolean value and invokes that actual visible/interactable Button callback; select the Add tab using nativeWorkspace.setTab first. Both actions work while QuickAccessBox is closed.

windowGeometry requires an open QuickAccessBox window and returns pivot=[x,y] in overlay screen pixels, sizeDelta and scale in native rect units, bounds=[minX,minY,maxX,maxY] in screen pixels, and screen=[width,height]. moveWindow uses vector=[x,y] for the absolute pivot, not a delta. It operates on the exact idle native draggable RectTransform, rejects proposed off-screen bounds and verifies position/unchanged size. No resize guarantee or pointer simulation. windowPersistenceState (exact reviewed QuickAccessBox 3.4.1 MVID) independently reads the native RectTransform offsetMin, savedOffset from the native General/Initial window position ConfigEntry, sizeDelta, pivot, bounds and screen. Rev112 verified clean native exit and a fresh process restores the saved position; persistence requires the native startup bounds guard and unchanged display geometry.

printItemInfo requires an itemKey from the current results and an open native context menu for that exact item. It invokes the unique visible native Print item info Button callback, observes the exact synchronous native BepInEx Message event, and returns itemKey, description (native text, at most 4096 characters) and logged=true. It does not spawn an item, generate a substitute log, or collect unrelated messages. Closed, stale and mismatched selections are rejected.

adapter="quickAccessBox" targets the exact live KK_QuickAccessBox instance, with version/type/readiness guards. The existing native window, input and virtual list are used; no duplicated search index or simulated input.

| Action | Extra fields | Semantics |
|---|---|---|
| state | None | Window visibility, search/filter, result count, focused search, selected row and context menu state |
| open / close | None | Native ShowBox property |
| search | search (0..128 chars) | Native SearchString; supports the plugin's negative terms |
| filter | filter=Filtered/Favorites/Hidden/All | Native dropdown |
| results | offset, limit | Page from actual filtered virtual list |
| focusSearch | None | Native input focus |
| selectFirstVisible | None | Native first rendered row selection; retry after list_not_ready |
| openContext / closeContext | itemKey for open | Native context menu |
| searchCategory | itemKey | Native category search term |
| searchMod | itemKey | Native mod GUID search; stock item rejected, positive mod fixture unverified |
| setFavorite / setHidden | itemKey, value=boolean | Native per-item grouping add/remove, potentially persisted |
| spawn | itemKey | Native ordinary stock non-SFX item spawn at root |
| spawnChild / spawnSibling | itemKey, objectId | Native parent/same-level spawn; exact single selected object ID required |

Results expose itemKey, display name, group/category, groupNo/categoryNo/slot, stock/sfx and favorite/hidden flags. itemKey must uniquely match a current result for item actions; stale or filtered-out results are rejected. For the two parenting modes, the client must explicitly select the expected object first (e.g., Timeline selectObject for supported items/folders). Native selection behavior is not overridden. Spawn returns objectId and, when applicable, parentId; actual scene type/parent is checked. Root/child/sibling spawning is only verified with Cube (General), not all stock items. Modded and SFX spawning are intentionally rejected. Mod-wide favorite/hide, mod search positive fixture, keyboard navigation beyond first rendered row, geometry/scroll, thumbnails and other operations remain open. Tests preserve and restore the five related cache/config file states after the disposable process closes.

Example:

    {"type":"ui","adapter":"quickAccessBox","action":"open"}
    {"type":"ui","adapter":"quickAccessBox","action":"search","search":"cube"}
    {"type":"ui","adapter":"quickAccessBox","action":"results","limit":10}

Use itemKey from the actual result, not a guessed key.

### Native deletion selection lifecycle

The existing delete command now deselects live selected nodes belonging to the deleted subtree before calling the native single-node DeleteNode overload. That overload does not clear hashSelectNode, which otherwise leaves destroyed UI node references. Deletion checks native eligibility and confirms absence from the live scene. The fix is verified by sequential Cube deletion/folder selection and deletion of a selected child within a parent fixture. It does not claim to repair all externally corrupted selection state; Timeline selectObject fails closed if unavailable nodes are detected.


### Material Editor Studio adapter (revision 10, version 4.1)

adapter="materialEditor" targets com.deathweasel.bepinex.materialeditor.studio, exact native MEStudio type/version 4.1. Uses the live UI virtual list, native renderer/material selection toggles, row callbacks and the native SceneController. All UI commands execute on the Unity main thread. Currently supports ordinary OCIItem objects without projectors; character/item type dropdowns and projector-specific controls are not supported.

Open with an explicit objectId; all other actions except state/close require the same currently open live objectId. Window selection is explicit and changes native Studio selection. Stale object IDs, destroyed nodes and ambiguous native material/renderer names are rejected. This prevents mutating a material belonging to another item.

| Action | Extra fields | Semantics |
|---|---|---|
| state | None | Window state, current objectId, search, list/rename visibility, row count |
| open / close | objectId for open | Native Studio selection and MEStudio.UpdateUI / visibility |
| search | objectId, search | Native filter; comma separated, wildcard, underscore-prefixed property search, hash-prefixed category search |
| focusSearch | objectId | Focus native search input |
| showLists | objectId, value=boolean | Native renderer/material list panel toggle |
| renderers / materials | objectId, offset, limit | Native visible list entries and selection toggles |
| filterRenderers / filterMaterials | objectId, search | Actual list filter input |
| selectRenderer / selectMaterial | objectId, name, value | Exact visible native selection entry |
| scrollState / scroll | objectId, category=main/renderers/materials/rename, number for scroll | Native normalized position 0=bottom, 1=top; main also returns firstRow/renderedCount after UI frame |
| rows | objectId, offset, limit | Paginated actual native rows with kind, name, target, value/original, writable and float slider bounds |
| readProperty / setProperty / resetProperty | exact row identity, typed value for set | Native row callback; live Unity property and SceneController record readback |
| shaderOptions | objectId, search optional, offset, limit | Native loaded shader registry and declared non-hidden keyword count |
| readShader / setShader / resetShader | exact Shader row identity, shader for set | Read Unity shader/record, change or restore native shader |
| readTexture / importTexturePng / resetTexture | exact TextureProperty row identity, pngBase64 for import | Read actual texture ID/dimensions and saved override; bounded static PNG import; native persisted reset |
| clipboardState | objectId | Native clipboard empty flag and per-type counts |
| copyEdits / pasteEdits | exact Material row identity | Native edit clipboard; paste uses native behavior and may apply all stored edits |
| duplicateMaterial / removeMaterialCopy | exact Material row identity | Native .MECopy creation/removal and SceneController copy record readback |
| openRename | exact Material row identity | Open native rename panel for an original material |
| renameState / renameRenderers | objectId, optional pagination for renderers | Current native rename panel / visible renderer entries |
| renameSelectRenderer | objectId, name, value | Actual renderer selection toggle |
| renameText | objectId, search | Set distinct new name (1..64 ASCII letters/digits/underscore/dash) |
| renameApply | objectId, material, renderer | Apply rename with exactly one matching selected renderer |
| closeRename | objectId | Close native rename panel |

For actions using an exact row identity, send objectId, row, option=kind, name, material and/or renderer copied from current rows. Missing optional fields may be omitted. TextureOffsetScale additionally requires category=Offset or Scale. Never cache row indices across a filter, object, shader, material selection or scene change.

    {"type":"ui","adapter":"materialEditor","action":"open","objectId":0}
    {"type":"ui","adapter":"materialEditor","action":"rows","objectId":0,"limit":20}

Example only: use the actual row identity returned by discovery.

    {"type":"ui","adapter":"materialEditor","action":"setProperty","objectId":0,"row":35,"option":"FloatProperty","name":"alpha","material":"m_koi_stu_kihon01_02","number":0.37}

setProperty types: RendererEnabled/RendererReceiveShadows/KeywordProperty use value boolean; RendererShadowCastingMode integer 0..3; ShaderRenderQueue integer 0..5000; FloatProperty uses finite number within native slider bounds and -10000..10000; ColorProperty uses vector RGBA (four components, 0..1); TextureOffsetScale uses vector with two components within -100..100. The shader and texture rows use their specialized actions. Values, original and saved fields are independently read from actual Unity properties and plugin records. saved may be omitted if no override; overridden indicates whether a record exists. Renderer records are native string values ("0"/"1" or integer string). No claim of actual scene-file serialization until a save/reload test is added.

Shader changes are limited to exact loaded registry names; an active render-queue override must be explicitly reset first because the native setter would discard it. Native shader switching may apply shader defaults and change textures/render queue. Reset restores the original shader identity, not a full snapshot of all shader-dependent values. Keyword code is implemented but no positive fixture exists in the inspected installed registry; do not mark it PASS. Shader options keyword counts are XML metadata hints, not proof of live shader support.

PNG import takes a base64 string, validates signature/header/chunk bounds, rejects APNG, requires decoded size <=2 MiB and each dimension 1..2048, pre-decodes in Unity before native SceneController.SetMaterialTexture. No arbitrary filesystem path API. readTexture returns live and saved texture instanceId/width/height; IDs are process-local. resetTexture removes the saved override and returns reloadRequired=true if one existed; native MaterialEditor requires save/reload to restore the original asset. This reload restoration is not yet runtime-verified. The disposable fixture is removed instead. PNG import and reset record removal were verified on ColorMask.

Material Editor character scope (KK): openCharacter(objectId) requires exactly one selected OCIChar; characterState(objectId) observes current native scope and search. characterScopes(objectId,offset,limit) discovers the exact live dropdown options and itemKey; selectCharacterScope(objectId,row,name,itemKey) invokes native dropdown and verifies target reference, kind and slot. characterRows/characterRenderers(objectId,itemKey,offset,limit) enumerate the active scoped data; characterSearch(objectId,itemKey,search) verifies native search without changing target identity. Re-discover after selection/scope changes. Character, Clothing and Hair discovery/readback/search verified on both stock fixtures; Accessory absent, unverified. Character material property mutations and persistence are not implemented by these actions; item operations remain separate.

Material clipboard and duplicate/remove use native row callbacks. Float/color copy/paste and .MECopy creation/removal with inherited overrides were verified on two stock Cubes. Other clipboard types are unverified. Native rename panel requires exact selected renderer and unique name; copied material names and multi-renderer rename are intentionally restricted. A stock material was renamed to KKSocketFixtureMaterial and back, including removal of the saved rename record. Main scroll position and actual virtualized range (54 rows, 15 cached visible entries) are verified; individual side-panel scroll actions are implemented but unverified. Discovery/state use native count instead of rebuilding all row metadata; no measured latency/token claim.

Tests: tests/material_editor_ui.py and tests/material_editor_clipboard.py. Run via scripts/Invoke-UiRegression.ps1 against an empty disposable KK Studio scene. Do not run mutations on a user's active scene.


## Revision 11: Native filtering, root constraints and isolated scene fixtures

All requests use the existing UI command envelope, adapter discovery and Unity main-thread dispatch. New actions are version-specific; discovery does not promise full plugin coverage.

### Timeline 1.6 filtering

- filterState: current native search/All state and visible counts.
- setSearch: search string, max 64 characters, at most four OR clauses, three AND terms per clause, two asterisks and four question marks; native search callbacks perform filtering. Empty clears the filter.
- setAll: boolean value.
- visibleModels, visibleTracks, headers: paginated active native rows; owner/model or track identity and labels; header kind/expansion state. Model support flags do not grant arbitrary model mutation. Header expansion is read-only in this revision.

### QuickAccessBox 3.4.1 virtual list

- scrollState: normalized position, total, dirty flag, first row, rendered count and first/last rendered keys.
- scroll: number in [0,1], where 1 is top and 0 is bottom. Read scrollState after layout has settled; a dirty list is not ready for row selection.
- selectVisible: exact itemKey of a currently rendered result. Offscreen results are rejected.
- searchMod: positive GUID search verified with a normal chair item; result metadata includes modGuid when present. Modded and SFX spawning are not supported.

### NodesConstraints 1.7

Adapter nodesConstraints exposes state, open, close, search, constraints, addRootConstraint, select, setEnabled, remove, readRoot. The native list is filtered by endpoint names or alias and paginated with offset/limit. Rows include absolute native row, parentId, objectId (child), name (alias), enabled/selected flags, channels and offsets.

Create a constraint between two independent ordinary item/folder root guides:

    {"type":"ui","adapter":"nodesConstraints","action":"addRootConstraint","parentId":0,"objectId":1,"option":"position","name":"Fixture","vector":[1,0,0]}

The option is position, rotation, scale or all. The optional three-component vector specifies the selected channel's offset; all uses native default offsets. Scale requires both guides to permit physical scaling, positive native baselines and positive scale factors. Alias is bounded to 64 characters. Existing constraints touching either hierarchy, duplicate/reversed endpoints, nested endpoints, unsupported types and invalid vectors are rejected. For select, setEnabled and remove, supply the current row, parentId, objectId and exact name from a fresh visible row; setEnabled also requires a boolean value. readRoot takes objectId and returns actual Unity position, Euler rotation, local scale, local position/rotation and scaleEnabled. A folder's logical ChangeAmount scale is not evidence of physical scale.

### Scene fixture (test-only, KK)

Adapter sceneFixture is disabled unless the process is explicitly started with KKSTUDIOSOCKET_FIXTURE_DIR pointing to a dedicated existing directory. It permits state, save and load for exactly one stock Cube (General), group/category/slot 0/0/1. Save requires objectId and returns a generated slot, SHA-256 and file length; load requires objectId and option equal to that process's saved slot. Only generated unchanged files are loadable; no arbitrary client path, no overwrite and at most eight slots per process. The runner enables this only in its disposable Studio process. This is not a production scene-management API. Native save/reload verified Material Editor float, RGBA and texture overrides; texture reset restored the original asset after reload. Other serialization types remain pending.

## Revision 12: Native draft editor and individual curve points

NodesConstraints additional actions: draftState reads the actual displayed draft. prepareRootDraft takes parentId, objectId (child), option (position/rotation/scale/all), name. setDraftOffset takes exact draft endpoints, channel option and vector of three finite values. setDraftAlias takes exact endpoints, current name and new alias in search. addDraft takes exact endpoints and current draft name. updateSelectedDraft requires current selected row/parentId/objectId/name, disabled constraint, unchanged endpoints/channels and basic advanced defaults. moveSelected takes current selected row identity plus option up/down, limited to independent roots. Read fresh identities after changes. Only position-specific draft mutation and independent ordering have positive fixtures; other channel draft mutations are not yet individually verified.

Timeline headers include active row. setHeaderExpanded takes row, name, category owner and boolean value; group mutation is not yet supported. Curve point actions require paused Timeline, exactly one supported selected key, trackId and number (keyframe time). addCurvePoint uses vector [normalized time, value]. selectCurvePoint and removeCurvePoint take row and destination (exact normalized point time). setCurvePoint additionally takes option time/value/inTangent/outTangent and vector [new scalar]; tangent scalar is angle in degrees, bounded +/-89. Point selection required for mutation; endpoint time/value/removal protected, interior time .001.. .999, value 0..1, max 128 points. Editor state includes selectedPoint. Camera FOV positive fixture verified; root-specific fixtures pending.

Extended material persistence verified on stock Cube through private sceneFixture: renderer enabled, receive shadows, shadow casting mode, render queue, texture offset/scale and shader identity survive native save/reload and reset/reload. Other object types and material copy/rename/keyword serialization pending.

## Revision 13: Advanced constraints, multi-key curves, native scene controls

### NodesConstraints 1.7 position advanced controls

- advancedState: read position mirror/factor/damping/axis flags for the current draft, or for the exact native row (row, parentId, objectId, name).
- setPositionAdvanced: exact current draft parentId, objectId, name and option mirror (boolean value), factor (number 0..4), damping (number 0..30), or axes (vector of three 0/1 values). Only position channel supported for these advanced edits. Native full AddConstraint overload retains those attributes. Unmapped advanced features still rejected.
- Rotation and scale basic draft offset and disabled same-channel updates now have positive runtime fixtures. Position advanced creation and driver semantics verified; rotation/scale advanced settings and active update pending.
- sceneFixture accepts either a single stock cube (objectId), or exactly two independent stock cubes (parentId plus objectId); generated slots retain expected object count. Max twelve private snapshots per regression process. Disabled and enabled advanced position constraint persistence verified. No user scene browser or arbitrary client path.

### Timeline 1.6

- setSpeed: number .1..4, paused Timeline, native speed input callback; state includes actual Time.timeScale. This changes Unity global time scale.
- selectKeyframes: current supported trackId, vector of 1..32 unique exact native key times.
- selectedKeyframes: compact current native selection, trackId/time, writable and curve samples.
- applySelectedCurvePreset: paused Timeline, at least two selected keys on same supported track, exact trackId and vector of ordered selected key times, option line/top/bottom/hermite/stairs. Native batch preset. Camera FOV positive tests cover line/top/bottom; other presets and cross-track/multi-point fixtures pending.

### Item Layer Edit 1.1.3.1

Adapter itemLayerEdit: state, readItem, select, setLayer, toggleLayer. Exact independent item objectId, single selected item and homogeneous active descendant layer 10 or 11. setLayer takes number 10 or 11. Native hotkey method is invoked directly, not the keyboard. Read actual root layer, baseline record and active descendant counts. Mixed layers and multiple selection not supported.

Item Layer Edit shortcut configuration: use itemLayerEdit action shortcut for independent readback of its native ChangeLayer ConfigEntry (mainKey, modifiers, serialized, display). Edit through configurationManager getShortcut/setShortcut/clearShortcut/resetShortcut with guid=keelhauled.itemlayeredit, category=General, name="Change layer". Requires the exact visible setting and native capture inactive for mutation. Rev104 verifies native plugin getter, Configuration Manager and persisted file agree, including original restoration. No physical hotkey activation claim.

### StudioSceneSettings 1.3.2

Adapter studioSceneSettings: state, read, set, reset, resetAll. Use exact name MapMasking (boolean value), NearClipPlane, FarClipPlane, ShadowDistance (number within current native slider bounds). Reads actual native SceneEffects controls and Unity camera/quality state. Clip planes must remain ordered. Reset uses native initial value and safe clip-plane order. Category expansion/visibility gestures remain separate from these control actions.

Material Editor clone and rename persistence now verified with two independent stock cube fixtures and original-name restoration. Other serialization types and multi-renderer rename pending.

## Revision 14: Legacy renderer, gesture, frame-mask, group and advanced channel adapters

### RendererEditor 1.6.0

Adapter rendererEditor: state/open/close, setFilter (search), setFilterFlag (option includeMaterials/includeShaders/onlyActive/onlyDirty, boolean value), targets (pagination), selectTarget/clearSelection/readTarget/setTarget/resetTarget. Open selects exact independent item objectId. Target identity uses visible row, name and itemKey as the current Unity component instance ID string. Mutations require exact single selected renderer, visible independent root and no material overrides on the target. setTarget option enabled/receiveShadows (value), shadowCastingMode/reflectionProbeUsage (native enum number). Native renderer setters and dirty records.

Material operations on exact selected target: materials, setMaterialFilter, selectMaterial, clearMaterialSelection, materialProperties, setMaterialProperty, resetMaterial. Material identity is category (native material index string) plus material (exact current name); refresh after selection because native material instantiation can change name. Property discovery follows native shader registry. setMaterialProperty accepts option RenderQueue, Float, Color, TextureOffset, TextureScale, Boolean, Enum, Vector4; shader field carries exact native property name. Boolean uses value; Enum uses integer number selected from native choices returned by materialProperties; Vector4 uses four bounded components [-100,100]. Native SetBoolean/SetEnum/SetVector4 and readback are used. Float native range enforced, RGBA 0..1, UV components bounded, render queue 0..5000. Material mutations are restricted to a visible stock cube. Boolean and Vector4 have verified native save/load/reset evidence on the stock cube. Enum remains implemented but unverified: six temporarily selected ordinary item shaders exposed no unique supported native enum row. Texture asset selection, projector, multi-target/material, geometry and mixed overrides remain separate.
Appearance controls require the same exact selected target/material identity. materialAppearance reads actual RenderType, original tag if overridden, sorted live shader keywords, native enabled/disabled override sets and materialDirty. setRenderType uses option (1..64 ASCII letters/digits/underscores); resetRenderType restores the native original record without clearing other properties. setKeyword uses shader (exact keyword token) and boolean value; repeated desired state is idempotent. At most eight distinct newly introduced custom keyword names per Studio process to bound Unity 5 global keyword table pressure. resetKeywords restores the native original set without clearing unrelated properties. Native inline RenderType drawer semantics and native EnableKeyword/DisableKeyword/SetMaterialDirty/TryResetMaterial are used. Stock cube add/remove, render tag, scene persistence and reset are verified. Disabling a pre-existing original keyword remains unverified because the tested stock cube had no original keywords. Renderer-only enabled/shadows/cast/probe save/load and reset are verified separately from material overrides.

### StudioAddonLite 1.1.1.1

Adapter studioAddonLite: state, select, move, rotateLocal, rotateWorld, scale, undoGesture, redoGesture. Use exact selected independent stock cube objectId; normalized vector components [-1,1]. Move uses Y or XZ, rotate single axis, scale single axis or equal uniform components, positive result. Calls native CollectOld*, Move/Rotate/Rotate2/Scale and Finish*, no simulated input. State reports native gesture and guide mode, selected IDs, config ratios and manipulation speed. Returns native transform and historyToken. Undo/redo requires exact last gesture token as itemKey, same live guide, exact native history stack top command reference and expected current transform. No arbitrary global undo; no cross-object or continuous drag claims.

### CameraFrameMask 1.1.1.1

Adapter cameraFrameMask state and mask. State reads actual active main-camera component, render cache dimensions, camera instance ID and remaining count. mask requires integer number 1..30, native max(current, requested) semantics. Native render callback decrements remaining count. No separate UI window or pixel-level equivalence assertion.

### Timeline cross-track selection and flat groups

selectKeyframesAcrossTracks takes trackIds (1..32 exact supported current IDs) and vector of same-length exact key times. Duplicate key identity rejected. applySelectedCurvePreset supports either existing trackId or ordered trackIds with matching vector. Actual cross-track Camera FOV/position Top, Bottom and Line fixtures.

groups paginates native root group descriptors (itemKey, name, expanded, direct trackIds, nestedGroups). groupTracks takes unique name and 2..16 supported ungrouped root trackIds. renameGroup takes exact group itemKey/name plus search. setGroupExpanded and setGroupEnabled take boolean value. selectGroupTracks selects all direct native tracks. ungroupTrack takes exact group identity and trackId; native ParentTo(root) auto-prunes empty group. Mutations restricted to flat supported groups; nested/group-order/color/alias workflows pending.

### NodesConstraints reset-original and per-channel smoothing

advancedState reports actual per-channel resetOriginal, connectionTime, disconnectionTime, connectionRemaining and disconnectionRemaining in seconds. setDraftResetOriginal requires exact current parentId, objectId, name, category (position/rotation/scale) and boolean value. A non-default reset flag is scoped to one active channel, default advanced settings and no LookAt. With resetOriginal=false, native disable/remove retains the driven child transform; true restores the native original. Select and disable an exact native constraint before editing its draft and applying updateSelectedDraft.

setDraftSmoothing uses category=position/rotation/scale and vector=[connectionSeconds,disconnectionSeconds], each finite 0..3. It requires one active channel with resetOriginal=true and default advanced settings. The native Add new semantics copy durations after creating the constraint; subsequent native enable/disable starts interpolation. A newly added enabled constraint may therefore snap initially. Read actual native remaining times and guide transform to monitor transitions. Wait until disconnect interpolation finishes before applying a disabled selected update. Set both durations to zero to restore immediate transitions. No-reset plus smoothing, mixed channels and advanced combinations remain guarded.

### NodesConstraints rotation-only LookAt

setDraftLookAt takes exact native draft parentId, objectId, name and boolean value. Enable only for a rotation-only independent root draft with default rotation factor/damping/axis/mirror settings and distinct finite world positions. addDraft invokes native AddConstraint with the lookAt flag. Use setDraftOffset for rotation offset; for existing constraints disable and select the exact native row before editing and updateSelectedDraft. Re-enable explicitly. Mixed channels, advanced rotation combinations and coincident endpoints at activation remain guarded. No custom rotation driver is implemented; the native driver and native guide readback are used.

### NodesConstraints advanced channels

advancedState accepts optional category position/rotation/scale (default position); setChannelAdvanced accepts category and exact draft endpoints/alias, option mirror/factor/damping/axes as in existing setPositionAdvanced. Rotation and position factor 0..4, scale factor 0..2, damping 0..30. Native full AddConstraint and CopyTo retain advanced channel attributes; same-channel disabled updates only. Rotation factor midpoint and scale factor 2 fixtures, mirror/axis/damping. Smoothing, dynamic features, look-at, reset-original flags, complex graphs and advanced rotation/scale persistence remain pending.

Private sceneFixture maximum is fourteen generated slots in the regression process; exact independent stock cube guards retained.

## Revision 15: Native workspace and lighting, masking and multi-item layers

### Native workspace (KK)

Adapter nativeWorkspace: menu, setTab (option add/manipulate/sound/system/none), selection, select, clearSelection, readNode, setExpanded, setVisible, renameFolder, setParent. Native root tab identity is resolved from RootButtonCtrl.ciArray, invokes OnClick only when needed. select/clearSelection accepts 1..32 unique live objectIds; clear requires exact selected set. readNode uses objectId, returns tree name/parent/children/expanded/visibility/selected, actual child row active state, world position and item renderer counts. setVisible is limited to independent stock cube leaf and boolean value; native visibility affects renderer.enabled, not GameObject active. renameFolder accepts ordinary non-mask folder and name 1..80 non-control characters. setExpanded requires a nonempty folder and boolean value. setParent accepts exact stock leaf cube objectId, itemKey ("root" or exact current parent ID string) and optional new ordinary root folder parentId; omitted parentId unparents to root. Native reparent preserves world position in fixture. Other scene object/complex hierarchy operations not yet verified.

### Native lighting (KK)

Adapter nativeLighting: catalog/lights (paginated), create (number exact catalog asset ID), read/state/select (objectId), set/reset (exact selected light, native manipulate panel). select opens native Manipulate tab; state reports native UI slider min/max/current, input text, toggle values, color and live Unity Light plus OILightInfo. set option intensity/range/spotAngle with bounded number from actual visible slider, enabled/shadow/drawTarget with boolean value, color RGBA vector. reset option intensity/range/spotAngle invokes native reset button; native reset values 1, 30, 30. Stock All directional/point/spot positive fixtures, actual spotlight save/reload. Other target modes, custom assets, multi-light manipulation and pixel-level rendering not yet verified.

### Lighting Tweaks 1.1

Adapter lightingTweaks state and lights report actual active Unity Light render mode, shadow properties, native Directional Chara and total count. reapply requires explicit value:true to invoke native TweakLighting on all active lights. Native default shadow quality values and ForcePixel reapplication verified. No separate window.

### Studio Custom Masking 1.2

Adapter studioCustomMasking: state, masks (paginated), read/select by exact registered objectId, create, setAddToSelected, setColliderColor. State includes config entries, actual native line component and candidate parent, camera and CameraControl world positions. create requires value:true acknowledgement because native creation clears UndoRedo history; exact candidate parentId or omit for root. Native mask registry/BoxCollider readback includes actual layer, size, center, transform and parent visibility. Config setAddToSelected takes boolean; setColliderColor takes RGBA 0..1. Native camera physics overlap/exit verified using stock cube, child mask save/reload. Copy/import, overlapping masks and line pixel rendering pending.

### Light Manager 1.0.2.1

Adapter lightManager: state/read/select, applyTarget, setSpeed, clearTarget. Native spot panel, targetText/speedText, tracker component and exact selected identity. applyTarget requires exact selected spot objectId and existing target parentId, only those two selected (use nativeWorkspace select); optional number speed 0..30. setSpeed requires an existing tracker and exact single selected spot, native onEndEdit. clearTarget invokes native Apply on exact single spot. Empty panel and guards verified; live attach, rotation, speed, real detach and tracker save/load remain implemented-unverified or pending. No user character asset used in fixtures.

### Item Layer Edit multi-selection

selectItems/readItems/setLayers/toggleLayers take 2..32 unique current objectIds. Independent stock cubes are supported; Rev111 additionally qualifies exact KK Stone Floor 1 (1/6/656) and Rectangular Table (2/12/58) with reviewed manifest/bundle/file-name identities. Mutations require exact native selected set and homogeneous active layer 10/11 per item. toggleLayers requires common root layer; setLayers requires number 10 or 11 and supports explicit normalization of mixed root layers. Native hotkey action called once, actual descendants/baseline records verified. Other unreviewed item types, nested selection and heterogeneous descendant layers remain guarded.

### Compatibility and private fixtures

Timeline 1.6 guard returns false only when a native compatibility delegate receives a destroyed/null OCILight.objectLight. Other compatibility delegates unchanged. Private sceneFixture supports exact stock cube(s), one native All stock light (asset 0..2), registered root mask or registered mask child under stock cube. Stores shape in addition to count/hash, 18 maximum generated slots. Environment-gated; no arbitrary client file path. No KKS runtime claim.

## Revision 16: GeBo camera history and native scene navigation

### StudioSceneInitialCamera 0.7.0.1

Adapter studioInitialCamera: state, config, setConfig, resetConfig, history, selectInitial, selectPrevious, selectNext. State reads native enabled/effective flags, backup count/indexOffset, ready/pending, optional native camera object ID, actual camera export, saved camera data and current native backup. History is paginated oldest-to-newest with index and native reverse offset; camera data includes pos, rot, distance, fov. Select actions require exact current reverse indexOffset as row and current history count as number. Previous/next follow the native hotkey handler offset transition and native SelectInitialCamera(true); selectInitial uses current backup without replacing save data. Reject stale offsets, boundary and disabled/pending native history. Actual camera import and saved value independently verified. Native fallback for empty history, automatic alternate camera object creation and actual autosave preservation are outside the verified fixture.

Config settings use exact names Enabled, SaveInitialCameraConfig, CreateStudioCameraObjectConfig, PreserveCameraDuringAutosaveConfig; boolean value. Shortcut names SelectInitialCameraShortcut, SelectPreviousInitialCameraShortcut, SelectNextInitialCameraShortcut; option is exact Unity KeyCode name with up to three standard Shift/Ctrl/Alt modifiers separated by +. Native serialized shortcut is returned; modifier order may be normalized. Reject invalid names, duplicate keys and same-plugin conflicts. resetConfig uses actual ConfigEntry default. Native UpdateConfiguration is invoked for derived flags because Enabled itself lacks a native SettingChanged handler in this version. No synthetic key input.

### StudioSceneNavigation 1.0.3.0 and BrowserFolders 4.0.2

Folder responses include depth (0 at native root), parentKey (omitted at root), nextOffset (omitted at the final page), and compact immediate child keys. Navigate parent or root using the exact currentKey as name; no client filesystem path. Parent at root is idempotent. Empty native folders may report page=-1 and pages=0; pageItems returns an empty array for empty or out-of-range native pages, and setPage rejects empty folders with control_disabled. The adapter does not synthesize a native page or index negative rows.

Adapter studioSceneNavigation: state, config, setConfig, resetConfig, openBrowser, closeBrowser, folders, setFolder, scenes, pageItems, setPage, resumeCandidate, navigate. State reports native list count, current index (-1 if unknown), page/pages, actual browserVisible/loaderSceneLoaded/notificationSceneLoaded, thumbnailCount, selectedRow, lastPage, busy and restoreLoaderPage. Busy includes native GeBo navigation/external load flags, KKAPI scene load and actual StudioNotification. Native SystemButtonCtrl.OnClickLoad opens browser, native SceneLoadScene.OnClickClose closes it. Poll state for asynchronous lifecycle; never close/load through another active notification.

Folders requires open browser and reads native BrowserFolders CurrentFolder and ordinary child directory metadata; no arbitrary client path, reparse point or outside default studio scene root. Returns currentKey, atRoot, name and paginated name/itemKey rows. setFolder uses currentKey as name and exact discovered child itemKey (or root/parent); invokes native CurrentFolder setter and refresh. scenes exposes compact native ScenePaths rows (row, page, leaf name, itemKey), paginated; scene keys bind exact normalized path, length and last-write ticks and are stale identity tokens, not content hashes. pageItems exposes actual current page rows, slot, existence and key. setPage requires exact current page as row, list total as destination and zero-based native target page as number.

navigate replaces scene. Requires value:true, closed/unloaded browser, no active load/notification, row=current native scene index and exact target itemKey. option next maps native +1 (index decreases), previous maps -1 (index increases), reload maps 0. If current index unknown, resumeCandidate returns exact native candidate and row; navigate option resume with row=-1 and candidate itemKey invokes native fallback. Current native list member, ordinary same current scene folder and native validity predicate required; rejects invalid target instead of silently skipping. After request, poll until busy false and verify actual scene state. Native fallback path is Studio.LoadSceneCoroutine after browser unload; this avoids racing additive StudioNotification with another navigation. Version-specific Harmony prefix repairs rooted fallback only when existing exact native list entry belongs to current folder; real tracked history remains untouched. No arbitrary client load path or destructive browser delete/import action. Cross-session native tracking persistence was independently verified by the two-process diagnostic: a non-default fixture-01 candidate was saved and reloaded after restart. Invalid-file skip behavior, native notification audio and other browser contexts remain pending.

Config names NotificationSoundsEnabled, TrackLastLoadedSceneEnabled, RestoreLoaderPage (boolean), NavigateNextSceneShortcut, NavigatePrevSceneShortcut, ReloadCurrentSceneShortcut (same strict shortcut syntax); native resetConfig and readback.

### Disposable navigation fixture

sceneFixture publishNavigationFixture (KK test process only) requires two exact distinct generated single-stock-cube slots as option and itemKey. Copies 13 native snapshots to a second runner-created empty unique scene subfolder (environment gated, no client filesystem path); alternating source scene state, ordered timestamps. Each source hash checked, copies verified. Runner removes only its exact generated fixture filenames after Studio closes and checks their hashes against private snapshots; then compares all pre-existing user scene hashes. Full regression includes BepInEx and Unity exception filters; FocusGeBo is a diagnostic subset, not a substitute for full regression.

## Revision 17: Native category controls, scene preview operations and multi-root gestures

### StudioSceneSettings native UI

Additional actions categoryState, openCategory, closeCategory, setCategoryExpanded, setSlider, setInput, clickReset, setToggle. Native category identity resolves the common exact KK_StudioSceneSettings content of all four controls and its sibling header, inside the native System Screen Effects submenu. categoryState returns expanded, active, headerActive/headerSprite, selected/effectsIndex, menuVisible/effectsVisible, layoutHeight and per-control active/interactable flags. openCategory selects System root tab and native submenu then expands if needed. closeCategory closes that submenu; it does not change the root tab. setCategoryExpanded uses boolean value and requires active native header. These actions use native UI callbacks, no synthetic input.

setSlider and setInput use exact scalar name NearClipPlane/FarClipPlane/ShadowDistance and finite number. Native minimum required; slider max applies to setSlider, setInput may reach twice max only if native EnforceSliderMaximum is false. Ordered camera clip interval required. setSlider handles same clamped endpoint after a logical input overflow. clickReset invokes actual native reset button for scalar name, preserving clip interval. setToggle requires name MapMasking and boolean value. UI mutation actions require expanded visible submenu and interactable control. Response is existing native value/UI/independent actual Unity readback. Existing programmatic set/reset/resetAll remain unchanged.

### StudioSceneNavigation preview and confirmed native load/import

Additional actions preview, selectThumbnail, cancelThumbnail, executePreview, previewOperation. Native browser must be open for preview actions; exact native browser list and GeBo ScenePaths must agree. selectThumbnail uses current page absolute row and itemKey from pageItems, requires actual interactable native thumbnail/texture and no previous active preview. preview returns visible, selectedRow, page, exact, interactable, itemKey when exact, textureId/width/height and loadEnabled/importEnabled/cancelEnabled. No scene image bytes. cancelThumbnail requires exact current preview row/key. Page/folder mutation and second selection rejected while preview open.

executePreview requires selected exact row/key, option load or import, value:true, actual preview/button and same ordinary current folder, native validity check. Load replaces scene; import adds scene contents. The native stock button wrapper schedules additive notifications, which can race previous browser operations, so this action cancels/closes the browser using native handlers, waits for its actual unload and idle KKAPI/native state, revalidates the target, and calls the same underlying native Studio.LoadSceneCoroutine or ImportScene. It does not invoke the stock notification wrapper. Response is asynchronous operation state: pending, operation, result, itemKey, loadedObjects. Poll previewOperation and state until not pending and result completed. Native callback operation/count observed; load must match GeBo current path. Native busy includes pending operation and KKAPI ImportInProgress. Loader/post-operation readback waits bounded; underlying native load coroutine is not forcibly interrupted. Errors/timeouts do not trigger blind retries. No arbitrary client file path or delete action. Actual confirmed load/import verified on generated stock scenes, including preservation of existing object and camera on import.

### StudioAddonLite configuration and multi-root gestures

Additional actions config, setRatio/resetRatio, setShortcut/resetShortcut, selectMany, moveMany, rotateLocalMany, rotateWorldMany, scaleMany, undoMany/redoMany. config reports native ratios (name/value/defaultValue/minimum/maximum) MOVE_RATIO/ROTATE_RATIO/SCALE_RATIO and native shortcut entries (name/mode/value/defaultValue, cached for rotation). setRatio uses exact name and number within native acceptable range; resetRatio uses actual default. setShortcut uses exact name and option KeyCode syntax from revision 16; resetShortcut uses native default. Move group KEY_OBJ_MOVE_XZ/KEY_OBJ_MOVE_Y; rotation KEY_OBJ_ROT_X/Y/Z and KEY_OBJ_ROT_X_2/Y_2/Z_2; scale KEY_OBJ_SCALE_ALL/X/Y/Z. Duplicate shortcuts rejected within same native mode, reuse across different modes allowed. Rotation manager caches its dictionary at startup; adapter synchronizes exact existing enum cache entry with typed ConfigEntry. Physical key activation not verified.

selectMany uses objectIds array of 2..32 distinct independent stock leaf cubes; exact native tree and guide selection checked. moveMany, rotateLocalMany, scaleMany take exact selected set and normalized nonzero vector components -1..1 with same axis restrictions as single gestures. rotateWorldMany also requires objectId of selected pivot; actual native Rotate2 moves all selected root positions and rotations around it. Scale must stay positive for every root. Native collect/apply/finish callbacks, except multi-world rotation records native compound MoveRotEqualsCommand because native FinishRotate alone omits position changes. Response includes items with objectId, native pos/rot/scale/worldPosition/localRotation/localScale, canUndo/canRedo and historyToken. undoMany/redoMany require exact selected set and last native command/token and unchanged complete pre/post state. Order of supplied IDs does not matter for same exact set. Native multi-root actual transform and compound undo/redo verified; non-stock, nested guides and continuous physical drag lifecycle are outside verified scope.

## Revision 18: Timeline clipboard, nested hierarchy, appearance and trim

### Native keyframe clipboard

Additional actions keyframeClipboard, copyKeyframes, cutKeyframes, pasteKeyframes, clearKeyframeClipboard. The native copied pair list is read directly (max 32 keys). Response includes total, current itemKey identity token, writable and items with source trackId/time, typed value, curvePoints and quarter evaluation. Token changes when native clipboard manager or actual copied key references/times change. Removed or unsupported parent tracks are nonwritable; no retargeting by hash alone.

copyKeyframes and cutKeyframes require paused Timeline, exact current clipboard itemKey, exact ordered selected trackIds and corresponding vector of times. Supports existing native Camera FOV and live root transform tracks. Cut also requires value:true; native CutKeyframes preserves empty parent tracks. Paste uses itemKey and number equal to current cursor; native relative time offset, including exact duration-end cursor behavior. Reject collisions within .001s, stale parents, out-of-duration keys and left Alt modifier (native ripple behavior). Native paste clones copied keys/curve and selects new keys; returns selectedKeyframes shape. clearKeyframeClipboard requires current itemKey and clears actual native pair list. Clipboard, including copied values, is not persisted across Studio restart by this API.

### Native group hierarchy

groupTree gives paginated preorder rows: kind (group/track), parentKey (root or exact group key), sibling row, depth, name, group itemKey/expanded or trackId/writable. Existing groups action remains root summaries. Read bounds 512 nodes and 16 levels; validates native parent relationships and reference uniqueness. nestTracks requires parent itemKey/name, search for unique new group name and 2..16 exact immediate child trackIds. Native GroupTogether creates child group. Existing renameGroup/setGroupExpanded/selectGroupTracks/setGroupEnabled now accept nested group identity. Recursive select/enable apply to supported descendant leaves. ungroupTrack retains its previous move-to-root semantics for immediate leaf.

reparentGroup requires source itemKey/name/row and option target group key plus search target group name (or option root). reparentTrack requires source parent itemKey/name (or itemKey root), exact trackId/current sibling row and same target option/search. No cycles, no unsupported descendant tracks or depth overflow. moveGroup uses exact group itemKey/name/row and option up/down; moveGroupTrack uses exact current parent key/name and trackId/row. Native MoveUp/MoveDown and ParentTo invoked, actual native order/parent verified. Empty groups pruned by native code; no deletion of track content by group operation. No direct pointer drag, native context menu or arbitrary unsupported group types claim.

### Native track appearance

trackAppearance uses trackId of an actual visible supported track and returns row, displayed name, alias, color RGBA, actual background/grid/textColor. setTrackAlias requires exact trackId/row/current displayed name, search trimmed new alias <=64 chars (empty restores native name). setTrackColor uses exact row identity and vector RGB 0..1; alpha 1, grid native alpha .825. resetTrackColor restores native default white. Clear search and finish manual alias editing first. Fixed native alias/color fields and native UpdateInterpolablesView, actual row label/background/grid readback. Native color picker dialog is not driven. Native extended save/load verified for alias, RGB, nested groups, key times/curves and track binding. Do not assume expand/collapse state is serialized.

### Native trim

Installed Timeline 1.6 r2.26 release ABI includes trim methods not present in pinned GitHub source snapshot. trimState returns availability, hasRange/start/end, selecting/dragging, actual overlayVisible/width and duration. setTrimRange uses vector [start,end], finite ordered within duration, >=.01s. setTrimEdge uses option start/end and number exact cursor time; invokes native edge callback. trimFromSelection requires exact ordered selected trackIds/time vector and uses min/max native selected key times. clearTrimRange invokes native ClearTrimRange. Mutations require paused and no active native trim gesture.

trimPlan observes all native tracks, requires 1..32 enabled supported tracks, <=512 total keys, each track brackets both trim edges, finite valid key times and no near duplicates (<.001s), <=128 curve points per key. Returns itemKey (SHA-256 fingerprint of range/duration/track identity/times/typed values/curve keys), start/end/duration, removed/added counts and per-track trackId/removed/added/resultTimes (absolute times). executeTrim requires value:true, exact current plan itemKey and ordered trackIds from plan, option keepTimes or moveToStart. This intentionally replaces the native RequestTrim confirmation-dialog wrapper with explicit WebSocket confirmation; the underlying native TrimTimeline performs sampling, edge creation, curve adjustment and deletion. moveToStart shifts times and sets duration to end-start. Retained key values/times, track counts, duration and cleared native overlay are verified. No unsupported/disabled models, extrapolated edges, physical drag or direct track-file import/export. Native operation is destructive and not claimed undoable; caller should save before executing. No arbitrary file path.

### Regression fixtures

FocusTimeline runs smoke plus the clipboard/nested/appearance-trim/persistence diagnostic scripts. Full regression includes all four. Native persistence fixture uses two additional generated single-stock-cube snapshots; total fixture slot cap increased from 18 to 20 (test-only environment-gated). Existing SHA/path/shape restrictions unchanged. Independent native scene load confirms three track bindings, group hierarchy, alias/RGB, duration and FOV/position/scale interpolation, plus empty reset after second save/reload.

Native workspace scene initialization (KK runtime verified on disposable stock cube): openInit requires the active native System tab, no native modal, and no load/import in progress; initState reports the exact Studio.CheckScene modal, actual Yes/No interactability, current object count, timeScale, and an opaque per-open token after the exact modal is observed. resolveInit requires itemKey equal to the token and explicit boolean value; value:true also requires the complete current objectIds set and the same object controller identities observed at open. It invokes the actual native confirmation button. This is a destructive scene reset, not a save or undo operation; identical IDs/identities do not establish unchanged property values. Production discovery includes these actions; no fixture environment required. Failed-identity diagnostics are exposed only in a disposable regression process. Native UI static field inventory is generated by scripts/Inspect-NativeUiFields.ps1; it is not an instance count or functional coverage claim.

NativeScene adapter (KK only): state, folders (paged direct children; root sentinel "root"), saveNew (itemKey=root or discovered folder, objectIds=complete current IDs, value:true), openBrowser, closeBrowser, setPage (row=current page, destination=current total, number=target page), pageItems (12 native slots), preview, selectThumbnail/cancelThumbnail (row and exact itemKey), executePreview (option=load/import, row, itemKey, objectIds=current full set, value:true), operation (pending/result/event loadedObjects). saveNew returns generated file basename, folderKey, itemKey, sha256, bytes and objectCount; native serializer stages outside the scene root, under the same-volume studio directory to avoid BrowserFolders save redirection, then atomically moves without replacing any destination. Direct child tested, root unverified. executePreview requires a selection made through this adapter, checks full content hash, actual native texture identity, bounded PNG/version/count header and same object controllers before executing after browser unload. It is destructive for load; import preserves existing objects in the verified stock cube fixture. This is not arbitrary scene validity proof or original Save-button/notification/delete UI parity. BrowserFolders setup in tests is not an execution dependency.

NativeScene delete and notification (KK runtime verified on disposable stock-cube files): selectThumbnail first, openDelete(row,itemKey), poll deleteState until exact:true, then resolveDelete(itemKey=modal token,value:false) to cancel, or resolveDelete(itemKey=modal token,value:true,row=original row,name=original scene itemKey) to delete. The token is bound to the exact active native CheckScene callback owner and instance, preview texture, selected row, path and SHA256. Yes irreversibly deletes the native selected file; No only closes the dialog and can cancel even if file contents changed. Do not use on user files without explicit authorization. External filesystem races are not atomically prevented. GeBo navigation is blocked during StudioCheck. saveNew supports option:"notify" to request the actual native save notification after verified file publication; returns notificationRequested and notificationError independently of the saved file. Poll saveNotificationState for visible/exact/observed/pending. The native timestamp naming and palette behavior of the original Save button remain separate gaps.

NativeSystem (KK): panels returns actual panel rows/names/visibility/interaction and effectsPanel derived from native hierarchy. setPanel(row=current selected,number=target row or -1) selects/closes a native panel. effects/effectState(name) report expanded/visible, live scalar bounds, UI/model/render readback and control availability; setExpanded(name,value), setToggle(name,value), setSlider/setInput(name,option=scalar ID,number), reset(name,option) use the actual mapped native controls. Supported scalar IDs: bloom.intensity/threshold/blur; dof.focalSize/aperture; fog.height/startDistance; ace.blend; aoe.radius. Toggles: bloom/dof/fog/vignette. Numbers must be finite and within the intersection of actual slider and native input-clamp ranges; sliderMin/sliderMax expose raw UI limits. Native ACE/AOE use end-edit events; other supported scalar inputs use value-change events. No arbitrary field or callback names accepted. AOE enable, SelfShadow, LUT/palette and remaining effect controls are not yet implemented. Only the Effect panel transition has been verified.

NativeExit (KK): state observes actual Studio.ExitScene. open(value:true,objectIds=complete current set) requests native quit confirmation from the active System tab under idle native manager conditions. Poll state until exact:true, then resolve(itemKey=modal token,value:false) cancels, or resolve(itemKey=modal token,value:true,objectIds=complete unchanged set) confirms native exit. The exact controller identities are rechecked for Yes. This is an unsaved-scene exit operation; no implicit save or undo. Native process may close before WebSocket acknowledgement; verify process exit and listener closure externally. Tested only in a dedicated runner-owned process, exit code 0. NativeScene, nativeSystem, GeBo navigation and native initialize are blocked by the exit modal; not a general cross-adapter transaction lock.
NativeSystem advanced (KK): effects includes sun, etc and selfShadow (expansion only). Sun toggle maps native SunShafts enabled; Etc scalar IDs ambientShadow, lineColor, lineWidth map independent shader globals and configured reset defaultValue. colorState(name=aoe/fog/sun/etc,option=tint/color/thresholdColor/shaftsColor/ambientColor as appropriate) reads model/render/swatch RGBA, alphaEditable=false. openColor(name,option) opens actual visible native palette and validates exact native delegate; returns token. paletteState reports native visible/canvasOpen/alpha/interactable/outsideVisible/closeEnabled/owned and token only for adapter-owned palette. setColor(name,option,itemKey=token,vector=[r,g,b]) accepts exactly three finite RGB channels [0,1], retains model alpha, uses native SampleColor update and verifies UI/model/render. closeColor(itemKey=token) invokes native reactive visible property and verifies canvas closed/callback cleared. Stale/wrong-owner token rejected. dropdown(name=ace/etc,offset,limit) returns native option rows/IDs, model and loaded texture; setDropdown(name,row=current,number=target) uses native event with catalog/texture verification. casterState reports model/guide/transform/map-dependence; setCaster(objectId=current item guide ID or -1) invokes native selector and verifies model/transform; map-dependent mode unsupported. diagnosticToggles read-only for AOE, selfShadow, faceNormal/faceShadow. Individual System panel transitions verified, not all content; Filter disabled in installed KK.
NativeSound (KK): panels discovers exact native Sound subpanel rows, active/visible/enabled; setPanel(row=current,number=target or -1) uses native button. state(name=bgm/env/outside) reads native model, actual AudioSource and UI indicators/buttons. catalog(name,offset,limit) returns actual node id/itemKey/name and stock asset ID; select(name=bgm/env,row=current,objectId=target,itemKey=exact key) uses actual native node. setExpanded(name,value) invokes the visible native button. setRepeat(name,value) invokes the exact bound native repeat event when API-enabled, even if the physical button is hidden. play/stop/pause(name,row=current) require selected stock audio; pause is functional only for BGM; BGM cannot implicitly interrupt outside playback. Poll state for asynchronous source/indicator readback. BGM Play/Stop/selection/expansion verified; outside expansion verified. ENV panel was previously physically hidden; Rev80 verified API opening through an exact persistent binding. Native BGM repeat/pause and external repeat are verified through existing hidden event bindings in tested KK layout; runtime mutation unverified. Outside audio selection/playback unsupported; no arbitrary file input. NativeConfig (KK): audio returns 6 exact rows master/bgm/gameSE/systemSE/env/voice, toggle, slider, modelEnabled/modelVolume and native effectiveGain, visibility/interactability and bounds. setAudioEnabled(name,row,value) and setAudioVolume(name,row,number) invoke native Toggle/Slider callbacks. Integer volume 0..100 within actual slider bounds; volume while muted rejected. All six rows verified including restoration; no acoustic/mixer-output measurement claim.
Rev79 nativeSound: `state.eventControls.repeat/pause` reports `active`, `interactable`, exact runtime `bound`, and `apiEnabled`; `controls` retains physical UI availability. BGM repeat and pause/resume verified via existing hidden registered events without changing hierarchy. Outside repeat while idle requires no native BGM or manager source; while playing requires current row and exact external itemKey. Native OutsideSoundCtrl.Play(string) discards the manager source return, so the native model/sprite event alone cannot synchronize actual loop. The adapter sets `AudioSource.loop` only on the uniquely identified manager-owned source after native Play or Repeat; rejects ambiguous ownership, unrelated BGM, unknown ABI/patches and stale file identity. This is a compatibility bridge, not proof of the unmodified game's external loop behavior. ENV/outside Pause no-op callbacks remain unsupported. ENV panel was not qualified in Rev79; see Rev80 for verified panel, expansion and idle repeat.
NativeOption (KK): scalars returns cameraX/cameraY/cameraSpeed/size/speed native UI/model and camera runtime readback where applicable. setSlider/setInput(name,number) use actual slider/TMP end-edit with finite native bounds; cameraX/Y intentionally map reversed native rotation fields. choices returns initialPosition/selectedState/autoHide/autoSelect/snap actual row and enabled toggles; setChoice(name,row=current,number=target) uses native toggle and model/exclusive-selection verification. SelectedState mask formula verified under hidden axis; downstream insertion/drag/snap behavior remains separate. guideScale(objectId) reads actual five guide transforms, expected scale from installed native formula and match result; slider/input size changes verified on stock item. Speed UI/model verified, not drag sensitivity.
NativeCameraLight (KK): state reports intensity, x/y controls, actual Unity Light and rotation quaternion, shadow and color. setSlider/setInput(name=intensity/x/y,number), reset(name), setShadow(value) use native control events, verify model/actual runtime. openColor, paletteState, setColor(itemKey=token,vector=[r,g,b]), closeColor(itemKey=token) require exact live LightCalc palette delegate and canvas, preserve alpha, verify UI/model/render. Distinct from nativeLighting selected OCI lights.
NativeConfig palette (KK): colorState(name=background/mob) returns model, swatch, renderer count, render sample and verified match, native alpha support and button state. openColor(name), paletteState, setColor(name,itemKey=token,vector=RGB for background or RGBA for mob), closeColor(itemKey=token) validate exact native ConfigCtrl palette owner/delegate. Background actual camera color verified; mob palette open/close and no-renderer rejection verified, actual map renderer mutation unverified. No writes if no native renderer.
NativeOption nested (KK): sections/setSection(name,value) observe or toggle actual CharaFKColor, ItemFKColor, RouteSystem, Etc header controls; header GameObjects inactive in the tested hierarchy, but their registered native Button.onClick UnityEvents remain callable. setSection invokes the existing event and verifies root activeSelf/activeInHierarchy; state distinguishes enabled (visible UI control), apiEnabled (native event callable), and buttonActive. Rev76 verified collapse/expand for all four sections; apiEnabled does not imply a visible or mouse-clickable header. fkColors returns eight exact color IDs/index/model/swatch/alpha support. openFKColor(name), fkPalette, setFKColor(name,itemKey=token,vector=[r,g,b]), closeFKColor(itemKey=token) validate native closure controller/index or exact item SetColor delegate and live canvas, preserve alpha; settings UI/model/sample verified. fkLine/setFKLine(value) native line preference; actual line behavior separate. fkItemCatalog(search,offset,limit) discovers FK-capable item metadata; fkItemGuides(objectId,offset,limit) reads actual native bone guide normal/material color (renderer verification not exercised). nestedChoices/setNestedChoice(name=routeLimit/startupLoad,row=current,number=target) use actual exclusive toggle rows 0=true/1=false. Startup-load behavior not tested. routeWidth/setRouteSlider/setRouteInput(number) verify actual native slider/TMP input/model and live route VectorLine width = model*16.
NativeRoute (KK): create(value=true,objectIds=exact current scene IDs) invokes native Studio.AddRoute while Add tab active, returns new exact route ID. state(objectId) reads model points, actual point IDs/positions, line width, limit, selection and current Manipulate add-point control availability. addPoint(objectId,row=current point count,value=true) invokes actual native MPRouteCtrl button only for exact single selected route. Native limit admits 11 points and refuses next; unchanged count is native limit behavior, not added point. With limit disabled verified point 12; full route editing/playback remain gaps.

NativeRoute.create inherits the native Studio.AddRoute UndoRedoManager.Clear side effect; no extra undo clearing is performed by the adapter.
NativeRoute editing (KK): editState(objectId) requires sole selected route in Manipulate. setName(objectId,name), setLoop/setVisibleLine(objectId,value), setOrient(objectId,row=current,number=target) invoke actual native TMP/toggle events. Name checks input/model/tree, line checks VectorLine.active. Orientation setting verified independently of actual playback orientation. paletteState/openColor(objectId), setColor(objectId,itemKey=token,vector=[r,g,b]), closeColor(objectId,itemKey=token) validate exact live palette closure and sole route target; preserve alpha and verify actual used vertex colors, not default VectorLine.color.
NativeRoute point (KK): selectPoint(objectId=pointId,parentId=routeId) resolves exact point in parent list and native dicInfo tree registration, selects native tree node. pointState and setPointSpeedSlider/setPointSpeedInput(number), setPointEase(row=current,number=target), setPointConnection(row=current,number=target), setPointLink(value) require exact same IDs and sole selected point in Manipulate; reject while playing. Ease rows expose native enum mapping. Connection readback includes aid and geometry point count; speed/ease/link settings are not full interpolation parity.
NativeRoute playback (KK): playbackList(offset,limit) reads actual visible RouteControl row identity, native playback sprite/indicator, model playing/ended/index, actual childRoot position/rotation. selectRow(objectId,row), setPlaying(objectId,row,value) invoke exact native buttons. playAll/restartAll/stopAll(value=true,objectIds=exact all live route IDs) require native list and live scene route sets match; reject partial/stale selections. Single and global play/stop/restart verified on two non-coincident routes with movement readback. Native MPRouteCtrl.OnValueChangedPlay remains separate unverified callback; completion and timing/orientation variants not yet verified.
NativeAdd (KK): panels/setPanel(row=current,number=target or -1) observe and invoke actual AddButtonCtrl persistent integer binding. Panel IDs discovered from native controller/layout; seven panel rows verified, opening character catalog does not load a card. groups/categories/items/lights/maps support search/offset/limit; categories include group and page, items include group/category/page. Native row IDs from actual button delegates, not label matching. KKUS 1.15.0.1 compatibility recognizes exact patched item closure, captured ItemList and cache membership; inactive cached nodes excluded. Vanilla ItemList path is implemented but not tested on installed KKUS configuration. selectGroup(row=target,name=exact label,number=current) and selectCategory(row=target,name=exact label,number=current,parentId=group) verify native green selection and downstream active list. addItem(row=item ID,name,parentId=group,number=category,value=true,objectIds=exact current scene IDs) and addLight(row=light ID,name,value=true,objectIds=exact scene IDs) invoke actual row buttons and verify model IDs plus renderer/component counts. Native object creation may change root tab; reopen Add for next catalog action.
NativeAdd mapState observes scene model/live Map ID/loading/root/render counts. setMap(row=target,name=exact label,number=current map ID,value=true,objectIds=exact scene IDs) invokes actual MapList row; -1 native clear. Poll mapState until settled. Map change may hide Add panel; reopen explicitly. DirectButtons/addDirect discovery uses exact allowed parameterless persistent Studio Add methods, exact live button instance row/name/option=method and confirmed scene IDs. Native create may clear Undo history or alter selection according to preferences.

NativeAdd media (KK): mediaCatalog(option=background/frame,search,offset,limit) returns native current state and exact rows, none row -1, basename, row selection/green, opaque itemKey based on controller/index/basename/file metadata, enabled. mediaState(option) reads native serialized media name, renderer/RawImage and actual texture dimensions; frame includes cameraEnabled. setMedia(option,row,name,itemKey,number=current row,value=true,objectIds=exact current scene IDs) validates exact current native callback and live file metadata before invoking actual button. Background clear hides renderer but may retain old texture; frame clear releases texture and disables UI camera. No user media automatically loaded during regression.
NativeAdd directButtons/addDirect now discover actual WorkspaceCtrl.buttonFolder/buttonCamera/buttonRoute and exact runtime delegate, not guessed Add panel children. addDirect(row=actual button instance ID,name=exact button name,option=AddFolder/AddCamera/AddRoute,value=true,objectIds=exact scene IDs) creates one exact native object. Native Add methods clear Undo history; no direct AddLight workspace binding identified, use nativeAdd.lights/addLight. Workspace panel must be active.

NativeAdd character browser (KK): characterCatalog(option=male/female,search,offset,limit) returns only visible initialized native rows, display name/basename, exact row and itemKey, selected/bound/enabled, plus state. characterState(option) reads actual selection, sort kind/direction/indicator sprite, delayed flag, thumbnail visible/dimensions and Load/Change binding/interactability. selectCharacter(option,row,name=basename,itemKey,number=current selection) validates live callback/identity and invokes actual row button. previewCharacter(option,row,name=basename,itemKey) invokes the exact native hover callback without changing selection. sortCharacter(option,row=0 name/1 time,number=current sort kind) invokes exact native persistent sort button, clears selection and toggles direction when current kind matches. refreshCharacter(option,number=current selection,value=true) calls the exact native InitCharaList(true); when selected, additionally require row,name=basename,itemKey matching that selection. If number=-1, omit row/name/itemKey. Verifies rebuilt nodes, cleared selection, sort kind 0, hidden preview, disabled Load/Change and unchanged scene identities/tree/guide selection. The current BrowserFolders filter/cache may govern the resulting native catalog; refresh does not promise a disk rescan. Re-discover rows after sort/filter/refresh; never reuse stale tokens. Actual Load/Change is specified in the character actions section below. Test-only generated metadata fixture is environment-gated and not an ordinary production action.

NativeAdd character actions (KK): loadCharacter(option=male/female,row,name=basename,itemKey,number=selected row,value=true,objectIds=exact scene IDs) invokes the actual bound Load button; omission of selectionIds retains the empty tree/guide selection guard and no target ID is allowed. The new selectionIds (0..32 unique live scene IDs) confirms the exact current tree and guide selections when loading a new root character; this extension is runtime-verified for nonempty item selection with both stock fixtures. changeCharacter(same original fields,objectId=exact compatible target) requires the same single character in both selection systems (including StudioOptimizations compatibility). New changeCharacters(same card and confirmation fields,selectionIds=exact tree/guide IDs,targetIds=exact compatible subset of 2..32 unique IDs,no objectId) invokes the native batch Change callback and returns objectIds and characters; target set must match both vanilla and patched selection predicates. This batch action is runtime-verified for homogeneous same-sex selection and mixed item/character selection with both stock fixtures. Guide-only/FK/IK divergent selections remain rejected. Native batch Change is not transactional; an unexpected readback error does not undo native mutations, so re-query actual state. Verifies card basename, concrete native character type, root placement for Load, object identities, unaffected character file/name and scene count; characterObjectState(objectId) returns current name/card, sex, actual root/body presence and renderer counts. Re-discover card row after sort/refresh; poll object state until renderer ready if necessary. Native Load may clear Undo history and follow the existing autoHide/autoSelect options. Test-only stock fixture generator uses exact built-in asset bundles and synthetic thumbnails, not personal cards.

NativeCharacterStatus (KK): roots(objectId) discovers the exact selected character and native Manipulate root rows, statusRow and selected row. openStatus(objectId,row=statusRow,number=current root row) invokes the exact native Status root binding. state(objectId) observes native sections, current model choice indices and live button binding/selection/enabled state. setSection(objectId,option=discovered section name,value=boolean) toggles only an available native section and verifies its visibility and sprite. setChoice(objectId,option=coordinate/shoes,row=target,number=current model index) invokes only the bound enabled native button and verifies model/index indicators. Both native selection systems must agree on exactly one character; modal/load/palette/map busy states block mutations. Shoe round trips and Status section/root controls verified with both stock fixtures; coordinate controls were disabled on both fixtures, so the disabled guard is verified but positive coordinate switching is not. KKS unsupported.
Native Character Status details (KK): `details(objectId)` reports native clothing, accessory, liquid and OtherInfo control inventories, model values, live selection indicators, bounds and callback bindings. Inventory observation does not imply mutation support. `setTearsLevel(objectId,row=discovered enabled bound row)` invokes the exact native tears button event, with model level and selected row verified in focused E2E on both stock fixtures. `setCheekRate(objectId,number=current model/UI rate,destination=desired rate)` sets the native bound slider, validates bounds and stale state, verifies model and UI parity, and is idempotent. Both actions are advertised by `ui discover`. Compact serialization omits null model properties; the skin slider is source-mapped as a no-op, not a functional setter. Other detail controls are discovery-only until separately qualified.

Native Workspace toolbar (KK): nativeWorkspace.toolbarState returns ordered native tree objectIds (not assumed selection request order), actual guideIds, native toolbar button rows/name/option, binding and enabled state. The visible field reports native workInfo.visibleFlags[1], Canvas.enabled and active hierarchy; visibility exposes flag, canvasEnabled, canvasActive, spriteIndex, consistent, and exact reopen button identity. invokeToolbar(option=parent/remove/copy/duplicate/delete,row=live button instance ID,name=exact live button name,selectionIds=exact ordered tree IDs,objectIds=exact complete scene ID set,value=true) requires both selection systems agree before mutation, native availability and no modal/load operation. Parent supports ordinary root folder first and root stock cube leaves; Remove supports stock cube leaves under ordinary root folders; Copy supports independent stock cubes, copies position/rotation only and preserves each scale; Duplicate/Delete support one independent stock cube leaf. The native callback is invoked once, returns exact addedIds/removedIds and post-action toolbar state. Parent clears tree and guides; Remove and Copy clear tree but retain guides in verified fixtures, so re-select before another guarded action. Duplicate creates a new object ID; Delete clears Undo history. Unexpected readback is not rollback: re-query actual state, never blindly retry. setToolbarVisible(value=desired boolean,number=observed flag 0/1,row=live close or reopen button instance ID,name=exact button name) invokes the native Close or Button List callback only when a change is needed; verifies flag/Canvas/sprite and unchanged scene IDs/selection. Both directions and idempotence verified. Close uses setToolbarVisible, not invokeToolbar. Hidden toolbar actions are rejected. KKS toolbar actions not advertised.

Native character registration (KK, adapter `nativeCharacterStatus`): `registrationRoots(objectId)` discovers native Voice root (3), kinematic root (1), Pose row (7), actual visibility and live bindings. `openRegistrationRoot(objectId,option=voice/pose,row,number=current root)` invokes exact bound root; `openPoseRegistration(objectId,row=7,number=current kinematic)` opens exact bound pose panel. `voiceState` returns expansion/repeat indices, sprite readback, registration visibility, list count, selected index and native button IDs/bindings/enabled states. `changeVoice(option=expansion/repeat/registration,row=button instance ID,number=current bool/index,value=desired bool or true for one repeat cycle)` invokes only the supported exact native callback. `registrationState(option=voice/pose)` returns live counts, input text and ID, selection, and controls without listing user file names. `setRegistrationName(option,row=nameRow,search=exact current text,name=desired text)` invokes bound onEndEdit and verifies Save interactability; no disk write. `closeRegistration(option,row=close button ID,value=true)` invokes native Close if available. Pose Close disabled on both stock fixtures; rejection verified, use native root switch to hide. All mutations require exact single character selection in both native systems, correct owner, live binding and no busy modal/load. File Save/Load/Import/Delete, list row mutations and playback are not implemented by these actions.

Native registration file controls (KK, `nativeCharacterStatus`): `registrationCatalog(objectId,option=voice/pose,search,offset,limit<=100)` returns native row, display name, selected/bound/enabled and opaque itemKey derived from ordinary native file identity, metadata and exact live node instance. `selectRegistration(objectId,option,row,name,itemKey,number=current selected row)` validates exact native closure and live file metadata, then invokes native row button and verifies selected indicators. Voice owned-file selection verified; Pose catalog empty on both stock fixtures, positive selection unverified. `saveVoiceRegistration(objectId,option=voice,row=live Save button ID,name=current input,number=current row count,value=true)` reserves an exclusive native-format timestamp filename, temporarily scopes the native timestamp helper through Harmony on the calling thread (fails closed if already patched), invokes the original bound native Save button, removes the hook, verifies exact new file and full serialized voice model plus refreshed row identity, returns row/name/itemKey/bytes/voiceCount. Only empty voice list fixtures verified; nonempty save unverified. No arbitrary file path input. No native Load/Import/Delete yet. Unexpected readback is not rollback; preserve uncertain nonempty files and re-query.

Registration operations (pending complete runtime verification): voiceMetadata returns paginated opaque native IDs and current list, never audio. registrationSelected returns exact selected row/name/itemKey/SHA256. loadVoiceRegistration/importVoiceRegistration require option=voice, exact row/name/itemKey, filter=SHA256, number=live native button ID,value=true; bounded binary validation and read-only file sharing lock precede native replace/append, with model and UI readback. beginRegistrationDelete supports voice/pose with same target confirmation and native Delete button ID. registrationDeleteState exposes exact modal token; resolveRegistrationDelete requires option/objectId/token and explicit value; affirmative also requires row,name=itemKey,filter=SHA256. Verify exact Studio.CheckScene owner and callback identities. No arbitrary paths. Corrected modal type qualification, build verified; full positive E2E pending.

Rev47 focused verification: native Voice load/replace/import, nonempty Save and exact native deletion cancel/confirm are runtime verified on both stock fixtures; metadata only, no playback. Pose delete uses same guarded surface but is not positively verified. Native PoseTools replaces PauseRegistrationList.InitList; do not treat empty native catalog as a complete pose inventory.

Native Voice row controls (KK): voiceRows(objectId,offset,limit<=100) returns live listKey, row count, selected/playback indices, selection consistency, playing, DeleteAll button ID and rows with model IDs, node ID and exact select/delete binding and enabled state. changeVoiceRow(objectId,option=select/delete/deleteAll,itemKey=listKey,value=true,row=observed row or whole-list count for deleteAll,number=exact button instance ID) invokes native callbacks with whole-list guard and exact model/node/selection readback. No active playback permitted; reject deletion preceding selected/playback index, DeleteAll requires no selected/playback index. Verified metadata-only stock fixtures; no playback claim.

Native PoseTools compatibility (KK): poseFolders(objectId,offset,limit<=100) returns current folderKey, atRoot, folder/file counts, selected row and exact live folder child/parent button IDs, labels and itemKeys. navigatePoseFolder(objectId,row,number=buttonId,name,filter=current folderKey,itemKey=folder itemKey,value=true) invokes exact observed PoseTools child/parent closure, only ordinary directories within native pose root. Unknown patch ABI fails closed; original native directory works without PoseTools. registrationCatalog/selectRegistration/registrationSelected/delete now recognize exact installed PoseTools native row closures in current directory; DAT/PNG extension support for discovery, positive DAT metadata-only selection/delete verified, PNG variant and Pose Save/Load not verified. No arbitrary paths.

Native Pose Save (KK, installed PoseTools PNG/name-prefix config only): poseModel(objectId) exposes animation IDs, normalized time, IK/FK/expression flags, transform counts and stable native modelKey (excluding normalized time). savePoseRegistration(objectId,row=live Save button ID,number=current row count,name=exact input,filter=folderKey,itemKey=modelKey,value=true) validates exact loaded patch ABI and ordinary bounded filename prefix. Temporarily routes native Save to a unique empty staging directory, reserves exclusive native DAT fallback timestamp, verifies PNG/native payload and model/extension bounds, publishes by non-overwriting move, restores directory and native list. Returns row/name/itemKey/SHA256/bytes/modelKey/extensionBytes/format. Unknown ABI, PNG-disabled config, fallback or unexpected readback fail closed; uncertain nonempty owned files preserved, not automatic rollback. Native Load and DAT Save unimplemented.

Native IK (KK, implemented-unverified): openIKPanel(objectId,row=1,number=current kinematic), ikState(objectId) returns modelKey, function/group flags and native toggle IDs, values and exact bindings. setIKToggle(objectId,option=function/all/body/rightLeg/leftLeg/rightHand/leftHand,row=live toggle ID,number=previous bool as 0/1,itemKey=modelKey,value=desired bool) verifies native model and UI. Master is any-group indicator, mixed true cannot dispatch another true transition. Pose Load mutation remains experimental, default disabled; poseLoadAbi exposes exact runtime patch set and trialEnabled. loadPoseRegistration requires explicit runner environment trial, same native adapter-saved file/hash/character/rig/animation, exact selected row and native button, search=current target modelKey. Native callback reached but readback failed; no rollback claim, re-query actual state. No PASS for these new controls yet.

Rev52 runtime verification: openIKPanel, ikState and setIKToggle for function/master/five groups verified on both stock fixtures (native flags and UI); eight exact rows PASS. Experimental Pose Load still disabled by default.

Rev53: openAnimationPanel(objectId,row=2,number=current root), animationSpeedState returns exact native speed input row and bound/enabled/consistent flags, speed/slider/animatorSpeed/normalizedTime; setAnimationSpeed(objectId,row,number=old speed,destination=0..3) invokes exact OnEndEditSpeed and validates all three speed readbacks. Verified pause/restore on both fixtures. Trial loadPoseRegistration now requires native speed zero, returns pending=true/token rather than success claim; poseLoadReadback(objectId,itemKey=token) verifies exact selected target/hash, paused animator, stable model key and normalized time within .001 after >=2 frames, bounded 60 frames/5s. Both stock PNG trials PASS. Scope still explicit environment trial only, no arbitrary/cross-session files or active playback.

Rev54: poseFolders includes saveFormat. savePoseRegistration accepts option=png or dat matching current PoseTools configuration; DAT uses native reserved timestamp writer, complete serialized model/KKEx validation and exclusive publish. PNG Load enabled by default only within verified same-runtime/character saved file and paused speed scope; DAT Load still explicit trial (both stock fixtures verified). Normal PNG route on final binary and DAT without trial flag not yet verified. No arbitrary pose load.

Rev55 normal DAT and PNG Load share exact saved-file/runtime/character and paused-animator guard; poseLoadAbi exposes datEnabled and pngEnabled. Normal DAT route verified on both stock fixtures without trial flag. Normal PNG full regression pending.

Rev55 full verification: normal PNG and DAT same-session/character paused Load routes verified on both stock fixtures (PNG full, DAT focused); exact post-frame model/time guard. Full 73 scripts/1006 groups, Rev47 baseline retained.

Rev56 nativeOption fkCharacterGuides(objectId,option=optional native group,offset,limit<=200) reads exact native FK part masks, live bone IDs, per-group total and match counts, normal/highlight/material/emission colors. Native expected normal RGB*.75 alpha .25, highlight original RGB alpha 1. Corrected fkItemGuides to same native conversion and bounded pagination; item renderer positive fixture still pending. Seven character group renderer preferences verified through actual palette changes/restoration on both stock fixtures. fkItemCatalog 285 rows exact pagination verified. No material instantiation on read.

Rev57 (implemented-unverified): openFKPanel(objectId,row=0,number=current kinematic row), fkState exposes modelKey, enabled/ikEnabled/controllerEnabled, seven flags, exact native toggle IDs/bindings, active bone counts, kinematicAbi and kinematicPatches. setFKToggle requires observed model key, live row, prior bool, explicit desired bool, inactive IK, exact supported Harmony patch ABI. Current runtime patch set rejected; no mutation PASS. Native hidden toggleVisible is discovery-only.

Rev58: native FK panel/function/seven groups verified on both stock fixtures, including actual active bone counts and restoration. Exact installed Harmony patch set accepted only with inactive IK and all Stiletto HeelInfos belonging to the exact selected character (or empty registry); foreign owners rejected. Hidden visibility remains read-only. Explicit FK regression 116 groups PASS.

Rev59 (implemented-unverified): nativeOption fkLineContext reads axis/raycaster/line; startFKLineObservation(objectId,value=current line bool) returns token; fkLineObservation(objectId,itemKey=token) reports pending, originalFrames, frames, draws, segments, clean, verified. Exact selected visible FK actor and known native/KKUS ABI required; bounded observer removes own patches, retains KKUS. Positive draw evidence pending (KKUS suppressed original render).

Rev60: nativeOption fkLineContext includes exact axis button row/bound/enabled/consistent and subcamera mask. setAxis(row,number=prior 0/1,value=desired bool) invokes exact native StudioScene.OnClickAxis persistent button binding; validates axis/raycaster/icon/mask readback. Both fixtures verified 60 actual GL segments on, zero off, three original render frames per state and clean observer removal, original KKUS prefix retained. Line trial PASS, default enable/full regression pending.

Rev60 full verification: native axis and FK line checks are default regression (73 scripts/1044 groups). Same verified scope as focused trial; no plugin bypass.

Rev61: nativeOption choices includes model value (native bool/int); nativeAdd creation includes modelPosition alongside actual world position. FK item catalog option=provenance adds manifest/bundlePath/fileName, default compact response unchanged. Native Add cube actual initialPosition/autoHide/autoSelect effects and restoration PASS; FK asset name search found no qualified candidate, item renderer pending.

Rev62 nativeRoute motionState(objectId) reads exact childRoot position/rotation/forward, playing/ended/loop/orient, up to eight actual tween components with current segment/count, native speed/ease/loop, time/runningTime/percentage, orientToPath/axis and bounded path samples. Actual movement speed ratio, natural completion, loop wrap verified. No global tween enumeration or mutation; orient/ease/link downstream verification pending.

Rev63: motionState verifies XY and Y orientation on actual forward vectors and linear versus ease-in movement at matched native tween progress. Null axis is omitted by isolated JSON serializer; use optional lookup.

Rev64: nativeRoute motionState actual linked spline motion verified. Link off two segments and three initial path points, link on one segment with five points, actual movement into the second curve at the corresponding index. All seven native Route downstream coverage rows PASS.

Rev67: nativeOption guideDragContext(objectId) exposes exact selected stock root cube, model/actual transform, native mode/speed/snap/axis/idle, scaleEnabled, bounded control rows and component/hierarchy/collider state. guideDragAbi(objectId) reports exact Harmony inventory, move callback bindings, and bounded scale-capable catalog metadata (not asset provenance). setGuideMode(objectId,row=current mode,number=desired 0/1/2) invokes audited native callback only; dragGuideAxis(objectId,option=move/scale,row=observed axis control,number=current speed,value=true,vector=[dx,dy]) invokes bounded native drag lifecycle, no OS mouse, exact owner/idle/patch guards. Only the installed, audited native module and known Harmony hook/transpiler shapes are accepted; unreviewed patch sets or active extra-gizmo/snap states fail closed. Actual handle interactability is required, independent of catalog scale permission.

Rev68: fkItemCatalog(option=resolvedProvenance) returns bounded installed Sideloader original GUID/slot/localSlot resolution rows with exact installed resolver guard; native catalog group/category are independent. FK guide rows include live guideId (boneId may repeat). Reviewed item FK renderer color and restoration verified on three distinct guides. nativeSystem setToggle now supports aoe and selfShadow via audited native SceneInfo and UpdateInfo compatibility paths; AOE does not alter Vignette, shadow readback reflects actual native quality-level parity. Original faulty callbacks and face render no-ops are not claimed fixed.

Rev69 nativeSound: outside catalog asset is the verified native WAV basename, itemKey binds live row/file metadata. select requires current row, target objectId, exact key and idle BGM/external manager; objectId=-1 with current row/key clears native selection and model filename. play/stop require selected row and exact key. Only bounded canonical PCM16 mono/stereo WAV, 8-48 kHz, <=16 MiB, non-reparse file/root; no arbitrary path input. State includes externalFile, externalManagerSources and externalActiveSources; actual manager source, clip length and advancing time verified. Native outside pause remains unsupported.

Rev70 nativeScene timestampSaveState reports exact native Save button identity, palette visibility and installed patch inventory. timestampSave requires current button row, complete objectIds, discovered folder itemKey, value=true, and option=palette-open or palette-closed matching readback. Calls the actual audited native OnClickSave; scoped SaveScene transpiler routes its single native timestamped serializer call to a private same-volume stage, retains known serializer patches, and publishes via no-replace move after native PNG/scene-header and hash validation. Returns name/itemKey/sha256/bytes, nativeSaveCalls, palette state and scopedHookRemoved; verify notification via saveNotificationState. Unknown hooks/layouts fail closed. Path-dependent sidecars or arbitrary scene/plugin variants not claimed.

Rev71: nativeAdd maps(option=provenance,search,offset,limit) returns the same live map catalog IDs/names/selection/enabled state plus native manifest, bundlePath and fileName for each non-none row. This is read-only metadata, not authorization to load arbitrary assets; the default compact maps response is unchanged. The existing setMap exact current ID/name and scene-set guards remain. Qualify stock test assets against local hashes and live catalog identity.

Rev71 nativeConfig colorState now exposes renderExpected; for mob, actual renderer GetVector values are compared to an isolated MaterialPropertyBlock.SetColor/GetVector using ChaShader._Color, preserving strict requested model/swatch checks. Verified native RGB conversion and alpha on maps 38/39. Background uses unchanged direct expected color.

Rev72 nativeOption guideSnapState(objectId,row=move handle) reports current snap option row/step, native per-handle ready flag, axis, idle and known patch compatibility. snapGuideAxis uses the same bounded stock root cube native move lifecycle and exact row/speed, option=move, parentId=current snap option row, value=true, two-component vector with nonzero native camera projection. Requires unit scale and zero rotation, exact installed StudioKeybinds predicate call site, no active physical input; invokes the native snap branch once, checks signed actual model delta, restores original Harmony inventory before returning expectedStep/snapPredicateCalls/scopedHookRemoved. All three axes and step rows verified; no general arbitrary object or plugin ABI claim.

Rev73: nativeAdd items(option=binding,offset,limit,search) reports native/KKUS active row counts and exact ItemList.InitList Harmony inventory with the same paginated catalog. Default compact items unchanged. Vanilla 86/86 native rows, zero patches and actual creation verified with temporary audited KKUS setting, original config restored.

Rev73: nativeAdd mapPanelState exposes exact StudioScene MapInfo and MapCtrl live button, option, native TMP input and sunlight bindings, model/root transforms and option child counts. setMapPanel(row=toolbar instance,number=loaded map ID,parentId=current active 0/1,value=desired,objectIds=exact scene IDs), setMapOption(same guards with option toggle row/current model) invoke native bound UI and verify actual visibility. Destroyed option references after native clear are counted only when no live map exists; never usable for mutation. Pool 23 and trains 38/39 runtime verified. Rev73 Focus5: setMapTransform(name=position|rotation,row=input instance,parentId=axis 0..2,destination=finite value) and setMapSunLight(row=exact button,parentId=type 0..2) verify native ChangeAmount, SunLightInfo, live Light and UI readback; all six transform axes and all three sunlight types passed on stock pool 23. Rev74 Focus5: setMapDrag(row=exact native drag button,number=loaded map ID,parentId=index 0..4,name=translateXZ|translateY|rotateX|rotateY|rotateZ,vector=finite axis-constrained delta,objectIds=exact scene IDs) uses native MapCtrl begin/end delegates and ChangeAmount setters, verifies transform and undo/redo stack. The exact installed StudioExtraMoveAxis RotationPushPrefix is allowlisted by owner, signature and assembly MVID only because its GuideCommand rotation guard excludes MapCommand.RotationEqualsCommand. Five drag routes passed with restoration.

Rev79 nativeAdd: `items(option=provenance,search,offset,limit)` returns the exact current group/category, filtered total and bounded live catalog rows with native manifest, bundlePath and fileName. The default compact response is unchanged. Stock geometry IDs 0-6 are qualified in group/category 0; exact bundle hash, metadata, native creation and renderer readback, and deletion are verified for the six additional primitive variants. Other assets remain unqualified.
## Rev80 native UI qualification

- `nativeRoute.routePlayBinding(objectId)` requires the selected native MPRouteCtrl, scans loaded-scene Toggle and Button events (including inactive controls), returns only direct bindings targeting that exact controller, plus scan counts. On the installed KK fixture, 729 toggles and 1110 buttons exposed Loop, Line, AddPoint and Color bindings, but no direct OnValueChangedPlay binding. This is bounded-scope read-only evidence, not proof about every possible UnityEvent or future build. Existing `playbackList`/`setPlaying` and all-route playback APIs remain functional. Do not synthesize a missing Manipulate play control.
- `nativeSound.panels` reports physical `enabled`, `buttonActive`, `interactable`, exact persistent `bindingVerified`, and `apiEnabled`. `setPanel` can invoke an inactive but interactable button only with the exact single registered OnClickButton(int) owner, integer row argument, non-Off persistent call state and no extra runtime listeners. BGM/outside existing behavior unchanged. ENV open/close, expansion and idle repeat model/sprite round trips verified; catalog has zero assets, so no positive ENV select/play/stop claim. ENV and outside pause remain unsupported.
- Native map provenance: stock Courtyard (20, Courtyard) and Library (14, LibraryRoom) loaded via exact native rows from local hash-qualified bundles, with 231 and 311 actual renderers, respectively; both cleared to the original empty map. Gymnasium 19 was already verified. Equipment Storehouse 41 is observed only, not newly qualified. Other asset variants remain unverified.

## Rev81 native UI qualification

- `nativeCharacterStatus.registrationState(option=pose)` reports actual close-button `active`, `interactable`, physical `enabled` and `apiEnabled`. `closeRegistration` accepts a hidden interactable Pose Registration Close only for the exact active PauseRegistrationList owner, single runtime event delegate, no persistent listeners, reviewed module and unpatched method. Both stock fixtures verified actual window closure; no synthetic UI event or hierarchy change.
- Equipment Storehouse (41, Warehouse) joins the verified stock environment map group, with exact local bundle hash, 24 renderers, and clear to original map state.
- Existing nativeScene save/load/import APIs also qualify the ordinary three-object hierarchy variant: a named folder, one child stock cube, one independent cube. Native load restores 3 objects and parent/world-position readback; import adds another 3 while preserving the first group and original object IDs. This does not imply arbitrary scene/plugin compatibility.

## Rev82 native qualification

- `nativeAdd.maps(option=provenance)` supports bounded pagination and case-insensitive filtering without changing selection or the map. The reviewed stock environment group now includes Park (40, 75 renderers), Karaoke Room (36, 57), Church (37, 69), and Japanese-style Room (17, 10), in addition to prior qualified maps.
- `nativeSystem.diagnosticToggles` reports Face Normal/Shadow physical activity and interactability, exact persistent/runtime listener counts, `reviewedRenderNoOp`, `apiEnabled`, and reason. On reviewed KK module and unpatched methods, both render setters consist of a single `ret`; both hidden toggles have zero matching direct listeners and UI/model diverge. They remain non-writable and do not receive functional PASS credit.
- Native Scene Save/Load/Import now has an opt-in map fixture (`KKSTUDIOSOCKET_VERIFY_SCENE_MAP=1`, FocusNative, separately from hierarchy). Exact Warehouse bundle hash, live map row, two existing stock cubes and owned scene file are verified. Native load restores map 41, 24 renderers and both positions; native import adds objects while preserving the destination empty map and old object IDs. Other scene variants remain unqualified.
## Rev83 native scope disposition

- `nativeAdd.directBindingInventory` is an opt-in read-only diagnostic of loaded-scene Button events directly targeting the exact WorkspaceCtrl owner. It includes inactive buttons, persistent and runtime delegates, counts, method names and physical availability. It does not claim indirect closures or other control families were scanned. Both Rev83 runs found 1417 buttons, nine matching listeners and zero light listeners; direct Folder/Camera/Route creation was requalified. LightList remains the verified light creation path.
- `nativeAdd.maps(option=provenance)` exposes 43 rows including None in this installation. Across the retained verified fixtures, 21 of 42 actual map assets are qualified. Rev83 added ten previously unverified ordinary maps (4/5/6/7/16/18/24/27/28/29), with exact SHA256, native selection, actual renderer counts and clear-to-empty readback. Do not claim the remaining 21 assets or add duplicate matrix PASS credit.
- `docs/native-ui-remaining-scope.csv` is a snapshot of all 30 non-PASS Native rows, keyed by Window and Control. Disposition is explanatory only and never substitutes for functional E2E. Reconcile with coverage-matrix.csv after every change. No-op, missing-binding, missing-fixture, compatibility and open-ended variant rows remain visible; never convert a diagnostic PASS into a functional PASS.
## Rev84 native qualification

- Native map catalog: `KKSTUDIOSOCKET_STOCK_MAP_SLICE=rev84` with `KKSTUDIOSOCKET_VERIFY_STOCK_MAPS=1` and FocusNativeAdd qualifies nine additional exact local bundle identities without repeating the entire earlier environment group. IDs 1/2/3/11/15/21/22/33/34 load and clear with real renderer and selected-row readback. The two `studio/map/` bundles are distinct from `map/scene/`. Total qualified actual assets 30/42; 12 remain unverified. Default full stock fixture includes the new rows.
- `nativeWorkspace.readTransform(objectId)` is read-only and returns `root`, modelPosition/Rotation/Scale from ChangeAmount and actual Unity guide target localPosition/localEulerAngles/localScale. The usual `readNode` payload is unchanged. Rev106 adds `nativeWorkspace.readStockIdentity(objectId)` for exact reviewed ordinary KK stock root leaf items (not primitive group 0): returns objectId, group, category, catalogId, manifest, bundlePath and fileName from the live native item and catalog. No arbitrary asset paths or scene mutation. Local coordinates are relative to the actual guide parent; do not assume they are world coordinates for nested nodes. Missing guide target is unsupported. This action does not mutate the selected object.
- `KKSTUDIOSOCKET_VERIFY_SCENE_TRANSFORM=1` with FocusNative exercises native Save/Load/Import on two stock root cubes with distinct positions, Euler rotations and non-uniform scales, comparing the live guide transform as well as the model and renderer. Native import preserves the old ID and old transform. No arbitrary scene or plugin compatibility claim.
## Rev85 complete installed map inventory and ordinary stock objects

- All 42 actual installed map IDs (0-41) have verified native load/renderer/selection/clear evidence across the retained checkpoints. The None row is not an asset. Rev85 completes the 12 previously unverified IDs using separate exact hash-qualified slices (`rev85`, `rev85-final`) of the existing opt-in stock-map regression. These tests load empty environments only; they do not add characters or cameras or claim map-specific effects beyond the tested lifecycle.
- `KKSTUDIOSOCKET_DISCOVER_ORDINARY_ITEMS=1` adds read-only Base/Furniture category and provenance inventory for selected ordinary terms to the focused native Add test. `KKSTUDIOSOCKET_VERIFY_ORDINARY_ITEMS=1` enables six exact stock item fixtures: 1/6/652, 1/8/670, 2/12/58, 2/12/53, 2/13/67, 2/15/103. The game path is supplied by the authoritative runner GamePath. The fixture requires the installed studio/00.unity3d SHA256, exact catalog identities before creation, stale-category rejection, actual enabled renderer readback and deletion to an empty tree. Other catalog variants remain unqualified. No new runtime mutation API was needed.
## Rev86 native inventory and visibility qualification

- `nativeAdd.itemInventory(offset,limit[,parentId])` reports model-only native catalog counts with bounded, sorted group or category pages. Without parentId it returns total groups, categoryCount, itemCount and group summaries; with parentId it returns categories and item counts for the exact group. It does not open panels, instantiate assets or expose item names. The current installed model has 60 groups, 267 categories and 4003 category-specific item IDs; this is inventory, not asset or functional coverage.
- `nativeWorkspace.setVisible` now supports the six exact reviewed KK Base/Furniture independent leaves in addition to the existing stock cube. The live catalog identity must match manifest, bundle and asset name; nested or other unqualified items remain rejected. Verified actual renderer enabled state for both directions. No new unrestricted mutation.
- `KKSTUDIOSOCKET_VERIFY_SCENE_VISIBILITY=1` with FocusNative verifies save/load of a hidden cube and import of a visible cube, preserving the original hidden object ID and disabled renderers. Native null fields can be omitted in JSON; use readNode.get(parentId) semantics for a root. Existing load/import coverage is strengthened, not duplicated.
## Rev87 native audio availability and reviewed accessory visibility

- `nativeSound.catalogAvailability(name=bgm|env)` is a read-only diagnostic: model/UI counts, exact ID-set parity, resolved and enabled rows, current selected asset, native Play/Stop binding and availability reason. BGM has 30 matching enabled rows; ENV has zero model and UI rows despite actual bindings. Empty ENV play/select are rejected without changing state. These observations do not qualify ENV playback or selection.
- `nativeCharacterStatus.accessoryVisibility(objectId,row=0)` and `setAccessoryVisibility(objectId,row=0,itemKey,number,value)` are restricted to the exact reviewed stock Square Glasses, category 123/id 0, `chara/ao_face_00.unity3d` / `p_acs_megane01`, parent `a_n_megane`. The setter requires exact single native character selection, open Status/accessory panel, current item key and prior visibility (number 0/1), both exact native dual-listener button bindings, and explicit boolean. It invokes the native button event and checks all model flags plus selected button state. Renderer state can settle on subsequent frames; poll the read-only action until visibleRenderers matches the expected state. Other slots/assets remain unqualified.
- Fixture-only `ordinaryAccessoryFixtureCatalog` is gated by the private runner environment and reads bounded stock eyewear metadata without instantiating assets. `KKSTUDIOSOCKET_VERIFY_STOCK_EYEWEAR=1` uses a runner-owned male stock card, exact installed bundle SHA256 and empty slot 0. The native fixture serializer is independently checked before loading. No user cards are read or changed for fixture generation.
## Rev88 native mixed scene and ordinary sock controls

- `KKSTUDIOSOCKET_VERIFY_SCENE_CAMERA_LIGHT=1` with FocusNative exercises a native browser Save/Load/Import round trip for a disposable scene containing two stock cubes, a native Camera and a stock Point Light. Verify actual camera guide position/Euler rotation, light saved/live intensity, range, color and disabled state, item renderers, exact owned file hash and preservation of original object IDs during import. No active camera switch or arbitrary scene compatibility claim.
- `nativeCharacterStatus.stockSockState(objectId)` reads only slot 6 (ordinary socks), including the actual native model state, legalStates, itemKey, exact catalog metadata, button bindings and renderer counts. `setStockSockState(objectId,row,itemKey,number)` accepts native UI rows 0/1, exact prior **model** state in number, and exact reviewed stock asset identities 15/1. The native valid model states are 0/3 on both verified fixtures; row 1 is not model state 1. Only the exact dual listeners are invoked; all non-target model flags must remain equal. Renderer state is verified separately by bounded polling. Other clothing slots/assets remain unqualified.
## Rev90 - route scene persistence and coupled BepisPlugins preflight

- FocusNative with KKSTUDIOSOCKET_VERIFY_SCENE_ROUTE=1 verifies native scene save/load/import of two disposable cubes and a three-point route. Route name, loop, line visibility, all three positions, first-point speed and slider readback, stopped playback, original route/point IDs preserved after import; new route has distinct point IDs. Point 0 remains at the native origin; don't assume it has the same translation capability as later points. This extends existing scene lifecycle evidence without generalizing to arbitrary plugin scene variants.
- BepisPlugins r21.2 coupled package transaction is preparation only. scripts/New-BepisPluginsR212Plan.ps1 checks the ten pinned pre/post hashes before generating a new plan under bin. scripts/Apply-PluginTransaction.ps1 -BepisPluginsR212 adds only the pinned ExtensibleSaveFormat patcher path and requires the complete ten-entry bundle for apply/rollback, with canonical target, reparse and backup-path guards. The isolated fixture tests confirm full apply/restore and unchanged actual game hashes. Do not treat it as a live plugin upgrade or runtime compatibility result.
## Rev91 - VideoExport/Screencap runtime ABI qualification

- `videoExportCompatibility.probe` (KK only) is a read-only diagnostic for the two exact reviewed pairs. It checks loaded plugin assemblies and pinned file hashes, resolves the actual private managed `ScreencapPlugin.currentSize` getter, invokes it on a disposable managed instance for Normal/360 and mono/stereo, and independently verifies the expected dimensions from the live Screencap ConfigEntry values. It never invokes Init, capture, recording, GUI, or a live VideoExport instance mutation. The observed baseline Int32 and r21.2 Resolution360Size enum both yield 1920x1080, 2880x1080, 4096x2048, and 8192x2048 for the current settings. Repeatability and unchanged live config are verified. This is an ABI diagnostic, not GUI or video output coverage.
- With KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR set, Invoke-UiRegression.ps1 adds the exact runtime probe and registry checks for six CharaStudio-loaded Bepis plugins, two expected game-only exclusions, VideoExport dependencies, and twelve additional preference/cache paths (36 total). BepisPlugins r21.2 and the pinned local VideoExport compatibility patch are installed after the Rev90 reviewed transaction; previous DLL backups are retained. Cold cache regeneration completed; only the actual generated Sideloader 21.2 cache pair was applied after exact restoration, with previous pair backed up. Warm Config and NativeIntegration runs verified startup, ABI, existing configuration controls and native scene lifecycle.
## Rev92 - VideoExport window and capture settings

- `videoExport.state/open/close` (KK exact reviewed pair only) resolves the live VideoExport instance and public static native ShowUI property. State reports toolbar BehaviorSubject boolean, IMGUI background presence/active hierarchy, recording, generating, armed. Mutation requires idle/unarmed state and matching toolbar/window; the native setter handles synchronization and background allocation. The first open creates a reusable background, which remains inactive after close. No synthetic keyboard or mouse action.
- `videoExport.captureState` reads the exact reviewed section visibility, capture/export FPS, Same As Capture, native preset array, active background and rect height. `setCaptureExpanded(value)`, `setCaptureFps(number)`, `setExportFpsSame(value)`, `setExportFps(number)` require the real active window and idle/unarmed state. FPS operations also require expanded section and settled native state; integral 1..10000, export <= capture and independent export edit only when Same As Capture is false. The reviewed IMGUI source assigns fields directly; only these exact fields are written. Native OnGUI independently updates export FPS after capture changes, so callers should poll captureState until settled. No recording, capture, FFmpeg or output operation.
- Existing configurationManager get/set/resetScalar and get/set/resetBoolean support Screencap r21.2 exact 360 Screenshots resolution enum (_1024/_2048/_4096/_8192), Use 180 mode instead of 360, and 3D screenshot image separation offset (0..0.9). Tests compare native currentSize and persisted ConfigEntry, reject invalid input and restore original values. Numeric old config serialization may be read by the enum; on native mutation the file stores exact enum names. No render texture or image allocation is requested.
- With FocusConfig and KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR=r21.2-compatible, opt-in KKSTUDIOSOCKET_VERIFY_SCREENCAP_SETTINGS=1, KKSTUDIOSOCKET_VERIFY_VIDEOEXPORT_WINDOW=1 and KKSTUDIOSOCKET_VERIFY_VIDEOEXPORT_CAPTURE=1 enable scoped regressions. Existing 36-path restoration applies.
## Rev93 - VideoExport source, duration, video and other settings

The KK-only reviewed-pair adapter now additionally exposes:

- `sourceState` and `setSource(row,option)`: enumerate actual registered capture sources, with the exact reviewed Screenshot Manager and Built-in implementations marked usable. Selection requires an open, idle and expanded capture section, an exact live row and full type name. Reports native currentSize, imageFormat and extension through the installed implementation's getters. Unreviewed sources are not mutable.
- `durationState`, `setLimitDuration(value)`, `setDurationMode(option)`, `setDurationCount(number)`: source-mapped Limit By controls. Only Frames and Seconds are mutable; the adapter does not enable Animation/Timeline. Frames accepts positive integers up to 1000000; Seconds accepts 0.001..10000 in millisecond precision. State returns actual native count/mode and derived seconds/frames. Native IMGUI may normalize a disabled zero sentinel to a positive value after enabling, so the disposable fixture restores the exact on-disk configuration after termination.
- `videoState`, `setVideoExpanded(value)`, `setAutoGenerate(value)`, `setResize(value)`, `setVideoFormat(option)`, `setResizeDimensions(number,destination)`, `resetResize`: require reviewed live source and extension layouts before mutation. Create Video and Resize dependencies are enforced. Formats are exact native enum names MP4, WEBM, GIF, MOV, WEBP, AVIF, MKV. Resize accepts only positive integral dimensions bounded by current source size; Default uses the native screen dimensions and lets OnGUI clamp.
- `otherState`, `setOtherExpanded(value)`, `setTooltips(value)`: actual native section/pref state with idle/visible guards. Close Studio remains read-only and is not exposed as a mutation.

Run FocusConfig with KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR=r21.2-compatible and KKSTUDIOSOCKET_VERIFY_VIDEOEXPORT_SECTIONS=1 to exercise these settings. Source/format selection and configuration readback do not imply recording, image capture, tooltip rendering, encoding or output verification.
## Rev94 - Source-specific and MP4 settings

- `videoExport.sourceSettingsState` reports the actual selected reviewed source, native dimensions, mode/options, extension, bit depth, transparency, screen dimensions, and the applicable multiplier or stereo state. Optional fields are omitted by compact serialization when not applicable. `setBuiltinMultiplier(number)` accepts 1..8 with up to three decimal places; `setBuiltinMode(option)` accepts Normal/Immediate; `setBuiltinFormat(option)` accepts BMP/PNG/JPG/EXR. `setScreencapMode(option)` accepts Normal/ThreeHundredSixty; `setScreencapStereo(value)` toggles 3D. All mutations require the exact applicable source and open/expanded/idle window; no capture/recording.
- `mp4State`, `setMp4Codec(option)`, `setMp4Preset(option)`, `setMp4Quality(number)`, `setMp4Hardware(value)`, `setMp4VendorFolded(value)`, `setMp4Vendor(option)`, `setMp4Rotation(option)` target exact reviewed MP4 implementation and ABI. Require open idle window, expanded Video Settings, Create Video enabled, and selected MP4. Codec H264/H265/AV1; preset Slower/Medium/Faster; quality integer 0..51. Hardware toggle requires folded vendor selector; vendor NVIDIA/AMD/INTEL requires expanded selector and hardware enabled. Rotation None/CW90/CW180/CW270 is shared plugin state, qualified here only through MP4. Diagnostic state invokes installed GetArguments with fixed inert placeholders and returns native codec/filter strings; it does not launch FFmpeg or verify actual encoding or GPU support.
- FocusConfig + KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR=r21.2-compatible with KKSTUDIOSOCKET_VERIFY_VIDEOEXPORT_SOURCE_SETTINGS=1 and KKSTUDIOSOCKET_VERIFY_VIDEOEXPORT_MP4=1 enables source and MP4 regressions.
## Rev95 - Remaining video format settings and audio section

- `videoExport.formatSettingsState(category)` and `setFormatSetting(category,name,option|number)` require the exact live selected non-MP4 format and reviewed ABI; mutations require the actual open idle window, expanded Video Settings and Create Video. Supported controls: WEBM codec VP8/VP9, quality 4..63/0..63, deadline Best/Good/Realtime, VP8 bitrate validated by native ValidateBitrate; GIF FFmpeg/Gifski, FFmpeg colors 8/16/32/64/128/256 and dithering None/Bayer/FloydSteinberg, Gifski quality/motionQuality/lossyQuality 1..100; MOV six ProRes profiles; WEBP quality 0..100; AVIF Libaomav1/Libsvtav1 and quality 0..63; MKV GOP 1..300 and slices 4/6/9/12/16/24/30. Shared rotation accepts None/CW90/CW180/CW270; Rev95 requalified the shared field through each format without duplicate matrix credit. Single-option codec controls are read-only. Native OnGUI clamps VP8 quality after switching from VP9. Native GetArguments and GIF GetArgumentsPaletteGen receive fixed inert placeholders and return diagnostic strings only; no process launch or encoding.
- `audioState` reads native registered provider counts, selected codec/sample rate, presets and exact container compatibility via reviewed native ContainerSupportsAudio and CodecCompatibleWithContainer. `setAudioExpanded(value)` and `setIncludeAudio(value)` honor actual open/idle/Create Video/expanded dependencies; geometry readback verifies section and include toggle. Installed runtime has zero audio providers, so sample rate/codec/provider mutation is not exposed or credited. MP4 AAC/AC3/Opus, WEBM Opus/Vorbis, MOV AAC/AC3, MKV all five codecs; GIF/WEBP/AVIF no audio. No provider invocation, audio stream or muxing.
- FocusConfig + KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR=r21.2-compatible with KKSTUDIOSOCKET_VERIFY_VIDEOEXPORT_FORMATS=1 and KKSTUDIOSOCKET_VERIFY_VIDEOEXPORT_AUDIO=1 enables the new regressions.
## Rev96 - Disposable VideoExport recording fixture

- `videoExport.recordingState` reads native recording/generating/armed, frame/limit, recording time, progress, stop request, capture timing, target camera and owned fixture state. `fixtureCameraState(objectId)` is opt-in and reports the exact stock Cube camera/renderer geometry, layer, clipping and viewport projection.
- `configureFixtureOutput(objectId)`, `startFixtureRecording(objectId)`, `stopFixtureRecording`, and `restoreFixtureOutput` are explicitly bounded fixture actions, not unrestricted recording controls. Start requires KKSTUDIOSOCKET_VIDEOEXPORT_TEST_ROOT, an existing dedicated kkss-videoexport-fixture-* directory with empty frames/output subdirectories, no reparse points, exact native ConfigEntry output readback, an isolated root stock Cube (group/category 0, catalog ID 1), no map/background/frame, an active camera-visible renderer within viewport and clip bounds, open idle VideoExport, finite Frames 1..60, equal capture/export FPS 12..60, Built-in PNG 1x Normal/Immediate, default dynamic-bone policy, disabled parallel encoding/audio/Close Studio, and resolution <=1920x1080. Video output is limited to software H264 MP4 without rotation, unresized or 640x360. Stop calls native StopRecording only for an active owned matching recording timestamp. No client-supplied arbitrary file paths.
- FocusConfig + KKSTUDIOSOCKET_BEPIS_EXPECTED_PAIR=r21.2-compatible + KKSTUDIOSOCKET_VERIFY_VIDEOEXPORT_RECORDING=1 and a fresh explicit fixture root enable the recording fixture. Independent Pillow decoding checks actual PNG dimensions, count, SHA256 and nonuniform pixels; independent ffprobe and FFmpeg decode check actual MP4 codec/frame count/FPS/duration/dimensions and nonuniform pixels. Captured media stays in ignored bin fixture folders, not in Git. Original paths, timing, camera, settings and test-owned scene restored; runner separately restores exact snapshots. Does not qualify arbitrary scene capture, unbounded recording, armed-on-click, other encoders, audio or all capture modes.
## Rev97 - BetterSceneLoader native window lifecycle

- `betterSceneLoader.state`, `open`, `close`, and `closeButton` support only the exact reviewed KK BetterSceneLoader 1.1.1.1 binary from the official 2025-10-31 KeelPlugins release. The adapter resolves the actual loaded BepInEx instance, SceneGrid/ImageGrid, canvas and toolbar subject; the DLL SHA256 is pinned once per assembly. Open/close uses native toolbar OnNext; closeButton invokes the exact Draggable/CloseButton event and requires active/interactable state. Independent native canvas/toolbar/geometry readback and idempotence tested.
- No user scene paths, thumbnail payloads, file mutations or arbitrary scene selection are exposed. Category, filter, sorting, refresh, row hover/load/import/delete, confirmation, save, scroll, drag and configuration controls are inventoried but not yet implemented or qualified. Use disposable owned scene fixtures before testing these operations.
- KKSTUDIOSOCKET_VERIFY_BETTER_SCENE_LOADER=1 enables the focused window/registry regression; the runner snapshots its config whenever the DLL is installed.
## Rev98 - BetterSceneLoader owned scene fixture and settings

- `configState`, `setConfig(name,number|option|value)`, `setAutoClose(value)` read and mutate the exact native ConfigEntry and Toggle. Whitelist columnAmount (integer 1..12), scrollSensitivity (1..10), left/bottom/right/top (0..1 with opposing-anchor order), margin (0..200), defaultSort (DateDescending/DateAscending/SizeDescending/SizeAscending) and confirmDelete (boolean). Native RectTransform/ScrollRect/AutoGridLayout readbacks establish actual layout changes; Auto Close uses the native toggle callback.
- `fixtureState`, `selectFixtureCategory`, `restoreFixtureCategory`, `setFixtureSort(option)`, `refreshFixture`, `hoverFixtureRow(row,itemKey,name)`, `fixtureScrollState`, `setFixtureScroll(number)` require a runner-created direct scene directory from KKSTUDIOSOCKET_BETTER_SCENE_FIXTURE, exact KKStudioSocket_Fixture_<32 hex> name, no reparse points, bounded ordinary KKStudioSocket_<32 hex>.png files and exact native category. Root restoration is allowed only from this fixture. No user scene names or paths are returned. Rows are qualified by actual pointer-enter event, native currentButton/currentPath, expected filename and SHA256 (name), and options/info parent readback. Wait for the native loading count to reach zero. Scroll requires actual overflow and checks native normalized position and content displacement.
- `loadFixture`, `importFixture`, `requestFixtureDelete`, `resolveFixtureDelete` additionally require value:true, complete current objectIds, empty map/background/frame, at most eight stock root Cube objects, no active native scene operation/modal, exact selected row/name/hash and valid native scene header. Load/import use the actual native button callbacks. Deletion requires native Confirm Delete enabled; resolveFixtureDelete(option=yes|no) invokes the actual confirmation button only for the matching active row. Immediate native deletion without the confirmation dialog is deliberately not exposed. These are fixture-only operations, not general user scene management.
- KKSTUDIOSOCKET_VERIFY_BETTER_SCENE_LOADER=1 and KKSTUDIOSOCKET_VERIFY_BETTER_SCENE_FIXTURE=1 enable the regression on fresh native saves. Verified date/size ordering, refresh, layout, three scroll positions, native load/auto-close, import preserving original ID, confirmation/cancel and deletion of only an owned fixture. Category filter, native Save, Folder, Drag header and generic residual UI remain unqualified. Native Save callback writes the default scene folder regardless of the selected subcategory; do not invoke it on user data.
## Rev99 - BetterSceneLoader header controls and scoped native Save

- `openFixtureFilter`, `fixtureFilterState`, `setFixtureFilter(option=fixture|empty)`, `clearFixtureFilter`, `closeFixtureFilter` operate on the actual native category dropdown clone. Only the exact owned fixture label or empty input is accepted; unrelated persisted filter terms are not exposed or overwritten. Native InputField and Clear callbacks update actual active item counts; clear and close restore state.
- `fixtureDragState` and `dragFixtureHeader(vector=[dx,dy])` require a selected owned fixture and reviewed native MovableWindow with matching panel. Each finite component is bounded to 100 screen pixels. Invoke actual pointer-down, drag, pointer-up callbacks, adjusting only the gesture-local cached mouse origin because native OnDrag reads Input.mousePosition. Verify actual displacement, pointer release and restoration of the original camera-control delegate; no global mouse or keyboard simulation.
- `fixtureSaveState` exposes the native button identity, palette/scene state and exact Harmony patch inventory. `saveFixture(row,objectIds,option=palette-open|palette-closed,value=true)` invokes the actual plugin SaveButton callback. It requires the selected non-root owned fixture and the existing bounded root-Cube scene preflight. Reuses the native timestamp serializer transaction, retains the native notification and patch allowlist, stages outside the scene root and publishes a unique owned PNG filename without overwrite. Refresh the native grid after saving and wait until loading is zero. The ordinary native timestampSave route retains its active System tab guard; the plugin route uses the actual Studio SystemButtonCtrl even when that tab is hidden. The reviewed BepisPlugins r21.2 ExtensibleSaveFormat and Sideloader patch MVIDs are allowed alongside the previous exact layouts.
- `openFixtureFolder(value=true)` invokes the actual native FolderButton only for the selected owned fixture. Independent Shell COM verified the exact Explorer directory; the regression closes only the newly opened exact fixture window after requiring an empty initial Explorer window set.
- All four controls have bounded fixture evidence; generic unmapped plugin scope remains unqualified. No general user scene write or delete capability was added.
## Rev100 - Timeline root transform editor qualification

- Opt-in `KKSTUDIOSOCKET_VERIFY_TIMELINE_ROOT_EDITOR=1` with FocusTimeline adds an independent Cube/Folder fixture regression. All six root track combinations verify five presets, copy/paste/invert, interior point insertion, exact row/time selection, native time/value/tangent callbacks, removal, current value/time capture and occupied-time rejection.
- Position, rotation and Cube scale are checked against both the native ChangeAmount model and the actual Unity guide transform. For rotation the test uses a single-axis quaternion interpolation fixture. Folder scale is model-only: installed AddObjectFolder.Load sets enableScale=false, and the live folder localScale remains [1,1,1]. Do not claim geometric folder scaling or force-enable the native guide.
- The official missing TimelineFlowControl candidate was reviewed but not installed. Complete KK_Plugins stable history (270 releases) identifies v249's matching KK asset; direct HTTPS download and API size 17038 verified, official API provides no digest. Its archive and DLL hashes differ from the existing locally staged same-version bundle. Retain both provenance records; dependency-overlay verification is required before deployment.
## Rev101 - Official Timeline Flow Control Logic and fixture-only editor

- Installed exact official KK_Plugins v249 TimelineFlowControl asset (plugin 1.0, assembly 1.0.0.0, MVID 1c692839-bcc0-45a6-af1d-c6317b08cf25, DLL SHA256 A953A9EB50FF16E0960B651F543FB453089AB7065FFA60AFE88F98D8A6C69D6A). Candidate-only Cecil member/type resolution against exact installed dependencies had no unresolved references. Added only one previously absent DLL using the existing hash-checked rollback transaction. Live plugin discovery confirms both dependencies satisfied (Timeline 1.6, KKAPI 1.48.1).
- `timeline.flowState` observes unique registered Flow Control/Command model, flow track count and native editor visibility. Only the test-owned bound command exposes its label/text/condition; arbitrary user command values are not returned.
- `createFlowFixture(number,value=true)`, `setFlowFixtureLabel(trackId,number,name,value=true)`, `closeFlowFixtureEditor(trackId,number,value=true)`, `removeFlowFixture(trackId,number,value=true)` require the explicit process-local KKSTUDIOSOCKET_VERIFY_TIMELINE_FLOW=1, paused Timeline, empty scene, no other tracks, exact native plugin version/MVID and exact owned track/key reference. Native AddInterpolable/AddKeyframe invoke the real Flow GetCurrentValue and open the bound editor. Native IMGUI label input directly writes Param1; the adapter validates and writes only KKStudioSocket_Flow_Label or KKStudioSocket_Flow_Restored and sets the same native changed flag. Native close disables its exact editor, and removal uses the native track callback. Generic Timeline supported-track mutations are not expanded to Flow commands.
- FocusTimeline regression with both Flow and root editor flags verifies seven Flow groups and 79 total. The first run failed only because nullable properties are omitted by JSON serialization; the fixture cleanup passed, and the corrected assertion uses get. Other command types, conditions, variable editing/execution, help/undo, geometry, playback, and persistence remain unqualified. No arbitrary user command execution or scene editing capability is claimed.
### Runtime Unity Editor 6.3.2.2

The `runtimeUnityEditor` adapter exposes only native window visibility. The exact installed BepInEx 5 and Core MVIDs are required; the adapter uses the official `Show` property and checks the actual taskbar enabled state. `state` returns shown, taskbarEnabled, settled, repaintFrame, taskbarDrawn (when settled), drawFrame, observationPending and read-only hotkey. `setVisible` requires boolean value. Poll state until settled; native Core.OnGUI and Taskbar.DrawTaskbar Repaint observations are recorded independently in the same frame. Observations complete once corroborated or expire after 60 frames; fresh settled state is reused. No hotkey mutation, simulated key press, object inspection, arbitrary reflection invocation or script execution is exposed. Object Browser search remains unqualified.

### Rev110 - Expanded ordinary Base catalog and scene persistence

The opt-in ordinary item regression now covers twenty exact Base/Furniture root-leaf identities, with eight added Base entries (1/6/653, 654, 656, 658, 660; 1/8/671, 894, 899). The existing catalog manifest, bundle/file-name and root/leaf visibility guards remain unchanged. `KKSTUDIOSOCKET_VERIFY_SCENE_BASE=1` selects exact Stone Floor 1 (1/6/656, o_koi_stu_yuka_00_01) in the native scene browser regression. This is mutually exclusive with the existing furniture fixture and other scene variants. Verify native catalog identity after load/import, live guide transforms and independent renderer visibility. No new public action or generic asset support.

### Rev113 - NodesConstraints window geometry

`nodesConstraints.windowGeometry` requires the exact reviewed 1.7 MVID and an open window. Returns position, current native rect size, screen, settled, repaintFrame, rectFrame, guiOrigin, observationPending, repaintSize, observedScreen and observationAge. Native GUILayout.Window can return different dimensions on Layout and Repaint. Only the position is correlated across these events; the Repaint origin and final Repaint rect must be observed in the same frame. `moveWindow` accepts a two-element finite nonnegative screen position, requires fresh settled observation and idle input, and bounds changed axes by the larger native extent. Existing overflow on an unchanged axis is not enlarged. The native rect is written with unchanged dimensions, and the test verifies independent origin movement and restoration. No physical drag, resize or positive vertical-movement claim.

### Rev114 - Official HSPlugins r2.26.1 compatibility

NodesConstraints 1.7.1 is supported alongside 1.7. The geometry adapter accepts only the reviewed MVIDs 34c752d4-b953-4853-bd92-5c4c8b761842 and 39b552fa-75a7-424c-92eb-f54310876d44. The 1.7.1 runtime suite requalifies the existing native constraints, draft, advanced channels, lifecycle, persistence and window position functions. VideoExport 2.1.2 official SHA256 36853A2840666FDCB09B5F2D338D78872331E3CE49BF0091D94AD88D4EFE07CB is accepted only with the existing reviewed Screencap 21.2 SHA256. Its official Resolution360Width helper reads ConfigEntryBase.BoxedValue and converts it to Int32, superseding the previous locally patched 2.1.1 pair without removing rollback compatibility. Runtime tests requalify the existing settings and bounded stock-cube recording scope, not unrestricted capture or audio muxing. Original evidence remains linked alongside the fresh test files.

### Rev115 - Reviewed HSPlugins r2.26.1 ABI refresh

Timeline toolbar accepts the two reviewed 1.6 MVIDs (cc6450b1-ad5e-4cfc-b0ff-39d17d797d42 and 78304730-e517-4c2d-897e-20a86b104fd6); the current build requalifies 148 existing matrix rows. The destroyed-light hook is installed but was not exercised in the new runtime, so its historical evidence is retained and the row remains pending current-build verification. Native guide scale drag accepts the reviewed KKUS transpiler MVIDs ff124b89-f861-41f6-977d-21d281cab80d and 2b7a2674-dc51-41e5-99e6-f1de94e514e6, preserving exact owner/type/method checks. FK item provenance permits the exact Sideloader 21.2 resolver MVID be90ecca-2146-4f28-9977-beb93d5476c1 alongside the older reviewed MVID; its signature, resolver helpers and property getter IL were compared before adding the new pin. KKPE 2.22.1 startup and guard installation are verified, not Pose Editor control coverage.
