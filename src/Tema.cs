using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace GmailTemizle
{
    /// <summary>
    /// VERIDEO "B3 Loş" görünümü: lacivert çerçeve (üst bant, pencere başlıkları, durum çubuğu) içinde
    /// parlamayan gri-mavi içerik. Renkler VERIDEO tokens.css ile birebir aynıdır (VERIDEO konsolu ve
    /// VERIDEO Ağ Envanteri ile aynı takım). Pencereler renkleri yalnız buradan alır.
    /// </summary>
    public static class Tema
    {
        static Color H(string s) { return ColorTranslator.FromHtml(s); }

        // ---- Çerçeve (lacivert) ----
        public static readonly Color Lacivert = H("#0f1e36");
        public static readonly Color LacivertYuzey = H("#1c3150");
        public static readonly Color LacivertYuzeyUst = H("#25406a");
        public static readonly Color LacivertCizgi = H("#5d7194");
        public static readonly Color CerceveYazi = H("#f2f5fa");
        public static readonly Color CerceveYazi2 = H("#dbe3ef");
        public static readonly Color CerceveYazi3 = H("#a9b8cd");

        // ---- İçerik (Loş) ----
        public static readonly Color Zemin = H("#c5ccd6");
        public static readonly Color Krom = H("#c9d0d9");
        public static readonly Color Panel = H("#d3d9e1");
        public static readonly Color PanelGomuk = H("#cbd2da");
        public static readonly Color Yuzey = H("#dde2e8");
        public static readonly Color YuzeyUst = H("#ccd6e3");
        public static readonly Color YuzeySecili = H("#bccbe0");
        public static readonly Color SatirUst = H("#cbd2db");
        public static readonly Color Alan = H("#e3e7ec");
        public static readonly Color Cizgi = H("#b4bdc9");
        public static readonly Color CizgiYumusak = H("#c2c9d3");
        public static readonly Color CizgiGuclu = H("#636e7e");
        public static readonly Color Yazi = H("#141b26");
        public static readonly Color Yazi2 = H("#2f3948");
        public static readonly Color Yazi3 = H("#434d5e");
        public static readonly Color Yazi4 = H("#4b5667");
        public static readonly Color Birincil = H("#174fb0");
        public static readonly Color BirincilUst = H("#123f8f");
        public static readonly Color Tehlike = H("#a22233");
        public static readonly Color TehlikeUst = H("#8a1a29");
        public static readonly Color Tamam = H("#1d7f50");
        public static readonly Color TamamYazi = H("#0d5c3b");
        public static readonly Color TamamYumusak = H("#bfdcca");
        public static readonly Color Uyari = H("#a36200");
        public static readonly Color UyariYazi = H("#7a4800");
        public static readonly Color UyariYumusak = H("#e6d2ab");
        public static readonly Color Kritik = H("#bb2d3d");
        public static readonly Color KritikYazi = H("#9c1f30");
        public static readonly Color KritikYumusak = H("#e5c3c8");
        public static readonly Color Bilgi = H("#2a5fbf");
        public static readonly Color BilgiYazi = H("#1a4a9c");
        public static readonly Color BilgiYumusak = H("#c2d0ea");

        /// <summary>Ekran ölçeği (96 dpi = 1). Program dpi farkında çalışır; sabit ölçüler P() ile büyütülür.</summary>
        public static readonly float Olcek = OlcekBul();

        static float OlcekBul()
        {
            try { using (var g = Graphics.FromHwnd(IntPtr.Zero)) return Math.Max(1f, g.DpiX / 96f); }
            catch { return 1f; }
        }

        public static int P(int deger) { return (int)Math.Round(deger * Olcek); }

        // Segoe UI: Windows'un arayüz yazı tipi (VERIDEO konsoluyla aynı); Consolas: yol ve adres gibi sabit genişlikli metin
        public static Font Normal(float pt) { return new Font("Segoe UI", pt); }
        public static Font Kalin(float pt) { return new Font("Segoe UI Semibold", pt); }
        public static Font Es(float pt) { return new Font("Consolas", pt); }

        public enum DugmeTuru { Birincil, Tehlike, Ikincil, Cerceve }

        /// <summary>VERIDEO düğmesi: düz, ince kenarlı; birincil mavi, tehlikeli kırmızı, ikincil açık, çerçevede lacivert.</summary>
        public static Button Dugme(string metin, DugmeTuru tur)
        {
            var f = Kalin(9.75f);
            var b = new Button
            {
                Text = metin, FlatStyle = FlatStyle.Flat, Font = f, Cursor = Cursors.Hand, UseVisualStyleBackColor = false,
                UseMnemonic = false, TextAlign = ContentAlignment.MiddleCenter
            };
            b.Size = new Size(Math.Max(P(104), TextRenderer.MeasureText(metin, f).Width + P(36)), P(34));

            Color arka, yazi, kenar, ust;
            switch (tur)
            {
                case DugmeTuru.Birincil: arka = Birincil; yazi = Color.White; kenar = Birincil; ust = BirincilUst; break;
                case DugmeTuru.Tehlike: arka = Tehlike; yazi = Color.White; kenar = Tehlike; ust = TehlikeUst; break;
                case DugmeTuru.Cerceve: arka = LacivertYuzey; yazi = CerceveYazi; kenar = LacivertCizgi; ust = LacivertYuzeyUst; break;
                default: arka = Yuzey; yazi = Yazi; kenar = CizgiGuclu; ust = YuzeyUst; break;
            }
            Action uygula = delegate
            {
                bool cerceve = tur == DugmeTuru.Cerceve;
                b.BackColor = b.Enabled ? arka : (cerceve ? Lacivert : Krom);
                b.ForeColor = b.Enabled ? yazi : (cerceve ? LacivertCizgi : Yazi4);
                b.FlatAppearance.BorderColor = b.Enabled ? kenar : (cerceve ? LacivertYuzey : Cizgi);
            };
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = ust;
            b.FlatAppearance.MouseDownBackColor = ust;
            b.EnabledChanged += delegate { uygula(); };
            uygula();
            return b;
        }

        static Image logo;
        static Icon simge;

        /// <summary>VERIDEO logosu (beyaz yazılı; lacivert bant için çizilmiş).</summary>
        public static Image Logo()
        {
            if (logo == null) logo = KaynakResim("logo.png");
            return logo;
        }

        public static Icon Simge()
        {
            if (simge == null)
            {
                try
                {
                    using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
                        if (s != null) simge = new Icon(s);
                }
                catch { }
            }
            return simge;
        }

        static Image KaynakResim(string ad)
        {
            try
            {
                var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(ad);
                if (s == null) return null;
                var ms = new MemoryStream(); // resim yaşadıkça akış açık kalmalı
                s.CopyTo(ms);
                s.Dispose();
                return Image.FromStream(ms);
            }
            catch { return null; }
        }

        /// <summary>Her pencerenin ortak ayarları.</summary>
        public static void Hazirla(Form f)
        {
            f.AutoScaleMode = AutoScaleMode.None; // ölçüler P() ile elle büyütülür (çift büyütme olmasın)
            f.Font = Normal(9.75f);
            f.BackColor = Zemin;
            f.ForeColor = Yazi;
            var s = Simge();
            if (s != null) f.Icon = s;
        }

        /// <summary>Lacivert marka bandı: logo | ince çizgi | başlık ve alt yazı (Ağ Envanteri kurulum bandıyla aynı düzen).</summary>
        public static Panel Bant(string baslik, string altYazi, int yukseklik)
        {
            int h = P(yukseklik);
            var bant = new Panel { Dock = DockStyle.Top, Height = h, BackColor = Lacivert };
            int logoY = (h - P(40)) / 2;
            var logoKutu = new PictureBox
            {
                Image = Logo(), SizeMode = PictureBoxSizeMode.Zoom, Location = new Point(P(22), logoY),
                Size = new Size(P(150), P(40)), BackColor = Lacivert
            };
            var cizgi = new Panel { Location = new Point(P(188), logoY + P(2)), Size = new Size(Math.Max(1, P(1)), P(36)), BackColor = LacivertCizgi };
            var lb = new Label { Text = baslik, Font = Kalin(14f), ForeColor = Color.White, AutoSize = true, BackColor = Lacivert, UseMnemonic = false };
            bant.Controls.Add(logoKutu);
            bant.Controls.Add(cizgi);
            bant.Controls.Add(lb);
            int x = P(202);
            if (string.IsNullOrEmpty(altYazi))
            {
                lb.Location = new Point(x, (h - lb.PreferredHeight) / 2);
            }
            else
            {
                var la = new Label { Text = altYazi, Font = Normal(9f), ForeColor = CerceveYazi3, AutoSize = true, BackColor = Lacivert, UseMnemonic = false };
                int y = (h - lb.PreferredHeight - la.PreferredHeight) / 2;
                lb.Location = new Point(x, y);
                la.Location = new Point(x + P(2), y + lb.PreferredHeight);
                bant.Controls.Add(la);
            }
            return bant;
        }

        /// <summary>Pencere başlık şeridi (VERIDEO pencere başlıkları gibi lacivert).</summary>
        public static Panel PencereBasligi(string baslik)
        {
            var p = new Panel { Dock = DockStyle.Top, Height = P(46), BackColor = Lacivert };
            var l = new Label { Text = baslik, Font = Kalin(11f), ForeColor = Color.White, AutoSize = true, BackColor = Lacivert, UseMnemonic = false };
            l.Location = new Point(P(20), (P(46) - l.PreferredHeight) / 2);
            p.Controls.Add(l);
            return p;
        }

        /// <summary>1 piksellik ayırıcı çizgi.</summary>
        public static Panel Ayirici(DockStyle yer, Color renk)
        {
            return new Panel { Dock = yer, Height = 1, Width = 1, BackColor = renk };
        }
    }
}
