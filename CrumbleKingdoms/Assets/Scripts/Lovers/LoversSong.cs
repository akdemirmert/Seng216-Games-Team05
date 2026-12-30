// Their song (Resources/Lovers/Waltz, made in D:/ClaudeData/tmp/lovers/song): a waltz for a choir of angels, a hundred beats a minute, three to a bar. A heart that slows down; the hand; the way up;
// the dance; the kiss; the world is drawn in; silence, "pit"; the run over the planets.
public class LoversSong : SongClock {
    public const float Step = 0.6f, Bar = 1.8f, Hand = 7.2f, Hold = 10.8f, Rise = 14.4f, Dance = 18f, Climax = 32.4f, Dip = 46.8f, Kiss = 50.4f, Fall = 54f, Pit = 57.03f, Run = 57.6f, Theme = 64.8f, Hush = 93.6f, Again = 100.8f, End = 115.2f, Length = 122f;

    static Recording waltz;

    public static LoversSong Create() {
        if (waltz == null) waltz = new Recording("Lovers/Waltz", "Lovers/Pulse");
        return Open<LoversSong>("[The Lovers' waltz]", waltz);
    }
}
