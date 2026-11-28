using System.Drawing;
using System.Windows.Forms;

namespace YMH219_FlappyBird;

/// <summary>
/// Flappy Bird benzeri oyunun ana formu.
/// Oyun döngüsü bir <see cref="Timer"/> ile yürütülür; çizim GDI+ ile yapılır.
/// </summary>
public partial class GameForm : Form
{
    public GameForm()
    {
        InitializeComponent();
        gameTimer.Start();
    }

    private void GameTimer_Tick(object? sender, EventArgs e)
    {
        Invalidate();
    }
}
