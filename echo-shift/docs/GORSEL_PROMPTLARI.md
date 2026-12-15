# ECHO SHIFT — ChatGPT Görsel Komutları

Oyun şu an görselleri **kodla kendisi çiziyor**; hiçbir görsel olmadan da tam çalışır.
Aşağıdaki görselleri ChatGPT'den alıp doğru isimle koyduğunda otomatik olarak onların
yerine geçer. İstediğin kadarını, istediğin sırayla ekleyebilirsin.

## Nasıl kullanılır

1. ChatGPT'de **önce "STİL KİLİDİ" mesajını** gönder, sonra görselleri **tek tek** iste.
2. Her görseli **şeffaf arka planlı PNG** indir (ChatGPT'ye "transparent background PNG" dediğinden emin ol).
3. Dosyayı tablodaki **tam isimle** kaydet ve Unity'de şu klasöre at:
   `Assets/Resources/EchoShift/Sprites/`
4. Unity'de görsele tıkla → Inspector → **Texture Type: Sprite (2D and UI)** → **Max Size: 512** → Apply.
5. Play'e bas. Bitti. Kod boyutu kendisi ayarlar.

> **Çift isimli nesnelerde ikisi de olmalı:** `tree_alive` + `tree_dead` birlikte yoksa kod
> prosedürel çizimi kullanmaya devam eder (yarım görsel hatası olmaz).

---

## 0) STİL KİLİDİ (ilk mesaj, bir kez)

```
You are the art director for my original mobile puzzle game "ECHO SHIFT".
Lock this style for every image I ask for in this chat:

- Style: clean 2D vector game art, soft rounded shapes, thick smooth silhouettes,
  subtle inner gradient shading, a soft rim light, no outlines thicker than 3 px,
  no texture noise, no text, no watermark, no logos.
- View: straight top-down / slight 3/4 "toy diorama" look, centered subject, square canvas,
  subject fills ~85% of the canvas, TRANSPARENT background PNG, no shadow outside the subject.
- World: "the Clock Garden" — a magical night garden where time is a glowing liquid.
- Palette: deep navy #0E1330, indigo #232B5C, time-energy cyan #7CF6FF,
  warm sand #FFE6B0, gold #FFC93C, leaf green #5BE38A, petal pink #FF8AD8,
  rust #9A5634, dead brown #7A6248.
- Mood: cute, calm, premium, readable at 64x64 px on a phone.
- Everything must be 100% original. Do not imitate any existing game, character or brand.

Reply only "Style locked." and wait for my requests.
```

---

## 1) Ana karakter ve yankılar

| Dosya adı | Boyut | Komut |
|---|---|---|
| `tik.png` | 1024×1024 | `Draw "Tik", the hero: a small round sand-colored (#FFE6B0) time spirit, perfectly round body like a soft mochi, two big glossy dark-indigo eyes, tiny rosy cheeks, a single thin golden clock hand on its belly pointing up, a tiny floating sand-grain sparkle above its head. Front view, cheerful neutral expression, transparent background.` |
| `tik_echo.png` | 1024×1024 | `Same character "Tik" as before, identical shape and pose, but drawn as a semi-transparent ghostly echo: body in plain light grey/white (#EDEDED) so it can be tinted in-game, soft inner glow, faint motion-ripple rings around the edge, eyes still visible. Transparent background.` |

> İpucu: `tik_echo` mutlaka **beyaz/gri** olmalı; oyun her yankıyı kendi rengine boyar.

## 2) Zaman nesneleri (canlı / ölü çiftleri)

| Dosya adı | Komut |
|---|---|
| `tree_alive.png` | `A small magical round tree for a top-down puzzle tile: fluffy layered leaf-green (#5BE38A) canopy with tiny cyan glowing dots like stored time, short brown trunk. Healthy, lush, cute. Transparent background.` |
| `tree_dead.png` | `The SAME tree after its time was stolen: a dry withered stump, cracked bark, a few dead brown (#7A6248) leaves on the ground, no glow, slightly tilted. Same size and position as the healthy tree. Transparent background.` |
| `flower_alive.png` | `A "time flower" in a small dark-indigo stone pot: five glowing pink (#FF8AD8) petals around a golden (#FFC93C) center that looks like a tiny clock face, faint cyan sparkles. Transparent background.` |
| `flower_dead.png` | `The SAME time flower after its time was stolen: wilted grey-mauve petals hanging down, dull center, cracked pot. Same size and position. Transparent background.` |
| `bridge_alive.png` | `A short wooden rope bridge segment seen from directly above, three warm wooden planks running horizontally, cream ropes on the left and right edges, tiny cyan glowing nails. Square tile, fills the canvas edge to edge. Transparent background.` |
| `bridge_dead.png` | `The SAME bridge segment collapsed: only broken plank ends and loose frayed rope at the edges, a faint dashed ghost outline of where the planks used to be (so the player knows it can be repaired). Transparent background.` |
| `machine_alive.png` | `A small clockwork time machine seen from above: indigo metal base, a big silver gear on top, a glowing teal (#3FE0C5) light in the middle, tiny pipes. Working and polished. Transparent background.` |
| `machine_dead.png` | `The SAME machine broken: rusty (#9A5634) gear, dark cracked light, a small puff of grey smoke, dents. Same size and position. Transparent background.` |

## 3) Zemin ve dünya

| Dosya adı | Komut |
|---|---|
| `floor.png` | `A single seamless square floor tile for a night garden: dark indigo (#232B5C) soft stone with very subtle lighter edge bevel and 2–3 tiny faint cyan specks. Fills the entire square, no transparency at the edges, rounded corners 12%.` |
| `wall.png` | `A single square wall block for the same garden seen from above: very dark navy (#0B0E26) hedge-stone block with a slightly lighter top face and soft bevel. Fills the entire square.` |
| `portal.png` | `A swirling exit portal seen from above: a ring of golden clock numerals-like dots (no real numbers) around a spiraling cyan time vortex, bright white core. Round, transparent background.` |
| `golden.png` | `A collectible "Golden Second": a small shiny gold coin-like star with a tiny clock hand engraved, sparkling. Transparent background.` |

## 4) Mağaza ve ikon (oyun içinde kullanılmaz, mağaza için)

| Dosya | Boyut | Komut |
|---|---|---|
| Uygulama ikonu | 1024×1024, **şeffaflık YOK** | `App icon for "ECHO SHIFT": Tik (the round sand-colored time spirit) in the center, with three translucent colored echoes of itself (pink, blue, lime) trailing behind it in a curved line, a glowing cyan clock ring behind them, deep navy gradient background filling the whole square. Bold, readable at small size, no text.` |
| Play öne çıkan görsel | 1024×500 | `Wide banner for the mobile game "ECHO SHIFT": the Clock Garden at night, Tik walking across a wooden bridge while two translucent echoes of itself stand on glowing pressure plates, a withering tree releasing cyan time particles flowing to Tik, an exit portal glowing on the right. Leave the left third calmer for a title. No text.` |
| Ekran görüntüsü arka planı | 1290×2796 | `Vertical poster background for an app store screenshot: deep navy to indigo gradient with soft floating cyan time particles and faint clock-gear silhouettes. Leave the middle 70% empty for a gameplay screenshot. No text.` |

**Ekran görüntüsü sırası (4.3 için önemli):**
1. Paradoks anı (kırmızı) — başlık: *"Geçmişini bozma."*
2. Ağaçtan zaman çalma (turkuaz akış) — *"Her şeyden zaman çal."*
3. 3 yankı aynı anda — *"Çaldığın her saniye, yeni bir sen."*
4. Ritim köprüsünü dondurma — *"Zamanı dondur."*
5. Yıldızlı bölüm sonu — *"30 saniyelik beyin yakan bulmacalar."*

## 5) Görseller gelince kontrol listesi

- [ ] Arka plan gerçekten şeffaf mı? (Unity'de damalı görünmeli)
- [ ] `*_alive` ve `*_dead` aynı boyutta ve aynı yerde mi? (geçiş animasyonu kaymasın)
- [ ] 64×64 piksele küçültünce hâlâ okunuyor mu?
- [ ] Renkler paletle uyumlu mu? Değilse ChatGPT'ye: *"Use exactly these hex colors: ..."*
