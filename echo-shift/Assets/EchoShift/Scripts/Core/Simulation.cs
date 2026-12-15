// ECHO SHIFT - Deterministik dünya simülasyonu.
//
// TEMEL KURAL: Her tur dünya bölümün ilk hâline döner. Kalıcı görünen her değişiklik
// aslında geçmişteki yankıların eylemlerinin yeniden oynanmasıdır. Aktörler yaratılış
// sırasıyla hareket eder, oyuncu en son. Bu sayede yankılar daha önce yaptıklarını
// birebir tekrarlar; bir yankının başarısız olabilmesinin TEK sebebi şimdiki oyuncunun
// dünyayı değiştirmesidir => PARADOKS.
using System.Collections.Generic;

namespace EchoShift.Core
{
    public sealed class Actor
    {
        public int R, C;
        public Recording Rec;      // null => oyuncu
        public bool IsEcho { get { return Rec != null; } }
        public bool Broken;
    }

    public sealed class Simulation
    {
        public readonly Board Board;
        public readonly List<Actor> Actors = new List<Actor>();
        public int Tick;              // bu turda geçen tik
        public int MachineClock;
        public bool[] DoorOpen = new bool[3];
        public bool GoldenTaken;
        public int Bank;              // bu turda oyuncunun çaldığı (harcanmamış) saniye

        readonly List<GameEvent> _events = new List<GameEvent>();
        public List<GameEvent> Events { get { return _events; } }

        public Simulation(Board board) { Board = board; }

        public Actor Player { get { return Actors[Actors.Count - 1]; } }
        public int PlayerIndex { get { return Actors.Count - 1; } }

        public void Reset(List<Recording> echoes)
        {
            Tick = 0; MachineClock = 0; GoldenTaken = false; Bank = 0;
            foreach (var o in Board.Objects) o.Alive = o.InitialAlive;
            Actors.Clear();
            foreach (var rec in echoes)
                Actors.Add(new Actor { R = Board.StartR, C = Board.StartC, Rec = rec });
            Actors.Add(new Actor { R = Board.StartR, C = Board.StartC, Rec = null });
            _events.Clear();
            UpdateDoors(false);
        }

        // ---------------- sorgular ----------------

        public bool MachineAlive
        {
            get { return Board.MachineId < 0 || Board.Objects[Board.MachineId].Alive; }
        }

        public bool RhythmVisible(int r, int c)
        {
            int phase = Board.RhythmPhase[r, c];
            return ((MachineClock / Rules.RhythmHalfPeriod) + phase) % 2 == 0;
        }

        /// <summary>Karo bu tik içinde ayak basmaya uygun mu (giriş için).</summary>
        public bool CanEnter(int r, int c)
        {
            if (!Board.InBounds(r, c)) return false;
            int oi = Board.ObjectAt(r, c);
            switch (Board.Tiles[r, c])
            {
                case Tile.Wall: return false;
                case Tile.Void:
                    return oi >= 0 && Board.Objects[oi].Kind == ObjKind.Bridge && Board.Objects[oi].Alive;
                case Tile.Door: return DoorOpen[Board.Group[r, c] - 'a'];
                case Tile.Rhythm: return RhythmVisible(r, c);
            }
            if (oi >= 0)
            {
                var o = Board.Objects[oi];
                if (o.Kind == ObjKind.Flower || o.Kind == ObjKind.Machine) return false;
                if (o.Kind == ObjKind.Tree && o.Alive) return false;
            }
            return true;
        }

        /// <summary>Durduğun karo seni taşıyor mu (düşme kontrolü).</summary>
        public bool Supports(int r, int c)
        {
            switch (Board.Tiles[r, c])
            {
                case Tile.Void:
                    int oi = Board.ObjectAt(r, c);
                    return oi >= 0 && Board.Objects[oi].Alive;
                case Tile.Rhythm: return RhythmVisible(r, c);
            }
            return true;
        }

        /// <summary>Statik yol bulma için: zamanla açılabilecek karolar (kapı, ritim) geçilebilir sayılır.</summary>
        public bool PotentiallyPassable(int r, int c)
        {
            if (!Board.InBounds(r, c)) return false;
            var t = Board.Tiles[r, c];
            if (t == Tile.Door || t == Tile.Rhythm) return true;
            return CanEnter(r, c);
        }

        public bool IsAdjacent(Actor a, TimeObject o)
        {
            int d = System.Math.Abs(a.R - o.R) + System.Math.Abs(a.C - o.C);
            return d == 1;
        }

        bool Occupied(int r, int c)
        {
            foreach (var a in Actors) if (!a.Broken && a.R == r && a.C == c) return true;
            return false;
        }

        /// <summary>Bu aktör bu eylemi şu an yapabilir mi?</summary>
        public bool CanDo(int actorIndex, Act act)
        {
            var a = Actors[actorIndex];
            if (act.Type == ActType.Wait) return true;
            if (act.IsMove)
            {
                int dr, dc; Act.Delta(act.Type, out dr, out dc);
                return CanEnter(a.R + dr, a.C + dc);
            }
            if (act.TargetObj < 0 || act.TargetObj >= Board.Objects.Count) return false;
            var o = Board.Objects[act.TargetObj];
            if (!IsAdjacent(a, o)) return false;
            if (act.Type == ActType.Steal) return o.Alive;
            if (act.Type == ActType.Give)
            {
                if (o.Alive) return false;
                if (o.Kind == ObjKind.Tree && Occupied(o.R, o.C)) return false; // ağaç birinin üstünde büyüyemez
                if (!a.IsEcho && Bank < o.Seconds) return false;
                return true;
            }
            return false;
        }

        // ---------------- adım ----------------

        /// <summary>Bir tik ilerletir. playerAct geçersizse Bekle'ye çevrilir. Dönüş: oyuncunun gerçekte yaptığı eylem.</summary>
        public Act Step(Act playerAct)
        {
            _events.Clear();
            Act performed = Act.Wait;

            for (int i = 0; i < Actors.Count; i++)
            {
                var a = Actors[i];
                if (a.Broken) continue;
                Act act = a.IsEcho ? a.Rec.At(Tick) : playerAct;
                if (!CanDo(i, act))
                {
                    if (a.IsEcho)
                    {
                        a.Broken = true;
                        Emit(EvType.Paradox, i, act.TargetObj, a.R, a.C, 0,
                             act.IsMove ? ParadoxReason.PathBlocked : ParadoxReason.ObjectChanged);
                        continue;
                    }
                    if (act.Type != ActType.Wait) Emit(EvType.Bump, i, -1, a.R, a.C, 0, ParadoxReason.None);
                    act = Act.Wait;
                }
                Apply(i, act);
                if (!a.IsEcho) performed = act;
            }

            if (MachineAlive) MachineClock++;

            // düşme kontrolü + ritim değişim olayları
            EmitRhythmChanges();
            for (int i = 0; i < Actors.Count; i++)
            {
                var a = Actors[i];
                if (a.Broken) continue;
                if (!Supports(a.R, a.C))
                {
                    a.Broken = true;
                    if (a.IsEcho) Emit(EvType.Paradox, i, -1, a.R, a.C, 0, ParadoxReason.Fell);
                    else Emit(EvType.PlayerFell, i, -1, a.R, a.C, 0, ParadoxReason.None);
                }
            }

            UpdateDoors(true);

            foreach (var a in Actors)
            {
                if (a.Broken || GoldenTaken) continue;
                if (a.R == Board.GoldenR && a.C == Board.GoldenC)
                {
                    GoldenTaken = true;
                    Emit(EvType.GoldenTaken, -1, -1, a.R, a.C, 0, ParadoxReason.None);
                }
            }

            var p = Player;
            if (!p.Broken && p.R == Board.ExitR && p.C == Board.ExitC)
                Emit(EvType.Won, PlayerIndex, -1, p.R, p.C, 0, ParadoxReason.None);

            Tick++;
            return performed;
        }

        void Apply(int i, Act act)
        {
            var a = Actors[i];
            if (act.Type == ActType.Wait) return;
            if (act.IsMove)
            {
                int dr, dc; Act.Delta(act.Type, out dr, out dc);
                int fr = a.R, fc = a.C;
                a.R += dr; a.C += dc;
                var e = new GameEvent { Type = EvType.Moved, Actor = i, Obj = -1, R = a.R, C = a.C, FromR = fr, FromC = fc };
                _events.Add(e);
                return;
            }
            var o = Board.Objects[act.TargetObj];
            if (act.Type == ActType.Steal)
            {
                o.Alive = false;
                if (!a.IsEcho) Bank += o.Seconds;
                Emit(EvType.Stole, i, o.Id, o.R, o.C, o.Seconds, ParadoxReason.None);
            }
            else if (act.Type == ActType.Give)
            {
                o.Alive = true;
                if (!a.IsEcho) Bank -= o.Seconds;
                Emit(EvType.Gave, i, o.Id, o.R, o.C, o.Seconds, ParadoxReason.None);
            }
        }

        int _lastRhythmBucket = 0;
        void EmitRhythmChanges()
        {
            int bucket = MachineClock / Rules.RhythmHalfPeriod;
            if (bucket != _lastRhythmBucket)
            {
                _lastRhythmBucket = bucket;
                Emit(EvType.RhythmShown, -1, -1, 0, 0, bucket % 2, ParadoxReason.None);
            }
        }

        void UpdateDoors(bool emit)
        {
            if (!emit) _lastRhythmBucket = 0;
            for (int g = 0; g < 3; g++)
            {
                char grp = (char)('a' + g);
                bool open = false;
                foreach (var a in Actors)
                {
                    if (a.Broken) continue;
                    var t = Board.Tiles[a.R, a.C];
                    if ((t == Tile.Plate || t == Tile.Door) && Board.Group[a.R, a.C] == grp) { open = true; break; }
                }
                if (open != DoorOpen[g] && emit)
                    Emit(open ? EvType.DoorOpened : EvType.DoorClosed, -1, -1, 0, 0, g, ParadoxReason.None);
                DoorOpen[g] = open;
            }
        }

        void Emit(EvType t, int actor, int obj, int r, int c, int value, ParadoxReason reason)
        {
            _events.Add(new GameEvent { Type = t, Actor = actor, Obj = obj, R = r, C = c, Value = value, Reason = reason });
        }
    }
}
