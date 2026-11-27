using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace GmailTemizle
{
    public class SilmeSonucu
    {
        public Bulgu Oge;
        public bool Basarili;
        public string Mesaj;
    }

    /// <summary>Bir silme işleminin ayarları. Yedek istenirse her dosya bir kez yedeklenir; yedek alınamazsa silinmez.</summary>
    public class SilmeBaglami
    {
        public bool YedekAl;
        public string YedekKlasoru;
        internal readonly Dictionary<string, string> Yedeklenen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    public static class SilmeMotoru
    {
        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool CredDelete(string hedef, int tur, int bayrak);

        /// <summary>Seçilenleri siler. Önce ilgili tarayıcıları kapatır; her kaydın sonucunu ayrı bildirir.</summary>
        public static List<SilmeSonucu> Sil(IList<Bulgu> secilenler, SilmeBaglami bag, Action<string> ilerleme)
        {
            var sonuc = new List<SilmeSonucu>();
            if (secilenler == null || secilenler.Count == 0) return sonuc;
            if (bag == null) bag = new SilmeBaglami();
            Action<string> bildir = ilerleme ?? (Action<string>)(m => { });

            // 1) Tarayıcıları kapat (yalnız bu Windows oturumundakiler)
            foreach (var surec in secilenler.Where(b => !string.IsNullOrEmpty(b.SurecAdi) && Reddet(b) == null).Select(b => b.SurecAdi)
                                            .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!TarayiciAcikMi(surec)) continue;
                bildir("Kapatılıyor: " + surec);
                TarayiciKapat(surec);
            }

            // 2) Önce satır düzeyindeki kayıtlar, en son profil klasörleri
            foreach (var b in secilenler.OrderBy(x => x.Tur == BulguTuru.TarayiciProfili ? 1 : 0))
            {
                SilmeSonucu s;
                string red = Reddet(b);
                if (red != null) { sonuc.Add(Sonuc(b, false, red)); continue; }
                try
                {
                    bildir("Siliniyor: " + Etiket(b));
                    switch (b.Tur)
                    {
                        case BulguTuru.TarayiciProfili: s = ChromiumProfilSil(b, bag); break;
                        case BulguTuru.ChromiumSifre: s = ChromiumSifreSil(b, bag); break;
                        case BulguTuru.ChromiumOtomatik: s = ChromiumOtomatikSil(b, bag); break;
                        case BulguTuru.FirefoxGoogle: s = FirefoxGoogleSil(b, bag); break;
                        case BulguTuru.KimlikBilgisi: s = KimlikSil(b); break;
                        default: s = Sonuc(b, false, "Bu tür silinemiyor."); break;
                    }
                }
                catch (Exception ex) { s = Sonuc(b, false, "Silinemedi: " + ex.Message); }
                sonuc.Add(s);
            }
            return sonuc;
        }

        public static string Etiket(Bulgu b)
        {
            switch (b.Tur)
            {
                case BulguTuru.TarayiciProfili: return b.Tarayici + " profili " + b.ProfilAdi + " (" + b.Eposta + ")";
                case BulguTuru.ChromiumSifre: return b.Tarayici + " şifreleri · " + b.Eposta + " · " + b.ProfilAdi;
                case BulguTuru.ChromiumOtomatik: return b.Tarayici + " otomatik doldurma · " + b.Eposta + " · " + b.ProfilAdi;
                case BulguTuru.FirefoxGoogle: return "Firefox Google çerez ve girişleri · " + b.ProfilAdi;
                default: return "Windows kimlik bilgisi · " + b.Konum;
            }
        }

        /// <summary>
        /// Hesaba etki edebilecek silmeleri reddeder: hesapla eşitlenen Chromium depolarındaki satırlar ve
        /// Firefox Sync açık profildeki kayıtlı girişler. Profil klasörü ve Windows kimlik kaydı bu kurala girmez.
        /// </summary>
        internal static string Reddet(Bulgu b)
        {
            if (b == null) return "Kayıt yok.";
            if (b.Tur == BulguTuru.ChromiumSifre || b.Tur == BulguTuru.ChromiumOtomatik)
                return b.Kilitli || b.Esitleniyor ? Ortak.EsitlemeKilidi : null;
            if (b.Tur == BulguTuru.FirefoxGoogle && b.Kilitli) return Ortak.FirefoxSyncKilidi;
            return null;
        }

        static SilmeSonucu Sonuc(Bulgu b, bool ok, string m) { return new SilmeSonucu { Oge = b, Basarili = ok, Mesaj = m }; }

        // ---------------- Tarayıcı süreçleri (yalnız bu oturum) ----------------

        static Process[] Surecler(string ad)
        {
            try
            {
                int oturum = Process.GetCurrentProcess().SessionId;
                return Process.GetProcessesByName(ad).Where(p => { try { return p.SessionId == oturum; } catch { return false; } }).ToArray();
            }
            catch { return new Process[0]; }
        }

        public static bool TarayiciAcikMi(string ad)
        {
            return !string.IsNullOrEmpty(ad) && Surecler(ad).Length > 0;
        }

        /// <summary>Önce pencereleri kapatmasını ister, kapanmazsa sonlandırır.</summary>
        public static void TarayiciKapat(string ad)
        {
            foreach (var p in Surecler(ad)) { try { p.CloseMainWindow(); } catch { } }
            if (Bekle(ad, 3000)) return;
            foreach (var p in Surecler(ad)) { try { p.Kill(); } catch { } }
            Bekle(ad, 5000);
        }

        static bool Bekle(string ad, int ms)
        {
            var bitis = DateTime.UtcNow.AddMilliseconds(ms);
            while (DateTime.UtcNow < bitis)
            {
                if (!TarayiciAcikMi(ad)) return true;
                Thread.Sleep(200);
            }
            return !TarayiciAcikMi(ad);
        }

        static SilmeSonucu AcikIse(Bulgu b)
        {
            return TarayiciAcikMi(b.SurecAdi)
                ? Sonuc(b, false, b.Tarayici + " kapatılamadı; bu kayıt atlandı. Tarayıcıyı kapatıp yeniden deneyin.")
                : null;
        }

        // ---------------- Tarayıcı profili ----------------

        internal static SilmeSonucu ChromiumProfilSil(Bulgu b, SilmeBaglami bag)
        {
            if (string.IsNullOrEmpty(b.Konum) || !Directory.Exists(b.Konum)) return Sonuc(b, true, "Profil klasörü zaten yok.");
            var acik = AcikIse(b);
            if (acik != null) return acik;

            string not = "";
            if (bag.YedekAl)
            {
                string hedef = Path.Combine(bag.YedekKlasoru, DosyaAdi(b.Tarayici + " " + b.ProfilAnahtari + " profili"));
                KlasorKopyala(b.Konum, hedef); // hata olursa silinmez
                not = " Yedek: " + hedef;
            }

            KlasorSil(b.Konum);
            if (Directory.Exists(b.Konum)) return Sonuc(b, false, "Profil klasörü tam silinemedi (bazı dosyalar kullanımda)." + not);
            return Sonuc(b, true, "Profil silindi" + LocalStateTemizle(b.LocalStateYolu, b.ProfilAnahtari) + "." + not);
        }

        /// <summary>
        /// Local State'teki profil listesinden (info_cache, profiles_order, last_active_profiles, last_used) silinen
        /// profili çıkarır. Dosyanın geri kalanı değişmez: sayılar ham haliyle yazılır.
        /// </summary>
        internal static string LocalStateTemizle(string localStateYolu, string profilAnahtari)
        {
            if (string.IsNullOrEmpty(localStateYolu) || !File.Exists(localStateYolu) || string.IsNullOrEmpty(profilAnahtari)) return "";
            try
            {
                var kok = Json.Oku(File.ReadAllText(localStateYolu)) as JsonNesne;
                var profile = kok == null ? null : kok.Al("profile") as JsonNesne;
                if (profile == null) return "";

                bool degisti = false;
                var infoCache = profile.Al("info_cache") as JsonNesne;
                if (infoCache != null && infoCache.Kaldir(profilAnahtari)) degisti = true;

                foreach (var liste in new[] { "profiles_order", "last_active_profiles" })
                {
                    var l = profile.Al(liste) as List<object>;
                    if (l != null && l.RemoveAll(x => profilAnahtari.Equals(x as string)) > 0) degisti = true;
                }

                if (profilAnahtari.Equals(profile.Al("last_used") as string))
                {
                    profile.Ata("last_used", infoCache != null && infoCache.Sayi > 0 ? infoCache.Anahtarlar()[0] : "Default");
                    degisti = true;
                }

                if (!degisti) return "";
                GuvenliYaz(localStateYolu, Json.Yaz(kok));
                return ", profil listesi güncellendi";
            }
            catch { return " (profil listesi güncellenemedi; tarayıcı kendisi düzeltir)"; }
        }

        // ---------------- Satır düzeyi (Chromium veritabanları) ----------------

        internal static SilmeSonucu ChromiumSifreSil(Bulgu b, SilmeBaglami bag)
        {
            return SatirSil(b, bag, Tarayici_Chromium.SifreKaynaklari, "şifre kaydı", delegate(Veritabani db)
            {
                if (db.TabloVar("stats"))
                    db.Calistir("DELETE FROM stats WHERE " + Tarayici_Chromium.Ifade("username_value") + "=?", b.Eposta);
            });
        }

        internal static SilmeSonucu ChromiumOtomatikSil(Bulgu b, SilmeBaglami bag)
        {
            return SatirSil(b, bag, Tarayici_Chromium.OtomatikKaynaklari, "otomatik doldurma kaydı", null);
        }

        /// <summary>Bu adrese ait satırları siler, sonra hiçbiri kalmadığını sayarak doğrular.</summary>
        static SilmeSonucu SatirSil(Bulgu b, SilmeBaglami bag, string[][] kaynaklar, string birim, Action<Veritabani> ek)
        {
            if (string.IsNullOrEmpty(b.Eposta)) return Sonuc(b, false, "Adres bilinmiyor.");
            if (!File.Exists(b.Konum)) return Sonuc(b, true, "Dosya artık yok (profil silinmiş olabilir).");
            var acik = AcikIse(b);
            if (acik != null) return acik;
            string red = Reddet(b);
            if (red != null) return Sonuc(b, false, red);

            // Taramadan sonra eşitleme açılmış olabilir: asıl dosyada yeniden bak, eşitleniyorsa dokunma
            using (var db = new Veritabani(b.Konum))
                if (Tarayici_Chromium.EsitlemeVar(db)) return Sonuc(b, false, Ortak.EsitlemeKilidi);

            string yedekNotu = DosyaYedekle(bag, b.Konum, b.Tarayici + " " + Path.GetFileName(Path.GetDirectoryName(b.Konum)));
            int silinen = 0, kalan = 0;
            using (var db = new Veritabani(b.Konum))
            {
                if (Tarayici_Chromium.EsitlemeVar(db)) return Sonuc(b, false, Ortak.EsitlemeKilidi);
                db.Calistir("PRAGMA foreign_keys=ON"); // bağlı kayıtlar (zayıf şifre uyarısı, not) de silinsin
                foreach (var k in kaynaklar)
                {
                    if (!db.TabloVar(k[0])) continue;
                    string kosul = Tarayici_Chromium.Ifade(k[1]) + "=?";
                    if (k[0] == "address_type_tokens")
                    {
                        // Adres kartı: bu adresi taşıyan kartın tamamı silinir
                        foreach (var g in db.Sorgu("SELECT DISTINCT guid FROM address_type_tokens WHERE " + kosul, b.Eposta))
                        {
                            if (g.Length == 0 || g[0] == null) continue;
                            if (db.TabloVar("addresses")) db.Calistir("DELETE FROM addresses WHERE guid=?", g[0]);
                            if (db.Calistir("DELETE FROM address_type_tokens WHERE guid=?", g[0]) > 0) silinen++;
                        }
                    }
                    else silinen += db.Calistir("DELETE FROM " + k[0] + " WHERE " + kosul, b.Eposta);
                    kalan += db.Sayi("SELECT COUNT(*) FROM " + k[0] + " WHERE " + kosul, b.Eposta);
                }
                if (ek != null) ek(db);
                try { db.Calistir("PRAGMA wal_checkpoint(TRUNCATE)"); } catch { }
            }

            if (kalan > 0) return Sonuc(b, false, silinen + " " + birim + " silindi ama " + kalan + " kayıt kaldı." + yedekNotu);
            return Sonuc(b, true, silinen + " " + birim + " silindi." + yedekNotu);
        }

        // ---------------- Firefox ----------------

        internal static SilmeSonucu FirefoxGoogleSil(Bulgu b, SilmeBaglami bag)
        {
            if (!Directory.Exists(b.Konum)) return Sonuc(b, true, "Firefox profili artık yok.");
            var acik = AcikIse(b);
            if (acik != null) return acik;
            string red = Reddet(b);
            if (red != null) return Sonuc(b, false, red);
            // Taramadan sonra Sync açılmış olabilir: yeniden bak; açıksa yalnız çerezler silinir
            bool syncAcik = b.FirefoxSyncAcik || Firefox.SyncAcik(b.Konum);

            string etiket = "Firefox " + Path.GetFileName(b.Konum);
            string yedekNotu = "";
            int cerez = 0, giris = 0, kalan = 0;

            string cerezDb = Path.Combine(b.Konum, "cookies.sqlite");
            if (File.Exists(cerezDb))
            {
                yedekNotu = DosyaYedekle(bag, cerezDb, etiket);
                using (var db = new Veritabani(cerezDb))
                {
                    foreach (var h in Firefox.GoogleHostlari(db))
                        cerez += db.Calistir("DELETE FROM moz_cookies WHERE host=?", h);
                    kalan = Firefox.GoogleHostlari(db).Count;
                    try { db.Calistir("PRAGMA wal_checkpoint(TRUNCATE)"); } catch { }
                }
            }

            // logins-backup.json da temizlenir: Firefox bozuk logins.json'u ondan geri yükler
            foreach (var ad in new[] { "logins.json", "logins-backup.json" })
            {
                if (syncAcik) break;
                string yol = Path.Combine(b.Konum, ad);
                if (!File.Exists(yol)) continue;
                string not = DosyaYedekle(bag, yol, etiket);
                if (yedekNotu == "") yedekNotu = not;
                int n = LoginsJsonTemizle(yol);
                if (ad == "logins.json") giris = n;
            }

            if (kalan > 0) return Sonuc(b, false, cerez + " çerez silindi ama Google çerezleri kaldı." + yedekNotu);
            if (syncAcik) return Sonuc(b, true, cerez + " Google çerezi silindi. Firefox Sync açık olduğu için kayıtlı girişlere dokunulmadı." + yedekNotu);
            return Sonuc(b, true, cerez + " Google çerezi ve " + giris + " kayıtlı Google girişi silindi." + yedekNotu);
        }

        /// <summary>logins.json'dan Google girişlerini çıkarır; diğer girişler ve alanlar aynen kalır.</summary>
        internal static int LoginsJsonTemizle(string yol)
        {
            var kok = Json.Oku(File.ReadAllText(yol)) as JsonNesne;
            var girisler = Firefox.Girisler(kok);
            if (girisler == null) return 0;
            int silinen = girisler.RemoveAll(Firefox.GoogleGirisiMi);
            if (silinen > 0) GuvenliYaz(yol, Json.Yaz(kok));
            return silinen;
        }

        // ---------------- Windows kimlik bilgisi ----------------

        internal static SilmeSonucu KimlikSil(Bulgu b)
        {
            if (CredDelete(b.Konum, b.KimlikTur, 0)) return Sonuc(b, true, "Kimlik kaydı silindi.");
            int hata = Marshal.GetLastWin32Error();
            if (hata == 1168) return Sonuc(b, true, "Kimlik kaydı zaten yok.");
            return Sonuc(b, false, "Kimlik kaydı silinemedi (Windows hata kodu " + hata + ").");
        }

        // ---------------- Yardımcılar ----------------

        /// <summary>Dosyayı (ve -wal/-journal eklerini) yedek klasörüne bir kez kopyalar. Kopyalanamazsa hata fırlatır: silme yapılmaz.</summary>
        static string DosyaYedekle(SilmeBaglami bag, string dosya, string klasorEtiketi)
        {
            if (bag == null || !bag.YedekAl) return "";
            string hedefKlasor;
            if (!bag.Yedeklenen.TryGetValue(dosya, out hedefKlasor))
            {
                hedefKlasor = Path.Combine(bag.YedekKlasoru, DosyaAdi(klasorEtiketi));
                Directory.CreateDirectory(hedefKlasor);
                string ad = Path.GetFileName(dosya);
                Veritabani.Kopyala(dosya, Path.Combine(hedefKlasor, ad));
                foreach (var ek in new[] { "-wal", "-journal" })
                    if (File.Exists(dosya + ek)) Veritabani.Kopyala(dosya + ek, Path.Combine(hedefKlasor, ad + ek));
                bag.Yedeklenen[dosya] = hedefKlasor;
            }
            return " Yedek: " + hedefKlasor;
        }

        static string DosyaAdi(string metin)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) metin = metin.Replace(c, '_');
            return metin.Trim();
        }

        /// <summary>Önce yan dosyaya yazar, sonra asıl dosyanın yerine koyar (yarım yazılmış dosya kalmaz).</summary>
        static void GuvenliYaz(string yol, string metin)
        {
            string gecici = yol + ".vht-yeni";
            File.WriteAllText(gecici, metin, new UTF8Encoding(false));
            File.Copy(gecici, yol, true);
            File.Delete(gecici);
        }

        static bool? uzunYolVar;

        /// <summary>
        /// 260 karakteri aşan yollar için Windows'un uzun yol öneki (\\?\). Program bu desteği açar (Program.Main);
        /// açılamadıysa yol olduğu gibi kullanılır.
        /// </summary>
        internal static string Uzun(string yol)
        {
            if (uzunYolVar == null)
            {
                try { uzunYolVar = Directory.Exists(@"\\?\" + Path.GetTempPath()); }
                catch { uzunYolVar = false; }
            }
            string tam = Path.GetFullPath(yol);
            if (uzunYolVar != true || tam.StartsWith(@"\\?\")) return tam;
            return tam.StartsWith(@"\\") ? @"\\?\UNC\" + tam.Substring(2) : @"\\?\" + tam;
        }

        static void KlasorKopyala(string kaynak, string hedef)
        {
            kaynak = Uzun(kaynak).TrimEnd('\\');
            hedef = Uzun(hedef);
            Directory.CreateDirectory(hedef);
            foreach (var d in Directory.GetDirectories(kaynak, "*", SearchOption.AllDirectories))
                Directory.CreateDirectory(Path.Combine(hedef, d.Substring(kaynak.Length + 1)));
            foreach (var f in Directory.GetFiles(kaynak, "*", SearchOption.AllDirectories))
                Veritabani.Kopyala(f, Path.Combine(hedef, f.Substring(kaynak.Length + 1)));
        }

        /// <summary>Klasörü siler; salt okunur dosyalar ve 260 karakteri aşan yollar dahil.</summary>
        internal static void KlasorSil(string yol)
        {
            string u = Uzun(yol);
            for (int deneme = 0; deneme < 3 && Directory.Exists(u); deneme++)
            {
                try
                {
                    foreach (var f in Directory.GetFiles(u, "*", SearchOption.AllDirectories))
                        try { File.SetAttributes(f, FileAttributes.Normal); } catch { }
                    Directory.Delete(u, true);
                    return;
                }
                catch { Thread.Sleep(400); }
            }
            if (!Directory.Exists(u) && !Directory.Exists(yol)) return;
            // Son çare: Windows'un kendi komutu, uzun yol önekiyle
            try
            {
                string tam = Path.GetFullPath(yol);
                var p = Process.Start(new ProcessStartInfo("cmd.exe", "/c rd /s /q \"" + (tam.StartsWith(@"\\") ? tam : @"\\?\" + tam) + "\"")
                { CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden });
                if (p != null) p.WaitForExit(30000);
            }
            catch { }
        }
    }
}
