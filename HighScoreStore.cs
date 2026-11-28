namespace YMH219_FlappyBird;

/// <summary>
/// En yüksek skoru yerel bir metin dosyasında saklar (isteğe bağlı geliştirme).
/// Dosya, kullanıcının uygulama verisi klasöründe tutulur.
/// </summary>
public static class HighScoreStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "YMH219-FlappyBird",
        "highscore.txt");

    /// <summary>Kayıtlı en yüksek skoru okur. Hata durumunda 0 döner.</summary>
    public static int Load()
    {
        try
        {
            if (File.Exists(FilePath) &&
                int.TryParse(File.ReadAllText(FilePath), out int value))
            {
                return value;
            }
        }
        catch
        {
            // Dosya okunamazsa oyun yine de çalışsın; skor 0 kabul edilir.
        }
        return 0;
    }

    /// <summary>En yüksek skoru dosyaya yazar. Hatalar sessizce yutulur.</summary>
    public static void Save(int score)
    {
        try
        {
            string dir = Path.GetDirectoryName(FilePath)!;
            Directory.CreateDirectory(dir);
            File.WriteAllText(FilePath, score.ToString());
        }
        catch
        {
            // Skor kaydedilemezse oyun akışı etkilenmemelidir.
        }
    }
}
