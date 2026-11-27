using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Windows.Forms;
using GmailTemizle;

// Yalnızca geliştirme için: README ekran görüntüsünü UYDURMA bulgularla çizer.
// Bilgisayarı taramaz, hiçbir şey silmez; pencereyi örnek verilerle doldurup PNG olarak kaydeder.
// Derleme (build.ps1 ile aynı derleyici):
//   csc /codepage:65001 /target:winexe /main:EkranOrnegi /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll
//       /resource:assets\logo.png,logo.png /resource:assets\verideo.ico,app.ico /out:bin\EkranOrnegi.exe src\*.cs tools\EkranOrnegi.cs
// Kullanım: EkranOrnegi.exe <çıktı.png>
class EkranOrnegi
{
    const string Kullanici = "Kullanici";
    const string Chrome = @"C:\Users\Kullanici\AppData\Local\Google\Chrome\User Data\";
    const string Edge = @"C:\Users\Kullanici\AppData\Local\Microsoft\Edge\User Data\";

    static TaramaSonucu Ornek()
    {
        var ts = new TaramaSonucu();
        ts.Bulgular.Add(new Bulgu { Tur = BulguTuru.TarayiciProfili, Eposta = "ornek.kullanici@gmail.com", Tarayici = "Chrome", WindowsHesabi = Kullanici,
            ProfilAdi = "Ornek [Profile 1]", Konum = Chrome + "Profile 1", SurecAdi = "chrome", Adet = 1,
            Ayrinti = "Bu profil hesapla oturum açmış. Silinince profilin tamamı gider." });
        ts.Bulgular.Add(new Bulgu { Tur = BulguTuru.TarayiciProfili, Eposta = "deneme.hesap@gmail.com", Tarayici = "Edge", WindowsHesabi = Kullanici,
            ProfilAdi = "Profil 2 [Profile 2]", Konum = Edge + "Profile 2", SurecAdi = "msedge", Adet = 1,
            Ayrinti = "Bu profil hesapla oturum açmış. Silinince profilin tamamı gider." });
        ts.Bulgular.Add(new Bulgu { Tur = BulguTuru.ChromiumSifre, Eposta = "ornek.kullanici@gmail.com", Tarayici = "Chrome", WindowsHesabi = Kullanici,
            ProfilAdi = "Kişisel [Default]", Konum = Chrome + @"Default\Login Data", SurecAdi = "chrome", Adet = 4,
            Ayrinti = "4 sitede kullanıcı adı · bu bilgisayardaki şifre deposu" });
        ts.Bulgular.Add(new Bulgu { Tur = BulguTuru.ChromiumSifre, Eposta = "deneme.hesap@gmail.com", Tarayici = "Edge", WindowsHesabi = Kullanici,
            ProfilAdi = "Profil 2 [Profile 2]", Konum = Edge + @"Profile 2\Login Data For Account", SurecAdi = "msedge", Adet = 2,
            Esitleniyor = true, Kilitli = true, Ayrinti = "2 sitede kullanıcı adı · hesaba bağlı şifre deposu · " + Ortak.EsitlemeKilidi });
        ts.Bulgular.Add(new Bulgu { Tur = BulguTuru.ChromiumOtomatik, Eposta = "ornek.kullanici@gmail.com", Tarayici = "Chrome", WindowsHesabi = Kullanici,
            ProfilAdi = "Kişisel [Default]", Konum = Chrome + @"Default\Web Data", SurecAdi = "chrome", Adet = 6,
            Ayrinti = "6 otomatik doldurma kaydı" });
        ts.Bulgular.Add(new Bulgu { Tur = BulguTuru.FirefoxGoogle, Eposta = null, Tarayici = "Firefox", WindowsHesabi = Kullanici,
            ProfilAdi = "default-release", Konum = @"C:\Users\Kullanici\AppData\Roaming\Mozilla\Firefox\Profiles\abcd1234.default-release", SurecAdi = "firefox", Adet = 12,
            Ayrinti = "11 Google çerezi, 1 kayıtlı Google girişi" });
        ts.Bulgular.Add(new Bulgu { Tur = BulguTuru.KimlikBilgisi, Eposta = "ornek.kullanici@gmail.com", Tarayici = "Windows", WindowsHesabi = Kullanici,
            ProfilAdi = "Kimlik Bilgileri Yöneticisi", Konum = "LegacyGeneric:target=MicrosoftAccount:user=ornek.kullanici@gmail.com", Adet = 1, KimlikTur = 1,
            MicrosoftHesabi = true, Ayrinti = "MicrosoftAccount:user=ornek.kullanici@gmail.com · Microsoft hesabı" });
        return ts;
    }

    [STAThread]
    static int Main(string[] args)
    {
        string cikti = args.Length > 0 ? args[0] : "ekran.png";
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var f = new AnaPencere();
        var tip = typeof(AnaPencere);
        // Açılıştaki otomatik tarama çalışmasın: pencereye "tarama sürüyor" dedirtilir, sonuç elle verilir.
        tip.GetField("taraniyor", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(f, true);
        f.StartPosition = FormStartPosition.Manual;
        f.Location = new Point(-4000, 0);
        f.Size = new Size(1280, 900);
        f.Shown += delegate
        {
            tip.GetMethod("TaramaBitti", BindingFlags.Instance | BindingFlags.NonPublic)
               .Invoke(f, new object[] { Ornek(), null, new HashSet<string>() });
            var t = new Timer { Interval = 800 };
            t.Tick += delegate
            {
                t.Stop();
                using (var bmp = new Bitmap(f.Width, f.Height))
                {
                    f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                    bmp.Save(cikti, ImageFormat.Png);
                }
                f.Close();
            };
            t.Start();
        };
        Application.Run(f);
        return 0;
    }
}
