using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The picture of a character on a battle card: a scene and a frame of his own (Resources/HudFrames, drawn beforehand), a thin
// ring in the team's colour, and the character himself in front of it, his hat or horns sticking out over the top. The lower
// half of the frame lies over him again, so he stands in it.
public static class HudPortrait {
    public const float Size = 132f;         // the whole picture; the ring itself is 90 across, the hole in it 76

    public static RectTransform Create(Transform parent, HeroClass c, Color team) {
        RectTransform root = UIKit.Rect(parent, "Portrait " + c);
        root.sizeDelta = new Vector2(Size, Size);
        Sprite back = HudTheme.Art(c + "_Back"), him = IconRenderer.Cutout(c);
        if (back == null || him == null) {
            UIKit.PortraitIcon(root, c, 84f).Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84f, 84f));
            return root;
        }
        Color rim = UIKit.Lighten(team, 0.15f);
        Layer(root, back, Color.white);
        Layer(root, HudTheme.Art("Rim"), rim);
        Layer(root, him, new Color(0f, 0f, 0f, 0.5f)).anchoredPosition = new Vector2(1.6f, -1.4f);      // his shadow on the scene
        Layer(root, him, Color.white);
        Image low = Layer(root, HudTheme.Art("Rim"), rim).GetComponent<Image>();
        low.type = Image.Type.Filled;
        low.fillMethod = Image.FillMethod.Vertical;
        low.fillOrigin = (int)Image.OriginVertical.Bottom;
        low.fillAmount = 0.44f;
        Layer(root, HudTheme.Art(c + "_Front"), Color.white);
        return root;
    }

    static RectTransform Layer(RectTransform root, Sprite s, Color color) { return UIKit.Img(root, s, color, "Layer").rectTransform.Fill(); }
}

// What the battle card of each character is made of (Resources/HudFrames): the plate under the bars, the glass over them, the
// label for lasting effects, and the colours of his health and his walls.
public static class HudTheme {
    const float Px = 1024f / 360f;                          // pixels of the drawings for one unit on the screen
    public const float MarginX = 22f, MarginY = 36f;        // how far the plate's ornaments reach over the card

    public struct Look { public Color health, walls; public float corner; }

    public static Look Of(HeroClass c) {
        switch (c) {
            case HeroClass.Soldier: return L("F0583A", "9FB4D0", 1.5f);
            case HeroClass.Wizard: return L("E05CFF", "5C8CFF", 6f);
            case HeroClass.God: return L("FFC93C", "8FD0FF", 6f);
            case HeroClass.Vampire: return L("E0122E", "9A86B8", 6f);
            case HeroClass.Alien: return L("3DF59A", "3DC8F5", 1.5f);
            case HeroClass.Dali: return L("FF9A3C", "5CC0E8", 6f);
            case HeroClass.Lich: return L("8CFF4A", "D8CFA8", 4f);
            case HeroClass.Gambler: return L("FF5AA8", "FFC845", 6f);
            case HeroClass.Candidate: return L("2FD0DC", "FF6A6E", 2.5f);
            case HeroClass.Empress: return L("F03A62", "D6C6E8", 6f);
            case HeroClass.Musician: return L("F4E6C4", "8FA4F0", 2.5f);
            case HeroClass.Devourer: return L("FF8A1E", "9A8AB8", 3f);
            case HeroClass.Professor: return L("FF5A4A", "5C9CF0", 2.5f);
            case HeroClass.Deimos: return L("4FE3D6", "9FB0B6", 2f);
            case HeroClass.Twins: return L("FFC04A", "9DBCFF", 2.3f);
            case HeroClass.Lovers: return L("FF5A88", "C9B8FF", 6f);
            case HeroClass.LoversHim: return L("FF5A78", "8FB4FF", 6f);
            case HeroClass.LoversOne: return L("FF6A96", "9A8CFF", 6f);
            case HeroClass.Eclipse: return L("FFA63C", "6B4CC0", 2.6f);
            case HeroClass.ProfessorGiant: return L("FF5A4A", "5C9CF0", 2.5f);
            default: return L("FF2440", "B04AE0", 1.5f);
        }
    }
    static Look L(string health, string walls, float corner) { return new Look { health = WeaponDefs.Hex(health), walls = WeaponDefs.Hex(walls), corner = corner }; }

    // The parts of a card. Only their middle stretches, so a narrower card keeps its ends.
    public static Image Plate(RectTransform parent, string name) { return Part(parent, name, 162f, 92f, Px, MarginX, MarginY); }
    public static Image Banner(RectTransform parent, string name) { return Part(parent, name, 44f, 44f, Px, 26f, 29f); }
    public static Image Tag(RectTransform parent, string name) { return Part(parent, name, 45f, 30f, 256f / 112f, 14f, 14f); }

    static Image Part(RectTransform parent, string name, float left, float right, float px, float overX, float overY) {
        Image i = UIKit.Img(parent, Art(name, left * px, right * px), Color.white, name);
        i.pixelsPerUnitMultiplier = px;
        i.rectTransform.Fill(-overX, -overY, -overX, -overY);
        return i;
    }

    static readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();
    public static Sprite Art(string name, float left = 0f, float right = 0f) {
        if (art.TryGetValue(name, out Sprite s) && s != null) return s;
        Texture2D t = Resources.Load<Texture2D>("HudFrames/" + name);
        if (t == null) return null;
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Trilinear;
        t.mipMapBias = -0.5f;               // shown at a fraction of its size: keep the engraving sharp
        return art[name] = Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(left, 0f, right, 0f));
    }
}
