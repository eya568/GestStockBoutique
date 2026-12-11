using System;
using System.Drawing;
using System.Windows.Forms;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Demande un motif avant une action définitive (ex : annulation d'une vente).</summary>
    public class MotifDialog : Form
    {
        private readonly TextBox _txtMotif = Theme.Input();
        private readonly Label _lblErreur = new Label();

        public string Motif { get; private set; }

        public MotifDialog(string titre, string explication)
        {
            Text = titre;
            ClientSize = new Size(440, 380);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = Theme.Base;

            _txtMotif.Multiline = true;
            _txtMotif.Size = new Size(384, 90);

            var flux = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(28, 22, 28, 0)
            };
            flux.Controls.Add(new Label
            {
                Text = titre,
                Font = Theme.Heading,
                ForeColor = Theme.Text,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 6)
            });
            flux.Controls.Add(new Label
            {
                Text = explication,
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                AutoSize = false,
                Size = new Size(384, 58)
            });
            flux.Controls.Add(Theme.FieldLabel("Motif"));
            flux.Controls.Add(_txtMotif);

            _lblErreur.AutoSize = false;
            _lblErreur.Size = new Size(384, 30);
            _lblErreur.ForeColor = Theme.Danger;
            _lblErreur.Font = Theme.Small;
            _lblErreur.Margin = new Padding(0, 6, 0, 0);
            flux.Controls.Add(_lblErreur);

            var btnConfirmer = Theme.PrimaryButton("Confirmer");
            btnConfirmer.Width = 140;
            btnConfirmer.Margin = new Padding(8, 0, 0, 0);
            btnConfirmer.Click += Confirmer;

            var btnRetour = Theme.SecondaryButton("Retour");
            btnRetour.Width = 110;
            btnRetour.Margin = new Padding(0);
            btnRetour.DialogResult = DialogResult.Cancel;

            var bas = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 74,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(28, 16, 28, 0)
            };
            bas.Controls.Add(btnConfirmer);
            bas.Controls.Add(btnRetour);

            Controls.Add(flux);
            Controls.Add(bas);
            CancelButton = btnRetour;
        }

        private void Confirmer(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtMotif.Text))
            {
                _lblErreur.Text = "Le motif est obligatoire.";
                return;
            }
            Motif = _txtMotif.Text.Trim();
            DialogResult = DialogResult.OK;
        }
    }
}
