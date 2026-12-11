using System.Drawing;
using System.Windows.Forms;

namespace BoutiqueStock.WinForms.UI
{
    /// <summary>Bouton du menu latéral. Une barre colorée apparaît à gauche quand il est actif.</summary>
    public class NavButton : Button
    {
        private bool _active;

        public NavButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            FlatAppearance.MouseOverBackColor = Theme.SidebarHover;
            FlatAppearance.MouseDownBackColor = Theme.SidebarHover;
            Size = new Size(230, 46);
            Margin = new Padding(0);
            Padding = new Padding(26, 0, 0, 0);
            TextAlign = ContentAlignment.MiddleLeft;
            Font = Theme.Base;
            Cursor = Cursors.Hand;
            BackColor = Theme.Sidebar;
            ForeColor = Theme.SidebarText;
            UseVisualStyleBackColor = false;
            TabStop = false;
        }

        public bool Active
        {
            get { return _active; }
            set
            {
                _active = value;
                BackColor = value ? Theme.SidebarHover : Theme.Sidebar;
                ForeColor = value ? Color.White : Theme.SidebarText;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            base.OnPaint(pevent);
            if (_active)
            {
                using (var brosse = new SolidBrush(Theme.Accent))
                    pevent.Graphics.FillRectangle(brosse, 0, 0, 4, Height);
            }
        }
    }
}
