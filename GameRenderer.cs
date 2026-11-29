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
    private static readonly Color CardText = Color.FromArgb(55, 65, 81);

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
    private Size _skySize;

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
    public void DrawBackground(Graphics g, Size size, int groundTop, float scroll)
    {
        if (_skyBrush == null || _skySize != size)
        {
            _skyBrush?.Dispose();
            _skyBrush = new LinearGradientBrush(new Rectangle(0, 0, size.Width, groundTop + 1),
                SkyTop, SkyBottom, LinearGradientMode.Vertical);
            _skySize = size;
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

    /// <summary>Çimen şeridi ve çizgili, kayan toprak zemini çizer.</summary>
    public void DrawGround(Graphics g, Size size, int groundTop, int groundHeight, float scroll)
    {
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
            using var fill = new SolidBrush(active ? Accent : Color.FromArgb(235, 238, 243));
            g.FillPath(fill, chipPath);
            using var chipText = new SolidBrush(active ? Color.FromArgb(60, 40, 0) : CardText);
            g.DrawString($"{i + 1}  {level.Name}", _chipFont, chipText,
                new RectangleF(chip.X, chip.Y + 5, chip.Width, chip.Height), center);
        }

        g.DrawString("SPACE / YUKARI  ile zıpla ve başla", _textFont, text,
            new RectangleF(card.X, card.Y + 84, card.Width, 22), center);
        using var muted = new SolidBrush(Color.FromArgb(120, 128, 140));
        g.DrawString("M: ses   ·   ENTER: yeniden başlat", _textFont, muted,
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

    private static void DrawCard(Graphics g, RectangleF card)
    {
        using (var shadowPath = RoundedRect(new RectangleF(card.X + 4, card.Y + 6, card.Width, card.Height), 18))
        using (var shadow = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
        {
            g.FillPath(shadow, shadowPath);
        }
        using var path = RoundedRect(card, 18);
        using var fill = new SolidBrush(Color.FromArgb(248, 252, 253, 255));
        using var border = new Pen(Color.FromArgb(222, 166, 60), 3);
        g.FillPath(fill, path);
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
        _scoreFont.Dispose();
        _titleFont.Dispose();
        _labelFont.Dispose();
        _textFont.Dispose();
        _chipFont.Dispose();
        _valueFont.Dispose();
    }
}
