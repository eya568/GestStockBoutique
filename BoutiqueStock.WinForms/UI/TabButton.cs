using System.Drawing;
using System.Windows.Forms;

namespace BoutiqueStock.WinForms.UI
{
    /// <summary>Onglet à plat : texte grisé, souligné en couleur quand il est actif.</summary>
    public class TabButton : Button
    {
        private bool _active;

        public TabButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            FlatAppearance.MouseOverBackColor = Color.White;
            FlatAppearance.MouseDownBackColor = Color.White;
            BackColor = Color.White;
            ForeColor = Theme.Muted;
            Font = Theme.Bold;
            Cursor = Cursors.Hand;
            Size = new Size(130, 38);
            Margin = new Padding(0);
            UseVisualStyleBackColor = false;
            TabStop = false;
        }

        public bool Active
        {
            get { return _active; }
            set
            {
                _active = value;
                ForeColor = value ? Theme.Accent : Theme.Muted;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            base.OnPaint(pevent);
            if (_active)
            {
                using (var brosse = new SolidBrush(Theme.Accent))
                    pevent.Graphics.FillRectangle(brosse, 0, Height - 3, Width, 3);
            }
        }
    }
}
