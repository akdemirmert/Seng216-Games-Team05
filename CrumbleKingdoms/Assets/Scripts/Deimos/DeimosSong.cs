// The clock of his scene. The music (Resources/Deimos/Drums) is "Blackmoor Colossus" by Matthew Pablo (CC-BY 3.0), cut to the scene with his blows mixed in; everything below is a moment of that recording.
public class DeimosSong : SongClock {
    public const float Gate = 3.6f, Far = 10.2f, Dig = 15.6f, Tear = 16.8f, Up = 18.6f, Burst = 19.2f, Drop = 20.4f, Second = 43.2f, End = 66.6f, Every = 0.6f;
    // He throws his weapon away and beats his chest, twice; his fists up close; his fists from far away; the three heaves that pull the world apart.
    public static readonly float[] Strikes = { 1.2f, 1.8f, 2.4f }, Near = { 5.4f, 6.6f, 7.8f, 8.4f, 9f, 9.6f }, Wide = { 10.8f, 12f, 12.6f, 13.2f, 13.8f, 14.4f, 15f }, Heaves = { Tear, 17.4f, 18f };
    static Recording drums;

    public static DeimosSong Create() {
        if (drums == null) drums = new Recording("Deimos/Drums", "Deimos/Pulse");
        return Open<DeimosSong>("[Deimos's drums]", drums);
    }

    // The beat at or after t.
    public static float OnBeat(float t) { return Drop + UnityEngine.Mathf.Ceil((t - Drop) / Every - 0.05f) * Every; }
}
