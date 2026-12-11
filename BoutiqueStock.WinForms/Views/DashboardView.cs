using System;
using System.Drawing;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    public class DashboardView : UserControl
    {
        private readonly DashboardController _ctrl = new DashboardController();

        private Label _lblVentes;
        private Label _lblCaJour;
        private Label _lblCaMois;
        private Label _lblAlertes;

        private readonly TableCard _alertes = new TableCard("Alertes de stock");
        private readonly TableCard _recentes = new TableCard("Dernières ventes");

        public DashboardView()
        {
            BackColor = Theme.Background;

            // ----- rangée des indicateurs -----
            var kpis = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Margin = new Padding(0, 0, 0, 16) };
            for (int i = 0; i < 4; i++) kpis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            kpis.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            kpis.Controls.Add(CreerKpi("Ventes aujourd'hui", out _lblVentes), 0, 0);
            kpis.Controls.Add(CreerKpi("Chiffre d'affaires du jour", out _lblCaJour), 1, 0);
            kpis.Controls.Add(CreerKpi("Chiffre d'affaires du mois", out _lblCaMois), 2, 0);
            var kpiAlertes = CreerKpi("Variantes en alerte de stock", out _lblAlertes);
            kpiAlertes.Margin = new Padding(0);
            kpis.Controls.Add(kpiAlertes, 3, 0);

            // ----- rangée des tableaux -----
            var tableaux = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            tableaux.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tableaux.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tableaux.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            _alertes.Dock = DockStyle.Fill;
            _alertes.Margin = new Padding(0, 0, 16, 0);
            _recentes.Dock = DockStyle.Fill;
            _recentes.Margin = new Padding(0);

            // Le stock en alerte s'affiche en rouge
            _alertes.Grid.CellFormatting += (s, e) =>
            {
                if (e.ColumnIndex >= 0 && _alertes.Grid.Columns[e.ColumnIndex].Name == "Stock")
                {
                    e.CellStyle.ForeColor = Theme.Danger;
                    e.CellStyle.Font = Theme.Bold;
                }
            };

            tableaux.Controls.Add(_alertes, 0, 0);
            tableaux.Controls.Add(_recentes, 1, 0);

            // ----- assemblage -----
            var racine = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Theme.Background };
            racine.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            racine.RowStyles.Add(new RowStyle(SizeType.Absolute, 126));
            racine.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            racine.Controls.Add(kpis, 0, 0);
            racine.Controls.Add(tableaux, 0, 1);

            Controls.Add(racine);

            Load += (s, e) => Rafraichir();
        }

        private CardPanel CreerKpi(string libelle, out Label valeur)
        {
            var carte = new CardPanel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 16, 0),
                Padding = new Padding(22, 16, 22, 16)
            };

            valeur = new Label
            {
                Dock = DockStyle.Fill,
                Font = Theme.Kpi,
                ForeColor = Theme.Text,
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "-"
            };

            var titre = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Text = libelle,
                Font = Theme.Small,
                ForeColor = Theme.Muted
            };

            carte.Controls.Add(valeur);
            carte.Controls.Add(titre);
            return carte;
        }

        private void Rafraichir()
        {
            try
            {
                var stats = _ctrl.GetStats();
                _lblVentes.Text = stats.VentesDuJour.ToString();
                _lblCaJour.Text = Theme.Money(stats.CaJour);
                _lblCaMois.Text = Theme.Money(stats.CaMois);
                _lblAlertes.Text = stats.VariantesEnAlerte.ToString();
                _lblAlertes.ForeColor = stats.VariantesEnAlerte > 0 ? Theme.Danger : Theme.Success;

                _alertes.Bind(_ctrl.GetAlertes(), "Aucune alerte : tout le stock est au-dessus des seuils.");
                _recentes.Bind(_ctrl.GetVentesRecentes(), "Aucune vente pour le moment.");

                Theme.FormatColumn(_recentes.Grid, "Date", "dd/MM/yyyy HH:mm");
                Theme.FormatColumn(_recentes.Grid, "MontantTTC", "N2");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Impossible de charger le tableau de bord :\n" + ex.Message,
                    Theme.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
