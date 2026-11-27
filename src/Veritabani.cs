using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace GmailTemizle
{
    public class VeritabaniHatasi : Exception
    {
        public VeritabaniHatasi(string mesaj) : base(mesaj) { }
    }

    /// <summary>
    /// Windows'un kendi winsqlite3.dll'i ile en küçük SQLite erişimi; ek dosya gerekmez.
    /// Yalnız düz metin sütunlar (adres, kullanıcı adı, alan adı) okunur ve silinir; şifre blokları okunmaz.
    /// Her hata istisna olarak bildirilir: kilitli bir veritabanında silme "başarılı" görünmez.
    /// </summary>
    public sealed class Veritabani : IDisposable
    {
        const string DLL = "winsqlite3.dll";
        const int OK = 0, ROW = 100, DONE = 101;
        static readonly IntPtr GECICI = new IntPtr(-1); // SQLITE_TRANSIENT: SQLite metni kendine kopyalar

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        static extern int sqlite3_open16([MarshalAs(UnmanagedType.LPWStr)] string dosya, out IntPtr db);
        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        static extern int sqlite3_prepare16_v2(IntPtr db, [MarshalAs(UnmanagedType.LPWStr)] string sql, int n, out IntPtr stmt, out IntPtr kuyruk);
        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        static extern int sqlite3_step(IntPtr stmt);
        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        static extern int sqlite3_column_count(IntPtr stmt);
        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        static extern IntPtr sqlite3_column_text16(IntPtr stmt, int i);
        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        static extern int sqlite3_finalize(IntPtr stmt);
        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        static extern int sqlite3_close(IntPtr db);
        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        static extern int sqlite3_bind_text16(IntPtr stmt, int i, [MarshalAs(UnmanagedType.LPWStr)] string deger, int n, IntPtr yokEden);
        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        static extern int sqlite3_changes(IntPtr db);
        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        static extern int sqlite3_busy_timeout(IntPtr db, int ms);
        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        static extern IntPtr sqlite3_errmsg16(IntPtr db);

        /// <summary>Kilitli veritabanında en çok bu kadar beklenir (ms).</summary>
        public static int BeklemeMs = 3000;

        IntPtr db;

        public Veritabani(string yol)
        {
            if (sqlite3_open16(yol, out db) != OK)
            {
                string m = Mesaj();
                Kapat();
                throw new VeritabaniHatasi("Veritabanı açılamadı: " + m);
            }
            sqlite3_busy_timeout(db, BeklemeMs);
        }

        string Mesaj()
        {
            if (db == IntPtr.Zero) return "bilinmeyen hata";
            IntPtr p = sqlite3_errmsg16(db);
            return p == IntPtr.Zero ? "bilinmeyen hata" : Marshal.PtrToStringUni(p);
        }

        IntPtr Hazirla(string sql, string[] parametreler)
        {
            IntPtr stmt, kuyruk;
            if (sqlite3_prepare16_v2(db, sql, -1, out stmt, out kuyruk) != OK)
                throw new VeritabaniHatasi(Mesaj());
            for (int i = 0; i < parametreler.Length; i++)
                sqlite3_bind_text16(stmt, i + 1, parametreler[i], -1, GECICI);
            return stmt;
        }

        /// <summary>SELECT çalıştırır; her satır metin dizisi olarak döner.</summary>
        public List<string[]> Sorgu(string sql, params string[] parametreler)
        {
            var sonuc = new List<string[]>();
            IntPtr stmt = Hazirla(sql, parametreler);
            try
            {
                int r;
                while ((r = sqlite3_step(stmt)) == ROW)
                {
                    int n = sqlite3_column_count(stmt);
                    var satir = new string[n];
                    for (int c = 0; c < n; c++)
                    {
                        IntPtr p = sqlite3_column_text16(stmt, c);
                        satir[c] = p == IntPtr.Zero ? null : Marshal.PtrToStringUni(p);
                    }
                    sonuc.Add(satir);
                }
                if (r != DONE) throw new VeritabaniHatasi(Mesaj());
            }
            finally { sqlite3_finalize(stmt); }
            return sonuc;
        }

        /// <summary>INSERT/UPDATE/DELETE/PRAGMA çalıştırır; etkilenen satır sayısını döndürür.</summary>
        public int Calistir(string sql, params string[] parametreler)
        {
            IntPtr stmt = Hazirla(sql, parametreler);
            try
            {
                int r = sqlite3_step(stmt);
                while (r == ROW) r = sqlite3_step(stmt); // satır döndüren PRAGMA'lar
                if (r != DONE) throw new VeritabaniHatasi(Mesaj());
                return sqlite3_changes(db);
            }
            finally { sqlite3_finalize(stmt); }
        }

        /// <summary>Tek sayı döndüren sorgu (COUNT gibi).</summary>
        public int Sayi(string sql, params string[] parametreler)
        {
            var r = Sorgu(sql, parametreler);
            int n;
            return r.Count > 0 && r[0].Length > 0 && int.TryParse(r[0][0], out n) ? n : 0;
        }

        public bool TabloVar(string ad)
        {
            return Sayi("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name=?", ad) > 0;
        }

        public List<string> Sutunlar(string tablo)
        {
            var liste = new List<string>();
            foreach (var satir in Sorgu("PRAGMA table_info(\"" + tablo.Replace("\"", "") + "\")"))
                if (satir.Length > 1) liste.Add(satir[1]);
            return liste;
        }

        void Kapat()
        {
            if (db != IntPtr.Zero) { sqlite3_close(db); db = IntPtr.Zero; }
        }

        public void Dispose() { Kapat(); }

        // ---------------- Geçici kopyalar ----------------

        const string OnEk = "vht_";
        static readonly Regex EskiGecici = new Regex(@"^(vht_[0-9a-f]{32}\.(db|tmp)(-wal|-journal|-shm)?|ht_[0-9a-f]{32}\.db(-wal|-journal|-shm)?|ls_[0-9a-f]{32}\.tmp)$", RegexOptions.IgnoreCase);

        public static string GeciciDosyaAdi(string uzanti)
        {
            return Path.Combine(Path.GetTempPath(), OnEk + Guid.NewGuid().ToString("N") + uzanti);
        }

        /// <summary>Tarayıcı açıkken de okunabilmesi için veritabanının (ve -wal/-journal) geçici kopyası.</summary>
        public static string GeciciKopya(string dbYolu)
        {
            string hedef = GeciciDosyaAdi(".db");
            try
            {
                Kopyala(dbYolu, hedef);
                foreach (var ek in new[] { "-wal", "-journal" })
                    if (File.Exists(dbYolu + ek)) { try { Kopyala(dbYolu + ek, hedef + ek); } catch { } }
                return hedef;
            }
            catch { GeciciSil(hedef); throw; }
        }

        /// <summary>Önce normal kopya; dosya başka programda açıksa paylaşımlı okumayla kopyalar.</summary>
        public static void Kopyala(string kaynak, string hedef)
        {
            try { File.Copy(kaynak, hedef, true); return; }
            catch (IOException) { }
            using (var g = new FileStream(kaynak, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var c = new FileStream(hedef, FileMode.Create, FileAccess.Write))
                g.CopyTo(c);
        }

        public static void GeciciSil(string hedef)
        {
            foreach (var ek in new[] { "", "-wal", "-journal", "-shm" })
                try { if (File.Exists(hedef + ek)) File.Delete(hedef + ek); } catch { }
        }

        /// <summary>Program yarıda kapandıysa önceki çalışmadan kalan geçici kopyaları siler.</summary>
        public static void EskiGecicileriTemizle()
        {
            try
            {
                foreach (var f in Directory.GetFiles(Path.GetTempPath()))
                {
                    if (!EskiGecici.IsMatch(Path.GetFileName(f))) continue;
                    try { if (File.GetLastWriteTimeUtc(f) < DateTime.UtcNow.AddMinutes(-10)) File.Delete(f); } catch { }
                }
            }
            catch { }
        }
    }
}
