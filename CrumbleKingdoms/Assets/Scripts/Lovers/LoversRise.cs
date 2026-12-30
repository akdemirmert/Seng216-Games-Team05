using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// One of the two is nearly dead. In the night over the castle the clouds open, and the other one, as tall as the sky, leans down over their edge and holds out a hand; the one on the
// ground takes it and is carried up. Among the planets both are of one size. They dance the whole song through (LoversDance), get better, and end where such dances end. Then the world at
// their feet is drawn into itself, "pit", and it is gone. The rival runs on over the small planets that are left (OrbPlace, OrbFight) as long as the song lasts; if they get
// through, the battle goes on, with both of them (LoversTitan). Everything is timed by LoversSong; BattleManager plays it before it looks who has fallen.
public class LoversRise : MonoBehaviour {
    static readonly Vector3 Hill = new Vector3(-700f, 0f, 0f), Sky = new Vector3(-700f, -600f, 0f);
    const float S = 4f, G = 13f;                              // how large the room they dance in is; how large whoever comes is

    Fortress master, victim;
    LoversSong song;
    CathedralLight lighting;
    CathedralCamera cam;
    CathedralHud hud;
    OrbHud play;
    OrbPlace place;
    OrbFight fight;
    Transform stage, night, room, giantRoom, bigMoon;
    TwinFigure small, light;
    Dancer giant;
    LoversPair pair;
    LoversWorld world;
    Material nightSky, heaven, floor, halo;
    readonly Transform[] clouds = new Transform[2];
    readonly List<(Transform t, float far, float high, float speed, float at)> planets = new List<(Transform, float, float, float, float)>();
    readonly List<GameObject> skies = new List<GameObject>();
    LoversLife life;
    bool skipped, ready, him, healed;

    public static bool Awaits(Fortress f) {
        if (f == null || !LoversKit.Is(f.HeroClass) || f.defeated || f.commander == null || EmpressKit.NearestEnemy(f) == null) return false;
        LoversHeart h = LoversHeart.Of(f);
        return !h.risen && (h.called || f.commander.hp <= f.commander.maxHP * LoversHeart.Brink);
    }

    public static IEnumerator Play(Fortress f) {
        LoversRise c = new GameObject("[The Lovers]").AddComponent<LoversRise>();
        c.master = f;
        c.victim = EmpressKit.NearestEnemy(f).fortress;
        c.him = f.HeroClass == HeroClass.LoversHim;
        LoversHeart.Of(f).risen = true;
        yield return c.Scene();
        Destroy(c.gameObject);
    }

    bool At(float when) { return song.Last < when && song.T >= when; }
    static bool Skip() { return Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame); }
    static Vector3 W(Vector3 local) { return CathedralKit.Origin + local; }
    static Vector3 R(Vector3 inRoom) { return Sky + inRoom * S; }                                // from the room they dance in to the scene's space
    static float E(float a, float b, float x) { return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x)); }

    static readonly CathedralLight.Mood Dark = CathedralLight.M(new Vector3(0.012f, 0.015f, 0.045f), 0.004f, new Vector3(0.09f, 0.11f, 0.26f), new Vector3(0.05f, 0.05f, 0.11f), new Vector3(0.62f, 0.72f, 1.15f), new Vector3(-0.35f, 0.75f, -0.55f), 0.15f, 2f, 14f, 1f, 0.38f);
    static readonly CathedralLight.Mood Heaven = CathedralLight.M(new Vector3(0.006f, 0.005f, 0.02f), 0f, new Vector3(0.24f, 0.2f, 0.4f), new Vector3(0.24f, 0.13f, 0.27f), new Vector3(1.12f, 1f, 1.02f), new Vector3(-0.5f, 0.6f, -0.65f), 0.06f, 8f, 12f, 1f, 0.32f);

    IEnumerator Scene() {
        float speed = TimeFX.Speed;
        TimeFX.Speed = 1f;
        BattleHUD.Cinematic = true;
        Vector3 at = master.commander.transform.position + master.commander.transform.up * 0.9f;                 // along the body: lying down it is beside the feet
        at.y = Mathf.Max(at.y, World.WaterY + 0.8f);         // the sea has taken her or him
        if (BattleCamera.I != null) BattleCamera.I.Shot(new Vector2(at.x, at.y + 0.3f), 6.5f, 0.6f);
        yield return new WaitForSecondsRealtime(0.6f);
        hud = CathedralHud.Open();
        hud.Bars(true);
        skipped = GameSession.AutoPlay && speed > 1.2f;      // two bots in a hurry: straight to the run
        song = LoversSong.Create();
        song.Play();
        stage = new GameObject("[Their night]").transform;
        stage.position = CathedralKit.Origin;
        StartCoroutine(Raise());
        yield return Alone(at);
        while (!ready) yield return null;                    // still building on a slow machine

        if (VoidRealm.I != null) VoidRealm.I.Suspend(true);
        foreach (SkyAnchor s in FindObjectsByType<SkyAnchor>()) { s.gameObject.SetActive(false); skies.Add(s.gameObject); }      // it follows the camera everywhere
        lighting = CathedralLight.Open(song);
        lighting.Dark();
        cam = CathedralCamera.Open(song);
        fight.lighting = lighting;
        fight.cam = cam;
        fight.hud = hud;
        if (!skipped) yield return Hand();
        if (!skipped) yield return Dance();
        Heal();
        yield return Leap();
        yield return Running();
        yield return End();
        TimeFX.Speed = speed;
    }

    // Three tenths and less become more than two thirds.
    void Heal() {
        if (healed) return;
        healed = true;
        float was = master.commander.hp;
        master.commander.hp = Mathf.Min(master.commander.maxHP, was + master.commander.maxHP * LoversHeart.Saved);
        Debug.Log("[Siege] the Lovers are saved: health " + was.ToString("0") + " -> " + master.commander.hp.ToString("0"));
    }

    // ------------------------------------------------------------------ building, a piece a frame, while the song begins
    IEnumerator Raise() {
        Color team = master.TeamColor;
        night = EmpressKit.Pivot("Night", stage, Hill);
        nightSky = LoversHouse.Heaven(0f, 1f);
        LoversHouse.Vault(night, new Vector3(0f, 6f, 0f), 75f, 84f, nightSky).transform.localRotation = Quaternion.Euler(-21f, 0f, 0f);
        Tower(night, team);
        small = TwinFigure.Create(night, him ? TwinFigure.Who.Knight : TwinFigure.Who.Moon, new Vector3(0f, -0.26f, 0f), 1.1f, team, true);
        if (him) { Transform sword = LoversArms.Build(night, WeaponId.FiveCuts); sword.localPosition = new Vector3(0.42f, 1.02f, -0.36f); sword.localRotation = Quaternion.Euler(0f, 20f, 172f); }
        else { Transform p = LoversArms.Build(night, WeaponId.Parasol); p.localPosition = new Vector3(1.15f, 0.2f, -0.2f); p.localRotation = Quaternion.Euler(20f, 30f, -104f); }
        yield return null;
        Material puff = Mats.Emissive(new Color(0.44f, 0.47f, 0.72f), new Color(0.012f, 0.014f, 0.035f), 0.05f);
        System.Random r = new System.Random(3);
        float Rnd(float a, float b) { return a + (float)r.NextDouble() * (b - a); }
        for (int s = 0; s < 2; s++) {
            clouds[s] = EmpressKit.Pivot("Clouds", night, Vector3.zero);
            Mason bank = new Mason();
            for (int i = 0; i < 46; i++) {
                float x = Rnd(0f, 26f), z = Rnd(6.5f, 20f), size = Rnd(1.6f, 3.6f);
                bank.Add(MeshKit.Rock(1f, 1 + i % 7, 0.16f, 1), new Vector3((s * 2 - 1) * x, Rnd(10.6f, 12.6f) + 0.06f * x, z), new Vector3(1.5f, 0.75f, 1f) * size);
            }
            CathedralKit.Plain(bank.Build(clouds[s], puff, "Bank"));
        }
        yield return null;
        giantRoom = EmpressKit.Pivot("From the sky", night, Vector3.zero);
        giantRoom.localScale = Vector3.one * G;
        giant = Dancer.Create(giantRoom, !him, team);
        giant.Lie();
        Mason lap = new Mason();                                                 // the clouds they lie on: nothing of them hangs out below
        for (int i = 0; i < 26; i++) lap.Add(MeshKit.Rock(1f, 1 + i % 7, 0.16f, 1), new Vector3(Rnd(-0.75f, 0.75f), Rnd(-0.62f, -0.02f), Rnd(-0.22f, 0.16f)), new Vector3(1.4f, 0.9f, 1f) * Rnd(0.13f, 0.24f));
        CathedralKit.Plain(lap.Build(giant.pelvis, puff, "Lap"));
        Come(0f, true);
        night.gameObject.SetActive(false);
        yield return null;

        room = EmpressKit.Pivot("Among the planets", stage, Sky);
        room.localScale = Vector3.one * S;
        heaven = LoversHouse.Heaven(2f, 1f);
        LoversHouse.Vault(room, new Vector3(0f, 1.5f, 0f), 24f, 82f, heaven);
        floor = LoversHouse.Heaven(1f, 1f, true);
        CathedralKit.Quad(room, "Galaxy", new Vector3(0f, -0.005f, 0f), new Vector2(17f, 17f), floor, new Vector3(90f, 0f, 0f));
        Planets();
        bigMoon = EmpressKit.Pivot("Old moon", room, new Vector3(0.75f, -4f, 6f));
        LoversKit.Aydede(bigMoon, Vector3.zero, 2.6f, Mats.Emissive(new Color(0.93f, 0.94f, 1f), new Color(0.3f, 0.31f, 0.46f), 0.4f), false);
        halo = LoversHouse.Heaven(3f, 1f, true);
        halo.SetColor("_Color", new Color(0.5f, 0.42f, 0.8f, 0.55f));
        CathedralKit.Quad(bigMoon, "Halo", new Vector3(0f, 0f, 0.6f), Vector2.one * 11f, halo);
        CathedralKit.Plain(bigMoon.gameObject);
        yield return null;
        pair = LoversPair.Create(room, team);
        yield return null;
        bigMoon.gameObject.SetActive(false);
        light = TwinFigure.Create(room, him ? TwinFigure.Who.Knight : TwinFigure.Who.Moon, Vector3.zero, 0.1f, team, true);
        world = LoversWorld.Create(room, new Vector3(0f, 0.36f, -1.75f), 0.3f, team, victim.TeamColor);
        room.gameObject.SetActive(false);
        yield return null;
        place = OrbPlace.Build(stage, song, team);
        yield return null;
        fight = OrbFight.Create(stage, song, place, master, victim);
        place.gameObject.SetActive(false);
        fight.gameObject.SetActive(false);
        ready = true;
    }

    // Where the little one waits: the top of their highest tower.
    static void Tower(Transform t, Color team) {
        Material stone = Mats.Lit(new Color(0.62f, 0.62f, 0.76f), 0.15f), dark = Mats.Lit(new Color(0.3f, 0.3f, 0.42f), 0.1f), leaf = Mats.Lit(new Color(0.13f, 0.36f, 0.24f), 0.2f), roof = Mats.Lit(new Color(0.14f, 0.17f, 0.46f), 0.4f);
        LoversKit.Part(t, WorldMeshes.Frustum(12, 2.7f, 2.9f, 14f), new Vector3(0f, -14f, 0f), Vector3.one, stone);
        LoversKit.Part(t, WorldMeshes.Frustum(12, 2.95f, 3.2f, 0.7f), new Vector3(0f, -0.72f, 0f), Vector3.one, dark);
        LoversKit.Part(t, WorldMeshes.Disc(12, 3.18f), new Vector3(0f, 0.001f, 0f), Vector3.one, stone, new Vector3(90f, 0f, 0f));
        for (int i = 0; i < 12; i++) {
            float a = (i * 30f + 15f) * Mathf.Deg2Rad;
            if (i == 8 || i == 9) continue;                                      // broken out, on our side
            LoversKit.Box(t, new Vector3(Mathf.Cos(a) * 2.95f, 0.36f, Mathf.Sin(a) * 2.95f), new Vector3(0.36f, i % 5 == 2 ? 0.42f : 0.74f, 0.86f), stone, new Vector3(0f, -a * Mathf.Rad2Deg, 0f));
        }
        for (int i = 0; i < 9; i++) LoversKit.Part(t, MeshKit.Rock(0.2f + 0.05f * (i % 3), i, 0.3f, 1), new Vector3(-2f + i * 0.55f, 0.08f, 1.4f - 0.5f * (i * 7 % 5)), Vector3.one, stone, new Vector3(0f, i * 50f, 0f));
        for (int i = 0; i < 7; i++) { Transform b = LoversArms.Bloom(t, new Vector3(-2.7f + 0.2f * i, 0.72f + 0.06f * (i % 3), 0.9f + 0.28f * i), 0.13f); LoversKit.Part(t, WorldMeshes.Ball(0.13f), b.localPosition + new Vector3(0.05f, -0.12f, 0.05f), new Vector3(1.3f, 0.6f, 1f), leaf); }
        for (int s = -1; s <= 1; s += 2) {                                       // the other towers, lower and further back
            LoversKit.Part(t, WorldMeshes.Frustum(10, 1.6f, 1.7f, 12f), new Vector3(s * 7.4f, -13.5f, 5f), Vector3.one, stone);
            LoversKit.Part(t, MeshKit.Cone(10, 2.1f, 3f), new Vector3(s * 7.4f, -1.5f, 5f), Vector3.one, roof);
            LoversKit.Aydede(t, new Vector3(s * 7.4f, 1.9f, 5f), 0.42f);
        }
        CathedralKit.Plain(t.gameObject);
    }

    void Planets() {
        Color[] c = { new Color(0.86f, 0.5f, 0.36f), new Color(0.52f, 0.72f, 0.92f), new Color(0.93f, 0.78f, 0.52f), new Color(0.72f, 0.5f, 0.86f), new Color(0.45f, 0.78f, 0.64f), new Color(0.96f, 0.6f, 0.68f), new Color(0.62f, 0.64f, 0.72f), new Color(0.36f, 0.46f, 0.88f) };
        for (int i = 0; i < 8; i++) {
            Transform t = EmpressKit.Pivot("Planet", room, Vector3.zero, new Vector3(0f, 0f, 14f + 9f * i));
            float r = new[] { 0.16f, 0.1f, 0.3f, 0.13f, 0.09f, 0.2f, 0.07f, 0.24f }[i];
            LoversKit.Part(t, MeshKit.Rock(r, 3 + i, 0.05f, 2), Vector3.zero, Vector3.one, Mats.Emissive(c[i], c[i] * 0.05f, 0.25f));
            LoversKit.Part(t, WorldMeshes.Frustum(16, r * 0.97f, r * 1.01f, r * 0.22f), new Vector3(0f, r * 0.08f, 0f), Vector3.one, Mats.Lit(c[i] * 0.72f, 0.2f));
            if (i == 2 || i == 7) { ModelKit.MeshPart(t, TwinsKit.Hoop(0.05f), Vector3.zero, new Vector3(r * 1.75f, r * 1.75f, r * 0.4f), Mats.Lit(new Color(0.95f, 0.88f, 0.76f), 0.3f), new Vector3(90f, 0f, 0f)); ModelKit.MeshPart(t, TwinsKit.Hoop(0.04f), Vector3.zero, new Vector3(r * 2.1f, r * 2.1f, r * 0.4f), Mats.Lit(new Color(0.7f, 0.6f, 0.75f), 0.3f), new Vector3(90f, 0f, 0f)); }
            CathedralKit.Plain(t.gameObject);
            planets.Add((t, 1.9f + 0.52f * i, 0.35f + 0.3f * (i * 3 % 7), (i % 3 == 1 ? -1f : 1f) * (26f - 2f * i), i * 137f));
        }
    }

    // His hand on his breastplate, wherever he turns.
    static Vector3 OnPlate(TwinFigure f) { return f.body.localPosition + f.body.localRotation * new Vector3(0.11f, 0.79f, -0.335f); }

    // ------------------------------------------------------------------ in the battle: at the end of her or his strength
    IEnumerator Alone(Vector3 heart) {
        Commander c = master.commander;
        LoverBody b = c.IsAlive ? c.GetComponentInChildren<LoverBody>() : null;      // whoever has fallen stays down
        TwinFigure f = b != null ? b.figure : null;
        if (b != null) { b.free = b.empty = true; }
        while (song.T < 3.5f) {
            float t = song.T, down = E(0.4f, 1.8f, t);
            if (At(0.8f)) hud.Skippable(true);
            if (At(1.2f)) hud.Quote(him ? "One more star, and I would have seen you." : "I counted the nights.");
            if (f != null) {
                f.near.goal = Vector3.Lerp(new Vector3(0.31f, 0.7f, him ? -0.3f : -0.24f), him ? OnPlate(f) : new Vector3(0.04f, 0.86f, -0.24f), down);       // a hand on the heart
                f.nod = -26f * down; f.lean = -9f * down; f.yaw = -15f;
            }
            for (int i = 0; i < 2; i++) if (At(0.01f + 1.8f * i)) { Vector3 p = EmpressKit.Front(c.IsAlive ? c.AimPoint : heart); FxLayers.Shock.Emit(p, Vector3.zero, 3.2f, 0.7f, LoversKit.Rose); FxLayers.Glow.Emit(p, Vector3.zero, 2.4f, 0.6f, LoversKit.Rose); }
            if (At(3f)) hud.Black(1f, 2.4f);
            yield return null;
            if ((skipped || Skip()) && ready) { skipped = true; break; }
        }
        hud.Quote(null);
        hud.Black(1f, 90f);
        yield return null;
        if (b != null) b.free = b.empty = false;
        if (!c.IsAlive) c.Restore(EmpressRebirth.StandingPlace(master), 1f);
        c.ResetPose();
    }

    // ------------------------------------------------------------------ the hand
    // k: 0 = still behind the clouds, 1 = at the fingertips of the little one, 2 = closed round, 3 = back up, with what it came for.
    void Come(float k, bool atOnce) {
        int side = him ? 1 : -1;                                                 // her left, his right (LoversDance.Down)
        Dancer.Size z = him ? Dancer.Hers : Dancer.His;
        float arm = (z.upper + z.fore) * 0.97f * G, open = 0.205f * G, shut = 0.12f * G;       // nearly straight, so that the hand points where the arm does
        Vector3 finger = small.transform.localPosition + new Vector3(0.2f, 1.98f, -0.1f), way = new Vector3(side * 0.6f, 7f, 4.5f).normalized, round = new Vector3(0f, 1.3f, 0.1f);
        Vector3 to = Vector3.Lerp(finger, round, E(1f, 2f, k)), shoulder = Vector3.Lerp(new Vector3(side * 0.9f, 14.5f, 7f), to + way * (Mathf.Lerp(arm, arm * 0.92f, E(1f, 2f, k)) + Mathf.Lerp(open, shut, E(1f, 2f, k))), E(0f, 1f, k));
        if (k > 2f) { float up = (k - 2f) * (k - 2f) * 15f; shoulder.y += up; to = round + Vector3.up * up; }
        Vector3 dir = (to - shoulder).normalized;
        float far = (to - shoulder).magnitude, tip = Mathf.Lerp(open, shut, E(1f, 2f, k));
        Vector3 wrist = shoulder + dir * Mathf.Clamp(far - tip, 2f, arm) * Mathf.Lerp(0.72f, 1f, E(0f, 1f, k));
        Stance s = LoversDance.Down(!him, shoulder / G, wrist / G, Mathf.Lerp(0.1f, 0.62f, E(1.2f, 2f, k)), E(2f, 3f, k));
        // eyes on the little one, all the time; with the hand closed round it the head comes up, so that the smile can be seen
        Vector3 see = (Quaternion.Inverse(Dancer.ChestTurn(s)) * ((small.transform.localPosition + Vector3.up * 1.3f) / G - Dancer.OnChest(s, !him, Vector3.up * (z.neck + 0.2f)))).normalized;
        s.face = new Vector3(Mathf.Clamp(-Mathf.Asin(see.y) * Mathf.Rad2Deg - 30f * E(1f, 2f, k), -60f, 60f), Mathf.Clamp(Mathf.Atan2(-see.x, -see.z) * Mathf.Rad2Deg, -65f, 65f), s.face.z);
        giant.now = s;
        giant.Pose(song != null ? song.Dt : 0f, atOnce);
    }

    IEnumerator Hand() {
        night.gameObject.SetActive(true);
        lighting.Set(Dark);
        cam.Cut(Hill + new Vector3(0.5f, 1.7f, -8.4f), Hill + new Vector3(0f, 1f, 0f), 38f);
        cam.Glide(Hill + new Vector3(-0.3f, 1.05f, -4.6f), Hill + new Vector3(0f, 0.95f, 0f), 36f, 3.7f);
        hud.Black(0f, 1.6f);
        Come(0f, true);
        float glow = 0f, floorY = small.transform.localPosition.y;
        while (song.T < 15.1f && !skipped) {
            float t = song.T, dt = song.Dt, reach = E(8.6f, LoversSong.Hold, t);
            float k = t < LoversSong.Hold ? Mathf.Lerp(0f, 1f, E(LoversSong.Hand, LoversSong.Hold - 0.15f, t)) : t < 13.1f ? 1f + E(LoversSong.Hold + 0.5f, 13.1f, t) : 2f + Mathf.InverseLerp(13.1f, 15.2f, t);
            Come(k, false);
            // the little one: head down; then she, or he, hears it
            float hears = E(6.5f, 7.6f, t);
            small.nod = Mathf.Lerp(-24f, 28f, hears);
            small.lean = Mathf.Lerp(-8f, 2f, hears);
            small.yaw = Mathf.Lerp(-28f, 4f, hears);
            small.near.speed = 5f;
            small.near.goal = reach > 0f ? small.Reach(small.near, Mathf.Lerp(40f, 166f, reach), 0.98f, 0.12f) : (Vector3?)(him ? OnPlate(small) : new Vector3(0.05f, 0.82f, -0.25f));
            giant.smile = E(7.4f, 8.4f, t); small.smile = E(9.4f, 10.4f, t);
            small.far.goal = him ? (Vector3?)null : new Vector3(-0.2f, 0.62f, -0.26f);
            if (t > 13.1f || k > 1.98f) {                                        // carried
                LoversHand h = him ? giant.leftHand : giant.rightHand;
                Vector3 palm = night.InverseTransformPoint(h.transform.TransformPoint(new Vector3(0f, -0.12f, 0f)));
                small.transform.localPosition = Vector3.Lerp(small.transform.localPosition, palm - Vector3.up * 0.95f, E(13.1f, 13.6f, t));
            }
            glow = Mathf.MoveTowards(glow, t > LoversSong.Hand ? 1f : 0f, dt * 0.5f);
            nightSky.SetFloat("_Glow", glow * (1f + 0.25f * song.Mid));
            for (int s = 0; s < 2; s++) clouds[s].localPosition = new Vector3((s * 2 - 1) * 4.6f * E(LoversSong.Hand - 0.3f, 9f, t), 0f, 0f);
            Vector3 head = giant.head.position;
            lighting.Lamp(0, head + new Vector3(0f, -1f, -5f), 26f, new Vector3(1.5f, 1.25f, 1.45f) * glow);
            lighting.Lamp(1, W(Hill + new Vector3(0f, 3.4f, -1.6f)), 8f, new Vector3(1.25f, 1.05f, 1.2f) * glow);
            lighting.Lamp(2, W(Hill + new Vector3(0f, 13f, 14f)), 40f, new Vector3(1.6f, 1.2f, 1.6f) * glow);
            if (glow > 0.2f && Random.value < dt * 26f) FxLayers.Star.Emit(W(Hill + new Vector3(Random.Range(-4f, 4f), Random.Range(0f, 10f), Random.Range(-1f, 5f))), Vector3.down * Random.Range(0.3f, 1f), Random.Range(0.08f, 0.2f), 1.6f, LoversKit.SilverHdr * 0.5f);
            if (At(4.6f)) hud.Quote("Are you up there?");
            if (At(6.6f)) hud.Quote(null);
            if (At(LoversSong.Hand - 0.05f)) { cam.Cut(Hill + new Vector3(-2.6f, 0.5f, -7.4f), Hill + new Vector3(0.2f, 9.7f, 4f), 66f); cam.Glide(Hill + new Vector3(-2.2f, 0.7f, -8.4f), Hill + new Vector3(0.1f, 7.5f, 3f), 66f, 2.5f); LoversSounds.Play(LoversSounds.Whoosh, null, 0.6f, 0.6f); }
            if (At(8f)) hud.Quote("Give me your hand.");
            if (At(9.75f)) { hud.Quote(null); cam.Cut(Hill + new Vector3(2.2f, 1.2f, -4.9f), Hill + new Vector3(0.1f, 1.5f, 0f), 42f); cam.Glide(Hill + new Vector3(1.5f, 1.4f, -4f), Hill + new Vector3(0.1f, 1.42f, 0f), 40f, 1.6f); }
            if (At(LoversSong.Hold)) {
                Vector3 p = small.Palm(small.near) + Vector3.back * 0.3f;
                FxLayers.Flash.Emit(p, Vector3.zero, 4.5f, 0.5f, new Color(1f, 0.92f, 0.95f));
                for (int i = 0; i < 2; i++) FxLayers.Shock.Emit(p, Vector3.zero, 4f + 5f * i, 0.8f + 0.3f * i, i == 0 ? LoversKit.Silver : LoversKit.Rose);
                for (int i = 0; i < 26; i++) FxLayers.Star.Emit(p, Random.insideUnitSphere * 2.6f, Random.Range(0.08f, 0.24f), Random.Range(0.8f, 1.6f), i % 2 == 0 ? LoversKit.SilverHdr * 0.6f : LoversKit.GoldHdr * 0.5f);
                LoversSounds.Play(LoversSounds.Chime, null, 0.6f, 0.8f);
            }
            if (At(11.75f)) { cam.Cut(Hill + new Vector3(-3.4f, 2.6f, -13.5f), Hill + new Vector3(0.1f, 5.7f, 1f), 60f); cam.Glide(Hill + new Vector3(-2.2f, 1.4f, -15f), Hill + new Vector3(0f, 9.4f, 2.5f), 58f, 3.4f); }
            if (t > 14.2f) lighting.flash = Mathf.Max(lighting.flash, (t - 14.2f) * 1.1f);
            yield return null;
            if (Skip()) skipped = true;
        }
        night.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ among the planets
    void Around(float t, float dt) {
        foreach ((Transform p, float far, float high, float speed, float at) in planets) {
            float a = (at + speed * t) * Mathf.Deg2Rad;
            p.localPosition = new Vector3(Mathf.Cos(a) * far, high + 0.12f * Mathf.Sin(a * 2f + at), Mathf.Sin(a) * far * 0.45f + 2.2f);      // never between us and them
            p.Rotate(0f, 22f * dt, 0f, Space.Self);
        }
        float bar = Mathf.Repeat(t, LoversSong.Bar) / LoversSong.Bar;
        floor.SetVector("_Ring", new Vector4(0.04f + bar * 0.8f, (1f - bar) * (t > LoversSong.Dance && t < LoversSong.Dip ? 0.8f : 0.25f), 0f, 0f));
        floor.SetFloat("_Beat", song.Kick * 0.6f);
        heaven.SetFloat("_Beat", song.Kick);
        world.transform.localRotation = Quaternion.Euler(0f, 6f * Mathf.Sin(t * 0.3f), 0f);
    }

    IEnumerator Dance() {
        room.gameObject.SetActive(true);
        lighting.Dark();
        lighting.Set(Heaven);
        lighting.flash = 1f;
        world.gameObject.SetActive(false);
        Dancer comes = him ? pair.she : pair.he, other = him ? pair.he : pair.she;
        other.Show(false);
        light.smile = 1f;
        comes.now = LoversDance.Cup(!him, 0f);
        comes.Pose(0f, true);
        cam.Cut(R(new Vector3(0.7f, 1.5f, -3.4f)), R(new Vector3(0f, 1.25f, 0f)), 40f);
        cam.Glide(R(new Vector3(0.15f, 1.4f, -2.7f)), R(new Vector3(0f, 1.2f, 0f)), 40f, 2.4f);
        const float Lets = 16.5f;
        float side = him ? 0.95f : -0.95f;
        while (song.T < LoversSong.Dance && !skipped) {                          // out of the bowl of two hands, and as tall as the other one
            float t = song.T, dt = song.Dt, go = E(Lets, 17.7f, t);
            comes.now = LoversDance.Cup(!him, go);
            comes.now.yaw = Mathf.Lerp(0f, him ? -46f : 46f, go);
            comes.Pose(dt, false);
            Vector3 bowl = LoversDance.Bowl(!him);
            light.transform.localScale = Vector3.one * Mathf.Lerp(0.1f, 1.17f, go * go);
            light.transform.localPosition = Vector3.Lerp(bowl + new Vector3(0f, -0.03f + 0.012f * Mathf.Sin(t * 3f), 0f), new Vector3(side, 0f, 0f), go) + Vector3.up * 0.35f * Mathf.Sin(go * Mathf.PI);
            light.yaw = 20f * Mathf.Sin(t); light.nod = 12f;
            light.near.goal = light.Reach(light.near, 60f + 40f * go, 0.9f, 0.2f); light.far.goal = light.Reach(light.far, 60f + 40f * go, 0.9f, 0.2f);
            Vector3 p = room.TransformPoint(light.transform.localPosition + Vector3.up * 0.75f * light.transform.localScale.y) + Vector3.back * 0.4f;
            FxLayers.Glow.Emit(p, Vector3.zero, (1.6f + 9f * go) * (1f + 0.1f * Mathf.Sin(t * 11f)), 0.06f, new Color(0.85f, 0.8f, 1f) * (0.5f + 0.4f * go));
            for (int i = 0; i < 2; i++) FxLayers.Star.Emit(p + Random.insideUnitSphere * (0.5f + 3f * go), Vector3.up * Random.Range(0.4f, 1.6f), Random.Range(0.1f, 0.34f), 0.9f, i == 0 ? LoversKit.SilverHdr * 0.5f : LoversKit.GoldHdr * 0.45f);
            lighting.Lamp(0, p, 12f, new Vector3(1.5f, 1.35f, 1.7f) * (0.6f + go));
            if (At(Lets)) { LoversSounds.Play(LoversSounds.Whoosh, null, 0.5f, 0.8f); cam.Glide(R(new Vector3(0f, 1.15f, -5.2f)), R(new Vector3(0f, 1.05f, 0f)), 42f, 1.5f); }
            if (t > 17.55f) lighting.flash = Mathf.Max(lighting.flash, (t - 17.55f) * 2f);
            Around(t, dt);
            yield return null;
            if (Skip()) skipped = true;
        }
        light.gameObject.SetActive(false);
        other.Show(true);
        if (skipped) { room.gameObject.SetActive(false); yield break; }

        pair.At(LoversDance.Whole, song.T, true);
        lighting.flash = 1f;
        life = LoversLife.Open(master);
        Shot[] shots = {
            new Shot(18f, 3.6f, 0f, 1.7f, -8.6f, 0f, 1.1f, 40f, -1.3f, 1.55f, -4.7f, 0f, 1.1f, 40f), new Shot(21.6f, 3.6f, 2.5f, 0.28f, -3.5f, 0f, 1.1f, 44f, 0.8f, 0.3f, -3.8f, 0f, 1.15f, 44f),
            new Shot(25.2f, 3.6f, -0.4f, 1.35f, -4.4f, 0f, 1.12f, 40f, 0.3f, 1.35f, -3.8f, 0f, 1.12f, 40f), new Shot(28.8f, 3.6f, -1.4f, 2.4f, -3.3f, 0f, 1.35f, 42f, 0.8f, 2.6f, -3.2f, 0f, 1.35f, 42f),
            new Shot(32.4f, 3.6f, 0f, 5.4f, -3.1f, 0f, 0.7f, 44f, 0f, 3.9f, -4.4f, 0f, 0.9f, 44f), new Shot(36f, 4.5f, 0.4f, 0.32f, -4.2f, 0f, 1.75f, 48f, -0.9f, 0.5f, -4.6f, 0f, 1.7f, 48f),
            new Shot(40.5f, 2.7f, 2.4f, 1.5f, -2.7f, 0f, 1.3f, 38f, 1.3f, 1.5f, -3f, 0f, 1.3f, 38f), new Shot(43.2f, 3.5f, 0f, 1.6f, -6f, 0f, 1.05f, 42f, 0f, 1.35f, -4.6f, 0f, 1.05f, 42f),
            new Shot(46.8f, 3.6f, 0f, 1.35f, -4.8f, 0f, 1.05f, 42f, 0f, 1.05f, -4f, 0.05f, 0.92f, 42f), new Shot(50.4f, 2.7f, 0f, 1.05f, -4f, 0.05f, 0.92f, 42f, 0.05f, 1.05f, -3.35f, 0.08f, 0.94f, 42f) };
        while (song.T < LoversSong.Run - 0.12f && !skipped) {
            float t = song.T, dt = song.Dt;
            pair.At(LoversDance.Whole, t, false, dt);
            foreach (Shot s in shots) if (t >= s.at && song.Last < s.at || s.at == 18f && !s.taken && t < 19f) { s.taken = true; cam.Cut(R(s.from), R(s.look0), s.fov0); cam.Glide(R(s.to), R(s.look1), s.fov1, s.seconds); }
            // light round them: rose on her side, blue on his, and what they whirl up
            Vector3 c = room.TransformPoint(new Vector3(0f, 1.2f, -1.3f));
            lighting.Lamp(0, c + new Vector3(-6f, 3f, 0f), 18f, new Vector3(1.3f, 0.75f, 0.95f) * (0.7f + 0.5f * song.Mid));
            lighting.Lamp(1, c + new Vector3(6f, 2f, 2f), 18f, new Vector3(0.6f, 0.75f, 1.5f) * (0.7f + 0.5f * song.Mid));
            lighting.Lamp(2, room.TransformPoint(new Vector3(0f, 2.4f, 1.6f)), 14f, new Vector3(1.2f, 1.05f, 1.5f));
            float whirl = t > 32.4f && t < 40f ? 1f : t < 46.8f ? 0.45f : 0.2f;
            if (Random.value < dt * 70f * whirl) { float a = t * 3.4f + Random.Range(0f, 6.28f), r = Random.Range(0.9f, 1.8f); FxLayers.Star.Emit(room.TransformPoint(new Vector3(Mathf.Cos(a) * r, Random.Range(0f, 0.5f), Mathf.Sin(a) * r)), new Vector3(-Mathf.Sin(a) * 4f, Random.Range(1.2f, 3f), Mathf.Cos(a) * 4f), Random.Range(0.1f, 0.3f), 1.5f, Random.value < 0.5f ? LoversKit.GoldHdr * 0.45f : LoversKit.SilverHdr * 0.45f); }
            if (At(22f)) life.Fill();
            if (At(22.6f)) Heal();
            if (At(LoversSong.Climax)) { lighting.flash = 0.6f; for (int i = 0; i < 40; i++) FxLayers.Star.Emit(room.TransformPoint(new Vector3(0f, 1.2f, 0f)), Random.insideUnitSphere * 14f, Random.Range(0.2f, 0.5f), 1.8f, i % 2 == 0 ? LoversKit.RoseHdr * 0.4f : LoversKit.SilverHdr * 0.5f); }
            if (At(LoversSong.Dip)) life.Close();
            bigMoon.gameObject.SetActive(t > LoversSong.Climax);
            bigMoon.localPosition = Vector3.Lerp(new Vector3(-0.35f, -4f, 6f), new Vector3(-0.35f, 1.75f, 6f), E(43.2f, 49.5f, t));
            if (At(LoversSong.Kiss)) {
                Vector3 p = pair.she.head.position + Vector3.back * 2.5f;
                for (int i = 0; i < 2; i++) FxLayers.Shock.Emit(p, Vector3.zero, 12f + 12f * i, 1.4f + 0.5f * i, i == 0 ? LoversKit.Rose * 0.6f : LoversKit.Silver * 0.5f);
                for (int i = 0; i < 46; i++) FxLayers.Ember.Emit(p + Random.insideUnitSphere * 2f, new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(-0.2f, 1.6f), 0f), Random.Range(0.08f, 0.22f), Random.Range(1.4f, 3f), i % 3 == 0 ? LoversKit.GoldHdr * 0.5f : LoversKit.RoseHdr * 0.45f);
            }
            if (t > LoversSong.Kiss && Random.value < dt * 12f) FxLayers.Ember.Emit(room.TransformPoint(new Vector3(Random.Range(-2f, 2f), Random.Range(0.2f, 2.4f), -0.6f)), Vector3.up * Random.Range(0.2f, 0.8f), Random.Range(0.06f, 0.16f), 2f, LoversKit.RoseHdr * 0.45f);
            // the world at their feet
            if (At(53.1f)) { world.gameObject.SetActive(true); cam.Glide(R(new Vector3(-0.35f, 0.95f, -4.7f)), R(new Vector3(-0.35f, 0.86f, -0.6f)), 40f, 1.3f); }
            if (t > 53.1f) {
                float k = Mathf.Clamp01((t - LoversSong.Fall) / (LoversSong.Pit - LoversSong.Fall)), grown = E(53.1f, 53.9f, t);
                world.transform.localScale = Vector3.one * 0.3f * grown;
                world.transform.localPosition = new Vector3(-0.92f, 0.44f, -1.2f) + (k > 0f && k < 1f ? Random.insideUnitSphere * 0.012f * k : Vector3.zero);
                if (t > LoversSong.Fall) {
                    world.Suck(k);
                    Vector3 mid = world.transform.position;
                    if (k < 1f) for (int i = 0; i < 3; i++) { Vector3 d = Random.insideUnitSphere.normalized * Random.Range(1.4f, 4.5f); FxLayers.Ray.Emit(mid + d, -d * 2.2f, Random.Range(0.12f, 0.3f), 0.4f, new Color(0.75f, 0.8f, 1f) * (0.4f + 0.6f * k)); }
                    pair.she.cloth.drawn = pair.he.cloth.drawn = k < 1f ? world.transform.localPosition : (Vector3?)null;
                    lighting.darken = 0.25f * k;
                    if (At(LoversSong.Fall)) { LoversSounds.Play(LoversSounds.Whoosh, null, 0.5f, 0.5f); cam.Glide(R(new Vector3(-0.62f, 0.62f, -3.9f)), R(new Vector3(-0.66f, 0.62f, -1f)), 34f, 2.9f); }
                }
                if (At(LoversSong.Pit)) {
                    Vector3 p = world.transform.position + Vector3.back * 0.5f;
                    world.gameObject.SetActive(false);
                    LoversSounds.Play(LoversSounds.Pit, null, 1f);
                    FxLayers.Flash.Emit(p, Vector3.zero, 0.9f, 0.16f, Color.white);
                    FxLayers.Shock.Emit(p, Vector3.zero, 1.6f, 0.3f, new Color(0.85f, 0.88f, 1f));
                    lighting.darken = 0f;
                }
            }
            Around(t, dt);
            yield return null;
            if (Skip()) skipped = true;
        }
        if (life != null) Destroy(life.gameObject);
        room.gameObject.SetActive(false);
    }

    class Shot {
        public float at, seconds, fov0, fov1; public Vector3 from, look0, to, look1; public bool taken;
        public Shot(float at, float seconds, float x, float y, float z, float lx, float ly, float fov, float x1, float y1, float z1, float lx1, float ly1, float f1) {
            this.at = at; this.seconds = seconds; from = new Vector3(x, y, z); look0 = new Vector3(lx, ly, 0f); fov0 = fov; to = new Vector3(x1, y1, z1); look1 = new Vector3(lx1, ly1, 0f); fov1 = f1;
        }
    }

    // ------------------------------------------------------------------ the rival, with nothing under their feet
    static readonly Vector3 RunAt = new Vector3(1.6f, 1f, -15.2f), RunLook = new Vector3(1.4f, 0.4f, 0f);

    IEnumerator Leap() {
        if (song.T < LoversSong.Run - 0.3f) song.Seek(LoversSong.Run - 0.3f);
        hud.Black(1f, 90f);
        hud.Quote(null);
        hud.Skippable(false);
        place.gameObject.SetActive(true);
        fight.gameObject.SetActive(true);
        fight.pan = place.orbs[0].Top;
        fight.prey.Pose(0f, true);
        lighting.Dark();
        lighting.darken = 0f;
        lighting.Set(Heaven);
        cam.Cut(new Vector3(2f, 9f, -22f), new Vector3(0f, 10.5f, 0f), 50f);
        while (song.T < LoversSong.Run) yield return null;
        hud.Black(0f, 3f);
        hud.Title("THE LOVERS", "there is no world without you");
        lighting.flash = 0.7f;
        bool down = false;
        while (song.T < OrbFight.Control) {
            float t = song.T, f = Mathf.InverseLerp(LoversSong.Run + 0.3f, LoversSong.Run + 1.4f, t);
            if (At(LoversSong.Run + 0.7f)) { cam.follow = () => new Vector3(fight.pan.x, fight.pan.y, 0f); cam.Cut(new Vector3(2f, 9f, -22f) - (Vector3)fight.pan, new Vector3(0f, 10.5f, 0f) - (Vector3)fight.pan, 50f); cam.Glide(RunAt, RunLook, 48f, 1.3f); }
            fight.prey.Drop(Mathf.Lerp(16f, 0f, f * f), 360f * (1f - f) * (1f - f));
            if (f >= 1f && !down) { down = true; fight.Burst(fight.prey.Local, 0.8f, LoversKit.Silver); cam.Shake(0.15f); }
            fight.prey.Pose(song.Dt, f < 1f);
            yield return null;
        }
        fight.prey.Drop(0f, 0f);
        hud.Bars(false);
        play = OrbHud.Open(fight);
        Debug.Log("[Siege] the run over the planets begins at " + song.T.ToString("0.000") + " s of the song");
    }

    IEnumerator Running() {
        cam.beatPunch = 0.5f;
        BattleHUD.Fighting = true;
        while (song.T < LoversSong.End && !fight.over) {
            if (At(LoversSong.Again)) { hud.Title("ONCE MORE", ""); lighting.flash = 0.35f; cam.Shake(0.2f); }
            lighting.Lamp(0, fight.prey.World + new Vector3(0.5f, 3.4f, -4.5f), 13f, new Vector3(1.1f, 1.05f, 1.15f));
            yield return null;
        }
        BattleHUD.Fighting = false;
        Debug.Log("[Siege] the Lovers are done at " + song.T.ToString("0.00") + " s: " + fight.Hits + " hits, " + fight.Taken.ToString("0") + " damage, the rival " + (victim.CommanderAlive ? "made it" : "did not make it") + ", planet " + fight.prey.s.o + ", falls " + fight.Falls);
        fight.over = true;
        play.Close();
        fight.Clear();
    }

    // ------------------------------------------------------------------ one last turn
    IEnumerator End() {
        bool made = victim.CommanderAlive;
        hud.Bars(true);
        cam.beatPunch = 0f;
        fight.enabled = false;
        OrbRunner p = fight.prey;
        p.held = false;
        float t = 0f;
        if (!made) hud.Title("TOGETHER", "");
        cam.Glide(RunAt + new Vector3(made ? 0f : 3f, 1.5f, made ? 4f : -5f), RunLook + new Vector3(made ? 0f : 4f, made ? 0f : 2f, 0f), 46f, 2.6f);
        place.pair.Go(LoversDance.Round);
        Vector2 from = p.Local;
        while (t < 2.8f) {                                    // whoever got through is carried off by a light; whoever did not drifts away among the stars
            t += song.Dt;
            place.Dance(song.T, song.Dt, fight.pan);
            if (made) {
                float k = Mathf.Clamp01(t / 2.6f);
                p.figure.localPosition = new Vector3(from.x, from.y, 0f) + Vector3.up * 9f * k * k;
                p.figure.localRotation = Quaternion.Slerp(p.figure.localRotation, Quaternion.identity, 0.06f);
                FxLayers.Glow.Emit(p.figure.position + new Vector3(0f, 0.9f, -0.8f), Vector3.zero, 2f + 5f * k, 0.06f, new Color(0.9f, 0.82f, 1f) * (0.3f + k));
                if (t > 1.6f) lighting.flash = Mathf.Max(lighting.flash, (t - 1.6f) * 1.3f);
            } else {
                p.figure.localPosition = new Vector3(from.x + 0.6f * t, from.y + 0.9f * t, 1.4f * t);
                p.figure.localRotation = Quaternion.Euler(0f, 0f, -38f * t);
            }
            if (Random.value < 0.6f) FxLayers.Star.Emit(p.figure.position + Random.insideUnitSphere * 1.5f, Vector3.up, Random.Range(0.1f, 0.3f), 1f, LoversKit.SilverHdr * 0.5f);
            yield return null;
        }
        hud.Black(1f, 2.6f);
        yield return new WaitForSecondsRealtime(0.5f);

        Destroy(cam.gameObject);
        Destroy(lighting.gameObject);
        Destroy(stage.gameObject);
        if (VoidRealm.I != null) VoidRealm.I.Suspend(false);
        foreach (GameObject s in skies) if (s != null) s.SetActive(true);
        yield return null;
        if (Battleground.Needed(master, victim)) Battleground.Enter<StarBallroom>(song);
        master.setup.heroClass = HeroClass.LoversOne;
        master.selectedSlot = 0;
        for (int i = 0; i < 4; i++) master.cooldowns[i] = 0;
        LoversTitan.Create(master);
        if (BattleCamera.I != null) BattleCamera.I.Frame(made ? master.GetBounds() : victim.GetBounds(), 5f, true);
        hud.Black(0f, 1.6f);
        hud.Bars(false);
        BattleHUD.Cinematic = false;
        if (!made) victim.commander.deathCause = "Danced to the end";
        yield return new WaitForSecondsRealtime(1.2f);
    }

    void OnDestroy() {
        BattleHUD.Cinematic = false;
        if (hud != null) Destroy(hud.gameObject);
        if (play != null) Destroy(play.gameObject);
        if (life != null) Destroy(life.gameObject);
        if (cam != null) Destroy(cam.gameObject);
        if (lighting != null) Destroy(lighting.gameObject);
        if (stage != null) Destroy(stage.gameObject);
        foreach (Material m in new[] { nightSky, heaven, floor, halo }) if (m != null) Destroy(m);
        if (VoidRealm.I != null) VoidRealm.I.Suspend(false);
        foreach (GameObject s in skies) if (s != null) s.SetActive(true);
    }
}

// While they dance: how their health comes back.
public class LoversLife : MonoBehaviour {
    CanvasGroup all;
    RectTransform fill, heart;
    TMPro.TextMeshProUGUI number;
    float from, to, max, now, wanted, since = -1f;

    public static LoversLife Open(Fortress f) {
        Canvas c = UIKit.CreateCanvas(null, "[Their health]", 857);
        LoversLife l = c.gameObject.AddComponent<LoversLife>();
        l.max = f.commander.maxHP;
        l.from = l.now = f.commander.hp;
        l.to = Mathf.Min(l.max, l.from + l.max * LoversHeart.Saved);
        l.Build(c.transform);
        return l;
    }

    void Build(Transform root) {
        RectTransform r = UIKit.Rect(root, "Health").Place(new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(620f, 64f));
        all = r.gameObject.AddComponent<CanvasGroup>();
        all.alpha = 0f;
        UIKit.Img(r, UIKit.Shadow, new Color(0f, 0f, 0f, 0.6f), "Shade").rectTransform.Fill(-30f, -20f, -30f, -20f);
        RectTransform trough = UIKit.RoundedImg(r, new Color(0.02f, 0.02f, 0.07f, 0.8f), 12f, "Trough").rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(58f, 0f), new Vector2(470f, 26f));
        fill = UIKit.RoundedImg(trough, new Color(1f, 0.38f, 0.52f), 10f, "Life").rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(3f, 0f), new Vector2(0f, 20f));
        UIKit.Img(trough, UIKit.Outline, new Color(0.85f, 0.9f, 1f, 0.85f), "Frame").rectTransform.Fill(-3f, -3f, -3f, -3f);
        heart = UIKit.Rect(r, "Heart").Place(new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(64f, 64f));
        UIKit.Img(heart, IconRenderer.Custom("lovers heart", h => ModelKit.MeshPart(h, LoversArms.Heart(), Vector3.zero, Vector3.one * 0.85f, Mats.Emissive(new Color(1f, 0.36f, 0.48f), new Color(0.7f, 0.1f, 0.22f), 0.6f)), LoversKit.Rose, true), Color.white, "Picture").rectTransform.Fill();
        number = UIKit.Label(r, "", 34f, Color.white, TMPro.TextAlignmentOptions.Left);
        number.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(0f, 0f), new Vector2(80f, 44f));
        wanted = 1f;
    }

    public void Fill() { since = Time.unscaledTime; }
    public void Close() { wanted = 0f; }

    void Update() {
        all.alpha = Mathf.MoveTowards(all.alpha, wanted, Time.unscaledDeltaTime * 1.6f);
        float k = since < 0f ? 0f : Mathf.Clamp01((Time.unscaledTime - since) / 9f);
        now = Mathf.Lerp(from, to, k);
        fill.sizeDelta = new Vector2(464f * Mathf.Clamp01(now / max), 20f);
        number.text = Mathf.RoundToInt(now).ToString();
        heart.localScale = Vector3.one * (1f + 0.16f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * Mathf.PI / 0.6f)), 6f));
    }
}
