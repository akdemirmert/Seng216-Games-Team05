using System;
using System.Collections.Generic;
using UnityEngine;

// The people of the last concert: Beethoven, Paganini, Bach and the giant at the organ. Sculpted beforehand (distance fields)
// into Resources/Musician/Figures.bytes; a vertex colour says what a surface is (r / 16: skin, eye, hair, coat, satin, linen,
// wood, gold, ebony, paper, waistcoat) and how open it lies (g). Bones run from their joint along +y.
public static class Figures {
    static readonly string[] names = { "BHead", "PHead", "JHead", "BCoat", "PCoat", "JCoat", "Upper", "Fore", "ForeJ", "UpperP", "ForeP", "HPiano", "HBow", "HStop", "HRoll", "HFlat", "Violin", "Bow", "Piano", "Sheet", "Roll",
                                       "GCoat", "GHead", "GEyes", "GHair", "GHat", "GLegs", "GBench", "GUpper", "GFore", "GHand" };
    static Dictionary<string, Mesh> parts;

    public static void Load() {
        if (parts != null && parts["Bow"] != null) return;
        parts = new Dictionary<string, Mesh>();
        byte[] b = Resources.Load<TextAsset>("Musician/Figures").bytes;
        int at = 4;
        foreach (string name in names) {
            int nv = BitConverter.ToInt32(b, at), nt = BitConverter.ToInt32(b, at + 4);
            Vector3 lo = V(b, at + 8), size = V(b, at + 20) / 65535f;
            ushort[] p = new ushort[nv * 3], t = new ushort[nt];
            Buffer.BlockCopy(b, at += 32, p, 0, nv * 6);
            Buffer.BlockCopy(b, at += nv * 6, t, 0, nt * 2);
            int n = at += nt * 2, c = at += nv * 3;
            at += nv * 2;
            Vector3[] v = new Vector3[nv], nor = new Vector3[nv];
            Color32[] col = new Color32[nv];
            for (int i = 0; i < nv; i++) {
                v[i] = new Vector3(lo.x + p[i * 3] * size.x, lo.y + p[i * 3 + 1] * size.y, lo.z + p[i * 3 + 2] * size.z);
                nor[i] = new Vector3((sbyte)b[n + i * 3], (sbyte)b[n + i * 3 + 1], (sbyte)b[n + i * 3 + 2]) / 127f;
                col[i] = new Color32(b[c + i * 2], b[c + i * 2 + 1], 0, 255);
            }
            Mesh m = parts[name] = new Mesh { name = name, vertices = v, normals = nor, colors32 = col };
            m.SetTriangles(t, 0);
        }
    }

    static Vector3 V(byte[] b, int at) { return new Vector3(BitConverter.ToSingle(b, at), BitConverter.ToSingle(b, at + 4), BitConverter.ToSingle(b, at + 8)); }

    public static Transform Part(Transform parent, string name, Material m, Vector3 at = default, float scale = 1f) {
        Load();
        Transform t = ModelKit.MeshPart(parent, parts[name], at, Vector3.one * scale, m, default, name).transform;
        CathedralKit.Plain(t.gameObject);
        return t;
    }

    // An arm of two bones with a hand at its end. The hands are sculpted as right hands.
    public class Limb {
        readonly Transform upper, fore, hand;
        readonly float u, f;
        public Vector3 shoulder, pole;                       // pole: where the elbow points

        public Limb(Transform parent, Material cloth, Material skin, string upper, string fore, string hand, float u, float f, bool left) {
            this.u = u; this.f = f;
            this.upper = Part(parent, upper, cloth);
            this.fore = Part(parent, fore, cloth);
            this.hand = Part(parent, hand, skin);
            if (left) this.hand.localScale = new Vector3(-1f, 1f, 1f);
        }

        public void Reach(Vector3 wrist, Quaternion palm) {
            Vector3 d = wrist - shoulder, way = d.normalized;
            float l = Mathf.Clamp(d.magnitude, Mathf.Abs(u - f) + 0.01f, u + f - 0.01f), a = (u * u - f * f + l * l) / (2f * l);
            Vector3 bend = Vector3.ProjectOnPlane(pole, way).normalized, elbow = shoulder + way * a + bend * Mathf.Sqrt(Mathf.Max(0f, u * u - a * a));
            wrist = shoulder + way * l;
            Bone(upper, shoulder, elbow - shoulder, bend);
            Bone(fore, elbow, wrist - elbow, bend);
            hand.localPosition = wrist;
            hand.localRotation = palm;
        }

        // The outside of the sleeve faces where the elbow really is; towards the pole alone it would turn over whenever the arm is folded.
        void Bone(Transform t, Vector3 at, Vector3 along, Vector3 bend) {
            t.localPosition = at;
            t.localRotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(bend, along), along);
        }
    }

    // ------------------------------------------------------------------ the three guests, playing (they look along -z)
    public class Guest {
        readonly CathedralPowers.Power who;
        readonly Transform root, torso, head, bow, roll, sheet;
        readonly Limb left, right;
        // how the violin lies: along its neck, out of its top, along the bow towards the hand
        static readonly Vector3 Chin = new Vector3(0.5f, 4.9f, -0.98f), Neck = new Vector3(0.74f, 0.1f, -0.66f).normalized;
        readonly Vector3 top, draw;

        public Guest(CathedralPowers.Power p, Transform at, Material m) {
            who = p;
            bool b = p == CathedralPowers.Power.Beethoven, v = p == CathedralPowers.Power.Paganini;
            root = EmpressKit.Pivot("Guest", at, Vector3.zero, new Vector3(0f, b ? -58f : 0f, 0f));
            torso = EmpressKit.Pivot("Torso", root, Vector3.zero);
            Part(torso, b ? "BCoat" : v ? "PCoat" : "JCoat", m);
            head = Part(torso, b ? "BHead" : v ? "PHead" : "JHead", m, new Vector3(0f, 4.95f, 0.05f));
            string upper = v ? "UpperP" : "Upper", fore = b ? "Fore" : v ? "ForeP" : "ForeJ";
            float u = v ? 3.4f : 3.3f, f = v ? 3f : 2.9f, wide = b ? 2.25f : v ? 1.95f : 2.3f;
            Transform holds = b ? root : torso;                                          // Beethoven's hands stay on the keys when he leans
            left = new Limb(holds, m, m, upper, fore, b ? "HPiano" : v ? "HStop" : "HFlat", u, f, true) { shoulder = new Vector3(wide, 4.15f, 0f), pole = b ? new Vector3(1.6f, -1.2f, 0.9f) : v ? new Vector3(0.5f, -1.3f, 0.2f) : new Vector3(1f, -1f, 0.5f) };
            right = new Limb(holds, m, m, upper, fore, b ? "HPiano" : v ? "HBow" : "HRoll", u, f, false) { shoulder = new Vector3(-wide, 4.15f, 0f), pole = b ? new Vector3(-1.6f, -1.2f, 0.9f) : v ? new Vector3(-1.4f, -0.5f, 0.5f) : new Vector3(-1f, -1.2f, 0.4f) };
            if (b) Part(root, "Piano", m);
            else if (v) {
                Vector3 up = Vector3.ProjectOnPlane(Vector3.up, Neck).normalized, side = Vector3.Cross(Neck, up);
                if (side.x > 0f) side = -side;
                top = up * Mathf.Cos(52f * Mathf.Deg2Rad) + side * Mathf.Sin(52f * Mathf.Deg2Rad);
                draw = Vector3.Cross(top, Neck).normalized;
                if (draw.y > 0f) draw = -draw;
                Part(torso, "Violin", m, Chin).localRotation = Quaternion.LookRotation(-top, Neck);
                bow = Part(torso, "Bow", m);
            } else { roll = Part(torso, "Roll", m); sheet = Part(torso, "Sheet", m); }
            Play(0f, 0f);
        }

        public void Play(float t, float beat) {
            if (who == CathedralPowers.Power.Beethoven) {
                float q = t / 0.255f, note = Mathf.Floor(q) % 3f, hop = Mathf.Abs(Mathf.Sin(q * Mathf.PI)), slow = Mathf.Abs(Mathf.Sin(q * Mathf.PI / 12f));      // three notes to a figure
                Quaternion lean = Quaternion.Euler(-5f - 3f * Mathf.Sin(t * 1.2f) - 3f * beat, 0f, 2.5f * Mathf.Sin(t * 0.9f));
                torso.localRotation = lean;
                head.localRotation = Quaternion.Euler(-12f - 5f * Mathf.Sin(t * 2.4f), 6f * Mathf.Sin(t * 1.2f), 5f * Mathf.Sin(t * 1.2f));
                right.shoulder = lean * new Vector3(-2.25f, 4.15f, 0f);
                left.shoulder = lean * new Vector3(2.25f, 4.15f, 0f);
                right.Reach(new Vector3(-1.75f + 0.4f * note, 2.42f + 0.24f * hop, -1.75f), Quaternion.Euler(4f - 10f * hop, 6f, 10f - 10f * note));
                left.Reach(new Vector3(1.9f - 0.5f * Mathf.Sin(t * 0.5f), 2.42f + 0.5f * slow, -1.75f), Quaternion.Euler(4f - 14f * slow, -6f, 0f));
            } else if (who == CathedralPowers.Power.Paganini) {
                torso.localRotation = Quaternion.Euler(-3f + 3f * Mathf.Sin(t * 3.5f), 7f * Mathf.Sin(t * 1.7f), 5f * Mathf.Sin(t * 2.6f));
                head.localRotation = Quaternion.Euler(-6f + 2f * Mathf.Sin(t * 7f), -24f + 3f * Mathf.Sin(t * 4f), -12f + 3f * Mathf.Sin(t * 5f));
                float cross = 9f * Mathf.Sin(t * 5f);                                    // over the four strings, while the bow runs along itself
                Vector3 hand = Quaternion.AngleAxis(cross, Neck) * draw, on = Chin + Neck * 2.12f + top * 0.62f, frog = on + hand * (3.1f + 1.5f * Mathf.Sin(t * 21f)), lift = Quaternion.AngleAxis(cross, Neck) * top;
                bow.localPosition = frog;
                bow.localRotation = Quaternion.LookRotation(lift, -hand);
                Quaternion hold = Quaternion.LookRotation((draw * 0.75f + new Vector3(-0.08f, 0.2f, 0.6f)).normalized, top);
                right.Reach(frog + top * 0.05f - hold * new Vector3(0f, -0.25f, -1f), hold);
                Vector3 rise = (top - draw * 0.35f).normalized, neck = Chin + Neck * (4.8f + 0.45f * Mathf.Sin(t * 2.3f) + 0.05f * Mathf.Sin(t * 33f));      // from below round the neck, the fingers over the strings
                left.Reach(neck + draw * 0.36f + top * 0.12f - rise * 0.95f, Quaternion.LookRotation(-rise, draw) * Quaternion.Euler(4f * Mathf.Sin(t * 33f), 0f, 0f));
            } else {
                torso.localRotation = Quaternion.Euler(-1f - 2f * beat, 5f * Mathf.Sin(t * 1.4f), 2f * Mathf.Sin(t * 1.5f));
                head.localRotation = Quaternion.Euler(-2f + 3f * Mathf.Sin(t * 2f) - 4f * beat, 9f * Mathf.Sin(t * 1.4f), 2f * Mathf.Sin(t * 1.5f));
                float a = t * 6f;                                                        // he beats time
                Quaternion palm = Quaternion.Euler(52f + 16f * Mathf.Sin(a + 1.3f), 10f + 14f * Mathf.Sin(a * 0.5f), 6f);
                Vector3 w = new Vector3(-3.3f + 0.5f * Mathf.Sin(a * 0.5f), 4.6f + 0.75f * Mathf.Sin(a + 1.3f) + 0.3f * beat, -2.7f);
                right.Reach(w, palm);
                roll.localPosition = w + palm * new Vector3(0.1f, -0.42f, -1.02f);
                roll.localRotation = palm * Quaternion.Euler(0f, 0f, 84f);
                Vector3 s = new Vector3(2.7f, 2.5f + 0.12f * Mathf.Sin(t * 1.5f), -2.6f);
                left.Reach(s, Quaternion.Euler(86f, 0f, -8f));
                sheet.localPosition = s + new Vector3(-0.15f, 1.95f, -0.36f);
                sheet.localRotation = Quaternion.Euler(3f, 0f, -5f);
            }
        }
    }
}
