# Apple Picker: Unity 6 project and scene-setup guide

This folder is a complete **Unity 6.3 LTS (6000.3.26f1)** project of the Apple Picker prototype from Jeremy Gibson Bond's *Introduction to Game Design, Prototyping, and Development* (3rd ed., 2023, Chapter 29 "Apple Picker"; Chapter 28 in the 2nd ed.), built on the **Universal 3D** (URP) template.

## Quick start

- **Play:** double-click `Play Apple Picker.bat` (or run `Builds/Windows/Apple Picker.exe`). Click to start, move the mouse to steer the three baskets, Esc quits. Keep the whole `Builds/Windows` folder together; Windows 10/11, 64-bit.
- **Open in Unity:** Unity Hub > Projects > Add > Add project from disk > this folder, with editor 6000.3.26f1. Open `Assets/_Scenes/__Scene_0` and press Play.
- **Rebuild everything from code:** the **Apple Picker** menu in the Unity Editor (`Assets/Editor/ApplePickerBuilder.cs`) runs *1. Set up project* (tag, layers, collision matrix, fonts, player settings), *2. Build scene* (textures, materials, models, prefabs, scene, UI) and *3. Build Windows player*.

```
applepicker/
  README.md                    this guide
  Assets/__Scripts/            the textbook's six scripts (unchanged except the Unity 6 input switch)
    AppleTree.cs               moves the tree, drops apples
    Apple.cs                   reports a missed apple
    Basket.cs                  follows the mouse, catches apples
    ApplePicker.cs             game manager on the Main Camera: baskets, misses, restart
    ScoreCounter.cs            current score (TextMeshPro text)
    HighScore.cs               high score, saved in PlayerPrefs
  Assets/__Scripts/Polish/     art & feedback pass, not in the textbook (see below)
  Assets/Editor/               ApplePickerBuilder.cs: builds the project from code
  Assets/_Scenes/__Scene_0     the game scene
  Assets/_Prefabs/             Apple, Basket
  Assets/Fonts/                Fredoka (SIL Open Font License, see OFL.txt)
  Builds/Windows/              playable Windows build
```

**Testing status.** The project has been built and played in Unity 6.3 LTS (6000.3.26f1) on Windows: catching, scoring, losing baskets, the game-over reload and the saved high score all work. The Windows build shows "For educational use only" in the corner because it was made with an educational Unity licence.

## Art and feedback pass (beyond the textbook)

The textbook's prototype is grey-box: primitives, no sound, and an instant restart. This project keeps the book's six scripts and values, and adds a separate polish layer that watches them instead of changing them (Sections 2.6 and 2.7 of the Apple Picker analysis):

| Script (`Assets/__Scripts/Polish/`) | What it adds |
|---|---|
| `GameFlow.cs` | Start screen and game-over screen (final score, best score). Pauses the game (`Time.timeScale = 0`) until the player clicks; notices the book's scene reload and shows the result instead of restarting at once. Esc quits. |
| `GameFeedback.cs` | Catch: particle burst, "+100" popup, pop sound. Miss: screen shake, red flash, thud. New best score: "New best!" and a chime. Detects misses when `ApplePicker.basketList` gets shorter. |
| `BasketFX.cs` | On the Basket prefab next to `Basket.cs`: reports catches and squashes the basket. |
| `ProceduralAudio.cs` | Synthesises the four sound effects at start-up, so there are no audio files. |
| `Ambient.cs` | Drifting clouds and a gently swaying canopy. |
| `AutoCapture.cs` | Development builds only: `-capture <folder>` plays a scripted session and saves screenshots. |

The visuals are built from code in `ApplePickerBuilder.cs`: an orchard at golden hour with a gradient sky, layered hills, clouds and a grass band; a leafy tree; glossy apples with stems and leaves; wicker baskets with a tapered mesh; warm sunlight with soft shadows; URP post-processing (bloom, colour grading, vignette); and a rounded Fredoka UI. The gameplay objects keep the book's colliders, Rigidbodies, tag, layers and positions. The AppleTree in the scene uses the tuned values from the playtest step (speed 10, edge 24, chance 0.02, delay 0.5); the script defaults are unchanged.

The steps below are the manual, textbook-style way to rebuild the grey-box prototype in a fresh project.

---

## What differs from the textbook

The book targets Unity 2020.3 LTS. The scripts keep the 3rd edition's class names, field names, default values and method names (`AppleMissed`, `TRY_SET_HIGH_SCORE`), and its Inspector headers `[Header("Inscribed")]` / `[Header("Dynamic")]`. These are the Layered Tetrad terms: *inscribed* values are set by the designer before play, and *dynamic* values change during play. Apart from comments and unused lines, only these things change:

| Topic | Book (Unity 2020.3) | This project (Unity 6.3 LTS) | Why |
|---|---|---|---|
| Score text | UI `Text` (now "Legacy") | **TextMeshPro** (`TMP_Text` in the `TMPro` namespace) | TextMeshPro is Unity's default UI text, and it ships inside the uGUI package. |
| Mouse position in `Basket.cs` | `Input.mousePosition` | `#if ENABLE_INPUT_SYSTEM` reads `Mouse.current.position.ReadValue()`; `#else` keeps `Input.mousePosition` | New Unity 6 projects use the Input System package. In those projects `Input.mousePosition` throws an `InvalidOperationException` every frame. **This is the only code added beyond the book.** |
| Template | 3D (Built-in Render Pipeline) | **Universal 3D** (URP) | Unity recommends URP for new projects. Built-in is deprecated from Unity 6.5. |
| Material colour | Albedo | **Base Map** colour swatch | URP Lit shader |
| Camera background | Clear Flags | **Environment > Background Type** | URP camera Inspector |
| Build window | File > Build Settings | **File > Build Profiles** | Unity 6 |
| Layer Collision Matrix | Project Settings > Physics | **Project Settings > Physics > Settings > Shared** | Unity 6.3 layout |
| `resetHighScoreNow` checkbox in `HighScore` | present | **left out** | Not needed to play. Use Edit > Clear All PlayerPrefs instead (step 13). |

The scripts also compile in **Unity 2022.3 LTS**, the version the book's author recommends for following the book in 2026. On 2022.3, use the template "3D" or "3D (URP)", **File > Build Settings** instead of Build Profiles, and **Project Settings > Physics** for the matrix. With the Built-in pipeline, colours are set under **Albedo** and the camera background under **Clear Flags = Solid Color**.

---

## 1. Install Unity

1. Download **Unity Hub** from <https://unity.com/download> and sign in with a Unity ID. When the Hub asks for a licence, choose **Unity Personal** (free for individuals and organisations with up to US$200,000 in annual revenue and funding).
2. Go to Hub > **Installs** > **Install Editor** and pick **Unity 6.3 LTS (6000.3.x)**.
3. Modules (on the install dialog, or later through **Installs > Manage (gear icon) > Add modules**):
   - **Microsoft Visual Studio Community** (optional), a script editor.
   - **Web Build Support**, needed only for the Web build in step 15.
   - Windows builds use the Mono scripting backend. Check that the module list shows Windows build support as installed. *Windows Build Support (IL2CPP)* is not needed.

## 2. Create the project and add the scripts

1. Hub > **Projects** > **New project**.
2. Editor version: **6000.3.x**. Template: **Universal 3D**. Click **Download template** if the Hub asks.
3. Project name: **Apple Picker**. The book suggests adding your own name, e.g. "Apple Picker - Your Name". Choose a location, then click **Create project**.
4. In File Explorer, copy this folder's **`Assets/__Scripts`** folder into the new project's `Assets` folder. Unity imports and compiles the scripts, and the Console should show **no red errors**.
5. Leave **Edit > Project Settings > Player > Other Settings > Active Input Handling** as it is. `Basket.cs` works with all three options: *Input Manager (Old)*, *Input System Package (New)* (the Unity 6 default) and *Both*.

## 3. Folders and scene

1. In the Project window, create the folders **`Assets/_Materials`** and **`Assets/_Prefabs`** (right-click > Create > Folder). `Assets/__Scripts` is already there. The underscores sort the folders to the top. This is our naming convention, and it matches the folders used in the book's later chapters.
2. Open `Assets/Scenes/SampleScene` and rename it to **`__Scene_0`** (two underscores, as in the book's Appendix A). The name must match `SceneManager.LoadScene("__Scene_0")` in `ApplePicker.cs` exactly.
3. Save with **Ctrl+S**. Save often from here on.

## 4. Game view and Main Camera

1. In the **Game** tab, open the aspect/resolution dropdown and choose **Full HD (1920x1080)**.
2. Select **Main Camera** and set:

| Setting | Value |
|---|---|
| Tag | **MainCamera** (the default; `Camera.main` returns null without it) |
| Transform Position | **(0, 0, -10)** |
| Transform Rotation | (0, 0, 0) |
| Projection | **Orthographic** |
| Size | **16** |
| Environment > Background Type | **Solid Color** |
| Environment > Background | dark blue **#1F3B73** (our choice) |

With an orthographic size of 16, the camera shows y from -16 to +16. At 16:9 it shows x from about -28.4 to +28.4.

3. Leave the **Directional Light** as it is. The template's **Global Volume** (if your scene has one) adds tonemapping and vignette. You can untick it for flat, textbook-like colours. This is optional.

## 5. Materials

In `Assets/_Materials`, use **Assets > Create > Material** (or right-click > Create > Material) four times. For each one, set the **Base Map** colour swatch under Surface Inputs. These colours are our choices:

| Material | Base Map colour |
|---|---|
| **Mat_Wood** | brown **#6B4226** |
| **Mat_Leaves** | green **#2E8B3A** |
| **Mat_Apple** | red **#D62828** |
| **Mat_Basket** | yellow **#E8B83A** |

To apply a material, drag it from the Project window onto the object in the Hierarchy or the Scene view.

## 6. Build the objects from primitives

### 6.1 AppleTree (stays in the scene)

1. **GameObject > Create Empty**. Name it **AppleTree** and set Position **(0, 10, 0)**, Rotation (0, 0, 0), Scale **(2, 2, 2)**.
2. Right-click **AppleTree** in the Hierarchy > **3D Object > Cylinder**. This creates the cylinder as a child. Name it **Trunk** and set local Position **(0, 0, 0)**, Rotation (0, 0, 0), Scale **(1, 1, 1)**. Material: **Mat_Wood**. Keep its Capsule Collider.
3. Right-click **AppleTree** > **3D Object > Sphere**. Name it **Leaves** and set local Position **(0, 0.75, 0)**, Rotation (0, 0, 0), Scale **(3, 2, 3)**. Material: **Mat_Leaves**. Keep its Sphere Collider.
4. Select **AppleTree** and choose **Add Component > Rigidbody**. Set **Use Gravity: off** and **Is Kinematic: on**. The script moves the tree through `transform.position`, and a kinematic Rigidbody tells the physics engine that these colliders move.

The parent's scale of 2 doubles everything. In world units the trunk is 4 tall (y 8 to 12), and the leaves are 6 wide and 4 tall, centred at y 11.5.

### 6.2 Apple (becomes a prefab)

1. **GameObject > 3D Object > Sphere**. Name it **Apple** and set Position (0, 0, 0), Scale **(1, 1, 1)**. Material: **Mat_Apple**. Keep its Sphere Collider.
2. **Add Component > Rigidbody** and keep the defaults: Mass 1, **Use Gravity: on**, **Is Kinematic: off**. The apple must be non-kinematic. Unity only sends `OnCollisionEnter` to the basket when one of the two colliders has a non-kinematic Rigidbody.

### 6.3 Basket (becomes a prefab)

1. **GameObject > 3D Object > Cube**. Name it **Basket** and set Position (0, 0, 0), Scale **(4, 1, 4)**. Material: **Mat_Basket**. Keep its Box Collider.
2. **Add Component > Rigidbody**. Set **Use Gravity: off** and **Is Kinematic: on**. The script moves the basket, not physics.

## 7. Tag and physics layers

1. Go to **Edit > Project Settings > Tags and Layers**.
   - **Tags**: click **+**, type **`Apple`** (capital A, exactly this spelling), and click Save. `ApplePicker.cs` calls `FindGameObjectsWithTag("Apple")`, which throws a `UnityException` if the tag does not exist.
   - **Layers**: type **AppleTree**, **Apple** and **Basket** into three empty **User Layer** slots. The book's projects use slots 8, 9 and 10. The slot number does not matter, because no script uses it.
2. Assign the tag and layers in the Inspector:
   - **AppleTree**: set Layer to **AppleTree**, then answer **Yes, change children**.
   - **Apple**: set Tag to **Apple** and Layer to **Apple**.
   - **Basket**: set Layer to **Basket** (no tag).
3. Go to **Edit > Project Settings > Physics > Settings > Shared > Layer Collision Matrix** and **untick** these two pairs:
   - **AppleTree x Apple**
   - **Apple x Apple**

   Leave every other box ticked, especially **Apple x Basket**, or nothing can be caught.

Why this matters: each apple spawns at the tree's centre, inside the Trunk and Leaves colliders. Without these two unticked pairs, the tree's colliders would push new apples out sideways, and falling apples would bounce off each other.

## 8. Attach the scripts

Drag each script from `Assets/__Scripts` onto its object, or use **Add Component** and type the name.

| Script | Goes on |
|---|---|
| `AppleTree` | **AppleTree** (the parent, not Trunk or Leaves) |
| `Apple` | **Apple** |
| `Basket` | **Basket** |
| `ApplePicker` | **Main Camera** |
| `ScoreCounter`, `HighScore` | the two UI texts (step 10) |

## 9. Prefabs and Inspector fields

1. Drag **Apple** from the Hierarchy into `Assets/_Prefabs`, then delete Apple from the Hierarchy.
2. Drag **Basket** into `Assets/_Prefabs`, then delete Basket from the Hierarchy. `ApplePicker` creates the baskets when the game starts.
3. *Optional, as in the book:* drag **AppleTree** into `Assets/_Prefabs` too, and **keep it in the scene**. Values you then change on the scene copy show as overrides (bold labels). **Overrides > Apply All** copies them into the prefab.
4. Fill in the Inspector fields. Do this outside Play mode, because changes made during Play are lost when you stop.

| Object > Script | Field | Value |
|---|---|---|
| AppleTree > AppleTree | Apple Prefab | drag **Apple** from `_Prefabs` |
| | Speed / Left And Right Edge / Change Dir Chance / Apple Drop Delay | leave the defaults **1 / 10 / 0.1 / 1** for the first test, and tune them in step 14 |
| Main Camera > ApplePicker | Basket Prefab | drag **Basket** from `_Prefabs` |
| | Num Baskets / Basket Bottom Y / Basket Spacing Y | **3 / -14 / 2** (the defaults) |

## 10. UI: score and high score (TextMeshPro)

1. Choose **GameObject > UI > Text - TextMeshPro**. Depending on your 6.x version, the menu may read *UI (Canvas)* and the item *TextMesh Pro - Text*. Unity adds a **Canvas** and an **EventSystem**.
2. The first time, the **TMP Importer** window appears. Click **Import TMP Essentials** and close the window. If you missed it, use **Window > TextMeshPro > Import TMP Essential Resources**.
3. Rename the text object **`ScoreCounter`**, spelled exactly like this, because `Basket.cs` finds it with `GameObject.Find("ScoreCounter")`. Then:
   - **Add Component > ScoreCounter** on the same object. The script reads the text component next to it.
4. Right-click **Canvas** > **UI > Text - TextMeshPro** again and rename the new object **`HighScore`**. Then:
   - **Add Component > HighScore** on the same object.
5. Set both texts as follows:

| Setting | ScoreCounter (top-right) | HighScore (top-centre) |
|---|---|---|
| Rect Transform Anchors Min / Max | (1, 1) / (1, 1) | (0.5, 1) / (0.5, 1) |
| Pivot | (1, 1) | (0.5, 1) |
| Pos X, Pos Y | **-16, -9** | **0, -9** |
| Width x Height | **384 x 48** | **512 x 48** |
| Text Input | `0` | **`High Score: 1,000`** |
| Font Style | **B** (bold) | **B** (bold) |
| Font Size | **36** | **36** |
| Vertex Color | white (255, 255, 255, 255) | white |
| Alignment | **Right**, **Top** | **Center**, **Top** |

Shortcut: in the Rect Transform's anchor-presets box, hold **Shift+Alt** and click top-right or top-centre. This sets the anchor, pivot and position together. Then type the Pos and size values.

`HighScore.cs` rewrites its text only when a saved high score exists or is beaten. On the very first run, the placeholder `High Score: 1,000` is what the player sees, so it must match the starting high score. The book puts the high score top-left; this project centres it.

## 11. Scene list

Open **File > Build Profiles** (Ctrl+Shift+B) and look at **Scene List**. **`Scenes/__Scene_0`** must be listed and ticked. If it is not, click **Add Open Scenes**. Otherwise `SceneManager.LoadScene("__Scene_0")` fails when the last basket is lost. Save the scene.

## 12. Finished scene

```
__Scene_0
  Main Camera        Camera (Orthographic, Size 16), ApplePicker      tag MainCamera
  Directional Light
  Global Volume      (template; optional)
  AppleTree          Rigidbody (kinematic), AppleTree                 layer AppleTree
    Trunk            Cylinder, Capsule Collider, Mat_Wood             layer AppleTree
    Leaves           Sphere, Sphere Collider, Mat_Leaves              layer AppleTree
  Canvas
    ScoreCounter     TextMeshPro - Text (UI), ScoreCounter
    HighScore        TextMeshPro - Text (UI), HighScore
  EventSystem

Assets/_Prefabs
  Apple              Sphere, Sphere Collider, Rigidbody, Apple        tag Apple, layer Apple
  Basket             Cube, Box Collider, Rigidbody (kinematic), Basket   layer Basket
  AppleTree          (optional)
```

## 13. Play-mode test checklist

Press **Play** (Ctrl+P) and check each item:

- [ ] The Console shows no red errors.
- [ ] Three baskets appear at y = **-14, -12 and -10**. They follow the mouse left and right only.
- [ ] The tree moves sideways and turns back at x = **±10**. With the default `changeDirChance` of 0.1 it also flips at random about 5 times a second (0.1 x 50 FixedUpdates per second), so it looks jittery until step 14.
- [ ] The first apple drops after **2 s**, then one every **1 s** (`appleDropDelay`), from the tree's centre. Apples fall straight through the tree and do not bounce off each other.
- [ ] Catching an apple: the apple disappears and the top-right score goes up by **100**.
- [ ] Once the score passes the high score (**1,000** on the first run), the High Score text follows it.
- [ ] Missing an apple: when it falls below y = **-20**, every apple on screen disappears and the **top** basket is removed.
- [ ] After the third miss, the scene restarts: the score is back to 0, there are three baskets again, and the high score is kept.
- [ ] Stop and press Play again: the high score is still there (saved in PlayerPrefs under the key `HighScore`).

Notes:
- `ToString("#,0")` uses the computer's region settings. With Turkish regional formats it should show `1.000` instead of `1,000`.
- To reset the high score to 1,000 for testing, use **Edit > Clear All PlayerPrefs** (present in recent Editor versions), then press Play.

## 14. Tuning (all public fields)

Change values on the **AppleTree** in the scene, outside Play mode. The suggested values are those used in two 3rd-edition student projects (Beachnewt/ApplePicker and kimariana/ApplePicker) for the book's tuning step; the book's own values could not be confirmed. Treat the suggested values as a starting point and adjust them after playtesting.

| Script | Field | Header | Default in code | Suggested | Effect |
|---|---|---|---|---|---|
| AppleTree | `applePrefab` | Inscribed | none | Apple prefab | object that is dropped |
| AppleTree | `speed` | Inscribed | **1** | **10** | tree speed in units per second; the sign is the direction |
| AppleTree | `leftAndRightEdge` | Inscribed | **10** | **24** | the tree turns at x = ±this value (at 16:9, 24 + the leaves' 3-unit radius = 27 stays inside the visible ±28.4; a 16:10 screen shows only ±25.6, so there the leaves are cut off at the turns) |
| AppleTree | `changeDirChance` | Inscribed | **0.1** | **0.02** | chance of a random flip on each FixedUpdate (50 per second); 0.02 is about 1 flip per second |
| AppleTree | `appleDropDelay` | Inscribed | **1** | **0.5** | seconds between apples; read again before each drop |
| Apple | `bottomY` | (static) | **-20** | -20 | y below which an apple counts as missed. Static fields are not shown in the Inspector, so edit `Apple.cs` to change it |
| ApplePicker | `basketPrefab` | Inscribed | none | Basket prefab | object used for each basket |
| ApplePicker | `numBaskets` | Inscribed | **3** | 3 | lives |
| ApplePicker | `basketBottomY` | Inscribed | **-14** | -14 | y of the lowest basket |
| ApplePicker | `basketSpacingY` | Inscribed | **2** | 2 | vertical gap between baskets |
| ApplePicker | `basketList` | Inscribed | empty | (do not edit) | filled in `Start()`; the last entry is the top basket |
| Basket | `scoreCounter` | none | none | (do not edit) | found in `Start()` by the name "ScoreCounter" |
| ScoreCounter | `score` | Dynamic | **0** | (do not edit) | current score |
| HighScore | `SCORE` (static property) | none | **1000** | n/a | high score, PlayerPrefs key `"HighScore"`; loaded from PlayerPrefs in `Awake()`, after which other scripts change it only through `HighScore.TRY_SET_HIGH_SCORE(int)` |

Other values are fixed in code, as in the book:
- the first drop after **2 s** (`AppleTree.Start`);
- **100** points per catch (`Basket.OnCollisionEnter`);
- the scene name **`"__Scene_0"`** (`ApplePicker.AppleMissed`);
- the object name **`"ScoreCounter"`** (`Basket.Start`);
- the tag **`"Apple"`**.

## 15. Builds

### Windows

1. Open **File > Build Profiles** and select **Windows** under Platforms. If it is not active, click **Switch Platform**.
2. Check that **Scene List** has `__Scene_0` ticked.
3. Optional: under **Player Settings**, set the Company Name and Product Name. A Windows build stores PlayerPrefs in the registry under these names.
4. Click **Build** and choose an empty folder outside `Assets`, such as `Builds/Windows`. Alternatively, click **Build and Run**.
5. Run the `.exe` named after the Product Name (`Apple Picker.exe` if you kept the project name "Apple Picker"). Keep it together with the matching `<name>_Data` folder, `UnityPlayer.dll` and the other files, and zip the whole folder to share it. The high score is saved when the game quits.

### Web (optional)

1. Install **Web Build Support** (Hub > Installs > Manage > Add modules).
2. Open **File > Build Profiles**, select **Web**, and click **Switch Platform**.
3. Apply the book's Appendix A settings under **Player Settings**:
   - Resolution and Presentation: **Default Canvas Width 1280**, **Height 720**, **Run In Background off**.
   - Publishing Settings: **Compression Format: Disabled**. A plain static web host can then serve the build without special server headers.
4. Click **Build and Run**. Unity serves the build locally and opens a browser. Alternatively, **Build** into `Builds/Web` and serve that folder with `python -m http.server`. Opening `index.html` straight from disk does not work.

Caveat: a Web build stores PlayerPrefs in the browser (IndexedDB). Unity normally saves PlayerPrefs when the game quits, but the Web platform does not support `OnApplicationQuit`, and these scripts (like the book's) never call `PlayerPrefs.Save()`. A Web build may therefore forget the high score when the tab closes. Adding `PlayerPrefs.Save();` at the end of the `SCORE` setter in `HighScore.cs` would fix it. That line is left out to stay with the book's code.

## 16. Troubleshooting

| Symptom | Likely cause | Fix |
|---|---|---|
| `NullReferenceException` in `Basket.Update` or `Apple.Update` | The camera is not tagged MainCamera, so `Camera.main` is null | Main Camera > Tag > MainCamera |
| `NullReferenceException` in `Basket.Start`, or in `Basket.OnCollisionEnter` on the first catch | No active object is named exactly `ScoreCounter` (error in Start), or that object has no ScoreCounter script (error on the first catch) | Rename the text, add the script |
| `NullReferenceException` in `ScoreCounter.Update`, or the High Score text never changes | The script is not on the same object as the TextMeshPro text | Move the script onto the text object |
| `UnityException: Tag: Apple is not defined` | The tag is missing | Step 7.1 |
| `ArgumentException: The Object you want to instantiate is null`, and no apples or no baskets | AppleTree's Apple Prefab or ApplePicker's Basket Prefab is empty | Step 9 |
| `InvalidOperationException: You are trying to read Input using the UnityEngine.Input class...` | An old copy of the book's `Basket.cs` is being used | Use this folder's `Basket.cs` |
| Apples jump sideways at the tree, or pile up | Layers or the collision matrix are not set | Step 7 |
| Apples fall through the baskets | Apple x Basket is unticked, the Apple's Rigidbody is kinematic, or the Basket's collider was removed | Steps 6 and 7 |
| Error when the last basket is lost: scene "couldn't be loaded" | The scene is not named `__Scene_0` or is not in the Scene List | Steps 3 and 11 |
| Text invisible or pink | TMP Essentials not imported | Step 10.2 |

## Sources

- Bond, J. G. (2023). *Introduction to game design, prototyping, and development: From concept to playable game with Unity and C#* (3rd ed.). Addison-Wesley. Chapter 29 "Apple Picker" and Appendix A.
- Unity 6.3 manual: Build Profiles, Scene List, Layer-based collision, PlayerPrefs. <https://docs.unity3d.com/6000.3/Documentation/Manual/>
- Unity Input System 1.18: Installation (`ENABLE_INPUT_SYSTEM`) and the Migration guide (`Mouse.current.position.ReadValue()`). <https://docs.unity3d.com/Packages/com.unity.inputsystem@1.18/manual/>
- uGUI 2.0: TextMesh Pro is included in the Editor. <https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/TextMeshPro/index.html>
