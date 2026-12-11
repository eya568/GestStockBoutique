using System.Drawing;
using System.Windows.Forms;

namespace BoutiqueStock.WinForms.UI
{
    /// <summary>Panneau blanc avec fine bordure : la "carte" de base de l'interface.</summary>
    public class CardPanel : Panel
    {
        public CardPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
            Padding = new Padding(20);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(Theme.Border))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }
}
