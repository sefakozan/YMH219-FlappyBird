namespace YMH219_FlappyBird;

/// <summary>Oyunun içinde bulunduğu durumu belirtir.</summary>
public enum GameState
{
    /// <summary>Oyun başlamayı bekliyor (hazır ekranı).</summary>
    Ready,

    /// <summary>Oyun aktif olarak oynanıyor.</summary>
    Running,

    /// <summary>Oyuncu çarptı, oyun bitti.</summary>
    GameOver
}
