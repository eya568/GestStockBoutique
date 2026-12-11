using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    public class ArticlesView : UserControl
    {
        private readonly ArticleController _ctrl = new ArticleController();

        // ----- liste -----
        private readonly DataGridView _grille = new DataGridView();
        private readonly TextBox _txtRecherche = Theme.Input();
        private readonly Label _lblCompteur = new Label();

        // ----- formulaire article -----
        private readonly Label _lblFormTitre = new Label();
        private readonly TextBox _txtCode = Theme.Input();
        private readonly TextBox _txtDesignation = Theme.Input();
        private readonly TextBox _txtMarque = Theme.Input();
        private readonly TextBox _txtTva = Theme.Input();
        private readonly ComboBox _cboCategorie = Theme.Combo();
        private readonly CheckBox _chkActif = new CheckBox();
        private readonly Button _btnEnregistrer = Theme.PrimaryButton("Enregistrer");
        private readonly Button _btnNouveau = Theme.SecondaryButton("Nouveau");
        private readonly Button _btnSupprimer = Theme.DangerButton("Supprimer");
        private readonly Label _lblMessage = new Label();

        // ----- détails (variantes / prix) -----
        private readonly Label _lblDetailTitre = new Label();
        private readonly Label _lblDetailVide = new Label();
        private readonly Panel _onglets = new Panel();
        private readonly Panel _zoneDetail = new Panel();
        private readonly TabButton _tabVariantes = new TabButton();
        private readonly TabButton _tabPrix = new TabButton();
        private readonly VariantesPanel _variantes = new VariantesPanel();
        private readonly PrixPanel _prix = new PrixPanel();
        private string _codeDetail;

        private bool _nouveau = true;
        private bool _chargement;

        public ArticlesView()
        {
            BackColor = Theme.Background;

            // ===== carte : recherche + liste des articles =====
            var carteListe = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 16) };

            Theme.StyleGrid(_grille);
            _grille.Dock = DockStyle.Fill;

            var barre = new Panel { Dock = DockStyle.Top, Height = 52 };
            _txtRecherche.Location = new Point(0, 6);
            _txtRecherche.Width = 360;
            Theme.Placeholder(_txtRecherche, "Rechercher (code, désignation, marque)");

            _lblCompteur.Dock = DockStyle.Right;
            _lblCompteur.Width = 160;
            _lblCompteur.TextAlign = ContentAlignment.MiddleRight;
            _lblCompteur.Font = Theme.Small;
            _lblCompteur.ForeColor = Theme.Muted;

            barre.Controls.Add(_txtRecherche);
            barre.Controls.Add(_lblCompteur);

            carteListe.Controls.Add(_grille);
            carteListe.Controls.Add(barre);

            // ===== carte : détails de l'article sélectionné (onglets Variantes / Prix) =====
            var carteDetail = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0) };

            _lblDetailTitre.Dock = DockStyle.Top;
            _lblDetailTitre.Height = 34;
            _lblDetailTitre.Font = Theme.Heading;
            _lblDetailTitre.ForeColor = Theme.Text;
            _lblDetailTitre.TextAlign = ContentAlignment.MiddleLeft;

            _onglets.Dock = DockStyle.Top;
            _onglets.Height = 40;
            _onglets.Paint += (s, e) =>
            {
                using (var stylo = new Pen(Theme.Border))
                    e.Graphics.DrawLine(stylo, 0, _onglets.Height - 1, _onglets.Width, _onglets.Height - 1);
            };
            _tabVariantes.Text = "Variantes";
            _tabVariantes.Location = new Point(0, 0);
            _tabPrix.Text = "Prix";
            _tabPrix.Location = new Point(130, 0);
            _onglets.Controls.Add(_tabVariantes);
            _onglets.Controls.Add(_tabPrix);

            _zoneDetail.Dock = DockStyle.Fill;
            _zoneDetail.Padding = new Padding(0, 10, 0, 0);
            _variantes.Dock = DockStyle.Fill;
            _prix.Dock = DockStyle.Fill;
            _prix.Visible = false;
            _zoneDetail.Controls.Add(_variantes);
            _zoneDetail.Controls.Add(_prix);

            _lblDetailVide.Dock = DockStyle.Fill;
            _lblDetailVide.Text = "Sélectionnez un article pour gérer ses variantes et ses prix.";
            _lblDetailVide.TextAlign = ContentAlignment.MiddleCenter;
            _lblDetailVide.Font = Theme.Base;
            _lblDetailVide.ForeColor = Theme.Muted;

            carteDetail.Controls.Add(_zoneDetail);
            carteDetail.Controls.Add(_lblDetailVide);
            carteDetail.Controls.Add(_onglets);
            carteDetail.Controls.Add(_lblDetailTitre);

            // ===== colonne de gauche : liste au-dessus, détails en dessous =====
            var gauche = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Theme.Background
            };
            gauche.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            gauche.RowStyles.Add(new RowStyle(SizeType.Percent, 46));
            gauche.RowStyles.Add(new RowStyle(SizeType.Percent, 54));
            gauche.Controls.Add(carteListe, 0, 0);
            gauche.Controls.Add(carteDetail, 0, 1);

            // ===== carte de droite : formulaire de l'article =====
            var carteForm = new CardPanel { Dock = DockStyle.Right, Width = 350 };
            var flux = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };

            _lblFormTitre.AutoSize = true;
            _lblFormTitre.Font = Theme.Heading;
            _lblFormTitre.ForeColor = Theme.Text;
            _lblFormTitre.Margin = new Padding(0, 0, 0, 4);
            flux.Controls.Add(_lblFormTitre);

            AjouterChamp(flux, "Code article", _txtCode);
            AjouterChamp(flux, "Désignation", _txtDesignation);
            AjouterChamp(flux, "Marque", _txtMarque);
            AjouterChamp(flux, "TVA (fraction, ex : 0,19 = 19 %)", _txtTva);
            AjouterChamp(flux, "Catégorie", _cboCategorie);

            _chkActif.Text = "Article actif";
            _chkActif.Checked = true;
            _chkActif.AutoSize = true;
            _chkActif.Font = Theme.Base;
            _chkActif.ForeColor = Theme.Text;
            _chkActif.Margin = new Padding(0, 16, 0, 0);
            flux.Controls.Add(_chkActif);

            _btnEnregistrer.Width = 300;
            _btnEnregistrer.Margin = new Padding(0, 18, 0, 0);
            flux.Controls.Add(_btnEnregistrer);

            var ligne = new FlowLayoutPanel
            {
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = new Padding(0, 8, 0, 0)
            };
            _btnNouveau.Width = 146;
            _btnNouveau.Margin = new Padding(0, 0, 8, 0);
            _btnSupprimer.Width = 146;
            _btnSupprimer.Margin = new Padding(0);
            ligne.Controls.Add(_btnNouveau);
            ligne.Controls.Add(_btnSupprimer);
            flux.Controls.Add(ligne);

            _lblMessage.AutoSize = false;
            _lblMessage.Size = new Size(300, 54);
            _lblMessage.Margin = new Padding(0, 12, 0, 0);
            _lblMessage.Font = Theme.Small;
            flux.Controls.Add(_lblMessage);

            carteForm.Controls.Add(flux);

            // ===== assemblage : Fill d'abord, puis l'espace, puis la carte de droite =====
            var espace = new Panel { Dock = DockStyle.Right, Width = 16, BackColor = Theme.Background };
            Controls.Add(gauche);
            Controls.Add(espace);
            Controls.Add(carteForm);

            // ===== événements =====
            _btnEnregistrer.Click += (s, e) => Enregistrer();
            _btnNouveau.Click += (s, e) => NouveauFormulaire();
            _btnSupprimer.Click += (s, e) => Supprimer();
            _txtRecherche.TextChanged += (s, e) => ChargerArticles(_nouveau ? null : _txtCode.Text);
            _grille.SelectionChanged += Grille_SelectionChanged;
            _tabVariantes.Click += (s, e) => ChoisirOnglet(true);
            _tabPrix.Click += (s, e) => ChoisirOnglet(false);

            // quand les variantes ou les prix changent, la liste (stock, prix) se met à jour
            _variantes.Modifie += (s, e) => RechargerListe();
            _prix.Modifie += (s, e) => RechargerListe();

            ChoisirOnglet(true);
            AfficherDetails(null);
            Load += (s, e) => Initialiser();
        }

        private static void AjouterChamp(FlowLayoutPanel flux, string libelle, Control champ)
        {
            flux.Controls.Add(Theme.FieldLabel(libelle));
            flux.Controls.Add(champ);
        }

        private void ChoisirOnglet(bool variantes)
        {
            _tabVariantes.Active = variantes;
            _tabPrix.Active = !variantes;
            _variantes.Visible = variantes;
            _prix.Visible = !variantes;
        }

        private void AfficherDetails(ArticleDto a)
        {
            bool visible = a != null;
            _onglets.Visible = visible;
            _zoneDetail.Visible = visible;
            _lblDetailVide.Visible = !visible;
            _lblDetailTitre.Text = visible ? a.Designation + "   ·   " + a.CodeArticle : "Détails de l'article";
        }

        private void Initialiser()
        {
            try
            {
                _cboCategorie.DisplayMember = "DesignationCateg";
                _cboCategorie.ValueMember = "CodeCateg";
                _cboCategorie.DataSource = _ctrl.GetCategories();

                ChargerArticles(null);
                NouveauFormulaire();
            }
            catch (Exception ex)
            {
                Afficher(Resultat.Erreur("Chargement impossible : " + ex.Message));
            }
        }

        private void RechargerListe()
        {
            if (_nouveau || string.IsNullOrWhiteSpace(_txtCode.Text)) return;
            ChargerArticles(_txtCode.Text.Trim());
        }

        private void ChargerArticles(string codeASelectionner)
        {
            _chargement = true;
            var liste = _ctrl.GetAll(_txtRecherche.Text);
            _grille.DataSource = liste;

            Theme.FormatColumn(_grille, "TauxTVA", "P0");
            Theme.FormatColumn(_grille, "PrixVente", "N2");
            _lblCompteur.Text = liste.Count + (liste.Count > 1 ? " articles" : " article");

            _grille.CurrentCell = null;
            _grille.ClearSelection();
            DataGridViewRow cible = null;
            if (codeASelectionner != null)
            {
                foreach (DataGridViewRow r in _grille.Rows)
                {
                    var a = r.DataBoundItem as ArticleDto;
                    if (a != null && a.CodeArticle == codeASelectionner) { cible = r; break; }
                }
            }
            _chargement = false;

            if (cible != null)
            {
                cible.Selected = true;
                _grille.CurrentCell = cible.Cells[0];
                Remplir(cible.DataBoundItem as ArticleDto);
            }
        }

        private void Grille_SelectionChanged(object sender, EventArgs e)
        {
            if (_chargement || _grille.CurrentRow == null) return;
            var a = _grille.CurrentRow.DataBoundItem as ArticleDto;
            if (a != null) Remplir(a);
        }

        private void Remplir(ArticleDto a)
        {
            _nouveau = false;
            _lblFormTitre.Text = "Modifier l'article";
            _txtCode.Text = a.CodeArticle;
            _txtCode.ReadOnly = true;
            _txtDesignation.Text = a.Designation;
            _txtMarque.Text = a.Marque;
            _txtTva.Text = a.TauxTVA.ToString("0.####");
            _cboCategorie.SelectedValue = a.CodeCateg;
            _chkActif.Checked = a.Actif;
            _btnSupprimer.Enabled = true;

            AfficherDetails(a);
            if (_codeDetail != a.CodeArticle)   // ne recharge les onglets que si l'article a changé
            {
                _codeDetail = a.CodeArticle;
                _variantes.Charger(a.CodeArticle);
                _prix.Charger(a.CodeArticle, a.Designation);
            }
        }

        private void NouveauFormulaire()
        {
            _nouveau = true;
            _codeDetail = null;
            AfficherDetails(null);

            _lblFormTitre.Text = "Nouvel article";
            _txtCode.Clear();
            _txtCode.ReadOnly = false;
            _txtDesignation.Clear();
            _txtMarque.Clear();
            _txtTva.Text = (0.19m).ToString("0.####");
            if (_cboCategorie.Items.Count > 0) _cboCategorie.SelectedIndex = 0;
            _chkActif.Checked = true;
            _btnSupprimer.Enabled = false;
            _lblMessage.Text = "";
            _grille.ClearSelection();
            _txtCode.Focus();
        }

        private void Enregistrer()
        {
            decimal tva;
            if (!decimal.TryParse(_txtTva.Text.Trim().Replace(',', '.'),
                    NumberStyles.Number, CultureInfo.InvariantCulture, out tva))
            {
                Afficher(Resultat.Erreur("TVA invalide : saisissez une fraction (ex : 0,19)."));
                return;
            }

            var dto = new ArticleDto
            {
                CodeArticle = _txtCode.Text.Trim(),
                Designation = _txtDesignation.Text.Trim(),
                Marque = _txtMarque.Text.Trim(),
                TauxTVA = tva,
                CodeCateg = _cboCategorie.SelectedValue as string,
                Actif = _chkActif.Checked
            };

            try
            {
                var resultat = _nouveau ? _ctrl.Ajouter(dto) : _ctrl.Modifier(dto);
                Afficher(resultat);
                if (resultat.Succes) ChargerArticles(dto.CodeArticle);
            }
            catch (Exception ex)
            {
                Afficher(Resultat.Erreur("Erreur : " + ex.Message));
            }
        }

        private void Supprimer()
        {
            if (_nouveau || string.IsNullOrWhiteSpace(_txtCode.Text)) return;

            var reponse = MessageBox.Show(
                "Supprimer l'article " + _txtCode.Text + " ?",
                Theme.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (reponse != DialogResult.Yes) return;

            try
            {
                var resultat = _ctrl.Supprimer(_txtCode.Text.Trim());
                ChargerArticles(null);
                NouveauFormulaire();
                Afficher(resultat);
            }
            catch (Exception ex)
            {
                Afficher(Resultat.Erreur("Erreur : " + ex.Message));
            }
        }

        private void Afficher(Resultat r)
        {
            _lblMessage.ForeColor = r.Succes ? Theme.Success : Theme.Danger;
            _lblMessage.Text = r.Message;
        }
    }
}
