using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;

namespace GmailTemizle
{
    /// <summary>
    /// Öz-test (/oztest). Silme mantığını geçici bir klasörde, sahte verilerle ve bu bilgisayardaki gerçek tarayıcı
    /// dosyalarının KOPYALARIYLA dener; tarayıcıların asıl dosyalarına dokunmaz. Kimlik testi yalnız kendi
    /// oluşturduğu deneme kaydını yazar ve siler.
    /// </summary>
    public static class OzTest
    {
        static int gecen, kalan;
        static string kok;
        const string YokSurec = "vht-olmayan-surec";

        class Atla : Exception { public Atla(string m) : base(m) { } }

        public static int Calistir()
        {
            Console.WriteLine(Urun.Ad + " " + Urun.Surum + " — öz-test");
            Console.WriteLine();
            kok = Path.Combine(Path.GetTempPath(), "vht_oztest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(kok);
            try
            {
                Calis("E-posta ayıklama ve Google alan adı tanıma", EpostaVeAlanAdi);
                Calis("Gmail sayımı büyük harf ve boşluk farkını birleştirir", GmailSayimi);
                Calis("Şifre silme: harf/boşluk farkı dahil hepsi + bağlı kayıtlar", SifreSilme);
                Calis("Gerçek şifre depolarının kopyasında silme", GercekSifreDepolari);
                Calis("Otomatik doldurma ve adres kartı silme", OtomatikSilme);
                Calis("Gerçek Web Data kopyasında silme", GercekWebData);
                Calis("Kilitli veritabanında silme başarısız sayılır", KilitliVeritabani);
                Calis("Hesapla eşitlenen kayıtlar silinmez (Chromium + Firefox Sync)", EsitlenenDepoKorunur);
                Calis("Firefox: yalnız Google çerez ve girişleri silinir", FirefoxSilme);
                Calis("Local State: yalnız seçilen profil çıkar, gerisi korunur", LocalStateSentetik);
                Calis("Gerçek Local State kopyası veri kaybetmeden yazılır", GercekLocalState);
                Calis("Profil klasörü silme (salt okunur ve 260+ karakter yol)", ProfilKlasoru);
                Calis("Yedek: silmeden önce dosyanın kopyası alınır", Yedekleme);
                Calis("Başka programda açık dosya kopyalanabilir", AcikDosyaKopyasi);
                Calis("Windows kimlik kaydı: oluştur, bul, sil", KimlikTuruTesti);
                Calis("Bu bilgisayarda tarama hatasız çalışır (yalnız okur)", GercekTarama);
            }
            finally { try { SilmeMotoru.KlasorSil(kok); } catch { } }
            Console.WriteLine();
            Console.WriteLine(gecen + "/" + (gecen + kalan) + " test geçti.");
            return kalan;
        }

        static void Calis(string ad, Func<string> test)
        {
            try
            {
                string not = test();
                gecen++;
                Console.WriteLine("✓ " + ad + (string.IsNullOrEmpty(not) ? "" : "  (" + not + ")"));
            }
            catch (Atla a) { gecen++; Console.WriteLine("– " + ad + "  (atlandı: " + a.Message + ")"); }
            catch (Exception ex) { kalan++; Console.WriteLine("✗ " + ad + "  →  " + ex.Message); }
        }

        static void Dogrula(bool kosul, string mesaj) { if (!kosul) throw new Exception(mesaj); }

        static void Esit(object beklenen, object bulunan, string ne)
        {
            if (!object.Equals(beklenen, bulunan)) throw new Exception(ne + ": beklenen " + (beklenen ?? "null") + ", bulunan " + (bulunan ?? "null"));
        }

        static string Yol(string ad) { return Path.Combine(kok, ad); }

        static JsonNesne JsonOku(string yol) { return GmailTemizle.Json.Oku(File.ReadAllText(yol)) as JsonNesne; }

        static JsonNesne Dal(JsonNesne n, string anahtar) { return n.Al(anahtar) as JsonNesne; }

        // ---------------- Testler ----------------

        static string EpostaVeAlanAdi()
        {
            Esit("ali@gmail.com", Ortak.EpostaBul("MicrosoftAccount:target=SSO_POP_User:user=Ali@Gmail.com"), "e-posta");
            Esit(null, Ortak.EpostaBul("LegacyGeneric:target=git:https://github.com"), "e-posta olmayan metin");
            foreach (var h in new[] { ".google.com", "accounts.google.com", "google.com.tr", ".youtube.com", "mail.google.com", "www.google.co.uk", "gmail.com" })
                Dogrula(Ortak.GoogleAlanAdiMi(h), h + " Google sayılmadı");
            foreach (var h in new[] { "notgoogle.com", "googleapis.com", "example.com", "google.evil.example.com", "mygmail.com" })
                Dogrula(!Ortak.GoogleAlanAdiMi(h), h + " yanlışlıkla Google sayıldı");
            Dogrula(Ortak.GoogleAdresiMi("https://accounts.google.com/signin"), "Google adresi tanınmadı");
            Dogrula(!Ortak.GoogleAdresiMi("https://notgoogle.com/login"), "sahte adres Google sayıldı");
            return null;
        }

        static string GmailSayimi()
        {
            string db = Yol("sayim.db");
            using (var v = new Veritabani(db))
            {
                v.Calistir("CREATE TABLE logins (id INTEGER PRIMARY KEY, username_value VARCHAR)");
                foreach (var u in new[] { "A@Gmail.com", " a@gmail.com ", "a@gmail.com", "b@googlemail.com", "c@hotmail.com", "x@gmail.com.evil.net", "@gmail.com" })
                    v.Calistir("INSERT INTO logins (username_value) VALUES (?)", u);
            }
            Dictionary<string, int> s; bool esit;
            Dogrula(Tarayici_Chromium.GmailSay(null, db, "test", Tarayici_Chromium.SifreKaynaklari, "sync_entities_metadata", out s, out esit), "okunamadı");
            Esit(2, s.Count, "adres sayısı");
            Esit(3, s["a@gmail.com"], "a@gmail.com kaydı");
            Esit(1, s["b@googlemail.com"], "b@googlemail.com kaydı");
            Esit(false, esit, "eşitleme");
            return null;
        }

        static string SifreSilme()
        {
            string db = Yol("login.db");
            using (var v = new Veritabani(db))
            {
                v.Calistir("CREATE TABLE logins (id INTEGER PRIMARY KEY AUTOINCREMENT, origin_url VARCHAR, username_value VARCHAR, password_value BLOB)");
                v.Calistir("CREATE TABLE insecure_credentials (parent_id INTEGER REFERENCES logins ON UPDATE CASCADE ON DELETE CASCADE DEFERRABLE INITIALLY DEFERRED, insecurity_type INTEGER NOT NULL)");
                v.Calistir("CREATE TABLE password_notes (id INTEGER PRIMARY KEY AUTOINCREMENT, parent_id INTEGER NOT NULL REFERENCES logins ON UPDATE CASCADE ON DELETE CASCADE DEFERRABLE INITIALLY DEFERRED, key VARCHAR NOT NULL)");
                v.Calistir("CREATE TABLE stats (origin_domain VARCHAR, username_value VARCHAR)");
                string[] adlar = { "Ali@Gmail.com", "ali@gmail.com ", "ali@gmail.com", "veli@gmail.com" };
                for (int i = 0; i < adlar.Length; i++)
                {
                    v.Calistir("INSERT INTO logins (origin_url, username_value) VALUES (?, ?)", "https://site" + i + ".com", adlar[i]);
                    v.Calistir("INSERT INTO insecure_credentials (parent_id, insecurity_type) VALUES (?, 1)", (i + 1).ToString());
                    v.Calistir("INSERT INTO password_notes (parent_id, key) VALUES (?, 'not')", (i + 1).ToString());
                }
                v.Calistir("INSERT INTO stats VALUES ('site0.com', 'ALI@gmail.com')");
            }
            var r = SilmeMotoru.ChromiumSifreSil(new Bulgu { Tur = BulguTuru.ChromiumSifre, Eposta = "ali@gmail.com", Konum = db, SurecAdi = YokSurec, Tarayici = "Test" }, new SilmeBaglami());
            Dogrula(r.Basarili, r.Mesaj);
            Dogrula(r.Mesaj.StartsWith("3 "), "mesaj: " + r.Mesaj);
            using (var v = new Veritabani(db))
            {
                Esit(1, v.Sayi("SELECT COUNT(*) FROM logins"), "kalan şifre");
                Esit("veli@gmail.com", v.Sorgu("SELECT username_value FROM logins")[0][0], "kalan adres");
                Esit(1, v.Sayi("SELECT COUNT(*) FROM insecure_credentials"), "bağlı uyarı kaydı");
                Esit(1, v.Sayi("SELECT COUNT(*) FROM password_notes"), "bağlı not");
                Esit(0, v.Sayi("SELECT COUNT(*) FROM stats"), "istatistik");
            }
            return null;
        }

        /// <summary>Bu kullanıcının Chromium tarayıcılarındaki verilen adlı dosyalar (yalnız okunur, kopyalanır).</summary>
        static List<string> GercekDosyalar(params string[] adlar)
        {
            var liste = new List<string>();
            string yerel = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            foreach (var ud in new[] { @"Google\Chrome\User Data", @"Microsoft\Edge\User Data", @"BraveSoftware\Brave-Browser\User Data" })
            {
                string kokYol = Path.Combine(yerel, ud);
                if (!Directory.Exists(kokYol)) continue;
                foreach (var prof in Directory.GetDirectories(kokYol))
                    foreach (var ad in adlar)
                        if (File.Exists(Path.Combine(prof, ad))) liste.Add(Path.Combine(prof, ad));
            }
            return liste;
        }

        static string KopyaAl(string kaynak, string ad)
        {
            string hedef = Yol(ad);
            Veritabani.Kopyala(kaynak, hedef);
            foreach (var ek in new[] { "-wal", "-journal" })
                if (File.Exists(kaynak + ek)) Veritabani.Kopyala(kaynak + ek, hedef + ek);
            return hedef;
        }

        static string GercekSifreDepolari()
        {
            int denenen = 0, silinen = 0, korunan = 0;
            foreach (var kaynak in GercekDosyalar("Login Data", "Login Data For Account"))
            {
                string kopya = KopyaAl(kaynak, "gercek_login_" + denenen + ".db");
                denenen++;
                Dictionary<string, int> s; bool esit;
                if (!Tarayici_Chromium.GmailSay(null, kopya, "test", Tarayici_Chromium.SifreKaynaklari, "sync_entities_metadata", out s, out esit) || s.Count == 0) continue;
                var en = s.OrderByDescending(x => x.Value).First();
                int once, fkOnce;
                using (var v = new Veritabani(kopya)) { once = v.Sayi("SELECT COUNT(*) FROM logins"); fkOnce = v.Sorgu("PRAGMA foreign_key_check").Count; }
                // Bulgu'ya eşitleme bilgisi bilerek verilmez: motor asıl dosyaya bakıp kendisi reddetmeli
                var r = SilmeMotoru.ChromiumSifreSil(new Bulgu { Tur = BulguTuru.ChromiumSifre, Eposta = en.Key, Konum = kopya, SurecAdi = YokSurec, Tarayici = "Test" }, new SilmeBaglami());
                if (esit)
                {
                    Dogrula(!r.Basarili, kaynak + ": eşitlenen depoda silme yapıldı");
                    using (var v = new Veritabani(kopya)) Esit(once, v.Sayi("SELECT COUNT(*) FROM logins"), kaynak + " eşitlenen depo değişmemeli");
                    korunan++;
                    continue;
                }
                Dogrula(r.Basarili, kaynak + ": " + r.Mesaj);
                using (var v = new Veritabani(kopya))
                {
                    Esit(once - en.Value, v.Sayi("SELECT COUNT(*) FROM logins"), kaynak + " kalan satır");
                    Esit(0, v.Sayi("SELECT COUNT(*) FROM logins WHERE lower(trim(username_value))=?", en.Key), "silinen adresten kalan");
                    Esit("ok", v.Sorgu("PRAGMA integrity_check")[0][0], "bütünlük");
                    Esit(fkOnce, v.Sorgu("PRAGMA foreign_key_check").Count, "bağlı kayıt tutarlılığı");
                }
                silinen += en.Value;
            }
            if (silinen == 0 && korunan == 0) throw new Atla("bu bilgisayarda Gmail'li şifre deposu yok");
            return denenen + " depo kopyası, " + silinen + " satır silindi ve doğrulandı, " + korunan + " eşitlenen depo reddedildi";
        }

        static string OtomatikSilme()
        {
            string db = Yol("web.db");
            using (var v = new Veritabani(db))
            {
                v.Calistir("CREATE TABLE autofill (name VARCHAR, value VARCHAR, value_lower VARCHAR, PRIMARY KEY (name, value))");
                v.Calistir("CREATE TABLE autocomplete (name VARCHAR, label VARCHAR, value VARCHAR, PRIMARY KEY (name, label, value))");
                v.Calistir("CREATE TABLE addresses (guid VARCHAR PRIMARY KEY, use_count INTEGER)");
                v.Calistir("CREATE TABLE address_type_tokens (guid VARCHAR, type INTEGER, value VARCHAR, PRIMARY KEY (guid, type))");
                v.Calistir("INSERT INTO autofill (name, value) VALUES ('email', 'Ali@Gmail.com'), ('email2', ' ali@gmail.com'), ('email', 'veli@gmail.com')");
                v.Calistir("INSERT INTO autocomplete (name, label, value) VALUES ('email', 'e', 'ALI@gmail.com')");
                v.Calistir("INSERT INTO addresses VALUES ('g1', 1), ('g2', 1)");
                v.Calistir("INSERT INTO address_type_tokens VALUES ('g1', 9, 'ali@gmail.com'), ('g1', 3, 'Ali Veli'), ('g2', 9, 'veli@gmail.com'), ('g2', 3, 'Veli')");
            }
            Dictionary<string, int> s; bool esit;
            Dogrula(Tarayici_Chromium.GmailSay(null, db, "test", Tarayici_Chromium.OtomatikKaynaklari, null, out s, out esit), "okunamadı");
            Esit(4, s["ali@gmail.com"], "taramada ali@gmail.com");
            Esit(2, s["veli@gmail.com"], "taramada veli@gmail.com");

            var r = SilmeMotoru.ChromiumOtomatikSil(new Bulgu { Tur = BulguTuru.ChromiumOtomatik, Eposta = "ali@gmail.com", Konum = db, SurecAdi = YokSurec, Tarayici = "Test" }, new SilmeBaglami());
            Dogrula(r.Basarili, r.Mesaj);
            using (var v = new Veritabani(db))
            {
                Esit(1, v.Sayi("SELECT COUNT(*) FROM autofill"), "kalan otomatik doldurma");
                Esit(0, v.Sayi("SELECT COUNT(*) FROM autocomplete"), "kalan autocomplete");
                Esit(1, v.Sayi("SELECT COUNT(*) FROM addresses"), "kalan adres kartı");
                Esit("g2", v.Sorgu("SELECT guid FROM addresses")[0][0], "korunan adres kartı");
                Esit(2, v.Sayi("SELECT COUNT(*) FROM address_type_tokens"), "kalan adres alanları");
            }
            return null;
        }

        static string GercekWebData()
        {
            int denenen = 0, silinen = 0, korunan = 0;
            foreach (var kaynak in GercekDosyalar("Web Data", "Account Web Data"))
            {
                string kopya = KopyaAl(kaynak, "gercek_web_" + denenen + ".db");
                denenen++;
                Dictionary<string, int> s; bool esit;
                if (!Tarayici_Chromium.GmailSay(null, kopya, "test", Tarayici_Chromium.OtomatikKaynaklari, "autofill_sync_metadata", out s, out esit) || s.Count == 0) continue;
                var en = s.OrderByDescending(x => x.Value).First();
                var r = SilmeMotoru.ChromiumOtomatikSil(new Bulgu { Tur = BulguTuru.ChromiumOtomatik, Eposta = en.Key, Konum = kopya, SurecAdi = YokSurec, Tarayici = "Test" }, new SilmeBaglami());
                if (esit)
                {
                    Dictionary<string, int> ayni; bool e2;
                    Dogrula(!r.Basarili, kaynak + ": eşitlenen depoda silme yapıldı");
                    Dogrula(Tarayici_Chromium.GmailSay(null, kopya, "test", Tarayici_Chromium.OtomatikKaynaklari, null, out ayni, out e2), "yeniden okunamadı");
                    Esit(en.Value, ayni.ContainsKey(en.Key) ? ayni[en.Key] : 0, kaynak + " eşitlenen depo değişmemeli");
                    korunan++;
                    continue;
                }
                Dogrula(r.Basarili, kaynak + ": " + r.Mesaj);
                Dictionary<string, int> sonra;
                Dogrula(Tarayici_Chromium.GmailSay(null, kopya, "test", Tarayici_Chromium.OtomatikKaynaklari, null, out sonra, out esit), "yeniden okunamadı");
                Dogrula(!sonra.ContainsKey(en.Key), "silinen adres hâlâ bulunuyor");
                using (var v = new Veritabani(kopya)) Esit("ok", v.Sorgu("PRAGMA integrity_check")[0][0], "bütünlük");
                silinen += en.Value;
            }
            if (silinen == 0 && korunan == 0) throw new Atla("bu bilgisayarda Gmail'li otomatik doldurma yok");
            return denenen + " dosya kopyası, " + silinen + " kayıt silindi ve doğrulandı, " + korunan + " eşitlenen dosya reddedildi";
        }

        /// <summary>
        /// Hesapla eşitlenen depolar: tarama kilitli işaretler, silme motoru reddeder, dosyalar bayt bayt aynı kalır.
        /// Firefox Sync açık profilde çerezler silinir, logins.json'a dokunulmaz.
        /// </summary>
        static string EsitlenenDepoKorunur()
        {
            // --- Chromium: eşitleme meta verisi dolu sahte profil ---
            string prof = Yol(@"esit\Default");
            Directory.CreateDirectory(prof);
            string login = Path.Combine(prof, "Login Data"), web = Path.Combine(prof, "Web Data");
            using (var v = new Veritabani(login))
            {
                v.Calistir("CREATE TABLE logins (id INTEGER PRIMARY KEY, username_value VARCHAR)");
                v.Calistir("CREATE TABLE sync_entities_metadata (storage_key INTEGER PRIMARY KEY, metadata VARCHAR NOT NULL)");
                v.Calistir("INSERT INTO logins (username_value) VALUES ('esit@gmail.com')");
                v.Calistir("INSERT INTO sync_entities_metadata VALUES (1, 'x')");
            }
            using (var v = new Veritabani(web))
            {
                v.Calistir("CREATE TABLE autofill (name VARCHAR, value VARCHAR)");
                v.Calistir("CREATE TABLE autofill_sync_metadata (model_type INTEGER, storage_key VARCHAR, value BLOB)");
                v.Calistir("INSERT INTO autofill VALUES ('email', 'esit@gmail.com')");
                v.Calistir("INSERT INTO autofill_sync_metadata VALUES (1, 'k', 'x')");
            }
            byte[] loginOnce = File.ReadAllBytes(login), webOnce = File.ReadAllBytes(web);

            var ts = new TaramaSonucu();
            Tarayici_Chromium.SatirTara(ts, "Test", "test", "Default", prof, YokSurec);
            Esit(2, ts.Bulgular.Count, "bulunan kayıt");
            foreach (var b in ts.Bulgular)
            {
                Dogrula(b.Kilitli && b.Esitleniyor, b.Tur + " kilitli işaretlenmedi");
                Dogrula(b.Ayrinti.Contains("satır olarak silinmez"), b.Tur + " açıklaması eksik: " + b.Ayrinti);
            }
            foreach (var r in SilmeMotoru.Sil(ts.Bulgular, new SilmeBaglami { YedekAl = true, YedekKlasoru = Yol("esit_yedek") }, null))
                Dogrula(!r.Basarili && r.Mesaj == Ortak.EsitlemeKilidi, "eşitlenen kayıt silindi ya da yanlış mesaj: " + r.Mesaj);
            Dogrula(File.ReadAllBytes(login).SequenceEqual(loginOnce), "Login Data değişti");
            Dogrula(File.ReadAllBytes(web).SequenceEqual(webOnce), "Web Data değişti");
            Dogrula(!Directory.Exists(Yol("esit_yedek")), "reddedilen kayıt için yedek alındı");

            // Kilit bilgisi taşımayan (eski taramadan kalma) kayıt da reddedilir: motor dosyaya yeniden bakar
            var eski = SilmeMotoru.ChromiumSifreSil(new Bulgu { Tur = BulguTuru.ChromiumSifre, Eposta = "esit@gmail.com", Konum = login, SurecAdi = YokSurec, Tarayici = "Test" }, new SilmeBaglami());
            Dogrula(!eski.Basarili, "kilit bilgisi olmayan kayıt silindi");
            Dogrula(File.ReadAllBytes(login).SequenceEqual(loginOnce), "Login Data değişti (2)");

            // --- Firefox Sync açık profil ---
            string ff = Yol("ff_sync");
            Directory.CreateDirectory(ff);
            File.WriteAllText(Path.Combine(ff, "prefs.js"), "// Mozilla User Preferences\r\nuser_pref(\"services.sync.username\", \"deneme@example.com\");\r\n");
            using (var v = new Veritabani(Path.Combine(ff, "cookies.sqlite")))
            {
                v.Calistir("CREATE TABLE moz_cookies (id INTEGER PRIMARY KEY, host TEXT, name TEXT)");
                v.Calistir("INSERT INTO moz_cookies (host, name) VALUES ('.google.com', 'SID'), ('example.com', 'a')");
            }
            string json = "{\"nextId\":3,\"logins\":[{\"id\":1,\"hostname\":\"https://accounts.google.com\"},{\"id\":2,\"hostname\":\"https://example.com\"}],\"version\":3}";
            File.WriteAllText(Path.Combine(ff, "logins.json"), json, new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(ff, "logins-backup.json"), json, new UTF8Encoding(false));
            Dogrula(Firefox.SyncAcik(ff), "Firefox Sync açık algılanmadı");

            var tf = new TaramaSonucu();
            Firefox.ProfilTara(tf, "test", ff);
            Esit(2, tf.Bulgular.Count, "Firefox kayıt sayısı (çerez + kilitli giriş)");
            var cerezB = tf.Bulgular.Single(b => !b.Kilitli);
            var girisB = tf.Bulgular.Single(b => b.Kilitli);
            Dogrula(girisB.Ayrinti.Contains("Firefox Sync açık"), "giriş açıklaması: " + girisB.Ayrinti);
            Dogrula(cerezB.Anahtar != girisB.Anahtar, "iki kaydın anahtarı aynı");
            foreach (var b in tf.Bulgular) b.SurecAdi = YokSurec;
            var sonuc = SilmeMotoru.Sil(tf.Bulgular, new SilmeBaglami(), null);
            Dogrula(sonuc.Single(r => r.Oge == cerezB).Basarili, "çerez silinemedi");
            Dogrula(!sonuc.Single(r => r.Oge == girisB).Basarili, "Sync açıkken giriş silme kabul edildi");
            using (var v = new Veritabani(Path.Combine(ff, "cookies.sqlite"))) Esit(0, Firefox.GoogleHostlari(v).Count, "kalan Google çerezi");
            Esit(json, File.ReadAllText(Path.Combine(ff, "logins.json")), "logins.json değişti");
            Esit(json, File.ReadAllText(Path.Combine(ff, "logins-backup.json")), "logins-backup.json değişti");

            // Sync kapalı (prefs.js'de ad boş) ise girişler eskisi gibi silinebilir
            File.WriteAllText(Path.Combine(ff, "prefs.js"), "user_pref(\"services.sync.username\", \"\");\r\n");
            Dogrula(!Firefox.SyncAcik(ff), "boş Sync adı açık sayıldı");
            return "Chromium 2 kayıt + Firefox girişleri reddedildi, dosyalar aynı";
        }

        static string KilitliVeritabani()
        {
            string db = Yol("kilit.db");
            using (var v = new Veritabani(db))
            {
                v.Calistir("CREATE TABLE logins (id INTEGER PRIMARY KEY, username_value VARCHAR)");
                v.Calistir("INSERT INTO logins (username_value) VALUES ('kilit@gmail.com')");
            }
            int eski = Veritabani.BeklemeMs;
            Veritabani.BeklemeMs = 300;
            try
            {
                using (var tutan = new Veritabani(db))
                {
                    tutan.Calistir("BEGIN EXCLUSIVE");
                    var b = new Bulgu { Tur = BulguTuru.ChromiumSifre, Eposta = "kilit@gmail.com", Konum = db, SurecAdi = YokSurec, Tarayici = "Test" };
                    var r = SilmeMotoru.Sil(new List<Bulgu> { b }, new SilmeBaglami(), null)[0];
                    Dogrula(!r.Basarili, "kilitliyken başarılı sayıldı: " + r.Mesaj);
                    tutan.Calistir("ROLLBACK");
                }
            }
            finally { Veritabani.BeklemeMs = eski; }
            using (var v = new Veritabani(db)) Esit(1, v.Sayi("SELECT COUNT(*) FROM logins"), "kayıt yerinde kalmalı");
            return null;
        }

        static string FirefoxSilme()
        {
            string prof = Yol("ff_profil");
            Directory.CreateDirectory(prof);
            using (var v = new Veritabani(Path.Combine(prof, "cookies.sqlite")))
            {
                v.Calistir("CREATE TABLE moz_cookies (id INTEGER PRIMARY KEY, host TEXT, name TEXT)");
                foreach (var h in new[] { ".google.com", "accounts.google.com", ".google.com.tr", ".youtube.com", "mail.google.com", "notgoogle.com", "example.com", ".googleapis.com" })
                    v.Calistir("INSERT INTO moz_cookies (host, name) VALUES (?, 'SID')", h);
            }
            string json = "{\"nextId\":5,\"logins\":[{\"id\":1,\"hostname\":\"https://accounts.google.com\",\"encryptedUsername\":\"QQ==\"},"
                        + "{\"id\":2,\"hostname\":\"https://example.com\",\"encryptedUsername\":\"Qg==\"},{\"id\":3,\"hostname\":\"https://notgoogle.com\"}],"
                        + "\"potentiallyVulnerablePasswords\":[],\"version\":3}";
            File.WriteAllText(Path.Combine(prof, "logins.json"), json, new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(prof, "logins-backup.json"), json, new UTF8Encoding(false));

            var r = SilmeMotoru.FirefoxGoogleSil(new Bulgu { Tur = BulguTuru.FirefoxGoogle, Konum = prof, SurecAdi = YokSurec, Tarayici = "Firefox" }, new SilmeBaglami());
            Dogrula(r.Basarili, r.Mesaj);
            using (var v = new Veritabani(Path.Combine(prof, "cookies.sqlite")))
            {
                Esit(3, v.Sayi("SELECT COUNT(*) FROM moz_cookies"), "kalan çerez");
                Esit(0, Firefox.GoogleHostlari(v).Count, "kalan Google çerezi");
            }
            foreach (var ad in new[] { "logins.json", "logins-backup.json" })
            {
                var kokJ = JsonOku(Path.Combine(prof, ad));
                var girisler = Firefox.Girisler(kokJ);
                Esit(2, girisler.Count, ad + " kalan giriş");
                Dogrula(!girisler.Any(Firefox.GoogleGirisiMi), ad + " içinde Google girişi kaldı");
                Esit("5", kokJ.Al("nextId").ToString(), ad + " nextId");
                Esit("3", kokJ.Al("version").ToString(), ad + " version");
                Esit("Qg==", ((JsonNesne)girisler[0]).Al("encryptedUsername"), ad + " korunan giriş");
            }
            return null;
        }

        static string LocalStateSentetik()
        {
            string ls = Yol("Local State");
            File.WriteAllText(ls, "{\"os_crypt\":{\"encrypted_key\":\"RFBBUEkBAAAA0Iyd3wEV0RGMegDAT8KX6w==\"},"
                + "\"profile\":{\"info_cache\":{\"Default\":{\"name\":\"Kişi 1\",\"user_name\":\"ali@gmail.com\"},\"Profile 1\":{\"name\":\"İş\",\"user_name\":\"\"}},"
                + "\"last_used\":\"Default\",\"profiles_order\":[\"Default\",\"Profile 1\"],\"last_active_profiles\":[\"Default\"]},"
                + "\"sayi\":13345678901234567890,\"ondalik\":1.7312345678901234e+12,\"liste\":[1,2,3],\"bos\":null,\"dogru\":true,"
                + "\"kacis\":\"a\\\"b\\\\c\\u00e7\\ud83d\\ude00\"}", new UTF8Encoding(false));
            string m = SilmeMotoru.LocalStateTemizle(ls, "Default");
            Dogrula(m.Contains("güncellendi"), "sonuç: " + m);
            var kokJ = JsonOku(ls);
            var profile = Dal(kokJ, "profile");
            var info = Dal(profile, "info_cache");
            Esit(1, info.Sayi, "kalan profil");
            Esit("İş", Dal(info, "Profile 1").Al("name"), "Türkçe profil adı");
            Esit("Profile 1", profile.Al("last_used"), "son kullanılan");
            Esit(1, ((List<object>)profile.Al("profiles_order")).Count, "profil sırası");
            Esit(0, ((List<object>)profile.Al("last_active_profiles")).Count, "son etkin profiller");
            Esit("RFBBUEkBAAAA0Iyd3wEV0RGMegDAT8KX6w==", Dal(kokJ, "os_crypt").Al("encrypted_key"), "şifreleme anahtarı");
            Esit("13345678901234567890", kokJ.Al("sayi").ToString(), "büyük sayı (ham)");
            Esit("1.7312345678901234e+12", kokJ.Al("ondalik").ToString(), "ondalık (ham)");
            Dogrula(kokJ.Var("bos") && kokJ.Al("bos") == null, "boş değer");
            Esit(true, kokJ.Al("dogru"), "mantıksal değer");
            Esit("a\"b\\cç\U0001F600", kokJ.Al("kacis"), "kaçışlı metin");
            return null;
        }

        /// <summary>
        /// Gerçek Local State kopyasına sahte bir profil eklenir, sonra silinir: dosya, eklenmeden önceki haliyle
        /// birebir aynı olmalı (başka hiçbir değer değişmemeli). Ayrıca bağımsız bir okuyucuyla anlamca karşılaştırılır.
        /// </summary>
        static string GercekLocalState()
        {
            string yerel = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            int n = 0;
            foreach (var ud in new[] { @"Google\Chrome\User Data", @"Microsoft\Edge\User Data", @"BraveSoftware\Brave-Browser\User Data" })
            {
                string kaynak = Path.Combine(yerel, ud, "Local State");
                if (!File.Exists(kaynak)) continue;
                string kopya = Yol("gercek_ls_" + n);
                Veritabani.Kopyala(kaynak, kopya);
                string asil = File.ReadAllText(kopya);
                string yazilmis = GmailTemizle.Json.Yaz(GmailTemizle.Json.Oku(asil));

                // Bağımsız okuyucu (.NET) ile anlamca aynı mı?
                var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                string fark = Fark(js.DeserializeObject(asil), js.DeserializeObject(yazilmis), "");
                Dogrula(fark == null, ud + " yeniden yazımda değişti: " + fark);

                // Sahte profil ekle, sonra sil: kalan dosya birebir aynı olmalı
                var kokJ = GmailTemizle.Json.Oku(asil) as JsonNesne;
                var profile = Dal(kokJ, "profile");
                var info = Dal(profile, "info_cache");
                Dogrula(info != null, ud + ": info_cache yok");
                var sahte = new JsonNesne();
                sahte.Ata("name", "Öz-test");
                sahte.Ata("user_name", "oztest@gmail.com");
                info.Ata("Profile 999", sahte);
                var sira = profile.Al("profiles_order") as List<object>;
                if (sira != null) sira.Add("Profile 999");
                File.WriteAllText(kopya, GmailTemizle.Json.Yaz(kokJ), new UTF8Encoding(false));
                string m = SilmeMotoru.LocalStateTemizle(kopya, "Profile 999");
                Dogrula(m.Contains("güncellendi"), ud + ": " + m);
                Dogrula(File.ReadAllText(kopya) == yazilmis, ud + ": sahte profil silindikten sonra dosya farklı");
                n++;
            }
            if (n == 0) throw new Atla("Chromium tarayıcısı yok");
            return n + " dosya birebir korundu";
        }

        /// <summary>İki JSON ağacını karşılaştırır; ilk farkın yolunu döndürür (aynıysa null).</summary>
        static string Fark(object a, object b, string yol)
        {
            var da = a as Dictionary<string, object>;
            var db = b as Dictionary<string, object>;
            if (da != null || db != null)
            {
                if (da == null || db == null || da.Count != db.Count) return yol;
                foreach (var kv in da)
                {
                    object v;
                    if (!db.TryGetValue(kv.Key, out v)) return yol + "/" + kv.Key;
                    var f = Fark(kv.Value, v, yol + "/" + kv.Key);
                    if (f != null) return f;
                }
                return null;
            }
            var la = a as object[];
            var lb = b as object[];
            if (la != null || lb != null)
            {
                if (la == null || lb == null || la.Length != lb.Length) return yol;
                for (int i = 0; i < la.Length; i++) { var f = Fark(la[i], lb[i], yol + "[" + i + "]"); if (f != null) return f; }
                return null;
            }
            return object.Equals(a, b) ? null : yol;
        }

        static string ProfilKlasoru()
        {
            string ud = Yol("UserData");
            string prof = Path.Combine(ud, "Profile 7");
            Directory.CreateDirectory(Path.Combine(prof, @"Cache\a"));
            string salt = Path.Combine(prof, @"Cache\a\salt-okunur.txt");
            File.WriteAllText(salt, "x");
            File.SetAttributes(salt, FileAttributes.ReadOnly);
            string uzun = prof;
            while (uzun.Length < 300) uzun = Path.Combine(uzun, "uzun-klasor-adi-0123456789");
            Directory.CreateDirectory(@"\\?\" + uzun);
            File.WriteAllText(@"\\?\" + Path.Combine(uzun, "derin.txt"), "d");

            string ls = Path.Combine(ud, "Local State");
            File.WriteAllText(ls, "{\"profile\":{\"info_cache\":{\"Default\":{\"name\":\"A\"},\"Profile 7\":{\"name\":\"B\",\"user_name\":\"b@gmail.com\"}},\"last_used\":\"Profile 7\"}}");
            var r = SilmeMotoru.ChromiumProfilSil(new Bulgu
            {
                Tur = BulguTuru.TarayiciProfili, Eposta = "b@gmail.com", Konum = prof, LocalStateYolu = ls, ProfilAnahtari = "Profile 7",
                SurecAdi = YokSurec, Tarayici = "Test", ProfilAdi = "B"
            }, new SilmeBaglami());
            Dogrula(r.Basarili, r.Mesaj);
            Dogrula(!Directory.Exists(prof) && !Directory.Exists(@"\\?\" + prof), "profil klasörü duruyor");
            var profile = Dal(JsonOku(ls), "profile");
            Esit(1, Dal(profile, "info_cache").Sayi, "kalan profil");
            Esit("Default", profile.Al("last_used"), "son kullanılan");
            return "en derin yol " + (uzun.Length + 10) + " karakter";
        }

        static string Yedekleme()
        {
            string db = Yol("yedek_kaynak.db");
            using (var v = new Veritabani(db))
            {
                v.Calistir("CREATE TABLE logins (id INTEGER PRIMARY KEY, username_value VARCHAR)");
                v.Calistir("INSERT INTO logins (username_value) VALUES ('y@gmail.com'), ('z@gmail.com')");
            }
            var bag = new SilmeBaglami { YedekAl = true, YedekKlasoru = Yol("yedekler") };
            var r = SilmeMotoru.ChromiumSifreSil(new Bulgu { Tur = BulguTuru.ChromiumSifre, Eposta = "y@gmail.com", Konum = db, SurecAdi = YokSurec, Tarayici = "Test" }, bag);
            Dogrula(r.Basarili, r.Mesaj);
            var yedek = Directory.GetFiles(bag.YedekKlasoru, "yedek_kaynak.db", SearchOption.AllDirectories);
            Esit(1, yedek.Length, "yedek dosyası");
            using (var v = new Veritabani(yedek[0])) Esit(2, v.Sayi("SELECT COUNT(*) FROM logins"), "yedekteki kayıt");
            using (var v = new Veritabani(db)) Esit(1, v.Sayi("SELECT COUNT(*) FROM logins"), "asıl dosyada kalan");
            return null;
        }

        static string AcikDosyaKopyasi()
        {
            string db = Yol("acik.db");
            using (var v = new Veritabani(db)) { v.Calistir("CREATE TABLE t (a)"); v.Calistir("INSERT INTO t VALUES (1)"); }
            using (new FileStream(db, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
            {
                string k = Veritabani.GeciciKopya(db);
                try { using (var v = new Veritabani(k)) Esit(1, v.Sayi("SELECT COUNT(*) FROM t"), "kopyadaki satır"); }
                finally { Veritabani.GeciciSil(k); }
            }
            return null;
        }

        // ---- Windows kimlik kaydı: yalnız bu testin kendi deneme kaydı ----

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct YAZ_KIMLIK
        {
            public int Flags;
            public int Type;
            public string TargetName;
            public string Comment;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
            public int CredentialBlobSize;
            public IntPtr CredentialBlob;
            public int Persist;
            public int AttributeCount;
            public IntPtr Attributes;
            public string TargetAlias;
            public string UserName;
        }

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool CredWrite(ref YAZ_KIMLIK kayit, int bayrak);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool CredDelete(string hedef, int tur, int bayrak);

        static string KimlikTuruTesti()
        {
            const string hedef = "VERIDEO-HesapTemizleyici-OzTest";
            byte[] deger = Encoding.Unicode.GetBytes("deneme");
            IntPtr p = Marshal.AllocHGlobal(deger.Length);
            try
            {
                Marshal.Copy(deger, 0, p, deger.Length);
                var k = new YAZ_KIMLIK { Type = 1, TargetName = hedef, UserName = "oztest.verideo@gmail.com", CredentialBlob = p, CredentialBlobSize = deger.Length, Persist = 2 };
                Dogrula(CredWrite(ref k, 0), "deneme kaydı yazılamadı (kod " + Marshal.GetLastWin32Error() + ")");

                var ts = new TaramaSonucu();
                KimlikYoneticisi.Tara(ts);
                var b = ts.Bulgular.FirstOrDefault(x => x.Konum != null && x.Konum.Contains(hedef));
                Dogrula(b != null, "tarama deneme kaydını bulamadı");
                Esit("oztest.verideo@gmail.com", b.Eposta, "adres");
                var r = SilmeMotoru.KimlikSil(b);
                Dogrula(r.Basarili, r.Mesaj);

                var ts2 = new TaramaSonucu();
                KimlikYoneticisi.Tara(ts2);
                Dogrula(!ts2.Bulgular.Any(x => x.Konum != null && x.Konum.Contains(hedef)), "silindikten sonra hâlâ var");
                return "hedef adı biçimi: " + b.Konum + ", tür " + b.KimlikTur;
            }
            finally
            {
                Marshal.FreeHGlobal(p);
                CredDelete(hedef, 1, 0); // test yarıda kaldıysa
            }
        }

        static string GercekTarama()
        {
            var ts = Tarayici.TumunuTara();
            return ts.Bulgular.Count + " kayıt, " + ts.Uyarilar.Count + " uyarı";
        }
    }
}
