# Duru Saat

Duru Saat, ders çalışırken başka bir cihaza bakmadan saati görmen için tasarlanmış sade bir Windows ekran koruyucusu. Siyah ekranda bir flip saat gösterir. Saniyeyi ve tarihi istersen açabilirsin.

## İndir ve kur

[Güncel Windows x64 sürümünü indir](https://github.com/umt9/duru-saat/releases/latest)

1. **Duru-Saat-Kurulum-x64.exe** dosyasını çalıştır.
2. Başlat menüsünden **Duru Saat Ayarları**’nı aç.
3. **Etkinleştir**’e bas. Bekleme süresini panelden değiştirebilirsin.

Kurulum mevcut Windows kullanıcı hesabına yapılır. Kaldırmak için **Ayarlar → Uygulamalar → Yüklü uygulamalar → Duru Saat** yolunu kullan.

Elle kurulum için aynı sürüm sayfasındaki **Duru-Saat-Windows-x64.zip** dosyasını seç. ZIP’in tamamını tek bir klasöre çıkar, **Duru Saat Ayarlari.exe**’yi aç ve **Etkinleştir**’e bas. Otomatik açılma etkinse klasörü taşımadan veya silmeden önce panelden devre dışı bırak.

## Ekran görüntüleri

![Siyah ekrandaki flip saat](docs/images/duru-saat-ekran-koruyucu.png)

![Duru Saat ayar paneli](docs/images/duru-saat-ayarlar.png)

## Windows paketini derle

Windows x64, .NET 10 SDK ve Inno Setup 6.7 gerekir. Depo kökünde PowerShell’den çalıştır:

```powershell
.\installer\build-windows.ps1 -CompilerPath 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'
```

Kurulum dosyası ve elle kurulum ZIP’i `artifacts` klasörüne yazılır.

## Kaynak ve lisans

Duru Saat, Festin Biju’nun [MIT lisanslı Flipqlo](https://github.com/FestinBiju/Flipqlo/tree/578f616edba0933704639e17e214085926eddb11) projesinin Windows sürümünden uyarlanmıştır. Özgün telif bildirimi ve izin metni [LICENSE](LICENSE) dosyasındadır. Dağıtım paketlerinde .NET çalışma zamanının lisans ve üçüncü taraf bildirimleri de bulunur.
