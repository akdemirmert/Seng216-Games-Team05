using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// His hunger. With his fourth weapon he eats a piece of the world, for good: first the trees, then the clouds and whatever
// hangs in the sky, then the hills and the mountains, then the stars. Walls he bites off count a little too. He grows with it.
// When nothing is left but the sun (or the moon), he looks up at it: HollowFinale. No words say
// what goes missing.
public class DevourerHunger : TurnEffect {
    public const int Full = 4;
    const float Health = 20f;                             // a meal does him good: that is all anybody gets to see of it

    class Thing { public Transform t; public Vector3 at, size; public int course; public bool gone; }

    readonly List<Thing> world = new List<Thing>();
    int casts, eaten;                                     // how often he opened his mouth at it; courses gone
    float meals;                                          // what he bit out of walls
    DevourerBody body;
    public bool played;                                   // he has eaten the light; the other place has been
    List<GameObject> lights;
    Night night;

    public static DevourerHunger Of(Fortress f) {
        foreach (TurnEffect e in All) if (e is DevourerHunger h && h.owner == f) return h;
        return null;
    }

    public static void Open(Fortress f) {
        if (f.commander == null || Of(f) != null) return;
        DevourerHunger h = new GameObject("Hunger").AddComponent<DevourerHunger>();
        h.Init(f, f);
        h.createdTurn = -1;                               // older than any moment time can be turned back to
        h.body = f.commander.GetComponentInChildren<DevourerBody>();
    }

    public float Level => Mathf.Min(Full, casts + meals);
    public bool Finished => Level >= Full;                 // full is full, whether the last of it was world or wall
    public override string StatusText => played ? null : "Hunger " + Mathf.FloorToInt(Level) + "/" + Full;
    public override Color StatusColor => DevourerKit.Ember;
    public override float StatusMeter => played ? -1f : Level / Full;
    public override int RewindState {
        get => casts * 1000 + Mathf.RoundToInt(meals * 100f);
        set {
            casts = value / 1000;
            meals = value % 1000 / 100f;
            eaten = Mathf.Min(eaten, Mathf.FloorToInt(Level));
            foreach (Thing x in world) if (x.gone && x.course >= eaten) Back(x);
            Grow();
        }
    }

    // Something between the courses.
    public static void Feed(Fortress f, float amount) {
        DevourerHunger h = Of(f);
        if (h == null || h.played) return;
        h.meals += amount;
        h.Grow();
        if (h.body != null) h.body.Chew();
    }

    // Full at once (QuickTransform).
    public void Fill() { casts = Full; Grow(); }

    void Grow() { if (body != null) body.Show(Level / Full * 0.92f); }

    public override IEnumerator OnTurnStart(Fortress shooter) {
        if (shooter == owner && !played && owner.CommanderAlive) yield return Serve();      // what his bites have earned him
    }

    // His fourth weapon.
    public IEnumerator Eat() {
        casts++;
        Grow();
        yield return Serve();
        if (owner.CommanderAlive) owner.commander.Heal(Health);
    }

    IEnumerator Serve() { while (eaten < Mathf.FloorToInt(Level)) yield return Course(); }

    // ------------------------------------------------------------------ the world, course by course
    void Look() {
        if (world.Count > 0) return;
        GameObject arena = GameObject.Find("Arena");
        if (arena == null) return;
        foreach (Transform t in arena.GetComponentsInChildren<Transform>()) {
            int c = -1;
            string n = t.name;
            if (n == "Props") c = 0;
            else if (n == "Clouds" || n.StartsWith("Aurora") || n == "Bifrost" || n == "Floating rock" || n == "Snowfall" || n.Contains("mbers")) c = 1;
            else if (n == "Near hills" || n == "Mountains" || n == "Far mountains" || (n == "Volcano" && t.childCount > 0) || n == "Iceberg") c = 2;
            else if (n == "Stars" || n == "Bright stars") c = 3;
            if (c >= 0) world.Add(new Thing { t = t, at = t.localPosition, size = t.localScale, course = c });
        }
    }

    void Back(Thing x) {
        x.gone = false;
        if (x.t == null) return;
        x.t.gameObject.SetActive(true);
        x.t.localPosition = x.at;
        x.t.localScale = x.size;
    }

    // Everything of this course is drawn into his mouth.
    IEnumerator Course() {
        Look();
        int c = eaten++;
        List<Thing> now = world.FindAll(x => x.course == c && !x.gone && x.t != null);
        foreach (Thing x in now) x.gone = true;
        Commander he = owner.commander;
        if (body != null) body.gape = 1f;
        DevourerSounds.Play(DevourerSounds.Gulp, he.transform.position, 1f);
        DevourerSounds.Play(DevourerSounds.Howl, he.transform.position, 0.35f, 1.5f);
        const float Long = 1.15f;
        for (float t = 0f; t < Long; t += Time.deltaTime) {
            float k = Mathf.Pow(Mathf.Clamp01(t / Long), 2.6f);
            Vector3 mouth = body != null ? body.Mouth : he.AimPoint;
            foreach (Thing x in now) {
                if (x.t == null) continue;
                Vector3 to = x.t.parent != null ? x.t.parent.InverseTransformPoint(mouth) : mouth;
                x.t.localPosition = Vector3.Lerp(x.at, to, k);
                x.t.localScale = x.size * Mathf.Max(0.0001f, 1f - k);
            }
            if (Random.value < Time.deltaTime * 90f) {     // streaks into the mouth
                Vector3 at = EmpressKit.Front(mouth), from = at + (Vector3)Random.insideUnitCircle.normalized * Random.Range(3f, 9f);
                FxLayers.Ray.Emit(from, (at - from) * 2.6f, 0.16f, 0.36f, DevourerKit.Spark);
            }
            BattleCamera.Shake(Time.deltaTime * 0.8f);
            yield return null;
        }
        foreach (Thing x in now) if (x.t != null) x.t.gameObject.SetActive(false);
        DevourerSounds.Play(DevourerSounds.Snap, he.transform.position, 1f, 0.7f);
        Vector3 m2 = body != null ? body.Mouth : he.AimPoint;
        VFX.MagicBurst(m2, DevourerKit.Ember, 1f);
        FxLayers.Shock.Emit(EmpressKit.Front(m2), Vector3.zero, 5f, 0.4f, DevourerKit.Ember);
        BattleCamera.Shake(0.35f);
        if (body != null) { body.gape = 0f; body.Chew(); }
        yield return new WaitForSeconds(0.35f);
    }

    // Whatever is still left out there when he is full: gone as well, before anybody looks.
    public void Rest() {
        Look();
        eaten = Full;
        foreach (Thing x in world) { x.gone = true; if (x.t != null) x.t.gameObject.SetActive(false); }
    }

    // ------------------------------------------------------------------ after the last light
    public void EatLight() {
        played = true;
        GameObject arena = GameObject.Find("Arena");
        if (arena != null)
            foreach (Transform t in arena.GetComponentsInChildren<Transform>(true))
                if (t.name == "Sun" || t.name == "Moon" || t.name == "Sun glow" || t.name == "Sky glow") t.gameObject.SetActive(false);
        if (night == null && Battleground.I == null) night = new GameObject("Night without end").AddComponent<Night>();
        if (body != null) body.Rise();
    }

    void OnDestroy() { if (night != null) Destroy(night.gameObject); }
}

// The arena without a light in the sky: only his halo is left.
public class Night : MonoBehaviour {
    const float Left = 0.8f;
    public float wanted = 1f;      // 0 = the light comes back
    Light sun;
    float power, t;
    Color color, sky, equator, ground, fog;
    readonly List<(Material m, Color c)> skies = new List<(Material, Color)>();

    void Start() {
        sun = RenderSettings.sun;
        if (sun != null) { power = sun.intensity; color = sun.color; }
        sky = RenderSettings.ambientSkyColor; equator = RenderSettings.ambientEquatorColor; ground = RenderSettings.ambientGroundColor; fog = RenderSettings.fogColor;
        GameObject arena = GameObject.Find("Arena");
        if (arena != null)
            foreach (Transform x in arena.GetComponentsInChildren<Transform>(true))
                if (x.name == "Sky gradient" || x.name == "Horizon haze") { Material m = x.GetComponent<Renderer>().material; skies.Add((m, m.GetColor("_BaseColor"))); }
    }

    void Update() {
        t = Mathf.MoveTowards(t, wanted, Time.deltaTime * 0.8f);
        Color c = new Color(0.62f, 0.6f, 0.95f);
        if (sun != null) { sun.intensity = Mathf.Lerp(power, power * Left, t); sun.color = Color.Lerp(color, c, t * 0.6f); }
        RenderSettings.ambientSkyColor = Color.Lerp(sky, sky * c * 0.95f, t);
        RenderSettings.ambientEquatorColor = Color.Lerp(equator, equator * c * 0.9f, t);
        RenderSettings.ambientGroundColor = Color.Lerp(ground, ground * c * 0.9f, t);
        RenderSettings.fogColor = Color.Lerp(fog, fog * c * 0.4f, t);
        foreach ((Material m, Color b) in skies) { Color d = Color.Lerp(b, b * new Color(0.17f, 0.15f, 0.3f), t); d.a = b.a; m.SetColor("_BaseColor", d); }
    }

    void OnDestroy() {
        if (sun != null) { sun.intensity = power; sun.color = color; }
        foreach ((Material m, Color b) in skies) if (m != null) m.SetColor("_BaseColor", b);
        RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = equator; RenderSettings.ambientGroundColor = ground; RenderSettings.fogColor = fog;
    }
}
