# Duru Saat

Duru Saat, ders çalışırken saati uzaktan görebilmen için tasarlanmış sade bir flip saat. Windows’ta ekran koruyucu, Android’de ise yatay kullanıma uygun bir masa saati olarak çalışır. Siyah zeminde saat ve dakika görünür. Saniyeyi ve tarihi istersen açabilirsin.

## Windows v1.3.0 · İndir ve kur

[**Windows x64 kurulum dosyasını indir**](https://github.com/umt9/duru-saat/releases/download/v1.3.0/Duru-Saat-Kurulum-x64.exe) · [Taşınabilir ZIP](https://github.com/umt9/duru-saat/releases/download/v1.3.0/Duru-Saat-Windows-x64.zip) · [Sürüm notları](https://github.com/umt9/duru-saat/releases/tag/v1.3.0)

1. Ayarlar paneli açıksa kapat ve **Duru-Saat-Kurulum-x64.exe** dosyasını çalıştır.
2. Başlat menüsünden **Duru Saat Ayarları**’nı aç.
3. Bekleme süresini ve görünümü seç. Duru Saat devre dışıysa **Etkinleştir**, zaten etkinse **Uygula** düğmesine bas.

Kurulum yalnızca mevcut Windows kullanıcı hesabına yapılır. Kaldırmak için **Ayarlar → Uygulamalar → Yüklü uygulamalar → Duru Saat** yolunu kullan.

**Taşınabilir kullanım** için ZIP’in tamamını kalıcı bir klasöre çıkar ve **Duru Saat Ayarlari.exe**’yi aç. Klasörü taşımadan veya silmeden önce otomatik açılmayı devre dışı bırak. Kurulum dosyası ve ZIP aynı uygulamayı içerir.

## Ekran, kısayol ve gece görünümü

- **Saat → Ekran** alanından **Tüm ekranlar** veya **Yalnızca ana ekran** seç. İkinci seçenekte elle başlatılan saat diğer ekranları kullanıma açık bırakır. Otomatik ekran koruyucu diğer ekranları siyah gösterir.
- **Tam ekran kısayolu** başlangıçta kapalıdır. Ctrl + Shift veya Ctrl + Alt ile F1–F11 arasından bir tuş seçip **Uygula** düğmesine bas. Panel açık veya küçültülmüşken kısayol seçili sekmeyi tam ekrana taşır. Tekrar basınca panele dönersin. Paneli kapatmak kısayolu serbest bırakır.
- **Görünüm → Gece** rakamları, ayraçları ve tarihi loş gösterir. İsteğe bağlı OLED kaydırması tam ekranda beş dakikada bir devreye girer. Bu sürüm [v1.2.0 denemesindeki zamanlama değişikliklerini](docs/v1.2.0-testler.md) de içerir.

[Windows test sonuçları](docs/v1.3.0-test-sonuclari.txt)

## Ders çalışırken

- **Zamanlayıcı** sekmesinde 25, 45 veya 60 dakika seç. **Özel süre** ile 1–1440 dakika girebilirsin. Geri sayım sıfırda durur. Ses varsayılan olarak kapalıdır. Açarsan süre dolduğunda bir kez Windows uyarı sesi çalar.
- **Kronometre** geçen süreyi ölçer. Bir saatten itibaren saat hanesi de görünür. Üst sınır 99 saat 59 dakika 59 saniyedir.
- **Başlat** ile tam ekrana geç. **Boşluk** ölçümü duraklatır veya sürdürür. **Esc** ile panele döndüğünde sayaç çalışmaya devam eder. Sekme değiştirirsen ölçüm duraklar. **Sıfırla** onay ister. Paneli kapattığında ölçüm sona erer.
- **Ders modu** tam ekranda ekranı 30, 60 veya 90 dakika ya da çıkana kadar açık tutar. Bu süre sayaçtan bağımsızdır. Tam ekrandan çıkınca ekranı açık tutma isteği sona erer.
- **Saat** sekmesinden boyutu değiştirip **Şimdi başlat** ile saati açabilirsin. Otomatik ekran koruyucu yalnızca saati gösterir.

![25 dakikalık zamanlayıcı](docs/images/duru-saat-zamanlayici.png)

[Windows test sonuçları](docs/v1.1.0-test-sonuclari.txt)

## v1.0.1 ile neler değişti?

- **Etkinleştir** paneldeki görünüm ve süreyi birlikte kaydeder. **Uygula**, Duru Saat devre dışıyken yalnızca Duru Saat tercihlerini günceller.
- Yeni süre 1–1440 tam dakika olmalıdır. Windows’tan gelen 90 saniye gibi değerler, yalnızca saat görünümü değiştiğinde olduğu gibi kalır.
- İlk açılışta varsa önceki Flipqlo tercihleri Duru Saat’e kopyalanır. Eski kayıt korunur.
- Duru Saat etkinleştirilirken önceki seçim ve süre saklanır. Devre dışı bırakma ve kaldırma işlemleri sonradan değiştirdiğin Windows ayarlarını korur. v1.0.0’dan zaten etkin olarak geçildiğinde eski ekran koruyucu bilinmiyorsa yeni bir seçim yapılmaz.
- Fare tekerleği tam ekran saatten çıkar. Windows'un küçük önizlemesini kapatmaz.

[Test sonuçları ve SHA-256 değerleri](docs/v1.0.1-testler.md)

## Android v1.3.0 · Deneme APK’sı

[**Android APK’sını indir**](https://github.com/umt9/duru-saat/releases/download/android-v1.3.0-deneme.1/Duru-Saat-Android-v1.3.0-Deneme.apk) · [Sürüm notları](https://github.com/umt9/duru-saat/releases/tag/android-v1.3.0-deneme.1) · [Kaynak kodu ve kullanım](android-src/README.md)

Android 8 ve üzeri için saat, zamanlayıcı ve kronometre. Sayaç çalışırken tek dokunuşla duraklatabilir veya sürdürebilir, çift dokunuşla panele dönebilirsin. Gece görünümü, ders modu, OLED kaydırması, desteklenen harici ekranlar ve kısayollar da bu sürümde.

APK önceki Android denemesiyle aynı sertifikayı kullanıyor. [15 JVM testi](android-src/tests/results.txt) geçti. Fiziksel cihaz ve emülatör testleri henüz yapılmadı.

## Windows ekran görüntüleri

![Siyah ekrandaki flip saat](docs/images/duru-saat-ekran-koruyucu.png)

![Duru Saat ayar paneli](docs/images/duru-saat-ayarlar.png)

## Windows paketini derle

Windows x64, .NET 10 SDK ve Inno Setup 6.7 gerekir. Depo kökünde PowerShell’den çalıştır:

```powershell
.\installer\build-windows.ps1 -CompilerPath 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'
```

Kurulum dosyası ve elle kurulum ZIP’i `artifacts` klasörüne yazılır.

### Yerel testler

Windows ve .NET 10 SDK ile depo kökünden `dotnet run --project tests/DuruSaat.Tests.csproj -c Release` komutunu çalıştır. Testler gerçek WPF panelini kullanır. Windows ekran koruyucu işlemleri test içinde taklit edilir. İsteğe bağlı `-- --registry --render panel.png` parametreleri, iki rastgele geçici kayıt defteri anahtarında aktarımı sınar ve örnek panel görüntüsü oluşturur. Testler kişisel ekran koruyucu ayarlarını değiştirmez.

## Kaynak ve lisans

Duru Saat, Festin Biju’nun [MIT lisanslı Flipqlo](https://github.com/FestinBiju/Flipqlo/tree/578f616edba0933704639e17e214085926eddb11) projesinden uyarlanmıştır. Özgün telif bildirimi ve izin metni [LICENSE](LICENSE) dosyasındadır. Windows dağıtım paketlerinde .NET çalışma zamanının lisans ve üçüncü taraf bildirimleri de bulunur.
