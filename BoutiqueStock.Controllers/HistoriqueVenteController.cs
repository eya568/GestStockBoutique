using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using BoutiqueStock.Data;

namespace BoutiqueStock.Controllers
{
    public class VenteListeDto
    {
        [DisplayName("N°")] public int NumeroVente { get; set; }
        public DateTime Date { get; set; }
        public string Vendeur { get; set; }
        public string Client { get; set; }
        public string Paiement { get; set; }
        [DisplayName("Total TTC")] public decimal Total { get; set; }
        [DisplayName("Statut")] public string StatutAffiche { get; set; }
        [Browsable(false)] public string Statut { get; set; }
    }

    public class LigneVenteAffichageDto
    {
        [DisplayName("SKU")] public string Sku { get; set; }
        public string Article { get; set; }
        public string Taille { get; set; }
        public string Couleur { get; set; }
        [DisplayName("Qté")] public int Quantite { get; set; }
        [DisplayName("Prix unitaire")] public decimal PrixUnitaire { get; set; }
        public decimal Remise { get; set; }
        [DisplayName("Total TTC")] public decimal Total { get; set; }
    }

    public class TicketLigneDto
    {
        public string Article { get; set; }
        public string Taille { get; set; }
        public string Couleur { get; set; }
        public int Quantite { get; set; }
        public decimal PrixUnitaire { get; set; }
        public decimal Remise { get; set; }
        public decimal Total { get; set; }
    }

    public class TicketVenteDto
    {
        public int NumeroVente { get; set; }
        public DateTime Date { get; set; }
        public string Client { get; set; }
        public string ModePaiement { get; set; }
        public bool Annulee { get; set; }
        public decimal HT { get; set; }
        public decimal TVA { get; set; }
        public decimal TTC { get; set; }
        public List<TicketLigneDto> Lignes { get; set; }
    }

    /// <summary>Consultation des ventes passées : recherche, détail et données du ticket.</summary>
    public class HistoriqueVenteController
    {
        public List<VenteListeDto> GetVentes(DateTime? du, DateTime? au, string recherche, int limite)
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                var q = db.Ventes.AsQueryable();

                if (du.HasValue)
                {
                    DateTime debut = du.Value.Date;
                    q = q.Where(v => v.DateVente >= debut);
                }
                if (au.HasValue)
                {
                    DateTime fin = au.Value.Date.AddDays(1);
                    q = q.Where(v => v.DateVente < fin);
                }
                if (!string.IsNullOrWhiteSpace(recherche))
                {
                    string r = recherche.Trim();
                    int numero;
                    bool estNumero = int.TryParse(r, out numero);
                    q = q.Where(v => (estNumero && v.NumeroVente == numero)
                                  || (v.Client != null && (v.Client.Nom.Contains(r) || v.Client.Prenom.Contains(r)))
                                  || v.Utilisateur.Login.Contains(r));
                }

                var lignes = q.OrderByDescending(v => v.NumeroVente)
                    .Take(limite)
                    .Select(v => new
                    {
                        v.NumeroVente,
                        v.DateVente,
                        v.ModePaiement,
                        v.MontantTTC,
                        v.Statut,
                        Vendeur = v.Utilisateur.Login,
                        ClientNom = v.Client == null ? null : v.Client.Nom + " " + v.Client.Prenom
                    })
                    .ToList();

                return lignes.Select(v => new VenteListeDto
                {
                    NumeroVente = v.NumeroVente,
                    Date = v.DateVente,
                    Vendeur = v.Vendeur,
                    Client = v.ClientNom ?? "Client de passage",
                    Paiement = v.ModePaiement,
                    Total = v.MontantTTC,
                    Statut = v.Statut,
                    StatutAffiche = v.Statut == "Validee" ? "Validée" : "Annulée"
                }).ToList();
            }
        }

        public List<LigneVenteAffichageDto> GetLignes(int numeroVente)
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                var lignes = db.Set<LigneVente>()
                    .Where(l => l.NumeroVente == numeroVente)
                    .OrderBy(l => l.Sku)
                    .Select(l => new
                    {
                        l.Sku,
                        l.Quantite,
                        l.PrixUnitaire,
                        l.Remise,
                        Article = l.Variante.Article.Designation,
                        Taille = l.Variante.Taille,
                        Couleur = l.Variante.Couleur
                    })
                    .ToList();

                return lignes.Select(l => new LigneVenteAffichageDto
                {
                    Sku = l.Sku,
                    Article = l.Article,
                    Taille = l.Taille,
                    Couleur = l.Couleur,
                    Quantite = l.Quantite,
                    PrixUnitaire = l.PrixUnitaire,
                    Remise = l.Remise,
                    Total = l.PrixUnitaire * l.Quantite - l.Remise
                }).ToList();
            }
        }

        /// <summary>Toutes les données nécessaires pour imprimer (ou réimprimer) le ticket d'une vente.</summary>
        public TicketVenteDto GetTicket(int numeroVente)
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                var v = db.Ventes
                    .Where(x => x.NumeroVente == numeroVente)
                    .Select(x => new
                    {
                        x.NumeroVente,
                        x.DateVente,
                        x.ModePaiement,
                        x.MontantHT,
                        x.MontantTVA,
                        x.MontantTTC,
                        x.Statut,
                        ClientNom = x.Client == null ? null : x.Client.Nom + " " + x.Client.Prenom
                    })
                    .FirstOrDefault();

                if (v == null) return null;

                return new TicketVenteDto
                {
                    NumeroVente = v.NumeroVente,
                    Date = v.DateVente,
                    Client = v.ClientNom,
                    ModePaiement = v.ModePaiement,
                    HT = v.MontantHT,
                    TVA = v.MontantTVA,
                    TTC = v.MontantTTC,
                    Annulee = v.Statut != "Validee",
                    Lignes = GetLignes(numeroVente).Select(l => new TicketLigneDto
                    {
                        Article = l.Article,
                        Taille = l.Taille,
                        Couleur = l.Couleur,
                        Quantite = l.Quantite,
                        PrixUnitaire = l.PrixUnitaire,
                        Remise = l.Remise,
                        Total = l.Total
                    }).ToList()
                };
            }
        }
    }
}
