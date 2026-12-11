using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using BoutiqueStock.Data;

namespace BoutiqueStock.Controllers
{
    public class LigneRetourDto
    {
        [DisplayName("SKU"), ReadOnly(true)] public string Sku { get; set; }
        [ReadOnly(true)] public string Article { get; set; }
        [ReadOnly(true)] public string Taille { get; set; }
        [ReadOnly(true)] public string Couleur { get; set; }
        [DisplayName("Vendu"), ReadOnly(true)] public int QuantiteVendue { get; set; }
        [DisplayName("Déjà retourné"), ReadOnly(true)] public int DejaRetournee { get; set; }
        public int Retournable { get { return QuantiteVendue - DejaRetournee; } }
        [DisplayName("Prix payé"), ReadOnly(true)] public decimal PrixPaye { get; set; }
        [DisplayName("À retourner")] public int QuantiteRetour { get; set; }
        public bool Revendable { get; set; }
        public decimal Remboursement
        {
            get { return Math.Round(PrixPaye * QuantiteRetour, 2, MidpointRounding.AwayFromZero); }
        }
    }

    public class VenteRetourDto
    {
        public int NumeroVente { get; set; }
        public DateTime DateVente { get; set; }
        public string Vendeur { get; set; }
        public string Client { get; set; }
        public decimal TotalTTC { get; set; }
        public List<LigneRetourDto> Lignes { get; set; }
    }

    public class ResultatRetour
    {
        public bool Succes { get; set; }
        public string Message { get; set; }
        public int IdRetour { get; set; }
        public DateTime Date { get; set; }
        public decimal Total { get; set; }

        public static ResultatRetour Erreur(string message)
        {
            return new ResultatRetour { Succes = false, Message = message };
        }
    }

    public class RetourListeDto
    {
        [DisplayName("N°")] public int IdRetour { get; set; }
        public DateTime Date { get; set; }
        [DisplayName("Ventes")] public string Ventes { get; set; }
        [DisplayName("Pièces")] public int Pieces { get; set; }
        public string Motif { get; set; }
        [DisplayName("Remboursé")] public decimal Total { get; set; }
    }

    public class RetourController
    {
        /// <summary>Un vendeur ne peut plus accepter un retour après ce délai (un gestionnaire peut).</summary>
        public const int DelaiRetourJours = 30;

        private static decimal PrixPaye(decimal prixUnitaire, int quantite, decimal remise)
        {
            return Math.Round((prixUnitaire * quantite - remise) / quantite, 2, MidpointRounding.AwayFromZero);
        }

        public VenteRetourDto ChargerVente(int numeroVente, out string erreur)
        {
            erreur = null;
            using (var db = new BoutiqueStockDbEntities())
            {
                var v = db.Ventes
                    .Where(x => x.NumeroVente == numeroVente)
                    .Select(x => new
                    {
                        x.NumeroVente,
                        x.DateVente,
                        x.Statut,
                        x.MontantTTC,
                        Vendeur = x.Utilisateur.Login,
                        ClientNom = x.Client == null ? null : x.Client.Nom + " " + x.Client.Prenom
                    })
                    .FirstOrDefault();

                if (v == null) { erreur = "Vente n°" + numeroVente + " introuvable."; return null; }
                if (v.Statut != "Validee") { erreur = "Cette vente est annulée : aucun retour possible."; return null; }

                if ((DateTime.Now - v.DateVente).TotalDays > DelaiRetourJours && !Session.AuMoins(Roles.Gestionnaire))
                {
                    erreur = "Délai de retour dépassé (" + DelaiRetourJours + " jours). Un gestionnaire doit traiter ce retour.";
                    return null;
                }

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

                var deja = db.Set<LigneRetour>()
                    .Where(l => l.NumeroVente == numeroVente)
                    .GroupBy(l => l.Sku)
                    .Select(g => new { Sku = g.Key, Qte = g.Sum(x => x.Quantite) })
                    .ToList()
                    .ToDictionary(x => x.Sku, x => x.Qte);

                var dto = new VenteRetourDto
                {
                    NumeroVente = v.NumeroVente,
                    DateVente = v.DateVente,
                    Vendeur = v.Vendeur,
                    Client = v.ClientNom,
                    TotalTTC = v.MontantTTC,
                    Lignes = new List<LigneRetourDto>()
                };

                foreach (var l in lignes)
                {
                    int dejaRetourne;
                    deja.TryGetValue(l.Sku, out dejaRetourne);

                    dto.Lignes.Add(new LigneRetourDto
                    {
                        Sku = l.Sku,
                        Article = l.Article,
                        Taille = l.Taille,
                        Couleur = l.Couleur,
                        QuantiteVendue = l.Quantite,
                        DejaRetournee = dejaRetourne,
                        PrixPaye = PrixPaye(l.PrixUnitaire, l.Quantite, l.Remise),
                        QuantiteRetour = 0,
                        Revendable = true
                    });
                }

                if (dto.Lignes.All(l => l.Retournable <= 0))
                {
                    erreur = "Tous les articles de cette vente ont déjà été retournés.";
                    return null;
                }
                return dto;
            }
        }

        private class LigneCalculee
        {
            public LigneRetourDto Ligne;
            public decimal PrixPaye;
        }

        public ResultatRetour Valider(int numeroVente, IList<LigneRetourDto> lignes, string motif)
        {
            if (Session.Utilisateur == null) return ResultatRetour.Erreur("Aucun utilisateur connecté.");
            if (string.IsNullOrWhiteSpace(motif)) return ResultatRetour.Erreur("Indiquez le motif du retour.");

            var choisies = (lignes ?? new List<LigneRetourDto>()).Where(l => l.QuantiteRetour > 0).ToList();
            if (choisies.Count == 0) return ResultatRetour.Erreur("Saisissez une quantité à retourner sur au moins une ligne.");

            using (var db = new BoutiqueStockDbEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    DateTime maintenant = DateTime.Now;

                    var statut = db.Ventes.Where(x => x.NumeroVente == numeroVente).Select(x => x.Statut).FirstOrDefault();
                    if (statut != "Validee") return ResultatRetour.Erreur("Cette vente n'existe pas ou est annulée.");

                    // 1) Tout est revérifié côté serveur : quantités retournables et prix payé
                    var calculees = new List<LigneCalculee>();
                    foreach (var l in choisies)
                    {
                        string sku = l.Sku;
                        var lv = db.Set<LigneVente>()
                            .Where(x => x.NumeroVente == numeroVente && x.Sku == sku)
                            .Select(x => new { x.Quantite, x.PrixUnitaire, x.Remise })
                            .FirstOrDefault();
                        if (lv == null) return ResultatRetour.Erreur("La ligne " + sku + " ne fait pas partie de cette vente.");

                        int deja = db.Set<LigneRetour>()
                            .Where(x => x.NumeroVente == numeroVente && x.Sku == sku)
                            .Sum(x => (int?)x.Quantite) ?? 0;

                        int retournable = lv.Quantite - deja;
                        if (l.QuantiteRetour > retournable)
                            return ResultatRetour.Erreur("Quantité trop élevée pour " + l.Article + " : " + retournable + " retournable(s).");

                        calculees.Add(new LigneCalculee
                        {
                            Ligne = l,
                            PrixPaye = PrixPaye(lv.PrixUnitaire, lv.Quantite, lv.Remise)
                        });
                    }

                    decimal total = calculees.Sum(c => c.PrixPaye * c.Ligne.QuantiteRetour);

                    // 2) Le retour
                    var retour = new Retour
                    {
                        DateRetour = maintenant,
                        Motif = motif.Trim(),
                        TotalRembourse = total
                    };
                    db.Set<Retour>().Add(retour);
                    db.SaveChanges();

                    // 3) Les lignes et les mouvements de stock
                    foreach (var c in calculees)
                    {
                        var l = c.Ligne;
                        string motifMvt = "Retour n°" + retour.IdRetour + " (vente n°" + numeroVente + ")";

                        db.Set<LigneRetour>().Add(new LigneRetour
                        {
                            IdRetour = retour.IdRetour,
                            NumeroVente = numeroVente,
                            Sku = l.Sku,
                            Quantite = l.QuantiteRetour,
                            PrixRembourse = c.PrixPaye
                        });

                        if (l.Revendable)
                        {
                            db.Database.ExecuteSqlCommand(
                                "UPDATE Variante SET QuantiteStock = QuantiteStock + {0} WHERE Sku = {1}",
                                l.QuantiteRetour, l.Sku);
                            int apres = db.Database
                                .SqlQuery<int>("SELECT QuantiteStock FROM Variante WHERE Sku = {0}", l.Sku)
                                .Single();

                            db.Set<MouvementStock>().Add(NouveauMouvement(maintenant, "Retour", l.QuantiteRetour, apres, motifMvt, l.Sku));
                        }
                        else
                        {
                            // Article abîmé : il rentre puis sort aussitôt. Le stock net ne change pas, la trace est conservée.
                            int actuel = db.Database
                                .SqlQuery<int>("SELECT QuantiteStock FROM Variante WHERE Sku = {0}", l.Sku)
                                .Single();

                            db.Set<MouvementStock>().Add(NouveauMouvement(maintenant, "Retour", l.QuantiteRetour, actuel + l.QuantiteRetour, motifMvt, l.Sku));
                            db.Set<MouvementStock>().Add(NouveauMouvement(maintenant, "Casse", -l.QuantiteRetour, actuel, "Casse : article retourné non revendable (retour n°" + retour.IdRetour + ", vente n°" + numeroVente + ")", l.Sku));
                        }
                    }

                    db.SaveChanges();
                    tx.Commit();

                    return new ResultatRetour
                    {
                        Succes = true,
                        Message = "Retour n°" + retour.IdRetour + " enregistré.",
                        IdRetour = retour.IdRetour,
                        Date = maintenant,
                        Total = total
                    };
                }
                catch (Exception ex)
                {
                    return ResultatRetour.Erreur("Erreur : " + Outils.MessageProfond(ex));
                }
            }
        }

        private static MouvementStock NouveauMouvement(DateTime date, string type, int quantite, int stockApres, string motif, string sku)
        {
            return new MouvementStock
            {
                DateMouvement = date,
                TypeMouvement = type,
                Quantite = quantite,
                StockApres = stockApres,
                Motif = motif,
                Sku = sku,
                IdUtilisateur = Session.Utilisateur.IdUtilisateur
            };
        }

        public List<RetourListeDto> GetHistorique()
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                var retours = db.Set<Retour>()
                    .OrderByDescending(r => r.IdRetour)
                    .Take(200)
                    .Select(r => new { r.IdRetour, r.DateRetour, r.Motif, r.TotalRembourse })
                    .ToList();

                var lignes = db.Set<LigneRetour>()
                    .Select(l => new { l.IdRetour, l.NumeroVente, l.Quantite })
                    .ToList();

                var liste = new List<RetourListeDto>();
                foreach (var r in retours)
                {
                    var siennes = lignes.Where(l => l.IdRetour == r.IdRetour).ToList();
                    liste.Add(new RetourListeDto
                    {
                        IdRetour = r.IdRetour,
                        Date = r.DateRetour,
                        Ventes = string.Join(", ", siennes.Select(l => l.NumeroVente).Distinct().OrderBy(n => n)),
                        Pieces = siennes.Sum(l => l.Quantite),
                        Motif = r.Motif,
                        Total = r.TotalRembourse
                    });
                }
                return liste;
            }
        }
    }
}
