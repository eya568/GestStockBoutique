using System;
using System.Drawing;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    public class LoginForm : Form
    {
        private readonly AuthController _auth = new AuthController();
        private readonly TextBox _txtLogin = Theme.Input();
        private readonly TextBox _txtMotDePasse = Theme.Input();
        private readonly Label _lblErreur = new Label();

        public LoginForm()
        {
            Text = Theme.AppName;
            ClientSize = new Size(820, 480);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Color.White;
            Font = Theme.Base;

            // ----- partie gauche : identité visuelle -----
            var gauche = new Panel { Dock = DockStyle.Left, Width = 340, BackColor = Theme.Sidebar };
            var marque = new Label
            {
                Text = Theme.AppName.ToUpper(),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 22F),
                AutoSize = true,
                Location = new Point(38, 170)
            };
            var barre = new Panel { BackColor = Theme.Accent, Size = new Size(48, 4), Location = new Point(44, 222) };
            var slogan = new Label
            {
                Text = "Gestion de stock et de ventes" + Environment.NewLine + "Prêt-à-porter",
                ForeColor = Theme.SidebarText,
                Font = Theme.Base,
                AutoSize = true,
                Location = new Point(42, 240)
            };
            gauche.Controls.Add(marque);
            gauche.Controls.Add(barre);
            gauche.Controls.Add(slogan);

            // ----- partie droite : formulaire -----
            var droite = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            var titre = new Label
            {
                Text = "Connexion",
                Font = Theme.Title,
                ForeColor = Theme.Text,
                AutoSize = true,
                Location = new Point(66, 90)
            };
            var sousTitre = new Label
            {
                Text = "Entrez vos identifiants pour accéder à l'application.",
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                AutoSize = true,
                Location = new Point(70, 136)
            };

            var l1 = Theme.FieldLabel("Identifiant");
            l1.Location = new Point(70, 178);
            _txtLogin.Location = new Point(70, 202);
            _txtLogin.Width = 340;

            var l2 = Theme.FieldLabel("Mot de passe");
            l2.Location = new Point(70, 256);
            _txtMotDePasse.Location = new Point(70, 280);
            _txtMotDePasse.Width = 340;
            _txtMotDePasse.UseSystemPasswordChar = true;

            _lblErreur.ForeColor = Theme.Danger;
            _lblErreur.Font = Theme.Small;
            _lblErreur.AutoSize = false;
            _lblErreur.Size = new Size(340, 22);
            _lblErreur.Location = new Point(70, 326);

            var btn = Theme.PrimaryButton("Se connecter");
            btn.Size = new Size(340, 44);
            btn.Location = new Point(70, 360);
            btn.Click += Connecter;
            AcceptButton = btn;

            droite.Controls.Add(titre);
            droite.Controls.Add(sousTitre);
            droite.Controls.Add(l1);
            droite.Controls.Add(_txtLogin);
            droite.Controls.Add(l2);
            droite.Controls.Add(_txtMotDePasse);
            droite.Controls.Add(_lblErreur);
            droite.Controls.Add(btn);

            Controls.Add(droite);
            Controls.Add(gauche);
        }

        private void Connecter(object sender, EventArgs e)
        {
            _lblErreur.Text = "";

            if (string.IsNullOrWhiteSpace(_txtLogin.Text) || _txtMotDePasse.Text.Length == 0)
            {
                _lblErreur.Text = "Saisissez votre identifiant et votre mot de passe.";
                return;
            }

            try
            {
                var utilisateur = _auth.Connecter(_txtLogin.Text.Trim(), _txtMotDePasse.Text);
                if (utilisateur == null)
                {
                    _lblErreur.Text = "Identifiant ou mot de passe incorrect.";
                    _txtMotDePasse.Clear();
                    _txtMotDePasse.Focus();
                    return;
                }

                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                _lblErreur.Text = "Connexion à la base de données impossible.";
                MessageBox.Show(ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
