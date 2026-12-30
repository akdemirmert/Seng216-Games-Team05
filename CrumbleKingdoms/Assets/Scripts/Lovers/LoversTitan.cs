using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Both of them, as tall as a castle, behind their island. They dance; now and then they stop, take the aim and throw (Commander.titan). In the
// fortress they stand hand in hand, and whoever was saved still takes the blows.
public class LoversTitan : Titan {
    public const float Size = 6.4f, Foot = 6f, Behind = 14f;
    const float Back = 12f;

    public Fortress f;
    public LoversPair pair;
    LoverBody body;
    TwinFigure other;
    Transform bow;
    float x0, t, aimed = -999f, aimAngle, show = 1f;
    bool leaving, pointing;
    Vector3? place;

    public static LoversTitan Create(Fortress f) {
        LoversTitan l = new GameObject("The Lovers").AddComponent<LoversTitan>();
        l.f = f;
        l.x0 = l.PlaceX;
        l.pair = LoversPair.Create(l.transform, f.TeamColor);
        l.Put(0f);
        l.pair.Go(LoversDance.Round);
        l.pair.Run(0f, 0f, true);
        ModelKit.SetLayer(l.gameObject, Layers.Effect);
        f.commander.titan = l;
        l.body = f.commander.GetComponentInChildren<LoverBody>();
        if (l.body != null) {                                  // the other one has come down to stay
            Transform frame = l.body.figure.transform.parent;
            l.other = TwinFigure.Create(frame, l.body.Him ? TwinFigure.Who.Moon : TwinFigure.Who.Knight, new Vector3(-0.64f, 0f, 0.12f), l.body.Him ? 0.94f : 1.06f, f.TeamColor, true);
            ModelKit.SetLayer(l.other.gameObject, l.body.gameObject.layer);
            l.body.free = l.body.empty = true;
        }
        return l;
    }

    float PlaceX => f.transform.position.x - f.Facing * Back;
    Vector3 Home => new Vector3(x0, World.WaterY + Foot, Behind);
    public override Vector3 LaunchPoint => new Vector3(PlaceX + f.Facing * 4.6f, World.WaterY + Foot + 8.4f, 0f);
    public override Bounds Seen => new Bounds(new Vector3(PlaceX, World.WaterY + Foot + 6f, 0f), new Vector3(15f, 15f, 1f));
    public Vector3 Hand => pair.she.leftHand.transform.position + Vector3.back * 1.2f;
    public Vector3 HisHand => pair.he.leftHand.transform.position + Vector3.back * 1.2f;

    public override void Aim(float angle) { aimed = Time.time; aimAngle = angle; }
    public override void Rest() { aimed = -999f; }
    public override void Begin() { busy = true; pointing = false; }
    public override void Free() { busy = false; Bow(false, 0f); if (!leaving) pair.Go(LoversDance.Round); }

    // Steps that begin now.
    public void Dance(LoversPair.Steps steps) { float from = t; pair.Go((float now, out Stance a, out Stance b) => steps(now - from, out a, out b)); }

    public void Bow(bool there, float up) {
        if (there && bow == null) { bow = LoversArms.GreatBow(pair.transform); ModelKit.SetLayer(bow.gameObject, Layers.Effect); }
        if (bow == null) return;
        bow.gameObject.SetActive(there);
        if (there) { LoversArms.Hold(bow, up); LoversArms.Nock(bow, true); }
    }

    public void Loosed() { if (bow != null) LoversArms.Nock(bow, false); }

    void Put(float dt) {
        transform.localScale = new Vector3(f.Facing, 1f, 1f) * Size * show;
        transform.position = (place ?? Home) + new Vector3(0f, 0.25f * Mathf.Sin(t * 0.7f), 0f);
    }

    void LateUpdate() {
        if (f == null) { Destroy(gameObject); return; }
        float dt = Time.deltaTime;
        t += dt;
        if (!busy && !leaving) {
            if (!f.CommanderAlive || f.defeated) StartCoroutine(Leave());
            else if (Mathf.Abs(PlaceX - x0) > 2f) StartCoroutine(Move());
        }
        bool aiming = Time.time < aimed + 0.25f && !busy && !leaving;
        if (aiming != pointing && !busy && !leaving) {
            pointing = aiming;
            if (aiming) pair.Go((float now, out Stance a, out Stance b) => LoversDance.Point(now, Mathf.Clamp(aimAngle, -30f, 70f), out a, out b)); else pair.Go(LoversDance.Round);
        }
        Put(dt);
        pair.Run(t, dt);
        if (show > 0.9f && Random.value < dt * 7f) FxLayers.Star.Emit(transform.position + new Vector3(Random.Range(-6f, 6f), Random.Range(-0.5f, 11f), -3f), Vector3.up * Random.Range(0.2f, 0.8f), Random.Range(0.12f, 0.36f), 1.8f, Random.value < 0.5f ? LoversKit.SilverHdr * 0.35f : LoversKit.GoldHdr * 0.3f);
        Small();
    }

    // Hand in hand on the wall.
    void Small() {
        if (body == null || other == null) return;
        bool alive = f.CommanderAlive;
        TwinFigure me = body.figure;
        me.limp = me.shut = other.limp = other.shut = !alive;
        float s = 0.02f * Mathf.Sin(t * 1.3f);
        me.far.goal = alive ? new Vector3(-0.31f, 0.66f + s, -0.16f) : (Vector3?)null;
        other.near.goal = alive ? new Vector3(0.31f, 0.66f + s, -0.24f) : (Vector3?)null;
        me.near.goal = other.far.goal = null;
        me.yaw = -6f; other.yaw = -24f;
        me.nod = other.nod = alive ? 0f : -24f;
        me.look = 12f * Mathf.Max(0f, Mathf.Sin(t * 0.5f)); other.look = -12f * Mathf.Max(0f, Mathf.Sin(t * 0.5f));
    }

    // They have fallen: two stars, and up.
    IEnumerator Leave() {
        leaving = true;
        Bow(false, 0f);
        Vector3 a = Vector3.zero, b = Vector3.zero;
        for (float k = 0f; k < 1f; ) {
            k = Mathf.Min(1f, k + Time.deltaTime / 1.1f);
            show = Mathf.Max(0.001f, 1f - k * k);
            a = transform.position + new Vector3(-1.4f * (1f - k), 6f, -2f); b = transform.position + new Vector3(1.4f * (1f - k), 6f, -2f);
            for (int i = 0; i < 3; i++) FxLayers.Star.Emit(transform.position + new Vector3(Random.Range(-3f, 3f), Random.Range(0f, 11f), -2f) * show, Random.insideUnitSphere * 2f, Random.Range(0.2f, 0.5f), 1.2f, i % 2 == 0 ? LoversKit.SilverHdr * 0.5f : LoversKit.RoseHdr * 0.4f);
            yield return null;
        }
        for (float k = 0f; k < 1f; k += Time.deltaTime / 1.6f) {
            Vector3 up = new Vector3(0f, 26f * k * k, 0f), round = new Vector3(Mathf.Cos(k * 14f), 0f, 0f) * (1f - k);
            FxLayers.Glow.Emit(a + up + round, Vector3.zero, 1.6f, 0.12f, LoversKit.Silver); FxLayers.Glow.Emit(b + up - round, Vector3.zero, 1.6f, 0.12f, LoversKit.Gold);
            FxLayers.Star.Emit(a + up + round, Vector3.zero, 0.6f, 0.7f, LoversKit.SilverHdr * 0.5f); FxLayers.Star.Emit(b + up - round, Vector3.zero, 0.6f, 0.7f, LoversKit.GoldHdr * 0.5f);
            yield return null;
        }
        gameObject.SetActive(false);
    }

    // Their island is another one now (the Empress's Exile): they dance over there.
    IEnumerator Move() {
        leaving = true;
        Vector3 from = Home, to = new Vector3(PlaceX, from.y, from.z);
        for (float k = 0f; k < 1f; ) { k = Mathf.Min(1f, k + Time.deltaTime / 1.8f); place = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k)) + new Vector3(0f, 4f, 5f) * Mathf.Sin(k * Mathf.PI); yield return null; }
        x0 = PlaceX;
        place = null;
        leaving = false;
    }

    void OnDestroy() {
        if (other != null) Destroy(other.gameObject);
        if (body != null) body.free = body.empty = false;
        if (f != null && f.commander != null && f.commander.titan == this) f.commander.titan = null;
    }
}
