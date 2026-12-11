using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>La caisse : scanner / saisir un article, remplir le panier, encaisser.</summary>
    public class VentesView : UserControl
    {
        private readonly VenteController _ctrl = new VenteController();
        private readonly BindingList<LignePanierDto> _panier = new BindingList<LignePanierDto>();

        // ----- panier -----
        private readonly DataGridView _grille = new DataGridView();
        private readonly Label _lblVide = new Label();
        private readonly TextBox _txtScan = Theme.Input();
        private readonly NumericUpDown _nudQte = new NumericUpDown();
        private readonly Label _lblNb = new Label();

        // ----- encaissement -----
        private readonly ComboBox _cboClient = Theme.Combo();
        private readonly Label _lblHT = new Label();
        private readonly Label _lblTVA = new Label();
        private readonly Label _lblTotal = new Label();
        private readonly Button _btnValider = Theme.PrimaryButton("Valider la vente");
        private readonly Label _lblMessage = new Label();

        public VentesView()
        {
            BackColor = Theme.Background;

            // =====================================================
            // Carte de gauche : saisie + panier
            // =====================================================
            var cartePanier = new CardPanel { Dock = DockStyle.Fill };

            // ----- barre de saisie -----
            _txtScan.Font = new Font("Segoe UI", 12F);
            _txtScan.Width = 380;
            _txtScan.Location = new Point(0, 12);
            Theme.Placeholder(_txtScan, "SKU ou code-barres, puis Entrée");
            _txtScan.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            _txtScan.AutoCompleteSource = AutoCompleteSource.CustomSource;
            _txtScan.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    AjouterAuPanier();
                }
            };

            var lblQte = new Label
            {
                Text = "Qté",
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                AutoSize = true,
                Location = new Point(396, 18)
            };
            _nudQte.Minimum = 1;
            _nudQte.Maximum = 999;
            _nudQte.Value = 1;
            _nudQte.Width = 64;
            _nudQte.Font = new Font("Segoe UI", 12F);
            _nudQte.BorderStyle = BorderStyle.FixedSingle;
            _nudQte.Location = new Point(428, 12);

            var btnAjouter = Theme.PrimaryButton("Ajouter");
            btnAjouter.Size = new Size(110, 34);
            btnAjouter.Location = new Point(508, 11);
            btnAjouter.Click += (s, e) => AjouterAuPanier();

            var barre = new Panel { Dock = DockStyle.Top, Height = 62 };
            barre.Controls.Add(_txtScan);
            barre.Controls.Add(lblQte);
            barre.Controls.Add(_nudQte);
            barre.Controls.Add(btnAjouter);

            // ----- tableau du panier (Qté et Remise modifiables directement) -----
            Theme.StyleGrid(_grille);
            _grille.ReadOnly = false;
            _grille.Dock = DockStyle.Fill;
            _grille.DataSource = _panier;
            ConfigurerColonnes();
            _grille.CellParsing += Grille_CellParsing;
            _grille.CellEndEdit += Grille_CellEndEdit;
            _grille.DataError += (s, e) =>
            {
                e.ThrowException = false;
                Afficher(false, "Valeur invalide : saisissez un nombre.");
            };

            _lblVide.Dock = DockStyle.Fill;
            _lblVide.Text = "Le panier est vide." + Environment.NewLine + "Scannez ou saisissez un SKU pour commencer.";
            _lblVide.TextAlign = ContentAlignment.MiddleCenter;
            _lblVide.Font = Theme.Base;
            _lblVide.ForeColor = Theme.Muted;

            // ----- barre du bas -----
            var btnRetirer = Theme.SecondaryButton("Retirer la ligne");
            btnRetirer.Size = new Size(150, 36);
            btnRetirer.Location = new Point(0, 8);
            btnRetirer.Click += (s, e) => RetirerLigne();

            var btnVider = Theme.DangerButton("Vider le panier");
            btnVider.Size = new Size(150, 36);
            btnVider.Location = new Point(160, 8);
            btnVider.Click += (s, e) => ViderAvecConfirmation();

            _lblNb.Dock = DockStyle.Right;
            _lblNb.Width = 200;
            _lblNb.TextAlign = ContentAlignment.MiddleRight;
            _lblNb.Font = Theme.Small;
            _lblNb.ForeColor = Theme.Muted;

            var bas = new Panel { Dock = DockStyle.Bottom, Height = 52 };
            bas.Controls.Add(btnRetirer);
            bas.Controls.Add(btnVider);
            bas.Controls.Add(_lblNb);

            cartePanier.Controls.Add(_grille);
            cartePanier.Controls.Add(_lblVide);
            cartePanier.Controls.Add(bas);
            cartePanier.Controls.Add(barre);

            // =====================================================
            // Carte de droite : encaissement
            // =====================================================
            var carteCaisse = new CardPanel { Dock = DockStyle.Right, Width = 360 };
            var flux = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };

            flux.Controls.Add(new Label
            {
                Text = "Encaissement",
                AutoSize = true,
                Font = Theme.Heading,
                ForeColor = Theme.Text,
                Margin = new Padding(0, 0, 0, 4)
            });

            flux.Controls.Add(Theme.FieldLabel("Client"));
            flux.Controls.Add(_cboClient);

            var totaux = new TableLayoutPanel
            {
                Width = 300,
                Height = 64,
                ColumnCount = 2,
                RowCount = 2,
                Margin = new Padding(0, 24, 0, 0)
            };
            totaux.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            totaux.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            totaux.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            totaux.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            totaux.Controls.Add(Etiquette("Total HT"), 0, 0);
            totaux.Controls.Add(Valeur(_lblHT), 1, 0);
            totaux.Controls.Add(Etiquette("TVA"), 0, 1);
            totaux.Controls.Add(Valeur(_lblTVA), 1, 1);
            flux.Controls.Add(totaux);

            var lblAPayer = Theme.FieldLabel("À payer (TTC)");
            lblAPayer.Margin = new Padding(0, 14, 0, 0);
            flux.Controls.Add(lblAPayer);

            _lblTotal.AutoSize = false;
            _lblTotal.Size = new Size(300, 56);
            _lblTotal.Font = Theme.Kpi;
            _lblTotal.ForeColor = Theme.Accent;
            _lblTotal.TextAlign = ContentAlignment.MiddleLeft;
            _lblTotal.Margin = new Padding(0);
            flux.Controls.Add(_lblTotal);

            _btnValider.Size = new Size(300, 54);
            _btnValider.Margin = new Padding(0, 14, 0, 0);
            _btnValider.Click += (s, e) => ValiderVente();
            flux.Controls.Add(_btnValider);

            _lblMessage.AutoSize = false;
            _lblMessage.Size = new Size(300, 70);
            _lblMessage.Margin = new Padding(0, 12, 0, 0);
            _lblMessage.Font = Theme.Small;
            flux.Controls.Add(_lblMessage);

            carteCaisse.Controls.Add(flux);

            // =====================================================
            // Assemblage : Fill d'abord, puis l'espace, puis la carte de droite
            // =====================================================
            var espace = new Panel { Dock = DockStyle.Right, Width = 16, BackColor = Theme.Background };
            Controls.Add(cartePanier);
            Controls.Add(espace);
            Controls.Add(carteCaisse);

            Load += (s, e) => Initialiser();
        }

        private static Label Etiquette(string texte)
        {
            return new Label
            {
                Text = texte,
                Dock = DockStyle.Fill,
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                TextAlign = ContentAlignment.MiddleLeft
            };
        }

        private static Label Valeur(Label l)
        {
            l.Dock = DockStyle.Fill;
            l.Font = Theme.Base;
            l.ForeColor = Theme.Text;
            l.TextAlign = ContentAlignment.MiddleRight;
            return l;
        }

        private void ConfigurerColonnes()
        {
            foreach (DataGridViewColumn c in _grille.Columns)
                c.ReadOnly = (c.Name != "Quantite" && c.Name != "Remise");

            Theme.FormatColumn(_grille, "PrixUnitaire", "N2");
            Theme.FormatColumn(_grille, "Remise", "N2");
            Theme.FormatColumn(_grille, "TotalTTC", "N2");

            if (_grille.Columns.Contains("Quantite"))
                _grille.Columns["Quantite"].HeaderCell.Style.ForeColor = Theme.Accent;
            if (_grille.Columns.Contains("Remise"))
            {
                _grille.Columns["Remise"].HeaderText = "Remise (€ ou %)";
                _grille.Columns["Remise"].HeaderCell.Style.ForeColor = Theme.Accent;
            }
        }

        private void Initialiser()
        {
            try
            {
                _cboClient.DisplayMember = "Libelle";
                _cboClient.ValueMember = "Code";
                _cboClient.DataSource = _ctrl.GetClients();

                ChargerAutoCompletion();
                MettreAJourTotaux();
                _txtScan.Focus();
            }
            catch (Exception ex)
            {
                Afficher(false, "Chargement impossible : " + ex.Message);
            }
        }

        private void ChargerAutoCompletion()
        {
            var source = new AutoCompleteStringCollection();
            source.AddRange(_ctrl.GetSkusVendables().ToArray());
            _txtScan.AutoCompleteCustomSource = source;
        }

        // =====================================================
        // Panier
        // =====================================================
        private void AjouterAuPanier()
        {
            string saisie = _txtScan.Text.Trim();
            if (saisie.Length == 0) return;
            int quantite = (int)_nudQte.Value;

            try
            {
                string erreur;
                var ligne = _ctrl.TrouverVariante(saisie, out erreur);
                if (ligne == null)
                {
                    Afficher(false, erreur);
                    _txtScan.SelectAll();
                    return;
                }

                var existante = _panier.FirstOrDefault(l => l.Sku == ligne.Sku);
                int dejaAuPanier = existante != null ? existante.Quantite : 0;

                if (dejaAuPanier + quantite > ligne.StockDisponible)
                {
                    Afficher(false, "Stock insuffisant : " + ligne.StockDisponible + " disponible(s)"
                        + (dejaAuPanier > 0 ? ", dont " + dejaAuPanier + " déjà au panier." : "."));
                    return;
                }

                if (existante != null)
                {
                    existante.Quantite = dejaAuPanier + quantite;
                    existante.StockDisponible = ligne.StockDisponible;
                    _panier.ResetItem(_panier.IndexOf(existante));
                }
                else
                {
                    ligne.Quantite = quantite;
                    _panier.Add(ligne);
                }

                Afficher(true, ligne.Article + " (" + ligne.Taille + ", " + ligne.Couleur + ") ajouté.");
                _txtScan.Clear();
                _nudQte.Value = 1;
                _txtScan.Focus();
                MettreAJourTotaux();
            }
            catch (Exception ex)
            {
                Afficher(false, "Erreur : " + ex.Message);
            }
        }

        private void Grille_CellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || _grille.Columns[e.ColumnIndex].Name != "Remise") return;

            string saisie = Convert.ToString(e.Value).Trim();
            if (saisie.Length == 0) return;

            bool pourcentage = saisie.EndsWith("%", StringComparison.Ordinal);
            if (pourcentage) saisie = saisie.Substring(0, saisie.Length - 1).Trim();

            decimal valeur;
            if (!LireDecimal(saisie, out valeur))
            {
                e.ParsingApplied = false;
                Afficher(false, "Remise invalide : saisissez un montant (ex. 12,50) ou un pourcentage (ex. 10%).");
                return;
            }

            if (pourcentage)
            {
                var ligne = _grille.Rows[e.RowIndex].DataBoundItem as LignePanierDto;
                if (ligne != null)
                {
                    decimal brut = ligne.PrixUnitaire * ligne.Quantite;
                    valeur = Math.Round(brut * valeur / 100m, 2, MidpointRounding.AwayFromZero);
                }
            }

            e.Value = valeur;
            e.ParsingApplied = true;
        }

        private static bool LireDecimal(string texte, out decimal valeur)
        {
            if (decimal.TryParse(texte, NumberStyles.Number, CultureInfo.CurrentCulture, out valeur))
                return true;

            string normalise = texte.Replace(',', '.');
            return decimal.TryParse(normalise, NumberStyles.Number, CultureInfo.InvariantCulture, out valeur);
        }

        private void Grille_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _panier.Count) return;
            var l = _panier[e.RowIndex];

            if (l.Quantite < 1) l.Quantite = 1;
            if (l.Quantite > l.StockDisponible)
            {
                l.Quantite = l.StockDisponible;
                Afficher(false, "Stock disponible : " + l.StockDisponible + ".");
            }

            decimal brut = l.PrixUnitaire * l.Quantite;
            if (l.Remise < 0)
            {
                l.Remise = 0m;
                Afficher(false, "La remise doit être positive et exprimée en montant.");
            }
            if (l.Remise > brut)
            {
                l.Remise = brut;
                Afficher(false, "La remise ne peut pas dépasser le montant de la ligne.");
            }

            _panier.ResetItem(e.RowIndex);
            MettreAJourTotaux();
        }

        private void RetirerLigne()
        {
            if (_grille.CurrentRow == null) return;
            _panier.RemoveAt(_grille.CurrentRow.Index);
            MettreAJourTotaux();
            _txtScan.Focus();
        }

        private void ViderAvecConfirmation()
        {
            if (_panier.Count == 0) return;
            var reponse = MessageBox.Show("Vider tout le panier ?", Theme.AppName,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (reponse == DialogResult.Yes)
            {
                ViderPanier();
                _lblMessage.Text = "";
            }
        }

        private void ViderPanier()
        {
            _panier.Clear();
            MettreAJourTotaux();
            _txtScan.Focus();
        }

        private void MettreAJourTotaux()
        {
            var t = _ctrl.CalculerTotaux(_panier);
            _lblHT.Text = Theme.Money(t.HT);
            _lblTVA.Text = Theme.Money(t.TVA);
            _lblTotal.Text = Theme.Money(t.TTC);

            int pieces = _panier.Sum(l => l.Quantite);
            _lblNb.Text = pieces + (pieces > 1 ? " pièces" : " pièce") + " au panier";

            bool vide = _panier.Count == 0;
            _grille.Visible = !vide;
            _lblVide.Visible = vide;
            _btnValider.Enabled = !vide;
        }

        // =====================================================
        // Validation
        // =====================================================
        private void ValiderVente()
        {
            _grille.EndEdit();
            if (_panier.Count == 0)
            {
                Afficher(false, "Le panier est vide.");
                return;
            }

            var client = _cboClient.SelectedItem as ClientChoixDto;
            string codeClient = client != null ? client.Code : "";
            var lignes = _panier.ToList();

            ResultatVente resultat;
            try
            {
                _btnValider.Enabled = false;
                resultat = _ctrl.Valider(lignes, codeClient);
            }
            catch (Exception ex)
            {
                resultat = ResultatVente.Erreur("Erreur : " + ex.Message);
            }
            finally
            {
                _btnValider.Enabled = true;
            }

            if (!resultat.Succes)
            {
                Afficher(false, resultat.Message);
                return;
            }

            // Le ticket est reconstruit depuis la base : c'est exactement celui qu'on pourra réimprimer plus tard
            string ticket = null;
            try { ticket = TicketBuilder.Vente(new HistoriqueVenteController().GetTicket(resultat.NumeroVente)); }
            catch { /* la vente est enregistrée, seul l'affichage du ticket a échoué */ }

            ViderPanier();
            Afficher(true, "Vente n°" + resultat.NumeroVente + " enregistrée : " + Theme.Money(resultat.Totaux.TTC) + ".");

            try { ChargerAutoCompletion(); } catch { /* sans importance */ }

            if (ticket != null)
            {
                using (var dlg = new TicketDialog(ticket))
                    dlg.ShowDialog(FindForm());
            }

            _txtScan.Focus();
        }

        private void Afficher(bool succes, string message)
        {
            _lblMessage.ForeColor = succes ? Theme.Success : Theme.Danger;
            _lblMessage.Text = message;
        }
    }
}
