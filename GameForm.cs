using System.Drawing;
using System.Windows.Forms;

namespace YMH219_FlappyBird;

/// <summary>
/// Flappy Bird benzeri oyunun ana formu.
/// Oyun döngüsü bir <see cref="Timer"/> ile yürütülür; çizim GDI+ ile yapılır.
/// </summary>
public partial class GameForm : Form
{
    private const int GroundHeight = 48;
    private const int PipeSpacing = 220;   // engeller arası yatay mesafe

    private readonly Random _random = new();
    private readonly List<Pipe> _pipes = new();
    private readonly SoundEffects _sounds = new();
    private Bird _bird = null!;

    private GameState _state = GameState.Ready;
    private DifficultyLevel _difficulty = DifficultyLevel.Normal;
    private int _score;
    private int _highScore;

    public GameForm()
    {
        InitializeComponent();
        _highScore = HighScoreStore.Load();
        ResetGame();
        gameTimer.Start();
    }

    /// <summary>Çarpışma hesapları için zemin üstü çizgisinin Y değeri.</summary>
    private int GroundTop => ClientSize.Height - GroundHeight;

    /// <summary>Seçili zorluğa ve skora göre artan oyun hızı (isteğe bağlı geliştirme).</summary>
    private float CurrentSpeed => _difficulty.SpeedFor(_score);

    /// <summary>Seçili zorluğa göre engel boşluğu yüksekliği.</summary>
    private int PipeGapHeight => _difficulty.GapHeight;

    /// <summary>Oyunu başlangıç durumuna (hazır ekranı) getirir.</summary>
    private void ResetGame()
    {
        _score = 0;
        _state = GameState.Ready;
        _bird = new Bird(ClientSize.Width / 4f, ClientSize.Height / 2f);

        _pipes.Clear();
        int firstX = ClientSize.Width + 40;
        for (int i = 0; i < 3; i++)
        {
            _pipes.Add(new Pipe(firstX + i * PipeSpacing, RandomGapTop(), PipeGapHeight, GroundTop));
        }
    }

    /// <summary>Bir engelin geçiş boşluğu için geçerli rastgele bir üst konum üretir.</summary>
    private int RandomGapTop()
    {
        const int margin = 60;
        int min = margin;
        int max = GroundTop - PipeGapHeight - margin;
        if (max < min)
        {
            max = min; // çok küçük ekranlarda güvenli varsayılan
        }
        return _random.Next(min, max + 1);
    }

    private void GameTimer_Tick(object? sender, EventArgs e)
    {
        if (_state == GameState.Running)
        {
            UpdateWorld();
        }
        Invalidate();
    }

    /// <summary>Bir oyun adımında fizik, hareket, skor ve çarpışmayı günceller.</summary>
    private void UpdateWorld()
    {
        _bird.ApplyGravity();

        // Tavana çarpınca kuşu sınırda tut.
        if (_bird.Y < 0)
        {
            _bird.Reset(0);
        }

        float speed = CurrentSpeed;
        float rightmost = float.MinValue;
        foreach (Pipe pipe in _pipes)
        {
            pipe.Move(speed);
            rightmost = Math.Max(rightmost, pipe.X);
        }

        foreach (Pipe pipe in _pipes)
        {
            // Skor: kuş engeli geçtiğinde bir kez puan ver.
            if (!pipe.Scored && pipe.X + Pipe.Width < _bird.X)
            {
                pipe.Scored = true;
                _score++;
                _sounds.PlayScore();
            }

            // Ekran dışına çıkan engeli en sağdaki engelin arkasına taşı.
            if (pipe.IsOffScreen)
            {
                rightmost += PipeSpacing;
                pipe.Recycle(rightmost, RandomGapTop());
            }

            // Çarpışma kontrolü.
            if (pipe.CollidesWith(_bird.Bounds))
            {
                EndGame();
                return;
            }
        }

        // Zemine çarpma.
        if (_bird.Bounds.Bottom >= GroundTop)
        {
            EndGame();
        }
    }

    private void EndGame()
    {
        _state = GameState.GameOver;
        if (_score > _highScore)
        {
            _highScore = _score;
            HighScoreStore.Save(_highScore);
            _sounds.PlayNewRecord();
        }
        else
        {
            _sounds.PlayGameOver();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        switch (e.KeyCode)
        {
            case Keys.Space:
            case Keys.Up:
                HandleFlapKey();
                e.Handled = true;
                break;

            case Keys.Enter:
            case Keys.F2:
                // Yeni Oyun / Yeniden Başlat
                ResetGame();
                e.Handled = true;
                break;

            case Keys.D1:
            case Keys.D2:
            case Keys.D3:
            case Keys.NumPad1:
            case Keys.NumPad2:
            case Keys.NumPad3:
                SelectDifficulty(e.KeyCode);
                e.Handled = true;
                break;

            case Keys.M:
                // Sesi aç / kapat
                _sounds.Toggle();
                e.Handled = true;
                break;
        }
    }

    /// <summary>1/2/3 tuşlarıyla zorluk seçimi. Yalnızca oyun aktif değilken yapılabilir.</summary>
    private void SelectDifficulty(Keys key)
    {
        if (_state == GameState.Running)
        {
            return;
        }

        int index = key switch
        {
            Keys.D1 or Keys.NumPad1 => 0,
            Keys.D2 or Keys.NumPad2 => 1,
            _ => 2
        };
        _difficulty = DifficultyLevel.All[index];
        ResetGame(); // engeller yeni boşluk yüksekliğiyle yeniden oluşturulur
    }

    private void HandleFlapKey()
    {
        switch (_state)
        {
            case GameState.Ready:
                _state = GameState.Running;
                _bird.Flap();
                break;

            case GameState.Running:
                _bird.Flap();
                break;

            case GameState.GameOver:
                ResetGame();
                break;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        DrawPipes(g);
        DrawGround(g);
        DrawBird(g);
        DrawHud(g);
        DrawOverlay(g);
    }

    private void DrawPipes(Graphics g)
    {
        using var body = new SolidBrush(Color.FromArgb(76, 175, 80));
        using var edge = new Pen(Color.FromArgb(56, 142, 60), 3);
        foreach (Pipe pipe in _pipes)
        {
            g.FillRectangle(body, pipe.TopRect);
            g.DrawRectangle(edge, pipe.TopRect);
            g.FillRectangle(body, pipe.BottomRect);
            g.DrawRectangle(edge, pipe.BottomRect);
        }
    }

    private void DrawGround(Graphics g)
    {
        using var ground = new SolidBrush(Color.FromArgb(222, 184, 135));
        using var grass = new SolidBrush(Color.FromArgb(124, 179, 66));
        g.FillRectangle(ground, 0, GroundTop, ClientSize.Width, GroundHeight);
        g.FillRectangle(grass, 0, GroundTop, ClientSize.Width, 8);
    }

    private void DrawBird(Graphics g)
    {
        Rectangle b = _bird.Bounds;
        using var body = new SolidBrush(Color.Gold);
        using var outline = new Pen(Color.DarkGoldenrod, 2);
        g.FillEllipse(body, b);
        g.DrawEllipse(outline, b);

        // Göz
        using var eye = new SolidBrush(Color.White);
        using var pupil = new SolidBrush(Color.Black);
        g.FillEllipse(eye, b.Right - 14, b.Top + 6, 8, 8);
        g.FillEllipse(pupil, b.Right - 11, b.Top + 8, 4, 4);
    }

    private void DrawHud(Graphics g)
    {
        using var font = new Font("Segoe UI", 16, FontStyle.Bold);
        using var brush = new SolidBrush(Color.White);
        using var shadow = new SolidBrush(Color.FromArgb(120, 0, 0, 0));
        string text = $"Skor: {_score}";
        g.DrawString(text, font, shadow, 13, 11);
        g.DrawString(text, font, brush, 12, 10);

        using var smallFont = new Font("Segoe UI", 11, FontStyle.Regular);
        string sound = _sounds.Enabled ? "Açık" : "Kapalı";
        string hs = $"Rekor: {_highScore}   ·   Zorluk: {_difficulty.Name}   ·   Ses (M): {sound}";
        g.DrawString(hs, smallFont, brush, 12, 42);
    }

    private void DrawOverlay(Graphics g)
    {
        if (_state == GameState.Running)
        {
            return;
        }

        using var dim = new SolidBrush(Color.FromArgb(110, 0, 0, 0));
        g.FillRectangle(dim, ClientRectangle);

        using var titleFont = new Font("Segoe UI", 24, FontStyle.Bold);
        using var infoFont = new Font("Segoe UI", 12, FontStyle.Regular);
        using var white = new SolidBrush(Color.White);

        string title = _state == GameState.Ready ? "FLAPPY BIRD" : "GAME OVER";
        string info = _state == GameState.Ready
            ? $"Zorluk: {_difficulty.Name}  (1: Kolay · 2: Normal · 3: Zor)\nBaşlamak için SPACE / YUKARI tuşuna bas"
            : $"Skorun: {_score}   ·   Rekor: {_highScore}\nYeniden başlatmak için ENTER / SPACE";

        DrawCentered(g, title, titleFont, white, -40);
        DrawCentered(g, info, infoFont, white, 20);
    }

    private void DrawCentered(Graphics g, string text, Font font, Brush brush, int yOffset)
    {
        SizeF size = g.MeasureString(text, font);
        float x = (ClientSize.Width - size.Width) / 2f;
        float y = (ClientSize.Height - size.Height) / 2f + yOffset;
        var format = new StringFormat { Alignment = StringAlignment.Center };
        g.DrawString(text, font, brush,
            new RectangleF(0, y, ClientSize.Width, size.Height + 40), format);
    }
}
