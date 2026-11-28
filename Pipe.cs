using System.Drawing;

namespace YMH219_FlappyBird;

/// <summary>
/// Sağdan sola hareket eden ve ortasında geçiş boşluğu bulunan bir engel (boru çifti).
/// </summary>
public class Pipe
{
    public const int Width = 70;

    /// <summary>Engelin yatay konumu (sol kenar).</summary>
    public float X { get; private set; }

    /// <summary>Geçiş boşluğunun üst kenarının Y konumu.</summary>
    public int GapTop { get; private set; }

    /// <summary>Geçiş boşluğunun yüksekliği.</summary>
    public int GapHeight { get; }

    /// <summary>Kuş bu engeli geçip skor kazandırdı mı?</summary>
    public bool Scored { get; set; }

    private readonly int _areaHeight;

    public Pipe(float x, int gapTop, int gapHeight, int areaHeight)
    {
        X = x;
        GapTop = gapTop;
        GapHeight = gapHeight;
        _areaHeight = areaHeight;
    }

    /// <summary>Engeli belirtilen hız kadar sola kaydırır.</summary>
    public void Move(float speed)
    {
        X -= speed;
    }

    /// <summary>Engel ekranın solundan tamamen çıktı mı?</summary>
    public bool IsOffScreen => X + Width < 0;

    /// <summary>Engeli ekranın sağ tarafına yeni bir boşluk konumuyla taşır.</summary>
    public void Recycle(float newX, int gapTop)
    {
        X = newX;
        GapTop = gapTop;
        Scored = false;
    }

    public Rectangle TopRect => new((int)X, 0, Width, GapTop);

    public Rectangle BottomRect =>
        new((int)X, GapTop + GapHeight, Width, _areaHeight - (GapTop + GapHeight));

    /// <summary>Verilen dikdörtgen bu engelin boru gövdeleriyle çarpışıyor mu?</summary>
    public bool CollidesWith(Rectangle box) =>
        box.IntersectsWith(TopRect) || box.IntersectsWith(BottomRect);
}
