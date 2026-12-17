# SyncModules Unity Client

This is the Unity port of the JS test client `SyncModules_TUI`. It connects to the SyncModules node server, syncs modules with the other clients (JS or Unity), draws them as GameObjects, and edits them from a sidebar that copies the lil-gui sidebar of the JS client.

The JS code is the reference. Each C# library mirrors a JS library file by file, so `Stage.cs` matches `Stage.js`, `PrimitiveGUI.cs` matches `PrimitiveGUI.js`, and so on.

## How it works

```
node server ──ws──► ClientNetwork ─► ClientSession ─► ModulesRegistry (SyncModulesCs)
                                                         │
                         ┌───────────────────────────────┼─────────────────────────┐
                         ▼                               ▼                         ▼
                 ViewsRegistry (Views)           GUIRegistry (TUI)          EditorApp / tools
                 module → GameObject             module → sidebar folder    input → module edits
```

- A **module** is the shared, synced state of something: a transform, a primitive, a light, an audio source, and so on. It holds data only. It has no Unity types and does not reference UnityEngine.
- A **view** draws one module in the scene, as a GameObject with its mesh, light, audio and other components.
- A **GUI** draws one module in the sidebar, as a folder of controllers.
- User edits, made in the sidebar or in the scene through tools, change the module. The session sends the change to the server, and the other clients apply it.

### Startup: `Assets/Scripts/ClientBootstrap.cs`

`ClientBootstrap` is the only MonoBehaviour you have to set up. It ports `index.js`. `Start()` runs these steps in order:

1. `BuildLayout`: on the `UIDocument` root it builds a viewport, a sidebar (`ScrollView #sidebar`) and the ☰ toggle (`#btn-sidebar`). It also loads `Resources/Sidebar.uss`.
2. `new ClientSession()`: creates the network client and the module registry.
3. `new Stage(session, Camera.main, options)`: sets up the camera, the lights, the root for views, and the frame loop. `StageOptions.Background` is null by default, so the camera keeps its own clear settings (the Unity skybox). Set it to a color to get a solid background, for example `0xcccccc` as in JS.
4. `MouseInput` and `InputRouter`: handle picking and key bindings (`n` spawn, `Delete`, `c` duplicate, `m` mode, `p` primitive).
5. A synced `CameraModule` for this client, attached to the camera controls.
6. `EditorApp`: the editor tools.
7. `GUIController(sidebar)`: the sidebar contents. It has connection and instance folders and one folder per module, and it is wired to the session callbacks.

The inspector fields are `Url` (default `ws://localhost`), `Port` (`3000`), `ConnectOnStart`, and `SidebarWidth` (400 px, the same as JS `--sidebar-w`).

## Project layout

| Path | Role | JS counterpart |
|---|---|---|
| `Assets/Scripts/ClientBootstrap.cs` | Entry point: layout, wiring | `SyncModules_TUI/index.js`, `index.html` |
| `Assets/Scripts/EditorApp.cs` | Editor app: tools, spawn, delete, duplicate | `EditorApp.js` |
| `Assets/Scripts/GUIController.cs` | Sidebar contents: connection, instances, module creation, module folders | `GUIController.js` |
| `Assets/Libs/SyncModulesCs` | Module model: `ModuleCore`, `ModulesRegistry`, one `*Module.cs` per type. No engine references. | `SyncModules` |
| `Assets/Libs/SyncModulesApp` | Client runtime: `ClientNetwork` (socket on a background thread, events queued to the main thread), `ClientSession`, `Stage`, `InputRouter`, `MouseInput`, `Picker`, `ToolSet`, `App`, `JsonPayload` | `SyncModulesApp` |
| `Assets/Libs/SyncModulesViews` | One `*View.cs` per module type, `ViewsRegistry`, controllers (camera, transform, scene graph, GLTF/GLB/image/audio import), helpers (`Coords` for the three.js to Unity axis conversion, `ViewMaterials`, `PrimitiveMeshes`, WebP) | `SyncModulesViews` |
| `Assets/Libs/SyncModulesTUI` | lil-gui stand-in on UI Toolkit: `GUIFolder` (Foldout), `Controllers/GUIController.cs` (Text, Number, Toggle, Color, Dropdown, Button and Vector3 controllers), one `*GUI.cs` per module type, `GUIRegistry`, `FilePicker` | `SyncModulesTUI` |
| `Assets/Resources/Sidebar.uss` | Sidebar theme, close to lil-gui dark: 11px text, 40/60 label/control rows, dark inputs, `#333` left border, toggle top right | `style.css` + lil-gui CSS |
| `Assets/UI/SidebarPanelSettings.asset` | `PanelSettings` for the `UIDocument`, with the default runtime theme and constant pixel size | none |
| `Assets/Scenes/Client.unity` | The client scene: a `Client` GameObject (`UIDocument` and `ClientBootstrap`) and a `Main Camera` | `index.html` |

### Assemblies

```
SyncModulesCs  (no engine refs)
   ▲      ▲            ▲
   │  SyncModulesTUI   │
   │                   │
SyncModulesViews ◄── SyncModulesApp
 (+ InputSystem, glTFast, webp)   (+ InputSystem, Newtonsoft.Json)
```

`Assets/Scripts` has no asmdef, so it compiles into `Assembly-CSharp` and sees all four libraries, which are all auto referenced.

The required packages are `com.unity.inputsystem`, `com.unity.cloud.gltfast`, `com.unity.cloud.draco`, `com.netpyoung.webp` and `com.unity.nuget.newtonsoft-json`. URP is used, but the client doesn't depend on it.

### Adding a module type

Follow the JS layout. Add `XModule.cs` in SyncModulesCs and register it in `ModuleTypes`. Add `XView.cs` in SyncModulesViews and register it in `ViewsRegistry`. Add `XGUI.cs` in SyncModulesTUI and register it in `GUIRegistry`. Keep the names and the structure of the JS files.

## Setting up another Unity project

1. Use Unity 6 or newer. Install the packages listed above, using `Packages/manifest.json` as a reference.
2. Copy `Assets/Libs/` (the four libraries and their `.asmdef` files) and `Assets/Resources/Sidebar.uss`.
3. Copy `Assets/Scripts/`, or write your own bootstrap modelled on `ClientBootstrap`.
4. Set the active input handling to Input System, or Both, in Player settings.
5. Create a `PanelSettings` asset (Create → UI Toolkit → Panel Settings Asset). Give it the default runtime theme and set the scale mode to Constant Pixel Size.
6. In a scene:
   - Create an empty GameObject and add `UIDocument` with that PanelSettings and no source asset.
   - Add `ClientBootstrap` and set `Url` and `Port`.
   - Make sure there is a camera tagged `MainCamera`. If there is none, `Stage` creates one. The camera's clear flags are kept unless you set `StageOptions.Background`.
   - You don't need lights. `Stage` adds them.
7. Add the scene to Build Settings. Note that `Client.unity` is not in the build list of this project yet, which only has `SampleScene`.

## Running

1. Start the server from `SyncModules_Server` with `node ./index.js`. It listens on `localhost:3000`.
2. Optionally, start the JS reference client in `SyncModules_TUI` with `npx serve .`.
3. Open `Assets/Scenes/Client.unity` and press Play.
4. In the sidebar, use Connect, then join or add an instance and create modules. Changes appear in both clients.
