using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using BoutiqueStock.Data;

namespace BoutiqueStock.Controllers
{
    public class NiveauStockDto
    {
        [DisplayName("SKU")] public string Sku { get; set; }
        public string Article { get; set; }
        public string Taille { get; set; }
        public string Couleur { get; set; }
        public int Stock { get; set; }
        [DisplayName("Seuil d'alerte")] public int Seuil { get; set; }
        [DisplayName("État")] public string Etat { get; set; }
    }

    public class MouvementDto
    {
        public DateTime Date { get; set; }
        [DisplayName("SKU")] public string Sku { get; set; }
        public string Article { get; set; }
        public string Type { get; set; }
        [DisplayName("Quantité")] public int Quantite { get; set; }
        [DisplayName("Stock après")] public int StockApres { get; set; }
        public string Motif { get; set; }
        [DisplayName("Par")] public string Utilisateur { get; set; }
    }

    public class StockController
    {
        public static readonly string[] Types = { "Entree", "Sortie", "Retour", "Casse", "Ajustement" };

        public List<NiveauStockDto> GetNiveaux(string recherche, bool alertesSeulement)
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                var q = db.Variantes.Where(v => v.Actif && v.Article.Actif);

                if (!string.IsNullOrWhiteSpace(recherche))
                {
                    string r = recherche.Trim();
                    q = q.Where(v => v.Sku.Contains(r) || v.Article.Designation.Contains(r) || v.Couleur.Contains(r));
                }
                if (alertesSeulement)
                    q = q.Where(v => v.QuantiteStock <= v.SeuilAlerte);

                var liste = q.OrderBy(v => v.Article.Designation).ThenBy(v => v.Couleur).ThenBy(v => v.Taille)
                    .Select(v => new NiveauStockDto
                    {
                        Sku = v.Sku,
                        Article = v.Article.Designation,
                        Taille = v.Taille,
                        Couleur = v.Couleur,
                        Stock = v.QuantiteStock,
                        Seuil = v.SeuilAlerte
                    })
                    .ToList();

                foreach (var n in liste)
                    n.Etat = n.Stock <= 0 ? "Rupture" : (n.Stock <= n.Seuil ? "Alerte" : "OK");

                return liste;
            }
        }

        public static readonly string[] CausesCasse =
        {
            "Déchirée", "Tachée", "Défaut de fabrication", "Abîmée en rayon", "Autre"
        };

        /// <summary>Retire du stock des articles abîmés (hors retour client) et garde la cause dans le mouvement.</summary>
        public Resultat DeclarerCasse(string sku, int quantite, string cause, string detail)
        {
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");
            if (quantite < 1) return Resultat.Erreur("La quantité doit être d'au moins 1.");
            if (string.IsNullOrWhiteSpace(cause)) return Resultat.Erreur("Choisissez la cause de la casse.");

            string motif = "Casse : " + cause.Trim();
            if (!string.IsNullOrWhiteSpace(detail)) motif += " - " + detail.Trim();
            if (motif.Length > 250) motif = motif.Substring(0, 250);

            using (var db = new BoutiqueStockDbEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    // Ne réussit que s'il reste assez de pièces : le stock ne peut pas devenir négatif
                    int modifie = db.Database.ExecuteSqlCommand(
                        "UPDATE Variante SET QuantiteStock = QuantiteStock - {0} WHERE Sku = {1} AND QuantiteStock >= {0}",
                        quantite, sku);
                    if (modifie == 0) return Resultat.Erreur("Stock insuffisant pour retirer " + quantite + " pièce(s).");

                    int apres = db.Database
                        .SqlQuery<int>("SELECT QuantiteStock FROM Variante WHERE Sku = {0}", sku)
                        .Single();

                    db.Set<MouvementStock>().Add(new MouvementStock
                    {
                        DateMouvement = DateTime.Now,
                        TypeMouvement = "Casse",
                        Quantite = -quantite,
                        StockApres = apres,
                        Motif = motif,
                        Sku = sku,
                        IdUtilisateur = Session.Utilisateur.IdUtilisateur
                    });
                    db.SaveChanges();
                    tx.Commit();
                    return Resultat.Ok("Casse enregistrée : " + quantite + " pièce(s) retirée(s) du stock (reste " + apres + ").");
                }
                catch (Exception ex)
                {
                    return Resultat.Erreur("Erreur : " + Outils.MessageProfond(ex));
                }
            }
        }

        public List<MouvementDto> GetMouvements(string recherche, string type, int limite)
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                var q = db.Set<MouvementStock>().AsQueryable();

                if (!string.IsNullOrWhiteSpace(recherche))
                {
                    string r = recherche.Trim();
                    q = q.Where(m => m.Sku.Contains(r) || m.Variante.Article.Designation.Contains(r));
                }
                if (!string.IsNullOrEmpty(type))
                    q = q.Where(m => m.TypeMouvement == type);

                return q.OrderByDescending(m => m.IdMouvement)
                    .Take(limite)
                    .Select(m => new MouvementDto
                    {
                        Date = m.DateMouvement,
                        Sku = m.Sku,
                        Article = m.Variante.Article.Designation,
                        Type = m.TypeMouvement,
                        Quantite = m.Quantite,
                        StockApres = m.StockApres,
                        Motif = m.Motif,
                        Utilisateur = m.Utilisateur.Login
                    })
                    .ToList();
            }
        }
    }
}
