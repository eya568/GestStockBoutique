using System.Collections;
using System.Drawing;
using System.Windows.Forms;

namespace BoutiqueStock.WinForms.UI
{
    /// <summary>Carte avec un titre, un tableau et un message quand il n'y a rien à afficher.</summary>
    public class TableCard : CardPanel
    {
        private readonly Label _vide;

        public DataGridView Grid { get; private set; }

        public TableCard(string titre)
        {
            Grid = new DataGridView { Dock = DockStyle.Fill };
            Theme.StyleGrid(Grid);

            _vide = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Theme.Muted,
                Font = Theme.Base,
                Visible = false
            };

            var lblTitre = new Label
            {
                Text = titre,
                Dock = DockStyle.Top,
                Height = 38,
                Font = Theme.Heading,
                ForeColor = Theme.Text,
                TextAlign = ContentAlignment.MiddleLeft
            };

            Controls.Add(Grid);
            Controls.Add(_vide);
            Controls.Add(lblTitre);
        }

        public void Bind(IList donnees, string messageVide)
        {
            Grid.DataSource = donnees;
            bool vide = donnees == null || donnees.Count == 0;
            Grid.Visible = !vide;
            _vide.Visible = vide;
            _vide.Text = messageVide;
        }
    }
}
