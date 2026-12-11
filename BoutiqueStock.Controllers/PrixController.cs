using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using BoutiqueStock.Data;

namespace BoutiqueStock.Controllers
{
    public class PrixDto
    {
        [DisplayName("Date d'effet")] public DateTime DateEffet { get; set; }
        [DisplayName("Prix de vente")] public decimal PrixVente { get; set; }
        [DisplayName("Prix d'achat")] public decimal PrixAchat { get; set; }
        public string Statut { get; set; }
    }

    /// <summary>
    /// Gestion des prix. HistoriquePrix est IMMUABLE : on n'y fait que des insertions.
    /// Le prix actuel = la ligne la plus récente dont la date d'effet est déjà passée.
    /// </summary>
    public class PrixController
    {
        public List<PrixDto> GetHistorique(string codeArticle)
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                DateTime maintenant = DateTime.Now;

                var lignes = db.Set<HistoriquePrix>()
                    .Where(h => h.CodeArticle == codeArticle)
                    .OrderByDescending(h => h.DateEffet)
                    .ToList();

                var actuel = lignes.FirstOrDefault(h => h.DateEffet <= maintenant);

                return lignes.Select(h => new PrixDto
                {
                    DateEffet = h.DateEffet,
                    PrixVente = h.PrixVente,
                    PrixAchat = h.PrixAchat,
                    Statut = h.DateEffet > maintenant ? "Planifié"
                           : (ReferenceEquals(h, actuel) ? "Actuel" : "Ancien")
                }).ToList();
            }
        }

        public Resultat Definir(string codeArticle, decimal prixVente, decimal prixAchat, DateTime dateEffet)
        {
            if (prixVente < 0 || prixAchat < 0)
                return Resultat.Erreur("Les prix ne peuvent pas être négatifs.");

            // la colonne SQL est datetime2(0) : on ignore les fractions de seconde
            dateEffet = dateEffet.AddTicks(-(dateEffet.Ticks % TimeSpan.TicksPerSecond));

            using (var db = new BoutiqueStockDbEntities())
            {
                DateTime? dernier = db.Set<HistoriquePrix>()
                    .Where(h => h.CodeArticle == codeArticle)
                    .Max(h => (DateTime?)h.DateEffet);

                if (dernier.HasValue && dateEffet <= dernier.Value)
                    return Resultat.Erreur("La date d'effet doit être postérieure au dernier changement ("
                        + dernier.Value.ToString("dd/MM/yyyy HH:mm:ss") + ").");

                db.Set<HistoriquePrix>().Add(new HistoriquePrix
                {
                    CodeArticle = codeArticle,
                    PrixVente = prixVente,
                    PrixAchat = prixAchat,
                    DateEffet = dateEffet
                });
                db.SaveChanges();

                return Resultat.Ok("Prix enregistré. L'ancien prix reste dans l'historique.");
            }
        }
    }
}
