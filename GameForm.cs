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
    }

    private void GameTimer_Tick(object? sender, EventArgs e)
    {
        if (_state == GameState.Running)
        {
            UpdateWorld();
        }
        Invalidate();
    }

    /// <summary>Bir oyun adımında kuşun fiziğini günceller.</summary>
    private void UpdateWorld()
    {
        _bird.ApplyGravity();

        // Tavana çarpınca kuşu sınırda tut.
        if (_bird.Y < 0)
        {
            _bird.Reset(0);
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

        DrawGround(g);
        DrawBird(g);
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
