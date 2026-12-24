using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using RenkAvcilari.Modules;

namespace RenkAvcilari
{
    public partial class Form1 : Form
    {
        private OyunYoneticisi yonetici;
        private Timer sureTimer;
        private Timer animTimer;
        private Temizleyici secilenTemizleyici;
        private bool oyunBitti;
        private int seciliSeviye = 2;
        private int baslangicToplamKutu = 42;

        // Spider-Man temasını aç/kapat
        private bool spiderManTemasi = true;

        // Sabit arka plan (ışımalar, ağlar, orta çerçeve, örümcek) bir kez çizilip burada saklanır
        private Bitmap arkaPlanCache;

        // Üst bar
        private ComboBox seviyeCombo;
        private Button yeniOyunBtn;
        private bool yeniOyunHover;

        // Sol panel kartları
        private Label skorValLabel;
        private Label hamleValLabel;
        private Label kalanKutuValLabel;
        private Label bekleyenValLabel;
        private Label sureLabel;

        // Orta oyun alanı
        private Panel gridPanel;
        private FlowLayoutPanel aktifPanel;
        private FlowLayoutPanel bekleyenPanel;

        // Sağ panel
        private FlowLayoutPanel kalanRenklerPanel;

        // Alt durum çubuğu
        private Label mesajLabel;

        // Yerleşim ölçüleri
        private const int UstBarYukseklik = 71;
        private const int AltBarY = 647;
        private const int AyiriciY1 = 481;   // ızgara | aktif temizleyiciler
        private const int AyiriciY2 = 581;   // aktif temizleyiciler | queue
        private readonly Rectangle OrtaCerceve = new Rectangle(285, 104, 488, 522);

        // Renk Paleti (Koyu lacivert + Spider-Man aksanı)
        private readonly Color BgAna = Color.FromArgb(10, 17, 28);
        private readonly Color UstBarBg = Color.FromArgb(13, 19, 29);
        private readonly Color AltBarBg = Color.FromArgb(14, 22, 33);
        private readonly Color KartBg = Color.FromArgb(28, 38, 53);
        private readonly Color KartBorder = Color.FromArgb(46, 57, 70);
        private readonly Color GridOuterBg = Color.FromArgb(19, 27, 40);
        private readonly Color TextMuted = Color.FromArgb(140, 155, 174);
        private readonly Color TextSoft = Color.FromArgb(205, 215, 226);
        private readonly Color TextLight = Color.FromArgb(236, 241, 246);
        private readonly Color AccentYellow = Color.FromArgb(250, 204, 72);
        private readonly Color SpideyRed = Color.FromArgb(232, 65, 62);
        private readonly Color SpideyBlue = Color.FromArgb(45, 110, 225);

        public Form1()
        {
            InitializeComponent();

            // UI is built manually in BuildUI(). Disable automatic DPI/font
            // scaling so the fixed coordinates remain consistent.
            this.AutoScaleMode = AutoScaleMode.None;

            this.DoubleBuffered = true;
            this.KeyPreview = true;
            this.KeyDown += Form1_KeyDown;

            BuildUI();
            yonetici = new OyunYoneticisi();
            YeniOyunBaslat(seciliSeviye);
        }

        private void BuildUI()
        {
            this.ClientSize = new Size(1060, 685);
            this.Text = "Renk Avcıları — Form1";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = BgAna;
            this.ForeColor = TextLight;
            this.Font = Yazi(9f);
            this.Paint += Form1_Paint;

            // ==========================================
            // 1. ÜST BAR (Amblem + Renkli Başlık + Seviye + Yeni Oyun)
            // ==========================================
            Panel ustBar = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(1060, UstBarYukseklik),
                BackColor = UstBarBg
            };
            ustBar.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                // Alttaki renkli çizginin barın içine düşen hafif ışıması
                if (spiderManTemasi)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        int yy = ustBar.Height - 6 + i;
                        using (LinearGradientBrush lb = SpideyGradyan(ustBar.Width, 4 + i * 9))
                        using (Pen p = new Pen(lb, 1f))
                        {
                            g.DrawLine(p, 0, yy, ustBar.Width, yy);
                        }
                    }
                }

                // Sol taraftaki altıgen örümcek amblemi
                CizAmblem(g, 37f, 36f, 17f);

                // "Renk Avcıları" renkli başlık
                using (Font fTitle = Yazi(21f, FontStyle.Bold))
                {
                    float x = 69f;
                    float y = 14f;
                    var harfler = new (string ch, Color col)[]
                    {
                        ("R", SpideyRed),
                        ("e", SpideyBlue),
                        ("n", Color.FromArgb(46, 204, 113)),
                        ("k", AccentYellow)
                    };

                    foreach (var item in harfler)
                    {
                        using (Brush b = new SolidBrush(item.col))
                        {
                            g.DrawString(item.ch, fTitle, b, x, y);
                        }
                        x += g.MeasureString(item.ch, fTitle, 100, StringFormat.GenericTypographic).Width;
                    }

                    using (Brush bWhite = new SolidBrush(Color.White))
                    {
                        g.DrawString(" Avcıları", fTitle, bWhite, x + 2, y);
                    }
                }
            };
            this.Controls.Add(ustBar);

            Label seviyeLbl = new Label
            {
                Location = new Point(672, 21),
                Size = new Size(84, 28),
                Text = "Seviye:",
                Font = Yazi(11f),
                ForeColor = Color.FromArgb(190, 198, 210),
                TextAlign = ContentAlignment.MiddleRight,
                BackColor = Color.Transparent
            };
            ustBar.Controls.Add(seviyeLbl);

            seviyeCombo = new ComboBox
            {
                Location = new Point(770, 22),
                Size = new Size(150, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(20, 28, 38),
                Font = Yazi(11f)
            };
            seviyeCombo.Items.Add("Seviye 1 (Kolay)");
            seviyeCombo.Items.Add("Seviye 2 (Orta)");
            seviyeCombo.Items.Add("Seviye 3 (Zor)");
            seviyeCombo.SelectedIndex = 1; // Varsayılan: Seviye 2 (Orta)
            seviyeCombo.SelectedIndexChanged += (s, e) =>
            {
                seciliSeviye = seviyeCombo.SelectedIndex + 1;
            };
            ustBar.Controls.Add(seviyeCombo);

            yeniOyunBtn = new Button
            {
                Location = new Point(937, 18),
                Size = new Size(102, 34),
                Text = "Yeni Oyun",
                BackColor = SpideyBlue,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = Yazi(10.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            yeniOyunBtn.FlatAppearance.BorderSize = 0;
            yeniOyunBtn.FlatAppearance.MouseOverBackColor = Color.FromArgb(66, 132, 240);
            yeniOyunBtn.Click += (s, e) => YeniOyunBaslat(seciliSeviye);
            // Köşeleri yuvarlatılmış buton (fotoğraftaki gibi)
            yeniOyunBtn.MouseEnter += (s, e) => { yeniOyunHover = true; yeniOyunBtn.Invalidate(); };
            yeniOyunBtn.MouseLeave += (s, e) => { yeniOyunHover = false; yeniOyunBtn.Invalidate(); };
            yeniOyunBtn.Paint += YeniOyunBtn_Paint;
            ustBar.Controls.Add(yeniOyunBtn);

            // ==========================================
            // 2. SOL PANEL (DURUM, SÜRE, TÜR AÇIKLAMASI)
            // ==========================================
            Panel durumKart = OlusturRoundedKart(20, 104, 241, 195);
            this.Controls.Add(durumKart);
            EkleKartBaslik(durumKart, "DURUM");

            skorValLabel = EkleDurumSatiri(durumKart, 53, "Skor:", "0", AccentYellow);
            hamleValLabel = EkleDurumSatiri(durumKart, 87, "Hamle:", "0", TextLight);
            kalanKutuValLabel = EkleDurumSatiri(durumKart, 121, "Kalan Kutu:", "42", TextLight);
            bekleyenValLabel = EkleDurumSatiri(durumKart, 155, "Bekleyen:", "6", TextLight);

            Panel sureKart = OlusturRoundedKart(20, 318, 241, 124);
            this.Controls.Add(sureKart);
            EkleKartBaslik(sureKart, "SÜRE (Timer)");

            sureLabel = new Label
            {
                Location = new Point(10, 52),
                Size = new Size(221, 52),
                Text = "02:00",
                Font = Yazi(28f, FontStyle.Bold),
                ForeColor = AccentYellow,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };
            sureKart.Controls.Add(sureLabel);

            Panel turKart = OlusturRoundedKart(20, 460, 241, 166);
            this.Controls.Add(turKart);
            EkleKartBaslik(turKart, "TÜR AÇIKLAMASI");

            EkleTurSatiri(turKart, 56, SpideyBlue, "Normal: kendi rengi", false, false);
            EkleTurSatiri(turKart, 89, AccentYellow, "Joker: her renk", true, false);
            EkleTurSatiri(turKart, 122, SpideyRed, "Bomba: tüm ön sıra", false, true);

            // ==========================================
            // 3. ORTA OYUN ALANI (IZGARA + AKTİF + QUEUE)
            // ==========================================
            gridPanel = new Panel
            {
                Location = new Point(336, 118),
                Size = new Size(385, 330),
                BackColor = Color.Transparent
            };
            typeof(Panel).InvokeMember("DoubleBuffered",
                System.Reflection.BindingFlags.SetProperty | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, gridPanel, new object[] { true });
            gridPanel.Paint += GridPanel_Paint;
            this.Controls.Add(gridPanel);

            Label onSiraBaslik = new Label
            {
                Location = new Point(OrtaCerceve.X, 453),
                Size = new Size(OrtaCerceve.Width, 20),
                Text = "▲  ÖN SIRA — TEMİZLEYİCİLER YALNIZCA BU KUTULARA ULAŞIR  ▲",
                Font = Yazi(8.5f, FontStyle.Bold),
                ForeColor = TextMuted,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };
            this.Controls.Add(onSiraBaslik);

            aktifPanel = new FlowLayoutPanel
            {
                Location = new Point(OrtaCerceve.X + 10, 493),
                Size = new Size(OrtaCerceve.Width - 20, 78),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent
            };
            this.Controls.Add(aktifPanel);

            Label queueLbl = new Label
            {
                Location = new Point(300, 590),
                Size = new Size(192, 28),
                Text = "Sıradaki temizleyiciler (Queue):",
                Font = Yazi(9.75f),
                ForeColor = TextMuted,
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent
            };
            this.Controls.Add(queueLbl);

            bekleyenPanel = new FlowLayoutPanel
            {
                Location = new Point(495, 591),
                Size = new Size(270, 27),   // 7 rozet + "+N" rozeti sığar
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoScroll = false,         // Beyaz Windows kaydırma çubuğu kapalı
                BackColor = Color.Transparent
            };
            this.Controls.Add(bekleyenPanel);

            // ==========================================
            // 4. SAĞ PANEL (KALAN RENKLER + NASIL OYNANIR)
            // ==========================================
            Panel sagRenkKart = OlusturRoundedKart(799, 104, 241, 228);
            this.Controls.Add(sagRenkKart);
            EkleKartBaslik(sagRenkKart, "KALAN RENKLER");

            kalanRenklerPanel = new FlowLayoutPanel
            {
                Location = new Point(12, 46),
                Size = new Size(217, 172),
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.Transparent
            };
            sagRenkKart.Controls.Add(kalanRenklerPanel);

            Panel nasilKart = OlusturRoundedKart(799, 353, 241, 150);
            this.Controls.Add(nasilKart);
            EkleKartBaslik(nasilKart, "NASIL OYNANIR?");

            Label nasilText = new Label
            {
                Location = new Point(17, 53),
                Size = new Size(194, 88),
                Text = "Alttaki bir temizleyiciye tıkla.\r\nÖn sıradaki kendi rengindeki\r\nkutuları sayısı bitene kadar\r\ntemizler.",
                Font = Yazi(10.5f),
                ForeColor = Color.FromArgb(200, 212, 224),
                BackColor = Color.Transparent
            };
            nasilKart.Controls.Add(nasilText);

            // ==========================================
            // 5. ALT DURUM ÇUBUĞU
            // ==========================================
            Panel altBar = new Panel
            {
                Location = new Point(0, AltBarY),
                Size = new Size(1060, 38),
                BackColor = AltBarBg
            };
            altBar.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Color.FromArgb(34, 42, 53), 1))
                {
                    e.Graphics.DrawLine(p, 0, 0, altBar.Width, 0);
                }
            };
            this.Controls.Add(altBar);

            mesajLabel = new Label
            {
                Location = new Point(18, 6),
                Size = new Size(650, 26),
                Text = "Bir temizleyici seçin.",
                Font = Yazi(10.25f),
                ForeColor = Color.FromArgb(178, 188, 202),
                TextAlign = ContentAlignment.MiddleLeft
            };
            altBar.Controls.Add(mesajLabel);

            Label kisayolLabel = new Label
            {
                Location = new Point(700, 6),
                Size = new Size(340, 26),
                Text = "[1] - [5] Temizleyici seç       [N] Yeni oyun",
                Font = Yazi(10.25f),
                ForeColor = TextMuted,
                TextAlign = ContentAlignment.MiddleRight
            };
            altBar.Controls.Add(kisayolLabel);

            // Zamanlayıcılar
            sureTimer = new Timer { Interval = 1000 };
            sureTimer.Tick += SureTimer_Tick;

            animTimer = new Timer { Interval = 220 };
            animTimer.Tick += AnimTimer_Tick;
        }

        // ---------------- Spider-Man Tema, Orta Çerçeve & Asılı Örümcek ----------------

        private void Form1_Paint(object sender, PaintEventArgs e)
        {
            // Arka plan değişmediği için bir kez çizilir; şeffaf paneller her boyandığında
            // yalnızca bu hazır resim kopyalanır (akıcı ve titremesiz).
            if (arkaPlanCache == null)
            {
                arkaPlanCache = new Bitmap(this.ClientSize.Width, this.ClientSize.Height);
                using (Graphics cg = Graphics.FromImage(arkaPlanCache))
                {
                    ArkaPlaniCiz(cg);
                }
            }

            Rectangle tum = new Rectangle(0, 0, arkaPlanCache.Width, arkaPlanCache.Height);
            e.Graphics.DrawImage(arkaPlanCache, tum, tum, GraphicsUnit.Pixel);
        }

        private void ArkaPlaniCiz(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int W = this.ClientSize.Width;
            g.Clear(BgAna);

            if (spiderManTemasi)
            {
                // 1. Köşe ışımaları: solda kırmızı, sağda mavi (Spider-Verse)
                KoseIsimasi(g, SpideyRed, 0, UstBarYukseklik, 300, 260, 80);
                KoseIsimasi(g, SpideyRed, 0, AltBarY, 290, 210, 65);
                KoseIsimasi(g, SpideyBlue, W, UstBarYukseklik, 280, 240, 80);
                KoseIsimasi(g, SpideyBlue, W, AltBarY, 280, 210, 70);

                // 2. Köşe örümcek ağları
                using (Pen webRed = new Pen(Color.FromArgb(32, 232, 65, 62), 1.2f))
                using (Pen webBlueSoluk = new Pen(Color.FromArgb(36, 80, 145, 240), 1.2f))
                using (Pen webBlue = new Pen(Color.FromArgb(40, 80, 145, 240), 1.1f))
                {
                    DrawCornerWeb(g, webRed, 0, UstBarYukseklik, 230, 1, 1);
                    DrawCornerWeb(g, webRed, 0, AltBarY, 230, 1, -1);
                    DrawCornerWeb(g, webBlueSoluk, W, UstBarYukseklik, 230, -1, 1);
                    DrawCornerWeb(g, webBlue, W, AltBarY, 260, -1, -1);
                }

                // 3. Başlık altındaki parlak kırmızı -> mor -> mavi çizgi
                float lineY = UstBarYukseklik + 1.5f;
                for (int i = 6; i >= 1; i--)
                {
                    using (LinearGradientBrush glow = SpideyGradyan(W, 64 - i * 9))
                    using (Pen glowPen = new Pen(glow, 1f))
                    {
                        g.DrawLine(glowPen, 0, lineY + 1 + i, W, lineY + 1 + i);
                    }
                }
                using (LinearGradientBrush lineBrush = SpideyGradyan(W, 255))
                using (Pen accentPen = new Pen(lineBrush, 2.5f))
                {
                    g.DrawLine(accentPen, 0, lineY, W, lineY);
                }
            }

            // 4. Orta oyun alanını saran büyük koyu kart (ızgara + aktif + queue)
            using (GraphicsPath cfPath = GetRoundedRectPath(OrtaCerceve, 12))
            {
                using (Brush cfBg = new SolidBrush(GridOuterBg))
                {
                    g.FillPath(cfBg, cfPath);
                }

                g.SetClip(cfPath);
                // Aktif temizleyiciler bandı (biraz açık) ve queue bandı (biraz koyu)
                using (Brush bandBg = new SolidBrush(Color.FromArgb(27, 37, 52)))
                {
                    g.FillRectangle(bandBg, OrtaCerceve.X, AyiriciY1, OrtaCerceve.Width, AyiriciY2 - AyiriciY1);
                }
                using (Brush queueBg = new SolidBrush(Color.FromArgb(16, 24, 38)))
                {
                    g.FillRectangle(queueBg, OrtaCerceve.X, AyiriciY2, OrtaCerceve.Width, OrtaCerceve.Bottom - AyiriciY2);
                }
                // Izgaranın sol üst köşesindeki silik ağ dokusu
                if (spiderManTemasi)
                {
                    using (Pen bgWeb = new Pen(Color.FromArgb(16, 255, 255, 255), 1f))
                    {
                        DrawCornerWeb(g, bgWeb, OrtaCerceve.X, OrtaCerceve.Y, 150, 1, 1);
                    }
                }
                g.ResetClip();

                using (Pen ayirici = new Pen(Color.FromArgb(46, 58, 74), 1f))
                {
                    g.DrawLine(ayirici, OrtaCerceve.X + 1, AyiriciY1, OrtaCerceve.Right - 1, AyiriciY1);
                    g.DrawLine(ayirici, OrtaCerceve.X + 1, AyiriciY2, OrtaCerceve.Right - 1, AyiriciY2);
                }
                using (Pen cfBorder = new Pen(Color.FromArgb(46, 56, 70), 1.4f))
                {
                    g.DrawPath(cfBorder, cfPath);
                }
            }

            if (spiderManTemasi)
            {
                // 5. "NASIL OYNANIR?" kartının altından sarkan ağ + örümcek
                int spiderX = 919;     // kartın ortası
                int webTopY = 503;     // kartın alt kenarı
                int hubY = 546;        // ağın toplandığı nokta
                int spiderY = 584;     // örümceğin bel noktası

                DrawHangingWeb(g, spiderX, webTopY, hubY);

                using (Pen ip = new Pen(Color.FromArgb(190, 215, 226, 242), 1.2f))
                {
                    g.DrawLine(ip, spiderX, hubY, spiderX, spiderY - 11);
                }

                DrawHangingSpider(g, spiderX, spiderY);
            }
        }

        private void KoseIsimasi(Graphics g, Color renk, int cx, int cy, int rx, int ry, int alpha)
        {
            YumusakIsima(g, renk, cx, cy, rx, ry, alpha);
        }

        private LinearGradientBrush SpideyGradyan(int genislik, int alpha)
        {
            LinearGradientBrush lb = new LinearGradientBrush(new Point(0, 0), new Point(Math.Max(1, genislik), 0), SpideyRed, SpideyBlue);
            lb.InterpolationColors = new ColorBlend
            {
                Colors = new[]
                {
                    Color.FromArgb(alpha, SpideyRed),
                    Color.FromArgb(alpha, 150, 70, 175),
                    Color.FromArgb(alpha, SpideyBlue)
                },
                Positions = new[] { 0f, 0.5f, 1f }
            };
            return lb;
        }

        private void CizAmblem(Graphics g, float cx, float cy, float r)
        {
            PointF[] altigen = AltigenNoktalari(cx, cy, r);
            PointF[] icAltigen = AltigenNoktalari(cx, cy, r * 0.55f);

            using (Brush bg = new SolidBrush(Color.FromArgb(24, 27, 44)))
            {
                g.FillPolygon(bg, altigen);
            }

            // İnce ağ çizgileri
            using (Pen ag = new Pen(Color.FromArgb(60, 205, 190, 235), 0.8f))
            {
                foreach (PointF p in altigen)
                {
                    g.DrawLine(ag, cx, cy, p.X, p.Y);
                }
                g.DrawPolygon(ag, icAltigen);
            }

            // Pembe -> mavi altıgen kenar
            using (LinearGradientBrush lb = new LinearGradientBrush(new PointF(cx - r, cy - r), new PointF(cx + r, cy + r),
                Color.FromArgb(215, 240, 88, 125), Color.FromArgb(215, 110, 140, 240)))
            using (Pen kenar = new Pen(lb, 1.8f))
            {
                g.DrawPolygon(kenar, altigen);
            }

            // Ortadaki minik örümcek: kırmızı gövde, koyu kıvrık bacaklar
            PointF[][] miniBacaklar =
            {
                new[] { new PointF(1.5f, -2.5f), new PointF(4.8f, -5f),   new PointF(4.6f, -8.5f) },
                new[] { new PointF(2f, -1f),     new PointF(7f, -1.5f),   new PointF(8.5f, -5f) },
                new[] { new PointF(2f, 1.5f),    new PointF(7f, 3f),      new PointF(8.2f, 7.5f) },
                new[] { new PointF(1.5f, 3f),    new PointF(4.6f, 7f),    new PointF(4.4f, 11f) }
            };
            using (Pen bacak = new Pen(Color.FromArgb(150, 44, 78), 1.15f))
            {
                bacak.StartCap = LineCap.Round;
                bacak.EndCap = LineCap.Round;
                foreach (PointF[] b in miniBacaklar)
                {
                    g.DrawCurve(bacak, b.Select(p => new PointF(cx + p.X, cy + p.Y)).ToArray(), 0.5f);
                    g.DrawCurve(bacak, b.Select(p => new PointF(cx - p.X, cy + p.Y)).ToArray(), 0.5f);
                }
            }

            // Kırmızı-pembe ışıma + gövde
            YumusakIsima(g, Color.FromArgb(235, 70, 120), cx, cy, 8.5f, 8.5f, 90);
            using (LinearGradientBrush gb = new LinearGradientBrush(new PointF(cx, cy - 6.5f), new PointF(cx, cy + 7.5f),
                Color.FromArgb(232, 78, 108), Color.FromArgb(120, 26, 52)))
            {
                g.FillEllipse(gb, cx - 2.6f, cy - 5.8f, 5.2f, 5f);     // baş
                g.FillEllipse(gb, cx - 3.4f, cy - 1.6f, 6.8f, 8.4f);   // karın
            }
        }

        // (cx, cy) merkezli, kenara doğru kaybolan yumuşak renkli ışıma
        private void YumusakIsima(Graphics g, Color renk, float cx, float cy, float rx, float ry, int alpha)
        {
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(cx - rx, cy - ry, rx * 2, ry * 2);
                using (PathGradientBrush pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterPoint = new PointF(cx, cy);
                    pgb.CenterColor = Color.FromArgb(alpha, renk);
                    pgb.SurroundColors = new[] { Color.FromArgb(0, renk) };
                    g.FillPath(pgb, gp);
                }
            }
        }

        private PointF[] AltigenNoktalari(float cx, float cy, float r)
        {
            PointF[] pts = new PointF[6];
            for (int i = 0; i < 6; i++)
            {
                double a = (-90 + i * 60) * Math.PI / 180.0;   // sivri ucu yukarıda
                pts[i] = new PointF(cx + (float)(Math.Cos(a) * r), cy + (float)(Math.Sin(a) * r));
            }
            return pts;
        }

        private void DrawHangingWeb(Graphics g, int cx, int topY, int hubY)
        {
            // Kartın alt kenarına tutunan ışınlar, aşağıdaki tek noktada (hub) toplanır
            int[] ustX = { -78, -55, -30, 0, 30, 55, 78 };
            PointF hub = new PointF(cx, hubY);
            PointF[] uclar = ustX.Select(dx => new PointF(cx + dx, topY)).ToArray();

            using (Pen ip = new Pen(Color.FromArgb(170, 205, 218, 238), 1.2f))
            using (Pen ipInce = new Pen(Color.FromArgb(135, 205, 218, 238), 1f))
            {
                foreach (PointF u in uclar)
                {
                    g.DrawLine(ip, hub, u);
                }

                float[] halkalar = { 0.3f, 0.52f, 0.74f, 0.93f };
                foreach (float t in halkalar)
                {
                    for (int i = 0; i < uclar.Length - 1; i++)
                    {
                        SarkikIp(g, ipInce, Lerp(hub, uclar[i], t), Lerp(hub, uclar[i + 1], t), hub, 0.18f);
                    }
                }

                // Kenarlardan sarkan iki kısa iplik
                g.DrawLine(ipInce, cx - 46, topY + 9, cx - 46, topY + 34);
                g.DrawLine(ipInce, cx + 46, topY + 9, cx + 46, topY + 34);
            }
        }

        private void DrawHangingSpider(Graphics g, int cx, int cy)
        {
            // cy = baş ile karın arasındaki bel noktası.
            // Bacaklar: sağ taraf tanımlanır, sol taraf aynalanır; dizler dışa doğru kırılır.
            // Öndeki iki bacak yukarı, arkadaki iki bacak aşağı uzanır (fotoğraftaki "X" duruşu).
            PointF[][] bacaklar =
            {
                new[] { new PointF(3f, -5f),   new PointF(11.5f, -8f),  new PointF(10.5f, -19f) },
                new[] { new PointF(4f, -2.5f), new PointF(14.5f, -2f),  new PointF(18.5f, -9f) },
                new[] { new PointF(4f, 0.5f),  new PointF(14f, 5f),     new PointF(17.5f, 16.5f) },
                new[] { new PointF(3f, 3f),    new PointF(9.5f, 13f),   new PointF(9f, 27f) }
            };

            // Siyah bacaklar + koyu zeminde seçilsin diye ince gri kenar
            using (Pen yumusak = new Pen(Color.FromArgb(85, 150, 150, 165), 2.7f))
            using (Pen bacakPen = new Pen(Color.FromArgb(14, 12, 16), 1.35f))
            {
                yumusak.LineJoin = LineJoin.Round;
                bacakPen.LineJoin = LineJoin.Round;
                yumusak.StartCap = LineCap.Round;
                yumusak.EndCap = LineCap.Round;
                bacakPen.StartCap = LineCap.Round;
                bacakPen.EndCap = LineCap.Round;

                foreach (PointF[] bacak in bacaklar)
                {
                    PointF[] sag = bacak.Select(p => new PointF(cx + p.X, cy + p.Y)).ToArray();
                    PointF[] sol = bacak.Select(p => new PointF(cx - p.X, cy + p.Y)).ToArray();
                    g.DrawCurve(yumusak, sag, 0.3f);
                    g.DrawCurve(yumusak, sol, 0.3f);
                    g.DrawCurve(bacakPen, sag, 0.3f);
                    g.DrawCurve(bacakPen, sol, 0.3f);
                }
            }

            // Gövdenin üst kısmındaki kırmızı ışıma
            YumusakIsima(g, SpideyRed, cx, cy - 3, 10f, 13f, 85);

            // Karın: ince uzun; üstte kırmızı, aşağı doğru siyaha döner
            RectangleF karin = new RectangleF(cx - 4.2f, cy + 1f, 8.4f, 17f);
            using (LinearGradientBrush kb = new LinearGradientBrush(
                new PointF(cx, karin.Top - 1), new PointF(cx, karin.Bottom + 1), SpideyRed, Color.Black))
            {
                kb.InterpolationColors = new ColorBlend
                {
                    Colors = new[] { Color.FromArgb(210, 58, 56), Color.FromArgb(112, 26, 32), Color.FromArgb(16, 14, 18) },
                    Positions = new[] { 0f, 0.45f, 1f }
                };
                g.FillEllipse(kb, karin);
            }
            using (Pen karinKenar = new Pen(Color.FromArgb(110, 150, 150, 165), 0.9f))
            {
                g.DrawEllipse(karinKenar, karin);
            }

            // Baş: yuvarlak, parlak kırmızı
            RectangleF bas = new RectangleF(cx - 5f, cy - 10.6f, 10f, 10f);
            using (LinearGradientBrush hb = new LinearGradientBrush(
                new PointF(cx, bas.Top - 1), new PointF(cx, bas.Bottom + 1),
                Color.FromArgb(236, 84, 78), Color.FromArgb(176, 36, 38)))
            {
                g.FillEllipse(hb, bas);
            }
        }

        private void DrawCornerWeb(Graphics g, Pen p, int ox, int oy, int radius, int dirX, int dirY)
        {
            // (ox, oy) köşesinden dirX/dirY yönüne açılan çeyrek ağ
            const int kol = 7;
            const int halka = 5;
            PointF merkez = new PointF(ox, oy);
            PointF[][] nokta = new PointF[halka][];

            for (int h = 0; h < halka; h++)
            {
                float r = radius * (h + 1) / (float)halka;
                nokta[h] = new PointF[kol];
                for (int i = 0; i < kol; i++)
                {
                    double a = i * (90.0 / (kol - 1)) * Math.PI / 180.0;
                    nokta[h][i] = new PointF(ox + dirX * (float)(Math.Cos(a) * r), oy + dirY * (float)(Math.Sin(a) * r));
                }
            }

            for (int i = 0; i < kol; i++)
            {
                g.DrawLine(p, merkez, nokta[halka - 1][i]);
            }
            for (int h = 0; h < halka; h++)
            {
                for (int i = 0; i < kol - 1; i++)
                {
                    SarkikIp(g, p, nokta[h][i], nokta[h][i + 1], merkez, 0.1f);
                }
            }
        }

        // a ile b arasına, merkeze doğru hafifçe sarkan bir ağ ipliği çizer
        private void SarkikIp(Graphics g, Pen p, PointF a, PointF b, PointF merkez, float sarkma)
        {
            PointF orta = new PointF((a.X + b.X) / 2f, (a.Y + b.Y) / 2f);
            PointF k = new PointF(orta.X + (merkez.X - orta.X) * sarkma, orta.Y + (merkez.Y - orta.Y) * sarkma);
            PointF c1 = new PointF(a.X + (k.X - a.X) * 2f / 3f, a.Y + (k.Y - a.Y) * 2f / 3f);
            PointF c2 = new PointF(b.X + (k.X - b.X) * 2f / 3f, b.Y + (k.Y - b.Y) * 2f / 3f);
            g.DrawBezier(p, a, c1, c2, b);
        }

        private static PointF Lerp(PointF a, PointF b, float t)
        {
            return new PointF(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }

        // ---------------- Klavye Kısayolları (1-5 ve N) ----------------

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.N)
            {
                YeniOyunBaslat(seciliSeviye);
                return;
            }

            if (oyunBitti || secilenTemizleyici != null) return;

            int index = -1;
            if (e.KeyCode == Keys.D1 || e.KeyCode == Keys.NumPad1) index = 0;
            else if (e.KeyCode == Keys.D2 || e.KeyCode == Keys.NumPad2) index = 1;
            else if (e.KeyCode == Keys.D3 || e.KeyCode == Keys.NumPad3) index = 2;
            else if (e.KeyCode == Keys.D4 || e.KeyCode == Keys.NumPad4) index = 3;
            else if (e.KeyCode == Keys.D5 || e.KeyCode == Keys.NumPad5) index = 4;

            if (index >= 0 && index < aktifPanel.Controls.Count)
            {
                CleanerButton_Click(aktifPanel.Controls[index], EventArgs.Empty);
            }
        }

        // ---------------- Kart Yardımcıları ----------------

        private Panel OlusturRoundedKart(int x, int y, int w, int h)
        {
            Panel p = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = Color.Transparent
            };
            p.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(1, 1, w - 3, h - 3);
                using (GraphicsPath path = GetRoundedRectPath(rect, 10))
                using (Brush bg = new SolidBrush(KartBg))
                using (Pen border = new Pen(KartBorder, 1.2f))
                {
                    g.FillPath(bg, path);
                    g.DrawPath(border, path);
                }

                if (spiderManTemasi)
                {
                    CizKoseVurgulari(g, rect, 10);
                }
            };
            return p;
        }

        // Kartların sol üst köşesinde kırmızı, sağ alt köşesinde mavi ince vurgu
        private void CizKoseVurgulari(Graphics g, Rectangle r, int radius)
        {
            const int uzunluk = 34;
            int d = radius * 2;

            using (Pen kirmizi = new Pen(Color.FromArgb(235, SpideyRed), 2f))
            {
                g.DrawArc(kirmizi, r.X, r.Y, d, d, 180, 90);
            }
            SolanCizgi(g, SpideyRed, new PointF(r.X + radius, r.Y), new PointF(r.X + radius + uzunluk, r.Y));
            SolanCizgi(g, SpideyRed, new PointF(r.X, r.Y + radius), new PointF(r.X, r.Y + radius + uzunluk));

            using (Pen mavi = new Pen(Color.FromArgb(235, SpideyBlue), 2f))
            {
                g.DrawArc(mavi, r.Right - d, r.Bottom - d, d, d, 0, 90);
            }
            SolanCizgi(g, SpideyBlue, new PointF(r.Right - radius, r.Bottom), new PointF(r.Right - radius - uzunluk, r.Bottom));
            SolanCizgi(g, SpideyBlue, new PointF(r.Right, r.Bottom - radius), new PointF(r.Right, r.Bottom - radius - uzunluk));
        }

        // a noktasında dolu, b noktasına doğru şeffaflaşan çizgi
        private void SolanCizgi(Graphics g, Color renk, PointF a, PointF b)
        {
            using (LinearGradientBrush lb = new LinearGradientBrush(a, b, Color.FromArgb(235, renk), Color.FromArgb(0, renk)))
            {
                lb.WrapMode = WrapMode.TileFlipXY;
                using (Pen p = new Pen(lb, 2f))
                {
                    g.DrawLine(p, a, b);
                }
            }
        }

        private void EkleKartBaslik(Panel parent, string text)
        {
            Label lbl = new Label
            {
                Location = new Point(17, 19),
                Size = new Size(parent.Width - 34, 22),
                Text = text,
                Font = Yazi(11.25f, FontStyle.Bold),
                ForeColor = TextLight,
                BackColor = Color.Transparent
            };
            parent.Controls.Add(lbl);
        }

        private Label EkleDurumSatiri(Panel parent, int y, string key, string value, Color degerRengi)
        {
            Label lblK = new Label
            {
                Location = new Point(17, y),
                Size = new Size(130, 24),
                Text = key,
                Font = Yazi(11.25f),
                ForeColor = TextSoft,
                BackColor = Color.Transparent
            };
            Label lblV = new Label
            {
                Location = new Point(140, y),
                Size = new Size(84, 24),
                Text = value,
                Font = Yazi(11.25f, FontStyle.Bold),
                ForeColor = degerRengi,
                TextAlign = ContentAlignment.TopRight,
                BackColor = Color.Transparent
            };
            parent.Controls.Add(lblK);
            parent.Controls.Add(lblV);
            return lblV;
        }

        private void EkleTurSatiri(Panel parent, int y, Color renk, string text, bool rainbow, bool outlineOnly)
        {
            Panel swatch = new Panel
            {
                Location = new Point(17, y),
                Size = new Size(24, 24),
                BackColor = Color.Transparent
            };
            swatch.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(1, 1, 21, 21);

                if (outlineOnly)
                {
                    // Bomba: içi koyu, kırmızı halkalı daire
                    Rectangle daire = new Rectangle(2, 2, 19, 19);
                    using (Brush b = new SolidBrush(Color.FromArgb(40, 34, 42)))
                    {
                        g.FillEllipse(b, daire);
                    }
                    using (Pen p = new Pen(Color.FromArgb(225, renk), 1.6f))
                    {
                        g.DrawEllipse(p, daire);
                    }
                    return;
                }

                using (GraphicsPath path = GetRoundedRectPath(r, 5))
                {
                    if (rainbow)
                    {
                        using (LinearGradientBrush gb = new LinearGradientBrush(Rectangle.Inflate(r, 1, 1), SpideyRed, SpideyBlue, 45f))
                        {
                            gb.InterpolationColors = new ColorBlend
                            {
                                Colors = new[]
                                {
                                    Color.FromArgb(245, 166, 35),
                                    Color.FromArgb(242, 201, 76),
                                    Color.FromArgb(46, 204, 113),
                                    Color.FromArgb(52, 152, 219),
                                    Color.FromArgb(214, 84, 190)
                                },
                                Positions = new[] { 0f, 0.25f, 0.5f, 0.75f, 1f }
                            };
                            g.FillPath(gb, path);
                        }
                    }
                    else
                    {
                        using (LinearGradientBrush gb = new LinearGradientBrush(Rectangle.Inflate(r, 0, 1), Acik(renk, 0.12f), renk, 90f))
                        {
                            g.FillPath(gb, path);
                        }
                    }
                }
            };
            parent.Controls.Add(swatch);

            Label lbl = new Label
            {
                Location = new Point(49, y + 1),
                Size = new Size(184, 22),
                Text = text,
                Font = Yazi(10.5f),
                ForeColor = TextSoft,
                BackColor = Color.Transparent
            };
            parent.Controls.Add(lbl);
        }

        // ---------------- Oyun Akışı ----------------

        private void YeniOyunBaslat(int seviye)
        {
            oyunBitti = false;
            secilenTemizleyici = null;
            animTimer.Stop();

            yonetici.YeniOyun(seviye);
            baslangicToplamKutu = Math.Max(1, yonetici.Alan.ToplamKalanKutu);

            mesajLabel.Text = "Bir temizleyici seçin.";
            DurumPanelGuncelle();
            AktifPanelGuncelle();
            BekleyenPanelGuncelle();
            KalanRenklerGuncelle();
            gridPanel.Invalidate();

            sureTimer.Start();
        }

        private void SureTimer_Tick(object sender, EventArgs e)
        {
            if (oyunBitti) return;

            yonetici.SureAzalt();
            DurumPanelGuncelle();

            if (yonetici.KalanSure <= 0)
            {
                OyunuBitir(false);
                return;
            }

            if (yonetici.KaybettiMi())
            {
                OyunuBitir(false);
            }
        }

        private void CleanerButton_Click(object sender, EventArgs e)
        {
            if (oyunBitti || secilenTemizleyici != null) return;

            Control ctrl = (Control)sender;
            Temizleyici t = (Temizleyici)ctrl.Tag;

            if (!t.HamleVarMi(yonetici.Alan))
            {
                mesajLabel.Text = $"{t.TurAdi} temizleyici şu an hamle yapamaz.";
                return;
            }

            secilenTemizleyici = t;
            mesajLabel.Text = $"{t.TurAdi} temizleyici çalışıyor...";
            AktifButonlariKilitle(true);
            animTimer.Start();
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            if (secilenTemizleyici == null)
            {
                animTimer.Stop();
                return;
            }

            bool devamEtti = secilenTemizleyici.TemizleTekAdim(yonetici.Alan);

            if (devamEtti)
            {
                yonetici.PuanEkle(1);
                DurumPanelGuncelle();
                KalanRenklerGuncelle();
                gridPanel.Invalidate();

                if (yonetici.KazandiMi())
                {
                    animTimer.Stop();
                    secilenTemizleyici = null;
                    OyunuBitir(true);
                }
                return;
            }

            animTimer.Stop();
            secilenTemizleyici = null;
            yonetici.HamleArtir();
            yonetici.AktifSlotlariDoldur();

            DurumPanelGuncelle();
            AktifPanelGuncelle();
            BekleyenPanelGuncelle();
            gridPanel.Invalidate();

            if (yonetici.KazandiMi())
            {
                OyunuBitir(true);
            }
            else if (yonetici.KaybettiMi())
            {
                OyunuBitir(false);
            }
            else
            {
                mesajLabel.Text = "Bir temizleyici seçin.";
            }
        }

        private void OyunuBitir(bool kazandiMi)
        {
            oyunBitti = true;
            sureTimer.Stop();
            animTimer.Stop();
            AktifButonlariKilitle(true);

            if (kazandiMi)
            {
                yonetici.SureBonusuEkle();
                DurumPanelGuncelle();
                MessageBox.Show(
                    $"Tebrikler, kazandınız!\nSkor: {yonetici.Skor}\nHamle: {yonetici.HamleSayisi}\nRütbe: {yonetici.RutbeGetir()}",
                    "Oyun Bitti", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(
                    $"Kaybettiniz.\nSkor: {yonetici.Skor}\nHamle: {yonetici.HamleSayisi}",
                    "Oyun Bitti", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            mesajLabel.Text = "Yeni Oyun ile tekrar başlayabilirsiniz.";
        }

        // ---------------- Arayüz Güncellemeleri ----------------

        private void DurumPanelGuncelle()
        {
            skorValLabel.Text = yonetici.Skor.ToString();
            hamleValLabel.Text = yonetici.HamleSayisi.ToString();
            kalanKutuValLabel.Text = yonetici.Alan.ToplamKalanKutu.ToString();
            bekleyenValLabel.Text = yonetici.Bekleyen.Count.ToString();

            int dakika = yonetici.KalanSure / 60;
            int saniye = yonetici.KalanSure % 60;
            sureLabel.Text = $"{dakika:00}:{saniye:00}";
            sureLabel.ForeColor = yonetici.KalanSure <= 20 ? SpideyRed : AccentYellow;
        }

        private void AktifPanelGuncelle()
        {
            aktifPanel.Controls.Clear();

            const int kartW = 81;
            const int kartH = 76;
            const int bosluk = 12;

            foreach (Temizleyici t in yonetici.Aktif)
            {
                Panel kart = new Panel
                {
                    Size = new Size(kartW, kartH),
                    Margin = new Padding(0, 0, bosluk, 0),
                    Tag = t,
                    BackColor = Color.Transparent,
                    Cursor = Cursors.Hand
                };

                kart.Paint += (s, e) =>
                {
                    Graphics g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    Rectangle body = new Rectangle(0, 0, kart.Width - 1, kart.Height - 1);

                    using (GraphicsPath bodyPath = GetRoundedRectPath(body, 9))
                    {
                        if (t is JokerTemizleyici)
                        {
                            using (LinearGradientBrush gb = new LinearGradientBrush(Rectangle.Inflate(body, 1, 1), SpideyRed, SpideyBlue, 45f))
                            {
                                gb.InterpolationColors = new ColorBlend
                                {
                                    Colors = new[]
                                    {
                                        Color.FromArgb(245, 166, 35),
                                        Color.FromArgb(242, 201, 76),
                                        Color.FromArgb(46, 204, 113),
                                        Color.FromArgb(52, 152, 219),
                                        Color.FromArgb(155, 89, 182)
                                    },
                                    Positions = new[] { 0f, 0.25f, 0.5f, 0.78f, 1f }
                                };
                                g.FillPath(gb, bodyPath);
                            }
                            using (Pen kenar = new Pen(Color.FromArgb(150, 255, 255, 255), 1.2f))
                                g.DrawPath(kenar, bodyPath);
                        }
                        else if (t is BombaTemizleyici)
                        {
                            using (Brush bb = new SolidBrush(Color.FromArgb(30, 36, 46)))
                                g.FillPath(bb, bodyPath);
                            using (Pen bp = new Pen(SpideyRed, 2f))
                                g.DrawPath(bp, bodyPath);
                        }
                        else
                        {
                            // Üstten alta hafif koyulaşan renk + açık ince kenar
                            Color c = RenkEslestir(t.Renk);
                            using (LinearGradientBrush gb = new LinearGradientBrush(Rectangle.Inflate(body, 0, 1), Acik(c, 0.04f), Koyu(c, 0.16f), 90f))
                                g.FillPath(gb, bodyPath);
                            using (Pen kenar = new Pen(Color.FromArgb(210, Acik(c, 0.3f)), 1.2f))
                                g.DrawPath(kenar, bodyPath);
                        }
                    }

                    // Kapasite sayısı
                    using (Font fNum = Yazi(21f, FontStyle.Bold))
                    using (Brush bWhite = new SolidBrush(Color.White))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center })
                    {
                        g.DrawString(t.Kapasite.ToString(), fNum, bWhite, new RectangleF(0, 11, kart.Width, 40), sf);
                    }

                    // Alt koyu pill etiket (NORMAL / JOKER / BOMBA)
                    Rectangle pill = new Rectangle(10, 52, kart.Width - 20, 17);
                    using (GraphicsPath pillPath = GetRoundedRectPath(pill, 8))
                    using (Brush pillBg = new SolidBrush(Color.FromArgb(105, 0, 0, 0)))
                    {
                        g.FillPath(pillBg, pillPath);
                    }

                    using (Font fTur = Yazi(7f, FontStyle.Bold))
                    using (Brush bText = new SolidBrush(Color.FromArgb(215, 255, 255, 255)))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.DrawString(t.TurAdi.ToUpper(), fTur, bText, pill, sf);
                    }
                };

                kart.Click += CleanerButton_Click;
                aktifPanel.Controls.Add(kart);
            }

            // Kartları orta alanda yatay olarak ortala
            int adet = aktifPanel.Controls.Count;
            int toplam = adet * kartW + Math.Max(0, adet - 1) * bosluk;
            aktifPanel.Padding = new Padding(Math.Max(0, (aktifPanel.Width - toplam) / 2), 1, 0, 0);
        }

        private void BekleyenPanelGuncelle()
        {
            bekleyenPanel.Controls.Clear();

            int maxGoster = 7;
            var liste = yonetici.Bekleyen.ToList();
            int gosterilecek = Math.Min(liste.Count, maxGoster);

            for (int i = 0; i < gosterilecek; i++)
            {
                Temizleyici t = liste[i];
                Panel badge = new Panel
                {
                    Size = new Size(26, 26),
                    Margin = new Padding(0, 0, 6, 0),
                    BackColor = Color.Transparent
                };

                badge.Paint += (s, e) =>
                {
                    Graphics g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    Rectangle r = new Rectangle(0, 0, 25, 25);
                    Color yaziRengi = Color.White;

                    using (GraphicsPath path = GetRoundedRectPath(r, 6))
                    {
                        if (t is BombaTemizleyici)
                        {
                            using (Brush b = new SolidBrush(Color.FromArgb(62, 22, 26)))
                                g.FillPath(b, path);
                            using (Pen p = new Pen(SpideyRed, 1.5f))
                                g.DrawPath(p, path);
                            yaziRengi = Color.FromArgb(245, 105, 98);
                        }
                        else
                        {
                            Color c = TemizleyiciRengi(t);
                            using (LinearGradientBrush b = new LinearGradientBrush(Rectangle.Inflate(r, 0, 1), Acik(c, 0.1f), Koyu(c, 0.08f), 90f))
                                g.FillPath(b, path);
                        }
                    }

                    string txt = t is BombaTemizleyici ? "B" : (t is JokerTemizleyici ? "J" : t.Kapasite.ToString());
                    using (Font f = Yazi(9.5f, FontStyle.Bold))
                    using (Brush bw = new SolidBrush(yaziRengi))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.DrawString(txt, f, bw, new RectangleF(0, 0, 26, 26), sf);
                    }
                };

                bekleyenPanel.Controls.Add(badge);
            }

            // 7'den fazla bekleyen varsa kaydırma çubuğu yerine "+N" rozeti
            int kalan = liste.Count - maxGoster;
            if (kalan > 0)
            {
                Panel moreBadge = new Panel
                {
                    Size = new Size(37, 26),
                    Margin = new Padding(0, 0, 0, 0),
                    BackColor = Color.Transparent
                };
                moreBadge.Paint += (s, e) =>
                {
                    Graphics g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    Rectangle r = new Rectangle(0, 0, 36, 25);
                    using (GraphicsPath path = GetRoundedRectPath(r, 7))
                    using (Brush b = new SolidBrush(Color.FromArgb(20, 29, 41)))
                    using (Pen p = new Pen(Color.FromArgb(62, 76, 94), 1.2f))
                    {
                        g.FillPath(b, path);
                        g.DrawPath(p, path);
                    }
                    using (Font f = Yazi(9.5f, FontStyle.Bold))
                    using (Brush bw = new SolidBrush(Color.FromArgb(226, 232, 240)))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.DrawString($"+{kalan}", f, bw, new RectangleF(0, 0, 37, 26), sf);
                    }
                };
                bekleyenPanel.Controls.Add(moreBadge);
            }
        }

        private void KalanRenklerGuncelle()
        {
            kalanRenklerPanel.Controls.Clear();

            foreach (var pair in yonetici.Alan.KalanRenk)
            {
                Panel row = new Panel
                {
                    Size = new Size(217, 34),
                    Margin = new Padding(0),
                    BackColor = Color.Transparent
                };

                row.Paint += (s, e) =>
                {
                    Graphics g = e.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    Color c = RenkEslestir(pair.Key);

                    // Renk hapı (pill)
                    using (GraphicsPath pp = GetRoundedRectPath(new Rectangle(7, 11, 39, 12), 6))
                    using (Brush b = new SolidBrush(c))
                    {
                        g.FillPath(b, pp);
                    }

                    // Renk adı + "—"
                    string ad = RenkAdi(pair.Key);
                    using (Font f = Yazi(11.25f))
                    using (Brush bText = new SolidBrush(TextSoft))
                    using (Brush bDash = new SolidBrush(TextMuted))
                    {
                        g.DrawString(ad, f, bText, 51, 6);
                        float w = g.MeasureString(ad, f, 200, StringFormat.GenericTypographic).Width;
                        g.DrawString("—", f, bDash, 51 + w + 3, 6);
                    }

                    // Sayı (sağa yaslı)
                    using (Font fVal = Yazi(11.25f, FontStyle.Bold))
                    using (Brush bw = new SolidBrush(TextLight))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Far })
                    {
                        g.DrawString(pair.Value.ToString(), fVal, bw, new RectangleF(0, 6, 211, 24), sf);
                    }
                };

                kalanRenklerPanel.Controls.Add(row);
            }
        }

        private void AktifButonlariKilitle(bool kilitli)
        {
            foreach (Control c in aktifPanel.Controls)
            {
                c.Enabled = !kilitli;
            }
        }

        private void YeniOyunBtn_Paint(object sender, PaintEventArgs e)
        {
            Button b = (Button)sender;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(b.Parent.BackColor);   // köşelerde üst bar rengi görünsün

            Rectangle r = new Rectangle(0, 0, b.Width - 1, b.Height - 1);
            Color renk = yeniOyunHover ? b.FlatAppearance.MouseOverBackColor : b.BackColor;
            using (GraphicsPath path = GetRoundedRectPath(r, 7))
            using (Brush br = new SolidBrush(renk))
            {
                g.FillPath(br, path);
            }
            TextRenderer.DrawText(g, b.Text, b.Font, r, b.ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        // ---------------- Izgara ve Kutular Çizimi ----------------

        private void GridPanel_Paint(object sender, PaintEventArgs e)
        {
            if (yonetici == null) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            OyunAlani alan = yonetici.Alan;
            int sutun = alan.SutunSayisi;
            int satir = alan.SatirSayisi;

            // Hücre boyutu panele göre hesaplanır, ızgara panelin ortasına yerleşir
            int hucre = Math.Min(gridPanel.Width / sutun, gridPanel.Height / satir);
            int hucreW = hucre;
            int hucreH = hucre;
            int boyut = (int)Math.Round(hucre * 0.8);
            int padX = (gridPanel.Width - hucreW * sutun) / 2;
            int padY = (gridPanel.Height - hucreH * satir) / 2;

            for (int c = 0; c < sutun; c++)
            {
                int dolu = alan.SutunKutuSayisi(c);

                for (int v = 0; v < satir; v++)
                {
                    int x = padX + c * hucreW + (hucreW - boyut) / 2;
                    int y = padY + v * hucreH + (hucreH - boyut) / 2;

                    if (v < dolu)
                    {
                        Kutu k = alan.KutuGetir(v, c);
                        CizKutu(g, new Rectangle(x, y, boyut, boyut), RenkEslestir(k.Renk));
                    }
                }
            }
        }

        // Parlak (jöle görünümlü) yuvarlak köşeli kutu
        private void CizKutu(Graphics g, Rectangle r, Color renk)
        {
            int radius = Math.Max(4, r.Width / 5);

            // Koyu dış gölge
            using (GraphicsPath shPath = GetRoundedRectPath(new Rectangle(r.X - 1, r.Y, r.Width + 2, r.Height + 3), radius + 1))
            using (Brush shBrush = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
            {
                g.FillPath(shBrush, shPath);
            }

            using (GraphicsPath boxPath = GetRoundedRectPath(r, radius))
            {
                // Gövde: üstte açık, altta asıl renk
                using (LinearGradientBrush gb = new LinearGradientBrush(Rectangle.Inflate(r, 0, 1), renk, renk, 90f))
                {
                    gb.InterpolationColors = new ColorBlend
                    {
                        Colors = new[] { Acik(renk, 0.22f), renk, Koyu(renk, 0.03f) },
                        Positions = new[] { 0f, 0.5f, 1f }
                    };
                    g.FillPath(gb, boxPath);
                }

                // Çapraz cam yansıması (sağ alta doğru ince parlak şerit)
                using (LinearGradientBrush sheen = new LinearGradientBrush(Rectangle.Inflate(r, 1, 1), Color.White, Color.White, 45f))
                {
                    sheen.InterpolationColors = new ColorBlend
                    {
                        Colors = new[]
                        {
                            Color.FromArgb(0, 255, 255, 255),
                            Color.FromArgb(0, 255, 255, 255),
                            Color.FromArgb(34, 255, 255, 255),
                            Color.FromArgb(0, 255, 255, 255),
                            Color.FromArgb(0, 255, 255, 255)
                        },
                        Positions = new[] { 0f, 0.55f, 0.68f, 0.8f, 1f }
                    };
                    g.FillPath(sheen, boxPath);
                }

                // İç kenarda üstte parlak, altta kaybolan ince ışık (kabartma hissi)
                Rectangle ic = Rectangle.Inflate(r, -2, -2);
                using (GraphicsPath icPath = GetRoundedRectPath(ic, Math.Max(2, radius - 2)))
                using (LinearGradientBrush rim = new LinearGradientBrush(Rectangle.Inflate(ic, 0, 1),
                    Color.FromArgb(120, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                using (Pen rimPen = new Pen(rim, 1.3f))
                {
                    g.DrawPath(rimPen, icPath);
                }

                // İnce koyu dış kenar
                using (Pen kenar = new Pen(Color.FromArgb(190, Koyu(renk, 0.35f)), 1f))
                {
                    g.DrawPath(kenar, boxPath);
                }
            }
        }

        private GraphicsPath GetRoundedRectPath(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
            if (diameter <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        // Segoe UI; boyut punto (pt) olarak verilir ama piksel cinsinden oluşturulur.
        // Böylece Windows ölçekleme (%125, %150) açıkken de yazılar sabit koordinatlara sığar.
        private static Font Yazi(float pt, FontStyle stil = FontStyle.Regular)
        {
            return new Font("Segoe UI", pt * 96f / 72f, stil, GraphicsUnit.Pixel);
        }

        private static Color Acik(Color c, float oran)
        {
            return Color.FromArgb(c.A,
                (int)(c.R + (255 - c.R) * oran),
                (int)(c.G + (255 - c.G) * oran),
                (int)(c.B + (255 - c.B) * oran));
        }

        private static Color Koyu(Color c, float oran)
        {
            return Color.FromArgb(c.A,
                (int)(c.R * (1 - oran)),
                (int)(c.G * (1 - oran)),
                (int)(c.B * (1 - oran)));
        }

        private Color RenkEslestir(Renk r)
        {
            switch (r)
            {
                case Renk.Kirmizi: return Color.FromArgb(223, 62, 62);
                case Renk.Mavi: return Color.FromArgb(55, 123, 229);
                case Renk.Yesil: return Color.FromArgb(54, 177, 95);
                case Renk.Sari: return Color.FromArgb(242, 193, 29);
                case Renk.Mor: return Color.FromArgb(152, 72, 201);
                default: return Color.FromArgb(100, 115, 130);
            }
        }

        private string RenkAdi(Renk r)
        {
            switch (r)
            {
                case Renk.Kirmizi: return "Kırmızı";
                case Renk.Mavi: return "Mavi";
                case Renk.Yesil: return "Yeşil";
                case Renk.Sari: return "Sarı";
                case Renk.Mor: return "Mor";
                default: return r.ToString();
            }
        }

        private Color TemizleyiciRengi(Temizleyici t)
        {
            if (t is BombaTemizleyici) return Color.FromArgb(45, 52, 62);
            if (t is JokerTemizleyici) return Color.FromArgb(230, 126, 34);
            return RenkEslestir(t.Renk);
        }
    }
}