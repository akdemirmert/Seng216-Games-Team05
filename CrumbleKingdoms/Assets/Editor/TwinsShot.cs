using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Photographs a figure without starting the game: -executeMethod TwinsShot.Take, pictures in D:/ClaudeData/tmp/twins/shots.
public static class TwinsShot {
    const string Out = "D:/ClaudeData/tmp/twins/shots/";

    public static void Take() {
        Directory.CreateDirectory(Out);
        foreach (System.Type t in new[] { typeof(TwinsLook), typeof(EmpressLook) }) t.GetMethod("Register", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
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

        Shot("rest", HeroClass.Twins, 1, false, 12f, new Vector3(0f, 0.95f), 1.15f);
        Shot("rest_near", HeroClass.Twins, 1, false, 12f, new Vector3(0f, 1.42f), 0.5f);
        Shot("rest_left", HeroClass.Twins, -1, false, 12f, new Vector3(0f, 0.95f), 1.15f);
        Shot("sun_aim", HeroClass.Twins, 1, false, 125f, new Vector3(0f, 0.95f), 1.15f);
        Shot("sun_back", HeroClass.Twins, 1, false, 215f, new Vector3(0f, 0.95f), 1.15f);
        Shot("sun_thrown", HeroClass.Twins, 1, false, 60f, new Vector3(0f, 0.95f), 1.15f);
        Shot("moon_aim", HeroClass.Twins, 1, true, 125f, new Vector3(0f, 0.95f), 1.15f);
        Shot("moon_back", HeroClass.Twins, 1, true, 215f, new Vector3(0f, 0.95f), 1.15f);
        Shot("moon_thrown", HeroClass.Twins, 1, true, 60f, new Vector3(0f, 0.95f), 1.15f);
        Shot("eclipse", HeroClass.Eclipse, 1, false, 12f, new Vector3(0f, 1.15f), 1.95f);
        Shot("eclipse_near", HeroClass.Eclipse, 1, false, 12f, new Vector3(0f, 1.35f), 0.42f);
        foreach (HeroClass c in new[] { HeroClass.Twins, HeroClass.Eclipse, HeroClass.Empress }) { Save("cut_" + c, IconRenderer.Cutout(c)); Save("bust_" + c, IconRenderer.Bust(c)); Save("portrait_" + c, IconRenderer.Portrait(c)); }
        AssetDatabase.Refresh();
    }

    static void Save(string name, Sprite s) { if (s != null) File.WriteAllBytes(Out + name + ".png", s.texture.EncodeToPNG()); }

    static void Shot(string name, HeroClass c, int facing, bool moon, float arm, Vector3 look, float half) {
        Transform holder = new GameObject("Holder").transform;
        if (c == HeroClass.Eclipse) holder.position = new Vector3(0f, 1.2f, 0f);
        CommanderRig rig = c == HeroClass.Twins ? TwinsLook.Build(new Color(0.25f, 0.5f, 1f), facing, holder) : TwinsLook.BuildEclipse(new Color(0.25f, 0.5f, 1f), facing, holder);
        TwinsBody b = rig.GetComponent<TwinsBody>();
        if (b != null) { b.moonsTurn = moon; rig.SetArm(arm); for (int i = 0; i < 60; i++) { b.Pose(0.03f, false); b.sun.Pose(0.03f, false); b.moon.Pose(0.03f, false); } }
        Camera cam = new GameObject("Camera").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.42f, 0.58f, 0.75f);
        cam.fieldOfView = 20f;
        cam.nearClipPlane = 0.1f;
        cam.transform.position = holder.position + look + new Vector3(0f, 0.25f * half, -half / Mathf.Tan(10f * Mathf.Deg2Rad));
        cam.transform.LookAt(holder.position + look);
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
        Object.DestroyImmediate(holder.gameObject);
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(t);
    }
}
