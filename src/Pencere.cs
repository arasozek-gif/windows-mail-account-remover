using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace GmailTemizle
{
    /// <summary>
    /// Ana pencere, VERIDEO düzeninde: lacivert marka bandı, araç şeridi (adres seçimi), gruplu liste,
    /// günlük, eylem çubuğu ve lacivert durum çubuğu. Tarama ve silme arka planda çalışır.
    /// </summary>
    public class AnaPencere : Form
    {
        readonly DataGridView tablo;
        readonly ComboBox adresKutusu;
        readonly Button btnTara, btnIsaretle, btnKaldir, btnSil;
        readonly CheckBox cbYedek;
        readonly Label lblSecili, lblDurum, lblToplam;
        readonly TextBox gunluk;
        readonly Panel eylem;
        readonly Font grupYazisi = Tema.Kalin(9f);
        readonly Font bosYazi = Tema.Normal(10f);

        List<Bulgu> bulgular = new List<Bulgu>();
        readonly HashSet<Bulgu> secili = new HashSet<Bulgu>();
        string filtre;             // null: tüm adresler
        bool taraniyor, siliniyor, dolduruluyor;

        static readonly BulguTuru[] Sira =
        {
            BulguTuru.TarayiciProfili, BulguTuru.ChromiumSifre, BulguTuru.ChromiumOtomatik, BulguTuru.FirefoxGoogle, BulguTuru.KimlikBilgisi
        };

        const string IsaretleHepsi = "Görünenleri işaretle";
        const string IsaretleAdres = "Bu adrestekileri işaretle";

        static string GrupAdi(BulguTuru t)
        {
            switch (t)
            {
                case BulguTuru.TarayiciProfili: return "Tarayıcıda oturum açık hesaplar";
                case BulguTuru.ChromiumSifre: return "Kayıtlı şifreler — kullanıcı adı Gmail olanlar";
                case BulguTuru.ChromiumOtomatik: return "Otomatik doldurma ve adres kartları";
                case BulguTuru.FirefoxGoogle: return "Firefox — Google çerezleri ve girişleri";
                default: return "Windows kimlik bilgileri";
            }
        }

        class AdresSecenegi
        {
            public string Eposta;
            public string Metin;
            public override string ToString() { return Metin; }
        }

        public AnaPencere()
        {
            Tema.Hazirla(this);
            Text = Urun.Ad;
            StartPosition = FormStartPosition.CenterScreen;
            var alan = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Math.Min(Tema.P(1100), alan.Width - 40), Math.Min(Tema.P(740), alan.Height - 40));
            MinimumSize = new Size(Math.Min(Tema.P(860), alan.Width), Math.Min(Tema.P(560), alan.Height));

            // 1) Marka bandı
            var bant = Tema.Bant(Urun.KisaAd, "Gmail ve Microsoft hesap izlerini bulur. Siz seçip onaylamadan hiçbir şey silinmez.", 76);
            btnTara = Tema.Dugme("Yeniden tara", Tema.DugmeTuru.Cerceve);
            bant.Controls.Add(btnTara);
            bant.Layout += delegate
            {
                btnTara.Location = new Point(bant.ClientSize.Width - btnTara.Width - Tema.P(22), (bant.ClientSize.Height - btnTara.Height) / 2);
            };

            // 2) Araç şeridi: adres seçimi ve işaretleme
            var serit = new Panel { Dock = DockStyle.Top, Height = Tema.P(56), BackColor = Tema.Krom };
            var akis = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, WrapContents = false, BackColor = Tema.Krom,
                Padding = new Padding(Tema.P(18), Tema.P(11), Tema.P(8), 0)
            };
            var lblAdres = new Label
            {
                Text = "ADRES", AutoSize = true, Font = Tema.Kalin(8.25f), ForeColor = Tema.Yazi3,
                Margin = new Padding(0, Tema.P(9), Tema.P(8), 0)
            };
            adresKutusu = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Tema.Alan, ForeColor = Tema.Yazi,
                Font = Tema.Normal(9.75f), Width = Tema.P(340), Margin = new Padding(0, Tema.P(4), Tema.P(16), 0), MaxDropDownItems = 16
            };
            btnIsaretle = Tema.Dugme(IsaretleAdres, Tema.DugmeTuru.Ikincil); // genişlik uzun metne göre
            btnIsaretle.Text = IsaretleHepsi;
            btnIsaretle.Margin = new Padding(0, 0, Tema.P(8), 0);
            btnKaldir = Tema.Dugme("İşaretleri kaldır", Tema.DugmeTuru.Ikincil);
            btnKaldir.Margin = new Padding(0);
            akis.Controls.AddRange(new Control[] { lblAdres, adresKutusu, btnIsaretle, btnKaldir });
            lblToplam = new Label
            {
                Dock = DockStyle.Right, Width = Tema.P(200), TextAlign = ContentAlignment.MiddleRight, ForeColor = Tema.Yazi3,
                BackColor = Tema.Krom, Padding = new Padding(0, 0, Tema.P(20), 0), UseMnemonic = false
            };
            serit.Controls.Add(akis);
            serit.Controls.Add(lblToplam);
            serit.Controls.Add(Tema.Ayirici(DockStyle.Bottom, Tema.Cizgi));

            // 3) Liste
            tablo = new DataGridView
            {
                Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, BackgroundColor = Tema.Yuzey, GridColor = Tema.CizgiYumusak,
                RowHeadersVisible = false, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
                AllowUserToOrderColumns = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single, EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, ShowCellToolTips = true, StandardTab = true,
                ColumnHeadersHeight = Tema.P(36), Font = Tema.Normal(9.75f)
            };
            tablo.RowTemplate.Height = Tema.P(32);
            var hucre = tablo.DefaultCellStyle;
            hucre.BackColor = Tema.Yuzey;
            hucre.ForeColor = Tema.Yazi;
            hucre.SelectionBackColor = Tema.YuzeySecili;
            hucre.SelectionForeColor = Tema.Yazi;
            hucre.Padding = new Padding(Tema.P(6), 0, Tema.P(6), 0);
            hucre.WrapMode = DataGridViewTriState.False;
            var baslik = tablo.ColumnHeadersDefaultCellStyle;
            baslik.BackColor = Tema.Krom;
            baslik.ForeColor = Tema.Yazi2;
            baslik.SelectionBackColor = Tema.Krom;
            baslik.SelectionForeColor = Tema.Yazi2;
            baslik.Font = Tema.Kalin(9f);
            baslik.Padding = new Padding(Tema.P(6), 0, Tema.P(6), 0);

            var cSec = new DataGridViewCheckBoxColumn
            {
                HeaderText = "", Width = Tema.P(42), AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Resizable = DataGridViewTriState.False, FlatStyle = FlatStyle.Flat, SortMode = DataGridViewColumnSortMode.NotSortable
            };
            tablo.Columns.Add(cSec);
            tablo.Columns.Add(MetinSutunu("Hesap", 28));
            tablo.Columns.Add(MetinSutunu("Nerede", 32));
            tablo.Columns.Add(MetinSutunu("Ayrıntı", 40));

            var tabloKap = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, Padding = new Padding(Tema.P(18), Tema.P(14), Tema.P(18), Tema.P(10)) };
            var tabloCerceve = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Cizgi, Padding = new Padding(1) };
            tabloCerceve.Controls.Add(tablo);
            tabloKap.Controls.Add(tabloCerceve);

            // 4) Günlük
            var gunlukKap = new Panel { Dock = DockStyle.Bottom, Height = Tema.P(140), BackColor = Tema.Zemin, Padding = new Padding(Tema.P(18), 0, Tema.P(18), Tema.P(14)) };
            var gunlukBaslik = new Label
            {
                Text = "GÜNLÜK", Dock = DockStyle.Top, Height = Tema.P(22), Font = Tema.Kalin(8.25f), ForeColor = Tema.Yazi3,
                TextAlign = ContentAlignment.MiddleLeft
            };
            var gunlukCerceve = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Cizgi, Padding = new Padding(1) };
            var gunlukIc = new Panel { Dock = DockStyle.Fill, BackColor = Tema.PanelGomuk, Padding = new Padding(Tema.P(10), Tema.P(6), Tema.P(4), Tema.P(6)) };
            gunluk = new TextBox
            {
                Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None,
                BackColor = Tema.PanelGomuk, ForeColor = Tema.Yazi2, Font = Tema.Es(9f), TabStop = false
            };
            gunlukIc.Controls.Add(gunluk);
            gunlukCerceve.Controls.Add(gunlukIc);
            gunlukKap.Controls.Add(gunlukCerceve);
            gunlukKap.Controls.Add(gunlukBaslik);

            // 5) Eylem çubuğu
            eylem = new Panel { Dock = DockStyle.Bottom, Height = Tema.P(62), BackColor = Tema.Krom };
            eylem.Controls.Add(Tema.Ayirici(DockStyle.Top, Tema.Cizgi));
            cbYedek = new CheckBox
            {
                Text = "Silmeden önce yedek al  (Belgeler › VERIDEO Hesap Temizleyici Yedek)", AutoSize = true,
                ForeColor = Tema.Yazi, BackColor = Tema.Krom, UseMnemonic = false
            };
            lblSecili = new Label { AutoSize = true, ForeColor = Tema.Yazi2, BackColor = Tema.Krom, Font = Tema.Kalin(9.75f), UseMnemonic = false };
            btnSil = Tema.Dugme("Seçilenleri sil", Tema.DugmeTuru.Tehlike);
            eylem.Controls.Add(cbYedek);
            eylem.Controls.Add(lblSecili);
            eylem.Controls.Add(btnSil);
            eylem.Layout += delegate { EylemYerlestir(); };

            // 6) Durum çubuğu
            var durum = new Panel { Dock = DockStyle.Bottom, Height = Tema.P(28), BackColor = Tema.Lacivert };
            lblDurum = new Label
            {
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Tema.CerceveYazi2, BackColor = Tema.Lacivert,
                Font = Tema.Normal(9f), Padding = new Padding(Tema.P(14), 0, 0, 0), UseMnemonic = false
            };
            var lblSurum = new Label
            {
                Dock = DockStyle.Right, Width = Tema.P(320), TextAlign = ContentAlignment.MiddleRight, ForeColor = Tema.CerceveYazi3,
                BackColor = Tema.Lacivert, Font = Tema.Normal(9f), Padding = new Padding(0, 0, Tema.P(14), 0),
                Text = Urun.Ad + " · Sürüm " + Urun.Surum, UseMnemonic = false
            };
            durum.Controls.Add(lblDurum);
            durum.Controls.Add(lblSurum);

            // Yerleşim sırası: önce dolan alan, sonra içten dışa kenarlar
            Controls.Add(tabloKap);
            Controls.Add(gunlukKap);
            Controls.Add(serit);
            Controls.Add(eylem);
            Controls.Add(bant);
            Controls.Add(durum);

            btnTara.Click += delegate { Tara(); };
            btnIsaretle.Click += delegate { GorunenleriIsaretle(); };
            btnKaldir.Click += delegate { secili.Clear(); Doldur(); };
            btnSil.Click += delegate { Sil(); };
            adresKutusu.SelectedIndexChanged += delegate
            {
                if (dolduruluyor) return;
                var s = adresKutusu.SelectedItem as AdresSecenegi;
                filtre = s == null ? null : s.Eposta;
                Doldur();
            };
            tablo.CurrentCellDirtyStateChanged += delegate
            {
                if (tablo.IsCurrentCellDirty && tablo.CurrentCell is DataGridViewCheckBoxCell) tablo.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            tablo.DataError += (s, e) =>
            {
                e.ThrowException = false; // varsayılan hata kutusu açılmasın
                Log("Liste hatası (satır " + e.RowIndex + ", sütun " + e.ColumnIndex + "): " + (e.Exception == null ? "?" : e.Exception.Message));
            };
            tablo.CellValueChanged += TabloDegisti;
            tablo.CellClick += TabloTiklandi;
            tablo.KeyDown += TabloTus;
            tablo.CellPainting += GrupHucresiCiz;
            tablo.RowPostPaint += GrupSatiriYaz;
            tablo.Paint += BosListeYaz;

            Load += delegate
            {
                Log(Urun.Ad + " " + Urun.Surum + " açıldı. Şifreler okunmaz; yalnız işaretleyip onayladıklarınız silinir.");
                Tara();
            };
            FormClosing += Kapaniyor;
        }

        static DataGridViewTextBoxColumn MetinSutunu(string baslik, float agirlik)
        {
            return new DataGridViewTextBoxColumn
            {
                HeaderText = baslik, FillWeight = agirlik, ReadOnly = true, SortMode = DataGridViewColumnSortMode.NotSortable,
                MinimumWidth = Tema.P(90)
            };
        }

        // ---------------- Tarama ----------------

        void Tara()
        {
            if (taraniyor || siliniyor) return;
            taraniyor = true;
            var onceki = new HashSet<string>(secili.Select(b => b.Anahtar));
            lblDurum.Text = "Taranıyor…";
            Kilitle();
            var is_ = new Thread(() =>
            {
                TaramaSonucu ts = null;
                Exception hata = null;
                try { ts = Tarayici.TumunuTara(); }
                catch (Exception ex) { hata = ex; }
                Arayuzde(() => TaramaBitti(ts, hata, onceki));
            });
            is_.IsBackground = true;
            is_.Start();
        }

        void TaramaBitti(TaramaSonucu ts, Exception hata, HashSet<string> onceki)
        {
            taraniyor = false;
            if (ts == null) ts = new TaramaSonucu();
            bulgular = ts.Bulgular;
            secili.Clear();
            foreach (var b in bulgular) if (!b.Kilitli && onceki.Contains(b.Anahtar)) secili.Add(b); // silinemeyenler işaretli kalır
            AdresleriDoldur();
            Doldur();
            lblDurum.Text = bulgular.Count + " kayıt bulundu · " + DateTime.Now.ToString("HH:mm")
                + (ts.Uyarilar.Count > 0 ? " · " + ts.Uyarilar.Count + " uyarı, günlüğe bakın" : "");
            Log("Tarama bitti: " + bulgular.Count + " kayıt.");
            foreach (var u in ts.Uyarilar) Log("Uyarı: " + u);
            if (hata != null) Log("Hata: " + hata.Message);
            Kilitle();
        }

        void AdresleriDoldur()
        {
            dolduruluyor = true;
            adresKutusu.Items.Clear();
            adresKutusu.Items.Add(new AdresSecenegi { Eposta = null, Metin = "Tüm adresler  (" + bulgular.Count + " kayıt)" });
            foreach (var g in bulgular.Where(b => b.Eposta != null).GroupBy(b => b.Eposta).OrderByDescending(g => g.Count()).ThenBy(g => g.Key))
                adresKutusu.Items.Add(new AdresSecenegi { Eposta = g.Key, Metin = g.Key + "  (" + g.Count() + ")" });
            int sec = 0;
            for (int i = 0; i < adresKutusu.Items.Count; i++)
                if (((AdresSecenegi)adresKutusu.Items[i]).Eposta == filtre) { sec = i; break; }
            adresKutusu.SelectedIndex = sec;
            filtre = ((AdresSecenegi)adresKutusu.Items[sec]).Eposta;
            dolduruluyor = false;
        }

        bool Uygun(Bulgu b) { return filtre == null || b.Eposta == null || b.Eposta == filtre; }

        static string Hesap(Bulgu b)
        {
            if (b.Eposta != null) return b.Eposta;
            return b.Tur == BulguTuru.FirefoxGoogle ? "Google oturumu" : "—";
        }

        static string Nerede(Bulgu b, bool windowsAdi)
        {
            string ek = windowsAdi ? " · Windows: " + b.WindowsHesabi : "";
            switch (b.Tur)
            {
                case BulguTuru.KimlikBilgisi: return "Windows Kimlik Bilgileri" + ek;
                case BulguTuru.FirefoxGoogle: return "Firefox · " + b.ProfilAdi + ek;
                default: return b.Tarayici + " · " + b.ProfilAdi + ek;
            }
        }

        void Doldur()
        {
            dolduruluyor = true;
            tablo.SuspendLayout();
            tablo.Rows.Clear();
            bool cokKullanici = bulgular.Select(b => b.WindowsHesabi ?? "").Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1;
            foreach (var tur in Sira)
            {
                var ogeler = bulgular.Where(b => b.Tur == tur && Uygun(b)).ToList();
                if (ogeler.Count == 0) continue;

                // Grup başlığı: onay kutusu hücresi yerinde kalır (salt okunur), üstüne başlık çizilir.
                // Hücreyi metin hücresiyle değiştirmek DataGridView'de biçim hatası verir (sütunun boş değeri false).
                var grup = tablo.Rows[tablo.Rows.Add(false, "", "", "")];
                grup.Tag = tur;
                grup.ReadOnly = true;
                grup.DefaultCellStyle.BackColor = Tema.SatirUst;
                grup.DefaultCellStyle.SelectionBackColor = Tema.SatirUst;
                grup.DefaultCellStyle.SelectionForeColor = Tema.Yazi2;

                foreach (var b in ogeler)
                {
                    var r = tablo.Rows[tablo.Rows.Add(secili.Contains(b), Hesap(b), Nerede(b, cokKullanici), b.Ayrinti)];
                    r.Tag = b;
                    if (b.Kilitli)
                    {
                        // Hesaba etki etmemesi için işaretlenemez: gri, salt okunur, açıklama ipucunda
                        r.ReadOnly = true;
                        r.DefaultCellStyle.ForeColor = Tema.Yazi3;
                        r.DefaultCellStyle.SelectionForeColor = Tema.Yazi3;
                        r.Cells[3].Style.ForeColor = Tema.UyariYazi;
                        foreach (DataGridViewCell c in r.Cells) c.ToolTipText = b.Ayrinti;
                    }
                }
            }
            tablo.ResumeLayout();
            tablo.ClearSelection();
            tablo.CurrentCell = null;
            dolduruluyor = false;
            btnIsaretle.Text = filtre == null ? IsaretleHepsi : IsaretleAdres;
            SecimGuncelle();
        }

        // ---------------- İşaretleme ----------------

        void TabloDegisti(object s, DataGridViewCellEventArgs e)
        {
            if (dolduruluyor || e.RowIndex < 0 || e.ColumnIndex != 0) return;
            var row = tablo.Rows[e.RowIndex];
            var b = row.Tag as Bulgu;
            if (b == null) return;
            if (b.Kilitli) { secili.Remove(b); return; }
            if (Convert.ToBoolean(row.Cells[0].Value)) secili.Add(b); else secili.Remove(b);
            SecimGuncelle();
        }

        void TabloTiklandi(object s, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || taraniyor || siliniyor) return;
            var row = tablo.Rows[e.RowIndex];
            if (row.Tag is BulguTuru) { GrubuDegistir((BulguTuru)row.Tag); return; }
            if (e.ColumnIndex != 0 && row.Tag is Bulgu) Degistir(row); // satırın herhangi bir yerine tıklamak da işaretler
        }

        void TabloTus(object s, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Space || tablo.CurrentRow == null) return;
            if (tablo.CurrentCell != null && tablo.CurrentCell.ColumnIndex == 0) return; // onay kutusu kendisi işler
            if (tablo.CurrentRow.Tag is BulguTuru) GrubuDegistir((BulguTuru)tablo.CurrentRow.Tag);
            else if (tablo.CurrentRow.Tag is Bulgu) Degistir(tablo.CurrentRow);
            e.Handled = true;
        }

        static bool Isaretlenebilir(DataGridViewRow r)
        {
            var b = r.Tag as Bulgu;
            return b != null && !b.Kilitli;
        }

        void Degistir(DataGridViewRow row)
        {
            if (!Isaretlenebilir(row))
            {
                var b = row.Tag as Bulgu;
                if (b != null) Log("İşaretlenemez: " + SilmeMotoru.Etiket(b) + " — " + SilmeMotoru.Reddet(b));
                return;
            }
            row.Cells[0].Value = !Convert.ToBoolean(row.Cells[0].Value);
        }

        /// <summary>Grup başlığına tıklanınca: gruptakilerden işaretsiz varsa hepsini işaretler, yoksa hepsini kaldırır.</summary>
        void GrubuDegistir(BulguTuru tur)
        {
            var satirlar = tablo.Rows.Cast<DataGridViewRow>().Where(r => Isaretlenebilir(r) && ((Bulgu)r.Tag).Tur == tur).ToList();
            if (satirlar.Count == 0) return;
            bool hepsi = satirlar.All(r => Convert.ToBoolean(r.Cells[0].Value));
            foreach (var r in satirlar) r.Cells[0].Value = !hepsi;
        }

        void GorunenleriIsaretle()
        {
            foreach (DataGridViewRow r in tablo.Rows)
            {
                var b = r.Tag as Bulgu;
                if (b == null || b.Kilitli) continue;
                if (filtre == null || b.Eposta == filtre) r.Cells[0].Value = true;
            }
        }

        void SecimGuncelle()
        {
            int gizli = secili.Count(b => !Uygun(b));
            lblSecili.Text = secili.Count == 0 ? "Hiçbir kayıt işaretli değil"
                : secili.Count + " kayıt işaretli" + (gizli > 0 ? "  (" + gizli + " tanesi bu görünümde değil)" : "");
            lblToplam.Text = bulgular.Count + " kayıt";
            Kilitle();
            EylemYerlestir();
            tablo.Invalidate(); // grup başlıklarındaki sayılar
        }

        void Kilitle()
        {
            bool bos = !taraniyor && !siliniyor;
            btnTara.Enabled = bos;
            adresKutusu.Enabled = bos;
            btnIsaretle.Enabled = bos && bulgular.Count > 0;
            btnKaldir.Enabled = bos && secili.Count > 0;
            cbYedek.Enabled = bos;
            btnSil.Enabled = bos && secili.Count > 0;
            tablo.Enabled = bos;
            UseWaitCursor = !bos;
            tablo.Invalidate();
        }

        void EylemYerlestir()
        {
            int h = eylem.ClientSize.Height;
            cbYedek.Location = new Point(Tema.P(18), (h - cbYedek.Height) / 2);
            btnSil.Location = new Point(eylem.ClientSize.Width - btnSil.Width - Tema.P(18), (h - btnSil.Height) / 2);
            lblSecili.Location = new Point(btnSil.Left - lblSecili.Width - Tema.P(14), (h - lblSecili.Height) / 2);
        }

        // ---------------- Çizim: grup başlıkları ve boş liste ----------------

        void GrupHucresiCiz(object s, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || !(tablo.Rows[e.RowIndex].Tag is BulguTuru)) return;
            using (var b = new SolidBrush(Tema.SatirUst)) e.Graphics.FillRectangle(b, e.CellBounds);
            using (var p = new Pen(Tema.Cizgi))
                e.Graphics.DrawLine(p, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
            e.Handled = true;
        }

        void GrupSatiriYaz(object s, DataGridViewRowPostPaintEventArgs e)
        {
            var row = tablo.Rows[e.RowIndex];
            if (!(row.Tag is BulguTuru)) return;
            var tur = (BulguTuru)row.Tag;
            int toplam = bulgular.Count(b => b.Tur == tur && Uygun(b));
            int isaretli = bulgular.Count(b => b.Tur == tur && Uygun(b) && secili.Contains(b));
            string metin = GrupAdi(tur) + "   ·   " + toplam + (isaretli > 0 ? "  ·  " + isaretli + " işaretli" : "");
            var r = new Rectangle(e.RowBounds.Left + Tema.P(12), e.RowBounds.Top, e.RowBounds.Width - Tema.P(24), e.RowBounds.Height);
            TextRenderer.DrawText(e.Graphics, metin, grupYazisi, r, Tema.Yazi2,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        void BosListeYaz(object s, PaintEventArgs e)
        {
            if (tablo.Rows.Count > 0) return;
            string m = taraniyor ? "Taranıyor…"
                : bulgular.Count == 0 ? "Bu bilgisayarda Gmail ya da Google hesap izi bulunamadı."
                : "Bu adrese ait kayıt yok.";
            var r = tablo.ClientRectangle;
            r.Y += tablo.ColumnHeadersHeight;
            r.Height -= tablo.ColumnHeadersHeight;
            TextRenderer.DrawText(e.Graphics, m, bosYazi, r, Tema.Yazi3,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }

        // ---------------- Silme ----------------

        void Sil()
        {
            var secilenler = bulgular.Where(b => secili.Contains(b) && !b.Kilitli).ToList();
            if (secilenler.Count == 0) return;

            var satirlar = new List<string>();
            foreach (var tur in Sira)
            {
                var g = secilenler.Where(b => b.Tur == tur).ToList();
                if (g.Count == 0) continue;
                if (satirlar.Count > 0) satirlar.Add("");
                satirlar.Add(GrupAdi(tur) + "  (" + g.Count + ")");
                foreach (var b in g)
                    satirlar.Add("   •  " + Hesap(b) + "  —  " + Nerede(b, false) + "  —  " + b.Ayrinti);
            }

            var uyarilar = new List<string>();
            if (secilenler.Any(b => b.Tur == BulguTuru.TarayiciProfili))
                uyarilar.Add("Tarayıcı profili silinince o profildeki her şey gider: yer imleri, geçmiş, eklentiler ve o profildeki diğer şifreler.");
            var kapanacak = secilenler.Where(b => !string.IsNullOrEmpty(b.SurecAdi) && SilmeMotoru.TarayiciAcikMi(b.SurecAdi))
                                      .Select(b => b.Tarayici).Distinct().ToList();
            if (kapanacak.Count > 0)
                uyarilar.Add(string.Join(", ", kapanacak) + " şu an açık ve kapatılacak; açık sekmeler kapanır.");
            if (secilenler.Any(b => b.FirefoxSyncAcik))
                uyarilar.Add("Firefox Sync açık profillerde yalnız Google çerezleri silinir; kayıtlı girişlere hesaba etki etmemesi için dokunulmaz.");
            if (secilenler.Any(b => b.MicrosoftHesabi))
                uyarilar.Add("Microsoft hesabı kimlik kayıtları silinince Mağaza, OneDrive ve Outlook gibi uygulamalar yeniden oturum açmanızı isteyebilir.");
            int gizli = secilenler.Count(b => !Uygun(b));
            if (gizli > 0)
                uyarilar.Add(gizli + " işaretli kayıt şu anki adres görünümünde değil; onlar da silinecek.");

            var notlar = new List<string>
            {
                cbYedek.Checked ? "Silinmeden önce yedek alınacak: Belgeler › VERIDEO Hesap Temizleyici Yedek"
                                : "Yedek alınmayacak. Silinen kayıtlar geri getirilemez."
            };

            using (var onay = new OnayPenceresi("Silme onayı", secilenler.Count + " kayıt silinecek. Bu işlem geri alınamaz.",
                satirlar, uyarilar, notlar, "Sil", true, true))
            {
                if (onay.ShowDialog(this) != DialogResult.OK) { Log("Silme vazgeçildi."); return; }
            }

            siliniyor = true;
            Kilitle();
            lblDurum.Text = "Siliniyor…";
            Log("Silme başladı: " + secilenler.Count + " kayıt.");
            var bag = new SilmeBaglami
            {
                YedekAl = cbYedek.Checked,
                YedekKlasoru = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "VERIDEO Hesap Temizleyici Yedek", DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss"))
            };
            var is_ = new Thread(() =>
            {
                List<SilmeSonucu> sonuc;
                Exception hata = null;
                try { sonuc = SilmeMotoru.Sil(secilenler, bag, m => Arayuzde(() => Log(m))); }
                catch (Exception ex) { sonuc = new List<SilmeSonucu>(); hata = ex; }
                Arayuzde(() => SilmeBitti(sonuc, bag, hata));
            });
            is_.IsBackground = true;
            is_.Start();
        }

        void SilmeBitti(List<SilmeSonucu> sonuc, SilmeBaglami bag, Exception hata)
        {
            siliniyor = false;
            int ok = sonuc.Count(r => r.Basarili), hatali = sonuc.Count - ok;
            foreach (var r in sonuc) Log((r.Basarili ? "✓ " : "✗ ") + SilmeMotoru.Etiket(r.Oge) + " — " + r.Mesaj);
            if (hata != null) Log("Hata: " + hata.Message);
            Log("Silme bitti: " + ok + " başarılı, " + hatali + " başarısız.");

            var satirlar = sonuc.Select(r => (r.Basarili ? "✓  " : "✗  ") + SilmeMotoru.Etiket(r.Oge) + "\r\n      " + r.Mesaj).ToList();
            var uyarilar = new List<string>();
            if (hatali > 0) uyarilar.Add("Silinemeyen kayıtlar işaretli kalır. Nedeni listede yazıyor; çoğunlukla tarayıcı yeniden açılmıştır.");
            if (hata != null) uyarilar.Add("Beklenmeyen hata: " + hata.Message);
            var notlar = new List<string>();
            if (bag.YedekAl && Directory.Exists(bag.YedekKlasoru)) notlar.Add("Yedekler: " + bag.YedekKlasoru);
            notlar.Add("Liste yeniden taranıyor; silinen kayıtlar listeden kalkar.");
            string giris = hatali == 0 ? ok + " kayıt silindi." : ok + " kayıt silindi, " + hatali + " kayıt silinemedi.";
            using (var p = new OnayPenceresi("Silme tamamlandı", giris, satirlar, uyarilar, notlar, "Tamam", false, false))
                p.ShowDialog(this);

            Kilitle();
            Tara();
        }

        // ---------------- Yardımcılar ----------------

        void Kapaniyor(object s, FormClosingEventArgs e)
        {
            if (!siliniyor) return;
            e.Cancel = true;
            OnayPenceresi.Bilgi(this, "Silme sürüyor", "Silme işlemi bitmeden pencere kapatılamaz. Birkaç saniye içinde biter.");
        }

        /// <summary>Arka plandaki işten arayüzü güvenle günceller (pencere kapandıysa sessizce geçer).</summary>
        void Arayuzde(Action is_)
        {
            if (IsDisposed || Disposing || !IsHandleCreated) return;
            try { BeginInvoke(is_); }
            catch (InvalidOperationException) { } // ObjectDisposedException da bundan türer
        }

        void Log(string metin)
        {
            if (gunluk.TextLength > 0) gunluk.AppendText("\r\n");
            gunluk.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + metin);
        }
    }
}
