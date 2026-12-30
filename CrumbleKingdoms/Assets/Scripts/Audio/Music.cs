// Background music API: procedural loops that cross-fade and keep playing across scene loads (MusicPlayer).
public static class Music {
    public static void PlayMenu() { MusicPlayer.I.Play(MusicTrack.Menu, false); }

    // The arena's battle theme, with the wind-and-sea ambience underneath.
    public static void PlayBattle(ArenaTheme theme) { MusicPlayer.I.Play(TrackFor(theme), true); }

    public static void Stop() { if (MusicPlayer.Exists) MusicPlayer.I.StopAll(); }

    // A song of somebody's own (the Empress's, the Musician's, the Devourer's) takes over from the arena's music and from
    // whichever song was on: the one that starts last is the only one that plays. `end` stops it for good.
    static System.Action endSong;
    public static bool SongPlaying => endSong != null;

    public static void TakeOver(System.Action end) {
        Stop();
        System.Action before = endSong;
        endSong = end;
        before?.Invoke();
    }

    // The song is over (or its scene is gone).
    public static void Release(System.Action end) { if (endSong == end) endSong = null; }

    static MusicTrack TrackFor(ArenaTheme theme) {
        switch (theme) {
            case ArenaTheme.Desert: return MusicTrack.Desert;
            case ArenaTheme.Frost: return MusicTrack.Frost;
            case ArenaTheme.Volcano: return MusicTrack.Volcano;
            case ArenaTheme.Asgard: return MusicTrack.Asgard;
            default: return MusicTrack.Meadow;
        }
    }
}
