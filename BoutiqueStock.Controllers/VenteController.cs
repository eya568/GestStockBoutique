using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using BoutiqueStock.Data;

namespace BoutiqueStock.Controllers
{
    /// <summary>Une ligne du panier (avant validation de la vente).</summary>
    public class LignePanierDto
    {
        [DisplayName("SKU"), ReadOnly(true)] public string Sku { get; set; }
        [ReadOnly(true)] public string Article { get; set; }
        [ReadOnly(true)] public string Taille { get; set; }
        [ReadOnly(true)] public string Couleur { get; set; }
        [DisplayName("Prix TTC"), ReadOnly(true)] public decimal PrixUnitaire { get; set; }
        [DisplayName("Qté")] public int Quantite { get; set; }
        [DisplayName("Remise (montant)")] public decimal Remise { get; set; }
        [DisplayName("Total TTC")] public decimal TotalTTC { get { return PrixUnitaire * Quantite - Remise; } }
        [DisplayName("Dispo"), ReadOnly(true)] public int StockDisponible { get; set; }
        [Browsable(false)] public decimal TauxTVA { get; set; }
    }

    public class ClientChoixDto
    {
        public string Code { get; set; }
        public string Libelle { get; set; }
    }

    public class TotauxDto
    {
        public decimal HT { get; set; }
        public decimal TVA { get; set; }
        public decimal TTC { get; set; }
    }

    public class ResultatVente
    {
        public bool Succes { get; set; }
        public string Message { get; set; }
        public int NumeroVente { get; set; }
        public DateTime Date { get; set; }
        public TotauxDto Totaux { get; set; }

        public static ResultatVente Erreur(string message)
        {
            return new ResultatVente { Succes = false, Message = message };
        }
    }

    public class VenteController
    {
        public static readonly string[] ModesPaiement = { "Espèces", "Carte bancaire", "Chèque", "Virement" };

        // ------------------------------------------------------------------
        // Lectures pour l'écran de caisse
        // ------------------------------------------------------------------
        public List<ClientChoixDto> GetClients()
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                var liste = db.Clients
                    .OrderBy(c => c.Nom).ThenBy(c => c.Prenom)
                    .Select(c => new ClientChoixDto { Code = c.CodeClient, Libelle = c.Nom + " " + c.Prenom })
                    .ToList();

                liste.Insert(0, new ClientChoixDto { Code = "", Libelle = "Client de passage" });
                return liste;
            }
        }

        /// <summary>SKU des variantes vendables (pour l'auto-complétion de la zone de saisie).</summary>
        public List<string> GetSkusVendables()
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                return db.Variantes
                    .Where(v => v.Actif && v.Article.Actif && v.QuantiteStock > 0)
                    .OrderBy(v => v.Sku)
                    .Select(v => v.Sku)
                    .ToList();
            }
        }

        /// <summary>Retrouve une variante par SKU ou code-barres et prépare sa ligne de panier.</summary>
        public LignePanierDto TrouverVariante(string saisie, out string erreur)
        {
            erreur = null;
            if (string.IsNullOrWhiteSpace(saisie))
            {
                erreur = "Saisissez un SKU ou un code-barres.";
                return null;
            }
            string code = saisie.Trim();

            using (var db = new BoutiqueStockDbEntities())
            {
                var v = db.Variantes
                    .Where(x => x.Sku == code || x.CodeBarre == code)
                    .Select(x => new
                    {
                        x.Sku,
                        x.CodeArticle,
                        x.Taille,
                        x.Couleur,
                        x.QuantiteStock,
                        x.Actif,
                        Designation = x.Article.Designation,
                        TauxTVA = x.Article.TauxTVA,
                        ArticleActif = x.Article.Actif
                    })
                    .FirstOrDefault();

                if (v == null)
                {
                    erreur = "Aucune variante trouvée pour « " + code + " ».";
                    return null;
                }
                if (!v.Actif || !v.ArticleActif)
                {
                    erreur = "Cette variante n'est plus en vente.";
                    return null;
                }
                if (v.QuantiteStock <= 0)
                {
                    erreur = "Rupture de stock : " + v.Designation + " (" + v.Taille + ", " + v.Couleur + ").";
                    return null;
                }

                decimal? prix = PrixActuel(db, v.CodeArticle, DateTime.Now);
                if (prix == null)
                {
                    erreur = "Aucun prix défini pour cet article : demandez à un gestionnaire de le définir.";
                    return null;
                }

                return new LignePanierDto
                {
                    Sku = v.Sku,
                    Article = v.Designation,
                    Taille = v.Taille,
                    Couleur = v.Couleur,
                    PrixUnitaire = prix.Value,
                    Quantite = 1,
                    Remise = 0m,
                    StockDisponible = v.QuantiteStock,
                    TauxTVA = v.TauxTVA
                };
            }
        }

        // ------------------------------------------------------------------
        // Calculs
        // ------------------------------------------------------------------

        /// <summary>
        /// Le prix de vente est un prix TTC. Pour chaque ligne :
        /// HT = (prix x quantité - remise) / (1 + taux de TVA), arrondi à 2 décimales ; TVA = TTC - HT.
        /// </summary>
        public TotauxDto CalculerTotaux(IEnumerable<LignePanierDto> lignes)
        {
            var t = new TotauxDto();
            foreach (var l in lignes)
            {
                decimal ttc = l.PrixUnitaire * l.Quantite - l.Remise;
                decimal ht = Math.Round(ttc / (1 + l.TauxTVA), 2, MidpointRounding.AwayFromZero);
                t.HT += ht;
                t.TVA += ttc - ht;
                t.TTC += ttc;
            }
            return t;
        }

        // ------------------------------------------------------------------
        // Validation de la vente : UNE transaction
        // ------------------------------------------------------------------
        public ResultatVente Valider(IList<LignePanierDto> lignes, string codeClient, string modePaiement)
        {
            if (Session.Utilisateur == null) return ResultatVente.Erreur("Aucun utilisateur connecté.");
            if (lignes == null || lignes.Count == 0) return ResultatVente.Erreur("Le panier est vide.");
            if (string.IsNullOrWhiteSpace(modePaiement)) return ResultatVente.Erreur("Choisissez un mode de paiement.");

            foreach (var l in lignes)
            {
                if (l.Quantite < 1)
                    return ResultatVente.Erreur("Quantité invalide pour " + l.Article + ".");
                if (l.Remise < 0 || l.Remise > l.PrixUnitaire * l.Quantite)
                    return ResultatVente.Erreur("Remise invalide pour " + l.Article + ".");
            }
            if (lignes.GroupBy(l => l.Sku).Any(g => g.Count() > 1))
                return ResultatVente.Erreur("Une même variante apparaît deux fois dans le panier.");

            using (var db = new BoutiqueStockDbEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    DateTime maintenant = DateTime.Now;
                    var tauxParSku = new Dictionary<string, decimal>();

                    // 1) On revérifie tout côté serveur : on ne fait pas confiance à l'écran.
                    foreach (var l in lignes)
                    {
                        string sku = l.Sku;
                        var v = db.Variantes
                            .Where(x => x.Sku == sku)
                            .Select(x => new
                            {
                                x.CodeArticle,
                                x.Actif,
                                ArticleActif = x.Article.Actif,
                                TauxTVA = x.Article.TauxTVA
                            })
                            .FirstOrDefault();

                        if (v == null || !v.Actif || !v.ArticleActif)
                            return ResultatVente.Erreur(l.Article + " (" + l.Taille + ", " + l.Couleur + ") n'est plus en vente.");

                        decimal? prix = PrixActuel(db, v.CodeArticle, maintenant);
                        if (prix == null)
                            return ResultatVente.Erreur("Aucun prix défini pour " + l.Article + ".");
                        if (prix.Value != l.PrixUnitaire)
                            return ResultatVente.Erreur("Le prix de " + l.Article + " vient de changer : retirez la ligne et ajoutez-la à nouveau.");

                        tauxParSku[sku] = v.TauxTVA;
                    }

                    // 2) Totaux calculés avec les taux de TVA de la base
                    var t = new TotauxDto();
                    foreach (var l in lignes)
                    {
                        decimal ttc = l.PrixUnitaire * l.Quantite - l.Remise;
                        decimal ht = Math.Round(ttc / (1 + tauxParSku[l.Sku]), 2, MidpointRounding.AwayFromZero);
                        t.HT += ht;
                        t.TVA += ttc - ht;
                        t.TTC += ttc;
                    }

                    // 3) La vente
                    var vente = new Vente
                    {
                        DateVente = maintenant,
                        ModePaiement = modePaiement,
                        MontantHT = t.HT,
                        MontantTVA = t.TVA,
                        MontantTTC = t.TTC,
                        Statut = "Validee",
                        CodeClient = string.IsNullOrEmpty(codeClient) ? null : codeClient,
                        IdUtilisateur = Session.Utilisateur.IdUtilisateur
                    };
                    db.Ventes.Add(vente);
                    db.SaveChanges();   // on obtient le numéro de vente

                    // 4) Les lignes (prix figé), le stock et les mouvements
                    foreach (var l in lignes)
                    {
                        // Mise à jour atomique : ne réussit que s'il reste assez de stock.
                        // Deux caisses ne peuvent donc jamais vendre la même dernière pièce.
                        int modifie = db.Database.ExecuteSqlCommand(
                            "UPDATE Variante SET QuantiteStock = QuantiteStock - {0} WHERE Sku = {1} AND QuantiteStock >= {0}",
                            l.Quantite, l.Sku);

                        if (modifie == 0)
                            return ResultatVente.Erreur("Stock insuffisant pour " + l.Article + " (" + l.Taille + ", " + l.Couleur
                                + ") : le stock vient de changer. Aucune vente n'a été enregistrée.");

                        int stockApres = db.Database
                            .SqlQuery<int>("SELECT QuantiteStock FROM Variante WHERE Sku = {0}", l.Sku)
                            .Single();

                        db.Set<LigneVente>().Add(new LigneVente
                        {
                            NumeroVente = vente.NumeroVente,
                            Sku = l.Sku,
                            Quantite = l.Quantite,
                            PrixUnitaire = l.PrixUnitaire,
                            Remise = l.Remise
                        });

                        db.Set<MouvementStock>().Add(new MouvementStock
                        {
                            DateMouvement = maintenant,
                            TypeMouvement = "Sortie",
                            Quantite = -l.Quantite,
                            StockApres = stockApres,
                            Motif = "Vente n°" + vente.NumeroVente,
                            Sku = l.Sku,
                            IdUtilisateur = Session.Utilisateur.IdUtilisateur
                        });
                    }

                    db.SaveChanges();
                    tx.Commit();

                    return new ResultatVente
                    {
                        Succes = true,
                        Message = "Vente enregistrée.",
                        NumeroVente = vente.NumeroVente,
                        Date = maintenant,
                        Totaux = t
                    };
                }
                catch (Exception ex)
                {
                    // pas de Commit : la transaction est annulée à la sortie du using
                    return ResultatVente.Erreur("Erreur lors de l'enregistrement : " + MessageProfond(ex));
                }
            }
        }

        // ------------------------------------------------------------------
        private static decimal? PrixActuel(BoutiqueStockDbEntities db, string codeArticle, DateTime maintenant)
        {
            return db.Set<HistoriquePrix>()
                .Where(h => h.CodeArticle == codeArticle && h.DateEffet <= maintenant)
                .OrderByDescending(h => h.DateEffet)
                .Select(h => (decimal?)h.PrixVente)
                .FirstOrDefault();
        }

        private static string MessageProfond(Exception ex)
        {
            while (ex.InnerException != null) ex = ex.InnerException;
            return ex.Message;
        }
    }
}
