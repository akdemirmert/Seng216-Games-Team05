using System.Collections.Generic;
using UnityEngine;

// The Musician: a gaunt, dead-pale pianist in a black tailcoat under a huge black hat, three sheets of music floating
// round him (MusicSheets). Same rig contract as CommanderModel (see EmpressLook.Frame). Registered with ClassLooks.
public static class MusicianLook {
    static readonly Color Skin = new Color(0.8f, 0.82f, 0.85f), Coat = new Color(0.022f, 0.022f, 0.028f), Hair = new Color(0.012f, 0.012f, 0.016f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() { ClassLooks.Register(HeroClass.Musician, Build, MusicianSkins.Block, MusicianDecor.Apply); }

    public static CommanderRig Build(Color team, int facing, Transform parent) {
        CommanderRig rig = EmpressLook.Frame(parent, facing, 1.06f, Vector3.zero, out CommanderIdle idle, out Transform offArm);
        Material skin = Mats.Lit(Skin, 0.3f), coat = Mats.Lit(Coat, 0.35f), satin = Mats.Lit(new Color(0.05f, 0.05f, 0.062f), 0.75f), hair = Mats.Lit(Hair, 0.6f);
        Material white = Mats.Lit(new Color(0.9f, 0.9f, 0.93f), 0.3f), shade = Mats.Lit(new Color(0.42f, 0.42f, 0.5f), 0.1f), accent = Mats.Lit(team, 0.4f);
        Transform t = idle.torso;
        Vector3 turn = new Vector3(0f, 22.5f, 0f);

        // long thin legs, shoes
        for (int s = -1; s <= 1; s += 2) {
            Part(rig.body, WorldMeshes.Frustum(6, 0.056f, 0.07f, 0.4f), new Vector3(s * 0.085f, 0.04f, 0f), Vector3.one, coat);
            Part(rig.body, WorldMeshes.Ball(0.07f), new Vector3(s * 0.088f, 0.04f, -0.045f), new Vector3(0.95f, 0.6f, 1.7f), satin);
        }
        // tailcoat: narrow waist, skirts down to the calves, open in front over the white shirt
        Part(t, WorldMeshes.Frustum(8, 0.27f, 0.165f, 0.34f), new Vector3(0f, 0.2f, 0.03f), new Vector3(1f, 1f, 0.85f), coat, turn);
        Part(t, WorldMeshes.Frustum(8, 0.163f, 0.215f, 0.36f), new Vector3(0f, 0.53f, 0f), new Vector3(1f, 1f, 0.8f), coat, turn);
        Part(t, WorldMeshes.Frustum(8, 0.212f, 0.1f, 0.06f), new Vector3(0f, 0.888f, 0f), new Vector3(1f, 1f, 0.8f), coat, turn);
        for (int s = -1; s <= 1; s += 2) {                                  // the tails and the lapels
            Part(t, WorldMeshes.Frustum(4, 0.02f, 0.11f, 0.5f), new Vector3(s * 0.08f, 0.04f, 0.2f), new Vector3(1f, 1f, 0.35f), coat, new Vector3(6f, 0f, s * -4f));
            Part(t, PrimitiveType.Cube, new Vector3(s * 0.07f, 0.73f, -0.176f), new Vector3(0.05f, 0.3f, 0.02f), satin, new Vector3(0f, s * -14f, s * -17f));
        }
        Part(t, PrimitiveType.Cube, new Vector3(0f, 0.75f, -0.163f), new Vector3(0.11f, 0.25f, 0.02f), white);
        Part(t, WorldMeshes.Frustum(8, 0.075f, 0.07f, 0.07f), new Vector3(0f, 0.895f, 0f), Vector3.one, white, turn);                     // collar
        for (int s = -1; s <= 1; s += 2) Part(t, PrimitiveType.Cube, new Vector3(s * 0.04f, 0.885f, -0.178f), new Vector3(0.07f, 0.05f, 0.025f), satin, new Vector3(0f, 0f, s * 16f));   // bow tie
        Part(t, PrimitiveType.Cube, new Vector3(-0.115f, 0.76f, -0.172f), new Vector3(0.045f, 0.03f, 0.02f), accent, new Vector3(0f, 0f, -12f));

        Arm(rig.armPivot, coat, white, skin);
        Arm(offArm, coat, white, skin);

        // long pale face, sunken eyes, black hair to the shoulders
        Transform h = rig.head;
        Part(h, WorldMeshes.Ball(0.205f), new Vector3(0f, 0.225f, 0f), new Vector3(0.88f, 1.16f, 0.92f), skin);
        Part(h, WorldMeshes.Ball(0.075f), new Vector3(0f, 0.045f, -0.085f), new Vector3(1f, 0.8f, 1f), skin);                             // chin
        Transform eyes = EmpressKit.Pivot("Eyes", h, new Vector3(0f, 0.225f, 0f));
        idle.eyes = eyes;
        Material ink = Mats.Lit(new Color(0.02f, 0.02f, 0.03f), 0.8f);
        for (int s = -1; s <= 1; s += 2) {
            Part(h, WorldMeshes.Ball(0.05f), new Vector3(s * 0.072f, 0.215f, -0.158f), new Vector3(1f, 0.95f, 0.5f), shade);
            Part(eyes, WorldMeshes.Ball(0.026f), new Vector3(s * 0.072f, -0.008f, -0.182f), new Vector3(1f, 0.85f, 0.6f), ink);
            Part(eyes, WorldMeshes.Ball(0.007f), new Vector3(s * 0.072f + 0.008f, 0f, -0.199f), Vector3.one, Mats.Unlit(Color.white));
            Part(h, PrimitiveType.Cube, new Vector3(s * 0.074f, 0.268f, -0.183f), new Vector3(0.07f, 0.013f, 0.02f), hair, new Vector3(0f, 0f, s * -13f));
            Part(h, WorldMeshes.Frustum(5, 0.02f, 0.075f, 0.42f), new Vector3(s * 0.165f, -0.13f, -0.02f), new Vector3(0.8f, 1f, 1.1f), hair, new Vector3(0f, 0f, s * 3f));
        }
        Part(h, WorldMeshes.Ball(0.024f), new Vector3(0f, 0.165f, -0.196f), new Vector3(0.75f, 1.6f, 0.9f), skin);                        // a long nose
        Part(h, PrimitiveType.Cube, new Vector3(0f, 0.098f, -0.172f), new Vector3(0.075f, 0.009f, 0.02f), Mats.Lit(new Color(0.3f, 0.2f, 0.24f), 0.3f), new Vector3(0f, 0f, -5f));
        Transform back = EmpressKit.Pivot("Hair", h, new Vector3(0f, 0.27f, 0.07f));
        Part(back, WorldMeshes.Frustum(8, 0.11f, 0.2f, 0.5f), new Vector3(0f, -0.46f, 0f), new Vector3(1f, 1f, 0.6f), hair);
        idle.cape = back;

        // the hat: a brim wider than his shoulders, pulled down over one eye
        Transform hat = EmpressKit.Pivot("Hat", h, new Vector3(0f, 0.33f, 0f), new Vector3(-7f, 0f, -7f));
        Part(hat, WorldMeshes.Frustum(24, 0.47f, 0.45f, 0.022f), Vector3.zero, Vector3.one, coat);
        Part(hat, WorldMeshes.Frustum(24, 0.44f, 0.22f, 0.05f), new Vector3(0f, 0.018f, 0f), Vector3.one, coat);
        Part(hat, WorldMeshes.Frustum(20, 0.222f, 0.19f, 0.27f), new Vector3(0f, 0.03f, 0f), Vector3.one, coat);
        Part(hat, WorldMeshes.Frustum(20, 0.19f, 0.14f, 0.035f), new Vector3(0f, 0.3f, 0f), Vector3.one, coat);
        Part(hat, WorldMeshes.Frustum(20, 0.228f, 0.223f, 0.055f), new Vector3(0f, 0.055f, 0f), Vector3.one, satin);

        rig.renderers = rig.GetComponentsInChildren<MeshRenderer>(true);
        MusicSheets.Build(rig.body.parent);
        return rig;
    }

    // A black sleeve, a white cuff, a pale hand with long fingers.
    static void Arm(Transform pivot, Material coat, Material white, Material skin) {
        Part(pivot, WorldMeshes.Ball(0.078f), Vector3.zero, Vector3.one, coat);
        Part(pivot, WorldMeshes.Frustum(6, 0.05f, 0.064f, 0.34f), new Vector3(0f, -0.35f, 0f), Vector3.one, coat);
        Part(pivot, WorldMeshes.Frustum(6, 0.054f, 0.054f, 0.03f), new Vector3(0f, -0.375f, 0f), Vector3.one, white);
        Part(pivot, WorldMeshes.Ball(0.042f), new Vector3(0f, -0.405f, 0f), new Vector3(1f, 1.1f, 0.8f), skin);
        for (int k = -1; k <= 1; k++) EmpressKit.Rod(pivot, new Vector3(k * 0.018f, -0.42f, 0f), new Vector3(k * 0.032f, -0.515f, 0f), 0.012f, 0.007f, skin);
    }

    static GameObject Part(Transform parent, Mesh mesh, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default) { return ModelKit.MeshPart(parent, mesh, pos, scale, m, euler); }
    static GameObject Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default) { return ModelKit.Part(parent, type, pos, scale, m, euler); }
}

// Three pages of his music circling him. A page that burns curls up and is gone; a time rewind puts it back.
public class MusicSheets : MonoBehaviour {
    class Page { public Transform t; public Material m; public float burn; public bool lit; }
    readonly Page[] pages = new Page[3];
    Commander owner;
    float turn;

    public static MusicSheets Build(Transform figure) {
        GameObject go = ModelKit.Root("Sheets", figure);
        MusicSheets s = go.AddComponent<MusicSheets>();
        for (int i = 0; i < 3; i++) {
            Page p = s.pages[i] = new Page { m = MusicianKit.NewMat("Paper") };
            p.m.SetFloat("_Seed", 3f + 7.3f * i);
            p.t = ModelKit.MeshPart(go.transform, MusicianKit.PageMesh, Vector3.zero, new Vector3(0.36f, 0.48f, 1f), p.m, default, "Page").transform;
        }
        ModelKit.Shadows(go, false, false);
        s.Place(0f);
        return s;
    }

    void Start() { owner = GetComponentInParent<Commander>(); }

    // How many are burnt; a page that was whole until now burns in front of everybody.
    public void Show(int burnt) {
        for (int i = 0; i < 3; i++) {
            Page p = pages[i];
            bool lit = i < burnt;
            if (lit && !p.lit) { MusicianSounds.Play(MusicianSounds.Burn, p.t.position, 0.9f); VFX.Sparks(p.t.position, new Color(1f, 0.5f, 0.12f), 14); }
            if (!lit) p.burn = 0f;
            p.lit = lit;
        }
    }

    void Update() {
        turn += Time.deltaTime;
        Place(turn);
        foreach (Page p in pages) {
            if (p.lit && p.burn < 1f) {
                p.burn = Mathf.MoveTowards(p.burn, 1f, Time.deltaTime / 1.5f);
                if (Random.value < Time.deltaTime * 26f) FxLayers.Ember.Emit(p.t.position + (Vector3)Random.insideUnitCircle * 0.2f, new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.6f, 1.6f), 0f), Random.Range(0.05f, 0.12f), 1f, new Color(1f, 0.45f, 0.1f));
            }
            p.m.SetFloat("_Burn", p.burn);
            p.t.gameObject.SetActive(p.burn < 1f && (owner == null || !owner.dead));
        }
    }

    void Place(float t) {
        for (int i = 0; i < 3; i++) {
            float a = t * 0.8f + i * Mathf.PI * 2f / 3f + 0.6f;
            pages[i].t.localPosition = new Vector3(Mathf.Sin(a) * 0.86f, 0.95f + 0.16f * Mathf.Sin(t * 1.3f + i * 2.1f), -0.25f - Mathf.Cos(a) * 0.42f);
            pages[i].t.localRotation = Quaternion.Euler(12f * Mathf.Sin(t * 1.1f + i), Mathf.Sin(a) * -38f, 11f * Mathf.Sin(t * 0.9f + i * 1.7f) - Mathf.Sin(a) * 8f);
        }
    }

    void OnDestroy() { foreach (Page p in pages) if (p != null && p.m != null) Destroy(p.m); }
}

// The count behind the pages: every turn in which he is hurt burns one (a turn, not a hit: a salvo would burn all three at
// once). When the last is gone and he still stands, the battle goes to the cathedral (CathedralFinale).
public class MusicBook : TurnEffect {
    int burnt, lastTurn = -1;
    MusicSheets sheets;

    public static MusicBook Of(Fortress f) {
        foreach (TurnEffect e in All) if (e is MusicBook b && b.owner == f) return b;
        return null;
    }

    public static void Open(Fortress f) {
        if (f.commander == null || Of(f) != null) return;
        MusicBook b = new GameObject("Music book").AddComponent<MusicBook>();
        b.Init(f, f);
        b.createdTurn = -1;                                   // older than any moment time can be turned back to
        b.sheets = f.commander.GetComponentInChildren<MusicSheets>();
        f.commander.Hurt += b.OnHurt;
    }

    public bool Finished => burnt >= 3;
    public bool played;                                       // the concert has been given
    public Fortress LastBy { get; private set; }              // who burnt the last page
    public override string StatusText => Finished ? null : "Music " + (3 - burnt);
    public override Color StatusColor => new Color(0.92f, 0.9f, 0.82f);
    public override int RewindState { get => burnt; set { burnt = value; lastTurn = -1; if (sheets != null) sheets.Show(burnt); } }

    void OnHurt(float amount) {
        int turn = BattleManager.I != null ? BattleManager.I.Turn : 0;
        if (Finished || turn == lastTurn || amount < 0.5f || !owner.CommanderAlive) return;
        lastTurn = turn;
        BurnOne();
    }

    public void BurnOne() {
        burnt++;
        Fortress now = BattleManager.I != null ? BattleManager.I.Current : null;
        if (now != null && now.team != owner.team) LastBy = now;
        if (sheets != null) sheets.Show(burnt);
    }

    void OnDestroy() { if (owner != null && owner.commander != null) owner.commander.Hurt -= OnHurt; }
}

// His house: the ordinary blocks in cold grey stone and black wood.
public static class MusicianSkins {
    static readonly Dictionary<int, Material> made = new Dictionary<int, Material>();

    public static Material Block(BlockMaterial m, int stage) {
        if (m == BlockMaterial.Ice || m == BlockMaterial.Explosive || GameAssets.I == null) return null;
        int key = (int)m * 4 + stage;
        if (made.TryGetValue(key, out Material mat) && mat != null) return mat;
        Texture2D tex = TexKit.Block(m, stage);
        if (m == BlockMaterial.Glass) mat = Mats.Transparent(new Color(0.55f, 0.62f, 0.95f, 0.95f), 0.95f, tex);
        else mat = Mats.LitTex(tex, m == BlockMaterial.Wood ? new Color(0.2f, 0.17f, 0.19f) : m == BlockMaterial.Metal ? new Color(0.55f, 0.57f, 0.66f) : new Color(0.6f, 0.62f, 0.72f), 0.28f);
        return made[key] = mat;
    }
}

// Slim gothic spires with crosses on the turrets, candelabra for torches, gilded notes for the shield.
public static class MusicianDecor {
    public static void Apply(Fortress f) {
        FortressPlan plan = f.blueprint as FortressPlan;
        if (plan != null && f.blocks.Count == plan.blocks.Count)
            foreach (DecorAnchor a in plan.decor) {
                Block host = a.block >= 0 && a.block < f.blocks.Count ? f.blocks[a.block] : null;
                if (host == null) continue;
                if (a.kind == DecorKind.TurretRoof) Spire(host, a.local);
                else if (a.kind == DecorKind.Torch) Candles(host.transform, a.local);
                else if (a.kind == DecorKind.Shield) MusicianKit.NoteModel(EmpressKit.Pivot("Note", host.transform, a.local + new Vector3(0f, 0.02f, -0.05f)), 0.42f, Mats.Lit(new Color(0.82f, 0.66f, 0.32f), 0.75f, 0.8f), true);
            }
        if (BattleManager.I == null) return;                  // the menu's backdrop: looks only
        MusicBook.Open(f);
        MusicianSounds.WarmUp();
        MusicianSounds.Prepare();
        CathedralSong.Preload();
    }

    static void Spire(Block turret, Vector3 at) {
        Transform root = EmpressKit.Pivot("Spire", turret.transform, at);
        float r = 0.5f * Mathf.Min(turret.size.x, turret.size.z) * 1.1f;
        Material slate = Mats.Lit(new Color(0.07f, 0.075f, 0.1f), 0.45f), iron = Mats.Lit(new Color(0.3f, 0.31f, 0.36f), 0.7f, 0.8f);
        ModelKit.MeshPart(root, WorldMeshes.Frustum(8, r, 0.04f, 1.9f), Vector3.zero, Vector3.one, slate);
        for (int k = 0; k < 4; k++) {
            float a = (45f + 90f * k) * Mathf.Deg2Rad;
            ModelKit.MeshPart(root, WorldMeshes.Frustum(4, 0.07f, 0f, 0.6f), new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * 0.92f, Vector3.one, slate);
        }
        ModelKit.Part(root, PrimitiveType.Cube, new Vector3(0f, 2.05f, 0f), new Vector3(0.04f, 0.36f, 0.04f), iron);
        ModelKit.Part(root, PrimitiveType.Cube, new Vector3(0f, 2.1f, 0f), new Vector3(0.2f, 0.04f, 0.04f), iron);
        Transform flag = turret.transform.Find("Flag");
        if (flag != null) flag.localPosition = at + Vector3.up * 1.3f;
    }

    static void Candles(Transform host, Vector3 at) {
        Transform root = EmpressKit.Pivot("Candelabrum", host, at + new Vector3(0f, 0f, -0.12f));
        Material iron = Mats.Lit(new Color(0.06f, 0.06f, 0.07f), 0.6f, 0.6f), wax = Mats.Lit(new Color(0.93f, 0.9f, 0.82f), 0.4f), flame = Mats.Emissive(new Color(1f, 0.7f, 0.3f), new Color(3f, 1.7f, 0.6f));
        ModelKit.Part(root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.3f, 0.025f, 0.04f), iron);
        for (int k = -1; k <= 1; k++) {
            ModelKit.MeshPart(root, WorldMeshes.Frustum(6, 0.024f, 0.022f, 0.16f), new Vector3(k * 0.12f, 0f, 0f), Vector3.one, wax);
            ModelKit.MeshPart(root, WorldMeshes.Ball(0.022f), new Vector3(k * 0.12f, 0.195f, 0f), new Vector3(0.8f, 1.7f, 0.8f), flame);
        }
    }
}
