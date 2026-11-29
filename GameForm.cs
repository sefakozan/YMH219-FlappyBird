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
    private readonly GameRenderer _renderer = new();
    private Bird _bird = null!;

    private GameState _state = GameState.Ready;
    private DifficultyLevel _difficulty = DifficultyLevel.Normal;
    private int _score;
    private int _highScore;
    private bool _newRecord;

    /// <summary>Arka plan ve zeminin kayma miktarı (yalnızca görsel; parallax için).</summary>
    private float _scroll;

    /// <summary>Kanat çırpma ve süzülme animasyonları için kare sayacı.</summary>
    private int _frame;

    public GameForm()
    {
        InitializeComponent();
        _highScore = HighScoreStore.Load();
        ResetGame();
        gameTimer.Start();
        FormClosed += (_, _) =>
        {
            _renderer.Dispose();
            _sounds.Dispose();
        };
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
        _newRecord = false;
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
        _frame++;
        if (_state == GameState.Running)
        {
            _scroll += CurrentSpeed;
            UpdateWorld();
        }
        else if (_state == GameState.Ready)
        {
            _scroll += 1.5f; // başlangıç ekranında arka plan yavaşça kayar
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
            _newRecord = true;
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

            case Keys.N:
                // Gündüz / gece (neon şehir) teması
                _renderer.NightMode = !_renderer.NightMode;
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
        GameRenderer.Prepare(g);

        _renderer.DrawBackground(g, ClientSize, GroundTop, _scroll, _frame);
        foreach (Pipe pipe in _pipes)
        {
            _renderer.DrawPipe(g, pipe);
        }
        _renderer.DrawGround(g, ClientSize, GroundTop, GroundHeight, _scroll);

        // Başlangıç ekranında kuş olduğu yerde hafifçe süzülür.
        float bob = _state == GameState.Ready ? (float)Math.Sin(_frame * 0.12) * 6f : 0f;
        _renderer.DrawBird(g, _bird, _frame, bob, flapping: _state != GameState.GameOver);

        _renderer.DrawHud(g, ClientSize, _score, _highScore, _difficulty.Name, _sounds.Enabled,
            showScore: _state == GameState.Running);

        if (_state == GameState.Ready)
        {
            _renderer.DrawReadyCard(g, ClientSize, _difficulty);
        }
        else if (_state == GameState.GameOver)
        {
            _renderer.DrawGameOverCard(g, ClientSize, _score, _highScore, _newRecord);
        }
    }
}
