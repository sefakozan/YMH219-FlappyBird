using System.Drawing;

namespace YMH219_FlappyBird;

/// <summary>
/// Oyuncunun kontrol ettiği kuşu temsil eder.
/// Konum, hız ve yer çekimi davranışı bu sınıfta yönetilir.
/// </summary>
public class Bird
{
    public const int Size = 32;

    /// <summary>Kuşun yatay konumu (sabit tutulur, ekran soldan kaydırılır gibi davranır).</summary>
    public float X { get; }

    /// <summary>Kuşun dikey konumu (üst kenardan piksel).</summary>
    public float Y { get; private set; }

    /// <summary>Dikey hız. Pozitif değer aşağı yönü ifade eder.</summary>
    public float Velocity { get; private set; }

    private readonly float _gravity;
    private readonly float _flapStrength;

    public Bird(float x, float y, float gravity = 0.6f, float flapStrength = -9f)
    {
        X = x;
        Y = y;
        _gravity = gravity;
        _flapStrength = flapStrength;
    }

    /// <summary>Her oyun adımında yer çekimini uygular.</summary>
    public void ApplyGravity()
    {
        Velocity += _gravity;
        Y += Velocity;
    }

    /// <summary>Klavye ile yukarı zıplama.</summary>
    public void Flap()
    {
        Velocity = _flapStrength;
    }

    /// <summary>Kuşun çarpışma kontrolü için sınırlayıcı dikdörtgeni.</summary>
    public Rectangle Bounds => new((int)X, (int)Y, Size, Size);

    /// <summary>Oyun yeniden başlatıldığında başlangıç durumuna döner.</summary>
    public void Reset(float y)
    {
        Y = y;
        Velocity = 0f;
    }
}
