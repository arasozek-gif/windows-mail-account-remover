using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace GmailTemizle
{
    /// <summary>Bulgu türleri; ekranda bu sırayla gruplanır.</summary>
    public enum BulguTuru
    {
        TarayiciProfili,   // Gmail ile oturum açılmış tarayıcı profili (profilin tamamı silinir)
        ChromiumSifre,     // kayıtlı şifrelerde kullanıcı adı Gmail olanlar
        ChromiumOtomatik,  // otomatik doldurmada ve adres kartlarında hatırlanan Gmail adresi
        FirefoxGoogle,     // Firefox'ta Google çerezleri ve kayıtlı Google girişleri
        KimlikBilgisi      // Windows Kimlik Bilgileri Yöneticisi kaydı
    }

    /// <summary>Taramanın bulduğu tek bir kayıt. Şifre ya da başka gizli değer içermez.</summary>
    public class Bulgu
    {
        public BulguTuru Tur;
        public string Eposta;          // küçük harfli adres (yoksa null)
        public string Tarayici;        // Chrome, Edge, Firefox, Windows
        public string WindowsHesabi;   // bulgunun ait olduğu Windows kullanıcısı
        public string ProfilAdi;       // ekranda görünen profil adı
        public string Konum;           // silinecek klasör/dosya ya da kimlik hedefi
        public string Ayrinti;         // ekranda gösterilen açıklama
        public string SurecAdi;        // silmeden önce kapatılacak süreç (chrome, msedge…)
        public int Adet;               // kayıt sayısı
        public int KimlikTur;          // kimlik kaydı türü (CredDelete için)
        public bool MicrosoftHesabi;   // kimlik kaydı bir Microsoft hesabına ait
        public bool Esitleniyor;       // depo bir hesapla eşitleniyor
        public bool Kilitli;           // hesaba etki etmemesi için silinemez (listede görünür, işaretlenemez)
        public bool FirefoxSyncAcik;   // Firefox Sync açık: logins.json'daki girişlere dokunulmaz
        public string LocalStateYolu;  // Chromium: profil listesinin tutulduğu Local State
        public string ProfilAnahtari;  // Chromium: Local State'teki profil anahtarı (Default, Profile 1)

        /// <summary>Yeniden taramada aynı kaydı tanımak için anahtar.</summary>
        public string Anahtar { get { return (int)Tur + "|" + (Kilitli ? "K|" : "") + (Konum ?? "") + "|" + (Eposta ?? ""); } }
    }

    public class TaramaSonucu
    {
        public readonly List<Bulgu> Bulgular = new List<Bulgu>();
        public readonly List<string> Uyarilar = new List<string>();
    }

    /// <summary>Ortak yardımcılar: e-posta ayıklama, Google alan adı tanıma, kullanıcı klasörleri.</summary>
    public static class Ortak
    {
        static readonly Regex EpostaDeseni = new Regex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.Compiled);
        static readonly Regex GoogleDeseni = new Regex(@"^(?:.*\.)?(?:google\.[a-z]{2,3}(?:\.[a-z]{2})?|youtube\.com|gmail\.com|googlemail\.com)$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>Eşitlenen depolardaki satırlar için ekranda ve silme sonucunda gösterilen açıklama.</summary>
        public const string EsitlemeKilidi = "Hesapla eşitleniyor — hesaba etki etmemesi için bu kayıt satır olarak silinmez; "
            + "aynı tarayıcının 'oturum açık profil' satırını silin.";
        public const string FirefoxSyncKilidi = "Firefox Sync açık — hesaba etki etmemesi için kayıtlı girişler silinmez; "
            + "Firefox'ta hesaptan çıkış yapın ya da profili kaldırın.";

        /// <summary>Metindeki ilk e-posta adresi, küçük harfle (yoksa null).</summary>
        public static string EpostaBul(string metin)
        {
            if (string.IsNullOrEmpty(metin)) return null;
            var m = EpostaDeseni.Match(metin);
            return m.Success ? m.Value.ToLowerInvariant() : null;
        }

        /// <summary>Google hesabına ait alan adı mı? (google.com, google.com.tr, accounts.google.com, youtube.com, gmail.com)</summary>
        public static bool GoogleAlanAdiMi(string host)
        {
            if (string.IsNullOrEmpty(host)) return false;
            return GoogleDeseni.IsMatch(host.Trim().TrimStart('.'));
        }

        /// <summary>Bir adres (https://accounts.google.com/...) Google'a mı ait?</summary>
        public static bool GoogleAdresiMi(string adres)
        {
            if (string.IsNullOrEmpty(adres)) return false;
            Uri u;
            if (Uri.TryCreate(adres.Trim(), UriKind.Absolute, out u) && !string.IsNullOrEmpty(u.Host)) return GoogleAlanAdiMi(u.Host);
            return GoogleAlanAdiMi(adres);
        }

        /// <summary>Diskteki Windows kullanıcı klasörleri; erişilemeyenler taramada atlanır.</summary>
        public static List<string> KullaniciKlasorleri()
        {
            var liste = new List<string>();
            string kendi = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            try
            {
                foreach (var d in Directory.GetDirectories(Path.GetDirectoryName(kendi)))
                {
                    string ad = Path.GetFileName(d);
                    if (ad.Equals("Public", StringComparison.OrdinalIgnoreCase) || ad.Equals("All Users", StringComparison.OrdinalIgnoreCase)
                        || ad.StartsWith("Default", StringComparison.OrdinalIgnoreCase)) continue;
                    liste.Add(d);
                }
            }
            catch { }
            if (!liste.Any(x => string.Equals(x, kendi, StringComparison.OrdinalIgnoreCase))) liste.Insert(0, kendi);
            return liste;
        }
    }

    public static class Tarayici_Chromium
    {
        // Ad, kullanıcı klasörüne göre "User Data" yolu, kapatılacak süreç
        static readonly string[][] Tarayicilar =
        {
            new[] { "Chrome",   @"AppData\Local\Google\Chrome\User Data", "chrome" },
            new[] { "Edge",     @"AppData\Local\Microsoft\Edge\User Data", "msedge" },
            new[] { "Brave",    @"AppData\Local\BraveSoftware\Brave-Browser\User Data", "brave" },
            new[] { "Vivaldi",  @"AppData\Local\Vivaldi\User Data", "vivaldi" },
            new[] { "Yandex",   @"AppData\Local\Yandex\YandexBrowser\User Data", "browser" },
            new[] { "Opera",    @"AppData\Roaming\Opera Software\Opera Stable", "opera" },
            new[] { "Opera GX", @"AppData\Roaming\Opera Software\Opera GX Stable", "opera" },
        };

        // Şifre depoları: "Login Data" bu bilgisayarda; "Login Data For Account" tarayıcı hesabına bağlı depo
        static readonly string[][] SifreDepolari =
        {
            new[] { "Login Data", "bu bilgisayardaki şifre deposu" },
            new[] { "Login Data For Account", "hesaba bağlı şifre deposu" },
        };
        static readonly string[] OtomatikDepolar = { "Web Data", "Account Web Data" };

        // Taranan ve silinen tablo/sütunlar (ikisi de aynı listeyi kullanır)
        internal static readonly string[][] SifreKaynaklari = { new[] { "logins", "username_value" } };
        internal static readonly string[][] OtomatikKaynaklari =
        {
            new[] { "autofill", "value" }, new[] { "autocomplete", "value" }, new[] { "address_type_tokens", "value" }
        };

        /// <summary>Karşılaştırmada kullanılan biçim: küçük harf, baştaki/sondaki boşluk yok. Tarama ve silme aynısını kullanır.</summary>
        internal static string Ifade(string sutun) { return "lower(trim(" + sutun + "))"; }

        public static void Tara(TaramaSonucu ts)
        {
            foreach (var kullanici in Ortak.KullaniciKlasorleri())
            {
                string windowsHesabi = Path.GetFileName(kullanici);
                foreach (var t in Tarayicilar)
                {
                    try { TarayiciTara(ts, windowsHesabi, t[0], Path.Combine(kullanici, t[1]), t[2]); }
                    catch (Exception ex) { ts.Uyarilar.Add(t[0] + " (" + windowsHesabi + "): " + ex.Message); }
                }
            }
        }

        static void TarayiciTara(TaramaSonucu ts, string windowsHesabi, string tarayici, string userData, string surec)
        {
            if (!Directory.Exists(userData)) return;
            string localState = Path.Combine(userData, "Local State");
            var infoCache = File.Exists(localState) ? InfoCacheOku(localState) : null;

            var anahtarlar = new List<string>();
            if (infoCache != null) anahtarlar.AddRange(infoCache.Anahtarlar());
            if (!anahtarlar.Contains("Default") && Directory.Exists(Path.Combine(userData, "Default"))) anahtarlar.Add("Default");

            foreach (var anahtar in anahtarlar)
            {
                string profilYolu = Path.Combine(userData, anahtar);
                if (!Directory.Exists(profilYolu)) continue;
                var p = infoCache == null ? null : infoCache.Al(anahtar) as JsonNesne;
                string gorunenAd = Deger(p, "name");
                string profilEtiket = string.IsNullOrEmpty(gorunenAd) ? anahtar : gorunenAd + " [" + anahtar + "]";

                string eposta = Ortak.EpostaBul(Deger(p, "user_name"));
                if (eposta != null)
                    ts.Bulgular.Add(new Bulgu
                    {
                        Tur = BulguTuru.TarayiciProfili, Eposta = eposta, Tarayici = tarayici, WindowsHesabi = windowsHesabi,
                        ProfilAdi = profilEtiket, Konum = profilYolu, SurecAdi = surec, LocalStateYolu = localState,
                        ProfilAnahtari = anahtar, Adet = 1,
                        Ayrinti = "Bu profil hesapla oturum açmış. Silinince profilin tamamı gider."
                    });

                SatirTara(ts, tarayici, windowsHesabi, profilEtiket, profilYolu, surec);
            }

            // Eski Opera düzeni: profil verisi doğrudan kök klasörde durur
            if (File.Exists(Path.Combine(userData, "Login Data")) || File.Exists(Path.Combine(userData, "Web Data")))
                SatirTara(ts, tarayici, windowsHesabi, "ana profil", userData, surec);
        }

        internal static void SatirTara(TaramaSonucu ts, string tarayici, string windowsHesabi, string profilEtiket, string profilYolu, string surec)
        {
            foreach (var depo in SifreDepolari)
            {
                string dosya = Path.Combine(profilYolu, depo[0]);
                if (!File.Exists(dosya)) continue;
                Dictionary<string, int> sayilar; bool esit;
                if (!GmailSay(ts, dosya, tarayici + " · " + profilEtiket + " · " + depo[0], SifreKaynaklari, "sync_entities_metadata", out sayilar, out esit)) continue;
                foreach (var kv in sayilar)
                    ts.Bulgular.Add(new Bulgu
                    {
                        Tur = BulguTuru.ChromiumSifre, Eposta = kv.Key, Adet = kv.Value, Tarayici = tarayici, WindowsHesabi = windowsHesabi,
                        ProfilAdi = profilEtiket, Konum = dosya, SurecAdi = surec, Esitleniyor = esit, Kilitli = esit,
                        Ayrinti = kv.Value + " sitede kullanıcı adı · " + depo[1] + (esit ? " · " + Ortak.EsitlemeKilidi : "")
                    });
            }
            foreach (var ad in OtomatikDepolar)
            {
                string dosya = Path.Combine(profilYolu, ad);
                if (!File.Exists(dosya)) continue;
                Dictionary<string, int> sayilar; bool esit;
                if (!GmailSay(ts, dosya, tarayici + " · " + profilEtiket + " · " + ad, OtomatikKaynaklari, "autofill_sync_metadata", out sayilar, out esit)) continue;
                foreach (var kv in sayilar)
                    ts.Bulgular.Add(new Bulgu
                    {
                        Tur = BulguTuru.ChromiumOtomatik, Eposta = kv.Key, Adet = kv.Value, Tarayici = tarayici, WindowsHesabi = windowsHesabi,
                        ProfilAdi = profilEtiket, Konum = dosya, SurecAdi = surec, Esitleniyor = esit, Kilitli = esit,
                        Ayrinti = kv.Value + " otomatik doldurma kaydı" + (esit ? " · " + Ortak.EsitlemeKilidi : "")
                    });
            }
        }

        /// <summary>
        /// Veritabanını geçici kopyadan okuyup verilen tablo/sütunlarda Gmail adreslerini sayar.
        /// Adresler küçük harf ve boşluksuz birleştirilir. Okunamazsa uyarı ekler ve false döner.
        /// </summary>
        internal static bool GmailSay(TaramaSonucu ts, string dbYolu, string etiket, string[][] kaynaklar, string esitlemeTablosu,
            out Dictionary<string, int> sayilar, out bool esit)
        {
            sayilar = new Dictionary<string, int>(StringComparer.Ordinal);
            esit = false;
            string kopya = null;
            try
            {
                kopya = Veritabani.GeciciKopya(dbYolu);
                using (var db = new Veritabani(kopya))
                {
                    foreach (var k in kaynaklar)
                    {
                        if (!db.TabloVar(k[0])) continue;
                        string i = Ifade(k[1]);
                        string sql = "SELECT " + i + ", COUNT(*) FROM " + k[0] + " WHERE " + i + " LIKE '%_@gmail.com' OR "
                                   + i + " LIKE '%_@googlemail.com' GROUP BY 1";
                        foreach (var s in db.Sorgu(sql))
                        {
                            if (s.Length < 2 || string.IsNullOrEmpty(s[0])) continue;
                            int n, eski;
                            int.TryParse(s[1], out n);
                            sayilar.TryGetValue(s[0], out eski);
                            sayilar[s[0]] = eski + n;
                        }
                    }
                    if (esitlemeTablosu != null && db.TabloVar(esitlemeTablosu))
                        esit = db.Sayi("SELECT COUNT(*) FROM " + esitlemeTablosu) > 0;
                }
                return true;
            }
            catch (Exception ex)
            {
                if (ts != null) ts.Uyarilar.Add(etiket + ": okunamadı (" + ex.Message + "). Tarayıcıyı kapatıp yeniden tarayın.");
                return false;
            }
            finally { if (kopya != null) Veritabani.GeciciSil(kopya); }
        }

        /// <summary>
        /// Depo bir hesapla eşitleniyor mu? (sync_entities_metadata / autofill_sync_metadata dolu mu)
        /// Silmeden hemen önce asıl dosyada yeniden bakılır; okunamazsa güvenli tarafta kalıp "evet" der.
        /// </summary>
        internal static bool EsitlemeVar(Veritabani db)
        {
            try
            {
                foreach (var t in new[] { "sync_entities_metadata", "autofill_sync_metadata" })
                    if (db.TabloVar(t) && db.Sayi("SELECT COUNT(*) FROM " + t) > 0) return true;
                return false;
            }
            catch { return true; }
        }

        /// <summary>Local State dosyasından profile.info_cache bölümü.</summary>
        static JsonNesne InfoCacheOku(string localStatePath)
        {
            try
            {
                string metin = GuvenliOku(localStatePath);
                if (metin == null) return null;
                return Al(Al(Json.Oku(metin) as JsonNesne, "profile"), "info_cache");
            }
            catch { return null; }
        }

        /// <summary>Tarayıcı açıkken de okunur; paylaşımlı açılamazsa geçici kopyadan okunur.</summary>
        static string GuvenliOku(string yol)
        {
            try
            {
                using (var fs = new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var sr = new StreamReader(fs))
                    return sr.ReadToEnd();
            }
            catch
            {
                string gecici = Veritabani.GeciciDosyaAdi(".tmp");
                try { Veritabani.Kopyala(yol, gecici); return File.ReadAllText(gecici); }
                catch { return null; }
                finally { try { File.Delete(gecici); } catch { } }
            }
        }

        static JsonNesne Al(JsonNesne d, string anahtar)
        {
            return d == null ? null : d.Al(anahtar) as JsonNesne;
        }

        static string Deger(JsonNesne d, string anahtar)
        {
            object v = d == null ? null : d.Al(anahtar);
            return v == null ? null : v.ToString();
        }
    }

    public static class Firefox
    {
        /// <summary>Profildeki Google çerezlerinin alan adları (tanıma C# tarafında; tarama ve silme aynısını kullanır).</summary>
        internal static List<string> GoogleHostlari(Veritabani db)
        {
            var liste = new List<string>();
            if (!db.TabloVar("moz_cookies")) return liste;
            foreach (var s in db.Sorgu("SELECT DISTINCT host FROM moz_cookies"))
                if (s.Length > 0 && Ortak.GoogleAlanAdiMi(s[0])) liste.Add(s[0]);
            return liste;
        }

        /// <summary>logins.json içindeki giriş listesi (yoksa null).</summary>
        internal static List<object> Girisler(JsonNesne kok)
        {
            return kok == null ? null : kok.Al("logins") as List<object>;
        }

        internal static bool GoogleGirisiMi(object giris)
        {
            var d = giris as JsonNesne;
            var h = d == null ? null : d.Al("hostname") as string;
            return h != null && Ortak.GoogleAdresiMi(h);
        }

        static readonly Regex SyncDeseni = new Regex(@"user_pref\(\s*""services\.sync\.username""\s*,\s*""([^""]*)""", RegexOptions.Compiled);

        /// <summary>Profilde Firefox Sync oturumu açık mı? (prefs.js içinde services.sync.username dolu)</summary>
        internal static bool SyncAcik(string profil)
        {
            string prefs = Path.Combine(profil, "prefs.js");
            if (!File.Exists(prefs)) return false;
            try
            {
                string metin;
                using (var fs = new FileStream(prefs, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var sr = new StreamReader(fs))
                    metin = sr.ReadToEnd();
                var m = SyncDeseni.Match(metin);
                return m.Success && m.Groups[1].Value.Trim().Length > 0;
            }
            catch { return true; } // okunamazsa güvenli taraf: açık say
        }

        static int CerezSay(TaramaSonucu ts, string cookiesDb, string etiket)
        {
            if (!File.Exists(cookiesDb)) return 0;
            string kopya = null;
            try
            {
                kopya = Veritabani.GeciciKopya(cookiesDb);
                using (var db = new Veritabani(kopya))
                {
                    int toplam = 0;
                    foreach (var h in GoogleHostlari(db))
                        toplam += db.Sayi("SELECT COUNT(*) FROM moz_cookies WHERE host=?", h);
                    return toplam;
                }
            }
            catch (Exception ex)
            {
                ts.Uyarilar.Add(etiket + ": çerezler okunamadı (" + ex.Message + "). Firefox'u kapatıp yeniden tarayın.");
                return -1;
            }
            finally { if (kopya != null) Veritabani.GeciciSil(kopya); }
        }

        static int GirisSay(TaramaSonucu ts, string loginsJson, string etiket)
        {
            if (!File.Exists(loginsJson)) return 0;
            try
            {
                var girisler = Girisler(Json.Oku(File.ReadAllText(loginsJson)) as JsonNesne);
                return girisler == null ? 0 : girisler.Count(GoogleGirisiMi);
            }
            catch (Exception ex)
            {
                ts.Uyarilar.Add(etiket + ": kayıtlı girişler okunamadı (" + ex.Message + ").");
                return -1;
            }
        }

        /// <summary>
        /// Tek Firefox profili. Sync açıksa çerezler ayrı (silinebilir), kayıtlı girişler ayrı ve kilitli satır olur.
        /// </summary>
        internal static void ProfilTara(TaramaSonucu ts, string windowsHesabi, string prof)
        {
            string etiket = "Firefox · " + Path.GetFileName(prof);
            int cerez = Math.Max(0, CerezSay(ts, Path.Combine(prof, "cookies.sqlite"), etiket));
            int giris = Math.Max(0, GirisSay(ts, Path.Combine(prof, "logins.json"), etiket));
            if (cerez + giris == 0) return;
            if (!SyncAcik(prof))
            {
                ts.Bulgular.Add(new Bulgu
                {
                    Tur = BulguTuru.FirefoxGoogle, Tarayici = "Firefox", WindowsHesabi = windowsHesabi,
                    ProfilAdi = Path.GetFileName(prof), Konum = prof, SurecAdi = "firefox", Adet = cerez + giris,
                    Ayrinti = cerez + " Google çerezi, " + giris + " kayıtlı Google girişi"
                });
                return;
            }
            if (cerez > 0)
                ts.Bulgular.Add(new Bulgu
                {
                    Tur = BulguTuru.FirefoxGoogle, Tarayici = "Firefox", WindowsHesabi = windowsHesabi,
                    ProfilAdi = Path.GetFileName(prof), Konum = prof, SurecAdi = "firefox", Adet = cerez, FirefoxSyncAcik = true,
                    Ayrinti = cerez + " Google çerezi (Firefox Sync açık: kayıtlı girişlere dokunulmaz)"
                });
            if (giris > 0)
                ts.Bulgular.Add(new Bulgu
                {
                    Tur = BulguTuru.FirefoxGoogle, Tarayici = "Firefox", WindowsHesabi = windowsHesabi,
                    ProfilAdi = Path.GetFileName(prof), Konum = prof, SurecAdi = "firefox", Adet = giris,
                    FirefoxSyncAcik = true, Kilitli = true, Esitleniyor = true,
                    Ayrinti = giris + " kayıtlı Google girişi · " + Ortak.FirefoxSyncKilidi
                });
        }

        public static void Tara(TaramaSonucu ts)
        {
            foreach (var kullanici in Ortak.KullaniciKlasorleri())
            {
                string windowsHesabi = Path.GetFileName(kullanici);
                string kok = Path.Combine(kullanici, @"AppData\Roaming\Mozilla\Firefox\Profiles");
                try
                {
                    if (!Directory.Exists(kok)) continue;
                    foreach (var prof in Directory.GetDirectories(kok)) ProfilTara(ts, windowsHesabi, prof);
                }
                catch (Exception ex) { ts.Uyarilar.Add("Firefox (" + windowsHesabi + "): " + ex.Message); }
            }
        }
    }

    public static class KimlikYoneticisi
    {
        [StructLayout(LayoutKind.Sequential)]
        struct CREDENTIAL
        {
            public int Flags;
            public int Type;
            public IntPtr TargetName;
            public IntPtr Comment;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
            public int CredentialBlobSize;
            public IntPtr CredentialBlob;   // gizli değer: bilerek okunmaz
            public int Persist;
            public int AttributeCount;
            public IntPtr Attributes;
            public IntPtr TargetAlias;
            public IntPtr UserName;
        }

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool CredEnumerate(string filtre, int bayrak, out int sayi, out IntPtr kayitlar);

        [DllImport("advapi32.dll")]
        static extern void CredFree(IntPtr tampon);

        /// <summary>Bu Windows kullanıcısının kimlik kayıtlarından Google/Gmail ile ilgili olanlar.</summary>
        public static void Tara(TaramaSonucu ts)
        {
            int say;
            IntPtr dizi;
            if (!CredEnumerate(null, 0x1, out say, out dizi)) // 0x1: tüm kimlik kayıtları
            {
                int hata = Marshal.GetLastWin32Error();
                if (hata != 1168) ts.Uyarilar.Add("Windows kimlik bilgileri okunamadı (kod " + hata + ").");
                return;
            }
            try
            {
                var isaretciler = new IntPtr[say];
                Marshal.Copy(dizi, isaretciler, 0, say);
                foreach (var p in isaretciler)
                {
                    var c = (CREDENTIAL)Marshal.PtrToStructure(p, typeof(CREDENTIAL));
                    string hedef = c.TargetName != IntPtr.Zero ? Marshal.PtrToStringUni(c.TargetName) : "";
                    string kullanici = c.UserName != IntPtr.Zero ? Marshal.PtrToStringUni(c.UserName) : "";
                    string metin = (hedef + " " + kullanici).ToLowerInvariant();
                    if (!metin.Contains("gmail") && !metin.Contains("google")) continue;

                    bool ms = hedef.IndexOf("MicrosoftAccount", StringComparison.OrdinalIgnoreCase) >= 0;
                    ts.Bulgular.Add(new Bulgu
                    {
                        Tur = BulguTuru.KimlikBilgisi, Eposta = Ortak.EpostaBul(kullanici) ?? Ortak.EpostaBul(hedef),
                        Tarayici = "Windows", WindowsHesabi = Environment.UserName, ProfilAdi = "Kimlik Bilgileri",
                        Konum = hedef, KimlikTur = c.Type, MicrosoftHesabi = ms, Adet = 1,
                        Ayrinti = hedef + (ms ? " · Microsoft hesabı" : "")
                    });
                }
            }
            finally { CredFree(dizi); }
        }
    }

    public static class Tarayici
    {
        public static TaramaSonucu TumunuTara()
        {
            Veritabani.EskiGecicileriTemizle();
            var ts = new TaramaSonucu();
            try { Tarayici_Chromium.Tara(ts); } catch (Exception ex) { ts.Uyarilar.Add("Tarayıcı taraması: " + ex.Message); }
            try { Firefox.Tara(ts); } catch (Exception ex) { ts.Uyarilar.Add("Firefox taraması: " + ex.Message); }
            try { KimlikYoneticisi.Tara(ts); } catch (Exception ex) { ts.Uyarilar.Add("Kimlik taraması: " + ex.Message); }

            var sirali = ts.Bulgular.OrderBy(b => (int)b.Tur).ThenBy(b => b.Eposta ?? "~")
                .ThenBy(b => b.Tarayici).ThenBy(b => b.ProfilAdi).ThenBy(b => b.Konum).ToList();
            ts.Bulgular.Clear();
            ts.Bulgular.AddRange(sirali);
            return ts;
        }
    }
}
