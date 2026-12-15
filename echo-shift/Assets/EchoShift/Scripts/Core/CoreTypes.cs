// ECHO SHIFT - Çekirdek tipler. UnityEngine kullanmaz: test edilebilir, deterministik.
using System;
using System.Collections.Generic;

namespace EchoShift.Core
{
    public static class Rules
    {
        public const int TicksPerSecond = 4;          // 1 adım = 0.25 sn
        public const float TickDuration = 1f / TicksPerSecond;
        public const int RhythmHalfPeriod = 4;        // ritim karosu 4 tik görünür, 4 tik görünmez
        public const int MaxEchoesHardCap = 4;        // telefonda okunabilirlik sınırı
        public const int SecondChanceSeconds = 5;
    }

    public enum Tile : byte { Wall, Floor, Void, Plate, Door, Exit, Rhythm }

    public enum ObjKind : byte { None, Tree, Flower, Bridge, Machine }

    public enum ActType : byte { Wait, Up, Down, Left, Right, Steal, Give }

    [Serializable]
    public struct Act
    {
        public ActType Type;
        public int TargetObj; // Steal/Give için nesne id, diğerlerinde -1

        public static readonly Act Wait = new Act { Type = ActType.Wait, TargetObj = -1 };
        public static Act Move(ActType dir) { return new Act { Type = dir, TargetObj = -1 }; }
        public static Act Steal(int obj) { return new Act { Type = ActType.Steal, TargetObj = obj }; }
        public static Act Give(int obj) { return new Act { Type = ActType.Give, TargetObj = obj }; }

        public bool IsMove { get { return Type >= ActType.Up && Type <= ActType.Right; } }

        public static void Delta(ActType t, out int dr, out int dc)
        {
            dr = 0; dc = 0;
            switch (t)
            {
                case ActType.Up: dr = -1; break;
                case ActType.Down: dr = 1; break;
                case ActType.Left: dc = -1; break;
                case ActType.Right: dc = 1; break;
            }
        }

        public static ActType DirTo(int fromR, int fromC, int toR, int toC)
        {
            if (toR < fromR) return ActType.Up;
            if (toR > fromR) return ActType.Down;
            if (toC < fromC) return ActType.Left;
            if (toC > fromC) return ActType.Right;
            return ActType.Wait;
        }
    }

    public sealed class TimeObject
    {
        public int Id;
        public ObjKind Kind;
        public int R, C;
        public int Seconds;        // çalınınca verdiği = canlandırma bedeli
        public bool InitialAlive;
        public bool Alive;
    }

    public enum EvType : byte
    {
        Moved, Waited, Stole, Gave, Paradox, PlayerFell, Won, GoldenTaken,
        DoorOpened, DoorClosed, RhythmShown, RhythmHidden, RoundStarted, RoundEnded, EchoCreated,
        OutOfTime, Bump
    }

    public enum ParadoxReason : byte { None, PathBlocked, ObjectChanged, Fell }

    public struct GameEvent
    {
        public EvType Type;
        public int Actor;      // aktör index (yankılar 0..n-1, oyuncu en sonda), yoksa -1
        public int Obj;        // nesne id, yoksa -1
        public int R, C;       // ilgili karo
        public int FromR, FromC;
        public int Value;      // saniye miktarı vb.
        public ParadoxReason Reason;
    }

    /// <summary>Bir yankının kaydı: her tik için yaptığı (başarılı) eylem.</summary>
    [Serializable]
    public sealed class Recording
    {
        public List<Act> Acts = new List<Act>();
        public int LengthTicks;
        public Act At(int tick) { return tick < Acts.Count ? Acts[tick] : Act.Wait; }
    }
}
