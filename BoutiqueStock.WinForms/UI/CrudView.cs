using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using BoutiqueStock.Controllers;

namespace BoutiqueStock.WinForms.UI
{
    public enum TypeChamp { Texte, MotDePasse, Liste, Case }

    public class ChampDef
    {
        public string Propriete { get; set; }
        public string Libelle { get; set; }
        public TypeChamp Type { get; set; }
        public bool LectureSeuleEnEdition { get; set; }
        public string[] Valeurs { get; set; }
    }

    public class CrudConfig<T> where T : class
    {
        public string TitreNouveau { get; set; }
        public string TitreModification { get; set; }
        public string TexteRecherche { get; set; }
        public string Pluriel { get; set; }
        public string Singulier { get; set; }
        public string ProprieteCle { get; set; }
        public List<ChampDef> Champs { get; set; }
        public Func<string, IList<T>> Charger { get; set; }
        public Func<T, Resultat> Ajouter { get; set; }
        public Func<T, Resultat> Modifier { get; set; }
        public Func<T, Resultat> Supprimer { get; set; }
    }

    /// <summary>
    /// Écran de gestion générique : liste avec recherche + formulaire ajout / modification / suppression.
    /// Le formulaire est construit à partir de la description des champs (aucun code dupliqué).
    /// </summary>
    public class CrudView<T> : UserControl where T : class, new()
    {
        private readonly CrudConfig<T> _cfg;
        private readonly PropertyInfo _propCle;
        private readonly Dictionary<string, Control> _champs = new Dictionary<string, Control>();

        private readonly DataGridView _grille = new DataGridView();
        private readonly TextBox _txtRecherche = Theme.Input();
        private readonly Label _lblCompteur = new Label();
        private readonly Label _lblFormTitre = new Label();
        private readonly Label _lblMessage = new Label();
        private readonly Button _btnEnregistrer = Theme.PrimaryButton("Enregistrer");
        private readonly Button _btnNouveau = Theme.SecondaryButton("Nouveau");
        private readonly Button _btnSupprimer = Theme.DangerButton("Supprimer");

        private T _courant;
        private bool _chargement;

        public CrudView(CrudConfig<T> cfg)
        {
            _cfg = cfg;
            _propCle = typeof(T).GetProperty(cfg.ProprieteCle);
            BackColor = Theme.Background;

            // ===== carte de gauche : recherche + liste =====
            var carteListe = new CardPanel { Dock = DockStyle.Fill };
            Theme.StyleGrid(_grille);
            _grille.Dock = DockStyle.Fill;

            var barre = new Panel { Dock = DockStyle.Top, Height = 52 };
            _txtRecherche.Location = new Point(0, 6);
            _txtRecherche.Width = 360;
            Theme.Placeholder(_txtRecherche, cfg.TexteRecherche);
            _lblCompteur.Dock = DockStyle.Right;
            _lblCompteur.Width = 160;
            _lblCompteur.TextAlign = ContentAlignment.MiddleRight;
            _lblCompteur.Font = Theme.Small;
            _lblCompteur.ForeColor = Theme.Muted;
            barre.Controls.Add(_txtRecherche);
            barre.Controls.Add(_lblCompteur);

            carteListe.Controls.Add(_grille);
            carteListe.Controls.Add(barre);

            // ===== carte de droite : formulaire construit à partir des champs =====
            var carteForm = new CardPanel { Dock = DockStyle.Right, Width = 350 };
            var flux = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };

            _lblFormTitre.AutoSize = true;
            _lblFormTitre.Font = Theme.Heading;
            _lblFormTitre.ForeColor = Theme.Text;
            _lblFormTitre.Margin = new Padding(0, 0, 0, 4);
            flux.Controls.Add(_lblFormTitre);

            foreach (var c in cfg.Champs)
            {
                Control ctrl;
                switch (c.Type)
                {
                    case TypeChamp.Case:
                        var chk = new CheckBox
                        {
                            Text = c.Libelle,
                            Checked = true,
                            AutoSize = true,
                            Font = Theme.Base,
                            ForeColor = Theme.Text,
                            Margin = new Padding(0, 16, 0, 0)
                        };
                        ctrl = chk;
                        break;

                    case TypeChamp.Liste:
                        flux.Controls.Add(Theme.FieldLabel(c.Libelle));
                        var cbo = Theme.Combo();
                        cbo.Items.AddRange(c.Valeurs);
                        if (cbo.Items.Count > 0) cbo.SelectedIndex = 0;
                        ctrl = cbo;
                        break;

                    case TypeChamp.MotDePasse:
                        flux.Controls.Add(Theme.FieldLabel(c.Libelle));
                        var pwd = Theme.Input();
                        pwd.UseSystemPasswordChar = true;
                        ctrl = pwd;
                        break;

                    default:
                        flux.Controls.Add(Theme.FieldLabel(c.Libelle));
                        ctrl = Theme.Input();
                        break;
                }
                _champs[c.Propriete] = ctrl;
                flux.Controls.Add(ctrl);
            }

            _btnEnregistrer.Width = 300;
            _btnEnregistrer.Margin = new Padding(0, 18, 0, 0);
            flux.Controls.Add(_btnEnregistrer);

            var ligne = new FlowLayoutPanel
            {
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = new Padding(0, 8, 0, 0)
            };
            _btnNouveau.Width = 146;
            _btnNouveau.Margin = new Padding(0, 0, 8, 0);
            _btnSupprimer.Width = 146;
            _btnSupprimer.Margin = new Padding(0);
            ligne.Controls.Add(_btnNouveau);
            ligne.Controls.Add(_btnSupprimer);
            flux.Controls.Add(ligne);

            _lblMessage.AutoSize = false;
            _lblMessage.Size = new Size(300, 60);
            _lblMessage.Margin = new Padding(0, 12, 0, 0);
            _lblMessage.Font = Theme.Small;
            flux.Controls.Add(_lblMessage);

            carteForm.Controls.Add(flux);

            var espace = new Panel { Dock = DockStyle.Right, Width = 16, BackColor = Theme.Background };
            Controls.Add(carteListe);
            Controls.Add(espace);
            Controls.Add(carteForm);

            // ===== événements =====
            _btnEnregistrer.Click += (s, e) => Enregistrer();
            _btnNouveau.Click += (s, e) => Nouveau(true);
            _btnSupprimer.Click += (s, e) => Supprimer();
            _txtRecherche.TextChanged += (s, e) => Recharger(_courant == null ? null : Cle(_courant));
            _grille.SelectionChanged += Grille_SelectionChanged;
            Load += (s, e) =>
            {
                try { Recharger(null); Nouveau(true); }
                catch (Exception ex) { Afficher(Resultat.Erreur("Chargement impossible : " + ex.Message)); }
            };
        }

        private string Cle(T item)
        {
            return Convert.ToString(_propCle.GetValue(item, null));
        }

        private void Recharger(string cleASelectionner)
        {
            _chargement = true;
            var liste = _cfg.Charger(_txtRecherche.Text);
            _grille.DataSource = liste;
            _lblCompteur.Text = liste.Count + " " + (liste.Count > 1 ? _cfg.Pluriel : _cfg.Pluriel.TrimEnd('s'));
            _grille.CurrentCell = null;
            _grille.ClearSelection();

            DataGridViewRow cible = null;
            if (cleASelectionner != null)
            {
                foreach (DataGridViewRow r in _grille.Rows)
                {
                    var item = r.DataBoundItem as T;
                    if (item != null && Cle(item) == cleASelectionner) { cible = r; break; }
                }
            }
            _chargement = false;

            if (cible != null)
            {
                cible.Selected = true;
                _grille.CurrentCell = cible.Cells[0];
                Remplir(cible.DataBoundItem as T);
            }
        }

        private void Grille_SelectionChanged(object sender, EventArgs e)
        {
            if (_chargement || _grille.CurrentRow == null) return;
            var item = _grille.CurrentRow.DataBoundItem as T;
            if (item != null) Remplir(item);
        }

        private void Remplir(T dto)
        {
            _courant = dto;
            _lblFormTitre.Text = _cfg.TitreModification;
            foreach (var c in _cfg.Champs)
            {
                object valeur = typeof(T).GetProperty(c.Propriete).GetValue(dto, null);
                var ctrl = _champs[c.Propriete];

                switch (c.Type)
                {
                    case TypeChamp.Case:
                        ((CheckBox)ctrl).Checked = valeur is bool && (bool)valeur;
                        break;
                    case TypeChamp.Liste:
                        ((ComboBox)ctrl).SelectedItem = valeur;
                        break;
                    case TypeChamp.MotDePasse:
                        ((TextBox)ctrl).Clear();
                        break;
                    default:
                        var txt = (TextBox)ctrl;
                        txt.Text = valeur == null ? "" : valeur.ToString();
                        txt.ReadOnly = c.LectureSeuleEnEdition;
                        break;
                }
            }
            _btnSupprimer.Enabled = true;
        }

        private void Nouveau(bool effacerMessage)
        {
            _courant = null;
            _lblFormTitre.Text = _cfg.TitreNouveau;
            foreach (var c in _cfg.Champs)
            {
                var ctrl = _champs[c.Propriete];
                switch (c.Type)
                {
                    case TypeChamp.Case:
                        ((CheckBox)ctrl).Checked = true;
                        break;
                    case TypeChamp.Liste:
                        var cbo = (ComboBox)ctrl;
                        if (cbo.Items.Count > 0) cbo.SelectedIndex = 0;
                        break;
                    default:
                        var txt = (TextBox)ctrl;
                        txt.Clear();
                        txt.ReadOnly = false;
                        break;
                }
            }
            _btnSupprimer.Enabled = false;
            if (effacerMessage) _lblMessage.Text = "";
            _grille.ClearSelection();

            var premier = _champs[_cfg.Champs[0].Propriete];
            premier.Focus();
        }

        private T LireFormulaire()
        {
            var dto = new T();
            if (_courant != null)
                _propCle.SetValue(dto, _propCle.GetValue(_courant, null), null);   // clé (même si elle n'est pas dans le formulaire)

            foreach (var c in _cfg.Champs)
            {
                var prop = typeof(T).GetProperty(c.Propriete);
                var ctrl = _champs[c.Propriete];
                object valeur;
                switch (c.Type)
                {
                    case TypeChamp.Case: valeur = ((CheckBox)ctrl).Checked; break;
                    case TypeChamp.Liste: valeur = ((ComboBox)ctrl).SelectedItem as string; break;
                    case TypeChamp.MotDePasse: valeur = ((TextBox)ctrl).Text; break;
                    default: valeur = ((TextBox)ctrl).Text.Trim(); break;
                }
                prop.SetValue(dto, valeur, null);
            }
            return dto;
        }

        private void Enregistrer()
        {
            try
            {
                bool nouveau = _courant == null;
                var dto = LireFormulaire();
                var resultat = nouveau ? _cfg.Ajouter(dto) : _cfg.Modifier(dto);
                Afficher(resultat);
                if (!resultat.Succes) return;

                // si la clé est saisie par l'utilisateur on re-sélectionne l'élément, sinon on repart sur un formulaire vide
                bool cleDansFormulaire = _champs.ContainsKey(_cfg.ProprieteCle);
                string cle = (!nouveau || cleDansFormulaire) ? Cle(dto) : null;
                Recharger(cle);
                if (cle == null) Nouveau(false);
            }
            catch (Exception ex)
            {
                Afficher(Resultat.Erreur("Erreur : " + ex.Message));
            }
        }

        private void Supprimer()
        {
            if (_courant == null) return;

            var reponse = MessageBox.Show("Supprimer " + _cfg.Singulier + " ?", Theme.AppName,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (reponse != DialogResult.Yes) return;

            try
            {
                var resultat = _cfg.Supprimer(_courant);
                Recharger(resultat.Succes ? null : Cle(_courant));
                if (resultat.Succes) Nouveau(false);
                Afficher(resultat);
            }
            catch (Exception ex)
            {
                Afficher(Resultat.Erreur("Erreur : " + ex.Message));
            }
        }

        private void Afficher(Resultat r)
        {
            _lblMessage.ForeColor = r.Succes ? Theme.Success : Theme.Danger;
            _lblMessage.Text = r.Message;
        }
    }
}
