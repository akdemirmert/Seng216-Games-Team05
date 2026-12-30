using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Photographs a figure without starting the game: -executeMethod LoversShot.Take, pictures in D:/ClaudeData/tmp/lovers/shots.
public static class LoversShot {
    const string Out = "D:/ClaudeData/tmp/lovers/shots/";

    public static void Take() {
        Directory.CreateDirectory(Out);
        foreach (System.Type t in new[] { typeof(TwinsLook), typeof(LoversLook), typeof(EmpressLook), typeof(LoversWeapons) }) t.GetMethod("Register", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
        Stage();
        Vector3 mid = new Vector3(0f, 0.75f);
        for (int w = 0; w < 4; w++) { Shot("her" + w, HeroClass.Lovers, 1, w, 12f, mid, 0.95f); Shot("him" + w, HeroClass.LoversHim, 1, w, 12f, mid, 0.95f); }
        for (int w = 0; w < 4; w++) { Shot("her_aim" + w, HeroClass.Lovers, 1, w, 125f, mid, 1.05f); Shot("him_aim" + w, HeroClass.LoversHim, 1, w, 125f, mid, 1.05f); }
        Shot("her_face", HeroClass.Lovers, 1, 0, 12f, new Vector3(0f, 1.18f), 0.36f);
        Shot("him_face", HeroClass.LoversHim, 1, 0, 12f, new Vector3(0f, 1.18f), 0.36f);
        Shot("her_hem", HeroClass.Lovers, 1, 0, 12f, new Vector3(0f, 0.3f), 0.4f);
        Save("bust_two", IconRenderer.Bust(HeroClass.Lovers, true));
        foreach (HeroClass c in new[] { HeroClass.Lovers, HeroClass.LoversHim, HeroClass.LoversOne }) { Save("cut_" + c, IconRenderer.Cutout(c)); Save("bust_" + c, IconRenderer.Bust(c)); Save("portrait_" + c, IconRenderer.Portrait(c)); }
        for (int i = 0; i < 12; i++) { WeaponId w = (WeaponId)(i < 4 ? (int)WeaponId.LoveLetter + i : (int)WeaponId.FiveCuts + i - 4); Save("icon_" + i.ToString("00"), IconRenderer.Weapon(w)); }
        AssetDatabase.Refresh();
    }

    static void Save(string name, Sprite s) { if (s != null) File.WriteAllBytes(Out + name + ".png", s.texture.EncodeToPNG()); }

    public static void Him() {
        ClassLooksReady();
        Stage();
        Shot("k_0", HeroClass.LoversHim, 1, 0, 12f, new Vector3(0f, 0.75f), 0.95f);
        Shot("k_1", HeroClass.LoversHim, 1, 1, 12f, new Vector3(0f, 0.75f), 0.95f);
        Shot("k_2", HeroClass.LoversHim, -1, 0, 12f, new Vector3(0f, 0.75f), 0.95f);
        Shot("k_3", HeroClass.LoversHim, 1, 3, 12f, new Vector3(0f, 1.1f), 0.42f);
        Save("k_cut", IconRenderer.Cutout(HeroClass.LoversHim));
    }

    static void ClassLooksReady() {
        Directory.CreateDirectory(Out);
        foreach (System.Type t in new[] { typeof(TwinsLook), typeof(LoversLook), typeof(EmpressLook), typeof(LoversWeapons) }) t.GetMethod("Register", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
    }

    // The giants: -executeMethod LoversShot.Dance -at 20,24.5,...
    public static void Dance() {
        Stage();
        Transform holder = new GameObject("Holder").transform;
        LoversPair p = LoversPair.Create(holder, new Color(0.25f, 0.5f, 1f));
        string[] a = System.Environment.GetCommandLineArgs();
        string[] at = a[System.Array.IndexOf(a, "-at") + 1].Split(',');
        foreach (string s in at) {
            bool side = s.EndsWith("s"), near = s.EndsWith("n"), portrait = s.StartsWith("p");
            float t = portrait ? 0f : float.Parse(s.TrimEnd('s', 'n'), System.Globalization.CultureInfo.InvariantCulture);
            if (portrait) p.At(LoversDance.Portrait, 0f, true);
            else { p.At(LoversDance.Whole, t - 1f, true); for (int i = 1; i <= 60; i++) p.At(LoversDance.Whole, t - 1f + i / 60f, false, 1f / 60f); }
            Vector3 look = near ? (p.she.head.position + p.he.head.position) * 0.5f + Vector3.up * 0.12f : new Vector3(0f, 1.05f, 0f);
            Photo("d" + s, look, near ? 0.5f : 1.35f, side ? 90f : 0f);
        }
    }

    static void Stage() {
        Directory.CreateDirectory(Out);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        Light l = new GameObject("Sun").AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1.3f;
        l.color = new Color(1f, 0.96f, 0.88f);
        l.shadows = LightShadows.Soft;
        l.transform.rotation = Quaternion.Euler(42f, 32f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.5f, 0.55f, 0.62f);
        ModelKit.Part(null, PrimitiveType.Cube, new Vector3(0f, -0.05f, 0f), new Vector3(6f, 0.1f, 4f), Mats.Lit(new Color(0.6f, 0.58f, 0.55f), 0.1f));
    }

    static void Shot(string name, HeroClass c, int facing, int weapon, float arm, Vector3 look, float half) {
        Transform holder = new GameObject("Holder").transform;
        CommanderRig rig = ClassLooks.Commander(c, new Color(0.25f, 0.5f, 1f), facing, holder);
        LoverBody b = rig.GetComponent<LoverBody>();
        if (b != null) { b.holds = (WeaponId)((int)c * 4 + weapon); rig.SetArm(arm); for (int i = 0; i < 60; i++) { b.Pose(0.03f, false); b.figure.Pose(0.03f, false); } }
        Photo(name, look, half, 0f);
        Object.DestroyImmediate(holder.gameObject);
    }

    static void Photo(string name, Vector3 look, float half, float round) {
        Camera cam = new GameObject("Camera").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.42f, 0.58f, 0.75f);
        cam.fieldOfView = 20f;
        cam.nearClipPlane = 0.1f;
        cam.transform.position = look + Quaternion.Euler(0f, round, 0f) * new Vector3(0f, 0.25f * half, -half / Mathf.Tan(10f * Mathf.Deg2Rad));
        cam.transform.LookAt(look);
        RenderTexture rt = new RenderTexture(720, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        Texture2D t = new Texture2D(720, 720, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, 720, 720), 0, 0);
        t.Apply();
        File.WriteAllBytes(Out + name + ".png", t.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(cam.gameObject);
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(t);
    }
}
