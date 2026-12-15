// ECHO SHIFT - İlk 10 bölüm (prototip). Her bölüm TEK yeni fikir öğretir.
// Tüm bölümlerin çözülebilir olduğu tests/LevelTests.cs ile doğrulanır.
namespace EchoShift.Core
{
    public static class Levels
    {
        public static readonly LevelDef[] All =
        {
            new LevelDef {
                Number = 1, NameTr = "İlk Adım", NameEn = "First Step",
                HintTr = "Gitmek istediğin kareye dokun.", HintEn = "Tap the tile you want to go to.",
                StartSeconds = 8, ParEchoes = 0, MaxEchoes = 1,
                Map = new[] {
                    "#######",
                    "###E###",
                    "###.###",
                    "#G..###",
                    "###.###",
                    "###...#",
                    "#####.#",
                    "#####.#",
                    "###...#",
                    "###S###",
                    "#######" } },

            new LevelDef {
                Number = 2, NameTr = "Saniye Hırsızı", NameEn = "Second Thief",
                HintTr = "Ağaca dokun: zamanını çal, ağaç kurur ve yol açılır.",
                HintEn = "Tap the tree: steal its time, it withers and the path opens.",
                StartSeconds = 8, ParEchoes = 0, MaxEchoes = 1, TreeSec = 3,
                Map = new[] {
                    "#######",
                    "###E###",
                    "###.###",
                    "###T###",
                    "###.###",
                    "#..T..#",
                    "#.###.#",
                    "#G....#",
                    "###.###",
                    "###S###",
                    "#######" } },

            new LevelDef {
                Number = 3, NameTr = "Yeni Bir Sen", NameEn = "Another You",
                HintTr = "Çiçeğin zamanını çal, plakaya bas ve YANKI'ya dokun. Geçmişin plakayı tutarken sen kapıdan geç.",
                HintEn = "Steal the flower's time, stand on the plate and tap ECHO. Your past holds the plate while you pass.",
                StartSeconds = 7, ParEchoes = 1, MaxEchoes = 2, FlowerSec = 8,
                Map = new[] {
                    "#######",
                    "###E###",
                    "###A###",
                    "#.....#",
                    "#.###.#",
                    "#a#F#.#",
                    "###.#.#",
                    "#.....#",
                    "#.###G#",
                    "#..S..#",
                    "#######" } },

            new LevelDef {
                Number = 4, NameTr = "Kapı Nöbeti", NameEn = "Door Watch",
                HintTr = "Plakaya giden yolu ağaç kapatıyor. İlk hayatında ağacın zamanını al ve plakada bekle.",
                HintEn = "A tree blocks the plate. In your first life take its time and wait on the plate.",
                StartSeconds = 5, ParEchoes = 1, MaxEchoes = 2, TreeSec = 6,
                Map = new[] {
                    "#######",
                    "#E....#",
                    "####A##",
                    "#.....#",
                    "#.###.#",
                    "#.#a#.#",
                    "#.#T#.#",
                    "#G....#",
                    "###.###",
                    "###S###",
                    "#######" } },

            new LevelDef {
                Number = 5, NameTr = "Zaman Ver", NameEn = "Give Time",
                HintTr = "İki çiçeğin zamanını topla, sonra yıkık köprüye dokunup zamanı ona aktar.",
                HintEn = "Collect both flowers' time, then tap the broken bridge to give it time.",
                StartSeconds = 10, ParEchoes = 0, MaxEchoes = 1, FlowerSec = 3, BridgeSec = 5,
                Map = new[] {
                    "#######",
                    "#..E..#",
                    "#G....#",
                    "#__-__#",
                    "#.....#",
                    "#F...F#",
                    "#.....#",
                    "#.....#",
                    "#..S..#",
                    "#######",
                    "#######" } },

            new LevelDef {
                Number = 6, NameTr = "Çürüyen Köprü", NameEn = "Rotting Bridge",
                HintTr = "Köprüyü geçtikten SONRA zamanını çal. Önce çalarsan geçmişin düşer.",
                HintEn = "Steal the bridge's time AFTER crossing it. Steal it first and your past falls.",
                StartSeconds = 5, ParEchoes = 1, MaxEchoes = 2, BridgeSec = 8,
                Map = new[] {
                    "#######",
                    "#E#.a.#",
                    "#A#..G#",
                    "#.#...#",
                    "#.#_=_#",
                    "#.#...#",
                    "#.....#",
                    "#.....#",
                    "#.....#",
                    "#..S..#",
                    "#######" } },

            new LevelDef {
                Number = 7, NameTr = "Üçlü Ekip", NameEn = "Team of Three",
                HintTr = "1. hayat: çiçek + a plakası. 2. hayat: kapıdan geç, çiçek + b plakası. 3. hayat: çıkışa koş.",
                HintEn = "Life 1: flower + plate a. Life 2: through the door, flower + plate b. Life 3: run to the exit.",
                StartSeconds = 4, ParEchoes = 2, MaxEchoes = 3, FlowerSec = 6,
                Map = new[] {
                    "#######",
                    "###E###",
                    "###B###",
                    "#b...F#",
                    "#.....#",
                    "###A###",
                    "#G....#",
                    "#.#.#.#",
                    "#F...a#",
                    "#..S..#",
                    "#######" } },

            new LevelDef {
                Number = 8, NameTr = "Ritim Köprüsü", NameEn = "Rhythm Bridge",
                HintTr = "Köprü çok uzun. Karolar GÖRÜNÜRKEN makinenin zamanını çal: köprü olduğu gibi donar.",
                HintEn = "The bridge is too long. Steal the machine's time while the tiles are VISIBLE: it freezes.",
                StartSeconds = 8, ParEchoes = 0, MaxEchoes = 1, MachineSec = 6,
                Map = new[] {
                    "#######",
                    "#..E..#",
                    "#G....#",
                    "#__r__#",
                    "#__r__#",
                    "#__r__#",
                    "#__r__#",
                    "#__r__#",
                    "#M....#",
                    "#..S..#",
                    "#######" } },

            new LevelDef {
                Number = 9, NameTr = "Zincir", NameEn = "Chain",
                HintTr = "Çiçek ve ağaçtan zaman topla, köprüyü onar, plakada bekle. Sonraki hayatında ağacın açtığı yoldan geç.",
                HintEn = "Gather time from the flower and tree, repair the bridge, wait on the plate. Next life, use the path the tree opened.",
                StartSeconds = 6, ParEchoes = 1, MaxEchoes = 2, FlowerSec = 5, TreeSec = 5, BridgeSec = 4,
                Map = new[] {
                    "#######",
                    "#E....#",
                    "#A#####",
                    "#.#.a.#",
                    "#T#..G#",
                    "#.#_-_#",
                    "#.....#",
                    "#.....#",
                    "#F....#",
                    "#..S..#",
                    "#######" } },

            new LevelDef {
                Number = 10, NameTr = "Saat Kulesi", NameEn = "Clock Tower",
                HintTr = "1: makineyi dondur, çiçeği al, b'ye geç. 2: B kapısından geç, ağacı al, a'da bekle. 3: çıkış.",
                HintEn = "1: freeze the machine, take the flower, go to b. 2: through door B, take the tree, wait on a. 3: exit.",
                StartSeconds = 6, ParEchoes = 2, MaxEchoes = 3, FlowerSec = 5, MachineSec = 6, TreeSec = 8,
                Map = new[] {
                    "#######",
                    "#E#Gb.#",
                    "#A#...#",
                    "#.#__r#",
                    "#.#__r#",
                    "#.Ta_r#",
                    "#.#__r#",
                    "#.#__r#",
                    "#B....#",
                    "#F..SM#",
                    "#######" } },
        };
    }
}
