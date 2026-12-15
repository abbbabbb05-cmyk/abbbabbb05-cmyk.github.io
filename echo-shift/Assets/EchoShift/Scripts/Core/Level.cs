// ECHO SHIFT - Bölüm tanımı ve harita ayrıştırma.
//
// HARİTA SEMBOLLERİ (7 sütun x 11 satır, dikey ekran)
//  #  duvar            .  zemin             _  boşluk (uçurum)
//  S  başlangıç        E  çıkış portalı     G  Altın Saniye (yıldız)
//  T  ağaç (canlı, yolu kapatır)            t  kuru ağaç (geçilebilir)
//  F  zaman çiçeği (her zaman engel, saf zaman kaynağı)
//  =  köprü (canlı)    -  yıkık köprü (zaman verilirse onarılır)
//  M  makine (ritim karolarını çalıştırır)
//  r  ritim karosu (faz 0)   R  ritim karosu (faz 1)
//  a b c  basınç plakası     A B C  ilgili kapı (plaka basılıyken açık)
using System;
using System.Collections.Generic;

namespace EchoShift.Core
{
    public sealed class LevelDef
    {
        public int Number;
        public string NameTr, NameEn;
        public string HintTr, HintEn;
        public string[] Map;
        public int StartSeconds;
        public int ParEchoes;        // 2. yıldız: en fazla bu kadar yankı
        public int MaxEchoes;        // izin verilen yankı sayısı
        public int TreeSec = 3, FlowerSec = 5, BridgeSec = 4, MachineSec = 6;
    }

    public sealed class Board
    {
        public LevelDef Def;
        public int Rows, Cols;
        public Tile[,] Tiles;
        public char[,] Group;        // plaka/kapı harfi (küçük harf), yoksa '\0'
        public int[,] RhythmPhase;   // 0 veya 1
        public int StartR, StartC;
        public int ExitR, ExitC;
        public int GoldenR = -1, GoldenC = -1;
        public List<TimeObject> Objects = new List<TimeObject>();
        public int MachineId = -1;
        public List<char> DoorGroups = new List<char>();

        public bool InBounds(int r, int c) { return r >= 0 && c >= 0 && r < Rows && c < Cols; }

        public int ObjectAt(int r, int c)
        {
            for (int i = 0; i < Objects.Count; i++)
                if (Objects[i].R == r && Objects[i].C == c) return i;
            return -1;
        }

        public static Board Parse(LevelDef def)
        {
            var b = new Board { Def = def };
            b.Rows = def.Map.Length;
            b.Cols = 0;
            foreach (var line in def.Map) b.Cols = Math.Max(b.Cols, line.Length);
            b.Tiles = new Tile[b.Rows, b.Cols];
            b.Group = new char[b.Rows, b.Cols];
            b.RhythmPhase = new int[b.Rows, b.Cols];
            bool hasStart = false, hasExit = false;

            for (int r = 0; r < b.Rows; r++)
            {
                for (int c = 0; c < b.Cols; c++)
                {
                    char ch = c < def.Map[r].Length ? def.Map[r][c] : '#';
                    Tile t = Tile.Floor;
                    switch (ch)
                    {
                        case '#': t = Tile.Wall; break;
                        case '.': t = Tile.Floor; break;
                        case '_': t = Tile.Void; break;
                        case 'S': t = Tile.Floor; b.StartR = r; b.StartC = c; hasStart = true; break;
                        case 'E': t = Tile.Exit; b.ExitR = r; b.ExitC = c; hasExit = true; break;
                        case 'G': t = Tile.Floor; b.GoldenR = r; b.GoldenC = c; break;
                        case 'T': t = Tile.Floor; b.AddObj(ObjKind.Tree, r, c, def.TreeSec, true); break;
                        case 't': t = Tile.Floor; b.AddObj(ObjKind.Tree, r, c, def.TreeSec, false); break;
                        case 'F': t = Tile.Floor; b.AddObj(ObjKind.Flower, r, c, def.FlowerSec, true); break;
                        case '=': t = Tile.Void; b.AddObj(ObjKind.Bridge, r, c, def.BridgeSec, true); break;
                        case '-': t = Tile.Void; b.AddObj(ObjKind.Bridge, r, c, def.BridgeSec, false); break;
                        case 'M':
                            t = Tile.Floor;
                            if (b.MachineId >= 0) throw new Exception("Bölüm " + def.Number + ": birden fazla makine");
                            b.MachineId = b.AddObj(ObjKind.Machine, r, c, def.MachineSec, true);
                            break;
                        case 'r': t = Tile.Rhythm; b.RhythmPhase[r, c] = 0; break;
                        case 'R': t = Tile.Rhythm; b.RhythmPhase[r, c] = 1; break;
                        default:
                            if (ch >= 'a' && ch <= 'c') { t = Tile.Plate; b.Group[r, c] = ch; }
                            else if (ch >= 'A' && ch <= 'C')
                            {
                                t = Tile.Door; char g = char.ToLowerInvariant(ch); b.Group[r, c] = g;
                                if (!b.DoorGroups.Contains(g)) b.DoorGroups.Add(g);
                            }
                            else throw new Exception("Bölüm " + def.Number + ": bilinmeyen sembol '" + ch + "'");
                            break;
                    }
                    b.Tiles[r, c] = t;
                }
            }
            if (!hasStart || !hasExit) throw new Exception("Bölüm " + def.Number + ": S veya E eksik");
            return b;
        }

        int AddObj(ObjKind k, int r, int c, int sec, bool alive)
        {
            var o = new TimeObject { Id = Objects.Count, Kind = k, R = r, C = c, Seconds = sec, InitialAlive = alive, Alive = alive };
            Objects.Add(o);
            return o.Id;
        }
    }
}
