using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// The Musician's last concert. All three of his pages are burnt and he still stands: "You can kill me, but you can't kill my
// music." The song begins; the rival who burnt the last page walks up to a cathedral at night, through its doors and up the
// nave, and on the drop the floor gives way behind him and he has to run (CathedralRun) while the Musician plays the organ
// and sends him Pain, Beethoven, Paganini and Bach (CathedralPowers).
// How it ends: the runner falls, and his fortress with him; or he reaches the last bar, gets out through the fire with what is
// left of his health, and the battle goes on (while the song plays to its end).
// Everything is timed by the song (CathedralSong). BattleManager plays it before it looks who has fallen.
public class CathedralFinale : MonoBehaviour {
    const float Outside = 6.2f, Knocks = 13.9f, Doors = 16.75f, Inside = 19f, Hands = 22.35f, Face = 26.2f, Slam = 27.23f, Silence = 30.55f, Ready = 32.15f;

    Fortress master, victim;
    CathedralSong song;
    CathedralLight lighting;
    CathedralCamera cam;
    CathedralHud hud;
    CathedralFront front;
    CathedralNave nave;
    CathedralOrgan organ;
    CathedralRun run;
    CathedralPowers powers;
    Transform stage, walker;
    CommanderRig walkerRig;
    readonly List<Transform> walkerLegs = new List<Transform>();
    float phase, lastStep;
    bool skipped;
    ScreenShatter glass;
    float ringAt;
    readonly List<GameObject> skies = new List<GameObject>();
    readonly List<FireWhirl> whirls = new List<FireWhirl>();

    public static bool Awaits(Fortress f) {
        if (f == null || f.HeroClass != HeroClass.Musician || f.defeated || !f.CommanderAlive) return false;
        MusicBook b = MusicBook.Of(f);
        return b != null && b.Finished && !b.played && Rival(f) != null;
    }

    static Fortress Rival(Fortress f) {
        MusicBook b = MusicBook.Of(f);
        if (b != null && b.LastBy != null && b.LastBy.CommanderAlive && !b.LastBy.defeated) return b.LastBy;
        Commander c = EmpressKit.NearestEnemy(f);
        return c != null ? c.fortress : null;
    }

    public static IEnumerator Play(Fortress f) {
        CathedralFinale c = new GameObject("[Last concert]").AddComponent<CathedralFinale>();
        c.master = f;
        c.victim = Rival(f);
        MusicBook.Of(f).played = true;
        yield return c.Concert();
        Destroy(c.gameObject);
    }

    bool At(float when) { return song.Last < when && song.T >= when; }
    static bool Skip() { return (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)) || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame); }

    IEnumerator Concert() {
        float speed = TimeFX.Speed;
        TimeFX.Speed = 1f;
        yield return new WaitForSecondsRealtime(0.7f);                       // the last page burns
        BattleHUD.Cinematic = true;
        hud = CathedralHud.Open();
        hud.Bars(true);
        skipped = GameSession.AutoPlay && speed > 1.2f;                      // two bots in a hurry: straight to the run
        song = CathedralSong.Create();
        song.Play();
        Vector3 he = master.commander.transform.position;
        if (BattleCamera.I != null) BattleCamera.I.Shot(new Vector2(he.x, he.y + 0.7f), 9f, 2.4f);
        stage = new GameObject("[Cathedral]").transform;
        stage.position = CathedralKit.Origin;
        StartCoroutine(Raise());

        // ---------------------------------------------------------------- in the arena: the words
        while (song.T < Outside) {
            if (At(0.7f)) hud.Quote("\"You can kill me, but you can't kill my music.\"");
            if (At(1.2f)) hud.Skippable(true);
            if (song.T > 1f && Random.value < song.Dt * 24f) Page(he);
            if (At(4.9f)) hud.Black(1f, 1.1f);
            if (At(5.3f)) hud.Quote(null);
            yield return null;
            if ((skipped || Skip()) && song.T > 1.2f && run != null) { skipped = true; break; }
        }
        while (run == null) yield return null;                               // still building on a slow machine

        // ---------------------------------------------------------------- the cathedral
        if (VoidRealm.I != null) VoidRealm.I.Suspend(true);
        foreach (SkyAnchor s in FindObjectsByType<SkyAnchor>()) { s.gameObject.SetActive(false); skies.Add(s.gameObject); }      // it follows the camera everywhere
        lighting = CathedralLight.Open(song);
        cam = CathedralCamera.Open(song);
        run.lighting = lighting;
        run.cam = cam;
        walker = CathedralRunner.Figure(victim, stage, out walkerRig, walkerLegs);
        if (!skipped) yield return Approach();
        if (!skipped) yield return Enter();
        yield return Begin();
        yield return Running();
        yield return Last();

        TimeFX.Speed = speed;
    }

    void Page(Vector3 he) {                                                  // ash and sparks of the burnt music
        FxLayers.Ember.Emit(he + new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.2f, 2.4f), -1f), new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.6f, 2.2f), 0f), Random.Range(0.05f, 0.16f), Random.Range(1f, 2f), new Color(1f, 0.5f, 0.16f));
    }

    // Builds it all while the words are spoken, a piece a frame.
    IEnumerator Raise() {
        float from = Time.realtimeSinceStartup, worst = 0f;
        string slow = "";
        void Done(string what) { float now = Time.realtimeSinceStartup; if (now - from > worst) { worst = now - from; slow = what; } }
        foreach (System.Func<AudioClip> c in new System.Func<AudioClip>[] { () => EmpressSounds.Cut, () => EmpressSounds.Rise, () => EmpressSounds.Shatter, () => EmpressSounds.Heart }) { Done(c().name); yield return null; from = Time.realtimeSinceStartup; }
        Demon.Preload();
        Figures.Load();
        Done("devil");
        yield return null;
        from = Time.realtimeSinceStartup;
        front = CathedralFront.Build(stage, new Vector3(-900f, 0f, 0f));
        front.gameObject.SetActive(false);
        Done("front");
        yield return null;
        from = Time.realtimeSinceStartup;
        nave = CathedralNave.Build(stage, new Vector3(-600f, 0f, 0f));
        nave.gameObject.SetActive(false);
        Done("nave");
        yield return null;
        from = Time.realtimeSinceStartup;
        organ = CathedralOrgan.Build(nave.transform, song);
        organ.transform.localPosition = new Vector3(0f, -1.2f, CathedralNave.Length - 4f);
        organ.transform.localScale = Vector3.one * 0.66f;
        Done("organ");
        yield return null;
        from = Time.realtimeSinceStartup;
        CathedralRun r = CathedralRun.Create(stage, song, null, null, master, victim);
        r.gameObject.SetActive(false);                                      // sleeps until it has its light and its camera
        Done("run");
        run = r;
        while (MusicianSounds.Composing) yield return null;                 // the long pieces are still being computed on the other thread
        from = Time.realtimeSinceStartup;
        foreach (AudioClip c in MusicianSounds.Cathedral()) { Done(c != null ? c.name : "-"); yield return null; from = Time.realtimeSinceStartup; }
        Debug.Log("[Siege] the cathedral stands; the longest step was " + slow + ", " + (worst * 1000f).ToString("0") + " ms");
    }

    // ------------------------------------------------------------------ outside: a fixed picture, his back, the doors
    static readonly Vector3 OutAt = new Vector3(-900f, 0f, 0f), InAt = new Vector3(-600f, 0f, 0f);

    void Walk(Vector3 from, Vector3 to, float k, float pace) {
        Vector3 p = Vector3.Lerp(from, to, k);
        walker.localPosition = p;
        walker.localRotation = Quaternion.LookRotation(new Vector3(to.x - from.x, 0f, to.z - from.z)) * Quaternion.Euler(0f, 198f, 0f);      // the figures look a little aside
        phase += song.Dt * pace;
        CathedralRunner.Stride(walkerRig, walkerLegs, phase, 24f);
        if (Mathf.Floor(phase / Mathf.PI) != lastStep) { lastStep = Mathf.Floor(phase / Mathf.PI); MusicianSounds.Play(MusicianSounds.Step, null, 0.22f); }
    }

    // The piano wakes the windows one by one; lightning takes the spires; the moon turns red; something inside beats against
    // the doors, and on the first chord of the keys it comes out through them.
    static readonly float[] Blows = { 13.9f, 14.4f, 15.17f, 15.82f };

    IEnumerator Approach() {
        front.gameObject.SetActive(true);
        lighting.Set(CathedralLight.Outside);
        cam.Cut(OutAt + new Vector3(-1.1f, 0.75f, -36.5f), OutAt + new Vector3(0.9f, 13.2f, 0f), 64f);
        hud.Black(0f, 1.4f);
        Vector3 from = OutAt + new Vector3(0f, -0.86f, -29.5f), stand = OutAt + new Vector3(0f, -0.86f, -14.5f), door = OutAt + new Vector3(0f, -0.2f, -1f);
        float bolt = 0f, heat = 0f;
        while (song.T < Inside && !skipped) {
            float t = song.T;
            if (t < Doors + 0.75f) Walk(from, stand, Mathf.InverseLerp(Outside - 0.6f, Knocks, t), t < Knocks ? 8.4f : 0f);       // he stops when it starts to knock...
            else Walk(stand, door, Mathf.InverseLerp(Doors + 0.75f, Inside + 0.1f, t), 11f);                                     // ...and goes in all the same
            if (t > Doors && t < Doors + 0.6f) walker.localRotation *= Quaternion.Euler(-16f * Mathf.Sin((t - Doors) / 0.6f * Mathf.PI), 0f, 0f);

            // every note lights something
            foreach (CathedralSong.Beat b in CathedralSong.Beats) {
                if (b.time > song.T) break;
                if (b.time <= song.Last || b.time < Outside + 0.15f || b.time > Knocks - 0.3f) continue;
                if (!front.Wake() && b.time > 11f) front.WakeRose();
                lighting.warp = Mathf.Max(lighting.warp, 0.12f);
                cam.Shake(0.1f);
                CathedralFx.Rings(OutAt + new Vector3(Random.Range(-14f, 14f), Random.Range(8f, 30f), -2.5f), 7f, 1, CathedralFx.Cold, 0.7f);
            }
            if (At(7.43f)) Strike(-13.4f, ref bolt, 0.55f);
            if (At(9.35f)) { Strike(13.4f, ref bolt, 0.8f); front.Scare(); MusicianSounds.Play(MusicianSounds.Bell, null, 0.4f, 0.8f); }
            if (At(11.27f)) { Strike(0f, ref bolt, 0.8f); front.WakeRose(); lighting.Set(CathedralLight.Crimson, 2.6f); }
            if (At(12.47f)) { Strike(-13.4f, ref bolt, 0.9f); Strike(13.4f, ref bolt, 0f); MusicianSounds.Play(MusicianSounds.Bell, null, 0.5f, 0.7f); lighting.Impact(0.06f); }
            front.Blood(Mathf.InverseLerp(11.27f, 13.6f, t));
            if (t > 11.5f) { heat = Mathf.MoveTowards(heat, t > Knocks ? 0.85f : 0.4f, song.Dt * 0.35f); cam.Shake(song.Dt * Mathf.Lerp(0.6f, 2.4f, Mathf.InverseLerp(11.5f, Doors, t))); }
            for (int i = 0; i < Blows.Length; i++)
                if (At(Blows[i])) {
                    float k = 0.55f + 0.2f * i;
                    front.Knock(k);
                    MusicianSounds.Play(MusicianSounds.Crash, null, 0.55f + 0.12f * i, 0.62f);
                    SFX.Play(SoundId.HammerHit, null, 0.7f, 0.5f);
                    cam.Shake(0.45f + 0.15f * i);
                    cam.Roll(i % 2 == 0 ? 2.5f : -2.5f);
                    lighting.Impact(0.045f);
                    lighting.warp = Mathf.Max(lighting.warp, 0.5f);
                    CathedralFx.Rings(OutAt + new Vector3(0f, 5f, -2f), 9f + 5f * i, 2, CathedralFx.Gold, 0.5f);
                    CathedralFx.Ribbon(OutAt + new Vector3(Random.Range(-3f, 3f), 9f, -4f), 80f, 3.2f, CathedralFx.Gold, 0.55f);
                    CathedralFx.Smoke(OutAt + new Vector3(0f, 5f, -2f), 10, 5f, 4f, new Color(0.4f, 0.36f, 0.36f, 0.5f));
                    CathedralFx.Embers(OutAt + new Vector3(0f, 4f, -3f), 16 + 8 * i, new Vector3(4f, 4f, 1f), 7f, 0.22f);
                }
            if (At(Doors)) Break(ref bolt);
            if (t > Doors) {                                                // the storm out of the doorway
                CathedralFx.Embers(OutAt + new Vector3(0f, 4f, -2f), 3, new Vector3(3f, 4f, 1f), 16f, 0.3f);
                if (Random.value < song.Dt * 9f) CathedralFx.Swarm(front.transform, new Vector3(0f, 4f, -1f), new Vector3(0f, 0.3f, -1f), 2, 24f);
                foreach (float b in new[] { 17.01f, 17.37f, 17.67f, 18f, 18.38f }) if (At(b)) { CathedralFx.Rings(OutAt + new Vector3(0f, 6f, -2.5f), 26f, 2, CathedralFx.Gold, 0.6f); cam.Shake(0.3f); lighting.warp = Mathf.Max(lighting.warp, 0.3f); }
            }
            if (At(18.1f)) { cam.Glide(OutAt + new Vector3(-0.4f, 1.6f, -14f), OutAt + new Vector3(0f, 5.2f, 0f), 50f, 1.1f); lighting.flash = 0.3f; }
            if (t > 18.35f) lighting.flash = Mathf.Max(lighting.flash, (t - 18.35f) * 2.6f);      // into the light

            for (int i = 0; i < 30; i++) if (Random.value < song.Dt * 9f) FxLayers.Ray.Emit(CathedralKit.Origin + OutAt + new Vector3(Random.Range(-17f, 19f), Random.Range(-1f, 17f), Random.Range(-33f, -8f)), new Vector3(-2.5f, -13f, 0f) * 0.09f, 0.03f, 0.12f, new Color(0.5f, 0.6f, 0.9f, 0.35f));   // rain
            bolt = Mathf.MoveTowards(bolt, 0f, song.Dt * Mathf.Max(1.5f, bolt * 4f));
            lighting.heat = heat;
            for (int i = 0; i < 6; i++) { int row = i / 2, side = i % 2 == 0 ? -1 : 1; lighting.Lamp(i, CathedralKit.Origin + OutAt + new Vector3(side * 3.7f, 2.3f, -9f - row * 8.5f), 9f, new Vector3(1.5f, 0.75f, 0.28f) * (0.85f + 0.15f * Mathf.Sin(t * 11f + i * 2f))); }
            float fire = front.Broken ? 1f + 0.3f * Mathf.PerlinNoise(t * 9f, 0.3f) : 0f;
            lighting.Lamp(6, CathedralKit.Origin + OutAt + new Vector3(0f, 4.6f, -5.5f), 34f, new Vector3(5f, 1.9f, 0.5f) * fire);
            lighting.Lamp(7, CathedralKit.Origin + OutAt + new Vector3(0f, 34f, -17f), 62f, new Vector3(1.6f, 2f, 3.6f) * bolt * 2.4f + new Vector3(0.12f, 0.17f, 0.4f));
            yield return null;
            if (Skip()) skipped = true;
        }
        front.gameObject.SetActive(false);
    }

    // Lightning into a spire (x) or the gable.
    void Strike(float x, ref float bolt, float volume) {
        Vector3 to = OutAt + new Vector3(x, x == 0f ? 41f : 62f, x == 0f ? 1f : 4f);
        CathedralFx.Thunder(to + new Vector3(Random.Range(-20f, 20f), 60f, 6f), to, 1.5f, volume);
        CathedralFx.Blast(to, 2.2f, 0f);
        bolt = 1f;
        lighting.flash = Mathf.Max(lighting.flash, 0.16f);
        lighting.warp = Mathf.Max(lighting.warp, 0.3f);
        cam.Shake(0.5f);
    }

    void Break(ref float bolt) {
        front.BlowDoors();
        Vector3 at = OutAt + new Vector3(0f, 4.5f, -1.5f);
        MusicianSounds.Play(MusicianSounds.Crash, null, 1f, 0.8f);
        EmpressSounds.Play(EmpressSounds.Rise, null, 0.8f, 1.0001f);
        EmpressSounds.Play(EmpressSounds.Shatter, null, 0.7f);
        lighting.Impact(0.14f);
        lighting.flash = 0.7f;
        lighting.warp = 1f;
        lighting.Set(CathedralLight.Inferno, 0.5f);
        cam.Shake(1f);
        cam.Roll(5f);
        for (int i = 0; i < 4; i++) CathedralFx.Blast(at + new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(-2f, 3f), -1f - i * 1.5f), 2.5f + 0.8f * i, i == 0 ? 1f : 0f);
        CathedralFx.Rings(at, 40f, 4, CathedralFx.Gold, 0.9f);
        CathedralFx.Rings(OutAt + new Vector3(0f, -0.7f, -8f), 26f, 3, CathedralFx.White, 0.8f, new Vector3(84f, 0f, 0f));
        for (int i = 0; i < 3; i++) Runner.DelayRealtime(0.1f * i, () => CathedralFx.Ribbon(at + new Vector3(Random.Range(-4f, 4f), Random.Range(2f, 14f), -4f), 95f, 4f, CathedralFx.Gold, 0.6f, 1f));
        CathedralFx.Embers(at, 130, new Vector3(5f, 5f, 3f), 20f, 0.34f);
        Strike(-13.4f, ref bolt, 0f);
        Strike(13.4f, ref bolt, 0f);
    }

    // ------------------------------------------------------------------ inside: his back again, candles, the giant, the doors
    // He comes in through the fire. With every hit another pair of columns of flame shoots up ahead of him; the giant at the
    // organ; fire shuts the doorway; then the pictures change on every beat until the music stops dead.
    IEnumerator Enter() {
        nave.gameObject.SetActive(true);
        lighting.Set(CathedralLight.Nave);
        lighting.Dark();
        lighting.heat = 0.1f;
        lighting.flash = 0.8f;
        cam.Cut(InAt + new Vector3(1.1f, 1.5f, 0.4f), InAt + new Vector3(-0.3f, 7.8f, 34f), 66f);
        cam.Glide(InAt + new Vector3(0.9f, 3f, 2.6f), InAt + new Vector3(-0.2f, 9f, 34f), 60f, 3.2f);
        hud.Black(0f, 90f);
        float lit = 4f, nextStrike = 0f, far = CathedralNave.Length;
        int shot = 0;
        Vector3 from = InAt + new Vector3(0f, 0f, 4.2f), to = InAt + new Vector3(0f, 0f, 46f);
        while (song.T < Ready && !skipped) {
            float t = song.T;
            Walk(from, to, Mathf.Min(Mathf.InverseLerp(Inside - 0.2f, 31f, t), 0.93f), t < 30.2f ? 7.6f : 0f);
            float z = walker.localPosition.z;
            if (t < Silence) {
                lit = Mathf.Max(lit, z + 5f + 40f * Mathf.InverseLerp(Inside, Hands, t));
                nave.LightTo(lit);
                if (song.Kick > 0.12f && t > nextStrike || t > nextStrike + 0.42f) {
                    nextStrike = t + 0.36f;
                    float at = nave.Strike();
                    if (at > 0f) {
                        for (int k = -1; k <= 1; k += 2) CathedralFx.Embers(InAt + new Vector3(k * 5.9f, 1f, at), 14, new Vector3(1f, 1f, 1f), 11f, 0.3f);
                        CathedralFx.Rings(InAt + new Vector3(0f, 8f, at), 13f, 2, CathedralFx.Gold, 0.55f);
                        MusicianSounds.Play(MusicianSounds.Jet, null, 0.6f, 0.8f);
                        MusicianSounds.Play(MusicianSounds.Crumble, null, 0.35f, 0.7f);
                        cam.Shake(0.34f);
                        lighting.warp = Mathf.Max(lighting.warp, 0.28f);
                        lighting.flash = Mathf.Max(lighting.flash, 0.1f);
                    } else if (t > Hands) { nave.Flare(); CathedralFx.Rings(organ.Heart, 22f, 2, t > Slam ? CathedralFx.Gold : CathedralFx.Cold, 0.6f); cam.Shake(0.2f); }
                }
                organ.burn = Mathf.MoveTowards(organ.burn, t > Slam ? 0.5f : 0f, song.Dt * 0.6f);
            }
            float glow = t < Silence ? 1f : 0f, near = Mathf.Max(8f, z);
            for (int i = 0; i < 4; i++) lighting.Lamp(i, CathedralKit.Origin + InAt + new Vector3(i % 2 == 0 ? -4.5f : 4.5f, 4f, near - 2f + (i / 2) * 18f), 19f, new Vector3(2.4f, 0.95f, 0.25f) * glow * (0.85f + 0.2f * Mathf.PerlinNoise(t * 8f, i)));
            lighting.Lamp(4, CathedralKit.Origin + InAt + new Vector3(0f, 15f, far - 13f), 38f, new Vector3(1.1f, 1.3f, 2.6f) * (0.5f + 1.2f * song.Mid + song.Kick) * glow);
            lighting.Lamp(5, CathedralKit.Origin + InAt + new Vector3(0f, 4f, 1f), 26f, new Vector3(2.6f, 1f, 0.25f) * glow);
            lighting.Lamp(6, CathedralKit.Origin + InAt + new Vector3(-9f, 7f, far - 10f), 22f, new Vector3(2.2f, 0.9f, 0.28f) * glow);
            lighting.Lamp(7, CathedralKit.Origin + InAt + new Vector3(9f, 7f, far - 10f), 22f, new Vector3(2.2f, 0.9f, 0.28f) * glow);

            if (At(Hands)) { cam.Cut(InAt + new Vector3(-5.2f, 3f, far - 20f), InAt + new Vector3(0f, 12.5f, far - 2f), 60f); cam.Glide(InAt + new Vector3(-3.2f, 8.6f, far - 17f), InAt + new Vector3(0f, 11.5f, far - 2f), 50f, 4f); Accent(0.05f, 1); }
            if (At(24.38f)) { cam.Cut(InAt + new Vector3(0f, 1.2f, 47f), InAt + new Vector3(0f, 16f, far), 62f); cam.Glide(InAt + new Vector3(0f, 2.4f, 58f), InAt + new Vector3(0f, 14f, far), 56f, 2f); Accent(0.05f, 1); }
            if (At(Face)) {
                Vector3 w = walker.localPosition;
                cam.Cut(w + new Vector3(0.9f, 1.35f, 4.6f), w + new Vector3(-0.1f, 1.75f, 0f), 46f);
                cam.Glide(w + new Vector3(0.6f, 1.25f, 7.4f), w + new Vector3(-0.1f, 2.1f, 3f), 48f, 1.7f);
                Accent(0.05f, 1);
            }
            if (At(Slam)) {                                                 // the way back is gone
                nave.Seal();
                lighting.Set(CathedralLight.Crimson, 0.6f);
                for (int i = 0; i < 4; i++) CathedralFx.Blast(InAt + new Vector3(-6f + i * 4f, 3f, 2f), 3f, i == 0 ? 0.9f : 0f);
                CathedralFx.Rings(InAt + new Vector3(0f, 6f, 3f), 30f, 3, CathedralFx.Gold, 0.8f);
                CathedralFx.Embers(InAt + new Vector3(0f, 5f, 3f), 80, new Vector3(6f, 5f, 2f), 18f, 0.3f);
                MusicianSounds.Play(MusicianSounds.Crash, null, 0.9f, 0.7f);
                MusicianSounds.Play(MusicianSounds.Crumble, null, 1f, 0.7f);
                cam.Shake(0.9f);
                Accent(0.1f, 4);
            }
            // one picture a beat
            float[] cuts = { 27.9f, 28.12f, 28.52f, 28.91f, 29.27f, 29.56f };
            for (int i = shot; i < cuts.Length; i++)
                if (At(cuts[i])) {
                    shot = i + 1;
                    Vector3 w = walker.localPosition, o = InAt + new Vector3(0f, -1.2f, far - 4f);
                    switch (i) {
                        case 0: cam.Cut(o + new Vector3(4.6f, 10.4f, 1.2f), o + new Vector3(-0.5f, 7f, 4.2f), 52f); cam.Glide(o + new Vector3(3.6f, 9.6f, 1.6f), o + new Vector3(-0.5f, 7f, 4.2f), 44f, 0.5f); break;              // his hands
                        case 1: cam.Cut(InAt + new Vector3(0f, 8f, 48f), o + new Vector3(0f, 31f, 15f), 34f); cam.Roll(14f); break;                                                                                           // the rose
                        case 2: cam.Cut(o + new Vector3(-9f, 7f, 1f), o + new Vector3(-13.5f, 27f, 8f), 66f); cam.Glide(o + new Vector3(-9f, 9f, 1f), o + new Vector3(-12f, 30f, 8f), 60f, 0.5f); break;                       // the pipes
                        case 3: cam.Cut(w + new Vector3(0.9f, 0.35f, -2.6f), InAt + new Vector3(0f, 13f, far), 64f); break;                                                                                                    // over his shoulder
                        case 4: cam.Cut(InAt + new Vector3(-2f, 13f, 58f), organ.Head + Vector3.up, 40f); cam.Glide(InAt + new Vector3(-1f, 14f, 68f), organ.Head + Vector3.up, 34f, 0.4f); break;                                 // the hat
                        case 5: cam.Cut(InAt + new Vector3(0f, 2f, 40f), InAt + new Vector3(0f, 15f, far), 70f); cam.Glide(InAt + new Vector3(0f, 11f, 64f), InAt + new Vector3(0f, 14f, far), 46f, 1f); organ.burn = 0.75f; break;      // everything at once
                    }
                    Accent(i == 5 ? 0.12f : 0.04f, i == 5 ? 4 : 1);
                    nave.Flare();
                    CathedralFx.Rings(organ.Heart, 30f, i == 5 ? 4 : 2, CathedralFx.Gold, 0.6f);
                    cam.Shake(i == 5 ? 0.9f : 0.4f);
                }
            if (At(Silence)) {                                              // the music stops: every flame goes out, his hands leave the keys
                nave.BlowOut();
                organ.playing = false;
                organ.Snuff();
                lighting.heat = 0f;
                lighting.Set(CathedralLight.Dead, 0.06f);
                cam.Cut(InAt + new Vector3(-5.5f, 13.6f, 65.5f), organ.Head + new Vector3(0f, 1f, 0f), 34f);
                MusicianSounds.Play(MusicianSounds.Bell, null, 0.5f, 0.5f);
            }
            if (t > Silence) {                                              // and he looks round; the picture jumps at his eyes with every beat of the heart
                organ.turn = Mathf.InverseLerp(Silence + 0.1f, Silence + 0.75f, t);
                lighting.Lamp(4, CathedralKit.Origin + InAt + new Vector3(-7f, 17f, far - 11f), 18f, new Vector3(2.4f, 2.7f, 4.2f) * Mathf.InverseLerp(Silence + 0.1f, Silence + 0.6f, t));
                float[] hearts = { 30.97f, 31.23f, 31.53f, 31.9f };
                for (int i = 0; i < hearts.Length; i++)
                    if (At(hearts[i])) {
                        cam.Cut(InAt + new Vector3(-5.5f + i * 0.5f, 13.6f, 65.5f + i * 1.5f), organ.Head + new Vector3(0f, 0.9f, 0f), 27f - i * 4.5f);
                        cam.Roll(i % 2 == 0 ? 7f : -7f);
                        cam.Shake(0.4f);
                        EmpressSounds.Play(EmpressSounds.Heart, null, 1f);
                        lighting.warp = Mathf.Max(lighting.warp, 0.5f);
                        CathedralFx.Ribbon(organ.Head + new Vector3(0f, i % 2 == 0 ? 2.5f : -1.5f, -5f), 30f, 0.9f, CathedralFx.White, 0.5f, 0.5f);
                        lighting.Impact(0.035f);
                    }
            }
            yield return null;
            if (Skip()) skipped = true;
        }
        nave.gameObject.SetActive(false);
    }

    // A hit of the picture itself: black and white for a blink, a strum of music across it.
    void Accent(float impact, int ribbons) {
        lighting.Impact(impact);
        lighting.warp = Mathf.Max(lighting.warp, 0.45f);
        Camera c = Camera.main;
        for (int i = 0; i < Mathf.Min(ribbons, 2); i++)
            Runner.DelayRealtime(0.09f * i, () => { if (c != null) StaffFx.Ribbon(c.ViewportToWorldPoint(new Vector3(0.5f, Random.Range(0.35f, 0.7f), 9f)), c.transform.eulerAngles.z + Random.Range(-22f, 22f), 24f, 0.85f, 0.6f, CathedralFx.Gold, 0.45f); });
    }

    // ------------------------------------------------------------------ the last second before the drop
    IEnumerator Begin() {
        if (skipped) song.Seek(Mathf.Max(song.T, 30.9f));
        hud.Skippable(false);
        hud.Quote(null);
        hud.Black(0f, 90f);
        front.gameObject.SetActive(false);
        nave.gameObject.SetActive(false);
        walker.gameObject.SetActive(false);
        run.gameObject.SetActive(true);
        run.hall.Adopt(organ);
        organ.playing = true;
        organ.turn = 0f;
        lighting.Dark();
        lighting.Set(CathedralLight.Dead);
        cam.follow = () => new Vector3(run.Pace, 0f, 0f);
        cam.Cut(new Vector3(2.2f, 1.5f, -6.5f), new Vector3(0.6f, 1.6f, 0f), 42f);
        cam.Glide(CamAt, CamLook, 44f, Mathf.Max(0.3f, CathedralSong.Drop - song.T));
        powers = CathedralPowers.Create(run);
        hud.Play(run, powers);
        powers.Cast += p => { hud.Flash((int)p); if (p == CathedralPowers.Power.Beethoven) hud.Title("BEETHOVEN", "Moonlight Sonata"); else if (p == CathedralPowers.Power.Paganini) hud.Title("PAGANINI", "Caprice No. 24"); else if (p == CathedralPowers.Power.Bach) hud.Title("BACH", "Toccata and Fugue in D minor"); };
        song.Hit += OnHit;
        while (song.T < CathedralSong.Drop) {
            if (At(32.7f)) Runner.Run(ScreenShatter.Freeze(new Vector2(0.42f, 0.45f), 15, g => { if (song != null && song.T < CathedralSong.Drop) glass = g; else if (g != null) Destroy(g.gameObject); }, true));
            for (int i = 0; i < 4; i++) if (At(32.78f + 0.06f * i) && glass != null) glass.Cut();
            float k = Mathf.InverseLerp(CathedralSong.Drop - 1.2f, CathedralSong.Drop, song.T);
            lighting.Lamp(0, run.runner.World + new Vector3(0f, 6f, -3f), 13f, new Vector3(0.7f, 0.85f, 1.5f) * (0.6f + k));
            lighting.heat = 0.1f * k * k;
            cam.Shake(song.Dt * 2.4f * k);
            if (Random.value < song.Dt * 14f * k) run.hall.Drop(Random.Range(0.3f, 0.8f));
            yield return null;
        }
        Debug.Log("[Siege] the run begins at " + song.T.ToString("0.000") + " s of the song");
    }

    void OnHit(float power) {
        if (song.T < CathedralSong.Drop - 0.02f || run.over) return;
        bool hush = song.T > CathedralSong.Hush && song.T < CathedralSong.Second - 0.1f;
        cam.Shake(hush ? 0.03f : 0.1f + 0.2f * power * power);
        if (hush || power < 0.55f) return;
        float fury = Mathf.Max(lighting.heat, 0.25f), p = run.Pace;
        Color c = Color.Lerp(CathedralFx.Cold, CathedralFx.Gold, lighting.heat * 2.2f);
        if (power > 0.62f && song.T > ringAt) { ringAt = song.T + 0.34f; CathedralFx.Rings(new Vector3(p + 4.4f, 15f, 26f), 22f + 22f * power, power > 0.9f ? 3 : 1, c, 0.8f); }       // out of the organ
        if (power > 0.72f && Random.value < 0.25f + 0.3f * fury) CathedralFx.Ribbon(new Vector3(p + Random.Range(-2f, 10f), Random.Range(8f, 19f), 21f), 110f, 4.4f, c);
        if (power < 0.72f) return;
        lighting.warp = Mathf.Max(lighting.warp, 0.2f * power);
        if (Random.value < 0.4f + 0.4f * lighting.heat) run.hall.BreakWindow();
        for (int i = 0; i < 1 + Mathf.RoundToInt(3f * lighting.heat); i++) run.hall.Drop(Random.Range(0.8f, 1.9f));
        if (Random.value < lighting.heat * 1.1f) Meteor();
        if (song.T > CathedralSong.Second && Random.value < 0.4f) CathedralFx.Thunder(new Vector3(p + Random.Range(-20f, 30f), 48f, 44f), new Vector3(p + Random.Range(-16f, 24f), Random.Range(0f, 26f), 38f), 1.1f, 0f);
        if (power > 0.97f) { lighting.Impact(0.045f); cam.Roll(Random.value < 0.5f ? 2.4f : -2.4f); }
    }

    // A burning stone out of the sky, into the floor behind the course.
    void Meteor() { Flying.Throw(run.transform, new Vector3(run.Pace + Random.Range(6f, 34f), 34f, Random.Range(12f, 24f)), new Vector3(-Random.Range(9f, 17f), -Random.Range(24f, 34f), 0f), Flying.What.Meteor, Random.Range(0.9f, 1.8f), 0.4f); }

    void Explode(float power) {
        MusicianSounds.Play(MusicianSounds.Crash, null, 0.6f, 1.0001f);
        MusicianSounds.Play(MusicianSounds.Crumble, null, 1f, 0.8f);
        lighting.Impact(0.12f);
        lighting.flash = 0.55f * power;
        lighting.warp = 1f;
        cam.Shake(1f);
        for (int i = 0; i < 7; i++) CathedralHall.Burst(run.runner.World + new Vector3(Random.Range(-13f, -5f), Random.Range(0f, 1f), Random.Range(-2f, 4f)), 6, 9f);
        for (int i = 0; i < 70; i++) FxLayers.Ember.Emit(run.runner.World + new Vector3(Random.Range(-14f, 20f), Random.Range(-1f, 6f), Random.Range(-3f, 14f)), new Vector3(Random.Range(-7f, 7f), Random.Range(2f, 10f), 0f), Random.Range(0.1f, 0.3f), Random.Range(0.8f, 2f), new Color(1f, 0.45f, 0.12f));
        for (int i = 0; i < 3; i++) run.hall.BreakWindow();
        Vector3 mid = new Vector3(run.Pace + 4.4f, 12f, 22f);
        CathedralFx.Rings(mid, 60f, 4, power > 1f ? CathedralFx.Gold : CathedralFx.Cold, 1f);
        CathedralFx.Rings(new Vector3(run.Pace, 0.3f, 2f), 30f, 3, CathedralFx.White, 0.8f, new Vector3(84f, 0f, 0f));
        for (int i = 0; i < 3; i++) Runner.DelayRealtime(0.09f * i, () => { if (run != null) CathedralFx.Ribbon(new Vector3(run.Pace + Random.Range(0f, 8f), Random.Range(3f, 15f), 12f), 110f, 3.6f, power > 1f ? CathedralFx.Gold : CathedralFx.Cold, 0.5f, 0.9f); });
        CathedralFx.Swarm(run.transform, new Vector3(run.Pace + 4.4f, 13f, 22f), new Vector3(0f, 0.3f, -1f), 26, 20f);
        EmpressSounds.Play(EmpressSounds.Rise, null, 0.6f * power, 1.0001f);
    }

    // ------------------------------------------------------------------ the run
    static readonly Vector3 CamAt = new Vector3(4.4f, 5.2f, -18f), CamLook = new Vector3(4.4f, 4.9f, 0f);

    IEnumerator Running() {
        if (glass != null) glass.Break();
        Explode(1f);
        hud.Bars(false);
        hud.Title("PRAY", "");
        cam.beatPunch = 1f;
        lighting.Set(CathedralLight.Moonlit, 0.25f);
        float started = song.T;
        BattleHUD.Fighting = true;
        while (song.T < CathedralSong.End && !run.over) {
            float t = song.T, p = run.Pace;
            float far = Mathf.InverseLerp(CathedralSong.Drop, CathedralSong.End, t);
            bool hush = t > CathedralSong.Hush && t < CathedralSong.Second;
            if (At(41.8f)) lighting.Set(CathedralLight.Amber, 3f);
            if (At(50.8f)) { lighting.Set(CathedralLight.Crimson, 2.5f); cam.Glide(CamAt + new Vector3(0f, -0.4f, 1.4f), CamLook, 45f, 3f); }
            if (At(CathedralSong.Hush)) {                                    // the breath: moonlight, ash, his hands in the air
                lighting.Set(CathedralLight.Hush, 0.5f);
                organ.playing = false;
                cam.beatPunch = 0f;
                cam.Glide(new Vector3(3.4f, 3.2f, -12.5f), new Vector3(3.6f, 4.4f, 0f), 46f, 2.4f);
                MusicianSounds.Play(MusicianSounds.Bell, null, 0.35f, 0.7f);
            }
            if (t > CathedralSong.Hush + 0.6f && t < CathedralSong.Second) organ.turn = Mathf.Min(1f, organ.turn + song.Dt * 0.7f);
            if (At(66.34f)) { cam.Glide(CamAt, CamLook, 44f, 1.4f); lighting.Set(CathedralLight.Crimson, 1.4f); }
            if (At(CathedralSong.Second)) {
                organ.playing = true;
                cam.beatPunch = 1.5f;
                lighting.Set(CathedralLight.Inferno, 0.2f);
                cam.Glide(CamAt + new Vector3(0f, 0.3f, -0.6f), CamLook + Vector3.up * 0.7f, 47f, 0.5f);
                organ.ShatterRose(0.55f);
                if (glass != null) glass.Break();
                Explode(1.2f);
                for (int i = 0; i < 3; i++) whirls.Add(FireWhirl.Raise(run.hall.Far, new Vector3(i == 0 ? -27f : i == 1 ? 36f : 50f, -1f, i == 2 ? 40f : 25f)));      // either side of him
                for (int i = 0; i < 5; i++) Meteor();
            }
            if (At(67.5f)) Runner.Run(ScreenShatter.Freeze(new Vector2(0.45f, 0.5f), 15, g => { if (song != null && song.T < CathedralSong.Second) glass = g; else if (g != null) Destroy(g.gameObject); }, true));
            for (int i = 0; i < 4; i++) if (At(67.58f + 0.06f * i) && glass != null) glass.Cut();
            if (t > CathedralSong.Second) organ.turn = Mathf.MoveTowards(organ.turn, 0.86f, song.Dt);        // he does not look at the keys any more
            run.hall.openRoof = Mathf.Max(run.hall.openRoof, Mathf.InverseLerp(CathedralSong.Second, CathedralSong.Second + 2.5f, t));

            // the fire: first on the organ, then everywhere
            float burn = t < CathedralSong.Second ? Mathf.InverseLerp(38f, 62f, t) * 0.62f : Mathf.Lerp(0.8f, 1.1f, Mathf.InverseLerp(CathedralSong.Second, CathedralSong.End, t));
            organ.burn = Mathf.MoveTowards(organ.burn, hush ? 0.35f : burn, song.Dt * 0.6f);
            lighting.heat = Mathf.MoveTowards(lighting.heat, hush ? 0.1f : t < CathedralSong.Second ? Mathf.Lerp(0.04f, 0.66f, Mathf.InverseLerp(37f, 62f, t)) : 0.95f, song.Dt * 0.8f);
            float f = organ.burn, flick = 0.85f + 0.15f * Mathf.PerlinNoise(t * 9f, 0.5f) + 0.35f * song.Kick;
            Vector3 fire = new Vector3(2.2f, 0.72f, 0.14f) * flick;
            lighting.Lamp(0, run.runner.World + new Vector3(1.5f, 5.5f, -4f), 11f, Vector3.Lerp(new Vector3(0.5f, 0.6f, 1.05f), new Vector3(1.1f, 0.62f, 0.35f), lighting.heat) * 0.9f);      // he stays readable
            lighting.Lamp(1, At3(p - 17f, 15f, 36f), 44f, fire * f * 1.2f + new Vector3(0.25f, 0.35f, 0.9f) * (1f - f) * (0.4f + song.Mid));
            lighting.Lamp(2, At3(p + 19f, 17f, 37f), 44f, fire * f * 1.2f + new Vector3(0.25f, 0.35f, 0.9f) * (1f - f) * (0.4f + song.High));
            lighting.Lamp(3, At3(p, 9f, 30f), 30f, fire * f * 0.8f + new Vector3(1.2f, 0.65f, 0.25f) * (1f - f) * 0.6f);
            lighting.Lamp(4, At3(p - 14f, 1f, 0f), 18f, fire * Mathf.Clamp01(lighting.heat * 1.4f));
            lighting.Lamp(5, At3(p + 10f, -3f, 3f), 16f, fire * lighting.heat * 0.7f);
            lighting.Lamp(6, At3(p + 13f, 10f, 9f), 18f, new Vector3(0.4f, 0.5f, 1.1f) * (1f - lighting.heat) + fire * 0.35f * lighting.heat);
            yield return null;
        }
        BattleHUD.Fighting = false;
        Debug.Log("[Siege] the run is over at " + song.T.ToString("0.00") + " s: " + run.Hits + " hits, " + run.Taken.ToString("0") + " damage, the runner " + (victim.CommanderAlive ? "made it" : "fell") + ", ran " + (song.T - started).ToString("0.0") + " s");
        run.over = true;
        song.Hit -= OnHit;
        hud.EndPlay();
    }

    static Vector3 At3(float x, float y, float z) { return CathedralKit.Origin + new Vector3(x, y, z); }

    // ------------------------------------------------------------------ the last bar
    IEnumerator Last() {
        bool made = victim.CommanderAlive;
        hud.Bars(true);
        float t = 0f;
        Transform figure = run.runner.figure;
        Vector3 p0 = run.runner.Local;
        if (made) {                                                          // he leaps out through the fire; behind him it all comes down on the Musician
            Explode(1.2f);
            organ.turn = 0f;
            organ.burn = 1.2f;
            cam.Glide(new Vector3(2f, 6.5f, -10f), new Vector3(0f, 15f, 30f), 52f, 1.6f);
            while (t < 3f) {
                t += song.Dt;
                figure.localPosition = p0 + new Vector3(13f * t, 11f * t - 9f * t * t, 0f);
                figure.localRotation = Quaternion.Euler(0f, 0f, -300f * t);
                organ.turn = Mathf.Clamp01((t - 0.4f) * 1.2f);
                cam.Shake(song.Dt * 3f);
                if (Random.value < song.Dt * 26f) run.hall.Drop(Random.Range(1f, 3.2f));
                if (t > 1.9f) lighting.flash = Mathf.Max(lighting.flash, (t - 1.9f) * 1.6f);
                yield return null;
            }
        } else {                                                             // he goes down; a page settles on him; the Musician plays on
            lighting.Set(CathedralLight.Hush, 1.2f);
            cam.beatPunch = 0f;
            cam.Glide(new Vector3(run.runner.s.off + 1f, 1.8f, -7f), new Vector3(run.runner.s.off, 1.2f, 0f), 42f, 1.2f);
            Vector3 to = new Vector3(p0.x, Mathf.Min(p0.y, 0f), 0f);
            while (t < 2.8f) {
                t += song.Dt;
                figure.localPosition = Vector3.Lerp(p0, to, Mathf.Clamp01(t * 3f));
                figure.localRotation = Quaternion.Euler(0f, 0f, -88f * Mathf.SmoothStep(0f, 1f, t * 2.2f));
                organ.turn = Mathf.Clamp01((t - 1f) * 0.9f);
                if (Random.value < song.Dt * 30f) FxLayers.Ember.Emit(run.runner.World + new Vector3(Random.Range(-3f, 3f), Random.Range(0f, 4f), -1f), new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.4f, 1.4f), 0f), Random.Range(0.05f, 0.14f), 1.4f, new Color(0.7f, 0.8f, 1f));
                yield return null;
            }
        }
        hud.Black(1f, 2.2f);
        yield return new WaitForSecondsRealtime(0.6f);

        // back to the battle: his cathedral is still burning round it
        Destroy(cam.gameObject);
        Destroy(lighting.gameObject);
        run.gameObject.SetActive(false);
        Destroy(stage.gameObject);
        if (VoidRealm.I != null) VoidRealm.I.Suspend(false);
        foreach (GameObject s in skies) if (s != null) s.SetActive(true);
        song.level = 0.8f;
        yield return null;
        if (Battleground.Needed(master, victim)) Battleground.Enter<OperaStage>(song);
        if (BattleCamera.I != null) BattleCamera.I.Frame(victim.GetBounds(), 5f, true);
        hud.Black(0f, 1.6f);
        hud.Bars(false);
        BattleHUD.Cinematic = false;
        yield return new WaitForSecondsRealtime(0.8f);
        if (!made) victim.commander.deathCause = "Buried under the last chord";
        yield return new WaitForSecondsRealtime(0.5f);
    }

    void OnDestroy() {
        BattleHUD.Cinematic = false;
        if (hud != null) Destroy(hud.gameObject);
        if (glass != null) Destroy(glass.gameObject);
        if (cam != null) Destroy(cam.gameObject);
        if (lighting != null) Destroy(lighting.gameObject);
        if (stage != null) Destroy(stage.gameObject);
        if (VoidRealm.I != null) VoidRealm.I.Suspend(false);
    }
}
