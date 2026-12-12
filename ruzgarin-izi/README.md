# Rüzgârın İzi

Parmağınla rüzgâr yolları çizdiğin, uçan gemini ışık tohumlarına ve limana ulaştırdığın bir bulmaca/aksiyon oyunu.
Tarayıcıda çalışır, kurulum gerekmez. Çevrimdışı da oynanabilir ve ana ekrana uygulama olarak eklenebilir (PWA).

**Oyna:** `https://abbbabbb05-cmyk.github.io/ruzgarin-izi/`
Yerelde denemek için bu klasörde `python3 -m http.server` çalıştırıp `http://localhost:8000` adresini aç.

## Oynanış
- Ekranda bir yol çiz; gemi bu rüzgâr yolunu izler. Çizerken zaman yavaşlar.
- Tüm ışık tohumlarını topla, ardından parlayan limana ulaş.
- Kayalara ve tehlikelere çarpmak enerji kaybettirir. Enerji biterse sefer biter.
- ⭐ bitir · ⭐⭐ en az 25 enerji · ⭐⭐⭐ çarpışmasız ve en az 40 enerji.

## İçerik
| Dünya | Tehlike | Karşı element |
|---|---|---|
| 1 Yeşil Vadi | Kayalar | 💨 Esinti (verimli) |
| 2 Kayıp Çöl | Kum girdapları (yavaşlatır, enerji emer) | 🌀 Hortum |
| 3 Buz Krallığı | Devriye gezen buz ruhları | ❄️ Buz (dondurur) |
| 4 Ateş Diyarı | Dikenli sarmaşık duvarları | 🔥 Ateş (yakar) |
| 5 Gizemli Orman | Kovalayan hayaletler | 🌱 Yaşam (kalkan) / ❄️ Buz |
| 6 Sonsuz Okyanus | Rüzgâr akıntıları | ⚡ Fırtına |
| 7 Fırtına Ülkesi | Yıldırım bulutları + akıntılar | ⚡ Fırtına |
| 8 Gökyüzü Tapınağı | Hepsi karışık | Doğru anda element değiştir |

- **240 bölüm:** her dünyada 25 ana bölüm, 4 gizli bölüm (sisli, yıldız şartıyla açılır) ve 1 muhafız (5 tohum, şok dalgaları).
- Bölümler sabit tohumla üretilir ve her biri ızgara üzerinde yol bulma ile **çözülebilir olduğu doğrulanır**; enerji bütçesi en kısa rotaya göre hesaplanır.
- **Kasaba:** 10 bina, her birinin gerçek etkisi var (altın, enerji, hasar, günlük kristal/altın üretimi, liman ve toplama alanı, hız…).
- **Kahraman:** 20 seviyeli asa, 6 yelken görünümü, 9 başarım, seyir defteri.
- **Etkinlikler:** günlük / 3 günlük / haftalık festival, 7 günlük hediye serisi.
- **Pazar:** yalnızca oyun içi para; gerçek para ve reklam yok.
- İpucu sistemi (en iyi rotayı gösterir), öğretici, duraklatma, ses/müzik/titreşim ayarları.
- Tüm görseller ve sesler kodla üretilir; harici dosya veya lisans gerektirmez.

## Dosyalar
- `js/core.js` – sabitler, kayıt (v1 prototip kaydını otomatik aktarır), ilerleme, ekonomi
- `js/level.js` – bölüm üretimi, çözülebilirlik doğrulaması, yol bulma
- `js/art.js` – tüm çizimler
- `js/play.js` – oyun döngüsü, fizik, tehlikeler, yıldızlar
- `js/ui.js` – ekranlar ve pencereler
- `js/audio.js` – Web Audio efektleri ve üretken müzik
- `sw.js`, `manifest.webmanifest`, ikonlar – çevrimdışı/PWA
- `gizlilik.html` – gizlilik politikası (veri toplanmaz)
