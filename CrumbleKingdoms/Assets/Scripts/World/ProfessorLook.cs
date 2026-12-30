using System.Collections.Generic;
using UnityEngine;

// The Professor: short black hair, rectangular glasses, a navy jumper over a shirt with an open striped collar, a class folder in
// the player's colour under his arm. Sculpted (ProfessorKit). Same rig contract as CommanderModel (see EmpressLook.Frame).
// His other self (HeroClass.ProfessorGiant) is ProfessorTitan; here only a small statue of it, for the pictures in the HUD.
public static class ProfessorLook {
    const float HeadSize = 0.262f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() {
        ClassLooks.Register(HeroClass.Professor, Build, ProfessorHouse.Block, ProfessorHouse.Decorate);
        ClassLooks.Register(HeroClass.ProfessorGiant, BuildGiant, ProfessorHouse.Block, ProfessorHouse.Decorate);
    }

    public static CommanderRig Build(Color team, int facing, Transform parent) {
        CommanderRig rig = EmpressLook.Frame(parent, facing, 1.06f, Vector3.zero, out CommanderIdle idle, out Transform offArm);
        rig.armRest = 13f;
        ProfessorKit.Piece(idle.torso, ProfessorKit.Part.Body, Vector3.zero, Vector3.one);
        rig.head.localPosition = new Vector3(0f, 0.915f, 0f);
        idle.eyes = Head(rig.head, HeadSize);
        rig.armPivot.localPosition = new Vector3(0.244f, 0.83f, 0.034f);
        rig.hand.localPosition = new Vector3(0f, -0.48f, 0f);
        ProfessorKit.Piece(rig.armPivot, ProfessorKit.Part.Arm, Vector3.zero, Vector3.one).transform.localRotation = Quaternion.Euler(0f, 75f, 0f);      // his palms look at his legs
        offArm.localPosition = new Vector3(-0.245f, 0.83f, -0.03f);
        ProfessorKit.Piece(offArm, ProfessorKit.Part.Arm, Vector3.zero, new Vector3(-1f, 1f, 1f)).transform.localRotation = Quaternion.Euler(0f, -75f, 0f);
        // the class folder
        Transform folder = EmpressKit.Pivot("Folder", offArm, new Vector3(0.035f, -0.4f, -0.03f), new Vector3(0f, 62f, 6f));
        ModelKit.Part(folder, PrimitiveType.Cube, Vector3.zero, new Vector3(0.25f, 0.34f, 0.02f), Mats.Lit(team, 0.4f));
        ModelKit.Part(folder, PrimitiveType.Cube, new Vector3(0.006f, 0.012f, 0.018f), new Vector3(0.235f, 0.33f, 0.018f), Mats.Lit(new Color(0.93f, 0.92f, 0.88f), 0.1f));
        ModelKit.Part(folder, PrimitiveType.Cube, new Vector3(0f, 0f, 0.036f), new Vector3(0.25f, 0.34f, 0.018f), Mats.Lit(team, 0.4f));
        rig.renderers = rig.GetComponentsInChildren<MeshRenderer>(true);
        return rig;
    }

    // Head, glasses and eyes on `at`; returns the eyes (they can shut).
    public static Transform Head(Transform at, float size) {
        ProfessorKit.Piece(at, ProfessorKit.Part.Head, Vector3.zero, Vector3.one * size);
        ProfessorKit.Piece(at, ProfessorKit.Part.Glasses, new Vector3(0f, 1.36f * size, 0f), Vector3.one * size);
        Transform eyes = EmpressKit.Pivot("Eyes", at, new Vector3(0f, 1.36f * size, 0f));
        ProfessorKit.Piece(eyes, ProfessorKit.Part.Eyes, Vector3.zero, Vector3.one * size);
        return eyes;
    }

    static CommanderRig BuildGiant(Color team, int facing, Transform parent) {
        CommanderRig rig = EmpressLook.Frame(parent, facing, 1f, Vector3.zero, out CommanderIdle idle, out Transform offArm);
        ProfessorTitan.Statue(rig.body, 0.234f, out Transform head);
        rig.head.localPosition = head.localPosition * 0.234f;
        rig.renderers = rig.GetComponentsInChildren<MeshRenderer>(true);
        return rig;
    }
}

// His fortress: a faculty. Warm oak, pale stone, blackboard green iron; books on the towers, reading lamps, blackboards.
public static class ProfessorHouse {
    static readonly Dictionary<int, Material> made = new Dictionary<int, Material>();

    public static Material Block(BlockMaterial m, int stage) {
        if (m == BlockMaterial.Ice || m == BlockMaterial.Explosive || GameAssets.I == null) return null;
        int key = (int)m * 4 + stage;
        if (made.TryGetValue(key, out Material mat) && mat != null) return mat;
        Texture2D tex = TexKit.Block(m, stage);
        if (m == BlockMaterial.Glass) mat = Mats.Transparent(new Color(0.75f, 0.9f, 1f, 0.9f), 0.95f, tex);
        else mat = Mats.LitTex(tex, m == BlockMaterial.Wood ? new Color(0.86f, 0.6f, 0.38f) : m == BlockMaterial.Metal ? new Color(0.36f, 0.62f, 0.48f) : new Color(1f, 0.9f, 0.74f), 0.22f);
        return made[key] = mat;
    }

    public static void Decorate(Fortress f) {
        FortressPlan plan = f.blueprint as FortressPlan;
        if (plan != null && f.blocks.Count == plan.blocks.Count)
            foreach (DecorAnchor a in plan.decor) {
                Block host = a.block >= 0 && a.block < f.blocks.Count ? f.blocks[a.block] : null;
                if (host == null) continue;
                if (a.kind == DecorKind.TurretRoof) Books(host, a.local);
                else if (a.kind == DecorKind.Torch) Lamp(host.transform, a.local);
                else if (a.kind == DecorKind.Shield) Board(host.transform, a.local);
            }
        CopyWatch.Open(f);
        if (BattleManager.I != null) Runner.Run(ProfessorSounds.WarmUp());
        IconRenderer.Portrait(HeroClass.ProfessorGiant);      // the pictures of what he may become
        IconRenderer.Cutout(HeroClass.ProfessorGiant);
        for (int i = 0; i < 4; i++) IconRenderer.Weapon(WeaponDefs.ForClass(HeroClass.ProfessorGiant, i).id);
    }

    static GameObject Box(Transform t, Vector3 at, Vector3 size, Material m, Vector3 turn = default) { return ModelKit.Part(t, PrimitiveType.Cube, at, size, m, turn); }

    // A pile of textbooks with a graduation cap on top.
    static void Books(Block turret, Vector3 at) {
        Transform root = EmpressKit.Pivot("Books", turret.transform, at);
        float w = Mathf.Min(turret.size.x, turret.size.z) * 1.05f, y = 0f;
        Color[] covers = { new Color(0.55f, 0.09f, 0.1f), new Color(0.1f, 0.24f, 0.5f), new Color(0.12f, 0.38f, 0.24f) };
        Material page = Mats.Lit(new Color(0.93f, 0.9f, 0.82f), 0.1f), dark = Mats.Lit(new Color(0.035f, 0.035f, 0.05f), 0.35f), gold = Mats.Lit(new Color(0.85f, 0.65f, 0.25f), 0.6f, 0.5f);
        for (int k = 0; k < 3; k++) {
            float h = 0.2f - 0.02f * k, s = w * (1f - 0.1f * k);
            Transform b = EmpressKit.Pivot("Book", root, new Vector3(0f, y + h * 0.5f, 0f), new Vector3(0f, k * 17f - 13f, 0f));
            Material cover = Mats.Lit(covers[k], 0.35f);
            Box(b, new Vector3(0f, h * 0.42f, 0f), new Vector3(s, h * 0.16f, s * 0.8f), cover);
            Box(b, new Vector3(0f, -h * 0.42f, 0f), new Vector3(s, h * 0.16f, s * 0.8f), cover);
            Box(b, new Vector3(0f, 0f, -s * 0.38f), new Vector3(s, h, s * 0.05f), cover);
            Box(b, new Vector3(0f, 0f, 0.02f), new Vector3(s * 0.94f, h * 0.7f, s * 0.74f), page);
            Box(b, new Vector3(0f, 0f, -s * 0.41f), new Vector3(s * 0.4f, h * 0.24f, s * 0.02f), gold);
            y += h;
        }
        Transform cap = EmpressKit.Pivot("Cap", root, new Vector3(0f, y, 0f), new Vector3(-4f, 24f, 5f));
        ModelKit.MeshPart(cap, WorldMeshes.Frustum(12, w * 0.25f, w * 0.27f, 0.16f), Vector3.zero, Vector3.one, dark);
        Box(cap, new Vector3(0f, 0.18f, 0f), new Vector3(w * 0.8f, 0.035f, w * 0.8f), dark);
        EmpressKit.Rod(cap, new Vector3(0f, 0.2f, 0f), new Vector3(-w * 0.4f, 0.19f, -w * 0.4f), 0.012f, 0.012f, gold);
        EmpressKit.Rod(cap, new Vector3(-w * 0.4f, 0.2f, -w * 0.4f), new Vector3(-w * 0.41f, -0.05f, -w * 0.41f), 0.012f, 0.035f, gold);
        Transform flag = turret.transform.Find("Flag");
        if (flag != null) flag.localPosition = at + Vector3.up * (y + 0.15f);
    }

    static void Lamp(Transform host, Vector3 at) {
        Transform root = EmpressKit.Pivot("Reading lamp", host, at + new Vector3(0f, -0.08f, -0.12f));
        Material brass = Mats.Lit(new Color(0.72f, 0.52f, 0.22f), 0.65f, 0.6f);
        Box(root, Vector3.zero, new Vector3(0.24f, 0.03f, 0.14f), brass);
        EmpressKit.Rod(root, Vector3.zero, new Vector3(0f, 0.27f, 0f), 0.014f, 0.014f, brass);
        ModelKit.MeshPart(root, WorldMeshes.Dome(12, 4, 0.13f), new Vector3(0f, 0.24f, -0.03f), new Vector3(1.35f, 0.75f, 0.9f), Mats.Emissive(new Color(0.05f, 0.4f, 0.22f), new Color(0.05f, 0.5f, 0.26f), 0.8f));
        ModelKit.MeshPart(root, WorldMeshes.Ball(0.05f), new Vector3(0f, 0.22f, -0.05f), new Vector3(1.6f, 0.7f, 1f), Mats.Emissive(new Color(1f, 0.9f, 0.6f), new Color(2.4f, 1.9f, 1f)));
    }

    static void Board(Transform host, Vector3 at) {
        Transform root = EmpressKit.Pivot("Blackboard", host, at + new Vector3(0f, 0f, -0.05f));
        Material chalk = Mats.Unlit(new Color(0.86f, 0.92f, 0.88f));
        Box(root, Vector3.zero, new Vector3(0.74f, 0.52f, 0.04f), Mats.Lit(new Color(0.42f, 0.25f, 0.13f), 0.3f));
        Box(root, new Vector3(0f, 0f, -0.012f), new Vector3(0.66f, 0.44f, 0.03f), Mats.Lit(new Color(0.05f, 0.17f, 0.12f), 0.15f));
        Material green = Mats.Unlit(new Color(0.35f, 0.95f, 0.55f)), yellow = Mats.Unlit(new Color(1f, 0.85f, 0.4f));
        float[,] code = { { 0f, 0.1f, 0.2f }, { 0.06f, 0.14f, 0.14f }, { 0.12f, 0.08f, 0.24f }, { 0.12f, 0.2f, 0.08f }, { 0.06f, 0.05f, 0f }, { 0f, 0.05f, 0f } };       // indent, keyword, the rest
        for (int k = 0; k < 6; k++) {
            float x = -0.27f + code[k, 0], y = 0.155f - 0.062f * k;
            Box(root, new Vector3(x + code[k, 1] * 0.5f, y, -0.029f), new Vector3(code[k, 1], 0.022f, 0.004f), k % 2 == 0 ? green : yellow);
            if (code[k, 2] > 0f) Box(root, new Vector3(x + code[k, 1] + 0.03f + code[k, 2] * 0.5f, y, -0.029f), new Vector3(code[k, 2], 0.022f, 0.004f), chalk);
        }
    }
}
