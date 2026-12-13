using System;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>
    /// Crée une nouvelle référence pendant une commande : l'article (s'il est nouveau, avec ses prix)
    /// et la variante (taille + couleur) avec un stock de 0. Le stock n'augmentera qu'à la réception.
    /// </summary>
    public class ReferenceDialog : Form
    {
        private readonly ApprovisionnementController _ctrl = new ApprovisionnementController();

        private readonly ComboBox _cboArticle = Theme.Combo();
        private readonly FlowLayoutPanel _blocNouveau = new FlowLayoutPanel();
        private readonly TextBox _txtCode = Theme.Input();
        private readonly TextBox _txtDesignation = Theme.Input();
        private readonly TextBox _txtMarque = Theme.Input();
        private readonly ComboBox _cboCategorie = Theme.Combo();
        private readonly TextBox _txtTva = Theme.Input();
        private readonly TextBox _txtPrixVente = Theme.Input();
        private readonly TextBox _txtPrixAchat = Theme.Input();
        private readonly TextBox _txtTaille = Theme.Input();
        private readonly TextBox _txtCouleur = Theme.Input();
        private readonly TextBox _txtSku = Theme.Input();
        private readonly TextBox _txtBarre = Theme.Input();
        private readonly Label _lblErreur = new Label();
        private bool _skuManuel;

        public string SkuCree { get; private set; }

        public ReferenceDialog(string skuSuggere)
        {
            Text = "Nouvelle référence";
            ClientSize = new Size(460, 720);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = Theme.Base;

            foreach (var t in new[] { _txtCode, _txtDesignation, _txtMarque, _txtTva, _txtPrixVente, _txtPrixAchat, _txtTaille, _txtCouleur, _txtSku, _txtBarre })
                t.Width = 364;
            _cboArticle.Width = 364;
            _cboCategorie.Width = 364;
            _cboArticle.DisplayMember = "Libelle";
            _cboArticle.ValueMember = "Code";
            _cboCategorie.DisplayMember = "DesignationCateg";
            _cboCategorie.ValueMember = "CodeCateg";
            _txtTva.Text = (0.19m).ToString("0.####");

            var flux = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(28, 18, 28, 0)
            };

            flux.Controls.Add(new Label
            {
                Text = "Nouvelle référence",
                Font = Theme.Heading,
                ForeColor = Theme.Text,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 2)
            });
            flux.Controls.Add(new Label
            {
                Text = "Crée l'article (s'il est nouveau) et la variante avec un stock de 0. "
                     + "Le stock n'augmentera qu'à la réception de la commande.",
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                AutoSize = false,
                Size = new Size(364, 44),
                Margin = new Padding(0, 0, 0, 0)
            });

            flux.Controls.Add(Theme.FieldLabel("Article"));
            flux.Controls.Add(_cboArticle);

            // ----- bloc affiché seulement pour un nouvel article -----
            _blocNouveau.FlowDirection = FlowDirection.TopDown;
            _blocNouveau.WrapContents = false;
            _blocNouveau.AutoSize = true;
            _blocNouveau.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            _blocNouveau.Margin = new Padding(0);
            Champ(_blocNouveau, "Code du nouvel article", _txtCode);
            Champ(_blocNouveau, "Désignation", _txtDesignation);
            Champ(_blocNouveau, "Marque (facultatif)", _txtMarque);
            Champ(_blocNouveau, "Catégorie", _cboCategorie);
            Champ(_blocNouveau, "TVA (fraction, ex : 0,19)", _txtTva);
            Champ(_blocNouveau, "Prix de vente TTC (" + Theme.Devise + ")", _txtPrixVente);
            Champ(_blocNouveau, "Prix d'achat (" + Theme.Devise + ")", _txtPrixAchat);
            flux.Controls.Add(_blocNouveau);

            // ----- la variante -----
            Champ(flux, "Taille", _txtTaille);
            Champ(flux, "Couleur", _txtCouleur);
            Champ(flux, "SKU (identifiant unique)", _txtSku);
            Champ(flux, "Code-barres (facultatif)", _txtBarre);

            _lblErreur.AutoSize = false;
            _lblErreur.Size = new Size(364, 44);
            _lblErreur.ForeColor = Theme.Danger;
            _lblErreur.Font = Theme.Small;
            _lblErreur.Margin = new Padding(0, 8, 0, 0);
            flux.Controls.Add(_lblErreur);

            var btnCreer = Theme.PrimaryButton("Créer la référence");
            btnCreer.Width = 180;
            btnCreer.Margin = new Padding(8, 0, 0, 0);
            btnCreer.Click += Creer;

            var btnAnnuler = Theme.SecondaryButton("Annuler");
            btnAnnuler.Width = 110;
            btnAnnuler.Margin = new Padding(0);
            btnAnnuler.DialogResult = DialogResult.Cancel;

            var bas = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 74,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(28, 16, 28, 0)
            };
            bas.Controls.Add(btnCreer);
            bas.Controls.Add(btnAnnuler);

            Controls.Add(flux);
            Controls.Add(bas);
            CancelButton = btnAnnuler;

            // ----- comportement -----
            _cboArticle.SelectedIndexChanged += (s, e) =>
            {
                _blocNouveau.Visible = EstNouvelArticle();
                ProposerSku();
            };
            _txtCode.TextChanged += (s, e) => ProposerSku();
            _txtTaille.TextChanged += (s, e) => ProposerSku();
            _txtCouleur.TextChanged += (s, e) => ProposerSku();
            _txtSku.KeyPress += (s, e) => _skuManuel = true;
            _txtSku.KeyPress += (s, e) => _txtSku.ReadOnly = false;
            _txtSku.ReadOnly = true;

            Load += (s, e) =>
            {
                var articles = _ctrl.GetArticlesChoix();
                articles.Insert(0, new ArticleChoixDto { Code = "", Libelle = "➕ Nouvel article" });
                _cboArticle.DataSource = articles;

                _cboCategorie.DataSource = new ArticleController().GetCategories();

                _blocNouveau.Visible = EstNouvelArticle();
                if (!string.IsNullOrWhiteSpace(skuSuggere))
                {
                    _txtSku.Text = skuSuggere.Trim().ToUpperInvariant();
                    _skuManuel = false;
                    _txtSku.ReadOnly = true;
                }
            };
        }

        private static void Champ(FlowLayoutPanel conteneur, string libelle, Control champ)
        {
            conteneur.Controls.Add(Theme.FieldLabel(libelle));
            conteneur.Controls.Add(champ);
        }

        private bool EstNouvelArticle()
        {
            var a = _cboArticle.SelectedItem as ArticleChoixDto;
            return a == null || a.Code == "";
        }

        private string CodeArticle()
        {
            if (EstNouvelArticle()) return _txtCode.Text.Trim().ToUpperInvariant();
            return ((ArticleChoixDto)_cboArticle.SelectedItem).Code;
        }

        private void ProposerSku()
        {
            if (_skuManuel) return;
            string code = CodeArticle();
            string couleur = Simplifier(_txtCouleur.Text);
            string taille = Simplifier(_txtTaille.Text);
            if (code.Length == 0 || (couleur.Length == 0 && taille.Length == 0)) { _txtSku.Text = ""; return; }

            if (couleur.Length > 3) couleur = couleur.Substring(0, 3);
            _txtSku.Text = (code + "-" + couleur + "-" + taille).ToUpperInvariant();
        }

        private static string Simplifier(string texte)
        {
            string decompose = (texte ?? "").Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char c in decompose)
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        private static bool LireDecimal(string texte, out decimal valeur)
        {
            return decimal.TryParse((texte ?? "").Trim().Replace(',', '.'),
                NumberStyles.Number, CultureInfo.InvariantCulture, out valeur);
        }

        private void Creer(object sender, EventArgs e)
        {
            _lblErreur.Text = "";
            bool nouveau = EstNouvelArticle();
            decimal tva = 0m, vente = 0m, achat = 0m;

            if (nouveau)
            {
                if (!LireDecimal(_txtTva.Text, out tva)) { _lblErreur.Text = "TVA invalide (ex : 0,19)."; return; }
                if (!LireDecimal(_txtPrixVente.Text, out vente) || !LireDecimal(_txtPrixAchat.Text, out achat))
                {
                    _lblErreur.Text = "Saisissez le prix de vente et le prix d'achat (ex : 25,50).";
                    return;
                }
            }

            var dto = new ReferenceDto
            {
                NouvelArticle = nouveau,
                CodeArticle = CodeArticle(),
                Designation = _txtDesignation.Text,
                Marque = _txtMarque.Text,
                CodeCateg = _cboCategorie.SelectedValue as string,
                TauxTVA = tva,
                PrixVente = vente,
                PrixAchat = achat,
                Sku = _txtSku.Text,
                Taille = _txtTaille.Text,
                Couleur = _txtCouleur.Text,
                CodeBarre = _txtBarre.Text
            };

            string sku;
            Resultat r;
            try
            {
                r = _ctrl.CreerReference(dto, out sku);
            }
            catch (Exception ex)
            {
                sku = null;
                r = Resultat.Erreur("Erreur : " + ex.Message);
            }

            if (!r.Succes) { _lblErreur.Text = r.Message; return; }

            SkuCree = sku;
            DialogResult = DialogResult.OK;
        }
    }
}
