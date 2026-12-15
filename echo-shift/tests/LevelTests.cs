// ECHO SHIFT - Unity'siz test: her bölümün çözümünü gerçek kurallarla oynatır.
// Çalıştırma:  bash tests/run_tests.sh
using System;
using System.Collections.Generic;
using EchoShift.Core;

public static class LevelTests
{
    static int _fail;

    // Komutlar: "go r c" | "act r c" | "wait n" | "echo" | "waitstate"
    static readonly Dictionary<int, string[]> Solutions = new Dictionary<int, string[]>
    {
        { 1, new[] { "go 3 1", "go 1 3" } },
        { 2, new[] { "go 7 1", "go 5 2", "act 5 3", "go 4 3", "act 3 3", "go 1 3" } },
        { 3, new[] { "go 6 3", "act 5 3", "go 5 1", "echo", "go 8 5", "go 1 3" } },
        { 4, new[] { "go 7 3", "act 6 3", "go 5 3", "echo", "go 7 1", "go 1 1" } },
        { 5, new[] { "go 5 2", "act 5 1", "act 5 5", "go 4 3", "act 3 3", "go 2 1", "go 1 3" } },
        { 6, new[] { "go 3 4", "act 4 4", "go 2 5", "go 1 4", "echo", "go 1 1" } },
        { 7, new[] { "act 8 1", "go 8 5", "echo", "go 6 1", "act 3 5", "go 3 1", "echo", "go 1 3" } },
        { 8, new[] { "go 8 2", "waitvis 7 3", "act 8 1", "go 2 1", "go 1 3" } },
        { 9, new[] { "act 8 1", "go 5 1", "act 4 1", "go 6 4", "act 5 4", "go 4 5", "go 3 4", "echo", "go 1 1" } },
        { 10, new[] { "act 9 5", "go 9 2", "act 9 1", "go 1 3", "go 1 4", "echo", "go 5 1", "act 5 2", "go 5 3", "echo", "go 1 1" } },
    };

    static bool Play(LevelDef def, string[] script, out EchoGame g, bool verbose)
    {
        g = new EchoGame(def);
        var agent = new PlayerAgent();
        int ci = 0, waitUntil = -1, guard = 0;
        while (guard++ < 5000)
        {
            if (g.State == GameState.Won) return true;
            if (g.State != GameState.Running && g.State != GameState.Ready)
            {
                if (verbose) Console.WriteLine("   durum: " + g.State + " tur=" + g.Round + " tik=" + g.Sim.Tick);
                return false;
            }
            if (agent.Idle && g.Sim.Tick >= waitUntil && ci < script.Length)
            {
                var parts = script[ci].Split(' ');
                string cmd = parts[0];
                if (cmd == "echo")
                {
                    ci++;
                    int before = g.Echoes.Count;
                    g.EndRound();
                    if (g.Echoes.Count == before) { if (verbose) Console.WriteLine("   yankı oluşmadı, bank=" + g.Sim.Bank); return false; }
                    continue;
                }
                if (cmd == "wait") { waitUntil = g.Sim.Tick + int.Parse(parts[1]); ci++; }
                else if (cmd == "waitvis")
                {
                    int r = int.Parse(parts[1]), c = int.Parse(parts[2]);
                    if (g.Sim.RhythmVisible(r, c) && g.State == GameState.Running) ci++;
                }
                else
                {
                    int r = int.Parse(parts[1]), c = int.Parse(parts[2]);
                    if (!agent.OnTap(g.Sim, r, c)) { if (verbose) Console.WriteLine("   ulaşılamaz: " + script[ci]); return false; }
                    ci++;
                }
            }
            g.Begin();
            var intent = agent.NextIntent(g.Sim);
            g.Tick(intent);
            if (verbose)
                foreach (var e in g.FrameEvents)
                    if (e.Type == EvType.Stole || e.Type == EvType.Gave || e.Type == EvType.EchoCreated || e.Type == EvType.Paradox)
                        Console.WriteLine("   t" + g.Sim.Tick + " " + e.Type + " deger=" + e.Value + " bank=" + g.Sim.Bank);
        }
        return false;
    }

    static void Check(string name, bool ok)
    {
        Console.WriteLine((ok ? "  OK   " : "  FAIL ") + name);
        if (!ok) _fail++;
    }

    public static int Main()
    {
        Console.WriteLine("== Bölüm çözümleri ==");
        foreach (var def in Levels.All)
        {
            EchoGame g;
            bool ok = Play(def, Solutions[def.Number], out g, false);
            if (!ok) Play(def, Solutions[def.Number], out g, true);
            Check("Bölüm " + def.Number + " (" + def.NameTr + ") yankı=" + g.Echoes.Count + " yıldız=" + g.Stars
                  + " kalan=" + g.SecondsLeft + "sn", ok);
        }

        Console.WriteLine("== Kural testleri ==");
        EchoGame t;
        // 1 yankısız çözülemeyen bölümler
        Check("Bölüm 3 tek hayatla çözülemez", !Play(Levels.All[2], new[] { "go 1 3" }, out t, false));
        Check("Bölüm 7 tek yankıyla çözülemez", !Play(Levels.All[6], new[] { "act 8 1", "go 8 5", "echo", "go 1 3" }, out t, false));
        // Paradoks: bölüm 6'da 2. turda köprüyü yankı geçmeden çal
        Play(Levels.All[5], new[] { "go 3 4", "act 4 4", "go 2 5", "go 1 4", "echo", "go 5 4", "act 4 4" }, out t, false);
        Check("Bölüm 6 köprüyü erken çalmak PARADOKS", t.State == GameState.Paradox);
        // Bölüm 8: makineyi çalmadan uzun köprüde yürümek düşürür
        Play(Levels.All[7], new[] { "go 1 3" }, out t, false);
        Check("Bölüm 8 ritim köprüsünde düşme", t.State == GameState.Fell);
        // Bölüm 8: karolar görünmezken dondurursan geçemezsin, zaman geri verince tekrar çalışır
        Play(Levels.All[7], new[] { "go 8 2", "wait 4", "act 8 1" }, out t, false);
        Check("Bölüm 8 görünmezken dondurunca köprü yok", !t.Sim.RhythmVisible(5, 3) && !t.Sim.MachineAlive);
        // Zaman tükenmesi + ikinci şans
        var g1 = new EchoGame(Levels.All[0]); g1.Begin();
        for (int i = 0; i < 200 && g1.State == GameState.Running; i++) g1.Tick(Act.Wait);
        Check("Süre bitince ZAMAN TÜKENDİ", g1.State == GameState.OutOfTime);
        Check("İkinci şans bir kez", g1.ApplySecondChance() && g1.State == GameState.Running && g1.TicksLeft == 20);
        for (int i = 0; i < 200 && g1.State == GameState.Running; i++) g1.Tick(Act.Wait);
        Check("İkinci şans tekrar verilmez", !g1.ApplySecondChance());
        // Geri al
        Play(Levels.All[2], new[] { "go 6 3", "act 5 3", "go 5 1", "echo" }, out t, false);
        bool undo = t.UndoEcho();
        Check("Yankı geri alma", undo && t.Echoes.Count == 0 && t.RoundLengthTicks == 28);
        // Determinizm: aynı çözüm iki kez aynı sonucu verir
        EchoGame a, b2;
        Play(Levels.All[9], Solutions[10], out a, false);
        Play(Levels.All[9], Solutions[10], out b2, false);
        Check("Determinizm", a.Sim.Tick == b2.Sim.Tick && a.Stars == b2.Stars);

        Console.WriteLine(_fail == 0 ? "TÜM TESTLER GEÇTİ" : (_fail + " TEST BAŞARISIZ"));
        return _fail == 0 ? 0 : 1;
    }
}
