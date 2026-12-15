# Üçüncü Misafir — Unity 6 kurulumu (sürüm 0.2)

## 1. Oyunu çalıştır (reklamsız, 5 dakika)
1. Unity Hub → yeni, boş **2D** proje.
2. Bu klasördeki `Assets/Misafir` klasörünü projenin `Assets` klasörüne kopyala.
3. **Senin ses dosyaların:** eski paketteki `s0 … s8` dosyalarını `Assets/Misafir/Resources/M3/` içine koy.
   Koymazsan oyun aynı sesleri kodla üretir, hiçbir ses boş kalmaz.
   İstersen `s9` (kamera paraziti), `s10` (yanlış hat), `s11` (tık), `s12` (gerilim döngüsü), `s13` (kalp atışı) adlı dosyalar da ekleyebilirsin.
4. Boş sahneyi kaydet. Game görünümünde 9:18 dikey seç ve Play'e bas. Sahneye elle hiçbir şey ekleme.
5. `cast.png` → Inspector → **Alpha Is Transparency** işaretli olsun.

Editörde reklam ve satın alma **test modunda** çalışır: "İkinci şans"a basınca 2 saniyelik "TEST REKLAMI" ekranı açılır, "Reklamsız" düğmesi satın almayı taklit eder. Bu ekranlar telefonda asla görünmez.

## 2. Telefon (Android)
Build Profiles → Android → açık sahneyi ekle → Player Settings → Orientation **Portrait**.

## 3. Reklam (AdMob)
1. Google Mobile Ads Unity eklentisini kur (github.com/googleads/googleads-mobile-unity → Releases → son `.unitypackage`).
2. **Assets → Google Mobile Ads → Settings** içine AdMob **uygulama kimliğini** yaz (Android ve iOS).
   ⚠️ Bu boş kalırsa oyun telefonda açılışta çöker.
3. Player Settings → Other Settings → **Scripting Define Symbols** → `MISAFIR_ADMOB` ekle.
4. `Scripts/MisafirGelir.cs` başındaki 4 reklam kimliği şu an Google'ın **test** kimlikleri. Yayından önce kendi kimliklerinle değiştir.
5. Kendi reklamına asla tıklama, test için test kimliklerini kullan.

Avrupa için zorunlu izin formu (Google UMP) kodda hazır. AdMob panelinde **Privacy & messaging → GDPR mesajı** oluşturman yeterli.
`app-ads.txt` sitende zaten var (`pub-9584683960844465`).

## 4. Satın alma (Reklamsız paket)
1. Window → Package Manager → **In-App Purchasing** (5.x) kur. Services → In-App Purchasing → projeyi bağla.
2. Scripting Define Symbols → `MISAFIR_IAP` ekle (iki sembol: `MISAFIR_ADMOB;MISAFIR_IAP`).
3. Google Play Console'da **kalıcı (tek seferlik) ürün** aç: kimlik `misafir_reklamsiz`. App Store'da da aynı kimlikle Non-Consumable.
4. Fiyat mağazadan otomatik gelir ve düğmede görünür.

## Para kazanma kuralları
| Ne | Nerede | Kural |
|---|---|---|
| Ödüllü reklam | Kaybedince "Reklam izle • İkinci şans" | Tur başına bir kez, sadece panik veya ihlal ile kaybedince. Ödül reklam kapanınca verilir. |
| Ara reklam | Sonuç ekranından çıkarken | En erken 2 turda bir, en az 120 sn arayla. **Oyun sırasında asla.** |
| Reklamsız paket | Ana menü sağ üst | Ara reklamları kaldırır, ikinci şansı reklamsız yapar. iOS'ta "Satın alımı geri yükle" düğmesi var (Apple zorunlu tutuyor). |

## Sesler: hangi olay hangi sesi çalar
| Olay | Ses |
|---|---|
| Ana menü / oyun arka planı | s0 ortam (döngü, ekrana göre yumuşak seviye) |
| Kapıyı vur / Fısılda / Tel / Işığı kes | s1 / s2 / s3 / s4 |
| Duvaklı kadın belirdi | s5 tek zil (canlı) · s5 + 0,75 sn sonra ikinci zil (ters kayıt) |
| Süre doldu (ihlal) | s6 + korku görüntüsü + titreşim |
| Doğru hat / oda geçişi / vardiya tamam / ikinci şans | s7 |
| Tur bitti | s8 (1,3 sn karartmadan sonra; s6 ile üst üste binmez) |
| Telefon ekranı | s5, 3,2 sn arayla çalmaya devam eder |
| Kamera değiştirme | s9 parazit |
| Yanlış hat | s10 (eski sürümde yanlışlıkla kapı sesi çalıyordu) |
| Menü düğmeleri | s11 tık (kendi sesi olan düğmelerde çalmaz) |
| Kadın ekrandayken | s12 gerilim, süre azaldıkça yükselir |
| Panik %70 üstü | s13 kalp atışı, panik arttıkça hızlanır |

Reklam açıkken bütün sesler ve oyun durur, reklam kapanınca devam eder.

## Bu sürümde düzeltilenler
- **Derleme hatası:** `panic` tam sayıydı, script Unity'de hiç derlenmiyordu (MisafirGame.cs satır 92). Düzeltildi.
- Yanlış hat kesince kapı sesi çalıyordu → yanlış hat sinyali.
- Ters kayıt ikinci zili geri sayıma bağlıydı: yanlış kesmeler zili kaydırıyor, zil ihlal sesiyle aynı anda çalabiliyordu → düzeltildi.
- Son ihlalde korku görüntüsü hiç görünmüyordu (oyun anında bitiyordu) → 1,3 sn korku sahnesi, sonra sonuç.
- Korku görüntüsü kamera alanına basılıp yamuluyordu → oranı korunarak yaklaşan kesit.
- Duvaklı kadın 04 kamerasında ekrandan taşıyordu.
- Efekt örtüleri bir anda kesiliyordu → yumuşak giriş/çıkış, ışık kesmede titreşip kararma.
- Panik %100'ü aşınca ekranda %107 gibi değerler görünüyordu.
- Her karede yazı stili yeniden oluşturuluyordu (telefonda takılma) → önbellek.
- Eksik ses dosyasında hata vardı → kodla üretilen yedek ses.
- Oyun iki kez kurulabiliyordu (sahne yeniden yüklenince ikinci kopya) → engellendi.

## Hedef puanlar (zorluk)
Gece 1: **600** · Gece 2: **880** · Gece 3: **1150** (eskiden 560 / 720 / 880). `MisafirKural.cs` içindeki `Goals` satırından değiştirebilirsin.
Eski hedeflerde 3. gece 1. geceden kolaydı (sonraki gecelerde daha çok hayalet ve +60 puan geliyor). Benzetimle ölçülen kazanma oranları:

| Oyuncu | Gece 1 | Gece 2 | Gece 3 |
|---|---|---|---|
| Usta | %100 | %100 | %100 |
| İyi | %95 | %71 | %39 |
| Orta | %13 | %5 | %1 |

## Yeni animasyonlar
Ziyaretçiler nefes alıyor; her efekte ayrı tepki (kapı: sıçrama, fısıltı: ürperme, tel: eğilme, ışık: karanlıkta titreme) · kamera değişiminde parazit · kadın belirerek geliyor, titriyor, kayıyor · kırmızı alarm çerçevesi · yüksek panikte kalp atışıyla kızaran kenarlar · yükselen "+puan" yazısı · oda geçişinde karartma · yanıp sönen REC · telefon ekranında zil ile yanan kırmızı lamba · menüde yavaş yakınlaşan kapak ve titreyen başlık.
"Az hareket" ayarında sarsıntı, parazit, korku görüntüsü ve titreşim kapanır.

## Nasıl test edildi
- Tüm scriptler gerçek Unity kütüphanelerine karşı derlendi: paketsiz ve `MISAFIR_ADMOB;MISAFIR_IAP` açıkken, 0 hata.
  IAP kodu Unity IAP 5.6.2'nin gerçek kaynağındaki imzalara göre yazıldı. AdMob kodu belgelere göre yazıldı ve taklit kütüphaneyle derlendi. Gerçek eklentiyle ilk derlemede bir uyumsuzluk çıkarsa hata mesajını bana gönder.
- `Testler/KuralTestleri.cs`: her olayın doğru sesi çaldığını tek tek kontrol eden testler + 6.000 iyi, 6.000 hatalı, 3.000 rastgele oyun: 0 hata.
- `ses-onizleme/`: kodla üretilen 14 sesin WAV hâli (dinleyebilirsin).
- `ekran-kontrolu/`: oyunun gerçek çizim kodundan çıkarılan 12 oyun karesi.

**Yapılamayan:** Unity editörü ve gerçek telefon burada yok. Telefonda menü, ses, reklam ve satın almayı mutlaka bir kez dene.
