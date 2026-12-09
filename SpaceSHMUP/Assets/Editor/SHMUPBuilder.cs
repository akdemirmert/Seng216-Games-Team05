using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Sets the project up from code, following the setup steps of chapters 31 and 32: layers and the collision matrix,
// script execution order, the materials, the prefabs (ProjectileHero, Weapon, Enemy_0-4, PowerUp) and __Scene_0
// (camera, _Hero with shield and five hardpoint Weapons, starfields) plus a small HUD. Running it again rebuilds it.
// Menu: Space SHMUP > Build Everything / Build Windows Player.
// Batch: Unity -batchmode -projectPath <this project> -executeMethod SHMUPBuilder.BuildWindows -quit
public static class SHMUPBuilder {
    const string Models = "Assets/Assets by Peter Burroughs/Models/";
    const string OtherPrefabs = "Assets/Assets by Peter Burroughs/Other Prefabs/";
    const string MatDir = "Assets/_Materials/", PrefabDir = "Assets/_Prefabs/";
    const string ScenePath = "Assets/__Scene_0.unity";
    const string ExePath = "Builds/Windows/Space SHMUP.exe";
    const int L_Hero = 8, L_Enemy = 9, L_ProjectileHero = 10, L_ProjectileEnemy = 11, L_PowerUp = 12;

    [MenuItem("Space SHMUP/Build Everything")]
    public static void BuildEverything() {
        SetUpLayersAndPhysics();
        SetExecutionOrder("Main", -75);
        SetExecutionOrder("Hero", -50);

        Material matShield = UnlitMat("Mat_Shield", "Shields.psd", new Color(0f, 1f, 0f, 1f));
        matShield.mainTextureScale = new Vector2(0.2f, 1f);
        matShield.mainTextureOffset = new Vector2(0.4f, 0f);
        Material matProjectile = UnlitMat("Mat_Projectile", null, Color.white);
        Material matPowerUp = UnlitMat("Mat_PowerUp", "PowerUp.psd", new Color(0f, 1f, 1f, 1f));
        Material matStars = UnlitMat("Mat_Starfield", "Space.png", Color.white);
        Material matStarsT = UnlitMat("Mat_Starfield_Transparent", "Space_Transparent.png", Color.white);
        AssetDatabase.SaveAssets();

        GameObject projectile = MakeProjectileHero(matProjectile);
        GameObject weapon = MakeWeapon();
        GameObject[] enemies = {
            MakeEnemy0(),
            FixEnemy(1), FixEnemy(2), FixEnemy(3), FixEnemy(4),
        };
        GameObject powerUp = MakePowerUp(matPowerUp);

        MakeScene(matShield, matStars, matStarsT, projectile, weapon, enemies, powerUp);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("[SH] project set up");
    }

    [MenuItem("Space SHMUP/Build Windows Player")]
    public static void BuildWindows() {
        BuildEverything();
        PlayerSettings.companyName = "Group 5";
        PlayerSettings.productName = "Space SHMUP";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 768;     // the chapter's 3:4 portrait Game pane
        PlayerSettings.defaultScreenHeight = 1024;
        PlayerSettings.resizableWindow = true;
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { ScenePath }, locationPathName = ExePath, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None,
        });
        Debug.Log("[SH] Build " + report.summary.result + ": " + ExePath + " (" + report.summary.totalErrors + " errors)");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    // ------------------------------------------------------------------ project settings
    static void SetUpLayersAndPhysics() {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tm.FindProperty("layers");
        string[] names = { "Hero", "Enemy", "ProjectileHero", "ProjectileEnemy", "PowerUp" };
        for (int i = 0; i < names.Length; i++) layers.GetArrayElementAtIndex(8 + i).stringValue = names[i];
        tm.ApplyModifiedPropertiesWithoutUndo();

        // Layer Collision Matrix of the chapter: Hero meets Enemy, ProjectileEnemy and PowerUp; Enemy meets Hero and
        // ProjectileHero; nothing else touches these five layers (not even Default).
        var allowed = new HashSet<(int, int)> {
            (L_Hero, L_Enemy), (L_Hero, L_ProjectileEnemy), (L_Hero, L_PowerUp), (L_Enemy, L_ProjectileHero),
        };
        for (int a = 0; a < 32; a++) {
            for (int b = a; b < 32; b++) {
                bool customA = a >= L_Hero && a <= L_PowerUp, customB = b >= L_Hero && b <= L_PowerUp;
                if (!customA && !customB) continue;   // leave Unity's own layers as they are
                bool collide = allowed.Contains((a, b)) || allowed.Contains((b, a));
                Physics.IgnoreLayerCollision(a, b, !collide);
            }
        }
        var dm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset")[0]);
        SerializedProperty matrix = dm.FindProperty("m_LayerCollisionMatrix");
        for (int a = 0; a < 32; a++) {
            uint row = 0;
            for (int b = 0; b < 32; b++) if (!Physics.GetIgnoreLayerCollision(a, b)) row |= 1u << b;
            matrix.GetArrayElementAtIndex(a).longValue = row;
        }
        dm.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetExecutionOrder(string className, int order) {
        MonoScript ms = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/__Scripts/" + className + ".cs");
        if (MonoImporter.GetExecutionOrder(ms) != order) MonoImporter.SetExecutionOrder(ms, order);
    }

    // ------------------------------------------------------------------ assets
    static Material UnlitMat(string name, string texture, Color color) {
        string path = MatDir + name + ".mat";
        Shader sh = Shader.Find("ProtoTools/UnlitAlpha");
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) {
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = sh;
        m.color = color;
        m.mainTexture = texture == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(MatDir + texture);
        EditorUtility.SetDirty(m);
        return m;
    }

    // GetComponent or AddComponent (Unity objects do not work with ??)
    static T Get<T>(GameObject go) where T : Component {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    static void SetLayer(GameObject go, int layer) {
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    static GameObject Save(GameObject go, string name) {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static Rigidbody KinematicBody(GameObject go, bool kinematic) {
        Rigidbody rb = Get<Rigidbody>(go);
        rb.useGravity = false;
        rb.isKinematic = kinematic;
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        return rb;
    }

    static void Bounds(GameObject go, BoundsCheck.eType type, float radius, bool keepOnScreen) {
        BoundsCheck bc = Get<BoundsCheck>(go);
        bc.boundsType = type;
        bc.radius = radius;
        bc.keepOnScreen = keepOnScreen;
    }

    static GameObject MakeProjectileHero(Material m) {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "ProjectileHero";
        go.transform.position = new Vector3(10, 0, 0);
        go.transform.localScale = new Vector3(0.25f, 1, 0.5f);
        go.layer = L_ProjectileHero;
        go.GetComponent<Renderer>().sharedMaterial = m;
        KinematicBody(go, false);
        go.GetComponent<BoxCollider>().size = new Vector3(1, 1, 10);   // also hits things a little off the z = 0 plane
        go.AddComponent<ProjectileHero>();
        Bounds(go, BoundsCheck.eType.outset, 1, false);
        return Save(go, "ProjectileHero");
    }

    static GameObject MakeWeapon() {
        GameObject go = new GameObject("Weapon");
        GameObject shot = new GameObject("ShotPoint");
        shot.transform.SetParent(go.transform, false);
        shot.transform.localPosition = new Vector3(0, 0, 1);
        go.AddComponent<Weapon>();
        return Save(go, "Weapon");
    }

    static void EnemyStats(Enemy e, float dropChance) {
        e.speed = 10;
        e.fireRate = 0.3f;
        e.health = 10;
        e.score = 100;
        e.powerUpDropChance = dropChance;
    }

    static GameObject MakeEnemy0() {
        GameObject go = new GameObject("Enemy_0");
        go.transform.position = new Vector3(0, 20, 0);
        go.transform.localScale = Vector3.one * 1.5f;
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Models + "enemy0.fbx"), go.transform);
        model.transform.localPosition = Vector3.zero;
        model.transform.localEulerAngles = new Vector3(90, 180, 0);
        model.transform.localScale = Vector3.one * 0.01f;
        CapsuleCollider cc = go.AddComponent<CapsuleCollider>();
        cc.radius = 1.2f;
        cc.height = 2.9f;
        KinematicBody(go, true);
        EnemyStats(go.AddComponent<Enemy_0>(), 0.25f);
        Bounds(go, BoundsCheck.eType.outset, 2, false);
        go.AddComponent<BlinkColorOnHit>();
        SetLayer(go, L_Enemy);
        return Save(go, "Enemy_0");
    }

    // Enemy_1-4 come ready-made with the starter package: move them into _Prefabs and add what the chapter adds.
    static GameObject FixEnemy(int n) {
        string name = "Enemy_" + n, path = PrefabDir + name + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) {
            string err = AssetDatabase.MoveAsset(OtherPrefabs + name + ".prefab", path);
            if (!string.IsNullOrEmpty(err)) throw new System.Exception("[SH] move " + name + ": " + err);
        }
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        switch (n) {
        case 1: {
            Enemy_1 e = Get<Enemy_1>(root);
            EnemyStats(e, 0.5f);
            Bounds(root, BoundsCheck.eType.outset, 2.5f, false);
            break;
        }
        case 2: {
            Enemy_2 e = Get<Enemy_2>(root);
            EnemyStats(e, 0.75f);
            e.lifeTime = 10;
            e.sinEccentricity = 0.6f;
            // flat-tangent key points of the chapter's rotation curve
            e.rotCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(0.1f, 0f, 0f, 0f), new Keyframe(0.4f, 0.5f, 0f, 0f),
                                            new Keyframe(0.6f, 0.5f, 0f, 0f), new Keyframe(0.9f, 1f, 0f, 0f), new Keyframe(1f, 1f, 0f, 0f));
            root.transform.Find("enemy2").localEulerAngles = Vector3.zero;   // LookAt now points the ship
            Bounds(root, BoundsCheck.eType.outset, 3, false);
            break;
        }
        case 3: {
            Enemy_3 e = Get<Enemy_3>(root);
            EnemyStats(e, 0.75f);
            e.lifeTime = 5;
            e.midpointYRange = new Vector2(1.5f, 3);
            e.drawDebugInfo = false;
            Bounds(root, BoundsCheck.eType.outset, 3, false);
            break;
        }
        case 4: {
            // unpack the nested model so its shields can be re-parented: Front under the ship, Left/Right under Front
            Transform model = root.transform.Find("enemy4");
            if (model != null && PrefabUtility.IsAnyPrefabInstanceRoot(model.gameObject)) {
                PrefabUtility.UnpackPrefabInstance(model.gameObject, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            }
            Transform front = Find(root.transform, "enemy4_shield_Front");
            Transform left = Find(root.transform, "enemy4_shield_Left");
            Transform right = Find(root.transform, "enemy4_shield_Right");
            front.SetParent(root.transform, true);
            left.SetParent(front, true);
            right.SetParent(front, true);
            foreach (Transform s in new[] { front, left, right }) {
                MeshCollider mc = Get<MeshCollider>(s.gameObject);
                mc.convex = true;
            }
            foreach (Transform s in new[] { root.transform, front, left, right }) {
                EnemyShield es = Get<EnemyShield>(s.gameObject);
                es.health = 10;
            }
            Enemy_4 e = Get<Enemy_4>(root);
            EnemyStats(e, 1f);
            e.health = 0;   // the ship's health lives in its EnemyShield
            e.duration = 4;
            Bounds(root, BoundsCheck.eType.inset, 8, false);
            break;
        }
        }
        if (root.GetComponent<BlinkColorOnHit>() == null) root.AddComponent<BlinkColorOnHit>();
        SetLayer(root, L_Enemy);
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return saved;
    }

    static Transform Find(Transform t, string name) {
        foreach (Transform c in t.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c;
        throw new System.Exception("[SH] not found: " + name);
    }

    static GameObject MakePowerUp(Material cubeMat) {
        GameObject go = new GameObject("PowerUp");
        go.transform.position = new Vector3(10, 0, 0);
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = "M";
        tm.offsetZ = -2;
        tm.characterSize = 0.5f;
        tm.lineSpacing = 1;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.tabSize = 4;
        tm.fontSize = 38;
        tm.fontStyle = FontStyle.Bold;
        tm.richText = true;
        tm.font = font;
        tm.color = Color.white;
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = 1;
        rb.linearDamping = 0;
        rb.angularDamping = 0;
        rb.useGravity = false;
        rb.isKinematic = false;
        rb.constraints = RigidbodyConstraints.FreezePositionZ;

        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "PowerCube";
        cube.transform.SetParent(go.transform, false);
        cube.transform.localScale = Vector3.one * 2;
        cube.GetComponent<Renderer>().sharedMaterial = cubeMat;
        cube.GetComponent<BoxCollider>().isTrigger = true;

        Bounds(go, BoundsCheck.eType.inset, 1, true);
        go.AddComponent<PowerUp>();
        SetLayer(go, L_PowerUp);
        return Save(go, "PowerUp");
    }

    // ------------------------------------------------------------------ scene
    static void MakeScene(Material matShield, Material matStars, Material matStarsT, GameObject projectile, GameObject weaponPrefab,
                          GameObject[] enemies, GameObject powerUp) {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        foreach (GameObject r in scene.GetRootGameObjects()) {
            if (r.name != "_MainCamera" && r.name != "Directional Light") Object.DestroyImmediate(r);
        }

        GameObject light = GameObject.Find("Directional Light");
        light.transform.SetPositionAndRotation(new Vector3(20, 20, 0), Quaternion.Euler(50, -30, 0));

        GameObject camGO = GameObject.Find("_MainCamera");
        // a rebuild starts the camera clean: drop the game components a previous run added
        foreach (MonoBehaviour mb in camGO.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(mb);
        camGO.transform.SetPositionAndRotation(new Vector3(0, 0, -10), Quaternion.identity);
        Camera cam = camGO.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0, 0, 0, 1);
        cam.orthographic = true;
        cam.orthographicSize = 40;
        cam.farClipPlane = 100;

        // _Hero
        GameObject hero = new GameObject("_Hero");
        GameObject ship = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Models + "heroShip.fbx"), hero.transform);
        ship.transform.localPosition = Vector3.zero;
        ship.transform.localEulerAngles = new Vector3(-90, 0, 0);
        ship.transform.localScale = Vector3.one * 0.01f;
        Hero h = hero.AddComponent<Hero>();
        KinematicBody(hero, true);
        Bounds(hero, BoundsCheck.eType.inset, 4, true);

        GameObject shield = GameObject.CreatePrimitive(PrimitiveType.Quad);
        shield.name = "Shield";
        shield.transform.SetParent(hero.transform, false);
        shield.transform.localScale = Vector3.one * 8;
        Object.DestroyImmediate(shield.GetComponent<MeshCollider>());
        shield.AddComponent<SphereCollider>().isTrigger = true;
        shield.GetComponent<Renderer>().sharedMaterial = matShield;
        shield.AddComponent<Shield>();

        h.weapons = new Weapon[5];
        for (int i = 0; i < 5; i++) {
            Transform hp = ship.transform.Find("hardpoint_" + i);
            GameObject w = (GameObject)PrefabUtility.InstantiatePrefab(weaponPrefab, hp);
            w.transform.localPosition = Vector3.zero;
            w.transform.localRotation = Quaternion.identity;
            w.transform.localScale = Vector3.one;
            h.weapons[i] = w.GetComponent<Weapon>();
        }
        h.projectilePrefab = projectile;
        h.projectileSpeed = 40;
        SetLayer(hero, L_Hero);

        // starfield: a far background and two scrolling foreground panels
        Star("StarfieldBG", new Vector3(0, 0, 10), new Vector3(80, 80, 1), matStars);
        Transform fg0 = Star("StarfieldFG_0", new Vector3(0, 0, 5), new Vector3(160, 160, 1), matStarsT);
        Transform fg1 = Star("StarfieldFG_1", new Vector3(0, 0, 5), new Vector3(160, 160, 1), matStarsT);

        // _MainCamera runs the game
        Bounds(camGO, BoundsCheck.eType.center, 1, false);
        Main main = camGO.AddComponent<Main>();
        main.spawnEnemies = true;
        var list = new List<GameObject>();
        int[] counts = { 6, 3, 3, 3, 1 };   // Enemy_0 common, Enemy_4 rare
        for (int i = 0; i < 5; i++) for (int k = 0; k < counts[i]; k++) list.Add(enemies[i]);
        main.prefabEnemies = list.ToArray();
        main.enemySpawnPerSecond = 0.5f;
        main.enemyInsetDefault = 1.5f;
        main.gameRestartDelay = 2;
        main.prefabPowerUp = powerUp;
        GameObject blasterModel = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "weapon_Blaster.fbx");
        GameObject spreadModel = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "weapon_SpreadShot.fbx");
        Color spreadBlue = new Color(0.42f, 0.8f, 0.9f, 1f), shieldGreen = new Color(0.36f, 0.75f, 0.24f, 1f);
        main.weaponDefinitions = new[] {
            new WeaponDefinition { type = eWeaponType.blaster, letter = "B", powerUpColor = Color.white, weaponModelPrefab = blasterModel,
                                   projectilePrefab = projectile, projectileColor = Color.white, damageOnHit = 1, delayBetweenShots = 0.2f, velocity = 50 },
            new WeaponDefinition { type = eWeaponType.spread, letter = "S", powerUpColor = spreadBlue, weaponModelPrefab = spreadModel,
                                   projectilePrefab = projectile, projectileColor = spreadBlue, damageOnHit = 1, delayBetweenShots = 0.4f, velocity = 50 },
            new WeaponDefinition { type = eWeaponType.shield, letter = "O", powerUpColor = shieldGreen, velocity = 50 },
        };
        main.powerUpFrequency = new[] { eWeaponType.blaster, eWeaponType.blaster, eWeaponType.spread, eWeaponType.shield };

        Parallax par = camGO.AddComponent<Parallax>();
        par.playerTrans = hero.transform;
        par.panels = new[] { fg0, fg1 };

        MakeHUD();
        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    static Transform Star(string name, Vector3 pos, Vector3 scale, Material m) {
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = name;
        q.transform.position = pos;
        q.transform.localScale = scale;
        q.GetComponent<Renderer>().sharedMaterial = m;
        return q.transform;
    }

    // ------------------------------------------------------------------ HUD (polish)
    static void MakeHUD() {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GameObject canvasGO = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(768, 1024);
        scaler.matchWidthOrHeight = 0.5f;
        Transform c = canvasGO.transform;
        HUD hud = canvasGO.AddComponent<HUD>();

        Color white = new Color(1f, 1f, 1f, 0.9f), dim = new Color(0.7f, 0.85f, 1f, 0.75f);
        hud.scoreText = Label(c, "Score", font, new Vector2(0, 1), new Vector2(18, -14), 26, TextAnchor.UpperLeft, white, "SCORE  000000");
        hud.highText = Label(c, "High", font, new Vector2(1, 1), new Vector2(-18, -14), 20, TextAnchor.UpperRight, dim, "HIGH  000000");
        hud.weaponText = Label(c, "Weapon", font, new Vector2(1, 0), new Vector2(-18, 14), 20, TextAnchor.LowerRight, dim, "BLASTER  x1");
        Label(c, "ShieldLabel", font, new Vector2(0, 0), new Vector2(18, 38), 16, TextAnchor.LowerLeft, dim, "SHIELD");
        hud.gameOverText = Label(c, "GameOver", font, new Vector2(0.5f, 0.5f), Vector2.zero, 56, TextAnchor.MiddleCenter, white, "GAME OVER");
        hud.gameOverText.GetComponent<RectTransform>().sizeDelta = new Vector2(700, 120);

        hud.shieldPips = new Image[4];
        for (int i = 0; i < 4; i++) {
            GameObject pip = new GameObject("ShieldPip_" + i, typeof(RectTransform), typeof(Image));
            pip.transform.SetParent(c, false);
            RectTransform rt = (RectTransform)pip.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 0);
            rt.anchoredPosition = new Vector2(18 + i * 30, 16);
            rt.sizeDelta = new Vector2(24, 12);
            Image img = pip.GetComponent<Image>();
            img.color = hud.pipOff;
            img.raycastTarget = false;
            hud.shieldPips[i] = img;
        }
    }

    static Text Label(Transform parent, string name, Font font, Vector2 anchor, Vector2 pos, int size, TextAnchor align, Color color, string text) {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(360, 40);
        Text t = go.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.alignment = align;
        t.color = color;
        t.text = text;
        t.raycastTarget = false;
        Outline o = go.AddComponent<Outline>();
        o.effectColor = new Color(0, 0, 0, 0.6f);
        return t;
    }
}
