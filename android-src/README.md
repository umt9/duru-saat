# Duru Saat · Android v1.3.0 deneme

Android 8 ve üzeri için Kotlin uygulaması. Paket kimliği `com.umt9.durusaat`, sürüm kodu 2. Bu deneme APK’sı önceki [Android v1.0.0 paketinin](https://github.com/umt9/duru-saat/releases/tag/android-v1.0.0-deneme.1) sertifikasıyla imzalandı. Eski sürüm kuruluysa doğrudan güncellemeyi dene. Uygulamayı kaldırırsan yerel tercihler silinebilir.

## Kullanım

- **Saat** sekmesinde saniyeleri, tarihi ve üç tarih biçiminden birini seç. **Saati göster** tam ekranı açar.
- **Zamanlayıcı** sekmesinde 25, 45 veya 60 dakika seç ya da **Özel** ile 1–1440 dakika gir. Başlatmadan önce istersen bitiş sesini aç. Yeni bir süre seçmek için önce önceki ölçümü sıfırla.
- **Kronometre** geçen süreyi gösterir. Bir saatten itibaren saat hanesi eklenir. Üst sınır 99 saat 59 dakika 59 saniyedir.
- Tam ekranda tek dokunuş sayacı duraklatır veya sürdürür. Çift dokunuş panele döner. Panelde ölçüm sürer. Başka sekmeye geçince önceki ölçüm duraklar. Sıfırlama onay ister.
- **Gece modu** rakamları ve tarihi loş gösterir. Parlaklık ayarı yalnızca uygulamanın tam ekran penceresine uygulanır. Üç boyut vardır. İsteğe bağlı OLED kaydırması tam ekranda beş dakikada bir görüntüyü merkezden en fazla iki piksel kaydırır.
- **Ders modu** tam ekranda cihazın ekranını 30, 60 veya 90 dakika ya da süresiz açık tutabilir. Başlangıçta eski sürüm gibi süresizdir. Süre dolunca normal ekran kapanma davranışı geri gelir. Ölçüm bundan bağımsızdır.
- Telefonun ana ekranında uygulama simgesine uzun basarak saat, zamanlayıcı veya kronometreyi doğrudan açabilirsin. Kısayol desteği başlatıcıya bağlıdır. Seçilen ölçüm zaten duraklatılmışsa duraklatılmış kalır.
- Harici klavye için Ctrl + Shift veya Ctrl + Alt ile F1–F11 arasında bir tuş seç. Kısayol Duru Saat odaktayken geçerlidir. Boşluk sayacı duraklatır veya sürdürür. Esc tam ekrandan çıkar.
- **Tüm ekranlar** Android’in bağımsız sunum ekranı olarak sunduğu ekranları kullanır. **Yalnızca cihaz** seçilirse uygulama elle başlatıldığında bu ekranlara pencere açmaz. Salt görüntü yansıtma cihaz tarafından yönetilir.
- Cihaz destekliyorsa Android’in ekran koruyucu ayarlarında **Duru Saat** seçilebilir. Otomatik koruyucu her zaman normal saati gösterir. Yalnızca cihaz seçiliyken bağımsız ekranda siyah görüntü kullanır. Ne zaman başlayacağını Android belirler.

## Sınırlar ve kontroller

Bitiş sesi varsayılan olarak kapalıdır. Açıldığında bildirim ses düzeyi ve telefonun sessiz modu geçerlidir. Arka planda Android’in alarmı gecikebilir. Çok geç gelen bir alarmda uygulama sesi atlar. Telefonun yeniden başlatılması ölçümü temizler. Özel kesin alarm izni veya arka plan servisi gerekmez.

[15 JVM testi](tests/results.txt) süre hesabı, duraklama, yeniden yükleme, bitiş, saat geçişleri, güç süreleri, OLED sınırları ve kısayol seçeneklerini kapsar. APK imzası, eski imzayla eşleşmesi, manifest ve ZIP hizalaması denetlendi. Fiziksel cihaz veya emülatör testi yapılmadı.

Telefonda ilk denemede bir dakikalık sayaç başlat. Tek dokunuşla duraklat, ekranı çevir ve sürenin korunduğunu kontrol et. Ardından sürdür ve çift dokunarak panele dön. Sıfırda sayacın durduğunu ve ses açıksa bir kez duyulduğunu kontrol et. Cihaz destekliyorsa ikinci ekran bağlantısını çıkarıp yeniden bağla ve ekran koruyucuyu sistem önizlemesinde dene.

## Derleme

JDK 17, Android SDK 35 ve Windows’ta Gradle sarmalayıcısı ile bu klasörde çalıştır.

```powershell
.\gradlew.bat :app:assembleDebug
```

Çıktı `app/build/outputs/apk/debug/app-debug.apk` yolundadır. İmzalama anahtarı kaynak arşivine dahil edilmez. Farklı bir anahtarla üretilen APK mevcut kurulumun üzerine yüklenemez.

Süre testleri için Kotlin derleyicisiyle bu klasörde çalıştır.

```powershell
$src = 'app/src/main/java/com/flipqlo/screensaver'
kotlinc "$src/Measurement.kt" "$src/ClockEngine.kt" tests/StudyChecks.kt -include-runtime -d study-checks.jar
java -jar study-checks.jar
```

Özgün Flipqlo lisansı [LICENSE](LICENSE) dosyasındadır.
