using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using BoutiqueStock.Data;

namespace BoutiqueStock.Controllers
{
    public class DashboardStats
    {
        public int VentesDuJour { get; set; }
        public decimal CaJour { get; set; }
        public decimal CaMois { get; set; }
        public int VariantesEnAlerte { get; set; }
    }

    public class AlerteStockDto
    {
        [DisplayName("SKU")] public string Sku { get; set; }
        [DisplayName("Article")] public string Article { get; set; }
        public string Taille { get; set; }
        public string Couleur { get; set; }
        public int Stock { get; set; }
        public int Seuil { get; set; }
    }

    public class VenteRecenteDto
    {
        [DisplayName("N°")] public int NumeroVente { get; set; }
        public DateTime Date { get; set; }
        public string Vendeur { get; set; }
        [DisplayName("Total TTC")] public decimal MontantTTC { get; set; }
    }

    public class DashboardController
    {
        public DashboardStats GetStats()
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                DateTime aujourdhui = DateTime.Today;
                DateTime demain = aujourdhui.AddDays(1);
                DateTime debutMois = new DateTime(aujourdhui.Year, aujourdhui.Month, 1);

                var ventesJour = db.Ventes.Where(v => v.Statut == "Validee"
                                                   && v.DateVente >= aujourdhui
                                                   && v.DateVente < demain);

                return new DashboardStats
                {
                    VentesDuJour = ventesJour.Count(),
                    CaJour = ventesJour.Sum(v => (decimal?)v.MontantTTC) ?? 0m,
                    CaMois = db.Ventes
                               .Where(v => v.Statut == "Validee" && v.DateVente >= debutMois)
                               .Sum(v => (decimal?)v.MontantTTC) ?? 0m,
                    VariantesEnAlerte = db.Variantes
                               .Count(v => v.Actif && v.QuantiteStock <= v.SeuilAlerte)
                };
            }
        }

        public List<AlerteStockDto> GetAlertes()
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                return db.Variantes
                    .Where(v => v.Actif && v.QuantiteStock <= v.SeuilAlerte)
                    .OrderBy(v => v.QuantiteStock)
                    .Take(12)
                    .Select(v => new AlerteStockDto
                    {
                        Sku = v.Sku,
                        Article = v.Article.Designation,
                        Taille = v.Taille,
                        Couleur = v.Couleur,
                        Stock = v.QuantiteStock,
                        Seuil = v.SeuilAlerte
                    })
                    .ToList();
            }
        }

        public List<VenteRecenteDto> GetVentesRecentes()
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                return db.Ventes
                    .OrderByDescending(v => v.DateVente)
                    .Take(10)
                    .Select(v => new VenteRecenteDto
                    {
                        NumeroVente = v.NumeroVente,
                        Date = v.DateVente,
                        Vendeur = v.Utilisateur.Login,
                        MontantTTC = v.MontantTTC
                    })
                    .ToList();
            }
        }
    }
}
