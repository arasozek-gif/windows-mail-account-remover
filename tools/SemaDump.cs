using System;
using GmailTemizle;

// Yalnizca gelistirme icin: verilen DB dosyalarindaki tablolari ve sutunlari yazar.
class SemaDump
{
    static void Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        foreach (var yol in args)
        {
            Console.WriteLine("===== " + yol + " =====");
            try
            {
                using (var db = new Veritabani(yol))
                {
                    var tablolar = db.Sorgu("SELECT name FROM sqlite_master WHERE type='table' ORDER BY name");
                    foreach (var t in tablolar)
                    {
                        string ad = t[0];
                        var sut = db.Sutunlar(ad);
                        var say = db.Sorgu("SELECT COUNT(*) FROM \"" + ad + "\"");
                        string n = say.Count > 0 ? say[0][0] : "?";
                        Console.WriteLine("  " + ad + " (" + n + " satir): " + string.Join(", ", sut));
                    }
                }
            }
            catch (Exception ex) { Console.WriteLine("  HATA: " + ex.Message); }
            Console.WriteLine();
        }
    }
}
