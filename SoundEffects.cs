using System.Media;
using static YMH219_FlappyBird.ToneSynth;

namespace YMH219_FlappyBird;

/// <summary>
/// Oyun ses efektlerini yönetir (isteğe bağlı geliştirme).
/// Sesler <see cref="ToneSynth"/> ile uygulama açılırken bellekte üretilir; ek dosya gerekmez.
/// Sesler <see cref="Toggle"/> ile açılıp kapatılabilir.
/// </summary>
public sealed class SoundEffects : IDisposable
{
    // Nota frekansları (Hz)
    private const double C5 = 523.25, E5 = 659.26, G5 = 783.99;
    private const double C6 = 1046.50, E6 = 1318.51, G6 = 1567.98, C7 = 2093.00;

    private readonly SoundPlayer? _score;
    private readonly SoundPlayer? _gameOver;
    private readonly SoundPlayer? _newRecord;

    public SoundEffects()
    {
        try
        {
            // Engel geçildiğinde: kısa, ince iki notalı zil
            _score = CreatePlayer(Render(
                new Note(C6, 0.00, 0.30, 0.22),
                new Note(E6, 0.07, 0.38, 0.20)));

            // Oyun bittiğinde: yumuşak, alçalan üç nota
            _gameOver = CreatePlayer(Render(
                new Note(G5, 0.00, 0.45, 0.26),
                new Note(E5, 0.16, 0.45, 0.24),
                new Note(C5, 0.32, 0.80, 0.24)));

            // Yeni rekor: yükselen, parıltılı arpej
            _newRecord = CreatePlayer(Render(
                new Note(C6, 0.00, 0.35, 0.18),
                new Note(E6, 0.09, 0.35, 0.18),
                new Note(G6, 0.18, 0.40, 0.18),
                new Note(C7, 0.27, 0.90, 0.16)));
        }
        catch
        {
            // Ses hazırlanamazsa oyun sessiz devam eder.
        }
    }

    /// <summary>Ses efektleri açık mı?</summary>
    public bool Enabled { get; private set; } = true;

    /// <summary>Sesleri açar / kapatır.</summary>
    public void Toggle() => Enabled = !Enabled;

    /// <summary>Bir engel geçildiğinde çalınır.</summary>
    public void PlayScore() => Play(_score);

    /// <summary>Oyun bittiğinde çalınır.</summary>
    public void PlayGameOver() => Play(_gameOver);

    /// <summary>Yeni rekor kırıldığında çalınır.</summary>
    public void PlayNewRecord() => Play(_newRecord);

    private static SoundPlayer CreatePlayer(byte[] wav)
    {
        var player = new SoundPlayer(new MemoryStream(wav));
        player.Load();
        return player;
    }

    private void Play(SoundPlayer? player)
    {
        if (!Enabled || player == null)
        {
            return;
        }

        try
        {
            player.Play(); // eşzamansız çalar, oyun döngüsünü bekletmez
        }
        catch
        {
            // Ses aygıtı yoksa oyun sessiz devam etmelidir.
        }
    }

    public void Dispose()
    {
        _score?.Dispose();
        _gameOver?.Dispose();
        _newRecord?.Dispose();
    }
}
