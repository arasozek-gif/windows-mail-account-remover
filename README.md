<div align="center">

# VERIDEO Hesap Temizleyici

**Bir Windows bilgisayarda kalan Gmail ve Microsoft hesap izlerini bulan, yalnızca sizin seçip onayladıklarınızı silen ücretsiz, açık kaynak araç.**

[English](README.en.md) · Sürüm 2.1.1 · Windows 10 / 11 · MIT lisansı

</div>

---

> [!WARNING]
> **Bu program kalıcı silme yapar.** Silinen tarayıcı profilleri, kayıtlı şifre satırları ve kimlik kayıtları Windows'un Geri Dönüşüm Kutusu'na gitmez.
> Geri almak istiyorsanız silmeden önce **"Silmeden önce yedek al"** seçeneğini işaretleyin.
> Program henüz **erken sürümdür**: kendi testleri ve örnek verilerle denenmiştir, çok sayıda gerçek bilgisayarda kullanılmamıştır. İlk kullanımdan önce önemli verilerinizi yedekleyin.

---

## Ne işe yarar

Ortak kullanılan, devredilen ya da başka birine verilecek bir bilgisayarda, eski kullanıcıların Gmail hesapları tarayıcılarda ve Windows'ta oturum açık ya da kayıtlı kalabilir. Bu izleri tek tek bulmak zordur.

Hesap Temizleyici bilgisayarı tarar, bulduğu izleri hesap adresine göre listeler. Hangilerinin silineceğine siz karar verirsiniz.

![Hesap Temizleyici](docs/ekran.png)

<sub>Ekran görüntüsü örnek verilerle hazırlanmıştır.</sub>

---

## Neleri bulur ve neyi siler

| Bulgu | Nerede | Silinince ne olur |
|---|---|---|
| **Tarayıcıda oturum açık hesap** | Chrome, Edge, Brave, Vivaldi, Yandex, Opera profilleri | O tarayıcı profilinin **tamamı** silinir (yer imleri, geçmiş, eklentiler dahil). |
| **Kayıtlı şifreler** | Tarayıcının şifre deposunda kullanıcı adı Gmail olan satırlar | Yalnızca o satırlar silinir; diğer siteler kalır. |
| **Otomatik doldurma ve adres kartları** | Tarayıcının hatırladığı Gmail adresleri | Yalnızca o adresin kayıtları silinir. |
| **Firefox: Google çerezleri ve girişleri** | Firefox profillerindeki Google çerezleri ve kayıtlı Google girişleri | Google oturumu kapanır, kayıtlı Google girişleri silinir. |
| **Windows kimlik bilgileri** | Windows Kimlik Bilgileri Yöneticisi'ndeki hesap kayıtları | O kimlik kaydı silinir. |

Program bilgisayardaki **bütün Windows kullanıcılarını** tarar. Bu yüzden yönetici izniyle çalışır.

---

## Güvenlik ilkeleri

- **Şifreleri okumaz.** Yalnızca hangi satırın hangi hesaba ait olduğuna bakar; şifre değerlerine dokunmaz.
- **Siz onaylamadan hiçbir şey silinmez.** Kayıtları işaretler, silmeden önce bir onay penceresinde ne silineceğini görürsünüz.
- **Hesabınıza zarar vermemek için kilitli satırlar:** tarayıcı hesapla eşitleniyorsa, eşitlenen şifre ve otomatik doldurma satırları **silinemez** olarak gri gösterilir. Bunlar silinirse kayıtların hesaptan da silinmesi ya da geri gelmesi mümkündür. Bu durumda program, o tarayıcının "oturum açık profil" satırının silinmesini önerir. Firefox Sync açıksa da kayıtlı girişlere dokunulmaz.
- **Silmeden önce tarayıcılar kapatılır:** ilgili tarayıcı açıksa program önce kapatmasını ister, kapanmazsa sonlandırır. Yalnızca bu Windows oturumundaki tarayıcılar kapatılır. Kaydedilmemiş sekme içerikleri kaybolabilir.
- **Yedek:** "Silmeden önce yedek al" seçiliyse her dosya silinmeden önce `Belgeler\VERIDEO Hesap Temizleyici Yedek` klasörüne kopyalanır. Yedek alınamazsa o kayıt silinmez.
- **İnternet bağlantısı kullanmaz;** hiçbir yere veri göndermez.

---

## Geri alma

Program bir "geri al" düğmesi sunmaz. Silinen bir şeyi geri getirmenin tek yolu, silmeden önce alınan yedektir: yedek klasöründeki dosyalar, tarayıcı kapalıyken eski yerlerine elle kopyalanabilir. Yedek almadıysanız silme geri alınamaz.

Hesabın kendisi (Gmail hesabı, Microsoft hesabı) **silinmez**; yalnızca bu bilgisayardaki izleri temizlenir.

---

## Kurulum ve kullanım

1. Kurulum dosyasını indirip çalıştırın: ⬇ [VERIDEO-Hesap-Temizleyici-Kurulum-2.1.1.exe](https://github.com/arasozek-gif/windows-mail-account-remover/releases/download/v2.1.1/VERIDEO-Hesap-Temizleyici-Kurulum-2.1.1.exe) (tüm sürümler: [Releases](../../releases)). Program `Program Files\VERIDEO\Hesap Temizleyici` klasörüne kurulur.
2. Programı açın; yönetici izni ister. Açılışta tarama kendiliğinden yapılır.
3. Üstteki **Adres** listesinden bir hesap seçin ya da bütün kayıtları görün.
4. Silmek istediğiniz satırları işaretleyin. İsterseniz **Silmeden önce yedek al** seçeneğini açın.
5. **Seçilenleri sil** düğmesine basın ve onay penceresini okuyup onaylayın.
6. Her kaydın sonucu günlükte yazar.

**Gereksinimler:** Windows 10 ya da 11 ve .NET Framework 4.8 (Windows 10 ve 11'de hazır gelir). Yönetici izni.

**Kaldırma:** Windows'un "Uygulamalar" bölümünden.

---

## Kaynaktan derleme

Visual Studio gerekmez; Windows'taki .NET Framework derleyicisi kullanılır.

```
powershell -ExecutionPolicy Bypass -File build.ps1
bin\HesapTemizleyici-test.exe /oztest
```

- `build.ps1` üç dosya üretir: program, tek dosyalık kurulum programı ve yönetici istemeyen konsollu deneme sürümü.
- `/oztest` programın kendi testlerini çalıştırır (geçici örnek veritabanlarında silme dahil; gerçek tarayıcı verilerine dokunmaz, bilgisayarı yalnız okuyarak tarar).
- `/liste` pencere açmadan tarar ve bulduklarını yazar; hiçbir şey silmez.
- `tools/EkranOrnegi.cs` README ekran görüntüsünü uydurma verilerle çizer.

---

## Lisans

Kaynak kod [MIT lisansı](LICENSE) ile sunulur. "VERIDEO" adı ve logosu bu lisansın kapsamında değildir; programın değiştirilmiş sürümleri bu ad ve logoyla dağıtılmamalıdır.

Program "olduğu gibi" sunulur. Silinen verilerden doğabilecek kayıplardan geliştirici sorumlu tutulamaz.

---

<sub>Gmail, Google, Chrome, Microsoft, Edge, Windows, Firefox, Brave, Vivaldi, Yandex ve Opera, sahiplerinin ticari markalarıdır. Bu proje bu şirketlerden hiçbiriyle bağlantılı değildir ve onlar tarafından onaylanmamıştır.</sub>
