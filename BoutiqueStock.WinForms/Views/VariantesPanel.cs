using System;
using System.Drawing;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Liste des variantes (tailles / couleurs) d'un article, avec ajout, modification, suppression.</summary>
    public class VariantesPanel : UserControl
    {
        private readonly VarianteController _ctrl = new VarianteController();
        private readonly DataGridView _grille = new DataGridView();
        private readonly Label _lblMessage = new Label();
        private readonly Button _btnAjouter = Theme.PrimaryButton("+ Variante");
        private readonly Button _btnModifier = Theme.SecondaryButton("Modifier");
        private readonly Button _btnSupprimer = Theme.DangerButton("Supprimer");
        private string _codeArticle;

        /// <summary>Déclenché quand les variantes ont changé (la liste des articles doit se rafraîchir).</summary>
        public event EventHandler Modifie;

        public VariantesPanel()
        {
            BackColor = Color.White;

            Theme.StyleGrid(_grille);
            _grille.Dock = DockStyle.Fill;
            _grille.CellFormatting += Grille_CellFormatting;
            _grille.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) ModifierSelection(); };

            foreach (var b in new[] { _btnAjouter, _btnModifier, _btnSupprimer })
            {
                b.Height = 34;
                b.Width = 112;
                b.Margin = new Padding(0, 0, 8, 0);
            }
            _btnAjouter.Click += (s, e) => AjouterVariante();
            _btnModifier.Click += (s, e) => ModifierSelection();
            _btnSupprimer.Click += (s, e) => SupprimerSelection();

            var boutons = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };
            boutons.Controls.Add(_btnAjouter);
            boutons.Controls.Add(_btnModifier);
            boutons.Controls.Add(_btnSupprimer);

            _lblMessage.Dock = DockStyle.Fill;
            _lblMessage.TextAlign = ContentAlignment.MiddleLeft;
            _lblMessage.Font = Theme.Small;
            _lblMessage.Padding = new Padding(12, 0, 0, 0);

            var barre = new Panel { Dock = DockStyle.Top, Height = 46 };
            barre.Controls.Add(_lblMessage);
            barre.Controls.Add(boutons);

            Controls.Add(_grille);
            Controls.Add(barre);
        }

        public void Charger(string codeArticle)
        {
            _codeArticle = codeArticle;
            _lblMessage.Text = "";
            Recharger();
        }

        private void Recharger()
        {
            _grille.DataSource = _ctrl.GetByArticle(_codeArticle);
        }

        private VarianteDto Selection()
        {
            return _grille.CurrentRow == null ? null : _grille.CurrentRow.DataBoundItem as VarianteDto;
        }

        private void Grille_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var v = _grille.Rows[e.RowIndex].DataBoundItem as VarianteDto;
            if (v == null) return;

            if (!v.Actif) e.CellStyle.ForeColor = Theme.Muted;

            // stock sous le seuil d'alerte : en rouge
            if (v.Actif && v.Stock <= v.Seuil && _grille.Columns[e.ColumnIndex].Name == "Stock")
            {
                e.CellStyle.ForeColor = Theme.Danger;
                e.CellStyle.Font = Theme.Bold;
            }
        }

        private void AjouterVariante()
        {
            if (_codeArticle == null) return;
            using (var dlg = new VarianteDialog(_codeArticle, null, dto => _ctrl.Ajouter(dto)))
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                    Apres(Resultat.Ok(dlg.MessageSucces));
            }
        }

        private void ModifierSelection()
        {
            var v = Selection();
            if (v == null) return;
            using (var dlg = new VarianteDialog(_codeArticle, v, dto => _ctrl.Modifier(dto)))
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                    Apres(Resultat.Ok(dlg.MessageSucces));
            }
        }

        private void SupprimerSelection()
        {
            var v = Selection();
            if (v == null) return;

            var reponse = MessageBox.Show(
                "Supprimer la variante " + v.Sku + " ?",
                Theme.AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (reponse != DialogResult.Yes) return;

            try
            {
                Apres(_ctrl.Supprimer(v.Sku));
            }
            catch (Exception ex)
            {
                Apres(Resultat.Erreur("Erreur : " + ex.Message));
            }
        }

        private void Apres(Resultat r)
        {
            _lblMessage.ForeColor = r.Succes ? Theme.Success : Theme.Danger;
            _lblMessage.Text = r.Message;
            Recharger();
            if (r.Succes && Modifie != null) Modifie(this, EventArgs.Empty);
        }
    }
}
