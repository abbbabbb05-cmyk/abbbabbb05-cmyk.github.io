// ECHO SHIFT - Tur yönetimi.
//
// ANA DÖNGÜ: "Çaldığın her saniye, yeni bir sen."
//  * 1. tur bölümün başlangıç süresi kadar sürer.
//  * Bir turda çaldığın saniyeler "Gelecek" kumbarasına gider.
//  * Süre bitince (veya YANKI'ya basınca) bu turdaki hareketlerin bir yankıya dönüşür
//    ve yeni tur, kumbaradaki saniye kadar sürer.
//  * Kumbara boşsa ya da yankı hakkı bittiyse => ZAMAN TÜKENDİ.
//  * Kumbaradaki saniyeleri ölü nesnelere vererek onları canlandırabilirsin (bedelini
//    gelecekteki hayatından ödersin).
using System.Collections.Generic;

namespace EchoShift.Core
{
    public enum GameState { Ready, Running, Paradox, Fell, OutOfTime, Won }

    public sealed class EchoGame
    {
        public readonly LevelDef Def;
        public readonly Board Board;
        public readonly Simulation Sim;
        public readonly List<Recording> Echoes = new List<Recording>();
        readonly List<int> _roundLengths = new List<int>();   // her yankının yaşadığı tur uzunluğu

        public GameState State { get; private set; }
        public int RoundLengthTicks { get; private set; }
        public Recording Current { get; private set; }
        public bool SecondChanceUsed { get; private set; }
        public int Round { get { return Echoes.Count + 1; } }
        public int TicksLeft { get { return RoundLengthTicks - Sim.Tick; } }
        public float SecondsLeft { get { return TicksLeft / (float)Rules.TicksPerSecond; } }
        public int MaxEchoes { get { return System.Math.Min(Def.MaxEchoes, Rules.MaxEchoesHardCap); } }
        public bool CanMakeEcho { get { return Sim.Bank > 0 && Echoes.Count < MaxEchoes; } }

        public int Stars { get; private set; }
        public int TotalAttempts { get; private set; }

        public readonly List<GameEvent> FrameEvents = new List<GameEvent>();

        public EchoGame(LevelDef def)
        {
            Def = def;
            Board = Board.Parse(def);
            Sim = new Simulation(Board);
            RoundLengthTicks = def.StartSeconds * Rules.TicksPerSecond;
            StartRound();
        }

        void StartRound()
        {
            Sim.Reset(Echoes);
            Current = new Recording();
            State = GameState.Ready;
            TotalAttempts++;
            FrameEvents.Clear();
            FrameEvents.Add(new GameEvent { Type = EvType.RoundStarted, Actor = -1, Obj = -1, Value = Round });
        }

        /// <summary>Oyuncu ilk kez dokununca saat çalışmaya başlar (baskı yok, önce anla).</summary>
        public void Begin() { if (State == GameState.Ready) State = GameState.Running; }

        /// <summary>Bir tik ilerletir. Olaylar FrameEvents içinde.</summary>
        public void Tick(Act intent)
        {
            FrameEvents.Clear();
            if (State != GameState.Running) return;

            Act performed = Sim.Step(intent);
            Current.Acts.Add(performed);
            FrameEvents.AddRange(Sim.Events);

            foreach (var e in Sim.Events)
            {
                if (e.Type == EvType.Won)
                {
                    State = GameState.Won;
                    Stars = 1 + (Echoes.Count <= Def.ParEchoes ? 1 : 0) + (Sim.GoldenTaken ? 1 : 0);
                    return;
                }
            }
            foreach (var e in Sim.Events)
            {
                if (e.Type == EvType.Paradox) { State = GameState.Paradox; return; }
                if (e.Type == EvType.PlayerFell) { State = GameState.Fell; return; }
            }
            if (Sim.Tick >= RoundLengthTicks) EndRound();
        }

        /// <summary>Süre dolunca otomatik, ya da oyuncu YANKI düğmesine basınca.</summary>
        public void EndRound()
        {
            if (State != GameState.Running && State != GameState.Ready) return;
            if (CanMakeEcho)
            {
                Current.LengthTicks = Sim.Tick;
                Echoes.Add(Current);
                _roundLengths.Add(RoundLengthTicks);
                int next = Sim.Bank * Rules.TicksPerSecond;
                RoundLengthTicks = next;
                StartRound();
                FrameEvents.Insert(0, new GameEvent { Type = EvType.EchoCreated, Actor = Echoes.Count - 1, Obj = -1, Value = next / Rules.TicksPerSecond });
            }
            else
            {
                State = GameState.OutOfTime;
                FrameEvents.Add(new GameEvent { Type = EvType.OutOfTime, Actor = -1, Obj = -1 });
            }
        }

        public void RestartRound() { StartRound(); }

        /// <summary>Son yankıyı sil, o turu baştan oyna.</summary>
        public bool UndoEcho()
        {
            if (Echoes.Count == 0) return false;
            Echoes.RemoveAt(Echoes.Count - 1);
            RoundLengthTicks = _roundLengths[_roundLengths.Count - 1];
            _roundLengths.RemoveAt(_roundLengths.Count - 1);
            StartRound();
            return true;
        }

        public void RestartLevel()
        {
            Echoes.Clear(); _roundLengths.Clear();
            RoundLengthTicks = Def.StartSeconds * Rules.TicksPerSecond;
            SecondChanceUsed = false;
            StartRound();
        }

        /// <summary>Ödüllü reklam: zaman tükenince bu hayata +5 sn, bölüm başına bir kez.</summary>
        public bool ApplySecondChance()
        {
            if (State != GameState.OutOfTime || SecondChanceUsed) return false;
            SecondChanceUsed = true;
            RoundLengthTicks += Rules.SecondChanceSeconds * Rules.TicksPerSecond;
            State = GameState.Running;
            return true;
        }
    }
}
