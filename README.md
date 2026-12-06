# Duru Saat

Duru Saat, ders çalışırken saati uzaktan görebilmen için tasarlanmış sade bir flip saat. Windows’ta ekran koruyucu, Android’de ise yatay kullanıma uygun bir masa saati olarak çalışır. Siyah zeminde saat ve dakika görünür. Saniyeyi ve tarihi istersen açabilirsin.

## Windows · İndir ve kur

[Güncel Windows x64 sürümünü indir](https://github.com/umt9/duru-saat/releases/latest)

1. **Duru-Saat-Kurulum-x64.exe** dosyasını çalıştır.
2. Başlat menüsünden **Duru Saat Ayarları**’nı aç.
3. **Etkinleştir**’e bas. Bekleme süresini panelden değiştirebilirsin.

Kurulum mevcut Windows kullanıcı hesabına yapılır. Kaldırmak için **Ayarlar → Uygulamalar → Yüklü uygulamalar → Duru Saat** yolunu kullan.

Elle kurulum için aynı sürüm sayfasındaki **Duru-Saat-Windows-x64.zip** dosyasını seç. ZIP’in tamamını tek bir klasöre çıkar, **Duru Saat Ayarlari.exe**’yi aç ve **Etkinleştir**’e bas. Otomatik açılma etkinse klasörü taşımadan veya silmeden önce panelden devre dışı bırak.

## Android · Deneme APK’sı

[Duru Saat Android APK’sını indir](https://github.com/umt9/duru-saat/releases/download/android-v1.0.0-deneme.1/Duru-Saat-Android-1.0.0-Deneme.apk) · [Android deneme sürümü sayfası](https://github.com/umt9/duru-saat/releases/tag/android-v1.0.0-deneme.1)

Android 8 ve üzeri için hazırlanan ilk deneme paketi. Telefonda APK’yı indirip Android’in kurulum ekranından aç. Uygulamayı açınca **Saati göster**’e basıp telefonu yatay koy. Saat görünürken ekran açık kalır. Saate çift dokunarak ayarlara dönebilirsin.

APK’nın imzası doğrulandı. Redmi Note 11 Pro’da kurulum henüz tamamlanmadı.

## Windows ekran görüntüleri

![Siyah ekrandaki flip saat](docs/images/duru-saat-ekran-koruyucu.png)

![Duru Saat ayar paneli](docs/images/duru-saat-ayarlar.png)

## Windows paketini derle

Windows x64, .NET 10 SDK ve Inno Setup 6.7 gerekir. Depo kökünde PowerShell’den çalıştır:

```powershell
.\installer\build-windows.ps1 -CompilerPath 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'
```

Kurulum dosyası ve elle kurulum ZIP’i `artifacts` klasörüne yazılır.

## Kaynak ve lisans

Duru Saat, Festin Biju’nun [MIT lisanslı Flipqlo](https://github.com/FestinBiju/Flipqlo/tree/578f616edba0933704639e17e214085926eddb11) projesinden uyarlanmıştır. Özgün telif bildirimi ve izin metni [LICENSE](LICENSE) dosyasındadır. Windows dağıtım paketlerinde .NET çalışma zamanının lisans ve üçüncü taraf bildirimleri de bulunur.
