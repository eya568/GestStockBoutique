using System.Drawing;
using System.Windows.Forms;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Page provisoire pour les modules pas encore réalisés.</summary>
    public class PlaceholderView : UserControl
    {
        public PlaceholderView(string titre, string description)
        {
            BackColor = Theme.Background;

            var carte = new CardPanel { Dock = DockStyle.Fill };

            var grille = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            grille.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grille.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            grille.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

            grille.Controls.Add(new Label
            {
                Text = titre,
                Dock = DockStyle.Fill,
                Font = Theme.Title,
                ForeColor = Theme.Text,
                TextAlign = ContentAlignment.BottomCenter
            }, 0, 0);

            grille.Controls.Add(new Label
            {
                Text = description,
                Dock = DockStyle.Fill,
                Font = Theme.Base,
                ForeColor = Theme.Muted,
                TextAlign = ContentAlignment.TopCenter,
                Padding = new Padding(0, 10, 0, 0)
            }, 0, 1);

            carte.Controls.Add(grille);
            Controls.Add(carte);
        }
    }
}
