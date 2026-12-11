using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Retours clients : deux onglets (nouveau retour / historique).</summary>
    public class RetoursView : UserControl
    {
        private readonly TabButton _tabNouveau = new TabButton();
        private readonly TabButton _tabHisto = new TabButton();
        private readonly RetourNouveauPanel _nouveau = new RetourNouveauPanel();
        private readonly RetourHistoriquePanel _histo = new RetourHistoriquePanel();

        public RetoursView()
        {
            BackColor = Theme.Background;

            _tabNouveau.Text = "Nouveau retour";
            _tabNouveau.Location = new Point(10, 0);
            _tabHisto.Text = "Historique";
            _tabHisto.Location = new Point(140, 0);
            _tabNouveau.Click += (s, e) => Choisir(true);
            _tabHisto.Click += (s, e) => Choisir(false);

            var onglets = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Color.White };
            onglets.Paint += (s, e) =>
            {
                using (var stylo = new Pen(Theme.Border))
                    e.Graphics.DrawLine(stylo, 0, onglets.Height - 1, onglets.Width, onglets.Height - 1);
            };
            onglets.Controls.Add(_tabNouveau);
            onglets.Controls.Add(_tabHisto);

            var espace = new Panel { Dock = DockStyle.Top, Height = 16, BackColor = Theme.Background };

            _nouveau.Dock = DockStyle.Fill;
            _histo.Dock = DockStyle.Fill;

            Controls.Add(_nouveau);
            Controls.Add(_histo);
            Controls.Add(espace);
            Controls.Add(onglets);

            _nouveau.RetourEnregistre += (s, e) => _histo.Recharger();
            Choisir(true);
        }

        private void Choisir(bool nouveau)
        {
            _tabNouveau.Active = nouveau;
            _tabHisto.Active = !nouveau;
            _nouveau.Visible = nouveau;
            _histo.Visible = !nouveau;
            if (!nouveau) _histo.Recharger();
        }
    }

    // =========================================================================
    public class RetourNouveauPanel : UserControl
    {
        private readonly RetourController _ctrl = new RetourController();
        private readonly BindingList<LigneRetourDto> _lignes = new BindingList<LigneRetourDto>();
        private VenteRetourDto _vente;

        private readonly TextBox _txtNumero = Theme.Input();
        private readonly Label _lblVente = new Label();
        private readonly DataGridView _grille = new DataGridView();
        private readonly TextBox _txtMotif = Theme.Input();
        private readonly Label _lblTotal = new Label();
        private readonly Button _btnValider = Theme.PrimaryButton("Valider le retour");
        private readonly Label _lblMessage = new Label();

        public event EventHandler RetourEnregistre;

        public RetourNouveauPanel()
        {
            BackColor = Theme.Background;

            // ===== carte de gauche : recherche de la vente + lignes =====
            var carteGauche = new CardPanel { Dock = DockStyle.Fill };

            _txtNumero.Font = new Font("Segoe UI", 12F);
            _txtNumero.Width = 220;
            _txtNumero.Location = new Point(0, 8);
            Theme.Placeholder(_txtNumero, "N° de la vente, puis Entrée");
            _txtNumero.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Rechercher(); }
            };

            var btnRech = Theme.PrimaryButton("Rechercher");
            btnRech.Size = new Size(130, 34);
            btnRech.Location = new Point(236, 8);
            btnRech.Click += (s, e) => Rechercher();

            var btnParcourir = Theme.SecondaryButton("Parcourir les ventes");
            btnParcourir.Size = new Size(190, 34);
            btnParcourir.Location = new Point(376, 8);
            btnParcourir.Click += (s, e) => Parcourir();

            var barre = new Panel { Dock = DockStyle.Top, Height = 52 };
            barre.Controls.Add(_txtNumero);
            barre.Controls.Add(btnRech);
            barre.Controls.Add(btnParcourir);

            _lblVente.Dock = DockStyle.Top;
            _lblVente.Height = 36;
            _lblVente.Font = Theme.Base;
            _lblVente.ForeColor = Theme.Muted;
            _lblVente.TextAlign = ContentAlignment.MiddleLeft;
            _lblVente.Text = "Saisissez le numéro du ticket, ou cliquez sur « Parcourir les ventes ».";

            Theme.StyleGrid(_grille);
            _grille.ReadOnly = false;
            _grille.Dock = DockStyle.Fill;
            _grille.DataSource = _lignes;
            GridHelper.ColonnesEditables(_grille, "QuantiteRetour", "Revendable");
            Theme.FormatColumn(_grille, "PrixPaye", "N2");
            Theme.FormatColumn(_grille, "Remboursement", "N2");
            _grille.CellEndEdit += Grille_CellEndEdit;
            _grille.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (_grille.IsCurrentCellDirty) _grille.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            _grille.DataError += (s, e) => { e.ThrowException = false; Afficher(false, "Valeur invalide : saisissez un nombre."); };

            carteGauche.Controls.Add(_grille);
            carteGauche.Controls.Add(_lblVente);
            carteGauche.Controls.Add(barre);

            // ===== carte de droite : motif + remboursement =====
            var carteDroite = new CardPanel { Dock = DockStyle.Right, Width = 340 };
            var flux = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };
            flux.Controls.Add(new Label
            {
                Text = "Retour client",
                AutoSize = true,
                Font = Theme.Heading,
                ForeColor = Theme.Text,
                Margin = new Padding(0, 0, 0, 4)
            });

            flux.Controls.Add(Theme.FieldLabel("Motif du retour"));
            _txtMotif.Multiline = true;
            _txtMotif.Size = new Size(290, 80);
            flux.Controls.Add(_txtMotif);

            var lblA = Theme.FieldLabel("À rembourser");
            lblA.Margin = new Padding(0, 22, 0, 0);
            flux.Controls.Add(lblA);

            _lblTotal.AutoSize = false;
            _lblTotal.Size = new Size(290, 56);
            _lblTotal.Font = Theme.Kpi;
            _lblTotal.ForeColor = Theme.Accent;
            _lblTotal.TextAlign = ContentAlignment.MiddleLeft;
            _lblTotal.Margin = new Padding(0);
            flux.Controls.Add(_lblTotal);

            flux.Controls.Add(new Label
            {
                Text = "Le remboursement se fait au prix payé à l'origine, remise comprise.\n"
                     + "Décochez « Revendable » pour un article abîmé : il n'est pas remis en stock.",
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                AutoSize = false,
                Size = new Size(290, 64),
                Margin = new Padding(0, 10, 0, 0)
            });

            _btnValider.Size = new Size(290, 50);
            _btnValider.Margin = new Padding(0, 12, 0, 0);
            _btnValider.Click += (s, e) => Valider();
            flux.Controls.Add(_btnValider);

            _lblMessage.AutoSize = false;
            _lblMessage.Size = new Size(290, 70);
            _lblMessage.Margin = new Padding(0, 12, 0, 0);
            _lblMessage.Font = Theme.Small;
            flux.Controls.Add(_lblMessage);

            carteDroite.Controls.Add(flux);

            var espace = new Panel { Dock = DockStyle.Right, Width = 16, BackColor = Theme.Background };
            Controls.Add(carteGauche);
            Controls.Add(espace);
            Controls.Add(carteDroite);

            Reinitialiser();
        }

        private void Reinitialiser()
        {
            _vente = null;
            _lignes.Clear();
            _txtMotif.Clear();
            MettreAJourTotal();
        }

        private void Parcourir()
        {
            using (var dlg = new VenteChoixDialog())
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    _txtNumero.Text = dlg.NumeroChoisi.ToString();
                    Rechercher();
                }
            }
        }

        private void Rechercher()
        {
            int numero;
            if (!int.TryParse(_txtNumero.Text.Trim(), out numero))
            {
                Afficher(false, "Saisissez un numéro de vente valide.");
                return;
            }

            try
            {
                string erreur;
                var vente = _ctrl.ChargerVente(numero, out erreur);
                if (vente == null)
                {
                    Reinitialiser();
                    _lblVente.Text = "";
                    Afficher(false, erreur);
                    return;
                }

                _vente = vente;
                _lignes.Clear();
                foreach (var l in vente.Lignes) _lignes.Add(l);

                _lblVente.Text = "Vente n°" + vente.NumeroVente + " du " + vente.DateVente.ToString("dd/MM/yyyy HH:mm")
                    + "  ·  vendeur : " + vente.Vendeur
                    + (vente.Client != null ? "  ·  client : " + vente.Client : "")
                    + "  ·  total : " + Theme.Money(vente.TotalTTC);
                _lblMessage.Text = "";
                MettreAJourTotal();
            }
            catch (Exception ex)
            {
                Afficher(false, "Erreur : " + ex.Message);
            }
        }

        private void Grille_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _lignes.Count) return;
            var l = _lignes[e.RowIndex];

            if (l.QuantiteRetour < 0) l.QuantiteRetour = 0;
            if (l.QuantiteRetour > l.Retournable)
            {
                l.QuantiteRetour = Math.Max(l.Retournable, 0);
                Afficher(false, "Quantité retournable : " + Math.Max(l.Retournable, 0) + ".");
            }

            _lignes.ResetItem(e.RowIndex);
            MettreAJourTotal();
        }

        private void MettreAJourTotal()
        {
            _lblTotal.Text = Theme.Money(_lignes.Sum(l => l.Remboursement));
            _btnValider.Enabled = _vente != null;
        }

        private void Valider()
        {
            _grille.EndEdit();
            if (_vente == null) { Afficher(false, "Recherchez d'abord une vente."); return; }

            var choisies = _lignes.Where(l => l.QuantiteRetour > 0).ToList();

            ResultatRetour r;
            try
            {
                r = _ctrl.Valider(_vente.NumeroVente, _lignes.ToList(), _txtMotif.Text);
            }
            catch (Exception ex)
            {
                r = ResultatRetour.Erreur("Erreur : " + ex.Message);
            }

            if (!r.Succes) { Afficher(false, r.Message); return; }

            string bon = ConstruireBon(r, choisies, _vente.NumeroVente, _txtMotif.Text.Trim());
            Reinitialiser();
            _txtNumero.Clear();
            _lblVente.Text = "Saisissez le numéro du ticket, ou cliquez sur « Parcourir les ventes ».";
            Afficher(true, r.Message + " Remboursé : " + Theme.Money(r.Total) + ".");

            if (RetourEnregistre != null) RetourEnregistre(this, EventArgs.Empty);
            using (var dlg = new TicketDialog(bon)) dlg.ShowDialog(FindForm());
        }

        private static string ConstruireBon(ResultatRetour r, System.Collections.Generic.List<LigneRetourDto> lignes, int numeroVente, string motif)
        {
            const int L = 40;
            var sb = new StringBuilder();
            sb.AppendLine(Centrer(Theme.AppName.ToUpper(), L));
            sb.AppendLine(Centrer("BON DE RETOUR n° " + r.IdRetour, L));
            sb.AppendLine(Centrer(r.Date.ToString("dd/MM/yyyy HH:mm"), L));
            sb.AppendLine("Vente d'origine : n° " + numeroVente);
            sb.AppendLine("Motif : " + motif);
            sb.AppendLine(new string('-', L));

            foreach (var l in lignes)
            {
                string titre = l.Article + " " + l.Taille + "/" + l.Couleur;
                sb.AppendLine(titre.Length <= L ? titre : titre.Substring(0, L));
                sb.AppendLine(Aligner(l.QuantiteRetour + " x " + l.PrixPaye.ToString("N2") + (l.Revendable ? "" : " (abîmé)"),
                    l.Remboursement.ToString("N2"), L));
            }

            sb.AppendLine(new string('-', L));
            sb.AppendLine(Aligner("TOTAL REMBOURSÉ", r.Total.ToString("N2") + " " + Theme.Devise, L));
            return sb.ToString();
        }

        private static string Aligner(string gauche, string droite, int largeur)
        {
            int place = largeur - droite.Length - 1;
            if (gauche.Length > place) gauche = gauche.Substring(0, Math.Max(place, 0));
            return gauche.PadRight(largeur - droite.Length) + droite;
        }

        private static string Centrer(string texte, int largeur)
        {
            return texte.Length >= largeur ? texte : new string(' ', (largeur - texte.Length) / 2) + texte;
        }

        private void Afficher(bool succes, string message)
        {
            _lblMessage.ForeColor = succes ? Theme.Success : Theme.Danger;
            _lblMessage.Text = message;
        }
    }

    // =========================================================================
    public class RetourHistoriquePanel : UserControl
    {
        private readonly RetourController _ctrl = new RetourController();
        private readonly DataGridView _grille = new DataGridView();

        public RetourHistoriquePanel()
        {
            BackColor = Theme.Background;
            var carte = new CardPanel { Dock = DockStyle.Fill };
            Theme.StyleGrid(_grille);
            _grille.Dock = DockStyle.Fill;
            carte.Controls.Add(_grille);
            Controls.Add(carte);
        }

        public void Recharger()
        {
            try
            {
                _grille.DataSource = _ctrl.GetHistorique();
                Theme.FormatColumn(_grille, "Date", "dd/MM/yyyy HH:mm");
                Theme.FormatColumn(_grille, "Total", "N2");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Impossible de charger l'historique :\n" + ex.Message, Theme.AppName,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
