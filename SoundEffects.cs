using System.Media;

namespace YMH219_FlappyBird;

/// <summary>
/// Oyun ses efektlerini yönetir (isteğe bağlı geliştirme).
/// Ek ses dosyası gerektirmemesi için Windows sistem sesleri kullanılır.
/// Sesler <see cref="Toggle"/> ile açılıp kapatılabilir.
/// </summary>
public sealed class SoundEffects
{
    /// <summary>Ses efektleri açık mı?</summary>
    public bool Enabled { get; private set; } = true;

    /// <summary>Sesleri açar / kapatır.</summary>
    public void Toggle() => Enabled = !Enabled;

    /// <summary>Bir engel geçildiğinde çalınır.</summary>
    public void PlayScore() => Play(SystemSounds.Asterisk);

    /// <summary>Oyun bittiğinde çalınır.</summary>
    public void PlayGameOver() => Play(SystemSounds.Hand);

    /// <summary>Yeni rekor kırıldığında çalınır.</summary>
    public void PlayNewRecord() => Play(SystemSounds.Exclamation);

    private void Play(SystemSound sound)
    {
        if (!Enabled)
        {
            return;
        }

        try
        {
            sound.Play();
        }
        catch
        {
            // Ses aygıtı yoksa oyun sessiz devam etmelidir.
        }
    }
}
