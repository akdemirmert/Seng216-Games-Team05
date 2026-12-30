using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Somebody has copied. The light goes, the sea behind the Professor boils, a fist comes out of it and takes hold of his island;
// then the rest gets up, slowly, with the water running off, and on the drop of his theme he shows what is under the jumper.
// Afterwards the player plays the big one (HeroClass.ProfessorGiant); the small one stays where he is and is the one to hit.
// Space or a click jumps to the end.
public class ProfessorRise : MonoBehaviour {
    const float Drop = ProfessorSounds.Drop, Beat = ProfessorSounds.Beat, Ends = Drop + 5.6f;
    Fortress f;
    ProfessorTitan titan;
    float t, last;
    Night night;
    CathedralHud hud;
    Material glow;
    GameObject aura;
    Light rim;

    public static bool Awaits(Fortress f) {
        CopyWatch w = f.defeated || !f.CommanderAlive ? null : CopyWatch.Of(f);
        return w != null && w.pending;
    }

    public static IEnumerator Play(Fortress f) {
        ProfessorTitan titan = CopyWatch.Of(f).Stand();
        if (GameSession.AutoPlay && TimeFX.Speed > 1.2f) titan.sunk = 0f;
        else {
            ProfessorRise r = new GameObject("[The Professor gets up]").AddComponent<ProfessorRise>();
            r.f = f;
            r.titan = titan;
            yield return r.Run();
            Destroy(r.gameObject);
        }
        f.setup.heroClass = HeroClass.ProfessorGiant;
        f.selectedSlot = 0;
        for (int i = 0; i < 4; i++) f.cooldowns[i] = 0;
    }

    bool At(float when) { return last < when && t >= when; }

    static bool Skipped() {
        return (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) || (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame));
    }

    IEnumerator Run() {
        BattleCamera cam = BattleCamera.I;
        float F = f.Facing;
        Vector3 waist = titan.Waist, sea = waist + Vector3.back * 5f;
        ProfessorTitan.Limb grab = titan.left, other = titan.right;      // the island is on his left
        BattleHUD.Cinematic = true;
        hud = CathedralHud.Open();
        hud.Bars(true);
        night = new GameObject("His weather").AddComponent<Night>();
        titan.busy = true;
        titan.sunk = 1f;
        titan.twist = -32f;                                                                   // almost square to us, an arm on either side
        Vector3 edge = new Vector3(waist.x + F * 7f, f.transform.position.y, 7f), near = edge;                    // where his hands take hold: the second one as near to him as there is land
        if (!World.GroundAt(edge.x, out _)) edge.y = World.WaterY + 0.5f;
        for (near.x = waist.x - F * 3f; (edge.x - near.x) * F > 5f && !World.GroundAt(near.x - F * 1.5f, out _); near.x += F * 0.5f) { }
        if (!World.GroundAt(near.x, out near.y)) near.y = World.WaterY + 0.5f;
        Quaternion hold = MightyArm.Facing(Vector3.down, Vector3.back);                       // palms on the grass, fingers towards us
        ProfessorTheme theme = ProfessorTheme.Open();
        if (cam != null) cam.Shot(new Vector2(waist.x + F * 6f, 1f), 44f, 1.2f);
        ProfessorSounds.Play(ProfessorSounds.Boil, null, 0.8f);
        t = 0f;
        last = -1f;
        float beatAt = Drop;

        while (t < Ends) {
            // ---------------------------------------------------------- the sea
            if (t > 0.3f && t < Drop) Boil(sea, Mathf.InverseLerp(0.3f, 2f, t));
            if (t < 2f && Random.value < Time.deltaTime * 9f) BattleCamera.Shake(0.12f);
            if (At(1.85f)) {                                                                  // a fist
                VFX.Splash(sea + Vector3.right * F * 5f, 5f);
                VFX.Splash(sea + Vector3.right * F * 5f, 5f);
                ProfessorSounds.Play(ProfessorSounds.Burst, null, 1f);
                BattleCamera.Shake(0.6f);
                grab.goal = titan.Around(6.5f, 14f, -5f);
                grab.speed = 9f;
                grab.curl = 0f;
                grab.turn = MightyArm.Facing(new Vector3(F * 0.5f, 0.1f, -1f).normalized, Vector3.up);
                if (cam != null) cam.Shot(new Vector2(waist.x + F * 6f, 3.5f), 40f, 1f);
            }
            if (At(2.45f)) grab.curl = 1f;                                                    // that closes
            if (At(2.95f)) { grab.turn = hold; grab.curl = 0.35f; grab.goal = edge + new Vector3(0f, 1f, 1.6f); grab.speed = 16f; }
            if (At(3.12f)) Slam(edge);                                                        // and takes hold of the island
            if (At(3.4f)) { VFX.Splash(sea - Vector3.right * F * 6f, 5f); ProfessorSounds.Play(ProfessorSounds.Burst, null, 0.8f, 0.9f); other.goal = titan.Around(-10f, 9f, -5f); other.speed = 9f; other.curl = 0f; }
            if (At(3.8f)) { other.turn = hold; other.curl = 0.35f; other.goal = near + new Vector3(0f, 1f, 1.6f); other.speed = 14f; }      // the other one next to it: he pulls himself up
            if (At(4f)) Slam(near);
            // ---------------------------------------------------------- the back of a head, then shoulders
            if (t > 3.4f && t < Drop) {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.4f, Drop - 0.15f, t));
                titan.sunk = Mathf.Lerp(1f, 0.3f, k) + 0.012f * Mathf.Sin(t * 9f);
                titan.nod = 34f;
                Stream(k);
            }
            if (At(4.2f) && cam != null) cam.Shot(new Vector2(waist.x + F * 4f, 5f), 34f, 1.4f);
            // ---------------------------------------------------------- the drop
            if (At(Drop)) { Burst(sea); Flex(); }
            if (t > Drop) {
                titan.sunk = Mathf.Lerp(titan.sunk, 0f, 1f - Mathf.Exp(-9f * Time.deltaTime));
                titan.nod = Mathf.MoveTowards(titan.nod, 4f, 220f * Time.deltaTime);
                Aura(sea);
                if (t >= beatAt && t < Drop + 4.4f) { beatAt += Beat; titan.flex = 1f; Pulse(sea); }
            }
            if (At(Drop + 0.5f)) { ProfessorKit.Glint(titan.Head, new Vector3(-0.55f, 1.55f, -1.25f), 4f, 0.7f); ProfessorSounds.Play(ProfessorSounds.Ting, null, 0.9f); }
            if (At(Drop + 0.35f)) hud.Title("THE PROFESSOR", "cheating is a serious offence", true);
            if (At(Drop + 0.1f) && cam != null) cam.Shot(new Vector2(waist.x + F * 2f, 10f), 44f, 2.4f);
            if (At(Drop + 2.75f)) Glasses();
            if (At(Drop + 3.15f)) { hud.Quote("I saw that."); ProfessorKit.Glint(titan.Head, new Vector3(0.45f, 1.55f, -1.25f), 4.5f, 0.8f); ProfessorSounds.Play(ProfessorSounds.Ting, null, 1f, 0.84f); }
            if (At(Drop + 4.5f)) { hud.Quote(null); hud.Bars(false); titan.Free(); if (night != null) night.wanted = 0f; if (cam != null) cam.Overview(); }
            if (aura != null && t > Drop + 4.5f) glow.SetColor("_BaseColor", glow.GetColor("_BaseColor") * Mathf.Exp(-3f * Time.deltaTime));
            yield return null;
            last = t;
            if (!TimeFX.Paused) t += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (t < Drop - 0.1f && Skipped()) { t = last = Drop - 0.05f; theme.Seek(t); grab.speed = other.speed = 14f; }
            else if (t > Drop + 0.6f && t < Drop + 4.4f && Skipped()) t = last = Drop + 4.45f;
        }
        titan.sunk = 0f;
        titan.Free();
        BattleHUD.Cinematic = false;
    }

    void OnDestroy() {
        if (night != null) Destroy(night.gameObject);
        if (hud != null) Destroy(hud.gameObject);
        if (aura != null) Destroy(aura);
        if (glow != null) Destroy(glow);
    }

    // ------------------------------------------------------------------ water
    void Boil(Vector3 sea, float k) {
        if (Random.value > Time.deltaTime * 60f * k) return;
        Vector3 p = sea + new Vector3(Random.Range(-9f, 9f), 0.2f, Random.Range(-2f, 2f));
        FxLayers.Foam.Emit(p, Vector3.up * 0.3f, Random.Range(1.5f, 3.6f) * k, 1.1f, new Color(1f, 1f, 1f, 0.7f));
        for (int i = 0; i < 3; i++) FxLayers.Droplet.Emit(p, new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(3f, 10f) * k, 0f), Random.Range(0.2f, 0.5f), 1f, new Color(0.75f, 0.88f, 1f, 0.9f));
        FxLayers.Glow.Emit(p, Vector3.up * 1.5f, Random.Range(2f, 4f), 0.7f, ProfessorKit.Aura * 0.35f);
    }

    // What runs off his head and shoulders.
    void Stream(float k) {
        for (int i = 0; i < 3; i++) {
            Vector3 p = titan.Head.position + new Vector3(Random.Range(-7f, 7f), 0f, -3f);
            p.y = Mathf.Max(World.WaterY + 0.5f, p.y - Mathf.Abs(p.x - titan.Head.position.x) * 0.45f + Random.Range(-1f, 1.5f));
            FxLayers.Droplet.Emit(p, new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-3f, 0f), 0f), Random.Range(0.2f, 0.45f), 1f, new Color(0.8f, 0.92f, 1f, 0.9f));
        }
    }

    void Slam(Vector3 at) {
        ProfessorSounds.Play(ProfessorSounds.Rock, null, 1f);
        BattleCamera.Shake(0.9f);
        VFX.Dust(at + Vector3.back * 3f, 6f);
        FxLayers.Shock.Emit(at + Vector3.back * 4f, Vector3.zero, 14f, 0.5f, new Color(1f, 1f, 1f, 0.6f));
        for (int i = 0; i < 14; i++) FxLayers.Chunks(BlockMaterial.Stone).EmitChunk(at + Vector3.back * 2f, new Vector3(Random.Range(-7f, 7f), Random.Range(4f, 11f), -2f), Vector3.one * Random.Range(0.2f, 0.6f), 1.4f);
    }

    // ------------------------------------------------------------------ him
    void Burst(Vector3 sea) {
        for (int i = -2; i <= 2; i++) VFX.Splash(sea + Vector3.right * i * 4f, 5f);
        for (int i = 0; i < 90; i++) FxLayers.Droplet.Emit(sea + new Vector3(Random.Range(-9f, 9f), 0f, 0f), new Vector3(Random.Range(-9f, 9f), Random.Range(9f, 28f), 0f), Random.Range(0.25f, 0.7f), 1.7f, new Color(0.85f, 0.95f, 1f, 0.95f));
        ProfessorSounds.Play(ProfessorSounds.Burst, null, 1f, 0.8f);
        VFX.ScreenFlash(new Color(0.8f, 0.9f, 1f, 0.75f), 0.35f);
        BattleCamera.Shake(1f);
        aura = new GameObject("Aura");
        glow = new Material(FxAssets.Additive(FxAssets.Glow, 1f));
        CathedralKit.Plain(ModelKit.MeshPart(aura.transform, WorldMeshes.Quad(), titan.Waist + new Vector3(0f, 9f, 9f), new Vector3(62f, 52f, 1f), glow, default, "Glow"));
        GameObject lamp = new GameObject("Rim light");
        lamp.transform.SetParent(aura.transform, false);
        lamp.transform.position = titan.Waist + new Vector3(-f.Facing * 9f, 16f, 10f);
        rim = lamp.AddComponent<Light>();
        rim.type = LightType.Point;
        rim.color = ProfessorKit.Aura;
        rim.range = 45f;
    }

    void Aura(Vector3 sea) {
        float k = 0.55f + 0.45f * titan.flex;
        if (t < Drop + 4.5f) glow.SetColor("_BaseColor", new Color(0.25f, 0.45f, 1f) * k);
        if (rim != null) rim.intensity = t < Drop + 4.5f ? 900f * k : rim.intensity * Mathf.Exp(-3f * Time.deltaTime);
        if (t > Drop + 4.5f) return;
        for (int i = 0; i < 2; i++)
            FxLayers.Ray.Emit(titan.Waist + new Vector3(Random.Range(-11f, 11f), Random.Range(0f, 12f), Random.value < 0.5f ? 6f : -7f), Vector3.up * Random.Range(9f, 20f), Random.Range(0.1f, 0.22f), 0.6f, ProfessorKit.AuraHdr * 0.8f);
        if (Random.value < Time.deltaTime * 26f) FxLayers.Glow.Emit(titan.Waist + new Vector3(Random.Range(-10f, 10f), Random.Range(1f, 16f), -7f), Vector3.up * 5f, Random.Range(0.6f, 1.6f), 0.8f, ProfessorKit.AuraHdr * 0.4f);
    }

    void Pulse(Vector3 sea) {
        FxLayers.Shock.Emit(titan.Waist + new Vector3(0f, 9f, 5f), Vector3.zero, 34f, 0.55f, ProfessorKit.AuraHdr * 0.45f);
        BattleCamera.Shake(0.22f);
        for (int i = 0; i < 10; i++) FxLayers.Droplet.Emit(sea + new Vector3(Random.Range(-8f, 8f), 0f, 0f), new Vector3(Random.Range(-2f, 2f), Random.Range(4f, 11f), 0f), Random.Range(0.2f, 0.4f), 0.9f, new Color(0.8f, 0.92f, 1f, 0.9f));
    }

    // Both arms up, fists to the head.
    void Flex() {
        foreach (ProfessorTitan.Limb l in new[] { titan.left, titan.right }) {
            l.goal = null;
            l.turn = null;
            l.curl = 1f;
            l.speed = 13f;
        }
        titan.Biceps(true);
        ProfessorSounds.Play(ProfessorSounds.Whoosh, null, 0.9f);
    }

    // One finger to the bridge of the glasses.
    void Glasses() {
        titan.Biceps(false);
        ProfessorTitan.Limb l = titan.right;
        l.speed = 11f;
        l.fingers = new[] { 1f, 1f, 1f, 0.12f, 0.8f };
        Vector3 up = new Vector3(f.Facing * 0.3f, 0.88f, 0.3f).normalized;                       // where the finger points
        l.goal = titan.Glasses - up * 6.6f + new Vector3(f.Facing * 1f, 0f, -0.4f);
        l.turn = MightyArm.Facing(Vector3.ProjectOnPlane(new Vector3(f.Facing * 0.2f, 0f, 1f), up).normalized, up);
        titan.nod = 6f;
    }
}
