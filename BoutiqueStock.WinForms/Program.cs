using System;
using System.Windows.Forms;
using BoutiqueStock.WinForms.Views;

namespace BoutiqueStock.WinForms
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Écran de connexion d'abord, puis la fenêtre principale
            using (var login = new LoginForm())
            {
                if (login.ShowDialog() != DialogResult.OK) return;
            }

            Application.Run(new MainForm());
        }
    }
}
