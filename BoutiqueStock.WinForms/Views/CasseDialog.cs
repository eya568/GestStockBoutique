using System;
using System.Drawing;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Déclare des articles abîmés (hors retour client) : ils sortent du stock avec leur cause.</summary>
    public class CasseDialog : Form
    {
        private readonly StockController _ctrl = new StockController();
        private readonly NiveauStockDto _niveau;
        private readonly NumericUpDown _nudQte = new NumericUpDown();
        private readonly ComboBox _cboCause = Theme.Combo();
        private readonly TextBox _txtDetail = Theme.Input();
        private readonly Label _lblErreur = new Label();

        public string MessageSucces { get; private set; }

        public CasseDialog(NiveauStockDto niveau)
        {
            _niveau = niveau;

            Text = "Déclarer une casse";
            ClientSize = new Size(440, 500);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = Theme.Base;

            _nudQte.Minimum = 1;
            _nudQte.Maximum = Math.Max(1, niveau.Stock);
            _nudQte.Value = 1;
            _nudQte.Width = 384;
            _nudQte.Font = Theme.Base;
            _nudQte.BorderStyle = BorderStyle.FixedSingle;
            _nudQte.Margin = new Padding(0);

            _cboCause.Width = 384;
            _cboCause.Items.AddRange(StockController.CausesCasse);
            _cboCause.SelectedIndex = 0;
            _txtDetail.Width = 384;

            var flux = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(28, 22, 28, 0)
            };
            flux.Controls.Add(new Label
            {
                Text = "Déclarer une casse",
                Font = Theme.Heading,
                ForeColor = Theme.Text,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 6)
            });
            flux.Controls.Add(new Label
            {
                Text = niveau.Article + "  ·  " + niveau.Taille + " / " + niveau.Couleur + "\n"
                     + "SKU " + niveau.Sku + "  ·  stock actuel : " + niveau.Stock,
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                AutoSize = false,
                Size = new Size(384, 40)
            });

            flux.Controls.Add(Theme.FieldLabel("Quantité abîmée"));
            flux.Controls.Add(_nudQte);
            flux.Controls.Add(Theme.FieldLabel("Cause"));
            flux.Controls.Add(_cboCause);
            flux.Controls.Add(Theme.FieldLabel("Précision (facultatif)"));
            flux.Controls.Add(_txtDetail);

            flux.Controls.Add(new Label
            {
                Text = "Ces pièces sortent définitivement du stock. La cause est conservée dans les mouvements.",
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                AutoSize = false,
                Size = new Size(384, 40),
                Margin = new Padding(0, 14, 0, 0)
            });

            _lblErreur.AutoSize = false;
            _lblErreur.Size = new Size(384, 36);
            _lblErreur.ForeColor = Theme.Danger;
            _lblErreur.Font = Theme.Small;
            _lblErreur.Margin = new Padding(0, 4, 0, 0);
            flux.Controls.Add(_lblErreur);

            var btnEnregistrer = Theme.PrimaryButton("Enregistrer la casse");
            btnEnregistrer.Width = 180;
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
            CancelButton = btnAnnuler;
        }

        private void Enregistrer(object sender, EventArgs e)
        {
            _lblErreur.Text = "";
            if (_niveau.Stock <= 0)
            {
                _lblErreur.Text = "Il n'y a aucune pièce en stock pour cette variante.";
                return;
            }

            Resultat r;
            try
            {
                r = _ctrl.DeclarerCasse(_niveau.Sku, (int)_nudQte.Value, _cboCause.SelectedItem as string, _txtDetail.Text);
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
