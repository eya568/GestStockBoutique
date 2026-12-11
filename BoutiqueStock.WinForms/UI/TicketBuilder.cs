using System;
using System.Text;
using BoutiqueStock.Controllers;

namespace BoutiqueStock.WinForms.UI
{
    /// <summary>
    /// Met en forme le ticket destiné au client.
    /// Aucun identifiant interne (login du vendeur...) n'y figure : il reste dans l'historique des ventes.
    /// </summary>
    public static class TicketBuilder
    {
        private const int L = 40;

        public static string Vente(TicketVenteDto t)
        {
            var sb = new StringBuilder();
            sb.AppendLine(Centrer(Theme.AppName.ToUpper(), L));
            sb.AppendLine(Centrer("Ticket n° " + t.NumeroVente, L));
            sb.AppendLine(Centrer(t.Date.ToString("dd/MM/yyyy HH:mm"), L));
            if (t.Annulee) sb.AppendLine(Centrer("*** VENTE ANNULEE ***", L));
            if (!string.IsNullOrEmpty(t.Client)) sb.AppendLine("Client : " + t.Client);
            sb.AppendLine(new string('-', L));

            foreach (var l in t.Lignes)
            {
                string titre = l.Article + " " + l.Taille + "/" + l.Couleur;
                sb.AppendLine(titre.Length <= L ? titre : titre.Substring(0, L));
                sb.AppendLine(Aligner(l.Quantite + " x " + l.PrixUnitaire.ToString("N2"), l.Total.ToString("N2"), L));
                if (l.Remise > 0)
                    sb.AppendLine(Aligner("  dont remise", "-" + l.Remise.ToString("N2"), L));
            }

            sb.AppendLine(new string('-', L));
            sb.AppendLine(Aligner("Total HT", t.HT.ToString("N2"), L));
            sb.AppendLine(Aligner("TVA", t.TVA.ToString("N2"), L));
            sb.AppendLine(Aligner("TOTAL TTC", t.TTC.ToString("N2") + " " + Theme.Devise, L));
            sb.AppendLine();
            sb.AppendLine("Paiement : " + t.ModePaiement);
            sb.AppendLine();
            sb.AppendLine(Centrer("Merci de votre visite !", L));
            return sb.ToString();
        }

        private static string Aligner(string gauche, string droite, int largeur)
        {
            int place = largeur - droite.Length - 1;
            if (gauche.Length > place) gauche = gauche.Substring(0, Math.Max(place, 0));
            return gauche.PadRight(largeur - droite.Length) + droite;
        }

        private static string Centrer(string texte, int largeur)
        {
            return texte.Length >= largeur ? texte : new string(' ', (largeur - texte.Length) / 2) + texte;
        }
    }
}
