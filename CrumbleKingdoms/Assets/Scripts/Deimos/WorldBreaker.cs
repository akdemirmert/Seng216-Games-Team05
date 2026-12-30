using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Half of his health is gone. In the arena he throws his weapon away and beats his chest, and with each beat he cracks further open and grows; then he is as tall as the sky and beats on the world with his bare
// fists, the two castles like dots at his feet, and every blow tears it further open. From far away: blow after blow the rift runs on round it, it crackles like ice in
// something hot; he digs his hands in, pulls it apart, and brings both fists down on its core. On what is left the rival climbs away from him (ClimbPlace, ClimbFight).
// Dies the rival there, their fortress falls; if they live, the battle goes on, and he keeps the cracks. Everything is timed by DeimosSong. BattleManager plays it before
// it looks who has fallen.
public class WorldBreaker : MonoBehaviour {
    static readonly Vector3 Hill = new Vector3(-700f, 0f, 0f), Space = new Vector3(-700f, -500f, 0f);
    static readonly Vector3 FightAt = new Vector3(0f, 0.8f, -16.6f), FightLook = new Vector3(0f, 0.2f, 0f);

    Fortress master, victim;
    DeimosSong song;
    CathedralLight lighting;
    CathedralCamera cam;
    CathedralHud hud;
    ClimbHud play;
    ClimbPlace place;
    ClimbFight fight;
    Transform stage, near, far;
    DeimosGiant giant;
    BrokenWorld ground, world;
    readonly List<Transform> torn = new List<Transform>(), castles = new List<Transform>();       // what each blow throws up out of the ground
    readonly List<Material> skiesMade = new List<Material>();
    readonly List<GameObject> skies = new List<GameObject>();
    bool skipped, ready;

    public static bool Awaits(Fortress f) {
        if (f == null || f.HeroClass != HeroClass.Deimos || f.defeated || !f.CommanderAlive || EmpressKit.NearestEnemy(f) == null) return false;
        DeimosRage r = DeimosRage.Of(f);
        return !r.played && (r.called || f.commander.hp <= f.commander.maxHP * 0.5f);
    }

    public static IEnumerator Play(Fortress f) {
        WorldBreaker c = new GameObject("[The world breaker]").AddComponent<WorldBreaker>();
        c.master = f;
        c.victim = EmpressKit.NearestEnemy(f).fortress;
        DeimosRage.Of(f).played = true;
        yield return c.Scene();
        Destroy(c.gameObject);
    }

    bool At(float when) { return song.Last < when && song.T >= when; }
    static bool Skip() { return Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame); }
    static Vector3 W(Vector3 local) { return CathedralKit.Origin + local; }

    static readonly CathedralLight.Mood Titan = CathedralLight.M(new Vector3(0.006f, 0.014f, 0.016f), 0f, new Vector3(0.10f, 0.16f, 0.17f), new Vector3(0.07f, 0.03f, 0.012f), new Vector3(0.95f, 1.15f, 1.1f), new Vector3(-0.55f, 0.6f, -0.6f), 0.1f, 4f, 16f, 0.9f, 0.36f);
    static readonly CathedralLight.Mood Orbit = CathedralLight.M(new Vector3(0.001f, 0.002f, 0.003f), 0f, new Vector3(0.05f, 0.07f, 0.08f), new Vector3(0.05f, 0.02f, 0.01f), new Vector3(0.9f, 1.05f, 1.05f), new Vector3(-0.55f, 0.65f, -0.5f), 0.05f, 6f, 14f, 1.1f, 0.34f);
    static readonly CathedralLight.Mood Ruin = CathedralLight.M(new Vector3(0.02f, 0.012f, 0.01f), 0f, new Vector3(0.10f, 0.13f, 0.14f), new Vector3(0.20f, 0.075f, 0.02f), new Vector3(0.8f, 0.85f, 0.8f), new Vector3(-0.45f, 0.65f, -0.6f), 0.12f, 4f, 15f, 0.9f, 0.34f);

    IEnumerator Scene() {
        float speed = TimeFX.Speed;
        TimeFX.Speed = 1f;
        BattleHUD.Cinematic = true;
        Vector3 him = master.commander.transform.position + Vector3.up * 0.9f;
        if (BattleCamera.I != null) BattleCamera.I.Shot(new Vector2(him.x, him.y + 0.5f), 8.5f, 0.6f);
        yield return new WaitForSecondsRealtime(0.6f);
        hud = CathedralHud.Open();
        hud.Bars(true);
        skipped = GameSession.AutoPlay && speed > 1.2f;      // two bots in a hurry: straight to the fight
        song = DeimosSong.Create();
        song.Play();
        stage = new GameObject("[The world]").transform;
        stage.position = CathedralKit.Origin;
        StartCoroutine(Raise());
        yield return Rage();
        while (!ready) yield return null;                    // still building on a slow machine

        if (VoidRealm.I != null) VoidRealm.I.Suspend(true);
        foreach (SkyAnchor s in FindObjectsByType<SkyAnchor>()) { s.gameObject.SetActive(false); skies.Add(s.gameObject); }      // it follows the camera everywhere
        lighting = CathedralLight.Open(song);
        lighting.Dark();
        cam = CathedralCamera.Open(song);
        fight.lighting = lighting;
        fight.cam = cam;
        fight.hud = hud;
        if (!skipped) yield return Blows();
        if (!skipped) yield return Breaking();
        yield return Fall();
        yield return Fighting();
        yield return End();
        TimeFX.Speed = speed;
    }

    // Builds it all while he beats his chest, a piece a frame.
    IEnumerator Raise() {
        DeimosSounds.WarmUp();
        DeimosKit.LoadGiant();
        yield return null;
        near = EmpressKit.Pivot("Up close", stage, Hill);
        Sky(near, 0f, new Vector3(0f, 120f, 110f), new Vector2(1400f, 760f));
        ground = BrokenWorld.Create(near, new Vector3(0f, -70f, 0f), 70f);
        ground.near = 1f;
        giant = DeimosGiant.Create(near, 1.5f);
        giant.transform.localPosition = new Vector3(0f, 0.4f, 6.4f);
        giant.fury = 0.7f;
        giant.fire = 0.08f;
        for (int s = -1; s <= 1; s += 2) castles.Add(Castle(near, new Vector3(s * 7.4f, -0.45f, -5f), s < 0 ? master.TeamColor : victim.TeamColor));
        for (int n = 0; n < DeimosSong.Near.Length; n++) torn.Add(Torn(n));
        near.gameObject.SetActive(false);
        yield return null;
        far = EmpressKit.Pivot("From far away", stage, Space);
        Sky(far, 2f, new Vector3(0f, 0f, 60f), new Vector2(260f, 150f));
        world = BrokenWorld.Create(far, Vector3.zero, 5f);
        far.gameObject.SetActive(false);
        yield return null;
        place = ClimbPlace.Build(stage, song);
        yield return null;
        fight = ClimbFight.Create(stage, song, place, master, victim);
        place.gameObject.SetActive(false);
        fight.gameObject.SetActive(false);
        ready = true;
    }

    void Sky(Transform parent, float kind, Vector3 at, Vector2 size) {
        Material m = ClimbPlace.Behind(kind);
        skiesMade.Add(m);
        CathedralKit.Quad(parent, "Behind", at, size, m);
    }

    // One of the two castles, as he sees it now.
    static Transform Castle(Transform parent, Vector3 at, Color team) {
        Transform t = EmpressKit.Pivot("Castle", parent, at);
        Material stone = Mats.Lit(new Color(0.42f, 0.42f, 0.44f), 0.1f), roof = Mats.Lit(team, 0.2f), dark = Mats.Lit(new Color(0.09f, 0.07f, 0.06f), 0.1f);
        void Box(float x, float y, float z, float w, float h, float d, Material m) { ModelKit.MeshPart(t, MeshKit.Box(new Vector3(w, h, d)), new Vector3(x, y, z), Vector3.one, m); }
        Box(0f, 0.15f, 0f, 0.62f, 0.3f, 0.3f, stone);
        Box(0f, 0.28f, 0.05f, 0.24f, 0.56f, 0.2f, stone);
        Box(0f, 0.09f, -0.151f, 0.12f, 0.18f, 0.01f, dark);
        for (int s = -1; s <= 1; s += 2) {
            Box(s * 0.34f, 0.22f, 0f, 0.17f, 0.44f, 0.24f, stone);
            ModelKit.MeshPart(t, MeshKit.Cone(8, 0.15f, 0.2f), new Vector3(s * 0.34f, 0.44f, 0f), Vector3.one, roof);
            for (int i = 0; i < 2; i++) Box(s * (0.06f + 0.12f * i), 0.33f, -0.13f, 0.06f, 0.06f, 0.04f, stone);
            Box(s * 0.09f, 0.59f, 0f, 0.06f, 0.06f, 0.1f, stone);
        }
        Box(0f, 0.72f, 0.05f, 0.012f, 0.32f, 0.012f, dark);
        Box(0.08f, 0.82f, 0.05f, 0.15f, 0.09f, 0.012f, roof);
        CathedralKit.Plain(t.gameObject);
        return t;
    }

    static float Side(int blow) { return blow == DeimosSong.Near.Length - 1 ? 0f : blow % 2 == 0 ? 1f : -1f; }

    // Slabs of the ground standing on end round the place where a fist goes in (Raise makes them, the blow lets them up). The first of them: round his waist.
    Transform Torn(int n) {
        Transform t = EmpressKit.Pivot("Torn ground", near, Vector3.zero);
        Material rock = Mats.Lit(new Color(0.17f, 0.16f, 0.15f), 0.12f), hot = Mats.Emissive(new Color(0.4f, 0.15f, 0.05f), new Color(2.2f, 0.75f, 0.16f));
        void Slab(float x, float z, float size, float lean, int k) {
            Transform r = EmpressKit.Pivot("Slab", t, new Vector3(x, -(x * x + z * z) / 140f - 0.25f * size, z));
            Vector3 away = new Vector3(x, 0f, z - (Mathf.Abs(x) > 3.4f ? 0f : 2f)).normalized;
            r.localRotation = Quaternion.AngleAxis(lean, Vector3.Cross(Vector3.up, away)) * Quaternion.Euler(0f, 47f * k, 0f);
            ModelKit.MeshPart(r, MeshKit.Rock(size, (n * 5 + k) % 11, 0.32f, 1), new Vector3(0f, 0.3f * size, 0f), new Vector3(0.8f, 1.35f, 0.5f), rock);
            ModelKit.MeshPart(r, MeshKit.Rock(size * 0.86f, (n * 5 + k) % 11, 0.3f, 1), new Vector3(0f, -0.05f * size, 0f), new Vector3(0.86f, 1.2f, 0.62f), hot);
        }
        System.Random q = new System.Random(31 + n);
        float R(float a, float b) { return a + (float)q.NextDouble() * (b - a); }
        if (n == 0) for (int k = 0; k < 15; k++) { float a = (-128f + 256f * k / 14f) * Mathf.Deg2Rad; Slab(Mathf.Sin(a) * R(5f, 6.2f), 6.4f - Mathf.Cos(a) * R(3.6f, 4.4f), R(1f, 2.1f) * (Mathf.Abs(Mathf.Sin(a)) < 0.45f ? 0.45f : 1f), R(12f, 34f), k); }
        float side = Side(n), middle = 2f + 0.3f * n;
        for (int s = -1; s <= 1; s += 2) if (side == 0f || side == s)
            for (int k = 0; k < 7; k++) { float a = (-20f + 220f * k / 6f + R(-9f, 9f)) * Mathf.Deg2Rad, far = R(1.7f, 2.3f) + 0.12f * n; Slab(s * (middle + Mathf.Max(-0.2f, Mathf.Sin(a)) * far), Mathf.Cos(a) * far * 1.25f - 0.6f, R(0.45f, 0.95f) + 0.05f * n, R(18f, 44f), 20 + k); }
        CathedralKit.Plain(t.gameObject);
        return t;
    }

    // ------------------------------------------------------------------ in the arena: he will not need a weapon
    IEnumerator Rage() {
        Commander he = master.commander;
        DeimosBody body = he.GetComponentInChildren<DeimosBody>();
        Transform b = body.transform;
        Vector3 at = he.transform.position + Vector3.up * 0.9f, size = b.localScale, home = b.position;
        float big = 1f, grown = 1f, first = DeimosSong.Strikes[0], second = DeimosSong.Strikes[1], third = DeimosSong.Strikes[2];
        while (song.T < DeimosSong.Gate) {
            float t = song.T, k = Mathf.Clamp01(t / DeimosSong.Gate);
            if (At(1f)) hud.Skippable(true);
            body.extra = 0.15f + 0.85f * k * k;
            grown = Mathf.Lerp(grown, big, 1f - Mathf.Exp(-14f * song.Dt));
            b.localScale = size * grown;
            b.position = home + new Vector3(0.02f * k * Mathf.Sin(t * 90f), 0f, -2f * (grown - 1f));      // too big for the room he stands in
            if (t < first) { float w = Mathf.SmoothStep(0f, 1f, t / (first - 0.12f)), s = Mathf.InverseLerp(first - 0.12f, first, t); body.Pose(Mathf.Lerp(Mathf.Lerp(20f, 170f, w), 60f, s), Mathf.Lerp(Mathf.Lerp(-20f, 60f, w), -90f, s)); }
            else {                                           // one fist after the other on his chest, and then both arms wide open
                float toRight = Mathf.Min(Mathf.Abs(t - second), Mathf.Abs(t - 3f)), toLeft = Mathf.Min(Mathf.Abs(t - third), Mathf.Abs(t - 3f));
                body.Beat(Mathf.Clamp01(1f - toRight / 0.3f), Mathf.Clamp01(1f - toLeft / 0.3f));
            }
            if (At(first)) { body.Fling(); VFX.Dust(at, 1.5f); BattleCamera.Shake(0.3f); }
            foreach (float when in DeimosSong.Strikes) if (At(when)) {
                big += 0.22f;
                Vector3 p = EmpressKit.Front(b.position + Vector3.up * 0.85f * grown);
                FxLayers.Shock.Emit(p, Vector3.zero, 5f * big, 0.32f, DeimosKit.Hot);
                VFX.Dust(at + Vector3.up * 1.2f, 1.6f);      // the ceiling comes down on him
                VFX.Chips(at + Vector3.up * 1.4f, BlockMaterial.Stone, 8, Vector3.down);
                BattleCamera.Shake(0.4f);
            }
            if (At(3f)) {
                big = 2.3f;
                Vector3 p = EmpressKit.Front(at);
                for (int i = 0; i < 3; i++) FxLayers.Shock.Emit(p, Vector3.zero, 9f + 6f * i, 0.4f + 0.12f * i, DeimosKit.Hot);
                for (int i = 0; i < 4; i++) VFX.Chips(at + new Vector3(Random.Range(-1f, 1f), Random.Range(-0.5f, 1.5f), 0f), BlockMaterial.Stone, 14, Random.insideUnitCircle);
                VFX.Dust(at, 4f);
                BattleCamera.Shake(0.9f);
                hud.Black(1f, 2.6f);
            }
            yield return null;
            if ((skipped || Skip()) && ready) { skipped = true; break; }
        }
        hud.Black(1f, 90f);
        yield return null;
        b.localScale = size;
        b.position = home;
        body.extra = 1f;                                     // he stays cracked
        body.Rest();
        he.ResetPose();
    }

    // ------------------------------------------------------------------ up close: his bare fists
    static readonly float[] Open = { 0.22f, 0.5f, 0.8f, 1.15f, 1.55f, 2.6f }, Runs = { 9f, 15f, 22f, 30f, 40f, 95f };       // metres: half as wide as the rift is after each blow, and how far it runs

    IEnumerator Blows() {
        near.gameObject.SetActive(true);
        lighting.Set(Titan);
        cam.Cut(Hill + new Vector3(-8.9f, 0.25f, -7.9f), Hill + new Vector3(-6.4f, 0.5f, -2.5f), 50f);                  // his castle, as it always was; then what stands behind it
        cam.Glide(Hill + new Vector3(-7f, 0.9f, -17.5f), Hill + new Vector3(-0.2f, 7.4f, 4f), 62f, 1.7f);
        hud.Black(0f, 2f);
        float[] blows = DeimosSong.Near;
        float open = 0f, wide = 0f;
        while (song.T < DeimosSong.Far && !skipped) {
            float t = song.T, dt = song.Dt;
            int next = 0;
            while (next < blows.Length && t >= blows[next]) next++;
            float to = next < blows.Length ? blows[next] - t : 9f, side = next < blows.Length ? Side(next) : 0f;
            foreach (DeimosGiant.Arm a in new[] { giant.left, giant.right }) {     // one fist after the other, both for the last; each stays in the ground until its turn
                bool mine = next < blows.Length && (side == 0f || side == a.side);
                Vector3 into = Hill + new Vector3(a.side * (1.7f + 0.75f * open), 1.35f, -0.5f);
                a.turn = null;
                a.speed = mine && to < 0.1f ? 44f : 7.5f;
                a.reach = giant.Local(W(mine && to >= 0.1f && to < 0.95f ? Hill + new Vector3(a.side * (side == 0f ? 3f : 5f), 21f, 5.5f) : into));
            }
            bool up = next < blows.Length && to > 0.13f && to < 0.95f;
            giant.bow = up ? -9f : 34f;
            giant.lean = side * (up ? 9f : -7f);
            giant.down = up ? 24f : 34f;
            foreach (float b in blows) if (At(b)) {
                int n = System.Array.IndexOf(blows, b);
                bool final = n == blows.Length - 1;
                float x = Side(n) * (1.7f + 0.75f * open);
                open = Open[n];
                ground.reach = Runs[n] / 70f;
                ground.crack = final ? 0.25f : 0.016f * (n + 1);
                ground.heat = 0.12f * n;
                giant.fury = 0.7f + 0.05f * n;
                giant.fire = 0.08f + 0.05f * n;
                Vector3 p = W(Hill + new Vector3(x, 0.5f, -1.2f));
                FxLayers.Flash.Emit(p, Vector3.zero, final ? 30f : 11f, 0.13f, final ? Color.white : DeimosKit.Hot);
                FxLayers.Shock.Emit(p, Vector3.zero, final ? 26f : 12f, 0.22f, DeimosKit.Hot);
                FlyingRocks.Throw(near, new Vector3(x, 0.2f, -0.8f), 26 + 4 * n, final ? 3f : 1.4f, new Vector3(8f, 17f + n, 6f), 1.15f + 0.08f * n, 24f);
                for (int i = 0; i < 34; i++) FxLayers.Dust.Emit(p + new Vector3(Random.Range(-1.5f, 1.5f), -0.2f, Random.Range(-1f, 1f)), new Vector3(Random.Range(-14f, 14f), Random.Range(0.6f, 6f), Random.Range(-5f, 2f)), Random.Range(1.4f, 3.2f), Random.Range(0.6f, 1.3f), new Color(0.3f, 0.29f, 0.27f, 0.6f));
                for (int i = 0; i < 40 + 14 * n; i++) { float z = -Random.value * Mathf.Min(Runs[n], 16f); FxLayers.Ember.Emit(W(Hill + new Vector3(Random.Range(-open, open), -0.2f, z)), new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(3f, 13f + 1.5f * n), Random.Range(-1f, 1f)), Random.Range(0.12f, 0.36f), Random.Range(0.5f, 1.2f), DeimosKit.Hot); }
                cam.Shake(final ? 1f : 0.55f + 0.05f * n);
                cam.Roll(final ? 0f : 3f * Side(n));
                lighting.warp = final ? 1f : 0.4f;
                lighting.flash = final ? 0.9f : 0.22f;
                if (final) lighting.Impact(0.13f);
            }
            if (At(blows[0] + 0.5f)) { cam.Cut(Hill + new Vector3(7.6f, 5f, -15.5f), Hill + new Vector3(-0.6f, 6.6f, 2f), 58f); cam.Glide(Hill + new Vector3(6.4f, 4.4f, -14.5f), Hill + new Vector3(-0.8f, 5.5f, 2f), 58f, 1.1f); }                        // over against him
            if (At(blows[1] + 0.45f)) { cam.Cut(Hill + new Vector3(9.4f, 0.55f, -10.2f), Hill + new Vector3(2.4f, 6f, 3f), 68f); cam.Glide(Hill + new Vector3(9.7f, 0.5f, -11f), Hill + new Vector3(2.2f, 5.6f, 3f), 68f, 1.2f); }                       // from the castle at his feet
            if (At(blows[2] + 0.3f)) { cam.Cut(Hill + new Vector3(-6.5f, 13.5f, -18.5f), Hill + new Vector3(0f, 4.4f, -0.5f), 56f); cam.Glide(Hill + new Vector3(-3.5f, 14.5f, -18f), Hill + new Vector3(0f, 4.1f, -0.8f), 56f, 1.4f); }                         // from above: what his blows do
            if (At(blows[4] + 0.2f)) { cam.Cut(Hill + new Vector3(0f, 3.4f, -17f), Hill + new Vector3(0f, 8f, 4f), 58f); cam.Glide(Hill + new Vector3(0f, 2.6f, -14.5f), Hill + new Vector3(0f, 6.6f, 4f), 60f, 0.6f); }                               // along the rift
            wide = Mathf.MoveTowards(wide, open, dt * (6f + 20f * Mathf.Abs(open - wide)));
            ground.gap = wide / 70f;
            for (int n = 0; n < torn.Count; n++) { float k = Mathf.Clamp01((t - blows[n]) / 0.16f); torn[n].localScale = new Vector3(1f, 1f, 1f) * (n == 0 ? 1f : Mathf.Max(0.001f, k * (1.35f - 0.35f * k))); }
            float since = next > 0 ? t - blows[next - 1] : 9f;
            for (int i = 0; i < 2; i++) castles[i].localPosition = new Vector3((i == 0 ? -1f : 1f) * (7.4f + 0.5f * wide), -0.45f + 0.5f * Mathf.Abs(Mathf.Sin(since * 11f)) * Mathf.Exp(-since * 6f), -5f);
            giant.Pose(dt, 0.3f * song.Kick);
            if (next > 0 && Random.value < dt * 40f) FxLayers.Ember.Emit(W(Hill + new Vector3(Random.Range(-wide, wide), -0.4f, -Random.value * 14f)), new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(1f, 5f), 0f), Random.Range(0.1f, 0.26f), 0.9f, DeimosKit.Hot);
            if (Random.value < dt * 14f) FxLayers.Smoke.Emit(W(Hill + new Vector3(Random.Range(-20f, 20f), Random.Range(8f, 14f), Random.Range(4f, 12f))), new Vector3(Random.Range(0.6f, 1.6f), 0.05f, 0f), Random.Range(9f, 15f), 4f, new Color(0.34f, 0.42f, 0.44f, 0.3f));
            yield return null;
            if (Skip()) skipped = true;
        }
        near.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ from far away: ice in something hot
    static readonly float[] Round = { 0.7f, 1.05f, 1.4f, 1.8f, 2.2f, 2.65f, 3.6f };                    // how far round the world the rift has run after each blow (radians)

    IEnumerator Breaking() {
        far.gameObject.SetActive(true);
        lighting.Set(Orbit);
        cam.Cut(Space + new Vector3(4.6f, 7.4f, -15f), Space + new Vector3(0f, 6f, 0f), 46f);
        cam.Glide(Space + new Vector3(0f, 4.6f, -22.5f), Space + new Vector3(0f, 3.1f, 0f), 45f, 4.2f);
        giant.transform.SetParent(far, false);               // as large as the world he stands in
        giant.transform.localScale = Vector3.one * 0.44f;
        Vector3 stand = new Vector3(0f, 4.2f, 1.25f);
        giant.transform.localPosition = stand;
        giant.fire = 0.35f; giant.fury = 1f;
        world.crack = 0.1f;
        world.reach = 0.45f;
        world.gap = 0.012f;
        float[] blows = DeimosSong.Wide;
        float tick = 0f, crack = 0.1f, gap = 0.012f, run = 0.45f, pulled = 0f, pull = 0f;
        foreach (DeimosGiant.Arm a in new[] { giant.left, giant.right }) { a.reach = null; a.turn = null; }
        while (song.T < DeimosSong.Drop && !skipped) {
            float t = song.T, dt = song.Dt;
            int next = 0;
            while (next < blows.Length && t >= blows[next]) next++;
            bool both = next >= blows.Length - 1;
            float to = next < blows.Length ? blows[next] - t : 9f, side = next % 2 == 0 ? 1f : -1f;
            if (t < DeimosSong.Dig - 0.35f) {
                bool up = to > 0.13f && to < 0.95f;
                foreach (DeimosGiant.Arm a in new[] { giant.left, giant.right }) {
                    bool mine = next < blows.Length && (both || side == a.side);
                    a.speed = mine && to < 0.1f ? 44f : 8f;
                    a.reach = giant.Local(W(Space + (mine && to >= 0.1f && to < 0.95f ? new Vector3(a.side * (both ? 1f : 1.7f), 10.4f, 1.2f) : new Vector3(a.side * (0.5f + 4f * gap), 5.25f, -0.7f))));
                }
                giant.bow = up ? -10f : 34f;
                giant.lean = both ? 0f : side * (up ? 9f : -7f);
                giant.down = up ? 22f : 32f;
            } else if (t < DeimosSong.Up) {                  // his hands go into the rift, and he pulls
                if (At(DeimosSong.Dig)) { cam.Glide(Space + new Vector3(0f, 5f, -14.5f), Space + new Vector3(0f, 4.3f, 0f), 46f, 1.1f); cam.Shake(0.35f); hud.Skippable(false); }
                float strain = Mathf.InverseLerp(DeimosSong.Dig, DeimosSong.Tear, t);
                foreach (DeimosGiant.Arm a in new[] { giant.left, giant.right }) {
                    a.shut = false;
                    a.speed = 22f;
                    a.turn = Quaternion.Euler(0f, a.side * -70f, a.side * 14f);
                    a.reach = giant.Local(world.Lip(a.side) + new Vector3(a.side * -0.05f, 0.32f, 0f) + Random.insideUnitSphere * 0.035f * strain);
                }
                giant.bow = Mathf.Lerp(34f, 8f, pulled);
                giant.lean = 3f * Mathf.Sin(t * 21f) * strain * (1f - pulled);
                giant.down = Mathf.Lerp(30f, 12f, pulled);
            } else {                                         // both fists, on what is inside
                float k = Mathf.InverseLerp(DeimosSong.Up, DeimosSong.Burst - 0.16f, t), fall = Mathf.InverseLerp(DeimosSong.Burst - 0.16f, DeimosSong.Burst, t);
                giant.transform.localPosition = stand + Vector3.up * (1.5f * Mathf.SmoothStep(0f, 1f, k) - 4f * fall * fall);
                foreach (DeimosGiant.Arm a in new[] { giant.left, giant.right }) {
                    a.shut = true;
                    a.turn = null;
                    a.speed = fall > 0f ? 40f : 13f;
                    a.reach = giant.Local(W(Space + (fall > 0f ? new Vector3(a.side * 0.5f, 2.3f, -0.6f) : new Vector3(a.side * 0.9f, 12.2f, 1f))));
                }
                giant.bow = fall > 0f ? 34f : -14f;
                giant.lean = 0f;
            }
            giant.Pose(dt);

            foreach (float b in blows) if (At(b)) {
                int n = System.Array.IndexOf(blows, b);
                bool final = n == blows.Length - 1;
                run = Round[n];
                gap = 0.016f + 0.006f * n;
                crack = Mathf.Lerp(0.2f, 1f, n / 6f);
                world.heat = 0.1f * n;
                Vector3 p = W(Space + new Vector3(final ? 0f : (n % 2 == 0 ? 1f : -1f) * 0.5f, 5f, -0.9f));
                FxLayers.Flash.Emit(p, Vector3.zero, final ? 11f : 5f, 0.12f, final ? Color.white : DeimosKit.Hot);
                FxLayers.Shock.Emit(p, Vector3.zero, final ? 12f : 6f, 0.25f, DeimosKit.Hot);
                FlyingRocks.Throw(far, p - W(Space), final ? 34 : 18, 0.5f, new Vector3(3.4f, 6f, 3f), 0.42f, 6f);
                for (int i = 0; i < 26; i++) { float a = Random.value * Mathf.Min(run, 2.2f); FxLayers.Ember.Emit(W(Space + new Vector3(Random.Range(-0.2f, 0.2f), Mathf.Cos(a) * 5f, -Mathf.Sin(a) * 5f)), new Vector3(Random.Range(-2f, 2f), Mathf.Cos(a) * 3f, -Mathf.Sin(a) * 4f), Random.Range(0.08f, 0.24f), Random.Range(0.5f, 1.1f), DeimosKit.Hot); }
                cam.Shake(final ? 0.9f : 0.45f);
                cam.Roll(final ? 0f : n % 2 == 0 ? 2f : -2f);
                lighting.warp = final ? 0.9f : 0.3f;
                lighting.flash = final ? 0.5f : 0.1f;
                if (final) lighting.Impact(0.08f);
            }
            foreach (float h in DeimosSong.Heaves) if (At(h)) {      // pull by pull
                int n = System.Array.IndexOf(DeimosSong.Heaves, h);
                pull = n == 0 ? 0.42f : n == 1 ? 0.7f : 1f;
                lighting.warp = 0.8f;
                lighting.flash = 0.35f + 0.15f * n;
                world.heat = 1f;
                cam.Shake(0.75f);
                if (n == 0) { lighting.Impact(0.08f); cam.Glide(Space + new Vector3(0f, 4f, -22.5f), Space + new Vector3(0f, 2.8f, 0f), 46f, 1.6f); }
                for (int i = 0; i < 46; i++) FxLayers.Ember.Emit(W(Space + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-4.6f, 5f), -1.5f)), new Vector3(Random.Range(-5f, 5f), Random.Range(-2f, 3f), Random.Range(-4f, 0f)), Random.Range(0.1f, 0.35f), Random.Range(0.8f, 1.8f), DeimosKit.Hot);
                for (int s = -1; s <= 1; s += 2) FlyingRocks.Throw(far, world.Lip(s) - W(Space), 14, 0.5f, new Vector3(3f, 5f, 3f), 0.45f, 6f);
            }
            tick -= dt;
            if (tick <= 0f && t < DeimosSong.Tear && t > blows[0]) {             // what each blow has begun runs on by itself for a while, like ice
                tick = Random.Range(0.05f, 0.24f);
                Vector3 d = Random.onUnitSphere; d.z = -Mathf.Abs(d.z) - 0.3f; d.y = Mathf.Abs(d.y); d.Normalize();
                FxLayers.Spark.Emit(W(Space + d * 5.1f), d * Random.Range(1f, 3f), 0.12f, 0.5f, DeimosKit.Hot);
                FxLayers.Flash.Emit(W(Space + d * 5.1f), Vector3.zero, Random.Range(0.4f, 1.4f), 0.1f, DeimosKit.Hot);
                crack = Mathf.Min(1f, crack + 0.012f);
            }
            pulled = Mathf.Lerp(pulled, pull, 1f - Mathf.Exp(-7f * dt));
            world.split = pulled;
            world.crack = Mathf.MoveTowards(world.crack, crack, dt * 3f);
            world.gap = Mathf.MoveTowards(world.gap, gap, dt * 0.2f);
            world.reach = Mathf.MoveTowards(world.reach, run, dt * 7f);
            if (pulled > 0.05f && t < DeimosSong.Burst) for (int i = 0; i < 2; i++) FxLayers.Fire.Emit(W(Space + new Vector3(Random.Range(-1f, 1f) * pulled * 2f, Random.Range(-4f, 4f), -0.5f)), Random.insideUnitSphere * 1.5f, Random.Range(0.4f, 1.2f), 0.4f, Color.white);

            if (At(DeimosSong.Burst)) {
                world.Burst();
                giant.gameObject.SetActive(false);
                lighting.Impact(0.08f);
                lighting.flash = 2.4f;
                lighting.warp = 1f;
                cam.Shake(1f);
                Vector3 p = W(Space);
                FxLayers.Flash.Emit(p, Vector3.zero, 46f, 0.5f, DeimosKit.Hot);
                for (int i = 0; i < 3; i++) FxLayers.Shock.Emit(p + Vector3.back * 3f, Vector3.zero, 26f + 12f * i, 0.7f + 0.2f * i, DeimosKit.Hot);
                for (int i = 0; i < 160; i++) FxLayers.Ember.Emit(p + Random.insideUnitSphere * 4f, Random.onUnitSphere * Random.Range(4f, 18f), Random.Range(0.1f, 0.45f), Random.Range(0.7f, 2f), DeimosKit.Hot);
                for (int i = 0; i < 40; i++) FxLayers.Fire.Emit(p + Random.insideUnitSphere * 4f, Random.onUnitSphere * Random.Range(2f, 9f), Random.Range(1.4f, 3.4f), 0.7f, Color.white);
            }
            if (At(DeimosSong.Drop - 0.35f)) hud.Black(1f, 3.4f);
            yield return null;
            if (Skip() && t < DeimosSong.Dig) skipped = true;
        }
        far.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ onto what is left
    IEnumerator Fall() {
        if (song.T < DeimosSong.Drop - 0.3f) song.Seek(DeimosSong.Drop - 0.3f);
        hud.Black(1f, 90f);
        hud.Skippable(false);
        near.gameObject.SetActive(false);
        far.gameObject.SetActive(false);
        place.gameObject.SetActive(true);
        fight.gameObject.SetActive(true);
        place.eye = 1.6f;
        place.Follow(1f);
        fight.prey.s.y = 40f;
        fight.prey.Pose(0f, true);
        lighting.Set(Ruin);
        lighting.heat = 0.6f;
        cam.Cut(new Vector3(3f, -1.5f, -13f), new Vector3(-0.5f, 7f, 10f), 62f);
        while (song.T < DeimosSong.Drop) yield return null;

        hud.Black(0f, 6f);
        hud.Title("DEIMOS", "hangman of the gods");
        lighting.Impact(0.06f);
        lighting.warp = 0.8f;
        cam.Shake(0.8f);
        DeimosSounds.Play(DeimosSounds.Fist, null, 1f, 0.7f);
        place.flash = 1f;
        song.Hit += fight.OnHit;
        bool down = false;
        while (song.T < ClimbFight.Control) {
            float t = song.T, f = Mathf.InverseLerp(DeimosSong.Drop + 0.55f, DeimosSong.Drop + 1.2f, t);
            if (At(DeimosSong.Drop + 0.6f)) { cam.follow = () => new Vector3(fight.pan, place.eye, 0f); cam.Glide(FightAt, FightLook, 48f, 0.9f); }
            fight.prey.s.x = -1f;
            fight.prey.s.y = f <= 0f ? 40f : Mathf.Lerp(17f, 0f, f * f);
            fight.prey.spin = 420f * (1f - f);
            if (f >= 1f && !down) { down = true; fight.prey.spin = 0f; fight.Burst(fight.prey.Local, 1.3f, DeimosKit.Hot); DeimosSounds.Play(DeimosSounds.Stone, null, 0.8f); }
            fight.prey.Pose(song.Dt, f < 1f);
            yield return null;
        }
        fight.prey.s.y = 0f;
        fight.prey.s.vy = 0f;
        fight.prey.s.grounded = true;
        hud.Bars(false);
        play = ClimbHud.Open(fight);
        Debug.Log("[Siege] the climb begins at " + song.T.ToString("0.000") + " s of the song");
    }

    IEnumerator Fighting() {
        cam.beatPunch = 0.7f;
        BattleHUD.Fighting = true;
        while (song.T < DeimosSong.End && !fight.over) {
            if (At(DeimosSong.Second)) { hud.Title("NOWHERE LEFT", ""); lighting.warp = 1f; cam.Shake(0.8f); place.flash = 1f; DeimosSounds.Play(DeimosSounds.Fist, null, 1f, 0.7f); place.giant.fire = 1.5f; }
            lighting.Lamp(0, fight.prey.World + new Vector3(0.5f, 4f, -4.5f), 13f, new Vector3(1.05f, 1.05f, 1f));
            lighting.Lamp(1, new Vector3(4000f, ClimbPlace.Lava(song.T) + 1f, 2f), 22f, new Vector3(2.2f, 0.75f, 0.18f) * (0.9f + 0.4f * song.Kick));
            yield return null;
        }
        BattleHUD.Fighting = false;
        Debug.Log("[Siege] Deimos is done at " + song.T.ToString("0.00") + " s: " + fight.Hits + " hits, " + fight.Taken.ToString("0") + " damage, the rival " + (victim.CommanderAlive ? "made it" : fight.fell ? "fell" : "was beaten") + ", height " + fight.prey.s.y.ToString("0"));
        fight.over = true;
        song.Hit -= fight.OnHit;
        play.Close();
        fight.Clear();
    }

    // ------------------------------------------------------------------ the last blow
    IEnumerator End() {
        bool made = victim.CommanderAlive;
        hud.Bars(true);
        cam.beatPunch = 0f;
        fight.enabled = false;
        DeimosGiant g = place.giant;
        Climber p = fight.prey;
        p.held = false;
        p.spin = 0f;
        Vector3 from = p.Local;
        float t = 0f, eye = place.eye;
        if (made) {                                          // both fists; what the blow leaves of the world throws the rival clear of it
            while (t < 0.5f) { t += song.Dt; foreach (DeimosGiant.Arm a in new[] { g.left, g.right }) { a.speed = 14f; fight.Reach(a, new Vector3(a.side * 3f, eye + 11f, 8f)); } g.bow = -8f; p.Pose(song.Dt, false); yield return null; }
            foreach (DeimosGiant.Arm a in new[] { g.left, g.right }) { a.speed = 40f; fight.Reach(a, new Vector3(from.x + a.side * 1.6f, from.y - 1.5f, 2f)); }
            g.bow = 14f;
            t = 0f;
            bool hit = false;
            while (t < 2.1f) {
                t += song.Dt;
                if (t > 0.1f && !hit) {
                    hit = true;
                    foreach (ClimbPlace.Slab s in place.slabs) s.gone = Mathf.Min(s.gone, song.T + Random.Range(0f, 0.5f));
                    fight.Burst(from, 3.4f, DeimosKit.Hot);
                    lighting.Impact(0.1f);
                    lighting.warp = 1f;
                    cam.Shake(1f);
                    DeimosSounds.Play(DeimosSounds.Burst, null, 1f);
                }
                if (hit) { float k = t - 0.1f; p.s.y = from.y + 17f * k - 3f * k * k; p.s.grounded = false; p.spin = -300f * k; place.eye = eye + Mathf.Max(0f, p.s.y - from.y) * 0.75f; }
                p.Pose(song.Dt, hit);
                if (t > 1.1f) lighting.flash = Mathf.Max(lighting.flash, (t - 1.1f) * 2.2f);
                yield return null;
            }
        } else {
            hud.Title("EXECUTED", "");
            cam.Glide(FightAt + new Vector3(0f, 2f, -2f), FightLook + Vector3.up * 3f, 44f, 2.4f);
            g.down = 4f;
            g.side = 0f;
            DeimosSounds.Play(DeimosSounds.Rumble, null, 0.8f, 0.6f);
            while (t < 2.9f) {
                t += song.Dt;
                if (!fight.fell) { p.s.grounded = true; p.spin = Mathf.MoveTowards(p.spin, -88f, song.Dt * 260f); p.Pose(0f, false); }
                yield return null;
            }
        }
        hud.Black(1f, 2.6f);
        yield return new WaitForSecondsRealtime(0.5f);

        // back to the battle, on what is left of the world; he is his own size again
        Destroy(cam.gameObject);
        Destroy(lighting.gameObject);
        Destroy(stage.gameObject);
        if (VoidRealm.I != null) VoidRealm.I.Suspend(false);
        foreach (GameObject s in skies) if (s != null) s.SetActive(true);
        yield return null;
        if (Battleground.Needed(master, victim)) Battleground.Enter<ShatteredWorld>(song);
        if (BattleCamera.I != null) BattleCamera.I.Frame(made ? master.GetBounds() : victim.GetBounds(), 5f, true);
        hud.Black(0f, 1.6f);
        hud.Bars(false);
        BattleHUD.Cinematic = false;
        if (!made) victim.commander.deathCause = fight.fell ? "Fell into the fire" : "Executed";
        yield return new WaitForSecondsRealtime(1.2f);
    }

    void OnDestroy() {
        BattleHUD.Cinematic = false;
        if (hud != null) Destroy(hud.gameObject);
        if (play != null) Destroy(play.gameObject);
        if (cam != null) Destroy(cam.gameObject);
        if (lighting != null) Destroy(lighting.gameObject);
        if (stage != null) Destroy(stage.gameObject);
        foreach (Material m in skiesMade) Destroy(m);
        if (VoidRealm.I != null) VoidRealm.I.Suspend(false);
        foreach (GameObject s in skies) if (s != null) s.SetActive(true);
    }
}

// Whether he has broken the world yet.
public class DeimosRage : MonoBehaviour {
    public bool played, called;
    public static DeimosRage Of(Fortress f) { DeimosRage r = f.GetComponent<DeimosRage>(); return r != null ? r : f.gameObject.AddComponent<DeimosRage>(); }
}
