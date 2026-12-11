using System;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Fenêtre d'ajout / modification d'une variante (taille + couleur).</summary>
    public class VarianteDialog : Form
    {
        private readonly string _codeArticle;
        private readonly bool _edition;
        private readonly Func<VarianteDto, Resultat> _sauvegarder;
        private bool _skuManuel;

        private readonly TextBox _txtSku = Theme.Input();
        private readonly TextBox _txtTaille = Theme.Input();
        private readonly TextBox _txtCouleur = Theme.Input();
        private readonly TextBox _txtBarre = Theme.Input();
        private readonly NumericUpDown _nudSeuil = new NumericUpDown();
        private readonly NumericUpDown _nudStock = new NumericUpDown();
        private readonly CheckBox _chkActif = new CheckBox();
        private readonly Label _lblErreur = new Label();

        public string MessageSucces { get; private set; }

        public VarianteDialog(string codeArticle, VarianteDto existant, Func<VarianteDto, Resultat> sauvegarder)
        {
            _codeArticle = (codeArticle ?? "").Trim().ToUpperInvariant();
            _edition = existant != null;
            _sauvegarder = sauvegarder;

            Text = _edition ? "Modifier la variante" : "Nouvelle variante";
            ClientSize = new Size(420, 600);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = Theme.Base;

            foreach (var t in new[] { _txtSku, _txtTaille, _txtCouleur, _txtBarre }) t.Width = 364;
            foreach (var n in new[] { _nudSeuil, _nudStock })
            {
                n.Minimum = 0;
                n.Maximum = 1000000;
                n.Width = 364;
                n.Font = Theme.Base;
                n.BorderStyle = BorderStyle.FixedSingle;
                n.Margin = new Padding(0);
            }

            var flux = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(28, 22, 28, 0)
            };

            flux.Controls.Add(new Label
            {
                Text = _edition ? "Modifier la variante" : "Nouvelle variante",
                Font = Theme.Heading,
                ForeColor = Theme.Text,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 4)
            });

            Ajouter(flux, "Taille", _txtTaille);
            Ajouter(flux, "Couleur", _txtCouleur);
            Ajouter(flux, "SKU (identifiant unique de la variante)", _txtSku);
            Ajouter(flux, "Code-barres (facultatif)", _txtBarre);
            Ajouter(flux, "Seuil d'alerte de stock", _nudSeuil);

            if (_edition)
            {
                flux.Controls.Add(new Label
                {
                    Text = "Stock actuel : " + existant.Stock + " pièce(s)\nLe stock ne se modifie pas ici : il change avec les ventes, les approvisionnements, les retours et les inventaires.",
                    Font = Theme.Small,
                    ForeColor = Theme.Muted,
                    AutoSize = false,
                    Size = new Size(364, 56),
                    Margin = new Padding(0, 14, 0, 0)
                });
            }
            else
            {
                Ajouter(flux, "Stock initial (enregistré comme une entrée de stock)", _nudStock);
            }

            _chkActif.Text = "Variante active";
            _chkActif.Checked = true;
            _chkActif.AutoSize = true;
            _chkActif.ForeColor = Theme.Text;
            _chkActif.Margin = new Padding(0, 16, 0, 0);
            flux.Controls.Add(_chkActif);

            _lblErreur.AutoSize = false;
            _lblErreur.Size = new Size(364, 40);
            _lblErreur.ForeColor = Theme.Danger;
            _lblErreur.Font = Theme.Small;
            _lblErreur.Margin = new Padding(0, 10, 0, 0);
            flux.Controls.Add(_lblErreur);

            // ----- boutons du bas -----
            var btnEnregistrer = Theme.PrimaryButton("Enregistrer");
            btnEnregistrer.Width = 140;
            btnEnregistrer.Margin = new Padding(8, 0, 0, 0);
            btnEnregistrer.Click += Enregistrer;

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
            bas.Controls.Add(btnEnregistrer);
            bas.Controls.Add(btnAnnuler);

            Controls.Add(flux);
            Controls.Add(bas);
            AcceptButton = btnEnregistrer;
            CancelButton = btnAnnuler;

            // ----- valeurs de départ -----
            if (_edition)
            {
                _txtSku.Text = existant.Sku;
                _txtSku.ReadOnly = true;
                _txtTaille.Text = existant.Taille;
                _txtCouleur.Text = existant.Couleur;
                _txtBarre.Text = existant.CodeBarre;
                _nudSeuil.Value = Math.Min(existant.Seuil, (int)_nudSeuil.Maximum);
                _chkActif.Checked = existant.Actif;
            }
            else
            {
                _nudSeuil.Value = 3;
                _txtSku.ReadOnly = true;
                _txtSku.KeyPress += (s, e) =>
                {
                    _skuManuel = true;
                    _txtSku.ReadOnly = false;
                };
                _txtTaille.TextChanged += (s, e) => ProposerSku();
                _txtCouleur.TextChanged += (s, e) => ProposerSku();
            }
        }

        private static void Ajouter(FlowLayoutPanel flux, string libelle, Control champ)
        {
            flux.Controls.Add(Theme.FieldLabel(libelle));
            flux.Controls.Add(champ);
        }

        // Propose un SKU du type CODEARTICLE-COULEUR-TAILLE tant que l'utilisateur ne l'a pas saisi lui-même
        private void ProposerSku()
        {
            if (_skuManuel) return;
            string couleur = Simplifier(_txtCouleur.Text);
            string taille = Simplifier(_txtTaille.Text);
            if (couleur.Length == 0 && taille.Length == 0) { _txtSku.Text = ""; return; }

            if (couleur.Length > 3) couleur = couleur.Substring(0, 3);
            _txtSku.Text = (_codeArticle + "-" + couleur + "-" + taille).ToUpperInvariant();
        }

        private static string Simplifier(string texte)
        {
            string decompose = (texte ?? "").Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char c in decompose)
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        private void Enregistrer(object sender, EventArgs e)
        {
            _lblErreur.Text = "";

            var dto = new VarianteDto
            {
                Sku = _txtSku.Text.Trim(),
                CodeArticle = _codeArticle,
                Taille = _txtTaille.Text.Trim(),
                Couleur = _txtCouleur.Text.Trim(),
                CodeBarre = _txtBarre.Text.Trim(),
                Seuil = (int)_nudSeuil.Value,
                StockInitial = _edition ? 0 : (int)_nudStock.Value,
                Actif = _chkActif.Checked
            };

            Resultat resultat;
            try
            {
                resultat = _sauvegarder(dto);
            }
            catch (Exception ex)
            {
                resultat = Resultat.Erreur("Erreur : " + ex.Message);
            }

            if (!resultat.Succes)
            {
                _lblErreur.Text = resultat.Message;
                return;
            }

            MessageSucces = resultat.Message;
            DialogResult = DialogResult.OK;
        }
    }
}
