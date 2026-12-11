using System;
using System.Drawing;
using System.Windows.Forms;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Affiche le ticket de caisse après une vente.</summary>
    public class TicketDialog : Form
    {
        public TicketDialog(string ticket)
        {
            Text = "Ticket de vente";
            ClientSize = new Size(440, 640);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;

            var texte = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                Font = new Font("Consolas", 10F),
                BackColor = Color.White,
                ForeColor = Theme.Text,
                Dock = DockStyle.Fill,
                ScrollBars = ScrollBars.Vertical,
                Text = ticket,
                TabStop = false
            };

            var zone = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 20, 24, 0), BackColor = Color.White };
            zone.Controls.Add(texte);

            var btn = Theme.PrimaryButton("Fermer");
            btn.Dock = DockStyle.Fill;
            btn.DialogResult = DialogResult.OK;
            var bas = new Panel { Dock = DockStyle.Bottom, Height = 72, Padding = new Padding(28, 16, 28, 14) };
            bas.Controls.Add(btn);

            Controls.Add(zone);
            Controls.Add(bas);
            AcceptButton = btn;
            CancelButton = btn;

            Shown += (s, e) => { texte.SelectionLength = 0; btn.Focus(); };
        }
    }
}
