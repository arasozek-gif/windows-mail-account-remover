using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace GmailTemizle
{
    /// <summary>
    /// VERIDEO görünümlü onay ve bilgi penceresi: lacivert başlık, kısa açıklama, kaydırılabilir liste,
    /// sarı uyarı kutuları, alt düğme şeridi. Tehlikeli işlemde Enter "Vazgeç"e basar.
    /// </summary>
    public class OnayPenceresi : Form
    {
        readonly FlowLayoutPanel akis;
        readonly Panel ust, alt;
        readonly List<Label> etiketler = new List<Label>();
        readonly List<Label> kutular = new List<Label>();
        TextBox liste;

        public OnayPenceresi(string baslik, string giris, IList<string> satirlar, IList<string> uyarilar, IList<string> notlar,
            string tamamMetni, bool tehlike, bool vazgecVar)
        {
            Tema.Hazirla(this);
            BackColor = Tema.Panel;
            Text = baslik;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(Tema.P(660), Tema.P(320));

            ust = Tema.PencereBasligi(baslik);
            alt = new Panel { Dock = DockStyle.Bottom, Height = Tema.P(62), BackColor = Tema.Krom };
            alt.Controls.Add(Tema.Ayirici(DockStyle.Top, Tema.Cizgi));
            akis = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true,
                Padding = new Padding(Tema.P(24), Tema.P(18), Tema.P(24), Tema.P(8)), BackColor = Tema.Panel
            };

            if (!string.IsNullOrEmpty(giris)) Ekle(Etiket(giris, Tema.Kalin(10.5f), Tema.Yazi), Tema.P(12));
            if (satirlar != null && satirlar.Count > 0)
            {
                liste = new TextBox
                {
                    Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.FixedSingle, BackColor = Tema.Yuzey,
                    ForeColor = Tema.Yazi2, Font = Tema.Normal(9.5f), Text = string.Join("\r\n", satirlar), TabStop = false,
                    ScrollBars = ScrollBars.Vertical, WordWrap = true
                };
                int satirYuk = TextRenderer.MeasureText("Ağ", liste.Font).Height;
                liste.Height = Math.Min(Math.Max(satirlar.Count, 2), 11) * satirYuk + Tema.P(10);
                liste.Margin = new Padding(0, 0, 0, Tema.P(12));
                akis.Controls.Add(liste);
            }
            if (uyarilar != null)
                foreach (var u in uyarilar) Ekle(Kutu(u, Tema.UyariYumusak, Tema.Uyari, Tema.UyariYazi), Tema.P(8));
            if (notlar != null)
                foreach (var n in notlar) Ekle(Etiket(n, Tema.Normal(9.25f), Tema.Yazi3), Tema.P(6));

            var tamam = Tema.Dugme(tamamMetni, tehlike ? Tema.DugmeTuru.Tehlike : Tema.DugmeTuru.Birincil);
            tamam.DialogResult = DialogResult.OK;
            alt.Controls.Add(tamam);
            Button vazgec = null;
            if (vazgecVar)
            {
                vazgec = Tema.Dugme("Vazgeç", Tema.DugmeTuru.Ikincil);
                vazgec.DialogResult = DialogResult.Cancel;
                alt.Controls.Add(vazgec);
            }
            alt.Layout += delegate
            {
                int x = alt.ClientSize.Width - Tema.P(20), y = (alt.ClientSize.Height - tamam.Height) / 2;
                if (vazgec != null) { vazgec.Location = new Point(x - vazgec.Width, y); x = vazgec.Left - Tema.P(10); }
                tamam.Location = new Point(x - tamam.Width, y);
            };
            AcceptButton = tehlike && vazgec != null ? (IButtonControl)vazgec : tamam;
            CancelButton = vazgec != null ? (IButtonControl)vazgec : tamam;

            Controls.Add(akis);
            Controls.Add(alt);
            Controls.Add(ust);

            Load += delegate { Boyutla(); };
            Shown += delegate { (tehlike && vazgec != null ? (Control)vazgec : tamam).Focus(); };
        }

        /// <summary>Kısa bilgi penceresi.</summary>
        public static void Bilgi(IWin32Window sahip, string baslik, string metin)
        {
            using (var p = new OnayPenceresi(baslik, metin, null, null, null, "Tamam", false, false)) p.ShowDialog(sahip);
        }

        void Ekle(Label l, int altBosluk)
        {
            l.Margin = new Padding(0, 0, 0, altBosluk);
            akis.Controls.Add(l);
        }

        Label Etiket(string metin, Font f, Color renk)
        {
            var l = new Label { Text = metin, Font = f, ForeColor = renk, AutoSize = true, BackColor = Color.Transparent, UseMnemonic = false };
            etiketler.Add(l);
            return l;
        }

        /// <summary>Solunda renkli şerit olan açıklama kutusu (uyarı).</summary>
        Label Kutu(string metin, Color arka, Color serit, Color yazi)
        {
            var l = new Label
            {
                Text = metin, AutoSize = false, BackColor = arka, ForeColor = yazi, Font = Tema.Normal(9.25f), UseMnemonic = false,
                Padding = new Padding(Tema.P(14), Tema.P(7), Tema.P(10), Tema.P(7))
            };
            l.Paint += (s, e) =>
            {
                using (var b = new SolidBrush(serit)) e.Graphics.FillRectangle(b, 0, 0, Tema.P(3), ((Control)s).Height);
            };
            kutular.Add(l);
            return l;
        }

        /// <summary>Genişliğe göre satırları kırar ve pencere yüksekliğini içeriğe göre ayarlar.</summary>
        void Boyutla()
        {
            int en = akis.ClientSize.Width - akis.Padding.Horizontal - Tema.P(2);
            foreach (var l in etiketler) l.MaximumSize = new Size(en, 0);
            foreach (var l in kutular)
            {
                var olcu = TextRenderer.MeasureText(l.Text, l.Font, new Size(en - l.Padding.Horizontal, 0), TextFormatFlags.WordBreak);
                l.Size = new Size(en, olcu.Height + l.Padding.Vertical);
            }
            if (liste != null)
            {
                // Yükseklik: kaydırılan satırlar dahil gerçek metin yüksekliği, en çok 12 satır (fazlası kaydırılır)
                liste.Width = en;
                int ic = en - SystemInformation.VerticalScrollBarWidth - Tema.P(8);
                int metin = TextRenderer.MeasureText(liste.Text, liste.Font, new Size(ic, 0),
                    TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height;
                liste.Height = Math.Min(metin, liste.Font.Height * 12) + Tema.P(10);
            }
            akis.PerformLayout();

            int icerik = akis.Padding.Vertical;
            foreach (Control c in akis.Controls) icerik += c.Height + c.Margin.Vertical;
            int sinir = Screen.FromControl(this).WorkingArea.Height - Tema.P(80);
            ClientSize = new Size(ClientSize.Width, Math.Min(ust.Height + icerik + alt.Height, sinir));
            if (Owner != null) CenterToParent(); else CenterToScreen();
        }
    }
}
