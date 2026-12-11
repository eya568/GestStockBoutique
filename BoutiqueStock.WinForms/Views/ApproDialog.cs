using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Création ou modification d'une commande fournisseur (tant qu'elle n'est pas réceptionnée).</summary>
    public class ApproDialog : Form
    {
        private readonly ApprovisionnementController _ctrl = new ApprovisionnementController();
        private readonly FournisseurController _fournisseurs = new FournisseurController();
        private readonly BindingList<LigneApproDto> _lignes = new BindingList<LigneApproDto>();
        private readonly int _numero;
        private readonly bool _edition;

        private readonly ComboBox _cboFournisseur = Theme.Combo();
        private readonly TextBox _txtScan = Theme.Input();
        private readonly NumericUpDown _nudQte = new NumericUpDown();
        private readonly DataGridView _grille = new DataGridView();
        private readonly Label _lblTotal = new Label();
        private readonly Label _lblErreur = new Label();

        public string MessageSucces { get; private set; }

        public ApproDialog() : this(0) { }

        /// <param name="numeroAppro">0 = nouvelle commande ; sinon numéro de la commande à modifier.</param>
        public ApproDialog(int numeroAppro)
        {
            _numero = numeroAppro;
            _edition = numeroAppro > 0;

            Text = _edition ? "Modifier la commande n°" + numeroAppro : "Nouvelle commande fournisseur";
            ClientSize = new Size(900, 660);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = Theme.Base;

            // ----- en-tête : titre + fournisseur -----
            var haut = new Panel { Dock = DockStyle.Top, Height = 168, Padding = new Padding(28, 20, 28, 0) };
            haut.Controls.Add(new Label
            {
                Text = _edition ? "Modifier la commande n°" + numeroAppro : "Nouvelle commande fournisseur",
                Font = Theme.Heading,
                ForeColor = Theme.Text,
                AutoSize = true,
                Location = new Point(28, 20)
            });

            var lblF = Theme.FieldLabel("Fournisseur");
            lblF.Location = new Point(28, 58);
            _cboFournisseur.Location = new Point(28, 82);
            _cboFournisseur.Width = 380;
            _cboFournisseur.DisplayMember = "Libelle";
            _cboFournisseur.ValueMember = "Id";

            // ----- ajout de lignes -----
            var lblA = Theme.FieldLabel("Ajouter une variante");
            lblA.Location = new Point(440, 58);

            _txtScan.Font = new Font("Segoe UI", 11F);
            _txtScan.Width = 320;
            _txtScan.Location = new Point(440, 80);
            Theme.Placeholder(_txtScan, "SKU ou code-barres, puis Entrée");
            _txtScan.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            _txtScan.AutoCompleteSource = AutoCompleteSource.CustomSource;
            _txtScan.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Ajouter(); }
            };

            _nudQte.Minimum = 1;
            _nudQte.Maximum = 100000;
            _nudQte.Value = 1;
            _nudQte.Width = 70;
            _nudQte.Font = new Font("Segoe UI", 11F);
            _nudQte.BorderStyle = BorderStyle.FixedSingle;
            _nudQte.Location = new Point(770, 80);

            var btnAjouter = Theme.SecondaryButton("+");
            btnAjouter.Size = new Size(48, 32);
            btnAjouter.Location = new Point(846, 79);
            btnAjouter.Click += (s, e) => Ajouter();

            var btnReference = Theme.SecondaryButton("Nouvelle référence…");
            btnReference.Size = new Size(220, 30);
            btnReference.Location = new Point(440, 124);
            btnReference.Click += (s, e) => NouvelleReference();

            var aide = new Label
            {
                Text = "Quantité et prix d'achat se modifient directement dans le tableau.\n"
                     + "Article ou taille/couleur introuvable ? Créez-le avec « Nouvelle référence… ».",
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                AutoSize = false,
                Size = new Size(380, 40),
                Location = new Point(28, 122)
            };

            haut.Controls.Add(lblF);
            haut.Controls.Add(_cboFournisseur);
            haut.Controls.Add(lblA);
            haut.Controls.Add(_txtScan);
            haut.Controls.Add(_nudQte);
            haut.Controls.Add(btnAjouter);
            haut.Controls.Add(btnReference);
            haut.Controls.Add(aide);

            // ----- tableau -----
            Theme.StyleGrid(_grille);
            _grille.ReadOnly = false;
            _grille.Dock = DockStyle.Fill;
            _grille.DataSource = _lignes;
            GridHelper.ColonnesEditables(_grille, "Quantite", "PrixAchat");
            Theme.FormatColumn(_grille, "PrixAchat", "N2");
            Theme.FormatColumn(_grille, "Total", "N2");
            _grille.CellEndEdit += Grille_CellEndEdit;
            _grille.DataError += (s, e) => { e.ThrowException = false; _lblErreur.Text = "Valeur invalide : saisissez un nombre."; };
            _grille.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete && !_grille.IsCurrentCellInEditMode)
                {
                    RetirerLigne();
                    e.Handled = true;
                }
            };

            var zoneGrille = new Panel { Dock = DockStyle.Fill, Padding = new Padding(28, 0, 28, 0) };
            zoneGrille.Controls.Add(_grille);

            // ----- bas : total + boutons -----
            var bas = new Panel { Dock = DockStyle.Bottom, Height = 110 };

            _lblTotal.AutoSize = false;
            _lblTotal.Font = Theme.Heading;
            _lblTotal.ForeColor = Theme.Text;
            _lblTotal.Size = new Size(500, 32);
            _lblTotal.Location = new Point(28, 12);

            var btnRetirer = Theme.DangerButton("Retirer la ligne");
            btnRetirer.Size = new Size(150, 34);
            btnRetirer.Location = new Point(28, 56);
            btnRetirer.Click += (s, e) => RetirerLigne();

            _lblErreur.AutoSize = false;
            _lblErreur.ForeColor = Theme.Danger;
            _lblErreur.Font = Theme.Small;
            _lblErreur.Size = new Size(330, 44);
            _lblErreur.Location = new Point(194, 52);

            var btnEnregistrer = Theme.PrimaryButton(_edition ? "Enregistrer les modifications" : "Enregistrer la commande");
            btnEnregistrer.Size = new Size(240, 42);
            btnEnregistrer.Location = new Point(632, 30);
            btnEnregistrer.Click += Enregistrer;

            var btnAnnuler = Theme.SecondaryButton("Annuler");
            btnAnnuler.Size = new Size(100, 42);
            btnAnnuler.Location = new Point(522, 30);
            btnAnnuler.DialogResult = DialogResult.Cancel;

            bas.Controls.Add(_lblTotal);
            bas.Controls.Add(btnRetirer);
            bas.Controls.Add(_lblErreur);
            bas.Controls.Add(btnAnnuler);
            bas.Controls.Add(btnEnregistrer);

            Controls.Add(zoneGrille);
            Controls.Add(bas);
            Controls.Add(haut);
            CancelButton = btnAnnuler;

            Load += (s, e) =>
            {
                _cboFournisseur.DataSource = _fournisseurs.GetChoix();
                if (_edition)
                {
                    _cboFournisseur.SelectedValue = _ctrl.GetFournisseurId(_numero);
                    foreach (var l in _ctrl.GetLignes(_numero)) _lignes.Add(l);
                }
                ChargerAutoCompletion();
                MettreAJourTotal();
                _txtScan.Focus();
            };
        }

        private void ChargerAutoCompletion()
        {
            var source = new AutoCompleteStringCollection();
            source.AddRange(_ctrl.GetSkus().ToArray());
            _txtScan.AutoCompleteCustomSource = source;
        }

        private void Ajouter()
        {
            _lblErreur.Text = "";
            string saisie = _txtScan.Text.Trim();
            if (saisie.Length == 0) return;

            string erreur;
            var ligne = _ctrl.TrouverVariante(saisie, out erreur);
            if (ligne == null)
            {
                _lblErreur.Text = erreur + " Utilisez « Nouvelle référence… » pour la créer.";
                _txtScan.SelectAll();
                return;
            }

            int qte = (int)_nudQte.Value;
            var existante = _lignes.FirstOrDefault(l => l.Sku == ligne.Sku);
            if (existante != null)
            {
                existante.Quantite += qte;
                _lignes.ResetItem(_lignes.IndexOf(existante));
            }
            else
            {
                ligne.Quantite = qte;
                _lignes.Add(ligne);
            }

            _txtScan.Clear();
            _nudQte.Value = 1;
            _txtScan.Focus();
            MettreAJourTotal();
        }

        private void NouvelleReference()
        {
            using (var dlg = new ReferenceDialog(_txtScan.Text.Trim()))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    ChargerAutoCompletion();
                    _txtScan.Text = dlg.SkuCree;
                    Ajouter();   // la nouvelle référence entre directement dans la commande
                }
            }
        }

        private void RetirerLigne()
        {
            if (_grille.CurrentRow == null) return;
            _lignes.RemoveAt(_grille.CurrentRow.Index);
            MettreAJourTotal();
            _lblErreur.Text = "";
        }

        private void Grille_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _lignes.Count) return;
            var l = _lignes[e.RowIndex];
            if (l.Quantite < 1) l.Quantite = 1;
            if (l.PrixAchat < 0) l.PrixAchat = 0m;
            _lignes.ResetItem(e.RowIndex);
            MettreAJourTotal();
        }

        private void MettreAJourTotal()
        {
            _lblTotal.Text = "Total : " + Theme.Money(_lignes.Sum(l => l.Total))
                + "   (" + _lignes.Sum(l => l.Quantite) + " pièces)";
        }

        private void Enregistrer(object sender, EventArgs e)
        {
            _grille.EndEdit();
            _lblErreur.Text = "";

            var fournisseur = _cboFournisseur.SelectedItem as FournisseurChoixDto;
            if (fournisseur == null) { _lblErreur.Text = "Créez d'abord un fournisseur (menu Fournisseurs)."; return; }

            Resultat r;
            try
            {
                if (_edition)
                {
                    r = _ctrl.Modifier(_numero, fournisseur.Id, _lignes.ToList());
                }
                else
                {
                    int numero;
                    r = _ctrl.Creer(fournisseur.Id, _lignes.ToList(), out numero);
                }
            }
            catch (Exception ex)
            {
                r = Resultat.Erreur("Erreur : " + ex.Message);
            }

            if (!r.Succes) { _lblErreur.Text = r.Message; return; }

            MessageSucces = r.Message;
            DialogResult = DialogResult.OK;
        }
    }
}
