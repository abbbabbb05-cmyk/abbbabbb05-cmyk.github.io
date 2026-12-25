# Sohbet Arşivi

Kendi telefonundaki WhatsApp mesajlarını ve arama kayıtlarını telefonda saklayan küçük Android uygulaması (Android 8 ve üzeri).

- **Gelen mesajlar:** bildirim düştüğü anda kaydedilir; WhatsApp'tan silinse de kalır, silinen işaretlenir.
- **Aramalar:** kişi, saat, süre, cevapsız bilgisi. Ses kaydı yapılmaz.
- **Senin yazdıkların ve eski sohbetler:** WhatsApp'ta *Sohbeti dışa aktar* → *Sohbet Arşivi'ne kaydet*. Aynı sohbet tekrar aktarılınca yalnızca yeni mesajlar eklenir.
- **Gizlilik:** internet izni yoktur, açılışta telefonun ekran kilidi sorulur.

## Sınırlar

- Bildirimi gelmeyen mesaj otomatik kaydedilemez (sessize alınmış sohbet, o an açık olan sohbet, bildirimde önizleme kapalıysa).
- Fotoğraf, video ve ses dosyaları saklanmaz; yalnızca bildirimde görünen yazı saklanır.
- Uygulama kaldırılırsa arşiv de silinir.

## Sürümler

İki sürüm vardır (Gradle *product flavor*):

- **tam** — bildirim erişimiyle gelen mesajları ve aramaları otomatik kaydeder.
- **gizli** — "Notlar" adıyla ve ayrı simgeyle görünür, bildirim/internet izni istemez (Play Protect engeline takılmaz); yalnızca WhatsApp'ın *Sohbeti dışa aktar* dosyasını alır, silinenleri işaretler.

## Derleme

```
gradle assembleTamRelease assembleGizliRelease testTamReleaseUnitTest testGizliReleaseUnitTest
```

Sürüm imzası için bu klasöre `imza.properties` (`dosya`, `parola`, `ad`) ve anahtar dosyası konur; ikisi de depoya girmez. Güncellemelerin eskisinin üzerine kurulabilmesi için hep aynı anahtar kullanılmalıdır.
