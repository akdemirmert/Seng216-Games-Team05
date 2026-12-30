// The TRANSFORM button of a battle, and F: the one who can become something else does it now, scene and all (the Empress's
// rebirth, the Musician's concert, the Devourer's last light, the Professor's other self, Deimos the giant, the Twins' eclipse, the Lovers' dance). The shooter first; if he is none of them, a rival. During a
// player's aim the scene starts at once and the turn is his again afterwards; during a throw it starts as soon as that has settled.
public static class QuickTransform {
    public static bool Called { get; private set; }

    // Who would transform now; null = nobody (left).
    public static Fortress Who(BattleManager bm) {
        if (Called || bm == null || bm.Current == null || !(bm.State == BattleState.TurnStart || bm.State == BattleState.Aiming || bm.State == BattleState.Resolving)) return null;
        return Can(bm.Current) ? bm.Current : bm.fortresses.Find(Can);
    }

    public static void Call() {
        Fortress f = Who(BattleManager.I);
        if (f == null || BattleHUD.Cinematic || TimeFX.Paused) return;
        Called = true;
        if (f.HeroClass == HeroClass.Empress) f.commander.Die("The dark has called her");
        else if (f.HeroClass == HeroClass.Devourer) DevourerHunger.Of(f).Fill();
        else if (f.HeroClass == HeroClass.Professor) CopyWatch.Of(f).Call();
        else if (f.HeroClass == HeroClass.Deimos) DeimosRage.Of(f).called = true;
        else if (f.HeroClass == HeroClass.Twins) TwinsCount.Of(f).called = true;
        else if (LoversKit.Is(f.HeroClass)) LoversHeart.Of(f).called = true;
        else for (MusicBook b = MusicBook.Of(f); !b.Finished;) b.BurnOne();
    }

    public static void Done() { Called = false; }

    static bool Can(Fortress f) {
        if (f.defeated || !f.CommanderAlive) return false;
        if (f.HeroClass == HeroClass.Empress) return true;
        if (f.HeroClass == HeroClass.Musician) { MusicBook b = MusicBook.Of(f); return b != null && !b.played; }
        if (f.HeroClass == HeroClass.Devourer) { DevourerHunger h = DevourerHunger.Of(f); return h != null && !h.played; }
        if (f.HeroClass == HeroClass.Deimos) return !DeimosRage.Of(f).played;
        if (f.HeroClass == HeroClass.Twins) return !TwinsCount.Of(f).risen;
        if (LoversKit.Is(f.HeroClass)) return !LoversHeart.Of(f).risen;
        return f.HeroClass == HeroClass.Professor && CopyWatch.Of(f) != null;
    }
}
