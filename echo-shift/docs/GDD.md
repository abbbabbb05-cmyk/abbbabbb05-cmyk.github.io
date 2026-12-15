# ECHO SHIFT — Oyun Tasarım Dokümanı (v1.0)

> **Tek cümle:** Çaldığın her saniye, yeni bir sen.
>
> Dikey ekranlı, tek parmakla oynanan, 10–60 saniyelik bir zaman döngüsü bulmacası.
> Dünyadaki nesnelerden zaman çalarsın. Çaldığın zaman, geçmiş hayatının bir yankısı
> olarak seninle birlikte oynayacak **yeni bir hayat** olur. Ama çaldığın her şey
> geçmişindeki seni de etkiler.

---

## 1. Dürüst değerlendirme: neyi değiştirdim, neden

| Orijinal fikir | Sorun | Karar |
|---|---|---|
| Her 10 sn'de otomatik kopya + kopya için zaman toplamak gerekir | İki kural birbiriyle çelişiyor | **Tek kural:** Bir sonraki hayatın, bu hayatta çaldığın saniye kadar sürer. Sabit 10 sn yok. |
| Dünya kalıcı olarak değişiyor + kopyalar hareketlerini tekrarlıyor | Kopya bir öncekinde çaldığı nesneden tekrar çalmaya çalışınca mantık çöküyor | **Her hayatta dünya baştan başlar.** Kalıcı görünen değişiklikler aslında yankıların eylemlerinin yeniden oynatılmasıdır. Böylece geçmiş hep tutarlıdır. |
| Kopya, değişen dünyada görevini yapamazsa ne olacağı belirsiz | Oyuncu neden kaybettiğini anlamaz | **PARADOKS kuralı:** Yankı kayıtlı adımını atamazsa kırılır, hayat 1 sn içinde geri sarılır. Ceza yok, hemen tekrar dene. |
| Fizik tabanlı + tek parmak | Fizik her tekrarda farklı sonuç verir, kayıt bozulur; telefonda zıplamalı platform zor | **Kare tabanlı dünya, dokununca yürü.** Simülasyon 0,25 sn'lik adımlarla deterministik; zıplama yok. |
| 10 kopya | A16 ekranında okunamaz | **En fazla 4 yankı**, her biri farklı renk + numara. |
| 20 özellik aynı anda | Günde 2 saatle 1 yılı aşar | Prototip = çekirdek döngü + 10 bölüm + ses + reklam + satın alma. Gerisi sonra. |
| Ödüllü reklamla ekstra süre her yerde | Süre satmak bulmacayı satmak demek | Ekstra süre **sadece "Zaman Tükendi" ekranında, bölüm başına 1 kez**. Asıl ödüllü reklam: ipucu. |

**Benzer oyunlar ve farkımız**

| Oyun | Ortak nokta | ECHO SHIFT'in farkı |
|---|---|---|
| Chronotron, Cursor*10, The Company of Myself (Flash dönemi) | Geçmiş kopyalarla iş birliği | Kopya sayısı sabit değil, **çaldığın zamanla satın alınıyor** |
| Braid | Zaman manipülasyonu | Geri sarma değil, **zaman ekonomisi** |
| The Talos Principle (kayıt cihazları) | Kendi kaydınla bulmaca | Kayıt, **senin değiştirdiğin dünyada** oynuyor → paradoks |
| Timelie | Zaman çizelgesi bulmacası | Tek parmak, 30 sn'lik mobil bölümler |

**Benzersiz kanca (mağaza ilk cümlesi):** *"Ağaçtan, köprüden, makineden zaman çal. Her saniye yeni bir sen doğurur. Ama geçmişinin yürüdüğü köprüyü çalarsan... paradoks."*

---

## 2. Çekirdek kurallar (kodda birebir uygulanan)

1. **Hayat (tur):** 1. hayat bölümün başlangıç süresi kadar sürer (4–10 sn).
2. **Saat ancak ilk dokunuşta başlar.** Oyuncu önce bakar, anlar; baskı yok.
3. **Hareket:** Bir kareye dokun → en kısa yoldan yürür (1 kare = 0,25 sn). Kapı veya ritim karosu kapalıysa önünde bekler.
4. **Zaman çalmak:** Canlı bir nesneye dokun → yanına gider, zamanını alır. Nesne yaşlanır (ağaç kurur ve yol açılır, köprü çöker, makine durur).
5. **Zaman vermek:** Ölü bir nesneye dokun → GELECEK kumbarasındaki saniyelerden bedelini öder, nesne gençleşir.
6. **GELECEK kumbarası:** Bu hayatta çaldığın ve harcamadığın saniyeler.
7. **YANKI:** Süre bitince (veya YANKI düğmesine basınca) bu hayatın bir **yankıya** dönüşür. Yeni hayat, kumbaradaki saniye kadar sürer. Kumbara boşsa → **ZAMAN TÜKENDİ**.
8. **Her hayatta dünya baştan başlar**; yankılar sırayla hareket eder, sen en son. Geçmişin her zaman aynı şeyi yapar.
9. **PARADOKS:** Bir yankı adımını atamazsa (yol kapalı, nesne zaten çalınmış, ayağının altındaki köprü yok) → kırılır, hayat geri sarılır.
10. **Düşmek:** Ayağının altındaki karo kaybolursa düşersin → hayat geri sarılır.
11. **Bitirme süresi dolan yankı** son karesinde durur (plakayı basılı tutmaya devam eder).
12. **Kazanmak:** Sen (şimdiki hâlin) çıkış portalına ulaşırsın.

**Yıldızlar:** ★ bitir · ★ en fazla "par" kadar yankı kullan · ★ Altın Saniye'yi al (kazanılan hayatta herhangi biri alabilir).

**Neden bağımlılık yapar?** Kaybetmek hiçbir zaman "her şey baştan" değildir: paradoksta sadece o hayat 1 saniyede geri sarılır. GERİ AL son yankıyı siler. Ölüm değil, "bir daha deneyeyim" hissi.

---

## 3. Nesneler

| Nesne | Canlıyken | Çalınınca (yaşlanma) | Zaman verilince | Rozet |
|---|---|---|---|---|
| 🌳 Ağaç | Yolu kapatır | Kurur, kütük olur → **geçilebilir** | Yeniden büyür (üstünde biri varsa büyüyemez) | çalınabilir saniye |
| 🌸 Zaman Çiçeği | Saf zaman kaynağı, engel | Solar | Açar | |
| 🌉 Köprü | Uçurumun üstünde yol | **Çöker** → üstündeki düşer | Onarılır | |
| ⚙️ Makine | Ritim karolarını çalıştırır | Durur → **karolar o anki hâlinde donar** | Tekrar çalışır | |
| 🟦 Ritim karosu | 1 sn görünür / 1 sn görünmez; kaybolmadan önce titrer | — | — | |
| 🔘 Plaka + 🚪 Kapı | Üstünde biri varken aynı renkli kapı açık | — | — | |
| ★ Altın Saniye | 3. yıldız | — | — | |

Rozetler: **mavi sayı** = çalınabilecek saniye, **altın +sayı** = onarma bedeli. Oyuncu hiçbir şeyi ezberlemek zorunda kalmaz.

---

## 4. İlk 5 saniye ve öğretim

* Açılışta reklam yok, giriş ekranı yok. **OYNA** → doğrudan 1. bölüm.
* 1. bölüm: tek koridor, parlayan portal. Altta "Başlamak için bir kareye dokun". Oyuncu dokunur, Tik zıplayarak yürür, portala girer → 3 saniyede ilk zafer.
* Her bölüm **tek yeni fikir** öğretir. Yazı en fazla bir satır, ilk 3 bölümde otomatik gösterilir.
* İlk paradoks (4. ve 6. bölüm) bilerek kolay yakalanacak şekilde tasarlandı: oyuncu kuralı kaybederek değil, **görerek** öğrenir.

---

## 5. Prototip bölümleri (10 bölümün hepsi otomatik testle çözülüyor)

| # | Ad | Öğrettiği | Başlangıç | Par yankı | Çözüm özeti |
|---|---|---|---|---|---|
| 1 | İlk Adım | Dokun-yürü | 8 sn | 0 | Portala yürü. Altın Saniye sol cepte. |
| 2 | Saniye Hırsızı | Zaman çalma | 8 sn | 0 | İki ağacın zamanını çal, kuruyan ağaçlardan geç. |
| 3 | Yeni Bir Sen | İlk yankı | 7 sn | 1 | Çiçeği çal, plakaya bas, YANKI. Geçmişin kapıyı tutarken geç. |
| 4 | Kapı Nöbeti | Yankı + çalma | 5 sn | 1 | Ağacı çal (yol + zaman), plakada bekle. 2. hayatta kapıdan geç. |
| 5 | Zaman Ver | Zaman aktarma | 10 sn | 0 | İki çiçek (3+3), yıkık köprüye 5 ver, geç. |
| 6 | Çürüyen Köprü | Yaşlanma + paradoks | 5 sn | 1 | Köprüyü **geçtikten sonra** çal, plakada bekle. Erken çalarsan geçmişin düşer. |
| 7 | Üçlü Ekip | İki yankı | 4 sn | 2 | 1: çiçek + a. 2: kapıdan geç, çiçek + b. 3: çıkışa koş. |
| 8 | Ritim Köprüsü | Hareketli platform | 8 sn | 0 | 5 karelik köprü 1 sn'de geçilemez. Karolar görünürken makineyi çal → köprü donar. |
| 9 | Zincir | Bağlı bulmaca | 6 sn | 1 | Çiçek + ağaç → köprüyü onar → plaka. Ağacın açtığı yol 2. hayatın yolu. |
| 10 | Saat Kulesi | Hepsi | 6 sn | 2 | Makineyi dondur, çiçek, b. → B'den geç, ağaç, a. → çıkış. |

Harita sembolleri ve tanımlar: `Assets/EchoShift/Scripts/Core/Levels.cs`. Yeni bölüm eklemek = 11 satırlık metin.

---

## 6. Görsel kimlik

* **Ana karakter "Tik":** Kum renginde yuvarlak bir zaman ruhu. Karnında dönen tek bir saat ibresi, iki iri göz, hareket yönüne bakar, göz kırpar, zıplarken esner.
* **Yankılar:** Aynı şekil, yarı saydam neon renkler (pembe, mavi, lime, mor), başlarında numara.
* **Dünya:** Gece mavisi "Saat Bahçesi". Koyu lacivert zemin karoları, uçurumlarda yavaşça kayan yıldızlar.
* **Zaman enerjisi:** Turkuaz (çalma) ve altın (verme) parçacıklar eğri bir yol izleyerek akar.
* **Yaşlanma:** Ağaç yaprakları küçülüp kahverengileşir, gövde eğilir; köprü tahtaları kayıp dağılır; makinenin çarkı yavaşlayıp paslanır. Gençleşmede esneyerek (OutBack) geri gelir.
* **Gerilim:** Son 3 saniyede saat kırmızıya döner, kenarlarda kırmızı titreşim, yarım saniyede bir tık sesi, müzik %8 hızlanır, hafif titreşim.
* **Paradoks:** Kırmızı flaş, ekran sarsıntısı, yankı titreyerek kırılır, bitcrush "glitch" sesi.
* **Geri sarma:** Turkuaz flaş + başlangıç karesinden halka dalgası + ters "vınn" sesi.
* **Bölüm sonu:** Tik portala dönerek girer, altın patlama, yıldızlar tek tek "ding". **TEKRAR İZLE** son hayatı tüm yankılarla 2× hızda oynatır (paylaşılabilir an).

Kod şu an tüm görselleri kendisi üretiyor (oyun görselsiz çalışır). ChatGPT görselleri gelince aynı isimle `Resources` klasörüne atman yeterli → `GORSEL_PROMPTLARI.md`.

## 7. Ses tasarımı

Tüm sesler kodla sentezleniyor (telif riski yok): adım, çalma (yükselen süpürme), verme (üçlü çan), yankı (akorla yükselen dalga), paradoks (glitch), düşme, kapı, tık, kazanma arpeji, yıldız, altın saniye, geri sarma. Müzik: 90 BPM, Lm–Fa–Do–Sol, yumuşak pad + kum saati tıkırtısı + arpej. İstenirse `Resources/EchoShift/Audio/<isim>` ile değiştirilir (ElevenLabs Sound Effects ile üretilebilir).

## 8. Gelir modeli

### Reklam yerleşimi (AdMob)

| An | Reklam | Kural (başlangıç değerleri) |
|---|---|---|
| Uygulama açılışı | **Yok** | Asla. |
| 1–4. bölüm | **Yok** | Öğrenme dönemi korunur. |
| Bölüm bitti → SONRAKİ | Geçiş (interstitial) | 4. bölümden sonra, en az 2 bölümde bir, en az 150 sn arayla, oturumun ilk 3 dk'sı yok, ödüllü reklamdan sonra 90 sn yok. |
| Kaybetme / paradoks / tekrar | **Yok** | Asla. Kızgın oyuncuya reklam = kayıp oyuncu. |
| İPUCU | Ödüllü | İlk 3 ipucu ücretsiz, sonra reklamla. |
| ZAMAN TÜKENDİ | Ödüllü "+5 sn" | Bölüm başına 1 kez. |
| Banner | **Yok** | Bulmaca alanını daraltır, az kazandırır. |

Takip: AdMob'da ödüllü reklam başına **gösterim/aktif kullanıcı** ve 1. gün tutma. Tutma düşerse önce geçiş reklamı aralığını büyüt (150 → 240 sn).

### Satın almalar

| Ürün | Tür | Fiyat | İçerik |
|---|---|---|---|
| `com.numangames.echoshift.noads` | Kalıcı | 2,99 $ | Geçiş reklamı yok; ipucu ve +5 sn reklamsız |
| `com.numangames.echoshift.supporter` | Kalıcı | 4,99 $ | Reklamsız + 3 özel kostüm (Gece, Altın, Kozmik) |

Kostümler: Kum (ücretsiz), Nane (10★), Gül (20★), Gece/Altın/Kozmik (paket). "Satın alımları geri yükle" Ayarlar'da (Apple zorunlu tutar).

## 9. App Store 4.3(a) ve Google Play uyumu

* Hazır şablon, hazır asset paketi **yok**: tüm kod ve görseller bu projeye özel.
* Mağaza metni ilk cümlede benzersiz mekaniği anlatır; ekran görüntülerinin ilki paradoks anı olsun.
* Aynı geliştirici hesabından benzer görünen ikinci bir oyun yükleme.
* Reklamlar butonlara yakın değil, oyun ortasında değil; ödüllü reklam her zaman isteğe bağlı.
* Gizlilik politikası: `echo-shift/gizlilik.html` (bu depo GitHub Pages'te yayında).
* iOS'ta izleme izni istenmiyor → reklamlar kişiselleştirilmemiş (önceki oyunla aynı yaklaşım). AB için UMP onay formu kodda.

## 10. Teknik mimari

```
Assets/EchoShift/Scripts/
  Core/        (UnityEngine YOK — Mac'te testle doğrulanır)
    CoreTypes.cs     kurallar, eylem/olay tipleri
    Level.cs         harita ayrıştırma
    Levels.cs        10 bölüm
    Simulation.cs    deterministik dünya (0,25 sn tik)
    EchoGame.cs      hayat/yankı/kumbara/ikinci şans/geri al
    PlayerAgent.cs   dokun-yürü, yol bulma (BFS)
  Game/        (Unity görünümü)
    App.cs           açılış, kamera, menüler, mağaza, ayarlar, dokunmatik
    GameScreen.cs    HUD, döngü, paradoks/kazanma, reklam anları, tekrar izleme
    BoardView.cs     tahta, karakterler, nesne animasyonları, efektler
    Gfx.cs / Ui.cs / Tween.cs   prosedürel sprite, kodla arayüz, tween
    AudioManager.cs  sentez sesler + müzik + gerilim
    Haptics.cs, SaveSystem.cs, Loc.cs
  Services/
    Ads.cs           AdMob + UMP + yerleşim kuralları (ECHO_ADMOB)
    Purchases.cs     Unity IAP 4.x (ECHO_IAP)
tests/LevelTests.cs  10 bölümün çözümü + kural testleri
```

**Neden böyle?**
* **Sahne/prefab bağlantısı yok:** boş sahnede Play'e basınca oyun kendini kurar → "referans kayboldu" hatası olamaz.
* **Canvas/EventSystem yok:** yeni/eski Input System uyuşmazlığı hataları olamaz.
* **Reklam ve satın alma derleme sembolüyle açılır:** SDK kurulmadan proje yine derlenir.
* **8 GB M1 dostu:** tek sahne, 2D, çok az doku, 60 FPS sınırı. A16'da çizim çağrısı < 150.

## 11. Geliştirme planı (günde 2 saat)

| Hafta | Hedef | Çıktı |
|---|---|---|
| 1 | Unity kurulumu, kodu içe aktar, editörde 10 bölümü oyna, A16'ya ilk APK | Oynanabilir prototip |
| 2 | 5 kişiye oynat (bakarak, konuşmadan). Takıldıkları yerleri not al, bölüm sürelerini ayarla | Ayarlanmış bölümler |
| 3 | ChatGPT görselleri (karakter, nesneler, ikon) → Resources'a koy, renk uyumu | Görsel kimlik |
| 4 | AdMob + UMP, IAP, gizlilik sayfası, mağaza metinleri | Yayına hazır yapı |
| 5 | Google Play kapalı test (12 test kullanıcısı, 14 gün) | Geri bildirim |
| 6–7 | Dünya 2: "Paslı Şehir" (araba: pasla/yolu kapat, yeni nesne), 10 bölüm daha | İçerik |
| 8 | Play Store yayın + App Store başvurusu | Yayın |

**Yayın sonrası (oyun tutarsa):** günlük bulmaca (tek bölüm, herkes aynı), dünya 3 "Kum Çölü" (kum saati nesnesi: zamanı ters akar), başarımlar, gizli bölümler (Altın Saniye toplayarak).

## 12. Başarı ölçütleri (kapalı test)

* 1. bölümü bitirme: **> %95** (değilse öğretim bozuk)
* 3. bölümü bitirme: **> %80** (yankı fikri anlaşılıyor mu)
* Ortalama oturum: **> 6 dk**
* 1. gün tutma: **> %35**
* Paradoks sonrası "tekrar dene" oranı: **> %90**
