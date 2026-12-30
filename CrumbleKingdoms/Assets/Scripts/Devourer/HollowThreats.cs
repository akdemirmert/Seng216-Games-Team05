using System.Collections.Generic;
using UnityEngine;

// Something the giant throws, swings or lets fall. Where it hurts at any moment is a pure function of the song's time, so the
// bot can look ahead. Everything announces itself first: a line, a ring on the ground, a hand going up.
public abstract class Threat {
    public HollowFight fight;
    public string name;
    public float damage = 5f, from, until;               // it can hurt between these two moments
    public float born, gone;                             // on the stage between these two
    public bool blind;                                   // the bot will not see this one coming
    protected Transform root;
    protected readonly List<Material> mats = new List<Material>();

    public virtual void Build() { }
    public virtual void Tick(float t, float dt) { }
    public abstract bool Hits(float t, Rect body);
    public virtual void OnHit(Vector3 at) { }

    protected Transform Light(int kind, Color c, out Material m, Transform parent = null) {
        Transform t = DevourerKit.Light(parent != null ? parent : root, kind, c, out m);
        mats.Add(m);
        return t;
    }
    protected void Root() { root = EmpressKit.Pivot(name, fight.transform, Vector3.zero); }
    public void Remove() { foreach (Material m in mats) Object.Destroy(m); if (root != null) Object.Destroy(root.gameObject); }

    protected static Vector3 W(Vector3 local) { return CathedralKit.Origin + local; }
    protected bool At(float when, float t, float dt) { return t >= when && t - dt < when; }
    protected Color Gold => Color.Lerp(DevourerKit.GoldHdr, DevourerKit.BloodHdr, fight.place.fury);
    protected Color Glint => fight.Glint;
}

// A star out of the sky: a line and a ring where it will come down.
public class StarFall : Threat {
    const float Warn = 0.82f, Fall = 0.26f, Radius = 0.72f;
    public float x, hit;
    float slant;
    Transform line, ring, star;
    Material lineMat, ringMat, starMat;

    public static StarFall New(float x, float hit, float damage = 5f) { return new StarFall { name = "Star", x = x, hit = hit, damage = damage, born = hit - Warn, from = hit - 0.05f, until = hit + 0.12f, gone = hit + 0.45f }; }

    public override void Build() {
        Root();
        slant = Random.Range(-2.6f, 2.6f);
        line = Light(0, Gold * 0.5f, out lineMat);
        line.localPosition = new Vector3(x + slant * 0.5f, 7f, 0.1f);
        line.localRotation = Quaternion.Euler(0f, 0f, 90f - Mathf.Atan2(slant, 14f) * Mathf.Rad2Deg);
        line.localScale = new Vector3(14.2f, 0.9f, 1f);
        lineMat.SetFloat("_Aspect", 14f);
        ring = Light(3, Gold, out ringMat);
        ring.localPosition = new Vector3(x, 0.06f, -0.2f);
        ring.localRotation = Quaternion.Euler(76f, 0f, 0f);
        ring.localScale = new Vector3(2.5f, 2.5f, 1f);
        star = Light(2, Gold * 1.5f, out starMat);
        star.localScale = new Vector3(7.5f, 1.9f, 1f);
        starMat.SetFloat("_Aspect", 4f);
        star.gameObject.SetActive(false);
    }

    public override void Tick(float t, float dt) {
        float k = Mathf.Clamp01((t - born) / Warn);
        lineMat.SetFloat("_K", k);
        ringMat.SetFloat("_K", k);
        float after = Mathf.Clamp01((t - hit) / 0.3f);
        lineMat.SetFloat("_Alpha", (0.3f + 0.7f * k) * (1f - Mathf.Clamp01(after * 3f)));
        ringMat.SetFloat("_Alpha", 1f - after);
        float f = (t - (hit - Fall)) / Fall;
        if (f >= 0f && f < 1.25f) {
            star.gameObject.SetActive(true);
            Vector3 to = new Vector3(x, 0.2f, -0.3f), fro = new Vector3(x + slant * 1.5f, 20f, -0.3f), d = (to - fro).normalized, p = Vector3.Lerp(fro, to, Mathf.Min(1f, f));
            star.localPosition = p - d * 3.2f;
            star.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            starMat.SetFloat("_Alpha", f < 1f ? 1f : 1f - (f - 1f) * 4f);
        } else star.gameObject.SetActive(false);
        if (!At(hit, t, dt)) return;
        Vector3 at = new Vector3(x, 0.1f, -0.4f);
        DevourerSounds.Play(DevourerSounds.Star, W(at), 0.6f, Random.Range(0.9f, 1.15f));
        fight.Burst(at, 1f);
        fight.place.Ring(at, 0.7f);
        fight.cam.Shake(0.12f);
    }

    public override bool Hits(float t, Rect b) { return Mathf.Abs(b.center.x - x) < Radius + HollowPrey.Half && b.yMin < 2.4f; }
}

// A lance of light across the whole place, from the left or the right, low or high.
public class Lance : Threat {
    const float Warn = 0.62f, Speed = 40f, Length = 2f;
    public float y, start;
    public int dir;
    Transform line, spear;
    Material lineMat, spearMat;

    public static Lance New(int dir, float y, float start, float damage = 5f) { return new Lance { name = "Lance", dir = dir, y = y, start = start, damage = damage, born = start - Warn, from = start, until = start + 0.85f, gone = start + 0.95f }; }

    float Head(float t) { return -dir * 16f + dir * Speed * (t - start); }

    public override void Build() {
        Root();
        line = Light(0, Gold * 0.55f, out lineMat);
        line.localPosition = new Vector3(0f, y, 0f);
        line.localScale = new Vector3(34f, 0.75f, 1f);
        line.localRotation = Quaternion.Euler(0f, 0f, dir > 0 ? 0f : 180f);
        lineMat.SetFloat("_Aspect", 34f);
        spear = Light(2, Gold * 1.6f, out spearMat);
        spear.localScale = new Vector3(8f, 1.5f, 1f);
        spear.localRotation = Quaternion.Euler(0f, 0f, dir > 0 ? 0f : 180f);
        spearMat.SetFloat("_Aspect", 5f);
        spear.gameObject.SetActive(false);
        DevourerSounds.Play(DevourerSounds.Chime, null, 0.22f, 1.5f);
    }

    public override void Tick(float t, float dt) {
        float k = Mathf.Clamp01((t - born) / Warn);
        lineMat.SetFloat("_K", k);
        lineMat.SetFloat("_Alpha", (0.35f + 0.8f * k) * (1f - Mathf.Clamp01((t - start) * 5f)));
        if (t < start) return;
        spear.gameObject.SetActive(true);
        float h = Head(t);
        spear.localPosition = new Vector3(h - dir * 3.4f, y, -0.35f);
        for (int i = 0; i < 2; i++) FxLayers.Spark.Emit(W(new Vector3(h - dir * Random.Range(0f, 3f), y, -0.4f)), new Vector3(-dir * Random.Range(2f, 8f), Random.Range(-2f, 3f), 0f), Random.Range(0.04f, 0.1f), 0.35f, Glint);
        if (At(start, t, dt)) DevourerSounds.Play(DevourerSounds.Lance, null, 0.5f, Random.Range(0.9f, 1.2f));
    }

    public override bool Hits(float t, Rect b) {
        float h = Head(t), a = Mathf.Min(h, h - dir * Length), c = Mathf.Max(h, h - dir * Length);
        return b.xMax > a && b.xMin < c && b.yMin < y + 0.24f && b.yMax > y - 0.24f;
    }
}

// A crest of light that runs over the ground: jump.
public class GroundWave : Threat {
    const float Warn = 0.5f, Speed = 11.5f, Height = 1.05f, Width = 0.42f;
    public float x0, start;
    public int dir;
    Transform crest;
    Material crestMat;
    float ripple;

    public static GroundWave New(float x0, int dir, float start, float damage = 6f) {
        float far = (HollowPlace.Edge + 1f - x0 * dir) / Speed;
        return new GroundWave { name = "Wave", x0 = x0, dir = dir, start = start, damage = damage, born = start - Warn, from = start, until = start + far, gone = start + far + 0.2f };
    }

    float X(float t) { return x0 + dir * Speed * Mathf.Max(0f, t - start); }

    public override void Build() {
        Root();
        crest = Light(7, Gold * 0.9f, out crestMat);
    }

    public override void Tick(float t, float dt) {
        float x = X(t), grow = Mathf.Clamp01((t - born) / Warn), end = Mathf.Clamp01((gone - t) / 0.2f);
        float high = 1.75f * Mathf.Lerp(0.25f, 1f, grow) * (1f + 0.06f * Mathf.Sin(t * 30f));
        crest.localScale = new Vector3(dir * 4.4f, high, 1f);
        crest.localPosition = new Vector3(x - dir * 1.15f, high * 0.5f - 0.04f, -0.5f);
        crestMat.SetFloat("_Alpha", end * Mathf.Lerp(0.4f, 1f, grow));
        if (At(start, t, dt)) DevourerSounds.Play(DevourerSounds.Lance, null, 0.4f, 0.6f);
        if (t < start) return;
        FxLayers.Ember.Emit(W(new Vector3(x, Random.Range(0f, 1f), -0.6f)), new Vector3(-dir * Random.Range(1f, 5f), Random.Range(1f, 4f), 0f), Random.Range(0.06f, 0.16f), 0.6f, Glint);
        if ((ripple -= dt) < 0f) { ripple = 0.16f; fight.place.Ring(new Vector3(x, 0f, 1f), 0.28f); }
    }

    public override bool Hits(float t, Rect b) { float x = X(t); return b.xMax > x - Width && b.xMin < x + Width && b.yMin < Height; }
}

// Light bursts out of the ground.
public class Pillar : Threat {
    const float Warn = 0.75f, Lasts = 0.34f, Wide = 0.62f;
    public float x, hit;
    Transform ring, beam;
    Material ringMat, beamMat;

    public static Pillar New(float x, float hit, float damage = 6f) { return new Pillar { name = "Pillar", x = x, hit = hit, damage = damage, born = hit - Warn, from = hit, until = hit + Lasts, gone = hit + Lasts + 0.3f }; }

    public override void Build() {
        Root();
        ring = Light(3, Gold, out ringMat);
        ring.localPosition = new Vector3(x, 0.06f, -0.2f);
        ring.localRotation = Quaternion.Euler(76f, 0f, 0f);
        ring.localScale = new Vector3(1.9f, 1.9f, 1f);
        beam = Light(1, Gold * 1.3f, out beamMat);
        beam.localScale = new Vector3(3.2f, 17f, 1f);
        beam.localPosition = new Vector3(x, 8f, -0.3f);
        beam.gameObject.SetActive(false);
    }

    public override void Tick(float t, float dt) {
        float k = Mathf.Clamp01((t - born) / Warn);
        ringMat.SetFloat("_K", k);
        ringMat.SetFloat("_Alpha", 1f - Mathf.Clamp01((t - hit) * 4f));
        if (t < hit) return;
        beam.gameObject.SetActive(true);
        float a = t - hit;
        beamMat.SetFloat("_K", Mathf.Clamp01(a * 16f) * Mathf.Clamp01((Lasts + 0.3f - a) / 0.3f) * 0.55f);
        for (int i = 0; i < 2; i++) FxLayers.Ray.Emit(W(new Vector3(x + Random.Range(-0.5f, 0.5f), Random.Range(0f, 6f), -0.5f)), new Vector3(0f, Random.Range(14f, 26f), 0f), 0.12f, 0.3f, Glint);
        if (!At(hit, t, dt)) return;
        DevourerSounds.Play(DevourerSounds.Star, null, 0.45f, 1.3f);
        fight.Burst(new Vector3(x, 0.1f, -0.4f), 0.6f);
        fight.place.Ring(new Vector3(x, 0f, 0f), 0.45f);
        fight.cam.Shake(0.07f);
    }

    public override bool Hits(float t, Rect b) { return Mathf.Abs(b.center.x - x) < Wide + HollowPrey.Half * 0.8f && b.yMin < 13f; }
}

// One of his hands wipes over the ground from one side to the other: jump over it.
public class ClawSweep : Threat {
    const float Warn = 0.85f, Across = 0.66f, Height = 1.3f, Reach = 1.15f;
    public int dir, arm;                                 // dir: which way it goes
    public float start;
    Transform line, slash;
    Material lineMat, slashMat;
    float spray;

    public static ClawSweep New(int dir, float start, float damage = 8f) { return new ClawSweep { name = "Claw", dir = dir, arm = dir > 0 ? 0 : 1, start = start, damage = damage, born = start - Warn, from = start, until = start + Across, gone = start + Across + 0.45f }; }

    float X(float t) { return -dir * 14f + dir * 28f * Mathf.Clamp01((t - start) / Across); }

    public override void Build() {
        Root();
        arm = fight.Take(arm, gone);
        line = Light(0, Gold * 0.7f, out lineMat);
        line.localPosition = new Vector3(0f, Height * 0.5f, 0.2f);
        line.localScale = new Vector3(26f, Height * 1.1f, 1f);
        line.localRotation = Quaternion.Euler(0f, 0f, dir > 0 ? 0f : 180f);
        lineMat.SetFloat("_Aspect", 26f);
        slash = Light(6, Gold * 1.2f, out slashMat);
        slash.localScale = new Vector3(7f, 3f, 1f);
        slash.gameObject.SetActive(false);
        DevourerSounds.Play(DevourerSounds.Rattle, null, 0.35f, 0.7f);
    }

    public override void Tick(float t, float dt) {
        float k = Mathf.Clamp01((t - born) / Warn), x = X(t);
        lineMat.SetFloat("_K", k);
        lineMat.SetFloat("_Alpha", (0.4f + 0.9f * k) * (1f - Mathf.Clamp01((t - start) * 4f)));
        Vector3 trail = new Vector3(-dir * 0.6f, 0.65f, 0.45f);
        fight.Hand(arm, t < start ? new Vector3(-dir * Mathf.Lerp(9f, 16f, k), Mathf.Lerp(4f, 5.2f, Mathf.Sin(k * 2f)), 2.4f) : new Vector3(x - dir * 2.2f, 2.9f + 3f * Mathf.Clamp01((t - until) * 3f), 1.9f), t < start ? 7f : 60f, trail);
        if (t >= until + 0.1f) fight.Free(arm);
        if (t < start || t > until) { slash.gameObject.SetActive(false); return; }
        slash.gameObject.SetActive(true);
        slash.localPosition = new Vector3(x - dir * 2f, 0.7f, -0.6f);
        for (int i = 0; i < 3; i++) FxLayers.Spark.Emit(W(new Vector3(x + Random.Range(-1f, 1f), 0.08f, -0.7f)), new Vector3(-dir * Random.Range(2f, 12f), Random.Range(2f, 9f), 0f), Random.Range(0.06f, 0.14f), 0.5f, Glint);
        FxLayers.Dust.Emit(W(new Vector3(x, 0.2f, -0.6f)), new Vector3(-dir * 3f, 2f, 0f), 1.4f, 0.6f, new Color(0.5f, 0.45f, 0.4f, 0.4f));
        if ((spray -= dt) < 0f) { spray = 0.08f; fight.place.Ring(new Vector3(x, 0f, 1f), 0.4f); }
        if (At(start, t, dt)) { DevourerSounds.Play(DevourerSounds.Slam, null, 0.8f, 1.5f); MusicianSounds.Play(MusicianSounds.Dash, null, 0.9f, 0.6f); fight.cam.Shake(0.3f); }
    }

    public override bool Hits(float t, Rect b) { float x = X(t); return b.xMax > x - Reach && b.xMin < x + Reach && b.yMin < Height; }
}

// Something he has eaten comes back out, or a piece of the castles comes flying in from the side: in a high arc, with a ring
// where it will land.
public class Thrown : Threat {
    public enum What { Block, Tree, Moon, Star, Tower }
    const float Radius = 0.85f;
    public What what;
    public Vector3 p0;
    public float x, hit, flight, rise;
    Transform thing, ring;
    Material ringMat, skin;
    Vector3 spin;

    public static Thrown New(What what, Vector3 from, float x, float hit, float flight, float rise, float damage = 6f) {
        return new Thrown { name = "Thrown " + what, what = what, p0 = from, x = x, hit = hit, flight = flight, rise = rise, damage = damage, born = hit - flight, from = hit - flight * 0.34f, until = hit + 0.1f, gone = hit + 0.35f };
    }

    Vector3 P(float t) {
        float k = Mathf.Clamp01((t - born) / flight);
        Vector3 p = Vector3.Lerp(p0, new Vector3(x, 0.55f, 0f), k);
        p.y += rise * 4f * k * (1f - k);
        p.z = Mathf.Lerp(p0.z, 0f, Mathf.Clamp01(k * 1.5f));
        return p;
    }

    public override void Build() {
        Root();
        thing = EmpressKit.Pivot("Thing", root, p0);
        mats.Add(skin = DevourerKit.NewMat("Slab"));
        skin.SetColor("_Tint", what == What.Moon ? new Color(0.9f, 0.85f, 0.7f) : what == What.Tree ? new Color(0.3f, 0.2f, 0.12f) : new Color(0.32f, 0.31f, 0.36f));
        skin.SetFloat("_Lip", 0f);
        skin.SetFloat("_Doom", what == What.Star ? 1f : 0.22f);
        void Piece(Mesh m, Vector3 at, Vector3 size, Vector3 euler = default) { CathedralKit.Plain(ModelKit.MeshPart(thing, m, at, size, skin, euler)); }
        Mesh cube = ModelKit.Primitive(PrimitiveType.Cube);
        if (what == What.Block) { Piece(cube, Vector3.zero, new Vector3(1.5f, 0.75f, 0.8f)); Piece(cube, new Vector3(0.3f, 0.6f, 0f), new Vector3(0.8f, 0.6f, 0.7f), new Vector3(0f, 0f, 9f)); }
        else if (what == What.Tree) { Piece(WorldMeshes.Frustum(7, 0.2f, 0.12f, 2.2f), new Vector3(0f, -1.1f, 0f), Vector3.one); for (int i = 0; i < 6; i++) Piece(WorldMeshes.Frustum(5, 0.1f, 0.01f, 1.1f), new Vector3(0f, 0.1f + 0.16f * i, 0f), Vector3.one, new Vector3(0f, i * 62f, 52f)); }
        else if (what == What.Tower) { Piece(WorldMeshes.Frustum(9, 0.62f, 0.55f, 1.3f), new Vector3(0f, -0.6f, 0f), Vector3.one); for (int i = 0; i < 6; i++) Piece(cube, Quaternion.Euler(0f, i * 60f, 0f) * new Vector3(0f, 0.85f, 0.55f), new Vector3(0.32f, 0.36f, 0.2f), new Vector3(0f, i * 60f, 0f)); }
        else Piece(MeshKit.Rock(what == What.Star ? 0.5f : 0.85f, 3, what == What.Star ? 0.35f : 0.12f, 2), Vector3.zero, Vector3.one);
        VFX.Trail(thing, Gold * 0.6f, what == What.Star ? 0.7f : 0.45f, 0.35f);
        spin = new Vector3(Random.Range(-90f, 90f), Random.Range(-60f, 60f), Random.Range(200f, 420f) * (x > p0.x ? -1f : 1f));
        ring = Light(3, Gold, out ringMat);
        ring.localPosition = new Vector3(x, 0.06f, -0.2f);
        ring.localRotation = Quaternion.Euler(76f, 0f, 0f);
        ring.localScale = new Vector3(2.6f, 2.6f, 1f);
        thing.localPosition = p0;
    }

    public override void Tick(float t, float dt) {
        float k = Mathf.Clamp01((t - born) / flight);
        ringMat.SetFloat("_K", k);
        ringMat.SetFloat("_Alpha", Mathf.Clamp01(k * 4f) * (1f - Mathf.Clamp01((t - hit) * 4f)));
        thing.localPosition = P(t);
        thing.Rotate(spin * dt, Space.Self);
        if (!At(hit, t, dt)) return;
        thing.gameObject.SetActive(false);
        Vector3 at = new Vector3(x, 0.3f, -0.4f);
        CathedralHall.Burst(W(at), 7, 7f);
        fight.Burst(at, 0.8f);
        fight.place.Ring(at, 0.6f);
        DevourerSounds.Play(DevourerSounds.Slam, W(at), 0.5f, Random.Range(1.2f, 1.6f));
        fight.cam.Shake(0.13f);
    }

    public override bool Hits(float t, Rect b) {
        Vector3 p = P(t);
        if (p.z > 1.3f) return false;
        Vector2 c = new Vector2(Mathf.Clamp(p.x, b.xMin, b.xMax), Mathf.Clamp(p.y, b.yMin, b.yMax));
        return Vector2.Distance(c, p) < Radius;
    }
}

// His broken chain, swung by both hands like a child's skipping rope. It comes round on the beat.
public class SkippingRope : Threat {
    public float first, period;                          // the first time it passes under him; how long one turn takes
    public int turns;
    const float Sag = 3.1f, Ends = 3.35f, Wide = 12.6f;
    Chain chain;
    Transform glow;
    Material glowMat;
    int said = -1, one, two;                             // the hands that turn it

    public static SkippingRope New(float first, float period, int turns, float damage = 6f) {
        return new SkippingRope { name = "Skipping rope", first = first, period = period, turns = turns, damage = damage, born = first - 1.5f, from = first - 0.1f, until = first + period * (turns - 1) + 0.1f, gone = first + period * (turns - 1) + 0.6f };
    }

    float Phase(float t) { return (t - first) / period * Mathf.PI * 2f; }
    float Y(float x, float phase) { float k = Mathf.Clamp01((x + Wide) / (2f * Wide)); return Ends - Sag * 4f * k * (1f - k) * Mathf.Cos(phase); }

    public override void Build() {
        Root();
        one = fight.Take(0, gone);
        two = fight.Take(1, gone);
        chain = DevourerKit.NewChain(root, 90, 0.8f, DevourerKit.Hot);
        glow = Light(0, Gold * 0.8f, out glowMat);
        glow.localPosition = new Vector3(0f, 0.2f, -0.2f);
        glow.localScale = new Vector3(20f, 0.7f, 1f);
        glowMat.SetFloat("_Aspect", 24f);
        fight.hud.Title("SKIP", "");
        DevourerSounds.Play(DevourerSounds.Rattle, null, 0.8f, 0.8f);
    }

    public override void Tick(float t, float dt) {
        float a = Phase(t), up = Mathf.Clamp01((t - born) / 0.5f), end = Mathf.Clamp01((gone - t) / 0.4f);
        Vector3 l = new Vector3(-Wide, Ends, 0f), r = new Vector3(Wide, Ends, 0f);
        float circle = 0.35f;
        Vector3 wob = new Vector3(0f, -Mathf.Cos(a), Mathf.Sin(a)) * circle;
        fight.Hand(one, l + wob + new Vector3(-0.6f, 1f, 1.2f), 22f);
        fight.Hand(two, r + wob + new Vector3(0.6f, 1f, 1.2f), 22f);
        if (end < 0.5f) { fight.Free(one); fight.Free(two); }
        chain.Between(W(l), W(r), new Vector3(0f, -Mathf.Cos(a), Mathf.Sin(a)) * Sag * up * end);
        float near = Mathf.Repeat(t - first + period, period) / period;      // 1 = about to pass
        glowMat.SetFloat("_K", near);
        glowMat.SetFloat("_Alpha", t < until ? 0.15f + near * near * 0.9f : 0f);
        int n = Mathf.FloorToInt((t - first) / period);
        if (n >= 0 && n != said && n < turns) {
            said = n;
            DevourerSounds.Play(DevourerSounds.Snap, null, 0.6f, 0.8f);
            MusicianSounds.Play(MusicianSounds.Dash, null, 0.8f, 0.7f);
            fight.cam.Shake(0.16f);
            for (int i = 0; i < 26; i++) FxLayers.Spark.Emit(W(new Vector3(Random.Range(-9f, 9f), 0.2f, -0.6f)), new Vector3(Random.Range(-2f, 2f), Random.Range(2f, 7f), -1f), Random.Range(0.06f, 0.13f), 0.45f, Glint);
            fight.place.Ring(Vector3.zero, 0.6f);
        }
    }

    public override bool Hits(float t, Rect b) {
        float a = Phase(t), turn = Mathf.Repeat(a + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
        if (Mathf.Abs(turn) > 0.42f || t < first - 0.12f) return false;      // elsewhere it is in front of him or behind him
        float y = Y(b.center.x, turn);
        return b.yMin < y + 0.22f && b.yMax > y - 0.22f;
    }
}

// Power 1. The chain he was tied with, its iron collar first: across the whole place at the height of the rival, and then, when
// he tears it back, again, at the height the rival is at by then.
public class ChainThrow : Threat {
    const float Warn = 0.5f, Out = 0.44f, Stuck = 0.5f, Back = 0.42f;
    public int dir;
    public float y, y2, start;
    Transform line, head;
    Material lineMat;
    Chain chain;
    bool aimed;
    int arm;

    public static ChainThrow New(int dir, float y, float start) {
        return new ChainThrow { name = "Chain", dir = dir, y = y, y2 = y, start = start, damage = 7f, born = start - Warn, from = start, until = start + Out + Stuck + Back, gone = start + Out + Stuck + Back + 0.25f };
    }

    float Return => start + Out + Stuck;
    Vector3 HeadAt(float t) {
        if (t < start) return new Vector3(-dir * 15f, y, 0f);
        if (t < start + Out) return new Vector3(-dir * 15f + dir * 28f * ((t - start) / Out), y, 0f);
        if (t < Return) return new Vector3(dir * 13f, Mathf.Lerp(y, y2, Mathf.Clamp01((t - start - Out) / (Stuck * 0.5f))), 0f);
        return new Vector3(dir * 13f - dir * 28f * ((t - Return) / Back), y2, 0f);
    }

    public override void Build() {
        Root();
        arm = fight.Take(dir > 0 ? 0 : 1, gone);
        line = Light(0, Gold * 0.7f, out lineMat);
        line.localScale = new Vector3(30f, 0.95f, 1f);
        lineMat.SetFloat("_Aspect", 30f);
        chain = DevourerKit.NewChain(root, 100, 0.72f, DevourerKit.Hot);
        head = ChainProjectile.Head(root, 1.9f);
        DevourerSounds.Play(DevourerSounds.Rattle, null, 0.9f);
    }

    public override void Tick(float t, float dt) {
        if (!aimed && t > start + Out + 0.06f) {                             // where is he now?
            aimed = true;
            y2 = fight.prey.s.y + 0.85f;
            DevourerSounds.Play(DevourerSounds.Rattle, null, 0.7f, 1.3f);
        }
        bool back = t > start + Out;
        float k = back ? Mathf.Clamp01((t - start - Out) / Stuck) : Mathf.Clamp01((t - born) / Warn), now = back ? Return : start;
        line.localPosition = new Vector3(0f, back ? y2 : y, 0.2f);
        line.localRotation = Quaternion.Euler(0f, 0f, (back ? -dir : dir) > 0 ? 0f : 180f);
        lineMat.SetFloat("_K", k);
        lineMat.SetFloat("_Alpha", back && !aimed ? 0f : (0.4f + 0.9f * k) * (1f - Mathf.Clamp01((t - now) * 5f)));
        Vector3 h = HeadAt(t), hand = new Vector3(-dir * 15.5f, Mathf.Lerp(4.2f, y + 0.6f, Mathf.Clamp01((t - born) / Warn)), 1.2f);
        head.localPosition = h;
        head.Rotate(0f, 0f, -dir * 1100f * dt);
        chain.Between(W(hand), W(h), Vector3.up * (t < start ? -0.4f : 0.25f * Mathf.Sin(t * 40f)));
        fight.Hand(arm, hand + new Vector3(-dir * 0.3f, 1f, 0.8f), 20f);
        if (t > until) fight.Free(arm);
        if (At(start, t, dt) || At(Return, t, dt)) { DevourerSounds.Play(DevourerSounds.Lance, null, 0.8f, 0.6f); fight.cam.Shake(0.22f); }
        if (At(start + Out, t, dt)) { DevourerSounds.Play(DevourerSounds.Break, null, 0.6f, 0.8f); fight.Burst(new Vector3(dir * 11.4f, y, -0.4f), 1f); fight.cam.Shake(0.3f); }
        if (t > start && t < start + Out || t > Return && t < until)
            for (int i = 0; i < 2; i++) FxLayers.Spark.Emit(W(h + Vector3.back * 0.5f), new Vector3(Random.Range(-6f, 6f), Random.Range(-3f, 6f), 0f), Random.Range(0.05f, 0.12f), 0.4f, Glint);
    }

    public override bool Hits(float t, Rect b) {
        if (t > start + Out && t < Return) return false;
        Vector3 h = HeadAt(t);
        return b.xMax > h.x - 1f && b.xMin < h.x + 1f && b.yMin < h.y + 0.5f && b.yMax > h.y - 0.5f;
    }
}

// Power 3. A hand comes down over him, waits, and closes. What it has caught it lifts and throws down on the stone.
public class Grab : Threat {
    const float Follow = 0.8f, Wait = 0.26f, Lift = 0.75f, Hold = 0.16f, Slam = 0.13f;
    public float start;
    float x, closes, caught = -1f, landing, y0;
    int arm;
    Transform ring, shade;
    Material ringMat, shadeMat;
    bool slammed;

    public static Grab New(float now, float x, int arm) {
        float c = now + Follow + Wait;
        return new Grab { name = "Grab", start = now, x = x, arm = arm, damage = 14f, born = now, closes = c, from = c, until = c + 0.1f, gone = c + 0.75f };
    }

    public override void Build() {
        Root();
        arm = fight.Take(arm, gone);
        ring = Light(3, DevourerKit.BloodHdr * 0.8f, out ringMat);
        ring.localRotation = Quaternion.Euler(76f, 0f, 0f);
        ring.localScale = new Vector3(3.4f, 3.4f, 1f);
        shade = Light(0, DevourerKit.BloodHdr * 0.5f, out shadeMat);
        shade.localScale = new Vector3(13f, 2.7f, 1f);
        shade.localRotation = Quaternion.Euler(0f, 0f, 90f);
        shadeMat.SetFloat("_Aspect", 5f);
        DevourerSounds.Play(DevourerSounds.Howl, null, 0.6f, 1.2f);
    }

    public override void Tick(float t, float dt) {
        float k = Mathf.Clamp01((t - born) / (Follow + Wait));
        if (t < start + Follow && !fight.prey.held) x = Mathf.MoveTowards(x, fight.prey.s.x, dt * 9f);
        ring.localPosition = new Vector3(x, 0.06f, -0.2f);
        ringMat.SetFloat("_K", k);
        float over = 1f - Mathf.Clamp01((t - closes) * 5f);
        ringMat.SetFloat("_Alpha", over);
        shade.localPosition = new Vector3(x, 6.4f, 0.3f);
        shadeMat.SetFloat("_K", k);
        shadeMat.SetFloat("_Alpha", (0.2f + 0.7f * k) * over);
        Vector3 hand;
        if (t < start + Follow) hand = new Vector3(x, 8.6f + 0.4f * Mathf.Sin(t * 9f), 1f);
        else if (t < closes) hand = new Vector3(x, Mathf.Lerp(9.6f, 6.4f, Mathf.InverseLerp(start + Follow, closes, t)), 1f);
        else hand = new Vector3(x, 4.2f, 0.9f);
        if (caught >= 0f) {
            float a = t - caught;
            float h = a < Lift ? Mathf.SmoothStep(0.3f, 6.4f, a / Lift) : a < Lift + Hold ? 6.4f + 0.5f * Mathf.Sin((a - Lift) / Hold * Mathf.PI) : Mathf.Lerp(6.4f, 0f, Mathf.Clamp01((a - Lift - Hold) / Slam));
            float px = Mathf.Lerp(x, landing, Mathf.Clamp01(a / Lift));
            HollowPrey p = fight.prey;
            if (!slammed) {
                p.s.x = px; p.s.y = Mathf.Max(h, a < Lift * 0.4f ? Mathf.Min(y0, h + 0.5f) : h); p.s.vy = 0f;
                p.spin = a < Lift + Hold ? 14f * Mathf.Sin(t * 38f) : 180f;
                hand = new Vector3(px, p.s.y + 3.7f, 0.9f);
                fight.cam.Shake(dt * 1.6f);
                if (a >= Lift + Hold + Slam) { slammed = true; fight.Slammed(this, px); }
            } else hand = new Vector3(px, 4.2f, 0.9f);
        } else if (At(closes + 0.1f, t, dt)) {                               // missed: it hits the stone
            fight.Burst(new Vector3(x, 0.2f, -0.4f), 1.4f);
            fight.place.Ring(new Vector3(x, 0f, 0f), 1f);
            DevourerSounds.Play(DevourerSounds.Slam, null, 0.8f);
            fight.cam.Shake(0.4f);
        }
        if (At(closes, t, dt)) DevourerSounds.Play(DevourerSounds.Snap, null, 0.8f, 0.6f);
        fight.Hand(arm, hand, t < closes - 0.05f ? 11f : 45f, new Vector3(0.12f * (arm == 3 ? 1f : -1f), 1f, 0.35f));
        if (t > gone - 0.1f) fight.Free(arm);
    }

    public override bool Hits(float t, Rect b) { return Mathf.Abs(b.center.x - x) < 1.2f + HollowPrey.Half * 0.5f && b.yMin < 7f; }

    // Called instead of the damage: first up, then down.
    public void Catch(float t) {
        caught = t;
        y0 = fight.prey.s.y;
        landing = fight.place.Footing(Mathf.Clamp(x, -HollowPlace.Edge + 1f, HollowPlace.Edge - 1f), t + 1.2f);
        until = 0f;
        gone = t + Lift + Hold + Slam + 0.55f;
        fight.Busy(arm, gone);
        fight.prey.held = true;
        DevourerSounds.Play(DevourerSounds.Roar, null, 0.6f, 1.3f);
        fight.lighting.Impact(0.05f);
        fight.hud.Title("GRABBED", "");
    }
}

// Power 4. He bends down over the longest piece of ground there is and bites it off. Whoever falls is eaten in one go.
public class GroundBite : Threat {
    public const float Warn = 1.55f;
    const float Plunge = 0.3f, Chew = 0.4f, Rise = 0.9f;
    public HollowPlace.Slab slab;
    public float bite;
    Transform mark;
    Material markMat;
    float crumbs;

    public static GroundBite New(HollowPlace.Slab slab, float now) {
        slab.eaten = now + Warn;
        return new GroundBite { name = "Devour", slab = slab, bite = now + Warn, born = now, from = now + Warn - 0.06f, until = now + Warn + 0.1f, gone = now + Warn + Chew + Rise, damage = 10f };
    }

    public override void Build() {
        Root();
        mark = Light(1, DevourerKit.BloodHdr * 0.8f, out markMat);
        mark.localPosition = new Vector3(slab.Middle, 3.4f, 0.8f);
        mark.localScale = new Vector3(slab.Length * 1.35f, 7f, 1f);
        fight.hud.Title("DEVOUR", "");
        DevourerSounds.Play(DevourerSounds.Pull, null, 1f, 1.25f);
        DevourerSounds.Play(DevourerSounds.Roar, null, 0.55f, 0.9f);
    }

    public override void Tick(float t, float dt) {
        float k = Mathf.Clamp01((t - born) / Warn);
        HollowPlace p = fight.place;
        slab.doom = t < bite ? k * k : 0f;
        slab.shake = t < bite ? k : 0f;
        markMat.SetFloat("_K", 0.7f * Mathf.Clamp01(k * 2f));
        markMat.SetFloat("_Alpha", t < bite ? 0.2f + 0.8f * k : Mathf.Clamp01(1f - (t - bite) * 5f));
        float plunge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(bite - Plunge, bite, t)), rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(bite + Chew, gone, t)), rear = Mathf.Sin(Mathf.Clamp01(k * 1.15f) * Mathf.PI * 0.5f) * (1f - plunge);
        p.leanSpeed = 34f;
        p.lean = new Vector3(slab.Middle * (0.55f * rear + plunge) * (1f - rise), 1.4f * rear - 7.1f * plunge * (1f - rise), (-13f * rear + 40f * plunge) * (1f - rise));
        p.titan.gape = t < bite ? Mathf.Lerp(0.4f, 1.3f, k) : t < bite + Chew ? 0.04f : 0.35f;
        p.titan.pitch = t < bite + Chew ? -14f * rear - 34f * plunge : 0f;
        p.titan.yaw = Mathf.Lerp(p.titan.yaw, 0f, plunge);
        p.titan.headSize = 1f + (0.12f * rear + 0.75f * plunge) * (1f - rise);
        p.hunger = Mathf.Max(p.hunger, t < bite ? k : 0f);
        p.titan.pull = Mathf.Max(p.titan.pull, k * (1f - rise));
        if (t < bite) {
            if ((crumbs -= dt) < 0f) { crumbs = 0.03f; Vector3 c = new Vector3(Random.Range(slab.x0, slab.x1), 0.1f, -0.8f); FxLayers.Ember.Emit(W(c), new Vector3((slab.Middle - c.x) * 0.6f, Random.Range(4f, 11f), 1f), Random.Range(0.08f, 0.22f), 0.8f, Glint); }
            fight.cam.Shake(dt * 1.5f * k);
        }
        if (!At(bite, t, dt)) return;
        for (int i = 0; i < 4; i++) CathedralHall.Burst(W(new Vector3(Mathf.Lerp(slab.x0, slab.x1, (i + 0.5f) / 4f), -0.3f, -0.5f)), 7, 10f);
        slab.t.gameObject.SetActive(false);
        fight.Burst(new Vector3(slab.Middle, 0.2f, -0.6f), 2.6f);
        for (int i = 0; i < 3; i++) p.Ring(new Vector3(slab.Middle + (i - 1) * 2f, 0f, i), 1.4f);
        DevourerSounds.Play(DevourerSounds.Snap, null, 1f, 0.5f);
        DevourerSounds.Play(DevourerSounds.Slam, null, 1f, 0.8f);
        DevourerSounds.Play(DevourerSounds.Gulp, null, 0.9f, 0.7f);
        fight.lighting.Impact(0.09f);
        fight.lighting.flash = 0.35f;
        fight.lighting.warp = 1f;
        fight.cam.Shake(0.9f);
        p.titan.flare = 1.6f;
        p.Pull(14);
    }

    // The teeth themselves.
    public override bool Hits(float t, Rect b) { return b.center.x > slab.x0 + 0.2f && b.center.x < slab.x1 - 0.2f && b.yMin < 1.2f; }
}
