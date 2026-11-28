namespace YMH219_FlappyBird;

partial class GameForm
{
    private System.ComponentModel.IContainer components = null;
    private System.Windows.Forms.Timer gameTimer;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();
        this.gameTimer = new System.Windows.Forms.Timer(this.components);
        this.SuspendLayout();
        //
        // gameTimer
        //
        this.gameTimer.Interval = 20; // ~50 FPS oyun döngüsü
        this.gameTimer.Tick += new System.EventHandler(this.GameTimer_Tick);
        //
        // GameForm
        //
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.BackColor = System.Drawing.Color.FromArgb(135, 206, 235); // gökyüzü mavisi
        this.ClientSize = new System.Drawing.Size(480, 640);
        this.DoubleBuffered = true;
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
        this.KeyPreview = true;
        this.MaximizeBox = false;
        this.Name = "GameForm";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        this.Text = "YMH219 · Flappy Bird";
        this.ResumeLayout(false);
    }
}
