using UnityEngine;

// The Musician's last concert: his song and the moments of it that the cathedral is built round.
public class CathedralSong : SongClock {
    public const float Drop = 33.02f;        // the guitars come in: the run begins
    public const float Hush = 62.05f;        // everything falls silent...
    public const float Second = 67.83f;      // ...and comes back harder
    public const float End = 75.2f;          // the run is over

    static Recording premonitions;
    public static Beat[] Beats => premonitions.beats;

    public static void Preload() { premonitions ??= new Recording("Musician/Premonitions", "Musician/Pulse"); }
    public static CathedralSong Create() { Preload(); return Open<CathedralSong>("[Concert]", premonitions); }
    public static float At(int band, float t) { return premonitions.At(band, t); }
}
