using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace YMH219_FlappyBird;

/// <summary>
/// Oyun sahnesini GDI+ ile çizer: gökyüzü, bulutlar, tepeler, borular, zemin, kuş,
/// skor göstergesi ve başlangıç / oyun sonu kartları.
/// Oyun mantığından bağımsızdır; yalnızca kendisine verilen durumu çizer.
/// </summary>
public sealed class GameRenderer : IDisposable
{
    // --- Renk paleti ---
    private static readonly Color SkyTop = Color.FromArgb(64, 170, 230);
    private static readonly Color SkyBottom = Color.FromArgb(190, 232, 250);
    private static readonly Color HillFar = Color.FromArgb(160, 214, 178);
    private static readonly Color HillNear = Color.FromArgb(104, 186, 118);
    private static readonly Color PipeLight = Color.FromArgb(140, 222, 90);
    private static readonly Color PipeDark = Color.FromArgb(58, 140, 44);
    private static readonly Color PipeEdge = Color.FromArgb(34, 92, 30);
    private static readonly Color GrassLight = Color.FromArgb(132, 204, 60);
    private static readonly Color GrassDark = Color.FromArgb(86, 156, 36);
    private static readonly Color DirtLight = Color.FromArgb(232, 206, 140);
    private static readonly Color DirtDark = Color.FromArgb(214, 180, 110);
    private static readonly Color Accent = Color.FromArgb(255, 183, 3);

    // --- Gece (neon şehir) paleti ---
    private static readonly Color NightTop = Color.FromArgb(10, 8, 34);
    private static readonly Color NightBottom = Color.FromArgb(64, 28, 96);
    private static readonly Color NeonCyan = Color.FromArgb(0, 229, 255);
    private static readonly Color NeonPink = Color.FromArgb(255, 64, 200);
    private static readonly Color CityFar = Color.FromArgb(42, 30, 84);
    private static readonly Color CityNear = Color.FromArgb(22, 16, 50);

    /// <summary>Yıldızlar: (yatay oran, dikey oran, boyut, faz). Sabit tohumla üretilir, titremez.</summary>
    private static readonly (float X, float Y, float Size, float Phase)[] Stars = CreateStars(70);

    /// <summary>Bulut konumları: (yatay oran, y, ölçek).</summary>
    private static readonly (float X, float Y, float Scale)[] Clouds =
    {
        (0.05f, 95, 1.0f), (0.45f, 160, 0.7f), (0.80f, 70, 0.9f), (1.20f, 210, 0.6f)
    };

    private readonly Font _scoreFont = new("Segoe UI", 40, FontStyle.Bold);
    private readonly Font _titleFont = new("Segoe UI", 30, FontStyle.Bold);
    private readonly Font _labelFont = new("Segoe UI", 9, FontStyle.Bold);
    private readonly Font _textFont = new("Segoe UI", 10.5f, FontStyle.Regular);
    private readonly Font _chipFont = new("Segoe UI", 9.5f, FontStyle.Bold);
    private readonly Font _valueFont = new("Segoe UI", 22, FontStyle.Bold);

    private LinearGradientBrush? _skyBrush;
    private LinearGradientBrush? _nightBrush;
    private Size _skySize;

    /// <summary>Gece modu açıkken sahne "neon şehir" temasıyla çizilir (N tuşu).</summary>
    public bool NightMode { get; set; }

    private Color CardText => NightMode ? Color.FromArgb(236, 236, 255) : Color.FromArgb(55, 65, 81);
    private Color MutedText => NightMode ? Color.FromArgb(165, 160, 215) : Color.FromArgb(120, 128, 140);

    public static void Prepare(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
    }

    // ------------------------------------------------------------------
    // Arka plan
    // ------------------------------------------------------------------

    /// <summary>Gökyüzü, güneş, bulutlar ve tepeleri çizer. Katmanlar farklı hızlarda kayar (parallax).</summary>
    public void DrawBackground(Graphics g, Size size, int groundTop, float scroll, int frame)
    {
        if (_skyBrush == null || _nightBrush == null || _skySize != size)
        {
            _skyBrush?.Dispose();
            _nightBrush?.Dispose();
            var area = new Rectangle(0, 0, size.Width, groundTop + 1);
            _skyBrush = new LinearGradientBrush(area, SkyTop, SkyBottom, LinearGradientMode.Vertical);
            _nightBrush = new LinearGradientBrush(area, NightTop, NightBottom, LinearGradientMode.Vertical);
            _skySize = size;
        }

        if (NightMode)
        {
            DrawNightBackground(g, size, groundTop, scroll, frame);
            return;
        }

        g.FillRectangle(_skyBrush, 0, 0, size.Width, groundTop);

        // Güneş ve yumuşak ışık halesi
        using (var glow = new SolidBrush(Color.FromArgb(60, 255, 244, 200)))
        using (var sun = new SolidBrush(Color.FromArgb(255, 248, 214)))
        {
            g.FillEllipse(glow, size.Width - 150, 40, 110, 110);
            g.FillEllipse(sun, size.Width - 125, 65, 60, 60);
        }

        // Bulutlar (en yavaş katman)
        float span = size.Width + 200;
        using (var cloud = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
        {
            foreach (var c in Clouds)
            {
                float x = Wrap(c.X * span - scroll * 0.15f, span) - 120;
                DrawCloud(g, cloud, x, c.Y, c.Scale);
            }
        }

        // Uzak ve yakın tepeler
        DrawHills(g, size.Width, groundTop, scroll * 0.25f, 70, 140, HillFar);
        DrawHills(g, size.Width, groundTop, scroll * 0.5f, 40, 95, HillNear);
    }

    /// <summary>Gece: yıldızlar, hilal ay, iki katman ışıklı gökdelen silueti ve yer sisi.</summary>
    private void DrawNightBackground(Graphics g, Size size, int groundTop, float scroll, int frame)
    {
        g.FillRectangle(_nightBrush!, 0, 0, size.Width, groundTop);

        // Yanıp sönen yıldızlar
        float span = size.Width + 40;
        foreach (var star in Stars)
        {
            int alpha = (int)(90 + 165 * Math.Abs(Math.Sin(frame * 0.04 + star.Phase)));
            float x = Wrap(star.X * span - scroll * 0.05f, span) - 20;
            float y = star.Y * groundTop * 0.62f;
            using var brush = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255));
            g.FillEllipse(brush, x, y, star.Size, star.Size);
        }

        // Hilal ay: dolunayın üzerine gökyüzü renginde kaydırılmış bir daire çizilir.
        float mx = size.Width - 130, my = 60;
        using (var glow = new SolidBrush(Color.FromArgb(40, 200, 190, 255)))
        using (var moon = new SolidBrush(Color.FromArgb(246, 240, 214)))
        {
            g.FillEllipse(glow, mx - 22, my - 22, 104, 104);
            g.FillEllipse(moon, mx, my, 60, 60);

            // Hilali oluşturan daire yalnızca ayın içine çizilir; hale bozulmaz.
            using var moonClip = new GraphicsPath();
            moonClip.AddEllipse(mx, my, 60, 60);
            GraphicsState state = g.Save();
            g.SetClip(moonClip);
            using var shade = new SolidBrush(Color.FromArgb(236, 32, 22, 70));
            g.FillEllipse(shade, mx + 18, my - 8, 58, 58);
            g.Restore(state);
        }

        DrawSkyline(g, size.Width, groundTop, scroll * 0.2f, 120, 250, 64, CityFar,
            Color.FromArgb(150, 255, 210, 120), seed: 11);
        DrawSkyline(g, size.Width, groundTop, scroll * 0.45f, 60, 150, 52, CityNear,
            Color.FromArgb(190, 120, 225, 255), seed: 29);

        // Zemine yakın pembe sis
        var fogRect = new Rectangle(0, groundTop - 70, size.Width, 71);
        using var fog = new LinearGradientBrush(fogRect, Color.FromArgb(0, NeonPink), Color.FromArgb(70, NeonPink),
            LinearGradientMode.Vertical);
        g.FillRectangle(fog, fogRect);
    }

    /// <summary>Kayan gökdelen siluetleri; pencere ışıkları bina sırasına göre sabit üretilir.</summary>
    private static void DrawSkyline(Graphics g, int width, int groundTop, float offset, int minH, int maxH,
        int buildingWidth, Color color, Color windowColor, int seed)
    {
        float start = -Wrap(offset, buildingWidth) - buildingWidth;
        int index = (int)Math.Floor(offset / buildingWidth);
        using var body = new SolidBrush(color);
        using var window = new SolidBrush(windowColor);
        for (float x = start; x < width + buildingWidth; x += buildingWidth, index++)
        {
            int hash = Math.Abs(index * 7919 + seed * 104729) % 1000;
            int h = minH + hash % (maxH - minH);
            int w = buildingWidth - 6 - hash % 12;
            float top = groundTop - h;
            g.FillRectangle(body, x, top, w, h);
            if (hash % 3 == 0)
            {
                g.FillRectangle(body, x + w / 2f - 2, top - 14, 3, 14); // anten
            }

            // Pencereler
            for (int row = 0; row * 14 + 12 < h - 10; row++)
            {
                for (int col = 0; col * 10 + 10 < w - 4; col++)
                {
                    if ((hash + row * 31 + col * 17) % 5 == 0)
                    {
                        g.FillRectangle(window, x + 6 + col * 10, top + 10 + row * 14, 4, 6);
                    }
                }
            }
        }
    }

    private static (float, float, float, float)[] CreateStars(int count)
    {
        var random = new Random(219);
        var stars = new (float, float, float, float)[count];
        for (int i = 0; i < count; i++)
        {
            stars[i] = ((float)random.NextDouble(), (float)random.NextDouble(),
                1.2f + (float)random.NextDouble() * 1.8f, (float)(random.NextDouble() * Math.PI * 2));
        }
        return stars;
    }

    private static void DrawCloud(Graphics g, Brush brush, float x, float y, float s)
    {
        // Üst üste binen elipslerle yumuşak kenarlı bulut (tek path, tek renk geçişi)
        using var path = new GraphicsPath();
        path.AddEllipse(x, y + 14 * s, 54 * s, 32 * s);
        path.AddEllipse(x + 24 * s, y, 56 * s, 44 * s);
        path.AddEllipse(x + 58 * s, y + 10 * s, 50 * s, 34 * s);
        path.AddEllipse(x + 16 * s, y + 20 * s, 76 * s, 28 * s);
        path.FillMode = FillMode.Winding;
        g.FillPath(brush, path);
    }

    private static void DrawHills(Graphics g, int width, int groundTop, float offset,
        int minHeight, int maxHeight, Color color)
    {
        const int hillWidth = 180;
        float start = -Wrap(offset, hillWidth) - hillWidth;
        using var brush = new SolidBrush(color);
        int index = (int)Math.Floor(offset / hillWidth);
        for (float x = start; x < width + hillWidth; x += hillWidth, index++)
        {
            // Her tepe için konumdan türetilen sabit (titremeyen) bir yükseklik
            int h = minHeight + Math.Abs(index * 37 % (maxHeight - minHeight));
            g.FillEllipse(brush, x - 30, groundTop - h, hillWidth + 60, h * 2);
        }
    }

    // ------------------------------------------------------------------
    // Borular ve zemin
    // ------------------------------------------------------------------

    public void DrawPipe(Graphics g, Pipe pipe)
    {
        if (NightMode)
        {
            DrawNeonPipe(g, pipe.TopRect, capAtBottom: true);
            DrawNeonPipe(g, pipe.BottomRect, capAtBottom: false);
            return;
        }
        DrawPipeBody(g, pipe.TopRect, capAtBottom: true);
        DrawPipeBody(g, pipe.BottomRect, capAtBottom: false);
    }

    private static void DrawPipeBody(Graphics g, Rectangle body, bool capAtBottom)
    {
        if (body.Height <= 0)
        {
            return;
        }

        const int capHeight = 26;
        const int capOverhang = 5;

        using var gradient = new LinearGradientBrush(
            new Rectangle(body.X - capOverhang, 0, body.Width + capOverhang * 2, 1),
            PipeLight, PipeDark, LinearGradientMode.Horizontal);
        gradient.SetBlendTriangularShape(0.35f);
        using var edge = new Pen(PipeEdge, 2.5f);
        using var shine = new SolidBrush(Color.FromArgb(70, 255, 255, 255));

        g.FillRectangle(gradient, body);
        g.DrawRectangle(edge, body);
        g.FillRectangle(shine, body.X + 8, body.Y, 6, body.Height);

        // Borunun ağız kısmı (geçiş boşluğuna bakan geniş başlık)
        int capY = capAtBottom ? body.Bottom - capHeight : body.Y;
        var cap = new Rectangle(body.X - capOverhang, capY, body.Width + capOverhang * 2, capHeight);
        g.FillRectangle(gradient, cap);
        g.DrawRectangle(edge, cap);
        g.FillRectangle(shine, cap.X + 8, cap.Y + 3, 6, cap.Height - 6);
    }

    /// <summary>Gece: koyu gövdeli, kenarları parlayan neon tüp.</summary>
    private static void DrawNeonPipe(Graphics g, Rectangle body, bool capAtBottom)
    {
        if (body.Height <= 0)
        {
            return;
        }

        const int capHeight = 22;
        const int capOverhang = 6;
        int capY = capAtBottom ? body.Bottom - capHeight : body.Y;
        var cap = new Rectangle(body.X - capOverhang, capY, body.Width + capOverhang * 2, capHeight);

        using (var fill = new LinearGradientBrush(new Rectangle(body.X, 0, body.Width, 1),
                   Color.FromArgb(46, 30, 92), Color.FromArgb(16, 10, 40), LinearGradientMode.Horizontal))
        {
            g.FillRectangle(fill, body);
        }
        DrawGlowRect(g, body, NeonCyan);

        // İç ışık şeritleri
        using (var stripe = new Pen(Color.FromArgb(110, NeonCyan), 2))
        {
            g.DrawLine(stripe, body.X + 12, body.Y, body.X + 12, body.Bottom);
            g.DrawLine(stripe, body.Right - 12, body.Y, body.Right - 12, body.Bottom);
        }

        using (var capFill = new SolidBrush(Color.FromArgb(58, 22, 80)))
        {
            g.FillRectangle(capFill, cap);
        }
        DrawGlowRect(g, cap, NeonPink);
    }

    /// <summary>Dikdörtgeni, giderek incelen yarı saydam çizgilerle "parlayan" kenarla çizer.</summary>
    private static void DrawGlowRect(Graphics g, Rectangle rect, Color color)
    {
        for (int i = 4; i >= 1; i--)
        {
            using var glow = new Pen(Color.FromArgb(28, color), i * 4) { LineJoin = LineJoin.Round };
            g.DrawRectangle(glow, rect);
        }
        using var core = new Pen(Color.FromArgb(240, Blend(color, Color.White, 0.45f)), 2f);
        g.DrawRectangle(core, rect);
    }

    private static Color Blend(Color a, Color b, float t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    /// <summary>Çimen şeridi ve çizgili, kayan toprak zemini çizer.</summary>
    public void DrawGround(Graphics g, Size size, int groundTop, int groundHeight, float scroll)
    {
        if (NightMode)
        {
            DrawNightGround(g, size, groundTop, groundHeight, scroll);
            return;
        }

        using (var dirt = new SolidBrush(DirtLight))
        {
            g.FillRectangle(dirt, 0, groundTop, size.Width, groundHeight);
        }

        // Kayan çapraz çizgiler (boru hızıyla aynı)
        const int stripe = 24;
        float offset = Wrap(scroll, stripe * 2);
        using (var stripes = new SolidBrush(DirtDark))
        {
            var clip = g.Clip;
            g.SetClip(new Rectangle(0, groundTop + 14, size.Width, groundHeight));
            for (float x = -offset - stripe * 2; x < size.Width + stripe * 2; x += stripe * 2)
            {
                PointF[] band =
                {
                    new(x, groundTop + groundHeight), new(x + stripe, groundTop + groundHeight),
                    new(x + stripe * 2, groundTop + 14), new(x + stripe, groundTop + 14)
                };
                g.FillPolygon(stripes, band);
            }
            g.Clip = clip;
        }

        using (var grass = new LinearGradientBrush(new Rectangle(0, groundTop, 1, 15),
                   GrassLight, GrassDark, LinearGradientMode.Vertical))
        {
            g.FillRectangle(grass, 0, groundTop, size.Width, 14);
        }
        using (var line = new Pen(Color.FromArgb(70, 120, 40), 2))
        {
            g.DrawLine(line, 0, groundTop, size.Width, groundTop);
            g.DrawLine(line, 0, groundTop + 14, size.Width, groundTop + 14);
        }
    }

    /// <summary>Gece: koyu yol, neon kenar çizgisi ve kayan şerit işaretleri.</summary>
    private static void DrawNightGround(Graphics g, Size size, int groundTop, int groundHeight, float scroll)
    {
        using (var road = new SolidBrush(Color.FromArgb(20, 16, 38)))
        {
            g.FillRectangle(road, 0, groundTop, size.Width, groundHeight);
        }
        for (int i = 4; i >= 1; i--)
        {
            using var glow = new Pen(Color.FromArgb(34, NeonPink), i * 4);
            g.DrawLine(glow, 0, groundTop, size.Width, groundTop);
        }
        using (var edge = new Pen(Blend(NeonPink, Color.White, 0.4f), 2))
        {
            g.DrawLine(edge, 0, groundTop, size.Width, groundTop);
        }

        const int dash = 30, spacing = 64;
        float offset = Wrap(scroll, spacing);
        using var lane = new SolidBrush(Color.FromArgb(200, NeonCyan));
        float y = groundTop + groundHeight / 2f;
        for (float x = -offset; x < size.Width; x += spacing)
        {
            g.FillRectangle(lane, x, y - 2, dash, 4);
        }
    }

    // ------------------------------------------------------------------
    // Kuş
    // ------------------------------------------------------------------

    /// <summary>
    /// Kuşu çizer. Gövde hızına göre eğilir (yükselirken yukarı, düşerken aşağı bakar),
    /// kanat <paramref name="frame"/> sayacına göre çırpar.
    /// </summary>
    public void DrawBird(Graphics g, Bird bird, int frame, float bobOffset, bool flapping)
    {
        Rectangle b = bird.Bounds;
        float cx = b.X + b.Width / 2f;
        float cy = b.Y + b.Height / 2f + bobOffset;
        float angle = Math.Clamp(bird.Velocity * 5f, -25f, 80f);

        GraphicsState state = g.Save();
        g.TranslateTransform(cx, cy);
        g.RotateTransform(angle);

        float w = b.Width * 1.2f;
        float h = b.Height;
        var body = new RectangleF(-w / 2, -h / 2, w, h);

        // Gölge
        using (var shadow = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
        {
            g.FillEllipse(shadow, body.X + 2, body.Y + 4, body.Width, body.Height);
        }

        // Gövde
        using (var bodyBrush = new LinearGradientBrush(body, Color.FromArgb(255, 222, 89),
                   Color.FromArgb(247, 151, 30), LinearGradientMode.Vertical))
        using (var outline = new Pen(Color.FromArgb(120, 70, 20), 2f))
        {
            g.FillEllipse(bodyBrush, body);
            using var belly = new SolidBrush(Color.FromArgb(255, 241, 190));
            g.FillEllipse(belly, -w * 0.15f, h * 0.02f, w * 0.55f, h * 0.42f);
            g.DrawEllipse(outline, body);
        }

        // Kanat (üç pozisyon arasında çırpar)
        int phase = flapping ? frame / 3 % 3 : 1;
        float wingY = phase switch { 0 => -h * 0.32f, 1 => -h * 0.08f, _ => h * 0.12f };
        var wing = new RectangleF(-w * 0.42f, wingY, w * 0.46f, h * 0.36f);
        using (var wingBrush = new SolidBrush(Color.FromArgb(255, 250, 235)))
        using (var wingPen = new Pen(Color.FromArgb(120, 70, 20), 1.6f))
        {
            g.FillEllipse(wingBrush, wing);
            g.DrawEllipse(wingPen, wing);
        }

        // Göz
        using (var eye = new SolidBrush(Color.White))
        using (var eyePen = new Pen(Color.FromArgb(120, 70, 20), 1.4f))
        using (var pupil = new SolidBrush(Color.FromArgb(30, 30, 30)))
        {
            var eyeRect = new RectangleF(w * 0.08f, -h * 0.40f, h * 0.42f, h * 0.42f);
            g.FillEllipse(eye, eyeRect);
            g.DrawEllipse(eyePen, eyeRect);
            g.FillEllipse(pupil, eyeRect.X + eyeRect.Width * 0.48f, eyeRect.Y + eyeRect.Height * 0.28f,
                eyeRect.Width * 0.36f, eyeRect.Height * 0.42f);
        }

        // Gaga
        using (var beak = new SolidBrush(Color.FromArgb(244, 96, 54)))
        using (var beakPen = new Pen(Color.FromArgb(150, 50, 20), 1.4f))
        {
            PointF[] beakShape =
            {
                new(w * 0.30f, -h * 0.02f), new(w * 0.68f, h * 0.10f), new(w * 0.30f, h * 0.26f)
            };
            g.FillPolygon(beak, beakShape);
            g.DrawPolygon(beakPen, beakShape);
        }

        g.Restore(state);
    }

    // ------------------------------------------------------------------
    // Skor göstergesi ve kartlar
    // ------------------------------------------------------------------

    /// <summary>Üstte ortalı büyük skor ve sol üstte bilgi rozetini çizer.</summary>
    public void DrawHud(Graphics g, Size size, int score, int highScore, string difficulty, bool soundOn,
        bool showScore)
    {
        if (showScore)
        {
            DrawOutlinedText(g, score.ToString(), _scoreFont, new PointF(size.Width / 2f, 52), Color.White, 6f);
        }

        // Sol altta, zeminin üzerinde küçük bilgi rozeti (skoru kapatmaz).
        string info = $"Rekor {highScore}   ·   {difficulty}   ·   Ses {(soundOn ? "açık" : "kapalı")} (M)";
        SizeF textSize = g.MeasureString(info, _labelFont);
        var pill = new RectangleF(12, 12, textSize.Width + 24, 26);
        if (showScore)
        {
            pill.Y = size.Height - 48 - 38;
        }

        using var bg = new SolidBrush(Color.FromArgb(110, 0, 0, 0));
        using var path = RoundedRect(pill, 13);
        g.FillPath(bg, path);
        using var white = new SolidBrush(Color.White);
        g.DrawString(info, _labelFont, white, pill.X + 12, pill.Y + (pill.Height - textSize.Height) / 2);
    }

    /// <summary>Başlangıç ekranı: başlık, zorluk seçimi ve kontroller.</summary>
    public void DrawReadyCard(Graphics g, Size size, DifficultyLevel selected)
    {
        DrawOutlinedText(g, "FLAPPY BIRD", _titleFont, new PointF(size.Width / 2f, size.Height * 0.22f),
            Color.FromArgb(255, 220, 80), 7f);

        var card = new RectangleF(size.Width / 2f - 170, size.Height * 0.61f, 340, 150);
        DrawCard(g, card);

        using var text = new SolidBrush(CardText);
        using var center = new StringFormat { Alignment = StringAlignment.Center };
        g.DrawString("ZORLUK", _labelFont, text, new RectangleF(card.X, card.Y + 14, card.Width, 20), center);

        // Zorluk seçenekleri (seçili olan vurgulu)
        const float chipW = 92, chipH = 28, gap = 10;
        float chipsX = card.X + (card.Width - (chipW * 3 + gap * 2)) / 2;
        for (int i = 0; i < DifficultyLevel.All.Count; i++)
        {
            DifficultyLevel level = DifficultyLevel.All[i];
            bool active = level == selected;
            var chip = new RectangleF(chipsX + i * (chipW + gap), card.Y + 38, chipW, chipH);
            using var chipPath = RoundedRect(chip, 14);
            using var fill = new SolidBrush(active ? Accent
                : NightMode ? Color.FromArgb(54, 46, 100) : Color.FromArgb(235, 238, 243));
            g.FillPath(fill, chipPath);
            using var chipText = new SolidBrush(active ? Color.FromArgb(60, 40, 0) : CardText);
            g.DrawString($"{i + 1}  {level.Name}", _chipFont, chipText,
                new RectangleF(chip.X, chip.Y + 5, chip.Width, chip.Height), center);
        }

        g.DrawString("SPACE / YUKARI  ile zıpla ve başla", _textFont, text,
            new RectangleF(card.X, card.Y + 84, card.Width, 22), center);
        using var muted = new SolidBrush(MutedText);
        g.DrawString("M: ses   ·   N: gece modu   ·   ENTER: yeni oyun", _textFont, muted,
            new RectangleF(card.X, card.Y + 110, card.Width, 22), center);
    }

    /// <summary>Oyun sonu kartı: madalya, skor, rekor ve yeni rekor rozeti.</summary>
    public void DrawGameOverCard(Graphics g, Size size, int score, int highScore, bool newRecord)
    {
        using (var dim = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
        {
            g.FillRectangle(dim, 0, 0, size.Width, size.Height);
        }

        DrawOutlinedText(g, "OYUN BİTTİ", _titleFont, new PointF(size.Width / 2f, size.Height * 0.24f),
            Color.FromArgb(255, 120, 90), 7f);

        var card = new RectangleF(size.Width / 2f - 165, size.Height * 0.34f, 330, 170);
        DrawCard(g, card);

        // Madalya (skora göre bronz / gümüş / altın)
        Color medal = score >= 20 ? Color.FromArgb(255, 201, 40)
            : score >= 10 ? Color.FromArgb(200, 206, 214)
            : score >= 5 ? Color.FromArgb(205, 127, 50)
            : Color.FromArgb(225, 228, 234);
        var medalRect = new RectangleF(card.X + 28, card.Y + 42, 76, 76);
        using (var medalBrush = new SolidBrush(medal))
        using (var medalPen = new Pen(Color.FromArgb(70, 0, 0, 0), 3))
        using (var inner = new Pen(Color.FromArgb(110, 255, 255, 255), 3))
        {
            g.FillEllipse(medalBrush, medalRect);
            g.DrawEllipse(medalPen, medalRect);
            g.DrawEllipse(inner, RectangleF.Inflate(medalRect, -9, -9));
        }
        using var text = new SolidBrush(CardText);
        using var center = new StringFormat { Alignment = StringAlignment.Center };
        g.DrawString("MADALYA", _labelFont, text, new RectangleF(medalRect.X - 10, card.Y + 16, 96, 18), center);

        // Skor ve rekor
        using var right = new StringFormat { Alignment = StringAlignment.Far };
        float colX = card.Right - 150;
        g.DrawString("SKOR", _labelFont, text, new RectangleF(colX, card.Y + 16, 125, 18), right);
        g.DrawString(score.ToString(), _valueFont, text, new RectangleF(colX, card.Y + 32, 125, 40), right);
        g.DrawString("EN İYİ", _labelFont, text, new RectangleF(colX, card.Y + 84, 125, 18), right);
        g.DrawString(highScore.ToString(), _valueFont, text, new RectangleF(colX, card.Y + 100, 125, 40), right);

        if (newRecord)
        {
            var badge = new RectangleF(colX + 5, card.Y + 140, 70, 20);
            using var badgePath = RoundedRect(badge, 10);
            using var badgeFill = new SolidBrush(Color.FromArgb(239, 68, 68));
            g.FillPath(badgeFill, badgePath);
            using var white = new SolidBrush(Color.White);
            g.DrawString("YENİ!", _labelFont, white, new RectangleF(badge.X, badge.Y + 2, badge.Width, 18), center);
        }

        using var hint = new SolidBrush(Color.White);
        g.DrawString("ENTER / SPACE ile yeniden başla", _textFont, hint,
            new RectangleF(0, card.Bottom + 18, size.Width, 24), center);
    }

    // ------------------------------------------------------------------
    // Yardımcılar
    // ------------------------------------------------------------------

    private void DrawCard(Graphics g, RectangleF card)
    {
        using (var shadowPath = RoundedRect(new RectangleF(card.X + 4, card.Y + 6, card.Width, card.Height), 18))
        using (var shadow = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
        {
            g.FillPath(shadow, shadowPath);
        }
        using var path = RoundedRect(card, 18);
        using var fill = new SolidBrush(NightMode ? Color.FromArgb(236, 26, 20, 58) : Color.FromArgb(248, 252, 253, 255));
        g.FillPath(fill, path);
        if (NightMode)
        {
            for (int i = 3; i >= 1; i--)
            {
                using var glow = new Pen(Color.FromArgb(34, NeonCyan), i * 4);
                g.DrawPath(glow, path);
            }
        }
        using var border = new Pen(NightMode ? Blend(NeonCyan, Color.White, 0.35f) : Color.FromArgb(222, 166, 60), 3);
        g.DrawPath(border, path);
    }

    /// <summary>Kenarı koyu çizgili, ortalanmış büyük yazı çizer.</summary>
    private static void DrawOutlinedText(Graphics g, string text, Font font, PointF center, Color fill, float outline)
    {
        using var path = new GraphicsPath();
        float emSize = g.DpiY * font.SizeInPoints / 72f;
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        path.AddString(text, font.FontFamily, (int)font.Style, emSize, center, format);

        using var pen = new Pen(Color.FromArgb(40, 40, 50), outline) { LineJoin = LineJoin.Round };
        using var brush = new SolidBrush(fill);
        g.DrawPath(pen, path);
        g.FillPath(brush, path);
    }

    private static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        float d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>Değeri [0, length) aralığına sarar (negatifler dahil).</summary>
    private static float Wrap(float value, float length) => ((value % length) + length) % length;

    public void Dispose()
    {
        _skyBrush?.Dispose();
        _nightBrush?.Dispose();
        _scoreFont.Dispose();
        _titleFont.Dispose();
        _labelFont.Dispose();
        _textFont.Dispose();
        _chipFont.Dispose();
        _valueFont.Dispose();
    }
}
