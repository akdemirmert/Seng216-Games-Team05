using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Renders the real 3D models to sprites once (weapon icons, class portraits) and caches them for the
// whole game. A temporary orthographic camera looks at a temporary copy of the model far below the
// world (IconStage layer); everything temporary is removed in the same frame.
// Returns null when rendering is impossible; UIKit then draws a coloured circle with an initial.
public static class IconRenderer {
    const int Size = 256;
    static readonly Vector3 Stage = new Vector3(0f, -500f, 0f);
    static readonly Dictionary<WeaponId, Sprite> weapons = new Dictionary<WeaponId, Sprite>();
    static readonly Dictionary<HeroClass, Sprite> portraits = new Dictionary<HeroClass, Sprite>(), busts = new Dictionary<HeroClass, Sprite>(),
                                                    cutouts = new Dictionary<HeroClass, Sprite>();
    static readonly HashSet<string> failed = new HashSet<string>();

    public static Sprite Weapon(WeaponId id) {
        if (weapons.TryGetValue(id, out Sprite s) && s != null) return s;
        WeaponDef def = WeaponDefs.Get(id);
        s = Render("weapon " + id, holder => {
            WeaponFactory.CreateModel(id, holder);
            holder.localRotation = Quaternion.Euler(12f, -28f, 38f);   // pointing up-right, slightly turned: reads as 3D
        }, UIKit.SlotColor, def.color, false);
        if (s != null) weapons[id] = s;
        return s;
    }

    public static Sprite Portrait(HeroClass c) {
        if (portraits.TryGetValue(c, out Sprite s) && s != null) return s;
        Color color = ClassDefs.Get(c).color;
        s = Render("portrait " + c, holder => {
            CommanderModel.Build(c, color, 1, holder);
            holder.localRotation = Quaternion.Euler(0f, -18f, 0f);     // three-quarter view
            Bare(holder);
        }, Color.Lerp(UIKit.SlotColor, color, 0.3f), color, true);
        if (s != null) portraits[c] = s;
        return s;
    }

    // The same picture uncut, a square that fills a tile of the select screen.
    public static Sprite Bust(HeroClass c, bool couple = false) {
        if (couple) return Couple();
        if (busts.TryGetValue(c, out Sprite s) && s != null) return s;
        Color color = ClassDefs.Get(c).color;
        s = Render("bust " + c, holder => {
            CommanderModel.Build(c, color, 1, holder);
            holder.localRotation = Quaternion.Euler(0f, -18f, 0f);
            Bare(holder);
        }, Color.Lerp(new Color(0.02f, 0.022f, 0.035f), color, 0.22f), color, true, 0f);
        if (s != null) busts[c] = s;
        return s;
    }

    // Both of the Lovers, for their tile.
    static Sprite Couple() {
        if (others.TryGetValue("the two", out Sprite s) && s != null) return s;
        Color color = ClassDefs.Get(HeroClass.Lovers).color;
        s = Render("the two", holder => {
            CommanderModel.Build(HeroClass.Lovers, color, 1, holder).transform.localPosition = new Vector3(-0.17f, 0f, -0.2f);
            CommanderModel.Build(HeroClass.LoversHim, color, -1, holder).transform.localPosition = new Vector3(0.24f, 0.03f, 0.2f);
            Bare(holder);
        }, Color.Lerp(new Color(0.02f, 0.022f, 0.035f), color, 0.22f), color, true, 0f);
        if (s != null) others["the two"] = s;
        return s;
    }

    // The Lovers with nothing in their hands: a sword would hide his face.
    static void Bare(Transform holder) { foreach (LoverBody l in holder.GetComponentsInChildren<LoverBody>()) { l.empty = true; l.Pose(0f, true); } }

    // The commander from the chest up with nothing behind him, for the pictures on the battle cards (HudPortrait).
    const int CutoutSize = 512;
    // How much of him: half the height of the picture (metres) and how far its middle is above his neck.
    static Vector2 CutoutFrame(HeroClass c) {
        switch (c) {
            case HeroClass.Wizard: return new Vector2(0.98f, 0.36f);
            case HeroClass.Gambler: return new Vector2(0.88f, 0.28f);
            case HeroClass.Lich: return new Vector2(0.92f, 0.26f);
            case HeroClass.Empress: return new Vector2(0.72f, 0.17f);
            case HeroClass.DeathEmpress: return new Vector2(1.12f, 0.42f);
            case HeroClass.Devourer: return new Vector2(0.6f, 0.13f);
            case HeroClass.Professor: return new Vector2(0.7f, 0.2f);
            case HeroClass.Deimos: return new Vector2(0.78f, 0.12f);
            case HeroClass.ProfessorGiant: return new Vector2(1.15f, 0.1f);
            case HeroClass.Twins: return new Vector2(0.9f, 0.13f);
            case HeroClass.Lovers: return new Vector2(0.62f, 0.12f);
            case HeroClass.LoversHim: return new Vector2(0.66f, 0.13f);
            case HeroClass.LoversOne: return new Vector2(0.98f, 0.12f);
            case HeroClass.Eclipse: return new Vector2(0.42f, 0.13f);
            default: return new Vector2(0.8f, 0.2f);
        }
    }
    public static Sprite Cutout(HeroClass c) {
        if (cutouts.TryGetValue(c, out Sprite s) && s != null) return s;
        Color color = ClassDefs.Get(c).color;
        s = Render("cutout " + c, holder => {
            CommanderModel.Build(c, color, 1, holder);
            holder.localRotation = Quaternion.Euler(0f, c == HeroClass.LoversOne ? 4f : 24f, 0f);        // facing us, a little to the right (two of them: side by side)
            MusicSheets pages = holder.GetComponentInChildren<MusicSheets>();
            if (pages != null) pages.gameObject.SetActive(false);        // they would hang in front of his face
            TwinsBody two = holder.GetComponentInChildren<TwinsBody>();
            if (two != null) two.Close();
            Bare(holder);
        }, Color.black, color, true, null, CutoutFrame(c));
        if (s != null) cutouts[c] = s;
        return s;
    }

    // Anything else that needs a picture of itself (the caller keeps it).
    static readonly Dictionary<string, Sprite> others = new Dictionary<string, Sprite>();
    public static Sprite Custom(string key, Action<Transform> build, Color glow, bool portrait) {
        if (others.TryGetValue(key, out Sprite s) && s != null) return s;
        s = Render(key, holder => { build(holder); if (portrait) holder.localRotation = Quaternion.Euler(0f, -16f, 0f); }, UIKit.SlotColor, glow, portrait);
        if (s != null) others[key] = s;
        return s;
    }

    // cut: the share of the edge that is rounded off (0 = a plain square, 1 = a circle).
    static Sprite Render(string key, Action<Transform> build, Color background, Color glow, bool portrait, float? cut = null, Vector2? cutout = null) {
        if (failed.Contains(key)) return null;
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) { failed.Add(key); return null; }
        GameObject stage = null, camGo = null;
        RenderTexture rt = null;
        try {
            stage = new GameObject("[IconStage] " + key);
            stage.transform.position = Stage;
            Transform holder = new GameObject("Holder").transform;
            holder.SetParent(stage.transform, false);
            build(holder);

            Bounds b = ModelBounds(stage);
            holder.position += Stage - b.center;     // centre the model on the stage
            b.center = Stage;
            Frame(b, portrait, out Vector3 look, out float halfSize);
            if (cut == 0f) { look = stage.GetComponentInChildren<CommanderRig>().head.position + new Vector3(0f, 0.2f, 0f); if (key == "the two") look = Stage + new Vector3(0.03f, 0.42f, 0f); halfSize = stage.GetComponentInChildren<TwinsBody>() != null || key == "the two" ? 0.62f : 0.52f; }   // a bust: just the head and shoulders
            if (key == "portrait Eclipse") { look = stage.GetComponentInChildren<CommanderRig>().head.position + new Vector3(0f, 0.12f, 0f); halfSize = 0.5f; }   // tall: her face, not a stick
            if (cutout.HasValue) { look = stage.GetComponentInChildren<CommanderRig>().head.position + Vector3.up * cutout.Value.y; halfSize = cutout.Value.x; }

            // Soft coloured halo behind the model.
            GameObject halo = cutout.HasValue ? null : ModelKit.Part(stage.transform, PrimitiveType.Quad, Vector3.zero, Vector3.one * halfSize * 2.3f,
                                            Mats.UnlitTransparent(UIKit.Alpha(glow, 0.5f), TexKit.SoftCircle));
            if (halo != null) halo.transform.position = new Vector3(look.x, look.y, b.max.z + 0.3f);

            float dim = stage.GetComponentInChildren<TwinsBody>() != null || stage.GetComponentInChildren<LoverBody>() != null || stage.GetComponentInChildren<LoversPair>() != null ? 0.6f : 1f;      // white dress, silver and golden hair: they burn out
            AddLight(stage.transform, new Vector3(0.45f, -0.55f, 0.7f), new Color(1f, 0.96f, 0.9f), (cutout.HasValue ? 0.85f : 1.35f) * dim);
            AddLight(stage.transform, new Vector3(-0.35f, -0.25f, -0.9f), UIKit.Lighten(glow, 0.4f), 0.7f * dim);   // rim from behind
            if (cutout.HasValue) AddLight(stage.transform, new Vector3(-0.9f, -0.2f, 0.15f), UIKit.Lighten(glow, 0.5f), 0.45f * dim);
            ModelKit.SetLayer(stage, Layers.IconStage);
            ModelKit.Shadows(stage, false, false);

            camGo = new GameObject("[IconCamera]") { layer = Layers.IconStage };
            camGo.transform.SetPositionAndRotation(new Vector3(look.x, look.y, b.min.z - 10f), Quaternion.identity);
            Camera cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = halfSize;
            cam.aspect = 1f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.cullingMask = 1 << Layers.IconStage;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = b.size.z + 30f;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;

            if (cutout.HasValue) return Matte(cam, key);
            rt = Shoot(cam, Size);
            return ReadBack(rt, key, cut ?? (portrait ? 1f : 0.4f));
        } catch (Exception e) {
            Debug.LogWarning("[Siege] icon render failed (" + key + "): " + e.Message);
            failed.Add(key);
            return null;
        } finally {
            Discard(stage);
            Discard(camGo);
            if (rt != null) RenderTexture.ReleaseTemporary(rt);
        }
    }

    static RenderTexture Shoot(Camera cam, int size) {
        RenderTexture rt = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32);
        UniversalRenderPipeline.SingleCameraRequest request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) {
            RenderPipeline.SubmitRenderRequest(cam, request);
        } else {
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
        }
        return rt;
    }

    // The model alone: shot once on black and once on white, what differs between the two is how much shows through. Then cut to
    // the frame of HudPortrait (inside the ring, but a hat or a horn may stick out over its top) and lit along its upper left edge.
    static Sprite Matte(Camera cam, string key) {
        Color32[][] on = new Color32[2][];
        Texture2D tex = new Texture2D(CutoutSize, CutoutSize, TextureFormat.RGBA32, true) { name = "Icon " + key, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        for (int i = 0; i < 2; i++) {
            cam.backgroundColor = i == 0 ? Color.black : Color.white;
            RenderTexture rt = Shoot(cam, CutoutSize), prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, CutoutSize, CutoutSize), 0, 0, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            on[i] = tex.GetPixels32();
        }
        Color32[] px = on[0], white = on[1];
        for (int i = 0; i < px.Length; i++) {
            int seen = 255 - Mathf.Max(white[i].r - px[i].r, Mathf.Max(white[i].g - px[i].g, white[i].b - px[i].b));
            float k = seen > 0 ? 255f / seen : 0f;
            px[i] = new Color32((byte)Mathf.Min(255f, px[i].r * k), (byte)Mathf.Min(255f, px[i].g * k), (byte)Mathf.Min(255f, px[i].b * k), (byte)Mathf.Clamp(seen, 0, 255));
        }
        for (int i = 0; i < px.Length; i++) white[i].a = px[i].a;        // the shape before it is cut
        int[] step = { 2, 4, 7 };
        float[] share = { 0.28f, 0.2f, 0.12f };
        for (int y = 0; y < CutoutSize; y++)
            for (int x = 0; x < CutoutSize; x++) {
                int i = y * CutoutSize + x;
                if (px[i].a == 0) continue;
                float edge = 0f;
                for (int e = 0; e < 3; e++) edge += share[e] * Mathf.Max(0, px[i].a - (x >= step[e] && y + step[e] < CutoutSize ? white[i + step[e] * CutoutSize - step[e]].a : 0)) / 255f;
                float u = (x + 0.5f) * HudPortrait.Size / CutoutSize - HudPortrait.Size * 0.5f, v = (y + 0.5f) * HudPortrait.Size / CutoutSize - HudPortrait.Size * 0.5f;
                float over = Mathf.SmoothStep(0f, 1f, (v - 18f) / 6f) * Mathf.SmoothStep(0f, 1f, (40f - Mathf.Abs(u)) / 3f) * Mathf.SmoothStep(0f, 1f, (66f - v) / 3f);
                float cut = Mathf.Max(over, Mathf.Clamp01((38.3f - Mathf.Sqrt(u * u + v * v)) * 2.5f));
                px[i] = new Color32((byte)Mathf.Min(255f, px[i].r + 255f * edge), (byte)Mathf.Min(255f, px[i].g + 240f * edge), (byte)Mathf.Min(255f, px[i].b + 220f * edge), (byte)(px[i].a * cut));
            }
        tex.SetPixels32(px);
        tex.Apply(true);
        return TexKit.ToSprite(tex);
    }

    // Bounds of the visible meshes only (trails/particles have no useful bounds yet and are hidden).
    static Bounds ModelBounds(GameObject root) {
        bool any = false;
        Bounds b = new Bounds(root.transform.position, Vector3.zero);
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true)) {
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) { r.enabled = false; continue; }
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (!any || b.size.sqrMagnitude < 1e-6f) throw new InvalidOperationException("model has no visible mesh");
        return b;
    }

    // Where the camera looks and the orthographic half-size. Weapons: whole model with room for the halo.
    // Portraits: head to knees of the commander.
    static void Frame(Bounds b, bool portrait, out Vector3 look, out float halfSize) {
        if (!portrait) {
            look = b.center;
            halfSize = Mathf.Max(b.extents.x, b.extents.y) * 1.22f;
            return;
        }
        float frameH = b.size.y * 0.78f;
        look = new Vector3(b.center.x, b.max.y - frameH * 0.5f + b.size.y * 0.03f, b.center.z);
        halfSize = Mathf.Max(frameH * 0.5f, b.extents.x) * 1.1f;
    }

    static void AddLight(Transform parent, Vector3 direction, Color color, float intensity) {
        GameObject go = new GameObject("IconLight");
        go.transform.SetParent(parent, false);
        go.transform.rotation = Quaternion.LookRotation(direction.normalized);
        Light l = go.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = color;
        l.intensity = intensity;
        l.shadows = LightShadows.None;
        l.cullingMask = 1 << Layers.IconStage;
    }

    // Copies the render into a texture, rounds it (a circle for portraits) and adds a soft vignette.
    static Sprite ReadBack(RenderTexture rt, string key, float cut) {
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true) {
            name = "Icon " + key, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear,
        };
        tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0, false);
        RenderTexture.active = prev;

        Color32[] px = tex.GetPixels32();
        float half = Size * 0.5f, corner = Size * 0.5f * cut;
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++) {
                float dx = x + 0.5f - half, dy = y + 0.5f - half;
                float d;
                if (cut <= 0f) d = -1f;
                else if (cut >= 1f) d = Mathf.Sqrt(dx * dx + dy * dy) - (half - 1f);
                else {
                    float qx = Mathf.Abs(dx) - (half - 1f) + corner, qy = Mathf.Abs(dy) - (half - 1f) + corner;
                    d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - corner;
                }
                float shade = 1f - 0.3f * (dx * dx + dy * dy) / (half * half * 2f);
                int i = y * Size + x;
                Color32 c = px[i];
                px[i] = new Color32((byte)(c.r * shade), (byte)(c.g * shade), (byte)(c.b * shade), (byte)(Mathf.Clamp01(0.5f - d) * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(true);
        return TexKit.ToSprite(tex);
    }

    static void Discard(GameObject go) {
        if (go == null) return;
        go.SetActive(false);   // invisible immediately, so the next icon rendered this frame does not see it
        Object.Destroy(go);
    }
}
