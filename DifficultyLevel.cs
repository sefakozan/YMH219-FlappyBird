namespace YMH219_FlappyBird;

/// <summary>
/// Oyunun zorluk seviyesini temsil eder (isteğe bağlı geliştirme).
/// Her seviye başlangıç hızını, engel boşluğunu ve skora bağlı hız artışını belirler.
/// </summary>
public sealed class DifficultyLevel
{
    public static readonly DifficultyLevel Easy = new("Kolay", baseSpeed: 2.5f, gapHeight: 190, speedPerScore: 0.10f);
    public static readonly DifficultyLevel Normal = new("Normal", baseSpeed: 3.0f, gapHeight: 160, speedPerScore: 0.15f);
    public static readonly DifficultyLevel Hard = new("Zor", baseSpeed: 3.8f, gapHeight: 135, speedPerScore: 0.20f);

    /// <summary>Seçilebilir tüm seviyeler (1, 2, 3 tuşlarıyla).</summary>
    public static IReadOnlyList<DifficultyLevel> All { get; } = new[] { Easy, Normal, Hard };

    /// <summary>Arayüzde gösterilecek seviye adı.</summary>
    public string Name { get; }

    /// <summary>Engellerin başlangıç hızı (piksel / adım).</summary>
    public float BaseSpeed { get; }

    /// <summary>Engellerdeki geçiş boşluğunun yüksekliği.</summary>
    public int GapHeight { get; }

    /// <summary>Her skor puanı için eklenen hız miktarı.</summary>
    public float SpeedPerScore { get; }

    private DifficultyLevel(string name, float baseSpeed, int gapHeight, float speedPerScore)
    {
        Name = name;
        BaseSpeed = baseSpeed;
        GapHeight = gapHeight;
        SpeedPerScore = speedPerScore;
    }

    /// <summary>Verilen skora göre o anki oyun hızını hesaplar.</summary>
    public float SpeedFor(int score) => BaseSpeed + score * SpeedPerScore;

    public override string ToString() => Name;
}
