using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace BoutiqueStock.WinForms.UI
{
    /// <summary>Tout le style de l'application est ici : couleurs, polices, boutons, tableaux.</summary>
    public static class Theme
    {
        // ---- À personnaliser ----
        public const string AppName = "Boutique Stock";
        public const string Devise = "DT";

        // ---- Couleurs ----
        public static readonly Color Sidebar = ColorTranslator.FromHtml("#1E2230");
        public static readonly Color SidebarDark = ColorTranslator.FromHtml("#181B27");
        public static readonly Color SidebarHover = ColorTranslator.FromHtml("#2B3147");
        public static readonly Color SidebarText = ColorTranslator.FromHtml("#AEB4C6");
        public static readonly Color Accent = ColorTranslator.FromHtml("#9D2B4F");
        public static readonly Color AccentDark = ColorTranslator.FromHtml("#82223F");
        public static readonly Color AccentSoft = ColorTranslator.FromHtml("#F7E6EC");
        public static readonly Color Background = ColorTranslator.FromHtml("#F3F4F8");
        public static readonly Color Border = ColorTranslator.FromHtml("#E4E6EC");
        public static readonly Color Text = ColorTranslator.FromHtml("#1F2430");
        public static readonly Color Muted = ColorTranslator.FromHtml("#6B7280");
        public static readonly Color Danger = ColorTranslator.FromHtml("#C62828");
        public static readonly Color DangerSoft = ColorTranslator.FromHtml("#FDECEC");
        public static readonly Color Success = ColorTranslator.FromHtml("#2E7D32");

        // ---- Polices ----
        public static readonly Font Base = new Font("Segoe UI", 10F);
        public static readonly Font Bold = new Font("Segoe UI Semibold", 10F);
        public static readonly Font Small = new Font("Segoe UI", 9F);
        public static readonly Font Heading = new Font("Segoe UI Semibold", 13F);
        public static readonly Font Title = new Font("Segoe UI Semibold", 18F);
        public static readonly Font Kpi = new Font("Segoe UI Semibold", 24F);

        public static string Money(decimal montant)
        {
            return montant.ToString("N2") + " " + Devise;
        }

        // ---- Boutons ----
        public static Button PrimaryButton(string texte)
        {
            return MakeButton(texte, Accent, Color.White, Accent, AccentDark);
        }

        public static Button SecondaryButton(string texte)
        {
            return MakeButton(texte, Color.White, Text, Border, Background);
        }

        public static Button DangerButton(string texte)
        {
            return MakeButton(texte, Color.White, Danger, Danger, DangerSoft);
        }

        private static Button MakeButton(string texte, Color fond, Color texteCouleur, Color bordure, Color survol)
        {
            var b = new Button
            {
                Text = texte,
                BackColor = fond,
                ForeColor = texteCouleur,
                FlatStyle = FlatStyle.Flat,
                Font = Bold,
                Height = 40,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = bordure;
            b.FlatAppearance.MouseOverBackColor = survol;
            return b;
        }

        // ---- Champs ----
        public static TextBox Input()
        {
            return new TextBox
            {
                Font = Base,
                BorderStyle = BorderStyle.FixedSingle,
                ForeColor = Text,
                BackColor = Color.White,
                Width = 300,
                Margin = new Padding(0)
            };
        }

        public static ComboBox Combo()
        {
            return new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = Base,
                BackColor = Color.White,
                ForeColor = Text,
                Width = 300,
                Margin = new Padding(0)
            };
        }

        public static Label FieldLabel(string texte)
        {
            return new Label
            {
                Text = texte,
                AutoSize = true,
                Font = Small,
                ForeColor = Muted,
                Margin = new Padding(0, 12, 0, 3)
            };
        }

        // Texte grisé dans un TextBox vide (équivalent d'un placeholder)
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, string lParam);

        public static void Placeholder(TextBox t, string texte)
        {
            const int EM_SETCUEBANNER = 0x1501;
            if (t.IsHandleCreated)
                SendMessage(t.Handle, EM_SETCUEBANNER, 1, texte);
            else
                t.HandleCreated += (s, e) => SendMessage(t.Handle, EM_SETCUEBANNER, 1, texte);
        }

        // ---- Tableaux ----
        public static void StyleGrid(DataGridView g)
        {
            g.BorderStyle = BorderStyle.None;
            g.BackgroundColor = Color.White;
            g.GridColor = Border;
            g.EnableHeadersVisualStyles = false;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 40;
            g.RowHeadersVisible = false;
            g.RowTemplate.Height = 38;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.ReadOnly = true;
            g.MultiSelect = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            var h = g.ColumnHeadersDefaultCellStyle;
            h.BackColor = Color.White;
            h.ForeColor = Muted;
            h.Font = new Font("Segoe UI Semibold", 9F);
            h.SelectionBackColor = Color.White;
            h.SelectionForeColor = Muted;
            h.Alignment = DataGridViewContentAlignment.MiddleLeft;
            h.Padding = new Padding(8, 0, 0, 0);

            var c = g.DefaultCellStyle;
            c.BackColor = Color.White;
            c.ForeColor = Text;
            c.Font = Base;
            c.SelectionBackColor = AccentSoft;
            c.SelectionForeColor = Text;
            c.Padding = new Padding(8, 0, 0, 0);
        }

        public static void FormatColumn(DataGridView g, string colonne, string format)
        {
            if (g.Columns.Contains(colonne))
                g.Columns[colonne].DefaultCellStyle.Format = format;
        }
    }
}
