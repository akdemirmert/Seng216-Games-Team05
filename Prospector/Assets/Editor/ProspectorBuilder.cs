using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Sets the project up from code, following the setup steps of chapters 33 and 34: sprite import settings, the
// CardSprites asset, sorting layers, PrefabCard and FloatingScore, and __Prospector_Scene_0 of the starter package
// (camera with the game scripts, background quad, Canvas with the text fields). Running it again rebuilds it.
// Menu: Prospector > Build Everything / Build Windows Player.
// Batch: Unity -batchmode -projectPath <this project> -executeMethod ProspectorBuilder.BuildWindows -quit
public static class ProspectorBuilder {
    const string SpriteDir = "Assets/_Sprites/", PrefabDir = "Assets/_Prefabs/";
    const string FontDir = "Assets/TextMesh Pro/Resources/Fonts & Materials/";
    const string ScenePath = "Assets/__Prospector_Scene_0.unity";
    const string ExePath = "Builds/Windows/Prospector Solitaire.exe";

    [MenuItem("Prospector/Build Everything")]
    public static void BuildEverything() {
        SetUpSortingLayers();
        ImportSprites();
        ImportBackground();

        CardSpritesSO cardSprites = MakeCardSprites();
        GameObject card = MakePrefabCard();
        Material highScoreMat = SetUpFontMaterials();
        GameObject floatingScore = MakeFloatingScore();

        MakeScene(cardSprites, card, floatingScore, highScoreMat);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        PlayerSettings.companyName = "Group 5";
        PlayerSettings.productName = "Prospector Solitaire";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1024;      // the chapter's 4:3 Game pane
        PlayerSettings.defaultScreenHeight = 768;
        PlayerSettings.resizableWindow = false;
        PlayerSettings.defaultWebScreenWidth = 1024;
        PlayerSettings.defaultWebScreenHeight = 768;
        AssetDatabase.SaveAssets();
        Debug.Log("[PR] project set up");
    }

    [MenuItem("Prospector/Build Windows Player")]
    public static void BuildWindows() {
        BuildEverything();
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { ScenePath }, locationPathName = ExePath, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None,
        });
        Debug.Log("[PR] Build " + report.summary.result + ": " + ExePath + " (" + report.summary.totalErrors + " errors)");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    // ------------------------------------------------------------------ project settings
    // The lowest layer in the list is drawn in front of all others
    static void SetUpSortingLayers() {
        string[] names = { "Row0", "Row1", "Row2", "Row3", "Discard", "Draw", "Target" };
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tm.FindProperty("m_SortingLayers");
        layers.arraySize = names.Length + 1;           // element 0 is Unity's "Default"
        for (int i = 0; i < names.Length; i++) {
            SerializedProperty layer = layers.GetArrayElementAtIndex(i + 1);
            layer.FindPropertyRelative("name").stringValue = names[i];
            layer.FindPropertyRelative("uniqueID").longValue = 3300 + i;
            layer.FindPropertyRelative("locked").boolValue = false;
        }
        tm.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------ assets
    static void ImportSprites() {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteDir.TrimEnd('/') })) {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            bool isRank = path.EndsWith("/Rank.png");
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = isRank ? SpriteImportMode.Multiple : SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.maxTextureSize = 1024;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            if (isRank) SliceRanks(ti);
            ti.SaveAndReimport();
        }
    }

    // Sprite Editor > Slice > Grid By Cell Size 32 x 32: Rank_0 to Rank_15
    static void SliceRanks(TextureImporter ti) {
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider data = factory.GetSpriteEditorDataProviderFromObject(ti);
        data.InitSpriteEditorDataProvider();
        SpriteRect[] old = data.GetSpriteRects();
        var rects = new List<SpriteRect>();
        for (int i = 0; i < 16; i++) {
            string name = "Rank_" + i;
            SpriteRect known = old.FirstOrDefault(r => r.name == name);
            rects.Add(new SpriteRect {
                name = name, rect = new Rect(i * 32, 0, 32, 32), alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f),
                spriteID = known != null ? known.spriteID : GUID.Generate(),
            });
        }
        data.SetSpriteRects(rects.ToArray());
        var names = data.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (names != null) names.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        data.Apply();
    }

    // Opaque picture without alpha, small through crunch compression
    static void ImportBackground() {
        var ti = (TextureImporter)AssetImporter.GetAtPath("Assets/Materials/ProspectorBackground.png");
        ti.alphaSource = TextureImporterAlphaSource.None;
        ti.textureCompression = TextureImporterCompression.Compressed;
        ti.crunchedCompression = true;
        ti.compressionQuality = 100;
        ti.filterMode = FilterMode.Bilinear;
        ti.SaveAndReimport();
    }

    static Sprite LoadSprite(string name) {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + name + ".png");
        if (s == null) Debug.LogError("[PR] sprite not found: " + name);
        return s;
    }

    static CardSpritesSO MakeCardSprites() {
        const string path = "Assets/CardSprites.asset";
        CardSpritesSO so = AssetDatabase.LoadAssetAtPath<CardSpritesSO>(path);
        if (so == null) {
            so = ScriptableObject.CreateInstance<CardSpritesSO>();
            AssetDatabase.CreateAsset(so, path);
        }
        so.cardBack = LoadSprite("Card_Back");
        so.cardBackGold = LoadSprite("Card_Back_Gold");
        so.cardFront = LoadSprite("Card_Front");
        so.cardFrontGold = LoadSprite("Card_Front_Gold");
        so.suitClub = LoadSprite("Suit_Club");
        so.suitDiamond = LoadSprite("Suit_Diamond");
        so.suitHeart = LoadSprite("Suit_Heart");
        so.suitSpade = LoadSprite("Suit_Spade");

        so.faceSprites = (from rank in new[] { 11, 12, 13 } from suit in "CDHS" select LoadSprite("FaceCard_" + rank + suit)).ToArray();

        Sprite[] ranks = AssetDatabase.LoadAllAssetsAtPath(SpriteDir + "Rank.png").OfType<Sprite>().ToArray();
        so.rankSprites = Enumerable.Range(0, 14).Select(i => ranks.First(s => s.name == "Rank_" + i)).ToArray();
        EditorUtility.SetDirty(so);
        return so;
    }

    static GameObject Save(GameObject go, string name) {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject MakePrefabCard() {
        GameObject go = new GameObject("PrefabCard");
        go.AddComponent<SpriteRenderer>().sprite = LoadSprite("Card_Front");
        go.AddComponent<BoxCollider2D>().size = new Vector2(2.56f, 3.56f);
        go.AddComponent<CardProspector>();
        return Save(go, "PrefabCard");
    }

    // ------------------------------------------------------------------ text
    // White text gets a black outline through the font's own material, the high score a material without outline
    static Material SetUpFontMaterials() {
        TMP_FontAsset font = Font;
        font.material.SetFloat("_FaceDilate", 0.2f);
        font.material.EnableKeyword("OUTLINE_ON");
        font.material.SetColor("_OutlineColor", Color.black);
        font.material.SetFloat("_OutlineWidth", 0.2f);
        EditorUtility.SetDirty(font.material);

        const string path = FontDir + "LiberationSans SDF - HighScore.mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CopyAsset(FontDir + "LiberationSans SDF - Outline.mat", path);
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        m.SetFloat("_FaceDilate", 0.2f);
        m.DisableKeyword("OUTLINE_ON");
        m.SetFloat("_OutlineWidth", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static TMP_FontAsset Font {
        get { return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontDir + "LiberationSans SDF.asset"); }
    }

    static TextMeshProUGUI MakeText(Transform parent, string name, string text, float fontSize, Vector2 size, Vector2 anchor, float pivotY,
                                    TextAlignmentOptions alignment) {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.font = Font;
        t.text = text;
        t.fontSize = fontSize;
        t.fontStyle = FontStyles.Bold;
        t.color = Color.white;
        t.alignment = alignment;
        t.textWrappingMode = TextWrappingModes.NoWrap;

        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, pivotY);
        rt.sizeDelta = size;
        rt.anchoredPosition3D = Vector3.zero;
        return t;
    }

    static GameObject MakeFloatingScore() {
        GameObject go = MakeText(null, "FloatingScore", "+104", 48, new Vector2(200, 50), new Vector2(0.5f, 0.5f), 0.5f,
                                 TextAlignmentOptions.Center).gameObject;
        go.AddComponent<BezierMover>();
        go.AddComponent<FloatingScore>();
        return Save(go, "FloatingScore");
    }

    // ------------------------------------------------------------------ scene
    static void MakeScene(CardSpritesSO cardSprites, GameObject card, GameObject floatingScore, Material highScoreMat) {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        foreach (GameObject root in scene.GetRootGameObjects()) {
            if (root.name != "_MainCamera") Object.DestroyImmediate(root);
        }

        // _MainCamera carries all the game scripts
        GameObject cam = GameObject.Find("_MainCamera");
        cam.transform.position = new Vector3(0, 0, -40);
        Camera c = cam.GetComponent<Camera>();
        c.orthographic = true;
        c.orthographicSize = 10;
        foreach (MonoBehaviour old in cam.GetComponents<MonoBehaviour>().Reverse()) Object.DestroyImmediate(old);

        cam.AddComponent<JsonParseDeck>().jsonDeckFile = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/JSON_Deck.json");
        Deck deck = cam.AddComponent<Deck>();
        deck.cardSprites = cardSprites;
        deck.prefabCard = card;
        deck.prefabSprite = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "PrefabSprite.prefab");
        cam.AddComponent<JsonParseLayout>().jsonLayoutFile = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/JSON_Layout.json");
        cam.AddComponent<Prospector>();
        cam.AddComponent<ScoreManager>().floatingScorePrefab = floatingScore;
        UITextManager ui = cam.AddComponent<UITextManager>();

        // The background fills the 4:3 view exactly
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "ProspectorBackground";
        quad.transform.position = new Vector3(0, 0, 10);
        quad.transform.localScale = new Vector3(26.667f, 20, 1);
        quad.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_ProspectorBackground.mat");

        GameObject canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.layer = LayerMask.NameToLayer("UI");
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal
                                        | AdditionalCanvasShaderChannels.Tangent;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1024, 768);
        scaler.matchWidthOrHeight = 1;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        Transform ct = canvasGO.transform;
        MakeText(ct, "ScoreBoard", "+104", 60, new Vector2(200, 50), new Vector2(0.5f, 0.95f), 0.5f, TextAlignmentOptions.Center)
            .gameObject.AddComponent<ScoreBoard>();
        ui.gameOverText = MakeText(ct, "GameOver", "Game Over", 72, new Vector2(600, 100), new Vector2(0.5f, 0.8f), 0f, TextAlignmentOptions.Bottom);
        ui.roundResultText = MakeText(ct, "RoundResult", "You got the high score!\nHigh score: 124", 36, new Vector2(600, 100),
                                      new Vector2(0.5f, 0.8f), 1f, TextAlignmentOptions.Top);
        TextMeshProUGUI high = MakeText(ct, "HighScore", "High score: 1,000", 20, new Vector2(200, 32), new Vector2(0.85f, 0.95f), 1f,
                                        TextAlignmentOptions.Bottom);
        high.fontStyle = FontStyles.Normal;
        high.color = Color.black;
        high.fontSharedMaterial = highScoreMat;
        ui.highScoreText = high;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
