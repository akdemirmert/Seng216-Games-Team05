using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using TMPro;

// Builds the whole Apple Picker project from code: settings, textures, materials,
// models, prefabs, the scene (__Scene_0) and the Windows player.
// Menu: Apple Picker > ...   Batch mode: -executeMethod ApplePickerBuilder.<Method>
public static class ApplePickerBuilder {
    const string MAT = "Assets/_Materials";
    const string PRE = "Assets/_Prefabs";
    const string TEX = "Assets/_Textures";
    const string SET = "Assets/Settings";
    const string FNT = "Assets/Fonts";
    const string SCENE = "Assets/_Scenes/__Scene_0.unity";
    const int L_TREE = 8, L_APPLE = 9, L_BASKET = 10;

    // ------------------------------------------------------------------ project
    [MenuItem("Apple Picker/1. Set up project")]
    public static void SetupProject() {
        foreach (string d in new[] { MAT, PRE, TEX, SET, "Assets/_Scenes" }) Directory.CreateDirectory(d);

        // Tag "Apple" and layers AppleTree / Apple / Basket (book: slots 8, 9, 10)
        SerializedObject tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tags = tm.FindProperty("tags");
        bool hasTag = false;
        for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == "Apple") hasTag = true;
        if (!hasTag) { tags.InsertArrayElementAtIndex(tags.arraySize); tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = "Apple"; }
        SerializedProperty layers = tm.FindProperty("layers");
        layers.GetArrayElementAtIndex(L_TREE).stringValue = "AppleTree";
        layers.GetArrayElementAtIndex(L_APPLE).stringValue = "Apple";
        layers.GetArrayElementAtIndex(L_BASKET).stringValue = "Basket";
        tm.ApplyModifiedPropertiesWithoutUndo();

        // Layer Collision Matrix: apples ignore the tree and each other
        Physics.IgnoreLayerCollision(L_TREE, L_APPLE, true);
        Physics.IgnoreLayerCollision(L_APPLE, L_APPLE, true);

        PlayerSettings.companyName = "Mert";
        PlayerSettings.productName = "Apple Picker";
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = false;
        PlayerSettings.runInBackground = false;

        MakeFont("Fredoka-500");
        MakeFont("Fredoka-700");
        AssetDatabase.SaveAssets();
        Debug.Log("[ApplePicker] Project set up");
    }

    static void MakeFont(string name) {
        string path = FNT + "/" + name + " SDF.asset";
        if (File.Exists(path)) return;
        Font font = AssetDatabase.LoadAssetAtPath<Font>(FNT + "/" + name + ".ttf");
        TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024,
                                                         AtlasPopulationMode.Dynamic, false);
        fa.name = name + " SDF";
        AssetDatabase.CreateAsset(fa, path);
        fa.atlasTextures[0].name = name + " Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = name + " Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        fa.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~·–—’");
        fa.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(fa);
    }

    // ------------------------------------------------------------------ scene
    [MenuItem("Apple Picker/2. Build scene")]
    public static void BuildScene() {
        // ---- textures
        Texture2D skyTex = SaveTexture("Sky", SkyTexture(), TextureWrapMode.Clamp);
        Texture2D wickerTex = SaveTexture("Wicker", WickerTexture(), TextureWrapMode.Repeat);
        Texture2D grassTex = SaveTexture("Grass", GrassTexture(), TextureWrapMode.Repeat);
        Sprite pill = SaveSprite("RoundedRect", RoundedRect(96, 40), 40);

        // ---- materials
        Material mSky = Unlit("Mat_Sky", Color.white, skyTex);
        Material mHillFar = Unlit("Mat_HillFar", Hex("8FC27E"), null);
        Material mHillMid = Unlit("Mat_HillMid", Hex("6DAE5E"), null);
        Material mHillNear = Unlit("Mat_HillNear", Hex("52984A"), null);
        Material mCloud = Unlit("Mat_Cloud", new Color(1.22f, 1.22f, 1.24f), null);
        Material mGround = Lit("Mat_Ground", Hex("FFFFFF"), 0.05f, grassTex, new Vector2(4f, 1f));
        Material mBark = Lit("Mat_Bark", Hex("7A4A2A"), 0.12f, null, Vector2.one);
        Material mLeafA = Lit("Mat_LeavesA", Hex("3E8E41"), 0.18f, null, Vector2.one);
        Material mLeafB = Lit("Mat_LeavesB", Hex("52A84B"), 0.18f, null, Vector2.one);
        Material mLeafC = Lit("Mat_LeavesC", Hex("2F7A36"), 0.18f, null, Vector2.one);
        Material mApple = Lit("Mat_Apple", Hex("D7263D"), 0.78f, null, Vector2.one);
        Material mStem = Lit("Mat_Stem", Hex("5B3A1E"), 0.2f, null, Vector2.one);
        Material mLeaf = Lit("Mat_AppleLeaf", Hex("4CAF50"), 0.35f, null, Vector2.one);
        Material mWicker = Lit("Mat_Wicker", Hex("FFFFFF"), 0.22f, wickerTex, new Vector2(2f, 1f));
        Material mRim = Lit("Mat_BasketRim", Hex("8A5526"), 0.3f, null, Vector2.one);
        Material mBurst = new Material(Shader.Find("Universal Render Pipeline/Particles/Lit"));
        mBurst.SetColor("_BaseColor", Color.white);
        SaveAsset(mBurst, MAT + "/Mat_CatchBurst.mat");

        // ---- prefabs
        GameObject applePrefab = BuildApplePrefab(mApple, mStem, mLeaf);
        GameObject basketPrefab = BuildBasketPrefab(mWicker, mRim);

        // ---- scene
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("C9DDF0");
        RenderSettings.ambientEquatorColor = Hex("F0D7B4");
        RenderSettings.ambientGroundColor = Hex("6C8458");

        // Main Camera: as in the book (orthographic, size 16, at z = -10) plus post-processing
        GameObject camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        camGO.transform.position = new Vector3(0f, 0f, -10f);
        Camera cam = camGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 16f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Hex("8EC3EA");
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 200f;
        camGO.AddComponent<AudioListener>();
        UniversalAdditionalCameraData camData = cam.GetUniversalAdditionalCameraData();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        ApplePicker ap = camGO.AddComponent<ApplePicker>();
        ap.basketPrefab = basketPrefab;

        // Sun
        GameObject sun = new GameObject("Directional Light");
        sun.transform.rotation = Quaternion.Euler(38f, 28f, 0f);
        Light light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = Hex("FFF0D8");
        light.intensity = 1.35f;
        light.shadows = LightShadows.Soft;

        // Post-processing volume
        GameObject volGO = new GameObject("Global Volume");
        Volume vol = volGO.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = PostProfile();

        BuildBackdrop(mSky, mHillFar, mHillMid, mHillNear, mCloud, mGround);
        BuildTree(applePrefab, mBark, mLeafA, mLeafB, mLeafC, mApple, mStem);

        // Catch particles: small lit spheres in apple, leaf and gold colours
        GameObject burstGO = new GameObject("CatchBurst");
        ParticleSystem ps = burstGO.AddComponent<ParticleSystem>();
        ConfigureBurst(ps, mBurst);

        // Popup template "+100" (world-space text, inactive)
        GameObject fxRoot = new GameObject("FX");
        TMP_FontAsset bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FNT + "/Fredoka-700 SDF.asset");
        TMP_FontAsset medium = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FNT + "/Fredoka-500 SDF.asset");
        Material popupMat = TextMaterial(bold, "Popup", Hex("5A2A0A"), 0.22f, true);
        GameObject popGO = new GameObject("PopupTemplate");
        popGO.transform.SetParent(fxRoot.transform, false);
        TextMeshPro popup = popGO.AddComponent<TextMeshPro>();
        popup.font = bold;
        popup.fontSharedMaterial = popupMat;
        popup.text = "+100";
        popup.fontSize = 18f;
        popup.color = Hex("FFD45C");
        popup.alignment = TextAlignmentOptions.Center;
        popup.rectTransform.sizeDelta = new Vector2(8f, 3f);
        popGO.SetActive(false);

        // UI
        GameObject managerGO = new GameObject("GameManager");
        GameFlow flow = managerGO.AddComponent<GameFlow>();
        GameFeedback feedback = managerGO.AddComponent<GameFeedback>();
        BuildUI(cam, pill, bold, medium, flow, feedback);
        feedback.catchBurst = ps;
        feedback.popupTemplate = popup;

        Directory.CreateDirectory("Assets/_Scenes");
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), SCENE);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SCENE, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("[ApplePicker] Scene built: " + SCENE);
    }

    static void BuildBackdrop(Material sky, Material far, Material mid, Material near, Material cloud, Material ground) {
        GameObject root = new GameObject("Backdrop");

        GameObject skyQuad = Prim(PrimitiveType.Quad, "Sky", root.transform, new Vector3(0f, 0f, 80f), new Vector3(64f, 36f, 1f), sky);
        NoShadows(skyQuad);

        // Rolling hills: huge flattened spheres, lighter with distance
        float[,] hills = {
            // x, y, z, sx, sy, layer(0 far,1 mid,2 near)
            { -30f, -14f, 60f, 48f, 16f, 0f }, { 6f, -13f, 60f, 54f, 15f, 0f }, { 36f, -14.5f, 60f, 44f, 16f, 0f },
            { -18f, -15.5f, 50f, 40f, 12f, 1f }, { 22f, -15f, 50f, 46f, 12.5f, 1f },
            { -38f, -17f, 40f, 34f, 9f, 2f }, { 0f, -17.5f, 40f, 40f, 8.5f, 2f }, { 38f, -17f, 40f, 34f, 9.5f, 2f },
        };
        Material[] hm = { far, mid, near };
        for (int i = 0; i < hills.GetLength(0); i++) {
            GameObject h = Prim(PrimitiveType.Sphere, "Hill", root.transform,
                new Vector3(hills[i, 0], hills[i, 1], hills[i, 2]), new Vector3(hills[i, 3], hills[i, 4], 4f), hm[(int)hills[i, 5]]);
            NoShadows(h);
        }

        // Clouds: clusters of flattened spheres that drift slowly
        Vector3[] clouds = { new Vector3(-20f, 12.5f, 70f), new Vector3(4f, 14f, 70f), new Vector3(24f, 10.5f, 70f), new Vector3(-36f, 8.5f, 70f) };
        for (int c = 0; c < clouds.Length; c++) {
            GameObject cl = new GameObject("Cloud");
            cl.transform.SetParent(root.transform, false);
            cl.transform.position = clouds[c];
            float s = 1f - 0.12f * c;
            Prim(PrimitiveType.Sphere, "Puff", cl.transform, clouds[c] + new Vector3(0f, 0f, 0f), new Vector3(7f, 2.6f, 1f) * s, cloud);
            Prim(PrimitiveType.Sphere, "Puff", cl.transform, clouds[c] + new Vector3(-2.6f, -0.4f, 0.1f) * s, new Vector3(4.6f, 2f, 1f) * s, cloud);
            Prim(PrimitiveType.Sphere, "Puff", cl.transform, clouds[c] + new Vector3(2.4f, 0.5f, 0.1f) * s, new Vector3(4.2f, 2.4f, 1f) * s, cloud);
            foreach (Renderer r in cl.GetComponentsInChildren<Renderer>()) NoShadows(r.gameObject);
            Ambient drift = cl.AddComponent<Ambient>();
            drift.mode = Ambient.Mode.Drift;
            drift.speed = 0.35f + 0.12f * c;
        }

        // Ground: a grass band along the bottom edge of the view
        GameObject g = Prim(PrimitiveType.Cube, "Ground", root.transform, new Vector3(0f, -16.7f, 6f), new Vector3(90f, 4f, 24f), ground);
        g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    static void BuildTree(GameObject applePrefab, Material bark, Material la, Material lb, Material lc, Material apple, Material stem) {
        // Book: empty AppleTree at (0, 10, 0), scale 2, kinematic Rigidbody, AppleTree script
        GameObject tree = new GameObject("AppleTree");
        tree.transform.position = new Vector3(0f, 10f, 0f);
        tree.transform.localScale = new Vector3(2f, 2f, 2f);
        Rigidbody rb = tree.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;
        AppleTree at = tree.AddComponent<AppleTree>();
        at.applePrefab = applePrefab;
        // Values after the book's tuning step (Part 1, Step 13); the script defaults stay 1 / 10 / 0.1 / 1
        at.speed = 10f;
        at.leftAndRightEdge = 24f;
        at.changeDirChance = 0.02f;
        at.appleDropDelay = 0.5f;

        // Trunk sits a little behind the drop point so falling apples pass in front of it
        GameObject trunk = Prim(PrimitiveType.Cylinder, "Trunk", tree.transform, Vector3.zero, Vector3.one, bark);
        trunk.transform.localPosition = new Vector3(0f, -0.35f, 0.9f);
        trunk.transform.localScale = new Vector3(0.6f, 1.15f, 0.6f);

        GameObject canopy = new GameObject("Leaves");
        canopy.transform.SetParent(tree.transform, false);
        canopy.transform.localPosition = new Vector3(0f, 0.75f, 0f);
        SphereCollider sc = canopy.AddComponent<SphereCollider>();   // the book's Leaves collider
        sc.radius = 1.2f;
        Ambient sway = canopy.AddComponent<Ambient>();
        sway.mode = Ambient.Mode.Sway;
        sway.speed = 0.25f;
        sway.amount = 1.6f;

        object[,] puffs = {
            { new Vector3(0f, 0.15f, 0.2f),   new Vector3(3.1f, 2.2f, 2.6f), la },
            { new Vector3(-1.15f, -0.05f, 0f), new Vector3(2.1f, 1.7f, 2.2f), lb },
            { new Vector3(1.2f, 0f, 0.1f),    new Vector3(2.2f, 1.8f, 2.2f), lc },
            { new Vector3(-0.45f, 0.85f, 0.1f), new Vector3(2.1f, 1.6f, 2.0f), lb },
            { new Vector3(0.65f, 0.75f, -0.1f), new Vector3(1.9f, 1.5f, 1.9f), la },
        };
        for (int i = 0; i < puffs.GetLength(0); i++) {
            GameObject p = Prim(PrimitiveType.Sphere, "Puff", canopy.transform, Vector3.zero, Vector3.one, (Material)puffs[i, 2]);
            p.transform.localPosition = (Vector3)puffs[i, 0];
            p.transform.localScale = (Vector3)puffs[i, 1];
        }

        // A few apples still hanging in the canopy (decoration only)
        Vector3[] hang = { new Vector3(-1.1f, 0.2f, -1.05f), new Vector3(0.9f, 0.55f, -0.95f), new Vector3(0.2f, -0.35f, -1.25f),
                           new Vector3(-0.35f, 1.15f, -0.9f), new Vector3(1.55f, -0.2f, -0.75f) };
        foreach (Vector3 h in hang) {
            GameObject a = Prim(PrimitiveType.Sphere, "HangingApple", canopy.transform, Vector3.zero, Vector3.one, apple);
            a.transform.localPosition = h;
            a.transform.localScale = new Vector3(0.36f, 0.33f, 0.36f);
        }
        SetLayer(tree, L_TREE);
    }

    static GameObject BuildApplePrefab(Material body, Material stem, Material leaf) {
        // Root keeps the book's set-up: sphere collider, non-kinematic Rigidbody, tag and layer Apple
        GameObject root = new GameObject("Apple");
        SphereCollider col = root.AddComponent<SphereCollider>();
        col.radius = 0.5f;
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        root.AddComponent<Apple>();
        root.tag = "Apple";

        GameObject b = Prim(PrimitiveType.Sphere, "Body", root.transform, Vector3.zero, Vector3.one, body);
        b.transform.localScale = new Vector3(1.04f, 0.94f, 1.04f);
        GameObject s = Prim(PrimitiveType.Cylinder, "Stem", root.transform, Vector3.zero, Vector3.one, stem);
        s.transform.localPosition = new Vector3(0.02f, 0.52f, 0f);
        s.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
        s.transform.localScale = new Vector3(0.07f, 0.16f, 0.07f);
        GameObject l = Prim(PrimitiveType.Sphere, "Leaf", root.transform, Vector3.zero, Vector3.one, leaf);
        l.transform.localPosition = new Vector3(0.2f, 0.58f, -0.05f);
        l.transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
        l.transform.localScale = new Vector3(0.34f, 0.1f, 0.2f);
        SetLayer(root, L_APPLE);
        return Prefab(root, "Apple");
    }

    static GameObject BuildBasketPrefab(Material wicker, Material rim) {
        // Root keeps the book's collider (4 x 1 x 4), kinematic Rigidbody and Basket script
        GameObject root = new GameObject("Basket");
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(4f, 1f, 4f);
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = true;
        root.AddComponent<Basket>();

        GameObject model = new GameObject("Model");
        model.transform.SetParent(root.transform, false);
        GameObject body = new GameObject("Body");
        body.transform.SetParent(model.transform, false);
        body.AddComponent<MeshFilter>().sharedMesh = SaveMesh(Frustum(3.3f, 4.2f, 1.0f, 2.6f, 3.2f), "BasketBody");
        body.AddComponent<MeshRenderer>().sharedMaterial = wicker;
        GameObject r = Prim(PrimitiveType.Cube, "Rim", model.transform, Vector3.zero, Vector3.one, rim);
        r.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        r.transform.localScale = new Vector3(4.4f, 0.22f, 3.3f);
        GameObject band = Prim(PrimitiveType.Cube, "Band", model.transform, Vector3.zero, Vector3.one, rim);
        band.transform.localPosition = new Vector3(0f, -0.38f, 0f);
        band.transform.localScale = new Vector3(3.5f, 0.12f, 2.75f);

        BasketFX fx = root.AddComponent<BasketFX>();
        fx.visual = model.transform;
        SetLayer(root, L_BASKET);
        return Prefab(root, "Basket");
    }

    static void ConfigureBurst(ParticleSystem ps, Material mat) {
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 10f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.5f);
        main.gravityModifier = 1.7f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 300;
        Gradient palette = new Gradient();
        palette.SetKeys(
            new[] { new GradientColorKey(Hex("E63946"), 0f), new GradientColorKey(Hex("E63946"), 0.45f),
                    new GradientColorKey(Hex("5DBB4A"), 0.55f), new GradientColorKey(Hex("FFD166"), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        ParticleSystem.MinMaxGradient colors = new ParticleSystem.MinMaxGradient(palette);
        colors.mode = ParticleSystemGradientMode.RandomColor;
        main.startColor = colors;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 0f;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.35f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
        pr.renderMode = ParticleSystemRenderMode.Mesh;
        pr.mesh = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
        pr.sharedMaterial = mat;
        pr.shadowCastingMode = ShadowCastingMode.Off;
    }

    // ------------------------------------------------------------------ UI
    static void BuildUI(Camera cam, Sprite pill, TMP_FontAsset bold, TMP_FontAsset medium, GameFlow flow, GameFeedback fb) {
        GameObject canvasGO = new GameObject("Canvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 2f;
        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform c = canvasGO.transform;

        Material titleMat = TextMaterial(bold, "Title", Hex("6B1B1B"), 0.2f, true);
        Material uiBold = TextMaterial(bold, "HudBold", Hex("1E2A38"), 0.12f, false);
        Material uiMed = TextMaterial(medium, "HudMedium", Hex("1E2A38"), 0.0f, false);

        // HUD: high score pill (top-left, as in the book) and score card (top-right)
        Image hsPill = Panel(c, "HighScorePill", pill, new Color(0.07f, 0.12f, 0.2f, 0.62f),
                             new Vector2(0f, 1f), new Vector2(28f, -26f), new Vector2(420f, 68f));
        TMP_Text hs = Text(hsPill.transform, "HighScore", medium, uiMed, "High Score: 1,000", 36f, Color.white, TextAlignmentOptions.Center);
        Stretch(hs.rectTransform);
        hs.gameObject.AddComponent<HighScore>();

        Image scorePill = Panel(c, "ScorePill", pill, new Color(0.07f, 0.12f, 0.2f, 0.62f),
                                new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(300f, 120f));
        TMP_Text label = Text(scorePill.transform, "ScoreLabel", medium, uiMed, "SCORE", 26f, Hex("FFE8B0"), TextAlignmentOptions.Top);
        label.characterSpacing = 12f;
        Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(0f, 34f));
        TMP_Text score = Text(scorePill.transform, "ScoreCounter", bold, uiBold, "0", 64f, Color.white, TextAlignmentOptions.Center);
        Place(score.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(-20f, -40f));
        score.gameObject.AddComponent<ScoreCounter>();

        TMP_Text toast = Text(c, "Toast", bold, uiBold, "New best!", 48f, Hex("FFD166"), TextAlignmentOptions.Center);
        Place(toast.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(600f, 70f));
        fb.toastText = toast;

        // Red flash for misses
        Image flash = Panel(c, "MissFlash", null, new Color(0.84f, 0.16f, 0.16f, 0f), Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(flash.rectTransform);
        fb.missFlash = flash;

        // Start screen
        GameObject start = Overlay(c, "StartPanel");
        TMP_Text title = Text(start.transform, "Title", bold, titleMat, "Apple Picker", 168f, Hex("FFF4E0"), TextAlignmentOptions.Center);
        Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1400f, 220f));
        TMP_Text sub = Text(start.transform, "Subtitle", medium, uiMed, "Catch the apples before they hit the grass.", 44f, Color.white, TextAlignmentOptions.Center);
        Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1400f, 70f));
        TMP_Text prompt = Text(start.transform, "Prompt", bold, uiBold, "Click to start", 54f, Hex("FFD166"), TextAlignmentOptions.Center);
        Place(prompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Vector2(900f, 80f));
        TMP_Text hint = Text(start.transform, "Hint", medium, uiMed, "Mouse moves the baskets  ·  three misses end the run  ·  Esc quits", 28f, Hex("E8EEF5"), TextAlignmentOptions.Center);
        Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(1600f, 50f));

        // Game-over screen
        GameObject over = Overlay(c, "GameOverPanel");
        TMP_Text goTitle = Text(over.transform, "Title", bold, titleMat, "Game over", 120f, Hex("FFF4E0"), TextAlignmentOptions.Center);
        Place(goTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 210f), new Vector2(1200f, 160f));
        TMP_Text goScore = Text(over.transform, "FinalScore", bold, titleMat, "0", 150f, Hex("FFD166"), TextAlignmentOptions.Center);
        Place(goScore.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(1000f, 180f));
        TMP_Text goBest = Text(over.transform, "Best", medium, uiMed, "Best  1,000", 46f, Color.white, TextAlignmentOptions.Center);
        Place(goBest.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(1000f, 70f));
        TMP_Text goPrompt = Text(over.transform, "Prompt", bold, uiBold, "Click to play again", 54f, Hex("FFD166"), TextAlignmentOptions.Center);
        Place(goPrompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -190f), new Vector2(900f, 80f));
        over.SetActive(false);

        flow.startPanel = start;
        flow.gameOverPanel = over;
        flow.finalScoreText = goScore;
        flow.bestText = goBest;
        flow.promptText = prompt;
    }

    static GameObject Overlay(Transform parent, string name) {
        Image bg = Panel(parent, name, null, new Color(0.06f, 0.12f, 0.2f, 0.5f), Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(bg.rectTransform);
        return bg.gameObject;
    }

    static Image Panel(Transform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 pos, Vector2 size) {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        if (sprite != null) img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        Place(img.rectTransform, anchor, anchor, anchor, pos, size);
        return img;
    }

    static TMP_Text Text(Transform parent, string name, TMP_FontAsset font, Material mat, string text, float size, Color color, TextAlignmentOptions align) {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSharedMaterial = mat;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    static void Place(RectTransform rt, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size) {
        rt.anchorMin = min; rt.anchorMax = max; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    static void Stretch(RectTransform rt) {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    // Material preset with outline (and optional soft drop shadow) for a TMP font
    static Material TextMaterial(TMP_FontAsset font, string name, Color outline, float width, bool shadow) {
        Material m = new Material(font.material);
        m.name = font.name + " " + name;
        if (width > 0f) {
            m.EnableKeyword("OUTLINE_ON");
            m.SetFloat("_OutlineWidth", width);
            m.SetColor("_OutlineColor", outline);
        }
        if (shadow) {
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.45f));
            m.SetFloat("_UnderlayOffsetX", 0.35f);
            m.SetFloat("_UnderlayOffsetY", -0.45f);
            m.SetFloat("_UnderlaySoftness", 0.35f);
        }
        SaveAsset(m, FNT + "/" + m.name + ".mat");
        return m;
    }

    static VolumeProfile PostProfile() {
        string path = SET + "/PostFX.asset";
        AssetDatabase.DeleteAsset(path);
        VolumeProfile p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, path);
        Bloom bloom = p.Add<Bloom>(true);
        bloom.threshold.Override(1.05f);
        bloom.intensity.Override(0.3f);
        bloom.scatter.Override(0.6f);
        Tonemapping tone = p.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.Neutral);
        ColorAdjustments ca = p.Add<ColorAdjustments>(true);
        ca.postExposure.Override(0f);
        ca.contrast.Override(18f);
        ca.saturation.Override(22f);
        Vignette vig = p.Add<Vignette>(true);
        vig.intensity.Override(0.25f);
        vig.smoothness.Override(0.45f);
        foreach (VolumeComponent comp in p.components) {
            comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(comp, p);
        }
        EditorUtility.SetDirty(p);
        return p;
    }

    // ------------------------------------------------------------------ build
    [MenuItem("Apple Picker/3. Build Windows player")]
    public static void BuildWindows() { Build("Builds/Windows/Apple Picker.exe", BuildOptions.None); }

    public static void BuildWindowsCapture() { Build("Builds/Capture/Apple Picker.exe", BuildOptions.Development); }

    static void Build(string path, BuildOptions options) {
        BuildPlayerOptions o = new BuildPlayerOptions();
        o.scenes = new[] { SCENE };
        o.locationPathName = path;
        o.target = BuildTarget.StandaloneWindows64;
        o.options = options;
        BuildReport report = BuildPipeline.BuildPlayer(o);
        Debug.Log("[ApplePicker] Build " + report.summary.result + ": " + path + " (" + report.summary.totalErrors + " errors)");
        if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    public static void All() {
        SetupProject();
        BuildScene();
    }

    // ------------------------------------------------------------------ helpers
    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 worldPos, Vector3 scale, Material mat) {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        go.transform.localScale = scale;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static void NoShadows(GameObject go) {
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    static void SetLayer(GameObject go, int layer) {
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    static GameObject Prefab(GameObject go, string name) {
        GameObject p = PrefabUtility.SaveAsPrefabAsset(go, PRE + "/" + name + ".prefab");
        Object.DestroyImmediate(go);
        return p;
    }

    static Material Lit(string name, Color color, float smooth, Texture2D tex, Vector2 tiling) {
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", 0f);
        if (tex != null) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", tiling); }
        return SaveAsset(m, MAT + "/" + name + ".mat");
    }

    static Material Unlit(string name, Color color, Texture2D tex) {
        Material m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.SetColor("_BaseColor", color);
        if (tex != null) m.SetTexture("_BaseMap", tex);
        return SaveAsset(m, MAT + "/" + name + ".mat");
    }

    static T SaveAsset<T>(T asset, string path) where T : Object {
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    static Mesh SaveMesh(Mesh mesh, string name) {
        mesh.name = name;
        return SaveAsset(mesh, MAT + "/" + name + ".asset");
    }

    static Texture2D SaveTexture(string name, Texture2D tex, TextureWrapMode wrap) {
        string path = TEX + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.wrapMode = wrap;
        ti.mipmapEnabled = wrap == TextureWrapMode.Repeat;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Sprite SaveSprite(string name, Texture2D tex, int border) {
        string path = TEX + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteBorder = new Vector4(border, border, border, border);
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Color Hex(string hex) {
        Color c;
        ColorUtility.TryParseHtmlString("#" + hex, out c);
        return c;
    }

    // Sky: vertical gradient with a warm glow where the sun sits (upper left)
    static Texture2D SkyTexture() {
        int w = 512, h = 288;
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color top = Hex("3E8EDB"), mid = Hex("8CC6F0"), horizon = Hex("FFE6BD"), glow = Hex("FFF1CC");
        Vector2 sun = new Vector2(0.24f, 0.78f);
        for (int y = 0; y < h; y++) {
            float v = y / (float)(h - 1);
            Color baseC = v > 0.45f ? Color.Lerp(mid, top, (v - 0.45f) / 0.55f) : Color.Lerp(horizon, mid, v / 0.45f);
            for (int x = 0; x < w; x++) {
                float u = x / (float)(w - 1);
                float d = Vector2.Distance(new Vector2(u * 1.78f, v), new Vector2(sun.x * 1.78f, sun.y));
                float g = Mathf.Clamp01(1f - d / 0.38f);
                float core = Mathf.Clamp01(1f - d / 0.055f);
                Color c = Color.Lerp(baseC, glow, g * g * 0.75f);
                c = Color.Lerp(c, Color.white, Mathf.SmoothStep(0f, 1f, core));
                t.SetPixel(x, y, c);
            }
        }
        t.Apply();
        return t;
    }

    // Wicker: woven rows of light and dark strands
    static Texture2D WickerTexture() {
        int w = 256, h = 128;
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, true);
        Color light = Hex("D9A55B"), mid = Hex("B9823C"), dark = Hex("7A4B1E");
        int rows = 8, cols = 12;
        for (int y = 0; y < h; y++) {
            float rv = (y / (float)h) * rows;
            int row = Mathf.FloorToInt(rv);
            float fy = rv - row;
            for (int x = 0; x < w; x++) {
                float cv = (x / (float)w) * cols + (row % 2 == 0 ? 0f : 0.5f);
                float fx = cv - Mathf.Floor(cv);
                float strand = Mathf.Sin(fy * Mathf.PI);               // rounded strand profile
                float weave = Mathf.Sin(fx * Mathf.PI);
                Color c = Color.Lerp(mid, light, strand * (0.55f + 0.45f * weave));
                if (fy < 0.08f || fy > 0.92f) c = dark;                    // gaps between rows
                if (fx < 0.04f) c = Color.Lerp(c, dark, 0.6f);             // gaps between weaves
                t.SetPixel(x, y, c);
            }
        }
        t.Apply();
        return t;
    }

    // Grass: green with soft vertical blades
    static Texture2D GrassTexture() {
        int w = 256, h = 64;
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, true);
        Color a = Hex("5FA34A"), b = Hex("4C8E3C"), tip = Hex("7DBB5C");
        System.Random rng = new System.Random(3);
        float[] blade = new float[w];
        for (int x = 0; x < w; x++) blade[x] = (float)rng.NextDouble();
        for (int y = 0; y < h; y++) {
            for (int x = 0; x < w; x++) {
                float v = y / (float)h;
                Color c = Color.Lerp(b, a, 0.65f + 0.25f * Mathf.Sin(x * 0.3f + blade[x] * 3f));
                if (v > 0.8f && blade[x] > 0.7f) c = Color.Lerp(c, tip, 0.35f);
                t.SetPixel(x, y, c);
            }
        }
        t.Apply();
        return t;
    }

    // White rounded rectangle for 9-sliced UI panels
    static Texture2D RoundedRect(int size, int radius) {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++) {
            for (int x = 0; x < size; x++) {
                float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(radius - d + 0.5f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        t.Apply();
        return t;
    }

    // Basket body: a box that is wider at the top (flat-shaded, 24 vertices)
    static Mesh Frustum(float bottomW, float topW, float height, float bottomD, float topD) {
        float hb = bottomW / 2f, ht = topW / 2f, db = bottomD / 2f, dt = topD / 2f, y0 = -height / 2f, y1 = height / 2f;
        Vector3[] c = {
            new Vector3(-hb, y0, -db), new Vector3(hb, y0, -db), new Vector3(hb, y0, db), new Vector3(-hb, y0, db),
            new Vector3(-ht, y1, -dt), new Vector3(ht, y1, -dt), new Vector3(ht, y1, dt), new Vector3(-ht, y1, dt),
        };
        int[][] faces = {
            new[] { 0, 4, 5, 1 }, new[] { 1, 5, 6, 2 }, new[] { 2, 6, 7, 3 }, new[] { 3, 7, 4, 0 },
            new[] { 4, 7, 6, 5 }, new[] { 3, 0, 1, 2 },
        };
        Vector3[] v = new Vector3[24];
        Vector2[] uv = new Vector2[24];
        int[] tri = new int[36];
        Vector2[] quadUV = { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
        for (int f = 0; f < 6; f++) {
            for (int k = 0; k < 4; k++) { v[f * 4 + k] = c[faces[f][k]]; uv[f * 4 + k] = quadUV[k]; }
            int b = f * 4;
            tri[f * 6 + 0] = b; tri[f * 6 + 1] = b + 1; tri[f * 6 + 2] = b + 2;
            tri[f * 6 + 3] = b; tri[f * 6 + 4] = b + 2; tri[f * 6 + 5] = b + 3;
        }
        Mesh m = new Mesh();
        m.vertices = v;
        m.uv = uv;
        m.triangles = tri;
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }
}
