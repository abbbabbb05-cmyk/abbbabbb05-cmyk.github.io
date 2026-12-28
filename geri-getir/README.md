# Geri Getir

Android telefonda silinen fotoğraf ve videoları arayıp galeriye geri koyan uygulama. Android 7 ve üzeri.
İnternet izni yoktur; bulduğu dosyaları değiştirmez, yalnızca kopyalar.

**Kurulum:** `geri-getir.apk` dosyasını telefona indir, aç, "bilinmeyen kaynak" iznini ver.

## Nerelere bakar?

| Yer | Beklenen kalite |
|---|---|
| Android ve galeri çöp kutuları (`.trashed-*`, `.trashBin`, `LOST.DIR`…) | Aslı, tam kalite |
| Gizli klasörler, `.nomedia` klasörleri (WhatsApp "Sent" gibi), uzantısı bozulmuş dosyalar | Çoğunlukla aslı |
| Önizlemeler ve `.thumbdata` / `imgcache` dosyalarının içine gömülü resimler | Düşük |

## Neyi yapamaz?

- Çöp kutusundan da silinmiş dosyanın aslını getiremez: Android depolamayı şifreler ve boşalan alanı temizler.
- Android 11 ve üzerinde `Android/data` klasörünü göremez. Samsung Galeri'nin çöp kutusu burada olabilir,
  ona Galeri uygulamasından bakılmalı.

## Derleme

```sh
gradle :core:test            # tarama ve kurtarma testleri
GG_KEYSTORE=... GG_KEYSTORE_PASS=... gradle :app:assembleRelease
```

`core/` tarama mantığı (saf Java, testli), `app/` ekranlar.
