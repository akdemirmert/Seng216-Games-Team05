using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The Death Empress's own place. It swallows the arena's sky: black with red smoke, two huge eyes that watch the battle,
// smaller ones that open and close between them, the sun reduced to a red ember, and her music. EmpressRebirth drives it
// during the scene; afterwards it stays, dimmer, for as long as a Death Empress stands. The music is never cut short: it
// plays on to its end (and then again from the drop) until the battle scene is left or another music starts (Silence).
[DefaultExecutionOrder(100)]   // after the camera has moved
public class VoidRealm : MonoBehaviour {
    public const float Drop = 10f;                // seconds into the clip: the hit she rises on
    float depth = 13f;                            // how far behind the battle plane the dark stands (behind the giant Professor, if he is there)
    const float BattleGloom = 0.45f;              // how much of the arena's light is gone while the battle goes on

    public static VoidRealm I { get; private set; }

    class Eye {
        public Transform t;
        public Material m;
        public Vector2 at;                        // on the screen: -1..1 both ways
        public float size, side, open, wanted, speed = 4f, pupil = 0.35f, pupilWanted = 0.35f, alpha = 1f, blood, glow = 1f, shown = 1f, tilt, wait, nextMove, nextBlink, close;
        public Vector2 look, lookWanted;
        public bool small;
    }

    static AudioClip theme;
    readonly List<Eye> eyes = new List<Eye>();
    Camera cam;
    Transform back;
    Material dark;
    AudioSource song;
    Light sun;
    bool musicStarted, songEnded;

    // the arena's own light
    float sunPower, fogDensity, reflections;
    Color sunColor, sky, equator, ground, fog, camBack;
    ColorAdjustments grade;
    Vignette vignette;
    ChromaticAberration chroma;
    LensDistortion lens;
    FilmGrain grain;
    Color filter0;
    float exposure0, saturation0, vignette0, contrast0, impact;

    // Two drawings' worth of pure black, white and red: the hit itself.
    public void Impact() { impact = 0.11f; }

    // what the scene (or the battle) wants
    public float fade, fadeWanted, fadeSpeed = 1f;      // the dark
    float gloom = 1f;
    public float red = 0.5f, burst, warp;               // smoke, streaks, lens warp (the last two die down by themselves)
    public Vector3? stareAt;                            // a place in the world both big eyes fix on; null = the battle
    public bool atCamera;                               // ...or straight at the player
    public bool scene;                                  // the rebirth is playing
    public float songVolume = 1f;

    public static void Preload() { if (theme == null) theme = Resources.Load<AudioClip>("Empress/DeathEmpressTheme"); if (theme != null) theme.LoadAudioData(); }

    public static VoidRealm Open() {
        if (I != null) return I;
        return I = new GameObject("[Void realm]").AddComponent<VoidRealm>();
    }

    void Awake() {
        I = this;
        Preload();
        cam = Camera.main;
        back = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
        Destroy(back.GetComponent<Collider>());
        back.name = "The dark";
        back.SetParent(transform, false);
        dark = EmpressKit.NewMat("Void");
        Dress(back, dark);
        eyes.Add(NewEye(new Vector2(-0.4f, 0.1f), 0.98f, 1f, false));
        eyes.Add(NewEye(new Vector2(0.4f, 0.1f), 0.98f, -1f, false));
        for (int i = 0; i < 9; i++) {
            Vector2 at = new Vector2(Random.Range(-0.96f, 0.96f), Random.Range(-0.25f, 0.95f));
            for (int tries = 0; tries < 40 && Crowded(at); tries++) at = new Vector2(Random.Range(-0.96f, 0.96f), Random.Range(-0.25f, 0.95f));
            eyes.Add(NewEye(at, Random.Range(0.2f, 0.42f), Random.value < 0.5f ? 1f : -1f, true));
        }
        song = gameObject.AddComponent<AudioSource>();
        song.clip = theme;
        song.playOnAwake = false;
        song.spatialBlend = 0f;
        song.priority = 0;
        ReadLight();
    }

    bool Crowded(Vector2 p) {
        foreach (Eye e in eyes)
            if (e.small ? ((p - e.at) * new Vector2(1.5f, 1f)).magnitude < 0.34f : Mathf.Abs(p.x - e.at.x) < 0.2f && Mathf.Abs(p.y - e.at.y) < 0.95f) return true;   // the big ones stay whole
        return false;
    }

    static void Dress(Transform t, Material m) {
        MeshRenderer r = t.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    Eye NewEye(Vector2 at, float size, float side, bool small) {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(go.GetComponent<Collider>());
        go.name = small ? "Small eye" : "Eye";
        go.transform.SetParent(transform, false);
        Eye e = new Eye { t = go.transform, m = EmpressKit.NewMat("Eye"), at = at, size = size, side = side, small = small, tilt = small ? Random.Range(-55f, 55f) : side * -5f };
        e.m.SetFloat("_Side", side);
        e.m.SetFloat("_Seed", Random.Range(0f, 40f));
        Dress(go.transform, e.m);
        go.SetActive(false);
        return e;
    }

    // ------------------------------------------------------------------ light
    void ReadLight() {
        sun = RenderSettings.sun;
        if (sun != null) { sunPower = sun.intensity; sunColor = sun.color; }
        sky = RenderSettings.ambientSkyColor; equator = RenderSettings.ambientEquatorColor; ground = RenderSettings.ambientGroundColor;
        fog = RenderSettings.fogColor; fogDensity = RenderSettings.fogDensity; reflections = RenderSettings.reflectionIntensity;
        if (cam != null) camBack = cam.backgroundColor;
        foreach (Volume v in FindObjectsByType<Volume>()) {
            if (!v.isGlobal) continue;
            VolumeProfile p = v.profile;
            if (p.TryGet(out grade)) { filter0 = grade.colorFilter.value; exposure0 = grade.postExposure.value; saturation0 = grade.saturation.value; contrast0 = grade.contrast.value; }
            if (p.TryGet(out vignette)) vignette0 = vignette.intensity.value;
            if (!p.TryGet(out chroma)) chroma = p.Add<ChromaticAberration>();
            if (!p.TryGet(out lens)) lens = p.Add<LensDistortion>();
            if (!p.TryGet(out grain)) grain = p.Add<FilmGrain>();
            break;
        }
    }

    void ApplyLight() {
        float k = Mathf.Clamp01(fade) * gloom;
        Color ember = new Color(1f, 0.2f, 0.18f);
        if (sun != null) { sun.intensity = Mathf.Lerp(sunPower, sunPower * 0.3f, k); sun.color = Color.Lerp(sunColor, ember, k * 0.9f); }
        float lift = scene ? 0f : 1f - Mathf.InverseLerp(BattleGloom, 1f, gloom);      // the battle has to stay readable, also in the night arenas
        RenderSettings.ambientSkyColor = Color.Lerp(sky, new Color(0.2f, 0.035f, 0.05f), k) + new Color(0.4f, 0.24f, 0.25f) * lift * fade;
        RenderSettings.ambientEquatorColor = Color.Lerp(equator, new Color(0.13f, 0.02f, 0.03f), k) + new Color(0.33f, 0.2f, 0.21f) * lift * fade;
        RenderSettings.ambientGroundColor = Color.Lerp(ground, new Color(0.05f, 0.005f, 0.01f), k) + new Color(0.16f, 0.1f, 0.1f) * lift * fade;
        RenderSettings.fogColor = Color.Lerp(fog, new Color(0.02f, 0f, 0.004f), k);
        RenderSettings.reflectionIntensity = Mathf.Lerp(reflections, reflections * 0.12f, k);
        if (cam != null) cam.backgroundColor = Color.Lerp(camBack, Color.black, k);
        if (grade != null) {
            grade.colorFilter.Override(Color.Lerp(filter0, new Color(1f, 0.84f, 0.84f), k));
            grade.saturation.Override(Mathf.Lerp(saturation0, saturation0 + 8f, k));
            grade.postExposure.Override(exposure0 + 0.25f * burst);
            grade.contrast.Override(contrast0);
            if (impact > 0f) {                               // an impact frame: black and white, then black and red
                grade.saturation.Override(-100f);
                grade.contrast.Override(100f);
                grade.postExposure.Override(exposure0 + 1.1f);
                grade.colorFilter.Override(impact > 0.055f ? Color.white : new Color(1f, 0.02f, 0.06f));
            }
        }
        if (vignette != null) vignette.intensity.Override(Mathf.Lerp(vignette0, 0.42f, k));
        if (chroma != null) chroma.intensity.Override(Mathf.Clamp01(0.12f * k + warp));
        if (lens != null) lens.intensity.Override(-0.45f * warp);
        if (grain != null) { grain.type.Override(FilmGrainLookup.Medium3); grain.intensity.Override(0.28f * k); }
    }

    // ------------------------------------------------------------------ music
    public void StartSong() {
        Music.TakeOver(Silence);
        musicStarted = true;
        songEnded = false;
        if (theme == null) return;
        song.time = 0f;
        song.volume = Level;
        song.Play();
    }

    // Another music has started: hers is over for good, only the dark stays.
    public void Silence() {
        musicStarted = false;
        song.Stop();
    }

    // Seconds into the clip, or -1 while nothing can be heard (no sound device, still loading).
    public float SongTime => song != null && song.isPlaying && song.time > 0f ? song.time : -1f;
    public void Seek(float t) { if (song != null && song.clip != null) song.time = Mathf.Clamp(t, 0f, song.clip.length - 0.1f); }
    float Level => Mathf.Clamp01(GameSettings.MusicVolume * 1.5f) * songVolume;

    // ------------------------------------------------------------------ eyes
    // "Shing": the sky is cut from top to bottom, stays a hairline for a moment, then the tear opens.
    public void OpenEye(int index, float speed, float hold = 0.45f) { Tear(eyes[index], speed, hold, 1f, index == 0 ? 0.85f : 1f); EmpressSounds.Play(EmpressSounds.EyeOpen, null, 0.8f, index == 0 ? 0.6f : 0.75f); }
    public void OpenSmall(int count) { foreach (Eye e in eyes) if (e.small && e.wanted <= 0f && count-- > 0) Tear(e, Random.Range(3f, 8f), Random.Range(0.1f, 0.35f), 0.4f, Random.Range(1.1f, 1.5f)); }

    void Tear(Eye e, float speed, float hold, float volume, float pitch) {
        e.wanted = 1f;
        e.open = 0.03f;
        e.speed = speed;
        e.wait = Time.unscaledTime + hold;
        e.glow = 1f;
        Frame(out Vector3 centre, out float halfW, out float halfH);
        Vector3 at = centre + cam.transform.right * e.at.x * halfW + cam.transform.up * e.at.y * halfH, v = cam.WorldToViewportPoint(at);
        Vector3 near = cam.ViewportToWorldPoint(new Vector3(v.x, v.y, Mathf.Max(2f, -2.8f - cam.transform.position.z)));      // the same spot on the screen, in front of everything
        float tall = e.size * 2f * halfH * (near - cam.transform.position).magnitude / (at - cam.transform.position).magnitude;
        CutFx.Spawn(near, 90f + e.tilt, tall * (e.small ? 1.5f : 1.35f), tall * 0.06f, 0.34f, volume, pitch);
        BattleCamera.Shake(e.small ? 0.1f : 0.35f);
    }
    public void ShutAll(float speed) { foreach (Eye e in eyes) { e.wanted = 0f; e.speed = speed; } }
    public void SlamOpen() {
        foreach (Eye e in eyes) { e.wanted = 1f; e.open = e.small ? Random.Range(0.3f, 1f) : 1.12f; e.speed = 7f; e.pupil = 0f; e.pupilWanted = 0.15f; e.glow = 1.7f; e.blood = e.small ? 0.4f : 1f; }
    }
    // Both big eyes jerk to a new place at once.
    public void Dart() { Vector2 to = Random.insideUnitCircle.normalized * Random.Range(0.5f, 0.95f); eyes[0].lookWanted = eyes[1].lookWanted = to; }
    public void Pupils(float width) { foreach (Eye e in eyes) e.pupilWanted = width; }

    void MoveEyes(float dt, Vector3 centre, Vector3 right, Vector3 up, float halfW, float halfH) {
        Vector3? focus = stareAt;
        if (!focus.HasValue && !scene) {
            if (Projectile.Active.Count > 0 && Projectile.Active[0] != null) focus = Projectile.Active[0].transform.position;
            else if (BattleManager.I != null && BattleManager.I.Current != null && BattleManager.I.Current.CommanderAlive) focus = BattleManager.I.Current.commander.AimPoint;
        }
        Vector2 spot = Vector2.zero;
        if (focus.HasValue && cam != null) { Vector3 v = cam.WorldToViewportPoint(focus.Value); spot = new Vector2(v.x * 2f - 1f, v.y * 2f - 1f); }
        foreach (Eye e in eyes) {
            // In battle the big ones are fainter and half shut, the small ones come and go.
            if (!scene) {
                e.alpha = Mathf.MoveTowards(e.alpha, e.small ? 0.24f : 0.3f, dt * 0.35f);
                e.glow = Mathf.MoveTowards(e.glow, 0.55f, dt * 0.8f);
                e.blood = Mathf.MoveTowards(e.blood, 0.25f, dt * 0.2f);
                if (e.small && Time.time > e.nextBlink) { e.wanted = Random.value < 0.3f ? 1f : 0f; e.speed = Random.Range(1.5f, 5f); e.nextBlink = Time.time + Random.Range(1.5f, 6f); }
                if (!e.small) {
                    e.wanted = 0.8f;
                    if (Time.time > e.nextBlink) { e.close = 1f; float n = Time.time + Random.Range(3f, 8f); foreach (Eye o in eyes) if (!o.small) { o.close = 1f; o.nextBlink = n; } }
                }
            }
            e.close = Mathf.MoveTowards(e.close, 0f, dt * 5f);
            if (Time.unscaledTime > e.wait) e.open = Mathf.MoveTowards(e.open, e.wanted, dt * e.speed);
            e.pupil = Mathf.Lerp(e.pupil, e.pupilWanted, 1f - Mathf.Exp(-5f * dt));
            bool seen = e.open > 0.01f && fade > 0.15f;
            if (e.t.gameObject.activeSelf != seen) e.t.gameObject.SetActive(seen);
            if (!seen) continue;

            if (atCamera) e.lookWanted = new Vector2(-e.at.x * 0.45f, -0.25f);
            else if (focus.HasValue) e.lookWanted = Vector2.ClampMagnitude((spot - e.at) * 1.25f, 1f);
            else if ((e.small || !scene) && Time.unscaledTime > e.nextMove) {        // nothing to look at: it darts about
                e.lookWanted = Random.insideUnitCircle * 0.95f;
                e.nextMove = Time.unscaledTime + Random.Range(0.12f, 0.6f);
            }
            e.look = Vector2.Lerp(e.look, e.lookWanted, 1f - Mathf.Exp(-(scene ? 22f : 9f) * dt));
            Vector2 tremble = Random.insideUnitCircle * (e.small ? 0.05f : 0.018f);
            e.m.SetVector("_Look", new Vector4((e.look.x + tremble.x) * e.side, e.look.y + tremble.y));
            e.m.SetFloat("_Open", Mathf.Clamp(e.open, 0f, 1.15f) * (1f - 0.97f * Mathf.Sin(e.close * Mathf.PI)));
            e.m.SetFloat("_Pupil", e.pupil);
            e.m.SetFloat("_Alpha", e.alpha * Mathf.Clamp01(fade * 2.2f - 0.3f));
            e.m.SetFloat("_Glow", e.glow);
            e.m.SetFloat("_Blood", e.blood);
            e.shown = Mathf.MoveTowards(e.shown, scene || e.small ? 1f : 0.62f, dt * 0.22f);      // in battle they draw back
            float s = e.size * e.shown * 2f * halfH;
            Vector2 at = e.small ? e.at : new Vector2(e.at.x * Mathf.Lerp(1.22f, 1f, (e.shown - 0.62f) / 0.38f), Mathf.Lerp(0.34f, e.at.y, (e.shown - 0.62f) / 0.38f));
            e.t.SetPositionAndRotation(centre + right * at.x * halfW + up * at.y * halfH, cam.transform.rotation * Quaternion.Euler(0f, 0f, e.tilt));
            e.t.localScale = new Vector3(s * 0.5f, s, 1f);      // the tear is drawn twice as tall as wide
        }
    }

    // The picture's frame where the dark stands.
    void Frame(out Vector3 centre, out float halfW, out float halfH) {
        Transform c = cam.transform;
        float d = Mathf.Max(5f, (depth - c.position.z) / Mathf.Max(0.2f, c.forward.z));
        halfH = d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        halfW = halfH * cam.aspect;
        centre = c.position + c.forward * d;
    }

    // Away while another scene is shown (the Musician's cathedral), then back as it was.
    bool suspended;
    public void Suspend(bool on) {
        if (suspended == on) return;
        suspended = on;
        back.gameObject.SetActive(false);
        foreach (Eye e in eyes) e.t.gameObject.SetActive(false);
        if (on) song.Pause();
    }

    // ------------------------------------------------------------------ every frame
    void LateUpdate() {
        if (cam == null || suspended) return;
        float dt = TimeFX.Paused ? 0f : Time.unscaledDeltaTime;
        if (!scene) {                                     // the battle goes on: half dark while a Death Empress stands, then the sky returns
            bool stands = false;
            if (BattleManager.I != null) foreach (Fortress f in BattleManager.I.fortresses) if (f.HeroClass == HeroClass.DeathEmpress && f.CommanderAlive) stands = true;
            fadeWanted = stands ? 1f : 0f;
            fadeSpeed = 0.4f;
            red = Mathf.MoveTowards(red, 0.4f, dt * 0.4f);
            songVolume = Mathf.MoveTowards(songVolume, 0.75f, dt * 0.1f);
        }
        fade = Mathf.MoveTowards(fade, fadeWanted, dt * fadeSpeed);
        gloom = Mathf.MoveTowards(gloom, scene ? 1f : BattleGloom, dt * 0.35f);
        burst = Mathf.MoveTowards(burst, 0f, dt * Mathf.Max(0.6f, burst * 1.6f));
        impact = Mathf.MoveTowards(impact, 0f, dt);
        warp = Mathf.MoveTowards(warp, 0f, dt * Mathf.Max(0.5f, warp * 2.2f));

        bool giant = false;
        if (BattleManager.I != null) foreach (Fortress f in BattleManager.I.fortresses) giant |= f.commander != null && f.commander.titan != null;
        depth = Mathf.MoveTowards(depth, EclipseRise.Playing ? 46f : giant ? 23f : 13f, dt * 60f);      // the Twins haul their sun and moon in 30 m away
        Transform c = cam.transform;
        Frame(out Vector3 centre, out float halfW, out float halfH);
        back.SetPositionAndRotation(centre, c.rotation);
        back.localScale = new Vector3(halfW, halfH, 1f) * 2f * 1.2f;
        back.gameObject.SetActive(fade > 0.005f);
        dark.SetFloat("_Fade", fade);
        dark.SetFloat("_Red", red);
        dark.SetFloat("_Burst", burst);
        dark.SetFloat("_Aspect", cam.aspect);
        MoveEyes(dt, centre - c.forward * 0.6f, c.right, c.up, halfW, halfH);
        ApplyLight();

        if (song != null && musicStarted) {
            song.volume = Level;
            if (TimeFX.Paused) { if (song.isPlaying) song.Pause(); } else if (!song.isPlaying && song.clip != null) {
                song.UnPause();
                if (!song.isPlaying && song.clip.loadState == AudioDataLoadState.Loaded) {   // played to its end: again, from the drop
                    song.Play();
                    if (songEnded) song.time = Drop;
                }
            }
            if (song.isPlaying && song.time > song.clip.length - 0.5f) songEnded = true;
        }
    }

    void OnDestroy() {
        if (I == this) I = null;
        Music.Release(Silence);
        if (dark != null) Destroy(dark);
        foreach (Eye e in eyes) if (e.m != null) Destroy(e.m);
        BattleHUD.Cinematic = false;
    }
}
