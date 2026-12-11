using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Fenêtre principale : menu latéral (selon le rôle) + zone de contenu.</summary>
    public class MainForm : Form
    {
        private readonly Panel _contenu = new Panel();
        private readonly Label _lblTitre = new Label();
        private readonly FlowLayoutPanel _menu = new FlowLayoutPanel();
        private readonly List<NavButton> _boutons = new List<NavButton>();

        public MainForm()
        {
            Text = Theme.AppName;
            Font = Theme.Base;
            BackColor = Theme.Background;
            ClientSize = new Size(1280, 760);
            MinimumSize = new Size(1100, 700);
            StartPosition = FormStartPosition.CenterScreen;

            ConstruireInterface();

            // ----- Menu : chaque entrée indique le rôle minimum nécessaire -----
            AjouterMenu("Tableau de bord", Roles.Gestionnaire, () => new DashboardView());
            AjouterMenu("Ventes", Roles.Vendeur, () => new VentesView());
            AjouterMenu("Historique des ventes", Roles.Vendeur, () => new HistoriqueVentesView());
            AjouterMenu("Retours", Roles.Vendeur, () => new RetoursView());
            AjouterMenu("Clients", Roles.Vendeur, () => GestionViews.Clients());
            AjouterMenu("Articles", Roles.Gestionnaire, () => new ArticlesView());
            AjouterMenu("Catégories", Roles.Gestionnaire, () => GestionViews.Categories());
            AjouterMenu("Stock", Roles.Vendeur, () => new StockView());
            AjouterMenu("Approvisionnements", Roles.Gestionnaire, () => new ApprovisionnementsView());
            AjouterMenu("Fournisseurs", Roles.Gestionnaire, () => GestionViews.Fournisseurs());
            AjouterMenu("Inventaires", Roles.Gestionnaire, () => new InventairesView());
            AjouterMenu("Utilisateurs", Roles.Admin, () => GestionViews.Utilisateurs());

            if (_boutons.Count > 0) Activer(_boutons[0]);
        }

        private void ConstruireInterface()
        {
            // ===== zone principale (droite) =====
            var principale = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };

            _contenu.Dock = DockStyle.Fill;
            _contenu.Padding = new Padding(24);
            _contenu.BackColor = Theme.Background;

            var entete = new Panel { Dock = DockStyle.Top, Height = 72, BackColor = Color.White };
            entete.Paint += (s, e) =>
            {
                using (var stylo = new Pen(Theme.Border))
                    e.Graphics.DrawLine(stylo, 0, entete.Height - 1, entete.Width, entete.Height - 1);
            };

            _lblTitre.Dock = DockStyle.Left;
            _lblTitre.Width = 600;
            _lblTitre.Font = Theme.Title;
            _lblTitre.ForeColor = Theme.Text;
            _lblTitre.TextAlign = ContentAlignment.MiddleLeft;
            _lblTitre.Padding = new Padding(24, 0, 0, 0);

            var lblDate = new Label
            {
                Dock = DockStyle.Right,
                Width = 300,
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 24, 0),
                Text = DateTime.Now.ToString("dddd d MMMM yyyy")
            };

            entete.Controls.Add(lblDate);
            entete.Controls.Add(_lblTitre);

            principale.Controls.Add(_contenu);
            principale.Controls.Add(entete);

            // ===== menu latéral (gauche) =====
            var lateral = new Panel { Dock = DockStyle.Left, Width = 230, BackColor = Theme.Sidebar };

            var marque = new Label
            {
                Dock = DockStyle.Top,
                Height = 84,
                Text = Theme.AppName.ToUpper(),
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 15F),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(26, 0, 0, 0)
            };

            _menu.Dock = DockStyle.Fill;
            _menu.FlowDirection = FlowDirection.TopDown;
            _menu.WrapContents = false;
            _menu.BackColor = Theme.Sidebar;
            _menu.Padding = new Padding(0);

            var utilisateur = new Panel { Dock = DockStyle.Bottom, Height = 90, BackColor = Theme.SidebarDark };
            var lblNom = new Label
            {
                AutoSize = true,
                Font = Theme.Bold,
                ForeColor = Color.White,
                Location = new Point(26, 16),
                Text = Session.Utilisateur != null ? Session.Utilisateur.Login : ""
            };
            var lblRole = new Label
            {
                AutoSize = true,
                Font = Theme.Small,
                ForeColor = Theme.SidebarText,
                Location = new Point(26, 40),
                Text = Session.Utilisateur != null ? Session.Utilisateur.Role : ""
            };
            var lblDeconnexion = new Label
            {
                AutoSize = true,
                Font = Theme.Small,
                ForeColor = ColorTranslator.FromHtml("#E58FA8"),
                Cursor = Cursors.Hand,
                Location = new Point(26, 62),
                Text = "Se déconnecter"
            };
            lblDeconnexion.Click += (s, e) =>
            {
                Session.Utilisateur = null;
                Application.Restart();
            };
            utilisateur.Controls.Add(lblNom);
            utilisateur.Controls.Add(lblRole);
            utilisateur.Controls.Add(lblDeconnexion);

            lateral.Controls.Add(_menu);
            lateral.Controls.Add(marque);
            lateral.Controls.Add(utilisateur);

            // La zone "Fill" doit être ajoutée avant les zones collées aux bords
            Controls.Add(principale);
            Controls.Add(lateral);
        }

        private void AjouterMenu(string texte, string roleMinimum, Func<Control> fabrique)
        {
            if (!Session.AuMoins(roleMinimum)) return;   // l'entrée n'existe pas pour ce rôle

            var bouton = new NavButton { Text = texte, Tag = fabrique, Height = 40 };
            bouton.Click += (s, e) => Activer((NavButton)s);
            _boutons.Add(bouton);
            _menu.Controls.Add(bouton);
        }

        private void Activer(NavButton bouton)
        {
            foreach (var b in _boutons) b.Active = (b == bouton);
            _lblTitre.Text = bouton.Text;

            var anciens = _contenu.Controls.Cast<Control>().ToList();
            _contenu.Controls.Clear();
            foreach (var c in anciens) c.Dispose();

            var fabrique = (Func<Control>)bouton.Tag;
            var vue = fabrique();
            vue.Dock = DockStyle.Fill;
            _contenu.Controls.Add(vue);
        }
    }
}
