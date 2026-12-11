using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Inventaires : créer, compter, valider (génère les ajustements de stock).</summary>
    public class InventairesView : UserControl
    {
        private readonly InventaireController _ctrl = new InventaireController();
        private readonly BindingList<LigneInventaireDto> _lignes = new BindingList<LigneInventaireDto>();

        private readonly DataGridView _grilleListe = new DataGridView();
        private readonly DataGridView _grilleLignes = new DataGridView();
        private readonly Label _lblDetailTitre = new Label();
        private readonly Label _lblResume = new Label();
        private readonly Label _lblMessage = new Label();
        private readonly Button _btnNouveau = Theme.PrimaryButton("Nouvel inventaire");
        private readonly Button _btnAbandonner = Theme.DangerButton("Abandonner");
        private readonly Button _btnEnregistrer = Theme.SecondaryButton("Enregistrer le comptage");
        private readonly Button _btnValider = Theme.PrimaryButton("Valider l'inventaire");

        private bool _chargement;
        private int _numeroCourant;
        private bool _enCours;

        public InventairesView()
        {
            BackColor = Theme.Background;

            // ===== carte du haut : liste des inventaires =====
            var carteListe = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 16) };
            Theme.StyleGrid(_grilleListe);
            _grilleListe.Dock = DockStyle.Fill;
            _grilleListe.SelectionChanged += (s, e) => ChargerLignes();
            _grilleListe.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || _grilleListe.Columns[e.ColumnIndex].Name != "StatutAffiche") return;
                bool enCours = (e.Value as string) == "En cours";
                e.CellStyle.ForeColor = enCours ? Theme.Accent : Theme.Success;
                e.CellStyle.Font = Theme.Bold;
            };

            _btnNouveau.Size = new Size(190, 36);
            _btnAbandonner.Size = new Size(130, 36);
            _btnNouveau.Margin = new Padding(8, 0, 0, 0);
            _btnAbandonner.Margin = new Padding(8, 0, 0, 0);
            _btnNouveau.Click += (s, e) => Nouveau();
            _btnAbandonner.Click += (s, e) => Abandonner();

            var boutonsHaut = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };
            boutonsHaut.Controls.Add(_btnNouveau);
            boutonsHaut.Controls.Add(_btnAbandonner);

            var titreListe = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Inventaires",
                Font = Theme.Heading,
                ForeColor = Theme.Text,
                TextAlign = ContentAlignment.MiddleLeft
            };
            var barreHaut = new Panel { Dock = DockStyle.Top, Height = 48 };
            barreHaut.Controls.Add(titreListe);
            barreHaut.Controls.Add(boutonsHaut);

            carteListe.Controls.Add(_grilleListe);
            carteListe.Controls.Add(barreHaut);

            // ===== carte du bas : comptage de l'inventaire sélectionné =====
            var carteDetail = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0) };

            _lblDetailTitre.Dock = DockStyle.Top;
            _lblDetailTitre.Height = 30;
            _lblDetailTitre.Font = Theme.Heading;
            _lblDetailTitre.ForeColor = Theme.Text;
            _lblDetailTitre.TextAlign = ContentAlignment.MiddleLeft;
            _lblDetailTitre.Text = "Comptage";

            _lblResume.Dock = DockStyle.Top;
            _lblResume.Height = 26;
            _lblResume.Font = Theme.Small;
            _lblResume.ForeColor = Theme.Muted;
            _lblResume.TextAlign = ContentAlignment.MiddleLeft;

            Theme.StyleGrid(_grilleLignes);
            _grilleLignes.Dock = DockStyle.Fill;
            _grilleLignes.DataSource = _lignes;
            _grilleLignes.CellEndEdit += GrilleLignes_CellEndEdit;
            _grilleLignes.DataError += (s, e) => { e.ThrowException = false; Afficher(false, "Valeur invalide : saisissez un nombre entier."); };
            _grilleLignes.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || _grilleLignes.Columns[e.ColumnIndex].Name != "Ecart") return;
                int ecart;
                if (e.Value != null && int.TryParse(e.Value.ToString(), out ecart) && ecart != 0)
                {
                    e.CellStyle.ForeColor = ecart < 0 ? Theme.Danger : Theme.Success;
                    e.CellStyle.Font = Theme.Bold;
                }
            };

            _btnEnregistrer.Size = new Size(210, 36);
            _btnEnregistrer.Location = new Point(0, 8);
            _btnEnregistrer.Click += (s, e) => EnregistrerComptage(true);

            _btnValider.Size = new Size(210, 36);
            _btnValider.Location = new Point(220, 8);
            _btnValider.Click += (s, e) => ValiderInventaire();

            _lblMessage.Location = new Point(450, 8);
            _lblMessage.Size = new Size(500, 36);
            _lblMessage.Font = Theme.Small;
            _lblMessage.TextAlign = ContentAlignment.MiddleLeft;
            _lblMessage.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;

            var bas = new Panel { Dock = DockStyle.Bottom, Height = 52 };
            bas.Controls.Add(_btnEnregistrer);
            bas.Controls.Add(_btnValider);
            bas.Controls.Add(_lblMessage);

            carteDetail.Controls.Add(_grilleLignes);
            carteDetail.Controls.Add(bas);
            carteDetail.Controls.Add(_lblResume);
            carteDetail.Controls.Add(_lblDetailTitre);

            // ===== assemblage =====
            var racine = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Theme.Background };
            racine.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            racine.RowStyles.Add(new RowStyle(SizeType.Percent, 32));
            racine.RowStyles.Add(new RowStyle(SizeType.Percent, 68));
            racine.Controls.Add(carteListe, 0, 0);
            racine.Controls.Add(carteDetail, 0, 1);
            Controls.Add(racine);

            Load += (s, e) =>
            {
                try { RechargerListe(null); }
                catch (Exception ex) { Afficher(false, "Chargement impossible : " + ex.Message); }
            };
        }

        private InventaireListeDto Selection()
        {
            return _grilleListe.CurrentRow == null ? null : _grilleListe.CurrentRow.DataBoundItem as InventaireListeDto;
        }

        private void RechargerListe(int? numeroASelectionner)
        {
            _chargement = true;
            _grilleListe.DataSource = _ctrl.GetAll();
            Theme.FormatColumn(_grilleListe, "Date", "dd/MM/yyyy HH:mm");
            _grilleListe.CurrentCell = null;
            _grilleListe.ClearSelection();

            DataGridViewRow cible = null;
            if (numeroASelectionner.HasValue)
            {
                foreach (DataGridViewRow r in _grilleListe.Rows)
                {
                    var i = r.DataBoundItem as InventaireListeDto;
                    if (i != null && i.Numero == numeroASelectionner.Value) { cible = r; break; }
                }
            }
            _chargement = false;

            if (cible != null)
            {
                cible.Selected = true;
                _grilleListe.CurrentCell = cible.Cells[0];
            }
            else ChargerLignes();
        }

        private void ChargerLignes()
        {
            if (_chargement) return;
            var inv = Selection();
            bool selectionne = inv != null && _grilleListe.Rows.Cast<DataGridViewRow>().Any(r => r.Selected);

            _lignes.Clear();
            if (!selectionne)
            {
                _numeroCourant = 0;
                _enCours = false;
                _lblDetailTitre.Text = "Comptage (sélectionnez un inventaire)";
                _lblResume.Text = "";
                _grilleLignes.ReadOnly = true;
                _btnEnregistrer.Enabled = _btnValider.Enabled = _btnAbandonner.Enabled = false;
                return;
            }

            _numeroCourant = inv.Numero;
            _enCours = inv.Statut == InventaireController.EnCours;

            foreach (var l in _ctrl.GetLignes(inv.Numero)) _lignes.Add(l);

            _lblDetailTitre.Text = "Inventaire n°" + inv.Numero + (_enCours ? " : comptage en cours" : " : validé");
            _grilleLignes.ReadOnly = !_enCours;
            if (_enCours) GridHelper.ColonnesEditables(_grilleLignes, "Physique");
            else foreach (DataGridViewColumn c in _grilleLignes.Columns) c.ReadOnly = true;

            _btnEnregistrer.Enabled = _enCours;
            _btnValider.Enabled = _enCours;
            _btnAbandonner.Enabled = _enCours;
            MettreAJourResume();
        }

        private void GrilleLignes_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _lignes.Count) return;
            var l = _lignes[e.RowIndex];
            if (l.Physique.HasValue && l.Physique.Value < 0) l.Physique = 0;
            _lignes.ResetItem(e.RowIndex);
            MettreAJourResume();
        }

        private void MettreAJourResume()
        {
            int comptees = _lignes.Count(l => l.Physique.HasValue);
            int ecarts = _lignes.Count(l => l.Ecart.HasValue && l.Ecart.Value != 0);
            _lblResume.Text = _lignes.Count + " variante(s)  ·  " + comptees + " comptée(s)  ·  " + ecarts + " écart(s)"
                + (_enCours ? "   —   saisissez la quantité comptée dans la colonne « Compté »" : "");
        }

        private void Nouveau()
        {
            using (var dlg = new InventaireDialog())
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    RechargerListe(null);
                    if (_grilleListe.Rows.Count > 0)
                    {
                        _grilleListe.Rows[0].Selected = true;
                        _grilleListe.CurrentCell = _grilleListe.Rows[0].Cells[0];
                    }
                    Afficher(true, dlg.MessageSucces);
                }
            }
        }

        private void EnregistrerComptage(bool afficherMessage)
        {
            _grilleLignes.EndEdit();
            if (_numeroCourant == 0 || !_enCours) return;

            var r = _ctrl.EnregistrerComptage(_numeroCourant, _lignes.ToList());
            if (afficherMessage || !r.Succes) Afficher(r.Succes, r.Message);
        }

        private void ValiderInventaire()
        {
            _grilleLignes.EndEdit();
            if (_numeroCourant == 0 || !_enCours) return;

            int nonComptees = _lignes.Count(l => !l.Physique.HasValue);
            if (nonComptees > 0)
            {
                Afficher(false, nonComptees + " variante(s) ne sont pas encore comptées : la validation est impossible.");
                return;
            }

            int ecarts = _lignes.Count(l => l.Ecart.HasValue && l.Ecart.Value != 0);
            var reponse = MessageBox.Show(
                "Valider l'inventaire n°" + _numeroCourant + " ?\n\n"
                + ecarts + " écart(s) seront corrigés par des mouvements d'ajustement.\n"
                + "Cette action est définitive.",
                Theme.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (reponse != DialogResult.Yes) return;

            try
            {
                var save = _ctrl.EnregistrerComptage(_numeroCourant, _lignes.ToList());
                if (!save.Succes) { Afficher(false, save.Message); return; }

                int numero = _numeroCourant;
                var r = _ctrl.ValiderInventaire(numero);
                Afficher(r.Succes, r.Message);
                RechargerListe(numero);
            }
            catch (Exception ex)
            {
                Afficher(false, "Erreur : " + ex.Message);
            }
        }

        private void Abandonner()
        {
            if (_numeroCourant == 0 || !_enCours) return;

            var reponse = MessageBox.Show("Abandonner l'inventaire n°" + _numeroCourant + " ?\nLe comptage saisi sera perdu.",
                Theme.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (reponse != DialogResult.Yes) return;

            var r = _ctrl.Abandonner(_numeroCourant);
            Afficher(r.Succes, r.Message);
            RechargerListe(null);
        }

        private void Afficher(bool succes, string message)
        {
            _lblMessage.ForeColor = succes ? Theme.Success : Theme.Danger;
            _lblMessage.Text = message;
        }
    }
}
