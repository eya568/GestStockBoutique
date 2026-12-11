using System;
using System.Drawing;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Stock : niveaux par variante (tous) et historique des mouvements (gestionnaires).</summary>
    public class StockView : UserControl
    {
        private readonly TabButton _tabNiveaux = new TabButton();
        private readonly TabButton _tabMouvements = new TabButton();
        private readonly NiveauxPanel _niveaux = new NiveauxPanel();
        private readonly MouvementsPanel _mouvements = new MouvementsPanel();

        public StockView()
        {
            BackColor = Theme.Background;
            var carte = new CardPanel { Dock = DockStyle.Fill };

            _tabNiveaux.Text = "Niveaux de stock";
            _tabNiveaux.Width = 150;
            _tabNiveaux.Location = new Point(0, 0);
            _tabNiveaux.Click += (s, e) => Choisir(true);

            _tabMouvements.Text = "Mouvements";
            _tabMouvements.Location = new Point(150, 0);
            _tabMouvements.Click += (s, e) => Choisir(false);
            _tabMouvements.Visible = Session.AuMoins(Roles.Gestionnaire);

            var onglets = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Color.White };
            onglets.Paint += (s, e) =>
            {
                using (var stylo = new Pen(Theme.Border))
                    e.Graphics.DrawLine(stylo, 0, onglets.Height - 1, onglets.Width, onglets.Height - 1);
            };
            onglets.Controls.Add(_tabNiveaux);
            onglets.Controls.Add(_tabMouvements);

            _niveaux.Dock = DockStyle.Fill;
            _mouvements.Dock = DockStyle.Fill;

            var zone = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 14, 0, 0), BackColor = Color.White };
            zone.Controls.Add(_niveaux);
            zone.Controls.Add(_mouvements);

            carte.Controls.Add(zone);
            carte.Controls.Add(onglets);
            Controls.Add(carte);

            // "Voir les mouvements" depuis un niveau de stock : on filtre l'historique sur ce SKU
            _niveaux.VoirMouvements += (s, sku) =>
            {
                Choisir(false);
                _mouvements.Filtrer(sku);
            };

            Choisir(true);
        }

        private void Choisir(bool niveaux)
        {
            _tabNiveaux.Active = niveaux;
            _tabMouvements.Active = !niveaux;
            _niveaux.Visible = niveaux;
            _mouvements.Visible = !niveaux;
            if (niveaux) _niveaux.Recharger(); else _mouvements.Recharger();
        }
    }

    // =========================================================================
    public class NiveauxPanel : UserControl
    {
        private readonly StockController _ctrl = new StockController();
        private readonly DataGridView _grille = new DataGridView();
        private readonly TextBox _txtRecherche = Theme.Input();
        private readonly CheckBox _chkAlertes = new CheckBox();
        private readonly Label _lblCompteur = new Label();
        private readonly Button _btnMouvements = Theme.SecondaryButton("Voir les mouvements");
        private readonly Button _btnCasse = Theme.DangerButton("Déclarer une casse");

        public event EventHandler<string> VoirMouvements;

        public NiveauxPanel()
        {
            BackColor = Color.White;

            _txtRecherche.Location = new Point(0, 6);
            _txtRecherche.Width = 300;
            Theme.Placeholder(_txtRecherche, "Rechercher (SKU, article, couleur)");
            _txtRecherche.TextChanged += (s, e) => Recharger();

            _chkAlertes.Text = "Alertes et ruptures seulement";
            _chkAlertes.AutoSize = true;
            _chkAlertes.Font = Theme.Base;
            _chkAlertes.ForeColor = Theme.Text;
            _chkAlertes.Location = new Point(320, 10);
            _chkAlertes.CheckedChanged += (s, e) => Recharger();

            _lblCompteur.Dock = DockStyle.Right;
            _lblCompteur.Width = 130;
            _lblCompteur.TextAlign = ContentAlignment.MiddleRight;
            _lblCompteur.Font = Theme.Small;
            _lblCompteur.ForeColor = Theme.Muted;

            _btnMouvements.Size = new Size(190, 34);
            _btnMouvements.Visible = Session.AuMoins(Roles.Gestionnaire);
            _btnMouvements.Click += (s, e) =>
            {
                var n = Selection();
                if (n != null && VoirMouvements != null) VoirMouvements(this, n.Sku);
            };
            _btnCasse.Size = new Size(200, 36);
            _btnCasse.Location = new Point(0, 8);
            _btnCasse.Visible = Session.AuMoins(Roles.Gestionnaire);
            _btnCasse.Click += (s, e) => DeclarerCasse();
            _btnMouvements.Size = new Size(200, 36);
            _btnMouvements.Location = new Point(210, 8);

            var bas = new Panel { Dock = DockStyle.Bottom, Height = 52 };
            bas.Controls.Add(_btnCasse);
            bas.Controls.Add(_btnMouvements);

            var barre = new Panel { Dock = DockStyle.Top, Height = 52 };
            barre.Controls.Add(_txtRecherche);
            barre.Controls.Add(_chkAlertes);
            barre.Controls.Add(_lblCompteur);

            Theme.StyleGrid(_grille);
            _grille.Dock = DockStyle.Fill;
            _grille.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || _grille.Columns[e.ColumnIndex].Name != "Etat") return;
                string etat = e.Value as string;
                if (etat == "Rupture") { e.CellStyle.ForeColor = Theme.Danger; e.CellStyle.Font = Theme.Bold; }
                else if (etat == "Alerte") { e.CellStyle.ForeColor = ColorTranslator.FromHtml("#B45309"); e.CellStyle.Font = Theme.Bold; }
                else e.CellStyle.ForeColor = Theme.Success;
            };

            Controls.Add(_grille);
            Controls.Add(bas);
            Controls.Add(barre);
        }

        private void DeclarerCasse()
        {
            var n = Selection();
            if (n == null) return;

            using (var dlg = new CasseDialog(n))
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    Recharger();
                    MessageBox.Show(dlg.MessageSucces, Theme.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private NiveauStockDto Selection()
        {
            return _grille.CurrentRow == null ? null : _grille.CurrentRow.DataBoundItem as NiveauStockDto;
        }

        public void Recharger()
        {
            try
            {
                var liste = _ctrl.GetNiveaux(_txtRecherche.Text, _chkAlertes.Checked);
                _grille.DataSource = liste;
                _lblCompteur.Text = liste.Count + (liste.Count > 1 ? " variantes" : " variante");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Impossible de charger le stock :\n" + ex.Message, Theme.AppName,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    // =========================================================================
    public class MouvementsPanel : UserControl
    {
        private readonly StockController _ctrl = new StockController();
        private readonly DataGridView _grille = new DataGridView();
        private readonly TextBox _txtRecherche = Theme.Input();
        private readonly ComboBox _cboType = Theme.Combo();
        private readonly Label _lblCompteur = new Label();

        public MouvementsPanel()
        {
            BackColor = Color.White;

            _txtRecherche.Location = new Point(0, 6);
            _txtRecherche.Width = 300;
            Theme.Placeholder(_txtRecherche, "Filtrer par SKU ou article");
            _txtRecherche.TextChanged += (s, e) => Recharger();

            _cboType.Width = 180;
            _cboType.Location = new Point(320, 6);
            _cboType.Items.Add("Tous les types");
            _cboType.Items.AddRange(StockController.Types);
            _cboType.SelectedIndex = 0;
            _cboType.SelectedIndexChanged += (s, e) => Recharger();

            _lblCompteur.Dock = DockStyle.Right;
            _lblCompteur.Width = 260;
            _lblCompteur.TextAlign = ContentAlignment.MiddleRight;
            _lblCompteur.Font = Theme.Small;
            _lblCompteur.ForeColor = Theme.Muted;

            var barre = new Panel { Dock = DockStyle.Top, Height = 52 };
            barre.Controls.Add(_txtRecherche);
            barre.Controls.Add(_cboType);
            barre.Controls.Add(_lblCompteur);

            Theme.StyleGrid(_grille);
            _grille.Dock = DockStyle.Fill;
            _grille.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || _grille.Columns[e.ColumnIndex].Name != "Quantite") return;
                int q;
                if (e.Value != null && int.TryParse(e.Value.ToString(), out q))
                {
                    e.CellStyle.ForeColor = q > 0 ? Theme.Success : Theme.Danger;
                    e.CellStyle.Font = Theme.Bold;
                }
            };

            Controls.Add(_grille);
            Controls.Add(barre);
        }

        public void Filtrer(string sku)
        {
            _txtRecherche.Text = sku;   // déclenche le rechargement
        }

        public void Recharger()
        {
            try
            {
                string type = _cboType.SelectedIndex > 0 ? _cboType.SelectedItem as string : null;
                var liste = _ctrl.GetMouvements(_txtRecherche.Text, type, 500);
                _grille.DataSource = liste;
                Theme.FormatColumn(_grille, "Date", "dd/MM/yyyy HH:mm");
                _lblCompteur.Text = liste.Count + " mouvement(s)" + (liste.Count == 500 ? " (les 500 plus récents)" : "");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Impossible de charger les mouvements :\n" + ex.Message, Theme.AppName,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
