using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Création d'un inventaire : commentaire + périmètre (tout le stock ou une catégorie).</summary>
    public class InventaireDialog : Form
    {
        private readonly InventaireController _ctrl = new InventaireController();
        private readonly TextBox _txtCommentaire = Theme.Input();
        private readonly ComboBox _cboPerimetre = Theme.Combo();
        private readonly Label _lblErreur = new Label();

        public string MessageSucces { get; private set; }

        public InventaireDialog()
        {
            Text = "Nouvel inventaire";
            ClientSize = new Size(420, 430);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = Theme.Base;

            _txtCommentaire.Width = 364;
            _cboPerimetre.Width = 364;
            _cboPerimetre.DisplayMember = "DesignationCateg";
            _cboPerimetre.ValueMember = "CodeCateg";

            var flux = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(28, 22, 28, 0)
            };
            flux.Controls.Add(new Label
            {
                Text = "Nouvel inventaire",
                Font = Theme.Heading,
                ForeColor = Theme.Text,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 4)
            });
            flux.Controls.Add(Theme.FieldLabel("Commentaire (facultatif)"));
            flux.Controls.Add(_txtCommentaire);
            flux.Controls.Add(Theme.FieldLabel("Périmètre à compter"));
            flux.Controls.Add(_cboPerimetre);
            flux.Controls.Add(new Label
            {
                Text = "Le stock théorique de chaque variante est figé à la création. "
                     + "Comptez ensuite physiquement chaque variante, puis validez : "
                     + "les écarts deviennent des mouvements d'ajustement.",
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                AutoSize = false,
                Size = new Size(364, 80),
                Margin = new Padding(0, 18, 0, 0)
            });

            _lblErreur.AutoSize = false;
            _lblErreur.Size = new Size(364, 40);
            _lblErreur.ForeColor = Theme.Danger;
            _lblErreur.Font = Theme.Small;
            _lblErreur.Margin = new Padding(0, 6, 0, 0);
            flux.Controls.Add(_lblErreur);

            var btnCreer = Theme.PrimaryButton("Créer l'inventaire");
            btnCreer.Width = 170;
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
            AcceptButton = btnCreer;
            CancelButton = btnAnnuler;

            Load += (s, e) =>
            {
                var categories = new ArticleController().GetCategories();
                categories.Insert(0, new CategorieDto { CodeCateg = "", DesignationCateg = "Tout le stock" });
                _cboPerimetre.DataSource = categories;
            };
        }

        private void Creer(object sender, EventArgs e)
        {
            _lblErreur.Text = "";
            string categorie = _cboPerimetre.SelectedValue as string;

            Resultat r;
            try
            {
                r = _ctrl.Creer(_txtCommentaire.Text, categorie);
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
