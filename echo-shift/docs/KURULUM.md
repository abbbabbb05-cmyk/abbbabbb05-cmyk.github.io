# ECHO SHIFT — Kurulum ve Yayın Rehberi (MacBook Air M1 + Samsung A16)

## A. Projeyi ilk kez açmak (≈ 30 dk)

1. **Unity Hub** → Installs → **Unity 6 LTS** (en güncel 6000.x LTS). Modüller:
   - Android Build Support (+ OpenJDK + Android SDK & NDK)
   - iOS Build Support
2. Projects → New project → şablon **Universal 2D** → ad: `EchoShift`.
3. Bu klasördeki `Assets/EchoShift` klasörünü projenin `Assets/` klasörüne kopyala.
4. Unity'de **Edit → Project Settings → Player**:
   - Company Name: `Numan Games` · Product Name: `ECHO SHIFT`
   - Package Name (Android) / Bundle Identifier (iOS): `com.numangames.echoshift`
   - Resolution and Presentation → Default Orientation: **Portrait**
   - Other Settings → Scripting Backend: **IL2CPP**, Target Architectures: **ARM64** (Android)
   - Target API Level: **Automatic (highest installed)**
5. `SampleScene`'i aç (boş sahne yeterli) → **Play**. Oyun kendini kurar: menü, ses, müzik, 10 bölüm.
   - Game penceresinde çözünürlüğü **1080×2400 Portrait** yap (A16'ya yakın).

> Sahneye hiçbir obje eklemene, hiçbir şeyi sürükleyip bağlamana gerek yok.
> Input System "yeni", "eski" veya "Both" — üçünde de çalışır.

## B. Samsung A16'da denemek

1. Telefonda: Ayarlar → Telefon hakkında → Yazılım bilgileri → **Yapım numarasına 7 kez dokun** → Geliştirici seçenekleri → **USB hata ayıklama** aç.
2. USB ile Mac'e bağla, telefondaki izni onayla.
3. Unity → File → Build Profiles → Android → **Switch Platform** → Run Device: A16 → **Build And Run**.

## C. Kuralları Unity açmadan test etmek

```bash
brew install mono          # bir kez
bash tests/run_tests.sh    # 10 bölümün çözümü + paradoks/düşme/ikinci şans testleri
```
Yeni bölüm eklediğinde `tests/LevelTests.cs` içine çözümünü yaz: oyun mantığı bozulursa burada yakalarsın.

## D. Reklamlar (AdMob) — yayından ~1 hafta önce

1. AdMob'da uygulama oluştur (Android + iOS ayrı). İki reklam birimi: **Ödüllü** ve **Geçiş**.
2. Google Mobile Ads Unity eklentisini kur (GitHub "googleads-mobile-unity" son sürüm `.unitypackage`, ya da OpenUPM).
3. **Assets → Google Mobile Ads → Settings**: Android ve iOS **App ID**'lerini gir.
4. Player Settings → Other Settings → **Scripting Define Symbols**: `ECHO_ADMOB` ekle (Android ve iOS için ayrı ayrı).
5. `Assets/EchoShift/Scripts/Services/Ads.cs` içindeki `AdIds` sabitlerine gerçek reklam birimi ID'lerini yaz.
   - Development Build'de otomatik **test reklamı** gelir. Kendi canlı reklamına asla tıklama.
6. AdMob → **Gizlilik ve mesajlaşma** → AB (GDPR) onay mesajı oluştur. Kod onay formunu otomatik gösterir, Ayarlar'a "Gizlilik seçenekleri" düğmesi ekler.
7. `app-ads.txt` bu depoda zaten yayında (`pub-9584683960844465`). Mağaza sayfasındaki geliştirici web sitesi bu alan adı olmalı.

Reklam kuralları (`AdPolicy`): ilk 4 bölüm reklamsız, geçiş reklamı sadece "SONRAKİ"ye basınca, en az 2 bölümde bir ve 150 sn arayla; kaybedince asla. Banner yok.

## E. Satın almalar

1. Package Manager → **In-App Purchasing 4.12.x** kur.
2. Scripting Define Symbols: `ECHO_IAP` ekle.
3. Google Play Console ve App Store Connect'te **aynı ID'lerle** iki kalıcı ürün oluştur:
   - `com.numangames.echoshift.noads` — 2,99 $
   - `com.numangames.echoshift.supporter` — 4,99 $
4. Satın almayı test etmek için Play Console'da lisans test kullanıcısı ekle, App Store için Sandbox hesabı kullan.

> `ECHO_ADMOB` / `ECHO_IAP` eklendikten sonra konsolda hata görürsen tam hata metnini bana gönder
> (unity-hata-bul). Bu iki bölüm SDK kurulmadan derlenemediği için onları burada çalıştıramadım;
> geri kalan tüm kod Unity kütüphaneleriyle derlenip test edildi.

## F. Yayın öncesi kontrol listesi

| | Adım |
|---|---|
| ⬜ | Version (1.0.0) ve Bundle Version Code artırıldı |
| ⬜ | `AdIds` gerçek ID'ler, test cihazında test reklamı görünüyor |
| ⬜ | Gizlilik politikası URL: `https://abbbabbb05-cmyk.github.io/echo-shift/gizlilik.html` |
| ⬜ | Google Play: Veri güvenliği formu (reklam kimliği, cihaz bilgisi → AdMob), içerik derecelendirmesi, hedef kitle (13+), "reklam içeriyor" |
| ⬜ | App Store: App Privacy (AdMob için "Tanılama / Cihaz kimliği / Reklam verisi — izleme yok"), yaş derecelendirmesi, iPhone 6.9" ekran görüntüleri |
| ⬜ | Uygulama ikonu 1024×1024, iOS için şeffaflık yok |
| ⬜ | A16'da: ilk açılış, kayıt (uygulamayı kapat-aç), reklamlar, ses/müzik/titreşim ayarları, Android geri tuşu, arka plana alıp dönme |
| ⬜ | Google Play kapalı test: 12 test kullanıcısı × 14 gün (test-kullanici-bul) |
| ⬜ | Mağaza metni: ilk cümle benzersiz mekanik (magaza-sayfasi) |

Mağaza kuralları ve test şartları değişebilir; yayın haftasında Play Console ve App Store Connect'teki güncel uyarıları kontrol et.
