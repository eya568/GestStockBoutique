using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Fenêtre pour définir ou changer le prix d'un article (insère une nouvelle ligne d'historique).</summary>
    public class PrixDialog : Form
    {
        private readonly Func<decimal, decimal, DateTime, Resultat> _sauvegarder;

        private readonly TextBox _txtVente = Theme.Input();
        private readonly TextBox _txtAchat = Theme.Input();
        private readonly DateTimePicker _dtpDate = new DateTimePicker();
        private readonly Label _lblErreur = new Label();

        public string MessageSucces { get; private set; }

        public PrixDialog(string designation, PrixDto actuel, Func<decimal, decimal, DateTime, Resultat> sauvegarder)
        {
            _sauvegarder = sauvegarder;
            string titre = actuel == null ? "Définir le prix" : "Changer le prix";

            Text = titre;
            ClientSize = new Size(420, 500);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = Theme.Base;

            _txtVente.Width = 364;
            _txtAchat.Width = 364;
            _dtpDate.Width = 364;
            _dtpDate.Font = Theme.Base;
            _dtpDate.Format = DateTimePickerFormat.Custom;
            _dtpDate.CustomFormat = "dd/MM/yyyy  HH:mm";
            _dtpDate.Margin = new Padding(0);
            _dtpDate.Value = DateTime.Now;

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
                Margin = new Padding(0, 0, 0, 2)
            });
            flux.Controls.Add(new Label
            {
                Text = designation,
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 6)
            });

            flux.Controls.Add(Theme.FieldLabel("Prix de vente (" + Theme.Devise + ")"));
            flux.Controls.Add(_txtVente);
            flux.Controls.Add(Theme.FieldLabel("Prix d'achat (" + Theme.Devise + ")"));
            flux.Controls.Add(_txtAchat);
            flux.Controls.Add(Theme.FieldLabel("Date d'effet (choisissez une date future pour planifier un changement)"));
            flux.Controls.Add(_dtpDate);

            flux.Controls.Add(new Label
            {
                Text = "L'ancien prix est conservé dans l'historique et les ventes déjà faites ne changent pas.",
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                AutoSize = false,
                Size = new Size(364, 40),
                Margin = new Padding(0, 16, 0, 0)
            });

            _lblErreur.AutoSize = false;
            _lblErreur.Size = new Size(364, 40);
            _lblErreur.ForeColor = Theme.Danger;
            _lblErreur.Font = Theme.Small;
            _lblErreur.Margin = new Padding(0, 6, 0, 0);
            flux.Controls.Add(_lblErreur);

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

            if (actuel != null)
            {
                _txtVente.Text = actuel.PrixVente.ToString("0.00");
                _txtAchat.Text = actuel.PrixAchat.ToString("0.00");
            }
        }

        private static bool LireDecimal(string texte, out decimal valeur)
        {
            return decimal.TryParse((texte ?? "").Trim().Replace(',', '.'),
                NumberStyles.Number, CultureInfo.InvariantCulture, out valeur);
        }

        private void Enregistrer(object sender, EventArgs e)
        {
            _lblErreur.Text = "";

            decimal vente, achat;
            if (!LireDecimal(_txtVente.Text, out vente) || !LireDecimal(_txtAchat.Text, out achat))
            {
                _lblErreur.Text = "Saisissez des prix valides (ex : 25,50).";
                return;
            }

            Resultat resultat;
            try
            {
                resultat = _sauvegarder(vente, achat, _dtpDate.Value);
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
