using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The drawn parts of the interface (Resources/Realm): chipped stone for the buttons, rims, marks. In greys; the game tints them.
public static class RealmArt {
    static readonly Dictionary<string, Sprite> made = new Dictionary<string, Sprite>();

    // border: how many pixels of each side do not stretch.
    public static Sprite Get(string name, int border = 0) {
        if (made.TryGetValue(name, out Sprite s) && s != null) return s;
        Texture2D t = Resources.Load<Texture2D>("Realm/" + name);
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Trilinear;
        return made[name] = TexKit.ToSprite(t, border);
    }

    public static Image Sliced(Transform parent, string name, int border, Color c) {
        Image i = UIKit.Img(parent, Get(name, border), c, name);
        i.pixelsPerUnitMultiplier = 2f;                     // drawn at two pixels a unit
        return i;
    }
}

// What a stone button does under the mouse: its rim lights up and a gold mark slides out of each end.
public class SlabSkin : MonoBehaviour {
    UIButton button;
    Image rim, glow;
    readonly RectTransform[] marks = new RectTransform[2];
    Color rest, warm;
    float k;

    public static void Add(UIButton b, Transform face, Image glow, Color rest, Color warm, float height) {
        SlabSkin s = b.gameObject.AddComponent<SlabSkin>();
        s.button = b;
        s.glow = glow;
        s.rest = rest;
        s.warm = warm;
        s.rim = RealmArt.Sliced(face, "SlabRim", 40, rest);
        s.rim.rectTransform.Fill();
        for (int i = 0; i < 2; i++) {
            Image m = UIKit.Img(b.transform, RealmArt.Get("Gem"), UIKit.Alpha(warm, 0f), "Mark");
            m.rectTransform.Place(new Vector2(i, 0.5f), Vector2.zero, new Vector2(height * 0.34f, height * 0.34f));
            m.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            s.marks[i] = m.rectTransform;
        }
    }

    void OnDisable() { k = 0f; Show(); }

    void Update() {
        float to = button.Hovered ? 1f : 0f;
        if (k == to) return;
        k = Mathf.MoveTowards(k, to, Time.unscaledDeltaTime * 7f);
        Show();
    }

    void Show() {
        if (rim == null) return;
        float e = 1f - (1f - k) * (1f - k);
        rim.color = Color.Lerp(rest, warm, e);
        glow.color = UIKit.Alpha(warm, 0.4f * e);
        for (int i = 0; i < 2; i++) {
            marks[i].anchoredPosition = new Vector2((i == 0 ? -1f : 1f) * Mathf.Lerp(-10f, 15f, e), 0f);
            marks[i].localRotation = Quaternion.Euler(0f, 0f, 90f * (1f - e));
            marks[i].GetComponent<Image>().color = UIKit.Alpha(warm, e);
        }
    }
}

// Stone chips on top of everything: they break off where something is pressed, and fall.
public class Crumbs : MonoBehaviour {
    class Chip { public RectTransform rt; public Image img; public Vector2 at, speed; public float spin, left, life; }

    static Crumbs instance;
    readonly List<Chip> chips = new List<Chip>();
    RectTransform root;

    // at: screen pixels; size: how big the thing is (units); c: its stone.
    public static void Burst(Vector2 at, Color c, float size = 60f, int count = 9) {
        if (instance == null) {
            Canvas canvas = UIKit.CreateCanvas(null, "[Crumbs]", 950);
            DontDestroyOnLoad(canvas.gameObject);
            instance = canvas.gameObject.AddComponent<Crumbs>();
            instance.root = (RectTransform)canvas.transform;
            GraphicRaycaster r = canvas.GetComponent<GraphicRaycaster>();
            if (r != null) Destroy(r);                       // never in the way of a click
        }
        RectTransformUtility.ScreenPointToLocalPointInRectangle(instance.root, at, null, out Vector2 p);
        for (int i = 0; i < count; i++) instance.Throw(p, c, size);
    }

    void Throw(Vector2 at, Color c, float size) {
        Chip chip = chips.Find(x => x.left <= 0f);
        if (chip == null) {
            if (chips.Count > 80) return;
            chip = new Chip { img = UIKit.Img(root, RealmArt.Get("Chip"), Color.white, "Chip") };
            chip.rt = chip.img.rectTransform;
            chip.rt.anchorMin = chip.rt.anchorMax = chip.rt.pivot = new Vector2(0.5f, 0.5f);
            chips.Add(chip);
        }
        float s = Random.Range(0.1f, 0.26f) * size;
        Vector2 d = Random.insideUnitCircle.normalized;
        chip.at = at + d * Random.Range(0f, 0.3f) * size;
        chip.speed = new Vector2(d.x * Random.Range(90f, 320f), Random.Range(60f, 420f));
        chip.spin = Random.Range(-520f, 520f);
        chip.left = chip.life = Random.Range(0.45f, 0.85f);
        chip.rt.sizeDelta = new Vector2(s, s);
        chip.rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        chip.img.color = UIKit.Darken(UIKit.Alpha(c, 1f), Random.Range(0f, 0.35f));
        chip.img.gameObject.SetActive(true);
    }

    void Update() {
        float dt = Time.unscaledDeltaTime;
        foreach (Chip c in chips) {
            if (c.left <= 0f) continue;
            c.left -= dt;
            if (c.left <= 0f) { c.img.gameObject.SetActive(false); continue; }
            c.speed.y -= 1500f * dt;
            c.at += c.speed * dt;
            c.rt.anchoredPosition = c.at;
            c.rt.Rotate(0f, 0f, c.spin * dt);
            c.img.color = UIKit.Alpha(c.img.color, Mathf.Clamp01(c.left / c.life * 2.5f));
        }
    }
}
