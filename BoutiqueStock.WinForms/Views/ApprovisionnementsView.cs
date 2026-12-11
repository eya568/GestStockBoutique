using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Commandes fournisseurs : créer, réceptionner (entrée en stock), annuler.</summary>
    public class ApprovisionnementsView : UserControl
    {
        private readonly ApprovisionnementController _ctrl = new ApprovisionnementController();

        private readonly DataGridView _grille = new DataGridView();
        private readonly DataGridView _grilleLignes = new DataGridView();
        private readonly ComboBox _cboStatut = Theme.Combo();
        private readonly Label _lblMessage = new Label();
        private readonly Label _lblDetailTitre = new Label();
        private readonly Button _btnNouvelle = Theme.PrimaryButton("Nouvelle commande");
        private readonly Button _btnReceptionner = Theme.SecondaryButton("Réceptionner");
        private readonly Button _btnAnnuler = Theme.DangerButton("Annuler");
        private readonly Button _btnModifier = Theme.SecondaryButton("Modifier");

        private bool _chargement;
        private int _numeroCourant;

        public ApprovisionnementsView()
        {
            BackColor = Theme.Background;

            // ===== carte du haut : liste des commandes =====
            var carteListe = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 16) };

            Theme.StyleGrid(_grille);
            _grille.Dock = DockStyle.Fill;
            _grille.CellFormatting += Grille_CellFormatting;
            _grille.SelectionChanged += (s, e) => ChargerDetail();

            _cboStatut.Width = 200;
            _cboStatut.Dock = DockStyle.Left;
            _cboStatut.Items.AddRange(new object[] { "Tous les statuts", "Commandées", "Reçues", "Annulées" });
            _cboStatut.SelectedIndex = 0;
            _cboStatut.SelectedIndexChanged += (s, e) => Recharger(null);

            _btnNouvelle.Size = new Size(180, 36);
            _btnReceptionner.Size = new Size(140, 36);
            _btnModifier.Size = new Size(110, 36);
            _btnModifier.Margin = new Padding(8, 0, 0, 0);
            _btnModifier.Click += (s, e) => ModifierCommande();
            _btnAnnuler.Size = new Size(110, 36);
            _btnNouvelle.Margin = new Padding(8, 0, 0, 0);
            _btnReceptionner.Margin = new Padding(8, 0, 0, 0);
            _btnAnnuler.Margin = new Padding(8, 0, 0, 0);
            _btnNouvelle.Click += (s, e) => Nouvelle();
            _btnReceptionner.Click += (s, e) => Receptionner();
            _btnAnnuler.Click += (s, e) => AnnulerCommande();

            var boutons = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };
            boutons.Controls.Add(_btnNouvelle);
            boutons.Controls.Add(_btnModifier);
            boutons.Controls.Add(_btnReceptionner);
            boutons.Controls.Add(_btnAnnuler);

            _lblMessage.Dock = DockStyle.Fill;
            _lblMessage.Font = Theme.Small;
            _lblMessage.TextAlign = ContentAlignment.MiddleLeft;
            _lblMessage.Padding = new Padding(14, 0, 0, 0);

            var barre = new Panel { Dock = DockStyle.Top, Height = 52 };
            barre.Controls.Add(_lblMessage);
            barre.Controls.Add(_cboStatut);
            barre.Controls.Add(boutons);

            carteListe.Controls.Add(_grille);
            carteListe.Controls.Add(barre);

            // ===== carte du bas : lignes de la commande sélectionnée =====
            var carteDetail = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0) };
            Theme.StyleGrid(_grilleLignes);
            _grilleLignes.Dock = DockStyle.Fill;

            _lblDetailTitre.Dock = DockStyle.Top;
            _lblDetailTitre.Height = 34;
            _lblDetailTitre.Font = Theme.Heading;
            _lblDetailTitre.ForeColor = Theme.Text;
            _lblDetailTitre.TextAlign = ContentAlignment.MiddleLeft;
            _lblDetailTitre.Text = "Détail de la commande";

            carteDetail.Controls.Add(_grilleLignes);
            carteDetail.Controls.Add(_lblDetailTitre);

            // ===== assemblage =====
            var racine = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Theme.Background };
            racine.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            racine.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            racine.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            racine.Controls.Add(carteListe, 0, 0);
            racine.Controls.Add(carteDetail, 0, 1);
            Controls.Add(racine);

            Load += (s, e) =>
            {
                try { Recharger(null); }
                catch (Exception ex) { Afficher(false, "Chargement impossible : " + ex.Message); }
            };
        }

        private string StatutFiltre()
        {
            switch (_cboStatut.SelectedIndex)
            {
                case 1: return ApprovisionnementController.Commandee;
                case 2: return ApprovisionnementController.Recue;
                case 3: return ApprovisionnementController.Annulee;
                default: return null;
            }
        }

        private void Recharger(int? numeroASelectionner)
        {
            _chargement = true;
            var liste = _ctrl.GetAll(StatutFiltre());
            _grille.DataSource = liste;
            Theme.FormatColumn(_grille, "Date", "dd/MM/yyyy HH:mm");
            Theme.FormatColumn(_grille, "DateReception", "dd/MM/yyyy HH:mm");
            Theme.FormatColumn(_grille, "Total", "N2");
            _grille.CurrentCell = null;
            _grille.ClearSelection();

            DataGridViewRow cible = null;
            if (numeroASelectionner.HasValue)
            {
                foreach (DataGridViewRow r in _grille.Rows)
                {
                    var a = r.DataBoundItem as ApproListeDto;
                    if (a != null && a.NumeroAppro == numeroASelectionner.Value) { cible = r; break; }
                }
            }
            _chargement = false;

            if (cible != null)
            {
                cible.Selected = true;
                _grille.CurrentCell = cible.Cells[0];
            }
            else { _numeroCourant = 0; ChargerDetail(); }
        }

        private ApproListeDto Selection()
        {
            return _grille.CurrentRow == null ? null : _grille.CurrentRow.DataBoundItem as ApproListeDto;
        }

        private void ChargerDetail()
        {
            if (_chargement) return;
            var a = Selection();

            bool enAttente = a != null && a.Statut == ApprovisionnementController.Commandee;
            _btnReceptionner.Enabled = enAttente;
            _btnModifier.Enabled = enAttente;
            _btnAnnuler.Enabled = enAttente;

            if (a == null || !_grille.Rows.Cast<DataGridViewRow>().Any(r => r.Selected))
            {
                _numeroCourant = 0;
                _grilleLignes.DataSource = null;
                _lblDetailTitre.Text = "Détail de la commande (sélectionnez une commande)";
                return;
            }

            _numeroCourant = a.NumeroAppro;
            _lblDetailTitre.Text = "Commande n°" + a.NumeroAppro + "  ·  " + a.Fournisseur + "  ·  " + Theme.Money(a.Total);
            _grilleLignes.DataSource = _ctrl.GetLignes(a.NumeroAppro);
            Theme.FormatColumn(_grilleLignes, "PrixAchat", "N2");
            Theme.FormatColumn(_grilleLignes, "Total", "N2");
        }

        private void Grille_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || _grille.Columns[e.ColumnIndex].Name != "StatutAffiche") return;

            string statut = e.Value as string;
            if (statut == "Reçue") { e.CellStyle.ForeColor = Theme.Success; e.CellStyle.Font = Theme.Bold; }
            else if (statut == "Commandée") { e.CellStyle.ForeColor = Theme.Accent; e.CellStyle.Font = Theme.Bold; }
            else e.CellStyle.ForeColor = Theme.Muted;
        }

        private void Nouvelle()
        {
            using (var dlg = new ApproDialog())
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _cboStatut.SelectedIndex = 0;
                    Recharger(null);
                    if (_grille.Rows.Count > 0)
                    {
                        _grille.Rows[0].Selected = true;
                        _grille.CurrentCell = _grille.Rows[0].Cells[0];   // la plus récente
                    }
                    Afficher(true, dlg.MessageSucces);
                }
            }
        }

        private void ModifierCommande()
        {
            var a = Selection();
            if (a == null || a.Statut != ApprovisionnementController.Commandee) return;

            using (var dlg = new ApproDialog(a.NumeroAppro))
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    Recharger(a.NumeroAppro);
                    Afficher(true, dlg.MessageSucces);
                }
            }
        }

        private void Receptionner()
        {
            var a = Selection();
            if (a == null) return;

            var lignes = _ctrl.GetLignes(a.NumeroAppro);
            int pieces = lignes.Sum(l => l.Quantite);

            var reponse = MessageBox.Show(
                "Réceptionner la commande n°" + a.NumeroAppro + " de " + a.Fournisseur + " ?\n\n"
                + pieces + " pièce(s) seront ajoutées au stock.\nCette action est définitive.",
                Theme.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (reponse != DialogResult.Yes) return;

            var r = _ctrl.Receptionner(a.NumeroAppro);
            Afficher(r.Succes, r.Message);
            Recharger(a.NumeroAppro);
        }

        private void AnnulerCommande()
        {
            var a = Selection();
            if (a == null) return;

            var reponse = MessageBox.Show("Annuler la commande n°" + a.NumeroAppro + " ?",
                Theme.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (reponse != DialogResult.Yes) return;

            var r = _ctrl.Annuler(a.NumeroAppro);
            Afficher(r.Succes, r.Message);
            Recharger(a.NumeroAppro);
        }

        private void Afficher(bool succes, string message)
        {
            _lblMessage.ForeColor = succes ? Theme.Success : Theme.Danger;
            _lblMessage.Text = message;
        }
    }
}
