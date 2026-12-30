using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// The last light. There is nothing left to eat but the sun (or the moon), so he takes it out of the sky. In the dark: "I am
// still hungry." Then his chain breaks, link by link, on the hits of the song; then teeth come into the picture from above and below:
// we are in his mouth. On the drop it shuts, and when it opens again, out there
// lies the other place (HollowPlace) and what he really is (TitanBody). The rival has to live through forty-five seconds of him
// (HollowFight, HollowPowers). Falls he, his fortress falls; if he lives, he is spat out and the battle goes on without a sky.
// Everything is timed by the song (DevourerSong). BattleManager plays it before it looks who has fallen.
public class HollowFinale : MonoBehaviour {
    const float Moon = 4.25f, Links = 15.4f;
    static readonly Vector3 Hill = new Vector3(-600f, 0f, 0f), Dark = new Vector3(-600f, -200f, 0f);
    static readonly Vector3 CamAt = new Vector3(0f, 4.7f, -18.6f);
    Vector3 CamLook => new Vector3(0f, master.IsHuman ? 4.6f : 5.1f, 0f);              // room for his buttons below the ground

    Fortress master, victim;
    DevourerSong song;
    CathedralLight lighting;
    CathedralCamera cam;
    CathedralHud hud;
    HollowHud play;
    HollowPlace place;
    HollowFight fight;
    HollowPowers powers;
    Transform stage;
    Eclipse eclipse;
    Maw maw;
    bool skipped;
    readonly List<GameObject> skies = new List<GameObject>();

    public static bool Awaits(Fortress f) {
        if (f == null || f.HeroClass != HeroClass.Devourer || f.defeated || !f.CommanderAlive) return false;
        DevourerHunger h = DevourerHunger.Of(f);
        return h != null && h.Finished && !h.played && EmpressKit.NearestEnemy(f) != null;
    }

    public static IEnumerator Play(Fortress f) {
        HollowFinale c = new GameObject("[The last light]").AddComponent<HollowFinale>();
        c.master = f;
        c.victim = EmpressKit.NearestEnemy(f).fortress;
        DevourerHunger.Of(f).Rest();
        yield return c.Scene();
        Destroy(c.gameObject);
    }

    bool At(float when) { return song.Last < when && song.T >= when; }
    static bool Skip() { return Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame); }
    static CathedralLight.Mood Mood(Vector3 fog, Vector3 up, Vector3 down, Vector3 key, Vector3 dir, float exposure, float saturation, float contrast, float bloom, float vignette) { return CathedralLight.M(fog, 0f, up, down, key, dir, exposure, saturation, contrast, bloom, vignette); }

    static readonly CathedralLight.Mood Last = Mood(new Vector3(0.002f, 0.002f, 0.005f), new Vector3(0.02f, 0.022f, 0.035f), Vector3.zero, new Vector3(0.10f, 0.09f, 0.07f), new Vector3(0.2f, 0.4f, 0.9f), 0.1f, 0f, 16f, 1.0f, 0.42f);
    static readonly CathedralLight.Mood Golden = Mood(new Vector3(0.004f, 0.006f, 0.02f), new Vector3(0.10f, 0.11f, 0.2f), new Vector3(0.05f, 0.04f, 0.03f), new Vector3(0.95f, 0.72f, 0.42f), new Vector3(-0.35f, 0.6f, -0.7f), 0.12f, 10f, 16f, 0.95f, 0.36f);
    static readonly CathedralLight.Mood Breath = Mood(new Vector3(0.003f, 0.004f, 0.016f), new Vector3(0.08f, 0.1f, 0.2f), new Vector3(0.02f, 0.02f, 0.04f), new Vector3(0.5f, 0.6f, 1f), new Vector3(-0.35f, 0.7f, -0.6f), 0f, -42f, 18f, 1.1f, 0.48f);
    static readonly CathedralLight.Mood Bloody = Mood(new Vector3(0.02f, 0.003f, 0.004f), new Vector3(0.14f, 0.08f, 0.1f), new Vector3(0.09f, 0.03f, 0.015f), new Vector3(1.1f, 0.5f, 0.32f), new Vector3(-0.35f, 0.6f, -0.7f), 0.12f, 16f, 22f, 0.95f, 0.42f);

    IEnumerator Scene() {
        float speed = TimeFX.Speed;
        TimeFX.Speed = 1f;
        yield return new WaitForSecondsRealtime(0.5f);
        BattleHUD.Cinematic = true;
        hud = CathedralHud.Open();
        hud.Bars(true);
        skipped = GameSession.AutoPlay && speed > 1.2f;                      // two bots in a hurry: straight to the fight
        song = DevourerSong.Create();
        song.Play();
        stage = new GameObject("[Endless water]").transform;
        stage.position = CathedralKit.Origin;
        StartCoroutine(Raise());

        // ---------------------------------------------------------------- in the arena: he looks up
        DevourerBody body = master.commander.GetComponentInChildren<DevourerBody>();
        Vector3 he = master.commander.transform.position;
        if (BattleCamera.I != null) BattleCamera.I.Shot(new Vector2(he.x, he.y + 0.9f), 8f, 2.6f);
        while (song.T < Moon) {
            if (At(1.2f)) hud.Skippable(true);
            if (body != null && !body.Risen) body.rig.head.localRotation = Quaternion.Euler(24f * Mathf.SmoothStep(0f, 1f, (song.T - 1f) / 1.8f), -12f, 0f);
            if (At(2.2f)) DevourerSounds.Play(DevourerSounds.Howl, null, 0.35f, 0.8f);
            if (At(3.5f)) hud.Black(1f, 1.6f);
            yield return null;
            if ((skipped || Skip()) && fight != null) { skipped = true; break; }
        }
        while (fight == null) yield return null;                             // still building on a slow machine

        if (VoidRealm.I != null) VoidRealm.I.Suspend(true);
        foreach (SkyAnchor s in FindObjectsByType<SkyAnchor>()) { s.gameObject.SetActive(false); skies.Add(s.gameObject); }      // it follows the camera everywhere
        lighting = CathedralLight.Open(song);
        lighting.Dark();
        cam = CathedralCamera.Open(song);
        fight.lighting = lighting;
        fight.cam = cam;
        fight.hud = hud;
        if (!skipped) yield return Eat();
        if (!skipped) yield return Break();
        yield return Other();
        yield return Fighting();
        yield return End();
        TimeFX.Speed = speed;
    }

    // Builds it all while he looks up, a piece a frame.
    IEnumerator Raise() {
        foreach (AudioClip _ in DevourerSounds.Scene()) yield return null;
        DevourerKit.Load();
        GreatHand.Load();
        yield return null;
        Maw.Load();
        yield return null;
        eclipse = Eclipse.Build(stage, Hill, Dark, master, ArenaBuilder.IsNight);
        yield return null;
        HollowPlace p = HollowPlace.Build(stage, song);
        p.gameObject.SetActive(false);
        place = p;
        yield return null;
        HollowFight f = HollowFight.Create(stage, song, p, master, victim);
        f.gameObject.SetActive(false);
        fight = f;
    }

    // ------------------------------------------------------------------ the light
    static readonly float[] Fingers = { 8.64f, 9.14f, 9.64f, 10.33f };
    const float Closer = 8.14f, Away = 10.76f, Face = 11.45f, Opens = 11.92f, Snaps0 = 12.74f;

    // A hand comes up behind the light, as large as it is. On every hit a finger shuts over it, until there is only what leaks
    // out between them; then it is torn out of the sky. He opens the fist before his mouth, and swallows.
    IEnumerator Eat() {
        eclipse.gameObject.SetActive(true);
        lighting.Set(Last);
        hud.Black(0f, 1.5f);
        cam.Cut(Hill + new Vector3(0.5f, 0.75f, -9.5f), Hill + new Vector3(0f, 4.6f, 20f), 52f);
        cam.Glide(Hill + new Vector3(0.1f, 0.9f, -8.4f), Hill + new Vector3(0f, 4.4f, 20f), 50f, 2.2f);
        while (song.T < DevourerSong.First && !skipped) {
            float t = song.T;
            if (t < Face) {
                eclipse.Arm(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5.8f, 6.9f, t)));
                eclipse.Rise(Mathf.InverseLerp(6.2f, 8.3f, t), t);
                for (int i = 0; i < 4; i++) eclipse.Shut(i, Mathf.InverseLerp(Fingers[i] - 0.12f, Fingers[i] + 0.06f, t));
                eclipse.Tear(Mathf.InverseLerp(Away, Face - 0.05f, t));
            }
            if (At(6.2f)) { DevourerSounds.Play(DevourerSounds.Pull, null, 0.9f, 0.8f); cam.Glide(Hill + new Vector3(0.1f, 0.5f, -9f), Hill + new Vector3(0f, 9.6f, 20f), 62f, 1.9f); }
            if (t > 6.3f && t < 8.3f) cam.Shake(song.Dt * 0.9f);
            if (At(Closer)) { cam.Cut(Hill + new Vector3(2f, 0.3f, -4.3f), Hill + new Vector3(-0.5f, 7.4f, 20f), 64f); cam.Glide(Hill + new Vector3(1.6f, 0.3f, -3.6f), Hill + new Vector3(-0.3f, 7.8f, 20f), 59f, 2.6f); }
            for (int i = 0; i < Fingers.Length; i++)
                if (At(Fingers[i])) {
                    eclipse.Sparks(i);
                    DevourerSounds.Play(DevourerSounds.Slam, null, 0.7f + 0.1f * i, 0.8f - 0.06f * i);
                    DevourerSounds.Play(DevourerSounds.Snap, null, 0.5f, 0.5f);
                    cam.Shake(0.4f + 0.12f * i);
                    cam.Roll(i % 2 == 0 ? 1.6f : -1.6f);
                    lighting.warp = Mathf.Max(lighting.warp, 0.3f + 0.1f * i);
                }
            if (At(Away)) {
                DevourerSounds.Play(DevourerSounds.Roar, null, 0.5f, 0.8f);
                DevourerSounds.Play(DevourerSounds.Pull, null, 0.8f, 1.8f);
                cam.Glide(Hill + new Vector3(1.5f, 0.35f, -3.6f), Hill + new Vector3(-0.2f, 1.6f, 20f), 56f, 0.6f);
                cam.Shake(0.6f);
            }
            if (At(Face)) {
                eclipse.Front();
                cam.Cut(Hill + new Vector3(0.03f, 0.95f, -2f), Hill + new Vector3(0.03f, 0.9f, 0f), 36f);
                cam.Glide(Hill + new Vector3(0.01f, 0.98f, -1.5f), Hill + new Vector3(0.01f, 0.96f, 0f), 33f, 1.4f);
            }
            if (t >= Face) eclipse.Feed(Mathf.InverseLerp(Face - 0.15f, Opens - 0.1f, t), Mathf.InverseLerp(Opens - 0.04f, Opens + 0.2f, t), Mathf.InverseLerp(12.28f, Snaps0 - 0.04f, t), Mathf.InverseLerp(Snaps0 - 0.04f, Snaps0 + 0.05f, t), Mathf.InverseLerp(12.88f, DevourerSong.First - 0.04f, t));
            if (At(Opens)) DevourerSounds.Play(DevourerSounds.Chime, null, 0.9f, 0.7f);
            if (At(12.1f)) DevourerSounds.Play(DevourerSounds.Howl, null, 0.35f, 1.5f);
            if (At(Snaps0)) { DevourerSounds.Play(DevourerSounds.Snap, null, 1f, 0.55f); cam.Shake(0.55f); lighting.warp = Mathf.Max(lighting.warp, 0.6f); }
            if (At(12.9f)) DevourerSounds.Play(DevourerSounds.Gulp, null, 1f, 0.7f);
            yield return null;
            if (Skip()) skipped = true;
        }
    }

    // ------------------------------------------------------------------ the dark, the words, the chain
    static readonly float[] Snaps = { 15.65f, 16.91f, 17.57f, 18.48f, 18.97f };
    static readonly float[] Nearer = { 19.62f, 19.95f, 20.2f, 20.4f };     // the teeth come in, hit by hit
    const float Reveal = 0.16f;                                          // he keeps it shut for this long

    IEnumerator Break() {
        DevourerSounds.Play(DevourerSounds.Slam, null, 1f, 0.6f);
        lighting.Impact(0.09f);
        yield return new WaitForSecondsRealtime(0.09f);
        hud.Black(1f, 90f);
        eclipse.Gone();
        yield return Warm();
        cam.Cut(Dark + new Vector3(0f, 0.3f, -7.2f), Dark, 40f);
        while (song.T < DevourerSong.Drop && !skipped) {
            float t = song.T;
            if (At(13.95f)) hud.Quote("\"I am still hungry.\"");
            if (At(Links)) { hud.Black(0f, 2f); cam.Glide(Dark + new Vector3(0f, 0.1f, -5.6f), Dark, 40f, 4f); }
            if (At(17.3f)) hud.Quote(null);
            for (int i = 0; i < Snaps.Length; i++)
                if (At(Snaps[i])) {
                    eclipse.Snap(i, i == Snaps.Length - 1);
                    DevourerSounds.Play(DevourerSounds.Break, null, 1f, 1f - 0.08f * i);
                    cam.Shake(0.45f + 0.1f * i);
                    cam.Roll(i % 2 == 0 ? 2.5f : -2.5f);
                    lighting.warp = Mathf.Max(lighting.warp, 0.4f + 0.1f * i);
                    lighting.Impact(0.035f);
                }
            if (At(19.3f)) { hud.Bars(false); hud.Skippable(false); maw = Maw.Open(); maw.breath = 0.5f; DevourerSounds.Play(DevourerSounds.Howl, null, 0.7f, 0.5f); }
            if (maw != null) {
                for (int i = 0; i < Nearer.Length; i++)
                    if (At(Nearer[i])) {
                        maw.open = 0.84f - 0.11f * i;
                        maw.breath = 1f + i;
                        maw.Pulse(0.4f + 0.12f * i);
                        DevourerSounds.Play(DevourerSounds.Slam, null, 0.3f + 0.1f * i, 0.6f);
                        cam.Shake(0.12f + 0.05f * i);
                    }
                if (At(20.57f)) { maw.open = 0.92f; maw.Pulse(1f); DevourerSounds.Play(DevourerSounds.Pull, null, 0.9f, 3.2f); }      // he draws breath
                if (At(DevourerSong.Drop - 0.05f)) { maw.Snap(); DevourerSounds.Play(DevourerSounds.Snap, null, 1f, 0.45f); }
            }
            yield return null;
            if (Skip()) skipped = true;
        }
    }

    // Behind the black the other place is drawn once, so that nothing has to be loaded on the drop.
    IEnumerator Warm() {
        cam.Cut(CamAt, CamLook, 46f);
        place.gameObject.SetActive(true);
        fight.gameObject.SetActive(true);
        HollowFx.Pillar(new Vector3(0f, 0f, 30f), 3f, 30f, 0.1f, DevourerKit.GoldHdr);
        for (int i = 0; i < 4; i++) yield return null;
        place.gameObject.SetActive(false);
        fight.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ the other place
    IEnumerator Other() {
        if (song.T < DevourerSong.Drop - 0.4f) song.Seek(DevourerSong.Drop - 0.4f);
        hud.Skippable(false);
        hud.Quote(null);
        eclipse.gameObject.SetActive(false);
        place.gameObject.SetActive(true);
        place.light = 0f;
        place.Sink(-17f);
        place.lean = new Vector3(0f, -17f, 0f);
        place.leanSpeed = 0.01f;
        fight.gameObject.SetActive(true);
        fight.prey.s.y = 40f;
        fight.prey.Pose(0f, true);
        lighting.Set(Golden);
        cam.Cut(new Vector3(-2.5f, -0.9f, -15.5f), new Vector3(0.5f, 8.6f, 13f), 66f);
        if (maw == null) hud.Black(1f, 90f);
        while (song.T < DevourerSong.Drop) yield return null;
        if (maw != null) {                                                   // shut
            DevourerSounds.Play(DevourerSounds.Slam, null, 1f, 0.55f);
            DevourerSounds.Play(DevourerSounds.Break, null, 0.8f, 0.6f);
            lighting.Impact(0.07f);
            lighting.warp = 1f;
            cam.Shake(1f);
            while (song.T < DevourerSong.Drop + Reveal) yield return null;
        }

        hud.Black(0f, 90f);
        if (maw != null) maw.Rip();
        TitanBody b = place.titan;
        b.gape = 1.2f;
        fight.Explode(1f);
        hud.Title("THE DEVOURER", "what the hunger was");
        for (int i = 0; i < 4; i++) { float s = i % 2 == 0 ? -1f : 1f; fight.Hand(i, new Vector3(s * (i < 2 ? 15f : 12f), i < 2 ? 9f : 20f, 8f), 2.6f); }
        place.leanSpeed = 3.4f;
        place.lean = Vector3.zero;
        song.Hit += fight.OnHit;
        bool down = false;
        while (song.T < HollowFight.Control) {
            float t = song.T, k = t - DevourerSong.Drop;
            place.light = Mathf.MoveTowards(place.light, 1f, song.Dt * 2.2f);
            b.pitch = -14f + 22f * k;
            if (Random.value < song.Dt * 60f) FxLayers.Droplet.Emit(CathedralKit.Origin + new Vector3(Random.Range(-9f, 9f), HollowPlace.WaterY, 10f), new Vector3(Random.Range(-5f, 5f), Random.Range(8f, 20f), 0f), Random.Range(0.2f, 0.6f), 1.2f, new Color(1f, 0.85f, 0.6f));
            if (At(DevourerSong.Drop + 0.6f)) cam.Glide(CamAt, CamLook, 46f, 0.85f);
            float f = Mathf.InverseLerp(DevourerSong.Drop + 0.55f, DevourerSong.Drop + 1.2f, t);          // the rival falls into the picture
            fight.prey.s.y = f <= 0f ? 40f : Mathf.Lerp(17f, 0f, f * f);
            fight.prey.spin = 420f * (1f - f);
            if (f >= 1f && !down) { down = true; fight.prey.spin = 0f; fight.Burst(new Vector3(fight.prey.s.x, 0.1f, -0.4f), 1.4f); place.Ring(fight.prey.Local, 1.2f); DevourerSounds.Play(DevourerSounds.Slam, null, 0.6f, 1.3f); fight.Landed(); }
            fight.prey.Pose(song.Dt, f < 1f);
            yield return null;
        }
        for (int i = 0; i < 4; i++) fight.Free(i);
        fight.prey.s.y = 0f;
        fight.prey.s.grounded = true;
        hud.Bars(false);
        powers = HollowPowers.Create(fight);
        play = HollowHud.Open(fight, powers);
        Debug.Log("[Siege] the fight with the Devourer begins at " + song.T.ToString("0.000") + " s of the song");
    }

    IEnumerator Fighting() {
        float started = song.T;
        cam.beatPunch = 1f;
        cam.follow = () => new Vector3(fight.prey.s.x * 0.16f, Mathf.Clamp(fight.prey.s.y, 0f, 5f) * 0.12f, 0f);
        BattleHUD.Fighting = true;
        while (song.T < DevourerSong.End && !fight.over) {
            float t = song.T, k = Mathf.InverseLerp(DevourerSong.Drop, DevourerSong.End, t);
            place.fury = Mathf.MoveTowards(place.fury, t > DevourerSong.Second ? 1f : 0.25f * Mathf.InverseLerp(30f, DevourerSong.Hush, t), song.Dt * (t > DevourerSong.Second ? 2.5f : 0.3f));
            if (At(DevourerSong.Hush)) {                                     // it holds its breath: he draws everything in
                lighting.Set(Breath, 0.4f);
                cam.beatPunch = 0f;
                cam.Glide(new Vector3(0f, 3.2f, -14.5f), new Vector3(0f, 5.6f, 0f), 46f, 1.5f);
                DevourerSounds.Play(DevourerSounds.Pull, null, 1f);
                place.titan.pull = 1f;
                place.Pull(26);
            }
            if (t > DevourerSong.Hush && t < DevourerSong.Second) {
                place.hunger = 1f;
                place.light = Mathf.MoveTowards(place.light, 0.15f, song.Dt * 1.4f);
                place.titan.pull = 1f;
                Vector3 hole = place.titan.hole.position;
                for (int i = 0; i < 3; i++) { Vector3 from = CathedralKit.Origin + new Vector3(Random.Range(-16f, 16f), Random.Range(-2f, 13f), Random.Range(-4f, 12f)); FxLayers.Ray.Emit(from, (hole - from) * 1.7f, Random.Range(0.1f, 0.22f), 0.55f, DevourerKit.Spark * 0.7f); }
            }
            if (At(DevourerSong.Second)) {
                place.fury = 0.6f;
                place.light = 1.5f;
                lighting.Set(Bloody, 0.25f);
                cam.beatPunch = 1.5f;
                cam.Glide(CamAt + new Vector3(0f, 0.2f, -0.5f), CamLook + Vector3.up * 0.3f, 47f, 0.4f);
                fight.Explode(1.3f);
                hud.Title("STARVING", "");
            }
            if (t < DevourerSong.Hush || t > DevourerSong.Second) place.light = Mathf.Lerp(place.light, 1f + 0.35f * song.Low, 1f - Mathf.Exp(-3f * song.Dt));
            // his figure stays readable: a light from the front, the halo behind him
            float flick = 0.9f + 0.25f * song.Kick;
            Vector3 gold = Vector3.Lerp(new Vector3(1.5f, 0.95f, 0.42f), new Vector3(1.9f, 0.45f, 0.2f), place.fury) * flick;
            lighting.Lamp(0, fight.prey.World + new Vector3(0.5f, 5f, -4.5f), 12f, new Vector3(0.95f, 0.9f, 0.95f));
            lighting.Lamp(1, fight.prey.World + new Vector3(0f, 4f, 7f), 14f, gold);
            yield return null;
        }
        BattleHUD.Fighting = false;
        Debug.Log("[Siege] the Devourer is done at " + song.T.ToString("0.00") + " s: " + fight.Hits + " hits, " + fight.Taken.ToString("0") + " damage, " + (HollowPowers.Bites - powers.BitesLeft) + " pieces of ground eaten, the rival " + (victim.CommanderAlive ? "made it" : fight.devoured ? "was swallowed" : "fell") + ", lasted " + (song.T - started).ToString("0.0") + " s");
        fight.over = true;
        song.Hit -= fight.OnHit;
        play.Close();
        fight.Clear();
    }

    // ------------------------------------------------------------------ the last hit
    IEnumerator End() {
        bool made = victim.CommanderAlive;
        hud.Bars(true);
        cam.beatPunch = 0f;
        cam.follow = null;
        fight.enabled = false;
        TitanBody b = place.titan;
        HollowPrey p = fight.prey;
        p.held = false;
        Vector3 p0 = p.Local;
        float t = 0f;
        if (made) {                                                          // he bends down to have him after all, and the light he swallowed bursts
            fight.over = false;
            fight.Explode(1.2f);
            fight.over = true;
            place.leanSpeed = 3.2f;
            b.gape = 1.3f;
            while (t < 2.7f) {
                t += song.Dt;
                place.lean = new Vector3(p0.x, 0f, 58f * Mathf.SmoothStep(0f, 1f, t / 1.3f));
                place.light = 1f + t * 1.6f;
                b.flare = 1f + t;
                p.s.y = p0.y + 9.5f * t - 2f * t * t;
                p.s.grounded = false;
                p.spin = -260f * t;
                p.Pose(song.Dt, true);
                cam.Glide(new Vector3(p0.x * 0.5f, 5.5f + t * 1.6f, -16f), new Vector3(p0.x * 0.6f, 6f + t * 2f, 0f), 46f, 0.6f);
                cam.Shake(song.Dt * 3f);
                for (int i = 0; i < 3; i++) FxLayers.Ray.Emit(b.Mouth, new Vector3(Random.Range(-22f, 22f), Random.Range(-6f, 26f), -14f), Random.Range(0.3f, 0.8f), 0.6f, DevourerKit.Spark);
                if (t > 1.5f) lighting.flash = Mathf.Max(lighting.flash, (t - 1.5f) * 1.5f);
                yield return null;
            }
        } else {                                                             // the giant shuts his mouth; the water is still again
            lighting.Set(Breath, 1.2f);
            cam.Glide(new Vector3(0f, 2.4f, -15.5f), new Vector3(0f, 7.6f, 10f), 50f, 2.6f);
            place.leanSpeed = 1.4f;
            place.lean = new Vector3(0f, 0f, 16f);
            b.gape = 0.02f;
            b.yaw = 0f;
            b.pitch = 10f;
            hud.Title("DEVOURED", "");
            DevourerSounds.Play(DevourerSounds.Howl, null, 0.7f, 0.6f);
            while (t < 3.1f) {
                t += song.Dt;
                if (!fight.devoured) {                                       // light out of him, into the hole
                    p.s.y = Mathf.MoveTowards(p.s.y, 0f, song.Dt * 12f);
                    p.s.grounded = true;
                    p.spin = Mathf.MoveTowards(p.spin, -88f, song.Dt * 260f);
                    p.Pose(0f, false);
                    Vector3 from = p.World + Random.insideUnitSphere * 0.6f;
                    FxLayers.Ray.Emit(from, (b.hole.position - from) * 1.1f, 0.14f, 0.9f, DevourerKit.Spark);
                }
                if (t > 1.2f) b.gape = 0.5f * Mathf.Abs(Mathf.Sin((t - 1.2f) * 7f));      // he chews
                yield return null;
            }
        }
        hud.Black(1f, 2.4f);
        yield return new WaitForSecondsRealtime(0.55f);

        // back to the battle: over the endless water, or in the arena, where there is no light in the sky any more
        Destroy(cam.gameObject);
        Destroy(lighting.gameObject);
        Destroy(stage.gameObject);
        if (VoidRealm.I != null) VoidRealm.I.Suspend(false);
        foreach (GameObject s in skies) if (s != null) s.SetActive(true);
        song.level = 0.8f;
        yield return null;
        if (Battleground.Needed(master, victim)) Battleground.Enter<EndlessWater>(song);
        DevourerHunger.Of(master).EatLight();
        if (BattleCamera.I != null) BattleCamera.I.Frame(made ? master.GetBounds() : victim.GetBounds(), 5f, true);
        hud.Black(0f, 1.6f);
        hud.Bars(false);
        BattleHUD.Cinematic = false;
        if (!made) victim.commander.deathCause = fight != null && fight.devoured ? "Swallowed whole" : "Devoured";
        yield return new WaitForSecondsRealtime(1.3f);
    }

    void OnDestroy() {
        BattleHUD.Cinematic = false;
        if (hud != null) Destroy(hud.gameObject);
        if (play != null) Destroy(play.gameObject);
        if (maw != null) Destroy(maw.gameObject);
        if (cam != null) Destroy(cam.gameObject);
        if (lighting != null) Destroy(lighting.gameObject);
        if (stage != null) Destroy(stage.gameObject);
        if (VoidRealm.I != null) VoidRealm.I.Suspend(false);
    }
}

// The scene on the hill: the child, the light behind him, the hand that comes up behind it; his mouth from close by; and,
// elsewhere in the dark, the chain.
public class Eclipse : MonoBehaviour {
    const float Far = 60f, Size = 92f, Great = 12.4f, Small = 0.105f;       // the light's quad; the two hands
    static readonly Vector3 LightAt = new Vector3(0f, 14.5f, Far);
    CommanderRig rig;
    DevourerBody body;
    Transform light;
    GreatHand hand, own;                                  // the one in the sky; his own, before his mouth
    Light lamp;                                           // what the light in his own hand throws on him
    Material lightMat, black, iron, skin, gulpMat;
    readonly List<Transform> leaks = new List<Transform>();
    readonly List<Material> leakMats = new List<Material>();
    Transform gulp;
    float held, glare;
    readonly List<Transform> links = new List<Transform>();
    readonly List<Vector3> speed = new List<Vector3>();
    readonly List<Vector3> turn = new List<Vector3>();
    Transform chain, child;
    float hot;
    bool apart;

    public static Eclipse Build(Transform stage, Vector3 hill, Vector3 dark, Fortress f, bool moon) {
        Eclipse e = EmpressKit.Pivot("Eclipse", stage, hill).gameObject.AddComponent<Eclipse>();
        e.Make(dark - hill, f, moon);
        e.gameObject.SetActive(false);
        return e;
    }

    void Make(Vector3 dark, Fortress f, bool moon) {
        lightMat = DevourerKit.NewMat("Light");
        lightMat.SetFloat("_Moon", moon ? 1f : 0f);
        light = CathedralKit.Quad(transform, "The last light", LightAt, Vector2.one * Size, lightMat).transform;
        black = Mats.Unlit(new Color(0.004f, 0.004f, 0.007f));
        CathedralKit.Plain(ModelKit.MeshPart(transform, WorldMeshes.Dome(40, 8, 1f), new Vector3(0f, -3.4f, 3f), new Vector3(21f, 3.4f, 9f), black, default, "Hill"));
        CathedralKit.Plain(ModelKit.MeshPart(transform, WorldMeshes.Dome(40, 8, 1f), new Vector3(-17f, -7f, 22f), new Vector3(34f, 5.4f, 9f), black, default, "Hill"));
        CathedralKit.Plain(ModelKit.MeshPart(transform, WorldMeshes.Dome(40, 8, 1f), new Vector3(26f, -7f, 25f), new Vector3(32f, 6f, 9f), black, default, "Hill"));
        child = EmpressKit.Pivot("Child", transform, Vector3.zero);
        rig = DevourerLook.Build(f.TeamColor, 1, child);
        rig.runs = true;                                    // his arm goes straight up here, not past the head to throw
        body = rig.GetComponent<DevourerBody>();
        body.Show(0.35f, true);
        ModelKit.SetLayer(child.gameObject, Layers.Effect);
        skin = DevourerKit.NewMat("Titan");
        skin.SetFloat("_Wet", 0f);
        hand = GreatHand.Create(transform, "The hand in the sky", Great, skin);
        for (int i = 0; i < 11; i++) {                      // what gets out between the fingers
            Transform q = DevourerKit.Light(transform, 1, new Color(0.8f, 0.36f, 0.1f), out Material m, "Leak");
            q.localRotation = Quaternion.Euler(0f, 0f, i * 33f + 14f * Mathf.Sin(i * 5f));
            q.localScale = new Vector3(5f + 9f * Mathf.Abs(Mathf.Sin(i * 2.3f)), 40f + 24f * Mathf.Sin(i * 3.7f), 1f);
            m.SetFloat("_K", 0.5f);
            leaks.Add(q);
            leakMats.Add(m);
        }
        own = GreatHand.Create(transform, "His own hand", Small, Mats.Lit(new Color(0.62f, 0.56f, 0.52f), 0.25f), true);
        own.gameObject.SetActive(false);
        lamp = EmpressKit.Pivot("Lamp", transform, Vector3.zero).gameObject.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.color = new Color(1f, 0.7f, 0.38f);
        lamp.range = 2.4f;
        lamp.intensity = 0f;
        gulp = DevourerKit.Light(transform, 6, new Color(1.5f, 0.7f, 0.2f), out gulpMat, "Gulp");
        gulp.gameObject.SetActive(false);

        chain = EmpressKit.Pivot("Chain", transform, dark);
        iron = DevourerKit.NewMat("Slab");
        iron.SetColor("_Tint", new Color(0.4f, 0.36f, 0.36f));
        iron.SetFloat("_Lip", 0f);
        for (int i = 0; i < 9; i++) {
            Transform l = ModelKit.MeshPart(chain, DevourerKit.Link, new Vector3((i - 4) * 1.36f, 0f, 0f), Vector3.one * 2f, iron, new Vector3(i % 2 == 0 ? 8f : 82f, 0f, 90f), "Link").transform;
            CathedralKit.Plain(l.gameObject);
            links.Add(l);
            speed.Add(Vector3.zero);
            turn.Add(Vector3.zero);
        }
    }

    public void Arm(float k) { rig.SetArm(Mathf.Lerp(rig.armRest, 158f, k)); rig.head.localRotation = Quaternion.Euler(16f * k, -12f, 0f); }

    // 0..1: from below the horizon up behind the light, the fingers half bent.
    public void Rise(float k, float t) {
        float e = Mathf.SmoothStep(0f, 1f, k);
        Quaternion turn = Quaternion.Euler(0f, 0f, Mathf.Lerp(-26f, -5f, e) + 1.2f * Mathf.Sin(t * 1.7f)) * Quaternion.Euler(2f * Mathf.Sin(t * 1.3f), 0f, 0f);
        Vector3 at = LightAt + new Vector3(Mathf.Lerp(-26f, 0f, e), Mathf.Lerp(-84f, 0f, e), 0f);
        hand.transform.localRotation = turn;
        hand.transform.localPosition = at - turn * (GreatHand.Grip * Great);
        for (int i = 0; i < 5; i++) hand.curl[i] = Mathf.Lerp(0.55f, 0.12f, e) + 0.05f * Mathf.Sin(t * 2.1f + i * 0.9f);       // they spread as they come
        held = 0f;
    }

    // Finger i shuts over the light (the thumb with the last).
    public void Shut(int i, float k) {
        if (k > 0f) {
            float e = Mathf.Lerp(hand.curl[i], 1f, 1f - (1f - k) * (1f - k)) + 0.07f * Mathf.Sin(k * Mathf.PI);
            hand.curl[i] = e;
            if (i == 3) hand.curl[4] = e;
        }
        held += 0.25f * k;
        light.localPosition = LightAt;
        light.localScale = Vector3.one * Size * Mathf.Lerp(1f, 0.7f, held);
        hand.Apply();
    }

    // The fist squeezes, and tears the light out of the sky.
    public void Tear(float k) {
        float squeeze = Mathf.Clamp01(k * 4f), down = Mathf.Pow(Mathf.Clamp01((k - 0.2f) / 0.8f), 2f);
        if (k > 0f) {
            hand.All(1f + 0.14f * squeeze);
            hand.Apply();
            Vector3 by = new Vector3(6f * down, -74f * down, 0f);
            hand.transform.localPosition += by;
            light.localPosition = LightAt + by;
            light.localScale = Vector3.one * Size * Mathf.Lerp(0.7f, 0.56f, squeeze);
        }
        glare = held * held * (1f - 0.5f * squeeze);
    }

    public void Sparks(int n) {
        Vector3 at = CathedralKit.Origin + transform.localPosition + LightAt + new Vector3(-10f + 6.5f * n, 6f, -14f);
        for (int i = 0; i < 40; i++) FxLayers.Ember.Emit(at + Random.insideUnitSphere * 3f, new Vector3(Random.Range(-13f, 13f), Random.Range(-6f, 15f), -8f), Random.Range(0.5f, 1.4f), Random.Range(0.6f, 1.5f), DevourerKit.Spark);
    }

    // From here on: his mouth, from in front.
    public void Front() {
        hand.gameObject.SetActive(false);
        rig.armPivot.gameObject.SetActive(false);           // this arm now comes into the picture from the side, with fingers that open
        own.gameObject.SetActive(true);
        gulp.gameObject.SetActive(true);
        body.jut = 0.04f;
        held = 1f;
        glare = 0f;
    }

    // Each 0..1, one after the other: the fist comes up before his mouth; it opens; the light goes in between his teeth; they shut;
    // it goes down his throat.
    public void Feed(float come, float open, float into, float shut, float down) {
        float c = Mathf.SmoothStep(0f, 1f, come), n = into * into * (3f - 2f * into);
        rig.head.localRotation = Quaternion.Euler(Mathf.Lerp(4f, -5f, n) + 5f * shut * (1f - down), 15f, 0f);           // straight at us
        body.gape = shut > 0f ? 0f : 1.7f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(open * 0.5f + into * 1.4f));
        Vector3 mouth = transform.InverseTransformPoint(body.Mouth);
        Vector3 low = mouth + new Vector3(0.34f, -0.62f, -0.3f), hold = mouth + new Vector3(0.03f, -0.235f, -0.34f), lips = mouth + new Vector3(0.01f, -0.03f, -0.15f), inside = mouth + new Vector3(0f, 0f, -0.02f);
        Vector3 ball = Vector3.Lerp(low, hold, c);
        ball = into < 0.6f ? Vector3.Lerp(ball, lips, Mathf.SmoothStep(0f, 1f, into / 0.6f)) : Vector3.Lerp(lips, inside, (into - 0.6f) / 0.4f);
        light.localPosition = ball;
        light.localScale = Vector3.one * Mathf.Lerp(Mathf.Lerp(0.44f, 0.62f, open), 0.5f, n) * Mathf.Lerp(1f, 0.001f, Mathf.Clamp01((shut - 0.6f) * 2.5f));
        held = Mathf.Lerp(1f, 0.35f, open);
        // his hand: palm up, the fingers across the picture; it pushes, and lets go
        Vector3 carried = Vector3.Lerp(ball, lips, Mathf.Clamp01((into - 0.6f) / 0.4f)), drop = new Vector3(0.4f, -0.85f, 0f) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((into - 0.75f) * 2f + shut));
        Quaternion turn = Quaternion.Euler(0f, 0f, -24f + 12f * n) * Quaternion.LookRotation(Vector3.down, Vector3.left);
        own.transform.localRotation = turn;
        own.transform.localPosition = carried + drop - turn * Vector3.Scale(GreatHand.Grip * Small, new Vector3(-1f, 1f, 1f));
        for (int i = 0; i < 5; i++) own.curl[i] = Mathf.Lerp(1.12f, i == 4 ? 0.1f : 0.22f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(open * 1.5f - 0.1f * i)));
        own.Apply();
        // the light on him; then through his teeth, down his neck, into the rags
        float strength = Mathf.Lerp(0.12f, 0.3f, open) * (1f - 0.75f * shut) * (1f - down);
        lamp.transform.localPosition = ball + new Vector3(0f, 0.12f, -0.3f);
        lamp.intensity = strength;
        gulp.localPosition = mouth + new Vector3(0f, -0.02f - 0.5f * down, -0.2f);
        gulp.localScale = new Vector3(0.3f + 0.12f * down, 0.22f + 0.16f * down, 1f);
        gulpMat.SetFloat("_Alpha", shut * Mathf.Clamp01((1f - down) * 2f) * 0.9f);
        float grown = Mathf.Lerp(0.35f, 1f, down);
        body.Show(grown, true);
        child.localScale = Vector3.one * Mathf.Lerp(DevourerBody.Small, DevourerBody.Big, 0.35f + 0.1f * down) / Mathf.Lerp(DevourerBody.Small, DevourerBody.Big, grown);      // he stays in the picture
    }

    public void Gone() { light.gameObject.SetActive(false); child.gameObject.SetActive(false); own.gameObject.SetActive(false); hand.gameObject.SetActive(false); gulp.gameObject.SetActive(false); lamp.enabled = false; glare = 0f; }

    // One link bursts; the last takes all the others with it.
    public void Snap(int n, bool all) {
        int i = new[] { 6, 2, 7, 1, 4 }[n];
        hot = 1.6f;
        Vector3 at = links[i].position;
        for (int k = 0; k < 40; k++) FxLayers.Spark.Emit(at, Random.insideUnitSphere * 11f, Random.Range(0.04f, 0.11f), Random.Range(0.3f, 0.8f), DevourerKit.Spark);
        FxLayers.Flash.Emit(at + Vector3.back * 0.5f, Vector3.zero, 4.5f, 0.14f, DevourerKit.Spark);
        SlashFx.Spawn(at, 3f, 0.4f, DevourerKit.GoldHdr, 5);
        for (int k = 0; k < links.Count; k++) {
            if (!all && k != i) { speed[k] += new Vector3(0f, Random.Range(-0.3f, 0.3f), 0f); continue; }
            speed[k] = all ? (links[k].localPosition.normalized + Random.insideUnitSphere) * 9f + Vector3.back * 3f : Random.insideUnitSphere * 7f + Vector3.back * 3f;
            turn[k] = Random.insideUnitSphere * 620f;
        }
        apart |= all;
    }

    void Update() {
        float dt = TimeFX.Paused ? 0f : Time.unscaledDeltaTime;
        hot = Mathf.MoveTowards(hot, 0.16f, dt * Mathf.Max(0.4f, hot * 2f));
        iron.SetFloat("_Doom", Mathf.Clamp01(hot * 0.35f));
        for (int i = 0; i < links.Count; i++) {
            bool loose = turn[i] != Vector3.zero;
            if (!loose) speed[i] = Vector3.Lerp(speed[i], new Vector3(0f, -links[i].localPosition.y * 14f, 0f), dt * 8f);
            links[i].localPosition += speed[i] * dt * (apart ? 0.8f : 1f);
            if (loose) links[i].Rotate(turn[i] * dt, Space.Self);
        }
        lightMat.SetFloat("_Held", held);
        for (int i = 0; i < leaks.Count; i++) {
            float flick = Mathf.Clamp01(0.65f + 0.5f * Mathf.Sin(Time.unscaledTime * (5f + i) + i * 2.1f));
            leaks[i].gameObject.SetActive(glare > 0.02f);
            leaks[i].localPosition = light.localPosition + leaks[i].localRotation * Vector3.up * (leaks[i].localScale.y * 0.5f + 6.5f) + Vector3.back * 20f;
            leakMats[i].SetFloat("_Alpha", glare * flick * 0.8f);
        }
        if (light.gameObject.activeSelf) HollowLight.Set(CathedralKit.Origin, -9999f, null, 1f, 0f, 0f, 0.9f, 0f, null, light.position, own.gameObject.activeSelf ? 0.42f : 8f);
        else HollowLight.Set(CathedralKit.Origin, -9999f, null, 1f, 0f, 0f, 0.5f + hot, 0f);
    }

    void OnDestroy() { Destroy(lightMat); Destroy(iron); Destroy(skin); Destroy(gulpMat); foreach (Material m in leakMats) Destroy(m); }
}
