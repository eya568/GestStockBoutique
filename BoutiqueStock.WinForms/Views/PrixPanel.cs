using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Prix actuel d'un article + historique complet (jamais modifié, seulement complété).</summary>
    public class PrixPanel : UserControl
    {
        private readonly PrixController _ctrl = new PrixController();
        private readonly DataGridView _grille = new DataGridView();
        private readonly Label _lblVente = new Label();
        private readonly Label _lblAchat = new Label();
        private readonly Label _lblMarge = new Label();
        private readonly Label _lblMessage = new Label();
        private readonly Button _btnChanger = Theme.PrimaryButton("Changer le prix");
        private string _codeArticle;
        private string _designation;
        private PrixDto _actuel;

        public event EventHandler Modifie;

        public PrixPanel()
        {
            BackColor = Color.White;

            Theme.StyleGrid(_grille);
            _grille.Dock = DockStyle.Fill;
            _grille.CellFormatting += Grille_CellFormatting;

            // ----- bandeau : prix actuel + bouton -----
            var stats = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };
            stats.Controls.Add(Stat("Prix de vente actuel", _lblVente));
            stats.Controls.Add(Stat("Prix d'achat", _lblAchat));
            stats.Controls.Add(Stat("Marge", _lblMarge));

            _btnChanger.Size = new Size(170, 38);
            _btnChanger.Location = new Point(10, 8);
            _btnChanger.Click += (s, e) => ChangerPrix();
            var zoneBouton = new Panel { Dock = DockStyle.Right, Width = 190 };
            zoneBouton.Controls.Add(_btnChanger);

            var entete = new Panel { Dock = DockStyle.Top, Height = 62 };
            entete.Controls.Add(stats);
            entete.Controls.Add(zoneBouton);

            _lblMessage.Dock = DockStyle.Top;
            _lblMessage.Height = 24;
            _lblMessage.Font = Theme.Small;
            _lblMessage.TextAlign = ContentAlignment.MiddleLeft;

            Controls.Add(_grille);
            Controls.Add(_lblMessage);
            Controls.Add(entete);
        }

        private static Panel Stat(string libelle, Label valeur)
        {
            var p = new Panel { Width = 170, Height = 56, Margin = new Padding(0, 0, 12, 0) };
            var l = new Label
            {
                Text = libelle,
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                AutoSize = true,
                Location = new Point(0, 2)
            };
            valeur.Font = Theme.Heading;
            valeur.ForeColor = Theme.Text;
            valeur.AutoSize = true;
            valeur.Location = new Point(0, 22);
            valeur.Text = "-";
            p.Controls.Add(l);
            p.Controls.Add(valeur);
            return p;
        }

        public void Charger(string codeArticle, string designation)
        {
            _codeArticle = codeArticle;
            _designation = designation;
            _lblMessage.Text = "";
            Recharger();
        }

        private void Recharger()
        {
            var historique = _ctrl.GetHistorique(_codeArticle);
            _grille.DataSource = historique;

            Theme.FormatColumn(_grille, "DateEffet", "dd/MM/yyyy HH:mm");
            Theme.FormatColumn(_grille, "PrixVente", "N2");
            Theme.FormatColumn(_grille, "PrixAchat", "N2");

            _actuel = historique.FirstOrDefault(p => p.Statut == "Actuel");
            if (_actuel == null)
            {
                _lblVente.Text = "-";
                _lblAchat.Text = "-";
                _lblMarge.Text = "-";
            }
            else
            {
                _lblVente.Text = Theme.Money(_actuel.PrixVente);
                _lblAchat.Text = Theme.Money(_actuel.PrixAchat);
                _lblMarge.Text = _actuel.PrixVente > 0
                    ? ((_actuel.PrixVente - _actuel.PrixAchat) / _actuel.PrixVente).ToString("P0")
                    : "-";
            }

            _btnChanger.Text = historique.Count == 0 ? "Définir le prix" : "Changer le prix";
        }

        private void Grille_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || _grille.Columns[e.ColumnIndex].Name != "Statut") return;

            string statut = e.Value as string;
            if (statut == "Actuel")
            {
                e.CellStyle.ForeColor = Theme.Success;
                e.CellStyle.Font = Theme.Bold;
            }
            else if (statut == "Planifié")
            {
                e.CellStyle.ForeColor = Theme.Accent;
                e.CellStyle.Font = Theme.Bold;
            }
            else
            {
                e.CellStyle.ForeColor = Theme.Muted;
            }
        }

        private void ChangerPrix()
        {
            if (_codeArticle == null) return;

            using (var dlg = new PrixDialog(_designation, _actuel,
                (vente, achat, date) => _ctrl.Definir(_codeArticle, vente, achat, date)))
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _lblMessage.ForeColor = Theme.Success;
                    _lblMessage.Text = dlg.MessageSucces;
                    Recharger();
                    if (Modifie != null) Modifie(this, EventArgs.Empty);
                }
            }
        }
    }
}
