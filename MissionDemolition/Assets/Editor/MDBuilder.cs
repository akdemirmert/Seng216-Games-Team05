using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Sets the project up from code, the same way the chapter does it by hand in the editor: the Projectile tag, the
// materials, the prefabs (Projectile, Wall, Slab, Goal, the clouds and four castles) and the scene _Scene_0 with the
// camera, ground, slingshot, line, clouds and UI wired together. Running it again rebuilds everything.
// Menu: Mission Demolition > Build Everything / Build Windows Player.
// Batch: Unity -batchmode -projectPath <this project> -executeMethod MDBuilder.BuildWindows -quit
public static class MDBuilder {
    const string MatDir = "Assets/_Materials", PrefabDir = "Assets/_Prefabs", SceneDir = "Assets/__Scenes";
    const string ScenePath = SceneDir + "/_Scene_0.unity";
    const string ExePath = "Builds/Windows/MissionDemolition.exe";
    const float GroundTop = -9.5f;
    static readonly Color TextColor = new Color(0.08f, 0.1f, 0.16f);

    // The castles, one per level, from walls (1 x 4), slabs (4 x 0.5, or "S x y width") and the goal; x and y are the
    // centres of the pieces, with the ground at y = 0.
    static readonly string[][] Castles = {
        new[] {   // a two-storey keep, the goal on the ground floor
            "W -1.5 2", "W 1.5 2", "G 0 1.5", "S 0 4.25 4",
            "W -1.5 6.5", "W 1.5 6.5", "S 0 8.75 4",
        },
        new[] {   // a three-storey pyramid, the goal in the middle of the ground floor
            "W -4.5 2", "W -1.5 2", "W 1.5 2", "W 4.5 2", "G 0 1.5", "S 0 4.25 10",
            "W -3 6.5", "W 0 6.5", "W 3 6.5", "S 0 8.75 7",
            "W -1.5 11", "W 1.5 11", "S 0 13.25 4",
        },
        new[] {   // a four-storey tower, the goal at the top
            "W -1.5 2", "W 1.5 2", "S 0 4.25 4",
            "W -1.5 6.5", "W 1.5 6.5", "S 0 8.75 4",
            "W -1.5 11", "W 1.5 11", "S 0 13.25 4",
            "W -1.5 15.5", "W 1.5 15.5", "G 0 15", "S 0 17.75 4",
        },
        new[] {   // two towers joined by a bridge, the goal at the foot of the far one
            "W -6.5 2", "W -3.5 2", "S -5 4.25 4", "W -6.5 6.5", "W -3.5 6.5", "S -5 8.75 4",
            "W 3.5 2", "W 6.5 2", "G 5 1.5", "S 5 4.25 4", "W 3.5 6.5", "W 6.5 6.5", "S 5 8.75 4",
            "S 0 9.25 14",
        },
    };

    [MenuItem("Mission Demolition/Build Everything")]
    public static void BuildEverything() {
        foreach (string d in new[] { MatDir, PrefabDir, SceneDir }) Directory.CreateDirectory(d);
        AssetDatabase.Refresh();
        AddTag("Projectile");

        Material ground = Mat("Mat_Ground", new Color(0.42f, 0.62f, 0.28f));
        Material wood = Mat("Mat_Slingshot", new Color(0.55f, 0.36f, 0.2f));
        Material ball = Mat("Mat_Projectile", new Color(0.22f, 0.22f, 0.26f), 0.6f);
        Material stone = Mat("Mat_Stone", new Color(0.66f, 0.66f, 0.63f));
        Material goal = Fade(Mat("Mat_Goal", new Color(0.15f, 1f, 0.3f, 0.3f)));
        Material glow = Fade(Mat("Mat_LaunchPoint", new Color(1f, 0.92f, 0.35f, 0.45f)));
        Material cloud = Mat("Mat_Cloud", Color.white, 0f);
        cloud.EnableKeyword("_EMISSION");   // soft white, not grey underneath
        cloud.SetColor("_EmissionColor", new Color(0.62f, 0.64f, 0.68f));
        cloud.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        Material line = Mat("Mat_Line", Color.white, 0f, "Sprites/Default");

        GameObject projectile = MakeProjectile(ball);
        GameObject wall = MakePart("Wall", new Vector3(1f, 4f, 4f), stone);
        GameObject slab = MakePart("Slab", new Vector3(4f, 0.5f, 4f), stone);
        GameObject goalPrefab = MakeGoal(goal);
        GameObject cloudPrefab = MakeCloud(MakeCloudSphere(cloud));
        GameObject[] castles = MakeCastles(wall, slab, goalPrefab);

        MakeScene(ground, wood, glow, line, projectile, cloudPrefab, castles);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("[MD] project set up");
    }

    [MenuItem("Mission Demolition/Build Windows Player")]
    public static void BuildWindows() {
        BuildEverything();
        PlayerSettings.companyName = "Group 5";
        PlayerSettings.productName = "Mission Demolition";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { ScenePath }, locationPathName = ExePath, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None,
        });
        Debug.Log("[MD] Build " + report.summary.result + ": " + ExePath + " (" + report.summary.totalErrors + " errors)");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    // ------------------------------------------------------------------ assets
    static void AddTag(string tag) {
        SerializedObject tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tags = tm.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tm.ApplyModifiedPropertiesWithoutUndo();
    }

    static Material Mat(string name, Color c, float gloss = 0.15f, string shader = "Standard") {
        string path = MatDir + "/" + name + ".mat";
        Shader sh = Shader.Find(shader);
        if (sh == null) throw new System.Exception("[MD] shader not found: " + shader);
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) {
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = sh;
        m.color = c;
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
        EditorUtility.SetDirty(m);
        return m;
    }

    // The Standard shader's Fade mode: see-through by the colour's alpha.
    static Material Fade(Material m) {
        m.SetFloat("_Mode", 2f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON");
        m.EnableKeyword("_ALPHABLEND_ON");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material m, bool collider) {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject SavePrefab(GameObject go, string name) {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/" + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject MakeProjectile(Material m) {
        GameObject go = Prim(PrimitiveType.Sphere, "Projectile", null, Vector3.zero, Vector3.one, m, true);
        go.tag = "Projectile";
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = 4f;
        rb.angularDamping = 2f;   // it rolls to a stop instead of rolling on for ever
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        return SavePrefab(go, "Projectile");
    }

    static GameObject MakePart(string name, Vector3 size, Material m) {
        GameObject go = Prim(PrimitiveType.Cube, name, null, Vector3.zero, size, m, true);
        go.AddComponent<Rigidbody>().mass = 1f;
        go.AddComponent<RigidbodySleep>();
        return SavePrefab(go, name);
    }

    static GameObject MakeGoal(Material m) {
        GameObject go = Prim(PrimitiveType.Cube, "Goal", null, Vector3.zero, new Vector3(1.8f, 3f, 3f), m, true);
        go.GetComponent<Collider>().isTrigger = true;
        go.AddComponent<Goal>();
        return SavePrefab(go, "Goal");
    }

    static GameObject MakeCloudSphere(Material m) {
        return SavePrefab(Prim(PrimitiveType.Sphere, "CloudSphere", null, Vector3.zero, Vector3.one, m, false), "CloudSphere");
    }

    static GameObject MakeCloud(GameObject sphere) {
        GameObject go = new GameObject("Cloud");
        go.AddComponent<Cloud>().cloudSphere = sphere;
        return SavePrefab(go, "Cloud");
    }

    static GameObject[] MakeCastles(GameObject wall, GameObject slab, GameObject goal) {
        GameObject[] result = new GameObject[Castles.Length];
        for (int c = 0; c < Castles.Length; c++) {
            GameObject root = new GameObject("Castle_" + c);
            foreach (string piece in Castles[c]) {
                string[] f = piece.Split(' ');
                GameObject src = f[0] == "W" ? wall : f[0] == "S" ? slab : goal;
                GameObject part = (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform);
                part.transform.localPosition = new Vector3(Num(f[1]), Num(f[2]), 0f);
                if (f[0] == "S" && f.Length > 3) {
                    float width = Num(f[3]);
                    Vector3 s = part.transform.localScale;
                    s.x = width;
                    part.transform.localScale = s;
                    part.GetComponent<Rigidbody>().mass = width / 4f;
                }
            }
            result[c] = SavePrefab(root, "Castle_" + c);
        }
        return result;
    }

    static float Num(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

    // ------------------------------------------------------------------ scene
    static void MakeScene(Material groundMat, Material wood, Material glow, Material lineMat, GameObject projectile,
                          GameObject cloudPrefab, GameObject[] castles) {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Main Camera: orthographic, follows the action, runs the game
        GameObject camGO = GameObject.Find("Main Camera");
        Camera cam = camGO.GetComponent<Camera>();
        camGO.transform.position = new Vector3(0f, 0f, -10f);
        cam.orthographic = true;
        cam.orthographicSize = 10f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.56f, 0.79f, 0.96f);
        camGO.AddComponent<FollowCam>();
        MissionDemolition md = camGO.AddComponent<MissionDemolition>();
        md.castlePos = new Vector3(50f, GroundTop, 0f);
        md.castles = castles;

        // Ground
        Prim(PrimitiveType.Cube, "Ground", null, new Vector3(35f, GroundTop - 0.5f, 0f), new Vector3(190f, 1f, 4f), groundMat, true);

        // Slingshot: a base and two arms; the launch point between the arms lights up under the mouse, and the
        // SphereCollider around it (a trigger) is where the player grabs it and how far the projectile can be pulled
        GameObject sling = new GameObject("Slingshot");
        sling.transform.position = new Vector3(-10f, GroundTop, 0f);
        Prim(PrimitiveType.Cylinder, "Base", sling.transform, new Vector3(0f, 1.5f, 0f), new Vector3(0.5f, 1.5f, 0.5f), wood, false);
        GameObject left = Prim(PrimitiveType.Cylinder, "LeftArm", sling.transform, new Vector3(-0.5f, 3.87f, 0f), new Vector3(0.5f, 1f, 0.5f), wood, false);
        left.transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
        GameObject right = Prim(PrimitiveType.Cylinder, "RightArm", sling.transform, new Vector3(0.5f, 3.87f, 0f), new Vector3(0.5f, 1f, 0.5f), wood, false);
        right.transform.localRotation = Quaternion.Euler(0f, 0f, -30f);
        GameObject launchPoint = new GameObject("LaunchPoint");
        launchPoint.transform.SetParent(sling.transform, false);
        launchPoint.transform.localPosition = new Vector3(0f, 4.6f, 0f);
        Prim(PrimitiveType.Sphere, "Glow", launchPoint.transform, Vector3.zero, Vector3.one * 1.4f, glow, false);
        SphereCollider grab = sling.AddComponent<SphereCollider>();
        grab.center = new Vector3(0f, 4.6f, 0f);
        grab.radius = 3f;
        grab.isTrigger = true;
        Slingshot slingshot = sling.AddComponent<Slingshot>();
        slingshot.prefabProjectile = projectile;
        slingshot.velocityMult = 10f;

        // The point the camera looks at to show the slingshot and the castle together
        new GameObject("ViewBoth").transform.position = new Vector3(25f, 25f, 0f);

        // The projectile's path
        GameObject pl = new GameObject("ProjectileLine");
        LineRenderer lr = pl.AddComponent<LineRenderer>();
        lr.sharedMaterial = lineMat;
        lr.widthMultiplier = 0.25f;
        lr.startColor = lr.endColor = new Color(0.2f, 0.2f, 0.25f, 0.85f);
        lr.positionCount = 0;
        lr.useWorldSpace = true;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows = false;
        pl.AddComponent<ProjectileLine>();

        // Clouds
        GameObject anchor = new GameObject("CloudAnchor");
        CloudCrafter crafter = anchor.AddComponent<CloudCrafter>();
        crafter.cloudPrefab = cloudPrefab;
        crafter.numClouds = 24;                                // fewer and higher, so the ground, slingshot and castle stay clear
        crafter.cloudPosMin = new Vector3(-50f, 8f, 10f);
        crafter.cloudScaleMax = 2.2f;

        // UI: level and shots in the top left, the view button in the top right, a hint at the top in the middle
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GameObject canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600f, 900f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform canvas = canvasGO.transform;
        md.uitLevel = MakeText(canvas, "UIT_Level", font, new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(500f, 48f), 34,
                               TextAnchor.UpperLeft, "Level: 1 of 4");
        md.uitShots = MakeText(canvas, "UIT_Shots", font, new Vector2(0f, 1f), new Vector2(24f, -60f), new Vector2(500f, 48f), 30,
                               TextAnchor.UpperLeft, "Shots Taken: 0");
        MakeText(canvas, "UIT_Hint", font, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(760f, 60f), 21,
                 TextAnchor.UpperCenter, "Press on the slingshot, drag back and release to fire.\nHit the green goal inside the castle.");

        GameObject buttonGO = new GameObject("UIButton_View", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonGO.transform.SetParent(canvas, false);
        RectTransform brt = (RectTransform)buttonGO.transform;
        brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(1f, 1f);
        brt.anchoredPosition = new Vector2(-24f, -16f);
        brt.sizeDelta = new Vector2(260f, 64f);
        Image img = buttonGO.GetComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        img.type = Image.Type.Sliced;
        Text buttonText = MakeText(buttonGO.transform, "Text", font, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 64f), 26,
                                   TextAnchor.MiddleCenter, "Show Slingshot");
        md.uitButton = buttonText;
        UnityEventTools.AddStringPersistentListener(buttonGO.GetComponent<Button>().onClick, new UnityAction<string>(md.SwitchView), "");

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    static Text MakeText(Transform parent, string name, Font font, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize,
                         TextAnchor align, string text) {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Text t = go.AddComponent<Text>();
        t.font = font;
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = TextColor;
        t.text = text;
        t.raycastTarget = false;
        return t;
    }
}
