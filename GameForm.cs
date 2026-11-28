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
    private const int PipeGapHeight = 160;
    private const int PipeSpacing = 220;   // engeller arası yatay mesafe
    private const float BaseSpeed = 3.0f;

    private readonly Random _random = new();
    private readonly List<Pipe> _pipes = new();
    private Bird _bird = null!;

    private GameState _state = GameState.Ready;

    public GameForm()
    {
        InitializeComponent();
        ResetGame();
        gameTimer.Start();
    }

    /// <summary>Çarpışma hesapları için zemin üstü çizgisinin Y değeri.</summary>
    private int GroundTop => ClientSize.Height - GroundHeight;

    /// <summary>Oyunu başlangıç durumuna (hazır ekranı) getirir.</summary>
    private void ResetGame()
    {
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

    /// <summary>Bir oyun adımında fizik, hareket ve çarpışmayı günceller.</summary>
    private void UpdateWorld()
    {
        _bird.ApplyGravity();

        // Tavana çarpınca kuşu sınırda tut.
        if (_bird.Y < 0)
        {
            _bird.Reset(0);
        }

        float speed = BaseSpeed;
        float rightmost = float.MinValue;
        foreach (Pipe pipe in _pipes)
        {
            pipe.Move(speed);
            rightmost = Math.Max(rightmost, pipe.X);
        }

        foreach (Pipe pipe in _pipes)
        {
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
        }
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
}
