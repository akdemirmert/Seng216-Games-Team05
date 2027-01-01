using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.Tilemaps;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// Sets the project up from code, following the setup steps of chapters 35 and 36: layers and the Physics 2D matrix, the 256
// sprites of DelverTiles, the Tiles and palettes, the animations, the prefabs and __Scene_Dungeon. Running it again rebuilds it.
// Menu: Dungeon Delver > Build Everything / Build Windows Player.
// Batch: Unity -batchmode -projectPath <this project> -executeMethod DelverBuilder.BuildWindows -quit
public static class DelverBuilder {
    const string Art = "Assets/Art by Andrew Dennis/", Res = "Assets/Resources/", Prefabs = "Assets/_Prefabs/";
    const string Anims = "Assets/_Animations/", Palettes = "Assets/_Palettes/";
    const string ScenePath = "Assets/__Scene_Dungeon.unity";
    const string ExePath = "Builds/Windows/Dungeon Delver.exe";

    [MenuItem("Dungeon Delver/Build Everything")]
    public static void BuildEverything() {
        SetUpLayers();
        SetUpCollisionMatrix();
        SliceDelverTiles();
        foreach (string dir in new[] { Res + "Tiles_Visual", Res + "Tiles_Collision", "Assets/_Animations", "Assets/_Palettes" }) Directory.CreateDirectory(dir);
        AssetDatabase.Refresh();
        MakeTiles("DelverTiles", "Tiles_Visual", "Palette_Visual", 16);
        MakeTiles("CollisionTiles", "Tiles_Collision", "Palette_Collision", 4);

        GameObject key = MakeKey(), health = MakeHealth(), grapplerPickUp = MakeGrapplerPickUp();
        GameObject lockedDoor = MakeLockedDoor(), skeletos = MakeSkeletos(health), grappler = MakeGrappler();
        MakeScene(key, grapplerPickUp, lockedDoor, skeletos, grappler);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        PlayerSettings.companyName = "Group 5";
        PlayerSettings.productName = "Dungeon Delver";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;      // 16:9 like the chapter's Full HD Game pane
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        AssetDatabase.SaveAssets();
        Debug.Log("[DD] project set up");
    }

    [MenuItem("Dungeon Delver/Build Windows Player")]
    public static void BuildWindows() {
        BuildEverything();
        Build(ExePath);
    }

    static void Build(string path, params string[] defines) {
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { ScenePath }, locationPathName = path, target = BuildTarget.StandaloneWindows64, extraScriptingDefines = defines,
        });
        Debug.Log("[DD] Build " + report.summary.result + ": " + path + " (" + report.summary.totalErrors + " errors)");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    // ------------------------------------------------------------------ project settings
    static void SetUpLayers() {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

        // From back to front
        string[] sorting = { "Ground", "Default", "Enemies", "Grappler", "Dray", "Items" };
        SerializedProperty list = tm.FindProperty("m_SortingLayers");
        list.arraySize = sorting.Length;
        for (int i = 0; i < sorting.Length; i++) {
            SerializedProperty layer = list.GetArrayElementAtIndex(i);
            layer.FindPropertyRelative("name").stringValue = sorting[i];
            layer.FindPropertyRelative("uniqueID").longValue = sorting[i] == "Default" ? 0 : 3500 + i;
            layer.FindPropertyRelative("locked").boolValue = false;
        }

        string[] physics = { "Ground", "Enemies", "Dray", "Items", "Grappler", "GrapTiles" };
        SerializedProperty layers = tm.FindProperty("layers");
        for (int i = 0; i < physics.Length; i++) layers.GetArrayElementAtIndex(6 + i).stringValue = physics[i];
        tm.ApplyModifiedPropertiesWithoutUndo();
    }

    // Only these pairs of layers collide
    static void SetUpCollisionMatrix() {
        string[] pairs = {
            "Default-Default", "Default-Ground", "Default-Enemies", "Default-Dray", "Default-Items", "Default-Grappler",
            "Ground-Ground", "Ground-Enemies", "Ground-Dray", "Enemies-Dray", "Enemies-Grappler", "Dray-Items", "Items-Grappler", "Grappler-GrapTiles",
        };
        int[] named = Enumerable.Range(0, 32).Where(i => LayerMask.LayerToName(i) != "").ToArray();
        foreach (int a in named) {
            foreach (int b in named) {
                string x = LayerMask.LayerToName(a), y = LayerMask.LayerToName(b);
                Physics2D.IgnoreLayerCollision(a, b, !pairs.Contains(x + "-" + y) && !pairs.Contains(y + "-" + x));
            }
        }
        EditorUtility.SetDirty(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/Physics2DSettings.asset")[0]);
    }

    // ------------------------------------------------------------------ sprites and tiles
    // 256 sprites of 16 x 16 pixels, numbered from the top left
    static void SliceDelverTiles() {
        var ti = (TextureImporter)AssetImporter.GetAtPath(Res + "DelverTiles.png");
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 16;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider data = factory.GetSpriteEditorDataProviderFromObject(ti);
        data.InitSpriteEditorDataProvider();
        SpriteRect[] old = data.GetSpriteRects();
        var rects = new List<SpriteRect>();
        for (int i = 0; i < 256; i++) {
            string name = "DelverTiles_" + i;
            SpriteRect known = old.FirstOrDefault(r => r.name == name);
            rects.Add(new SpriteRect {
                name = name, rect = new Rect(i % 16 * 16, 240 - i / 16 * 16, 16, 16), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f),
                spriteID = known != null ? known.spriteID : GUID.Generate(),
            });
        }
        data.SetSpriteRects(rects.ToArray());
        var names = data.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (names != null) names.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        data.Apply();
        ti.SaveAndReimport();
    }

    // A Tile for every sprite of the picture, and a palette that shows them in the same arrangement
    static void MakeTiles(string picture, string folder, string palette, int columns) {
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(Res + picture + ".png").OfType<Sprite>().ToArray();
        string palettePath = Palettes + palette + ".prefab";
        AssetDatabase.DeleteAsset(palettePath);
        GridPaletteUtility.CreateNewPalette("Assets/_Palettes", palette, GridLayout.CellLayout.Rectangle, GridPalette.CellSizing.Automatic,
                                            Vector3.one, GridLayout.CellSwizzle.XYZ);
        GameObject contents = PrefabUtility.LoadPrefabContents(palettePath);
        Tilemap map = contents.GetComponentInChildren<Tilemap>();

        AssetDatabase.StartAssetEditing();
        foreach (Sprite s in sprites) {
            string path = Res + folder + "/" + s.name + ".asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null) {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = s;
            tile.colliderType = s.name == "_" ? Tile.ColliderType.None : Tile.ColliderType.Sprite;     // "_" stands for no collision
            EditorUtility.SetDirty(tile);
            map.SetTile(new Vector3Int((int)s.rect.x / 16, (int)s.rect.y / 16 - columns, 0), tile);
        }
        AssetDatabase.StopAssetEditing();
        AssetDatabase.SaveAssets();

        PrefabUtility.SaveAsPrefabAsset(contents, palettePath);
        PrefabUtility.UnloadPrefabContents(contents);
        Debug.Log("[DD] " + sprites.Length + " tiles in " + folder);
    }

    static Sprite LoadSprite(string file, string name = null) {
        Sprite s = AssetDatabase.LoadAllAssetsAtPath(file).OfType<Sprite>().FirstOrDefault(x => name == null || x.name == name);
        if (s == null) Debug.LogError("[DD] sprite not found: " + file + " " + name);
        return s;
    }

    // ------------------------------------------------------------------ animations
    static AnimationClip MakeClip(string name, float samples, params Sprite[] frames) {
        string path = Anims + name + ".anim";
        AssetDatabase.DeleteAsset(path);
        var clip = new AnimationClip { frameRate = samples };
        var curve = new EditorCurveBinding { type = typeof(SpriteRenderer), path = "", propertyName = "m_Sprite" };
        AnimationUtility.SetObjectReferenceCurve(clip, curve,
            frames.Select((s, i) => new ObjectReferenceKeyframe { time = i / samples, value = s }).ToArray());
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    // One state per clip, named like it; the first one is where it starts
    static AnimatorController MakeAnimator(string name, params AnimationClip[] clips) {
        string path = Anims + name + ".controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        foreach (AnimationClip clip in clips) controller.AddMotion(clip);
        return controller;
    }

    // ------------------------------------------------------------------ prefabs
    static GameObject MakeSpriteObject(string name, Sprite sprite, string layer, string sortingLayer, int order) {
        GameObject go = new GameObject(name) { layer = LayerMask.NameToLayer(layer) };
        SpriteRenderer r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingLayerName = sortingLayer;
        r.sortingOrder = order;
        return go;
    }

    static Rigidbody2D AddBody(GameObject go) {
        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.gravityScale = 0;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        return body;
    }

    static GameObject Save(GameObject go) {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, Prefabs + go.name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject MakeKey() {
        GameObject go = MakeSpriteObject("Key", LoadSprite(Art + "Key.png"), "Items", "Items", 0);
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = go.GetComponent<SpriteRenderer>().sprite.bounds.size;
        box.isTrigger = true;
        go.AddComponent<PickUp>().itemType = PickUp.eType.key;
        return Save(go);
    }

    static GameObject MakeGrapplerPickUp() {
        GameObject go = MakeSpriteObject("GrapplerPickUp", LoadSprite(Art + "GrapplerIcon.gif"), "Items", "Items", 0);
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.625f, 0.375f);
        box.edgeRadius = 0.125f;
        box.isTrigger = true;
        go.AddComponent<PickUp>().itemType = PickUp.eType.grappler;
        return Save(go);
    }

    static GameObject MakeHealth() {
        Sprite a = LoadSprite(Art + "Health.png", "Health_2"), b = LoadSprite(Art + "Health.png", "Health_3");
        GameObject go = MakeSpriteObject("Health", a, "Items", "Items", 0);
        go.AddComponent<Animator>().runtimeAnimatorController = MakeAnimator("Health_Animator", MakeClip("Health", 4, a, b));
        CapsuleCollider2D capsule = go.AddComponent<CapsuleCollider2D>();
        capsule.size = a.bounds.size;
        capsule.isTrigger = true;
        go.AddComponent<PickUp>().itemType = PickUp.eType.health;
        return Save(go);
    }

    static GameObject MakeLockedDoor() {
        GameObject go = MakeSpriteObject("LockedDoor", LoadSprite(Res + "DelverTiles.png", "DelverTiles_73"), "Ground", "Ground", 10);
        go.AddComponent<BoxCollider2D>().size = Vector2.one;
        go.AddComponent<LockedDoor>();
        return Save(go);
    }

    static GameObject MakeSkeletos(GameObject health) {
        Sprite a = LoadSprite(Art + "Skeletos.gif", "Skeletos_0"), b = LoadSprite(Art + "Skeletos.gif", "Skeletos_1");
        GameObject go = MakeSpriteObject("Skeletos", a, "Enemies", "Enemies", 0);
        go.AddComponent<Animator>().runtimeAnimatorController = MakeAnimator("Skeletos_Animator", MakeClip("Skeletos", 5, a, b));
        AddBody(go);
        go.AddComponent<CircleCollider2D>().radius = 0.5f;
        go.AddComponent<InRoom>();
        Skeletos s = go.AddComponent<Skeletos>();
        s.maxHealth = 4;
        s.randomItems = new List<GameObject> { health, null, null, null };      // health every fourth time
        go.AddComponent<GridMove>();
        go.AddComponent<DamageEffect>();
        return Save(go);
    }

    static GameObject MakeGrappler() {
        GameObject go = MakeSpriteObject("Grappler", LoadSprite(Art + "Grappler.gif"), "Grappler", "Grappler", 1);

        LineRenderer line = go.AddComponent<LineRenderer>();
        line.widthCurve = AnimationCurve.Constant(0, 1, 0.1f);
        line.startColor = line.endColor = new Color32(100, 0, 0, 255);
        line.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Line.mat");
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.sortingLayerName = "Grappler";
        line.sortingOrder = 0;

        Rigidbody2D body = AddBody(go);
        body.angularDamping = 0;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        PolygonCollider2D poly = go.AddComponent<PolygonCollider2D>();
        poly.pathCount = 1;
        poly.SetPath(0, new[] { new Vector2(-0.2f, 0.25f), new Vector2(-0.2f, -0.25f), new Vector2(0, -0.25f), new Vector2(0.2f, 0), new Vector2(0, 0.25f) });
        poly.isTrigger = true;

        DamageEffect d = go.AddComponent<DamageEffect>();
        d.damage = 1;
        d.knockback = false;
        go.AddComponent<Grappler>();
        return Save(go);
    }

    // ------------------------------------------------------------------ scene
    static void MakeScene(GameObject key, GameObject grapplerPickUp, GameObject lockedDoor, GameObject skeletos, GameObject grappler) {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        foreach (GameObject root in scene.GetRootGameObjects()) {
            if (root.name != "Main Camera") Object.DestroyImmediate(root);
        }

        // Main Camera: the left 80 % of the screen; GUI Camera: the right 20 %
        GameObject cam = GameObject.Find("Main Camera");
        cam.transform.position = new Vector3(56, 5.5f, -10);
        SetUpCamera(cam.GetComponent<Camera>(), new Color32(15, 15, 15, 0), new Rect(0, 0, 0.8f, 1));
        if (cam.GetComponent<InRoom>() == null) cam.AddComponent<InRoom>();
        cam.GetComponent<InRoom>().keepInRoom = false;
        if (cam.GetComponent<CamFollowDray>() == null) cam.AddComponent<CamFollowDray>();

        Camera guiCam = new GameObject("GUI Camera").AddComponent<Camera>();
        guiCam.transform.position = new Vector3(-100, 0, -10);
        SetUpCamera(guiCam, new Color32(128, 128, 128, 0), new Rect(0.8f, 0, 0.2f, 1));

        // Grid with the three Tilemaps; only the visual one is drawn
        GameObject grid = new GameObject("Grid", typeof(Grid)) { layer = LayerMask.NameToLayer("Ground") };
        Tilemap visual = MakeTilemap(grid, "Tilemap_Visual", "Ground", 0, Color.white, true);
        Tilemap collision = MakeTilemap(grid, "Tilemap_Collision", "Ground", 1, new Color32(255, 255, 255, 200), false);
        Tilemap grapTiles = MakeTilemap(grid, "Tilemap_GrapTiles", "GrapTiles", 2, new Color32(255, 0, 255, 100), false);

        MapInfo info = grid.AddComponent<MapInfo>();
        info.delverLevel = AssetDatabase.LoadAssetAtPath<TextAsset>(Res + "DelverLevel_Hat.txt");
        info.delverCollisions = AssetDatabase.LoadAssetAtPath<TextAsset>(Res + "DelverCollisions.txt");
        info.delverGrapTiles = AssetDatabase.LoadAssetAtPath<TextAsset>(Res + "DelverGrapTiles.txt");
        TilemapManager manager = grid.AddComponent<TilemapManager>();
        manager.visualMap = visual;
        manager.collisionMap = collision;
        manager.grapTilesMap = grapTiles;
        grid.AddComponent<TileSwapManager>().tileSwapList = new List<TileSwap> {
            Swap(73, 70, lockedDoor), Swap(57, 53, lockedDoor), Swap(56, 52, lockedDoor),
            Swap(72, 67, lockedDoor), Swap(88, 84, lockedDoor), Swap(89, 85, lockedDoor),
            Swap(192, 1, key), Swap(224, 1, skeletos), Swap(232, 1, skeletos, key), Swap(193, 1, grapplerPickUp),
        };

        MakeDray(grappler);

        // The panel for the health and the keys
        GameObject canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = LayerMask.NameToLayer("UI") };
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = guiCam;
        canvas.planeDistance = 100;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(384, 1080);
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var panel = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "DelverPanel.prefab"), canvasGO.transform);
        GuiPanel gui = panel.AddComponent<GuiPanel>();
        gui.healthEmpty = LoadSprite(Art + "Health.png", "Health_0");
        gui.healthHalf = LoadSprite(Art + "Health.png", "Health_1");
        gui.healthFull = LoadSprite(Art + "Health.png", "Health_2");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void SetUpCamera(Camera c, Color background, Rect rect) {
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = background;
        c.orthographic = true;
        c.orthographicSize = 5.5f;
        c.rect = rect;
        c.allowMSAA = false;            // anti-aliasing draws fine lines between the tiles
    }

    static Tilemap MakeTilemap(GameObject grid, string name, string layer, int order, Color color, bool visible) {
        GameObject go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer)) { layer = LayerMask.NameToLayer(layer) };
        go.transform.SetParent(grid.transform, false);
        go.GetComponent<Tilemap>().color = color;
        TilemapRenderer r = go.GetComponent<TilemapRenderer>();
        r.sortingLayerName = "Ground";
        r.sortingOrder = order;
        r.enabled = visible;
        if (!visible) go.AddComponent<TilemapCollider2D>();
        return go.GetComponent<Tilemap>();
    }

    static TileSwap Swap(int from, int to, GameObject prefab, GameObject drop = null) {
        return new TileSwap { fromTileNum = from, toTileNum = to, swapPrefab = prefab, guaranteedDrop = drop };
    }

    static void MakeDray(GameObject grappler) {
        string file = Art + "Dray.png";
        var clips = new List<AnimationClip>();
        for (int i = 0; i < 4; i++) clips.Add(MakeClip("Dray_Walk_" + i, 10, LoadSprite(file, "Dray_Walk_" + i + "a"), LoadSprite(file, "Dray_Walk_" + i + "b")));
        for (int i = 0; i < 4; i++) clips.Add(MakeClip("Dray_Attack_" + i, 10, LoadSprite(file, "Dray_Attack_" + i)));

        GameObject dray = MakeSpriteObject("Dray", LoadSprite(file, "Dray_Walk_0a"), "Dray", "Dray", 1);
        dray.transform.position = new Vector3(56, 1.5f, 0);
        dray.AddComponent<Animator>().runtimeAnimatorController = MakeAnimator("Dray_Animator", clips.ToArray());
        AddBody(dray);
        dray.AddComponent<CircleCollider2D>().radius = 0.4f;
        InRoom inRm = dray.AddComponent<InRoom>();
        inRm.keepInRoom = false;
        inRm.gridMult = 0.5f;
        var so = new SerializedObject(dray.AddComponent<Dray>());
        so.FindProperty("startWithGrappler").boolValue = false;         // it lies somewhere in the dungeon
        so.ApplyModifiedPropertiesWithoutUndo();
        dray.AddComponent<GridMove>();

        GameObject controller = new GameObject("SwordController") { layer = dray.layer };
        controller.transform.SetParent(dray.transform, false);
        GameObject sword = MakeSpriteObject("Sword", LoadSprite(Art + "Swords.png", "Swords_0"), "Dray", "Dray", 0);
        sword.transform.SetParent(controller.transform, false);
        sword.transform.localPosition = new Vector3(0.75f, 0, 0);
        BoxCollider2D box = sword.AddComponent<BoxCollider2D>();
        box.size = new Vector2(1, 0.4375f);
        box.isTrigger = true;
        sword.AddComponent<DamageEffect>().damage = 2;
        controller.AddComponent<SwordController>();

        PrefabUtility.InstantiatePrefab(grappler, dray.transform);
    }
}
