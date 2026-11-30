# Dededen Kalma — Unity projesi

Şehirden dededen kalma köy evine taşınan bir ailenin, kendi çabasıyla aldığı ilk inekle başlayan
gerçekçi hayvancılık oyunu. 2.5D (HD-2D) görünüm: 3D dünya, ışık ve gölge; içinde 2D çizilmiş binalar,
hayvanlar ve karakterler. Diller: Türkçe ve İngilizce.

## Kurulum (bir kez)

1. **Unity Hub → New project → "Universal 3D"** şablonunu seç (Unity 6 LTS önerilir, 2022.3 LTS de çalışır).
   Bu şablon URP'yi (ışık/gölge sistemi) ve Input System'i hazır getirir.
2. Bu repodaki `unity/DededenKalma` klasörünü projenin **`Assets`** klasörünün içine kopyala.
   Sonuç: `Assets/DededenKalma/Core`, `Assets/DededenKalma/Runtime`, `Assets/DededenKalma/Resources` ...
3. Şablonun açtığı `SampleScene` sahnesinde **Play**'e bas. Oyun kendini otomatik kurar; sahneye bir şey eklemen gerekmez.
4. Telefon için: **File → Build Profiles** (veya Build Settings) → Android/iOS seç → **Switch Platform**, sonra menüden **Dededen Kalma → Mobil ayarlarını uygula** (IL2CPP, ARM64, min Android 7, yatay ekran, .aab).
   Player Settings'te yönü **Landscape** yap (oyun da kendini yataya kilitler).

> Konsolda "URP etkin değil" uyarısı görürsen proje Universal 3D şablonuyla açılmamış demektir.

## Görseller (ChatGPT)

Görseller gelene kadar oyunda kodla çizilmiş yer tutucular görünür. ChatGPT'den gelen PNG'yi aşağıdaki
klasöre **aşağıdaki adla** koyman yeterli; oyun otomatik olarak onu kullanır. İçe aktarma ayarları
(şeffaflık, sıkıştırma, mobil boyut) `Editor/ArtImporter.cs` tarafından otomatik yapılır.

Kurallar: hepsi **tek bir ChatGPT sohbetinde**, **şeffaf arka planlı PNG**. Bina ve objeler
"3/4 yukarıdan, 45 derece" açıyla; hayvanlar **yandan, sağa bakan**. Görselin alt kenarı zemine değmeli.

| Klasör (`Resources/Art/...`) | Dosya adı | Ne |
|---|---|---|
| `UI` | `menu_kapak.jpg` | Hikâye ekranı resmi (16:9) |
| `Buildings` | `bina_ev.png` | Dededen kalma ev |
| `Buildings` | `bina_ahir_harap.png`, `bina_ahir_onarilmis.png`, `bina_ahir_genis.png`, `bina_ahir_modern.png` | Ahırın 4 seviyesi |
| `Buildings` | `bina_kumes_eski.png`, `bina_kumes_saglam.png`, `bina_kumes_buyuk.png` | Kümesin 3 seviyesi |
| `Buildings` | `bina_depo.png`, `bina_kulube.png`, `bina_silo.png` | Yem deposu, köpek kulübesi, silo |
| `Props` | `kavak.png`, `ceviz.png`, `cali.png`, `cit.png`, `saman.png`, `yalak.png`, `bidon.png`, `kuyu.png`, `tabela.png`, `ekin.png` | Ağaçlar ve avlu objeleri |
| `Props` | `traktor.png`, `pikap.png`, `motor.png` | Araçlar |
| `Ground` | `cimen.png`, `toprak.png` | Kenarları birleşen (seamless) çimen ve toprak dokusu, kare |
| `Animals` | `inek_yerlikara.png`, `inek_dak.png`, `inek_jersey.png`, `inek_simental.png`, `inek_holstein.png` | İnekler |
| `Animals` | `koyun_akkaraman.png`, `koyun_kivircik.png`, `koyun_merinos.png`, `koyun_sakiz.png` | Koyunlar |
| `Animals` | `tavuk_koy.png`, `tavuk_ataks.png`, `tavuk_lohmann.png`, `horoz_denizli.png` | Tavuklar |
| `Animals` | `kaz_yerli.png`, `kaz_kars.png`, `kaz_embden.png`, `kaz_toulouse.png` | Kazlar |
| `Animals` | `kopek_sokak.png`, `kopek_karabas.png`, `kopek_akbas.png`, `kopek_kangal.png` | Köpekler |
| `Characters` | `baba.png` (+ `baba_on.png`, `baba_arka.png`) | Oyuncu karakteri; oyunda sağa bakan yan görünüş kullanılır |
| `UI` | `ikon_money.png`, `ikon_energy.png`, `ikon_feed.png`, `ikon_morale.png`, `ikon_milk.png`, `ikon_egg.png`, `ikon_vet.png`, `ikon_hay.png`, `ikon_pitchfork.png` | Simgeler |
| `UI` | `balon_sick.png`, `balon_hungry.png` | Hayvan üstü durum balonları |

### Animasyon için parçalı hayvanlar

Tek parça görsel (`inek_yerlikara.png`) konunca hayvan nefes alır, yürürken sallanır, otlarken eğilir.
Bacakları ayrı ayrı oynayan tam animasyon için parça sayfası gerekir: `inek_yerlikara_parca.png`
(gövde, kafa, kulaklar, kuyruk, 4 bacak ayrı) ve onun tanımı `inek_yerlikara_rigdef.json`.
Parça sayfasını bana gönder, JSON tanımını ben çıkarıp ekleyeceğim.

### Görsel hazırlama araçları

ChatGPT görselleri olduğu gibi de çalışır ama `tools/art_prep.py` kenar halesini ve kırıntıları temizler,
kırpar, mobil için küçültür ve sayfaları (ikon seti, karakter görünüşleri) parçalara böler.
Parçalı hayvanlar için `tools/make_rig.py` + `tools/rig_inek_yerlikara.py` örneği kukla tanımını üretir.

**Şu an oyunda olan görseller:** hepsi — 11 bina, 13 avlu objesi ve araç, 3 zemin dokusu, 21 hayvan (hepsi parçalı ve animasyonlu), 5 karakter, 20 simge, hikâye ve açılış resmi, uygulama simgesi ve mağaza görseli (`Store/`).
Hayvan kuklaları `tools/auto_rig.py` ile otomatik çıkarılır: `python3 tools/auto_rig.py cow tam.png parcalar.png Resources/Art/Animals inek_holstein onizleme.png`

## Oyunun yapısı

```
DededenKalma/
  Core/        Oyun kuralları (saf C#, Unity'den bağımsız, test edilir)
    Defs.cs        türler, ırklar, fiyatlar, yapılar, araçlar, krediler, hedefler
    State.cs       kaydedilen oyun durumu + kaydedilebilir rastgele sayı üreteci
    Simulation.cs  günlük işler, gün sonu, pazar, sağlık, üreme, aile, banka
    Calendar.cs    takvim (1. gün = 1 Mart), mevsimler, pazar günleri, Kurban
    Loc.cs         TR/EN metinler ve sayı/para biçimi
  Runtime/     Unity tarafı
    GameApp.cs     giriş noktası, her şeyi birbirine bağlar (otomatik kurulur)
    WorldView.cs   köy haritası, binalar, ağaçlar, araçlar, mevsim (kar)
    FarmLayout.cs  harita yerleşimi
    CameraRig.cs   2.5D kamera: sürükle, yakınlaştır, takip et
    PlayerAvatar.cs  karakter: dokunulan yere yürür, binaların etrafından dolaşır, iş yapar
    HerdView.cs    hayvanların gezinmesi, otlama, gece ahıra/kümese dönme, durum balonları
    Puppet.cs, Rig.cs  parçalı kukla animasyonu (nefes, yürüme, kuyruk, kulak, otlama)
    DayNight.cs    saat (enerjiye göre ilerler), güneş, akşam ışığı, gece
    Weather.cs     kar ve yağmur
    SaveSystem.cs  otomatik kayıt (+ yedek), ayarlar
    Art.cs, Placeholders.cs, Paint.cs  görsel yükleme ve yer tutucu çizimler
    UI/            arayüz (UI Toolkit): üst şerit, menüler, paneller, mandıra fişi
  Resources/
    Lang/strings.tsv   bütün metinler (anahtar, Türkçe, İngilizce)
    Shaders/DK_SpriteLit.shader  ışık alan, gölge düşüren 2D görsel shader'ı (rüzgâr, kar)
    UI/Game.uss        arayüz stilleri
    Fonts/             Nunito (Türkçe karakterli, OFL lisanslı)
    Art/               ChatGPT görselleri buraya
  Editor/ArtImporter.cs  görsel içe aktarma ayarları + "Dededen Kalma" menüsü
```

## Performans notları

- Oyun kuralları kare başına değil, yalnızca bir işlem yapılınca ve gün sonunda çalışır.
- Arayüz yalnızca durum değişince güncellenir.
- Aynı görseli kullanan her şey tek malzemeyi paylaşır (SRP Batcher dostu).
- Hayvanların hepsi tek bir döngüde güncellenir; kuklalar kendi Update'ini çalıştırmaz.
- Ayarlardan 30/60 FPS ve gölgeler açılıp kapatılabilir.

## Testler (geliştirici için)

```
dotnet run --project tests/CoreTests      # kurallar, takvim, kayıt, çeviriler, 1500 günlük rastgele oyunlar, denge raporu
python3 tests/check_font.py               # fontta eksik karakter var mı
```
