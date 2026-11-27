using System;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace GmailTemizle
{
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            // Derin tarayıcı önbellek klasörleri 260 karakteri aşabilir: .NET'in uzun yol desteğini aç.
            // Dosya işlemlerinden önce yapılmalı.
            try
            {
                AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling", false);
                AppContext.SetSwitch("Switch.System.IO.BlockLongPaths", false);
            }
            catch { }

            bool liste = args.Any(a => a.Equals("/liste", StringComparison.OrdinalIgnoreCase));
            bool oztest = args.Any(a => a.Equals("/oztest", StringComparison.OrdinalIgnoreCase));
            if (oztest) { KonsolHazirla(); return OzTest.Calistir(); }
            if (liste) { KonsolHazirla(); return MetinRaporu(); }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
            {
                try
                {
                    OnayPenceresi.Bilgi(null, "Beklenmeyen hata",
                        "Program bir hatayla karşılaştı ama açık kalıyor. Hiçbir şey yarıda silinmedi.\r\n\r\n" + e.Exception.Message);
                }
                catch { }
            };
            Application.Run(new AnaPencere());
            return 0;
        }

        static void KonsolHazirla()
        {
            try { Console.OutputEncoding = new UTF8Encoding(false); } catch { } // pencereli sürümde konsol olmayabilir
        }

        /// <summary>/liste: pencere açmadan tarar ve yazar. Hiçbir şey silmez.</summary>
        static int MetinRaporu()
        {
            Console.WriteLine(Urun.Ad + " " + Urun.Surum + " — tarama (hiçbir şey silinmez)");
            var ts = Tarayici.TumunuTara();
            int no = 0;
            foreach (var b in ts.Bulgular)
                Console.WriteLine(string.Format("[{0,2}] {1,-17} {2,-34} {3} · {4}", ++no, b.Tur, b.Eposta ?? "-",
                    b.Tarayici + " · " + b.ProfilAdi, b.Ayrinti));
            foreach (var u in ts.Uyarilar) Console.WriteLine("UYARI: " + u);
            Console.WriteLine("Toplam: " + ts.Bulgular.Count + " kayıt, " + ts.Uyarilar.Count + " uyarı.");
            return 0;
        }
    }
}
