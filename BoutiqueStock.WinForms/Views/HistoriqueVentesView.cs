using System;
using System.Drawing;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Liste des ventes avec filtres + détail des lignes de la vente sélectionnée.</summary>
    public class HistoriqueVentesPanel : UserControl
    {
        private readonly HistoriqueVenteController _ctrl = new HistoriqueVenteController();
        private readonly DateTimePicker _dtpDu = new DateTimePicker();
        private readonly DateTimePicker _dtpAu = new DateTimePicker();
        private readonly TextBox _txtRecherche = Theme.Input();
        private readonly Label _lblCompteur = new Label();
        private readonly Label _lblDetail = new Label();
        private readonly DataGridView _grille = new DataGridView();
        private readonly DataGridView _grilleLignes = new DataGridView();
        private bool _chargement;

        /// <summary>Double-clic sur une vente.</summary>
        public event EventHandler VenteChoisie;

        /// <summary>La sélection a changé (ou la liste a été rechargée).</summary>
        public event EventHandler SelectionModifiee;

        public HistoriqueVentesPanel()
        {
            BackColor = Color.White;

            // ----- filtres -----
            var lblDu = new Label { Text = "Du", Font = Theme.Small, ForeColor = Theme.Muted, AutoSize = true, Location = new Point(0, 14) };
            _dtpDu.Format = DateTimePickerFormat.Short;
            _dtpDu.ShowCheckBox = true;
            _dtpDu.Value = DateTime.Today.AddDays(-30);
            _dtpDu.Checked = true;
            _dtpDu.Font = Theme.Base;
            _dtpDu.Width = 140;
            _dtpDu.Location = new Point(28, 8);

            var lblAu = new Label { Text = "au", Font = Theme.Small, ForeColor = Theme.Muted, AutoSize = true, Location = new Point(184, 14) };
            _dtpAu.Format = DateTimePickerFormat.Short;
            _dtpAu.ShowCheckBox = true;
            _dtpAu.Value = DateTime.Today;
            _dtpAu.Checked = false;
            _dtpAu.Font = Theme.Base;
            _dtpAu.Width = 140;
            _dtpAu.Location = new Point(206, 8);

            _txtRecherche.Location = new Point(372, 8);
            _txtRecherche.Width = 280;
            Theme.Placeholder(_txtRecherche, "N° de vente, client ou vendeur");

            _lblCompteur.Dock = DockStyle.Right;
            _lblCompteur.Width = 150;
            _lblCompteur.TextAlign = ContentAlignment.MiddleRight;
            _lblCompteur.Font = Theme.Small;
            _lblCompteur.ForeColor = Theme.Muted;

            var barre = new Panel { Dock = DockStyle.Top, Height = 52 };
            barre.Controls.Add(lblDu);
            barre.Controls.Add(_dtpDu);
            barre.Controls.Add(lblAu);
            barre.Controls.Add(_dtpAu);
            barre.Controls.Add(_txtRecherche);
            barre.Controls.Add(_lblCompteur);

            _dtpDu.ValueChanged += (s, e) => Recharger();
            _dtpAu.ValueChanged += (s, e) => Recharger();
            _txtRecherche.TextChanged += (s, e) => Recharger();

            // ----- liste des ventes -----
            Theme.StyleGrid(_grille);
            _grille.Dock = DockStyle.Fill;
            _grille.SelectionChanged += (s, e) =>
            {
                ChargerLignes();
                if (!_chargement && SelectionModifiee != null) SelectionModifiee(this, EventArgs.Empty);
            };
            _grille.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && VenteChoisie != null) VenteChoisie(this, EventArgs.Empty);
            };
            _grille.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                var v = _grille.Rows[e.RowIndex].DataBoundItem as VenteListeDto;
                if (v != null && v.Statut != "Validee") e.CellStyle.ForeColor = Theme.Muted;
            };

            // ----- détail -----
            _lblDetail.Dock = DockStyle.Top;
            _lblDetail.Height = 30;
            _lblDetail.Font = Theme.Bold;
            _lblDetail.ForeColor = Theme.Text;
            _lblDetail.TextAlign = ContentAlignment.MiddleLeft;

            Theme.StyleGrid(_grilleLignes);
            _grilleLignes.Dock = DockStyle.Fill;

            var zoneDetail = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0) };
            zoneDetail.Controls.Add(_grilleLignes);
            zoneDetail.Controls.Add(_lblDetail);

            var racine = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White };
            racine.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            racine.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
            racine.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
            racine.Controls.Add(_grille, 0, 0);
            racine.Controls.Add(zoneDetail, 0, 1);

            Controls.Add(racine);
            Controls.Add(barre);

            Load += (s, e) => Recharger();
        }

        private VenteListeDto Selection()
        {
            return _grille.CurrentRow == null ? null : _grille.CurrentRow.DataBoundItem as VenteListeDto;
        }

        public VenteListeDto VenteSelectionnee
        {
            get { return Selection(); }
        }

        public int? NumeroSelectionne
        {
            get
            {
                var v = Selection();
                return v == null ? (int?)null : v.NumeroVente;
            }
        }

        public void Recharger()
        {
            try
            {
                _chargement = true;
                DateTime? du = _dtpDu.Checked ? (DateTime?)_dtpDu.Value : null;
                DateTime? au = _dtpAu.Checked ? (DateTime?)_dtpAu.Value : null;

                var liste = _ctrl.GetVentes(du, au, _txtRecherche.Text, 300);
                _grille.DataSource = liste;
                Theme.FormatColumn(_grille, "Date", "dd/MM/yyyy HH:mm");
                Theme.FormatColumn(_grille, "Total", "N2");
                _lblCompteur.Text = liste.Count + (liste.Count > 1 ? " ventes" : " vente");
                _chargement = false;
                ChargerLignes();
                if (SelectionModifiee != null) SelectionModifiee(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                _chargement = false;
                MessageBox.Show("Impossible de charger les ventes :\n" + ex.Message, Theme.AppName,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ChargerLignes()
        {
            if (_chargement) return;
            var v = Selection();
            if (v == null)
            {
                _grilleLignes.DataSource = null;
                _lblDetail.Text = "Lignes de la vente (sélectionnez une vente)";
                return;
            }

            _lblDetail.Text = "Vente n°" + v.NumeroVente + "  ·  vendeur : " + v.Vendeur + "  ·  " + v.Client;
            _grilleLignes.DataSource = _ctrl.GetLignes(v.NumeroVente);
            Theme.FormatColumn(_grilleLignes, "PrixUnitaire", "N2");
            Theme.FormatColumn(_grilleLignes, "Remise", "N2");
            Theme.FormatColumn(_grilleLignes, "Total", "N2");
        }
    }

    // =========================================================================
    /// <summary>Entrée de menu : consulter l'historique et réimprimer un ticket.</summary>
    public class HistoriqueVentesView : UserControl
    {
        private readonly HistoriqueVenteController _ctrl = new HistoriqueVenteController();
        private readonly VenteAnnulationController _annulation = new VenteAnnulationController();
        private readonly HistoriqueVentesPanel _panel = new HistoriqueVentesPanel();
        private readonly Button _btnAnnuler = Theme.DangerButton("Annuler la vente");

        public HistoriqueVentesView()
        {
            BackColor = Theme.Background;
            var carte = new CardPanel { Dock = DockStyle.Fill };

            _panel.Dock = DockStyle.Fill;

            var btnTicket = Theme.SecondaryButton("Réimprimer le ticket");
            btnTicket.Size = new Size(200, 36);
            btnTicket.Location = new Point(0, 8);
            btnTicket.Click += (s, e) => Reimprimer();

            var aide = new Label
            {
                Text = "Le numéro de la vente (colonne N°) sert à faire un retour dans le menu Retours.",
                Font = Theme.Small,
                ForeColor = Theme.Muted,
                AutoSize = true,
                Location = new Point(216, 17)
            };

            _btnAnnuler.Size = new Size(170, 36);
            _btnAnnuler.Location = new Point(210, 8);
            _btnAnnuler.Visible = Session.AuMoins(Roles.Gestionnaire);
            _btnAnnuler.Enabled = false;
            _btnAnnuler.Click += (s, e) => AnnulerVente();
            aide.Location = new Point(398, 17);

            _panel.SelectionModifiee += (s, e) =>
            {
                var v = _panel.VenteSelectionnee;
                _btnAnnuler.Enabled = v != null && v.Statut == "Validee";
            };

            var bas = new Panel { Dock = DockStyle.Bottom, Height = 52 };
            bas.Controls.Add(btnTicket);
            bas.Controls.Add(_btnAnnuler);
            bas.Controls.Add(aide);

            carte.Controls.Add(_panel);
            carte.Controls.Add(bas);
            Controls.Add(carte);
        }

        private void AnnulerVente()
        {
            var v = _panel.VenteSelectionnee;
            if (v == null || v.Statut != "Validee") return;

            string motif;
            using (var dlg = new MotifDialog("Annuler la vente n°" + v.NumeroVente,
                "Les articles de cette vente qui n'ont pas déjà été retournés seront remis en stock.\n"
                + "Cette action est définitive."))
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
                motif = dlg.Motif;
            }

            try
            {
                var r = _annulation.Annuler(v.NumeroVente, motif);
                MessageBox.Show(r.Message, Theme.AppName, MessageBoxButtons.OK,
                    r.Succes ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                _panel.Recharger();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur : " + ex.Message, Theme.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Reimprimer()
        {
            int? numero = _panel.NumeroSelectionne;
            if (numero == null) return;

            try
            {
                var ticket = _ctrl.GetTicket(numero.Value);
                if (ticket == null) return;
                using (var dlg = new TicketDialog(TicketBuilder.Vente(ticket)))
                    dlg.ShowDialog(FindForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Impossible d'afficher le ticket :\n" + ex.Message, Theme.AppName,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    // =========================================================================
    /// <summary>Fenêtre pour retrouver le numéro d'une vente (utilisée par les retours).</summary>
    public class VenteChoixDialog : Form
    {
        private readonly HistoriqueVentesPanel _panel = new HistoriqueVentesPanel();

        public int NumeroChoisi { get; private set; }

        public VenteChoixDialog()
        {
            Text = "Choisir une vente";
            ClientSize = new Size(1000, 640);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = Theme.Base;

            _panel.Dock = DockStyle.Fill;
            _panel.VenteChoisie += (s, e) => Choisir();

            var zone = new Panel { Dock = DockStyle.Fill, Padding = new Padding(28, 22, 28, 0) };
            zone.Controls.Add(_panel);

            var btnChoisir = Theme.PrimaryButton("Choisir cette vente");
            btnChoisir.Width = 200;
            btnChoisir.Margin = new Padding(8, 0, 0, 0);
            btnChoisir.Click += (s, e) => Choisir();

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
            bas.Controls.Add(btnChoisir);
            bas.Controls.Add(btnAnnuler);

            Controls.Add(zone);
            Controls.Add(bas);
            CancelButton = btnAnnuler;
        }

        private void Choisir()
        {
            int? numero = _panel.NumeroSelectionne;
            if (numero == null) return;
            NumeroChoisi = numero.Value;
            DialogResult = DialogResult.OK;
        }
    }
}
