using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GmailTemizle
{
    /// <summary>
    /// Kurulum ve kaldırma; tek dosya (program bu exe'nin içinde "payload.exe" olarak gömülü).
    /// Program Files\VERIDEO\Hesap Temizleyici klasörüne kurar; Başlat menüsünde VERIDEO klasörü, isteğe bağlı
    /// masaüstü kısayolu ve "Uygulamalar" kaydı. Program yönetici izniyle çalıştığı için tüm kullanıcılar için kurulur.
    /// </summary>
    public static class Kurulum
    {
        const string Anahtar = "VERIDEO.HesapTemizleyici";
        const string KaldirmaKaydi = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\" + Anahtar;
        const string KisayolAdi = Urun.Ad + ".lnk";
        const string KaldiriciAdi = Urun.Ad + " Kurulum.exe";

        public static string Klasor
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "VERIDEO", Urun.KisaAd); }
        }
        public static string ProgramExe { get { return Path.Combine(Klasor, Urun.ExeAdi); } }
        static string KaldiriciExe { get { return Path.Combine(Klasor, KaldiriciAdi); } }
        static string BaslatKlasoru { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "VERIDEO"); } }
        static string MasaustuKisayol { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), KisayolAdi); } }

        [STAThread]
        public static int Main(string[] args)
        {
            bool kaldir = args.Any(a => a.Equals("/kaldir", StringComparison.OrdinalIgnoreCase));
            bool sessiz = args.Any(a => a.Equals("/sessiz", StringComparison.OrdinalIgnoreCase));
            if (kaldir && sessiz)
            {
                try { Kaldir(); return 0; }
                catch { return 1; }
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new KurulumFormu(kaldir));
            return 0;
        }

        /// <summary>Kurulu sürüm (yoksa null).</summary>
        public static string KuruluSurum()
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(KaldirmaKaydi))
                    return k == null ? null : k.GetValue("DisplayVersion") as string;
            }
            catch { return null; }
        }

        /// <summary>Program açıksa kapanmasını ister (silme sürüyorsa program kapanmaz ve kurulum durur).</summary>
        static bool ProgramiKapat()
        {
            foreach (var ad in new[] { Urun.SurecAdi, "HesapTemizleyici" })
            {
                var acik = Process.GetProcessesByName(ad);
                if (acik.Length == 0) continue;
                foreach (var p in acik) { try { p.CloseMainWindow(); } catch { } }
                for (int i = 0; i < 40 && Process.GetProcessesByName(ad).Length > 0; i++) Thread.Sleep(200);
                if (Process.GetProcessesByName(ad).Length > 0) return false;
            }
            return true;
        }

        public static void Kur(bool masaustu, Action<string> ilerleme)
        {
            ilerleme("Açık program kapatılıyor…");
            if (!ProgramiKapat())
                throw new InvalidOperationException("Program açık ve kapatılamadı. Programı kapatıp kurulumu yeniden çalıştırın.");
            string hedef = Klasor;
            Directory.CreateDirectory(hedef);

            ilerleme("Program dosyaları kopyalanıyor…");
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.exe"))
            {
                if (s == null) throw new InvalidOperationException("Kurulum dosyası bozuk: içinde program yok.");
                Yinele(delegate
                {
                    s.Position = 0;
                    using (var f = new FileStream(ProgramExe, FileMode.Create, FileAccess.Write)) s.CopyTo(f);
                });
            }
            string kendisi = Assembly.GetExecutingAssembly().Location;
            if (!string.Equals(Path.GetFullPath(kendisi), Path.GetFullPath(KaldiriciExe), StringComparison.OrdinalIgnoreCase))
                Yinele(delegate { File.Copy(kendisi, KaldiriciExe, true); });

            ilerleme("Kısayollar oluşturuluyor…");
            Directory.CreateDirectory(BaslatKlasoru);
            Kisayol(Path.Combine(BaslatKlasoru, KisayolAdi), ProgramExe, hedef);
            if (masaustu) Kisayol(MasaustuKisayol, ProgramExe, hedef);
            else if (File.Exists(MasaustuKisayol)) File.Delete(MasaustuKisayol);

            ilerleme("Windows'a kaydediliyor…");
            using (var k = Registry.LocalMachine.CreateSubKey(KaldirmaKaydi))
            {
                k.SetValue("DisplayName", Urun.Ad);
                k.SetValue("DisplayVersion", Urun.Surum);
                k.SetValue("Publisher", "VERIDEO");
                k.SetValue("DisplayIcon", ProgramExe + ",0");
                k.SetValue("InstallLocation", hedef);
                k.SetValue("UninstallString", "\"" + KaldiriciExe + "\" /kaldir");
                k.SetValue("QuietUninstallString", "\"" + KaldiriciExe + "\" /kaldir /sessiz");
                k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("EstimatedSize", (int)(KlasorBoyutu(hedef) / 1024), RegistryValueKind.DWord);
            }
            EskiSurumuTemizle();
            // Simge önbelleğine yeni dosyaları bildir: görev çubuğu eski ya da genel simge göstermesin
            KabugaBildir(ProgramExe, Path.Combine(BaslatKlasoru, KisayolAdi), MasaustuKisayol);
        }

        /// <summary>Kısayollar, kayıt ve program klasörü silinir. Kullanıcının silme yedeklerine dokunulmaz.</summary>
        public static void Kaldir()
        {
            if (!ProgramiKapat()) throw new InvalidOperationException("Program açık ve kapatılamadı. Programı kapatıp yeniden deneyin.");
            try { if (File.Exists(MasaustuKisayol)) File.Delete(MasaustuKisayol); } catch { }
            try { string b = Path.Combine(BaslatKlasoru, KisayolAdi); if (File.Exists(b)) File.Delete(b); } catch { }
            try { if (Directory.Exists(BaslatKlasoru) && !Directory.EnumerateFileSystemEntries(BaslatKlasoru).Any()) Directory.Delete(BaslatKlasoru); } catch { }
            try { Registry.LocalMachine.DeleteSubKeyTree(KaldirmaKaydi, false); } catch { }
            EskiSurumuTemizle();
            try { if (File.Exists(ProgramExe)) File.Delete(ProgramExe); } catch { }
            // Çalışan kaldırıcı kendini silemez: kapandıktan sonra klasörü (ve boşsa VERIDEO klasörünü) silen kısa bir komut
            try
            {
                string ust = Path.GetDirectoryName(Klasor);
                Process.Start(new ProcessStartInfo("cmd.exe",
                    "/c ping 127.0.0.1 -n 3 > nul & rmdir /s /q \"" + Klasor + "\" & rmdir \"" + ust + "\"")
                { CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden });
            }
            catch { }
        }

        /// <summary>Önceki deneme sürümünün (2.0) olası kalıntıları.</summary>
        static void EskiSurumuTemizle()
        {
            try { Registry.LocalMachine.DeleteSubKeyTree(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\HesapTemizleyici", false); } catch { }
            try { string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "HesapTemizleyici"); if (Directory.Exists(d)) Directory.Delete(d, true); } catch { }
            foreach (var kl in new[] { Environment.SpecialFolder.CommonDesktopDirectory, Environment.SpecialFolder.CommonPrograms })
                try { string l = Path.Combine(Environment.GetFolderPath(kl), "Hesap Temizleyici.lnk"); if (File.Exists(l)) File.Delete(l); } catch { }
        }

        static void Kisayol(string lnk, string hedef, string calismaKlasoru)
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object kabuk = Activator.CreateInstance(t);
            try
            {
                object k = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, kabuk, new object[] { lnk });
                Type kt = k.GetType();
                kt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, k, new object[] { hedef });
                kt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, k, new object[] { calismaKlasoru });
                kt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, k, new object[] { hedef + ",0" });
                kt.InvokeMember("Description", BindingFlags.SetProperty, null, k, new object[] { Urun.Ad + " — Gmail ve Microsoft hesap izlerini temizler" });
                kt.InvokeMember("Save", BindingFlags.InvokeMethod, null, k, null);
                Marshal.FinalReleaseComObject(k);
            }
            finally { Marshal.FinalReleaseComObject(kabuk); }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern void SHChangeNotify(int olay, uint bayrak, string yol1, IntPtr yol2);

        static void KabugaBildir(params string[] yollar)
        {
            const int SHCNE_UPDATEITEM = 0x2000;
            const uint SHCNF_PATHW = 0x0005, SHCNF_FLUSH = 0x1000;
            foreach (var y in yollar)
                try { if (File.Exists(y)) SHChangeNotify(SHCNE_UPDATEITEM, SHCNF_PATHW | SHCNF_FLUSH, y, IntPtr.Zero); } catch { }
        }

        static void Yinele(Action is_)
        {
            for (int i = 0; ; i++)
            {
                try { is_(); return; }
                catch (IOException) { if (i >= 10) throw; Thread.Sleep(300); }
                catch (UnauthorizedAccessException) { if (i >= 10) throw; Thread.Sleep(300); }
            }
        }

        static long KlasorBoyutu(string yol)
        {
            try { return new DirectoryInfo(yol).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length); }
            catch { return 0; }
        }
    }

    /// <summary>Kurulum ve kaldırma penceresi: VERIDEO görünümü (lacivert bant, gri-mavi içerik), tek sayfa.</summary>
    public sealed class KurulumFormu : Form
    {
        readonly bool kaldirModu;
        readonly CheckBox masaustu, ac;
        readonly Label durum;
        readonly ProgressBar cubuk;
        readonly Button kur, vazgec;
        bool bitti;

        public KurulumFormu(bool kaldirModu)
        {
            this.kaldirModu = kaldirModu;
            Tema.Hazirla(this);
            BackColor = Tema.Panel;
            string kurulu = Kurulum.KuruluSurum();
            Text = Urun.Ad + (kaldirModu ? " — Kaldırma" : " — Kurulum");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(Tema.P(620), Tema.P(440));

            var bant = Tema.Bant(Urun.KisaAd, "Sürüm " + Urun.Surum + (kaldirModu ? " · Kaldırma" : " · Kurulum"), 92);
            Controls.Add(bant);

            int x = Tema.P(28), y = bant.Height + Tema.P(22), en = ClientSize.Width - 2 * x;
            Func<string, Font, Color, int, Label> yaz = (metin, f, renk, bosluk) =>
            {
                var l = new Label
                {
                    Text = metin, Font = f, ForeColor = renk, AutoSize = true, MaximumSize = new Size(en, 0),
                    Location = new Point(x, y), BackColor = Color.Transparent, UseMnemonic = false
                };
                Controls.Add(l);
                y += l.GetPreferredSize(new Size(en, 0)).Height + bosluk;
                return l;
            };

            if (!kaldirModu)
            {
                string karsilama = kurulu == null ? Urun.Ad + " bu bilgisayara kurulacak."
                    : kurulu == Urun.Surum ? Urun.Ad + " " + kurulu + " zaten kurulu; yeniden kurulacak."
                    : "Kurulu sürüm " + kurulu + ", " + Urun.Surum + " sürümüne güncellenecek.";
                yaz(karsilama, Tema.Kalin(11.5f), Tema.Yazi, Tema.P(10));
                yaz("Tarayıcılarda, kayıtlı şifrelerde, otomatik doldurmada ve Windows kimlik bilgilerinde kalan Gmail ve Microsoft hesap izlerini bulur. "
                  + "Şifreleri okumaz; yalnız sizin işaretleyip onayladıklarınızı siler.", Tema.Normal(9.75f), Tema.Yazi2, Tema.P(14));
            }
            else
            {
                yaz(Urun.Ad + " kaldırılsın mı?", Tema.Kalin(11.5f), Tema.Yazi, Tema.P(10));
                yaz("Program, kısayolları ve Windows kaydı silinir. Silme sırasında aldığınız yedekler "
                  + "(Belgeler › VERIDEO Hesap Temizleyici Yedek) silinmez.", Tema.Normal(9.75f), Tema.Yazi2, Tema.P(14));
            }
            yaz("KURULUM YERİ", Tema.Kalin(8.25f), Tema.Yazi3, Tema.P(4));
            yaz(Kurulum.Klasor, Tema.Es(9f), Tema.Yazi, Tema.P(4));
            if (!kaldirModu)
            {
                yaz("Bu bilgisayardaki tüm kullanıcılar için kurulur; yönetici izni gerekir.", Tema.Normal(8.75f), Tema.Yazi3, Tema.P(14));
                masaustu = new CheckBox { Text = "Masaüstüne kısayol koy", Checked = true, AutoSize = true, Location = new Point(x, y), ForeColor = Tema.Yazi, BackColor = Color.Transparent };
                Controls.Add(masaustu);
                y += Tema.P(28);
                ac = new CheckBox { Text = "Kurulum bitince programı aç", Checked = true, AutoSize = true, Location = new Point(x, y), ForeColor = Tema.Yazi, BackColor = Color.Transparent };
                Controls.Add(ac);
                y += Tema.P(34);
            }
            else y += Tema.P(10);

            cubuk = new ProgressBar { Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 30, Location = new Point(x, y), Size = new Size(en, Tema.P(6)), Visible = false };
            Controls.Add(cubuk);
            y += Tema.P(14);
            durum = new Label { AutoSize = true, MaximumSize = new Size(en, 0), Location = new Point(x, y), ForeColor = Tema.Yazi2, BackColor = Color.Transparent, UseMnemonic = false };
            Controls.Add(durum);
            y += Tema.P(44);

            var alt = new Panel { Dock = DockStyle.Bottom, Height = Tema.P(62), BackColor = Tema.Krom };
            alt.Controls.Add(Tema.Ayirici(DockStyle.Top, Tema.Cizgi));
            kur = Tema.Dugme(kaldirModu ? "Kaldır" : kurulu == null ? "Kur" : kurulu == Urun.Surum ? "Yeniden kur" : "Güncelle",
                kaldirModu ? Tema.DugmeTuru.Tehlike : Tema.DugmeTuru.Birincil);
            vazgec = Tema.Dugme("Vazgeç", Tema.DugmeTuru.Ikincil);
            alt.Controls.Add(kur);
            alt.Controls.Add(vazgec);
            alt.Layout += delegate
            {
                int yy = (alt.ClientSize.Height - kur.Height) / 2;
                vazgec.Location = new Point(alt.ClientSize.Width - Tema.P(22) - vazgec.Width, yy);
                kur.Location = new Point(vazgec.Left - Tema.P(10) - kur.Width, yy);
            };
            Controls.Add(alt);
            ClientSize = new Size(ClientSize.Width, y + alt.Height);
            AcceptButton = kaldirModu ? (IButtonControl)vazgec : kur;
            CancelButton = vazgec;

            kur.Click += delegate { Basla(); };
            vazgec.Click += delegate { Close(); };
            Shown += delegate { (kaldirModu ? (Control)vazgec : kur).Focus(); };
        }

        void Basla()
        {
            if (bitti) { Close(); return; }
            kur.Enabled = false;
            vazgec.Enabled = false;
            if (masaustu != null) { masaustu.Enabled = false; ac.Enabled = false; }
            cubuk.Visible = true;
            durum.ForeColor = Tema.Yazi2;
            bool kisayol = masaustu != null && masaustu.Checked;
            var is_ = new Thread(() =>
            {
                Exception hata = null;
                try
                {
                    if (kaldirModu) Kurulum.Kaldir();
                    else Kurulum.Kur(kisayol, m => Arayuzde(() => durum.Text = m));
                }
                catch (Exception ex) { hata = ex; }
                Arayuzde(() => Bitti(hata));
            });
            is_.Start();
        }

        void Bitti(Exception hata)
        {
            cubuk.Visible = false;
            if (hata != null)
            {
                durum.ForeColor = Tema.KritikYazi;
                durum.Text = (kaldirModu ? "Kaldırma tamamlanamadı: " : "Kurulum tamamlanamadı: ") + hata.Message;
                kur.Enabled = true;
                vazgec.Enabled = true;
                if (masaustu != null) { masaustu.Enabled = true; ac.Enabled = true; }
                return;
            }
            durum.ForeColor = Tema.TamamYazi;
            if (kaldirModu) durum.Text = "✓ " + Urun.Ad + " kaldırıldı.";
            else
            {
                durum.Text = "✓ Kurulum tamamlandı. Programı Başlat menüsündeki VERIDEO klasöründen ya da masaüstündeki kısayoldan açabilirsiniz.";
                if (ac.Checked)
                {
                    try { Process.Start(new ProcessStartInfo(Kurulum.ProgramExe) { UseShellExecute = true, WorkingDirectory = Kurulum.Klasor }); } catch { }
                    Close();
                    return;
                }
            }
            bitti = true;
            kur.Text = "Kapat";
            kur.Enabled = true;
            AcceptButton = kur;
        }

        void Arayuzde(Action is_)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(is_); } catch (InvalidOperationException) { }
        }
    }
}
