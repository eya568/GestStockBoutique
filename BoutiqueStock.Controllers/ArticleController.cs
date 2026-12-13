using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Entity.Infrastructure;
using System.Linq;
using BoutiqueStock.Data;

namespace BoutiqueStock.Controllers
{
    public class CategorieDto
    {
        public string CodeCateg { get; set; }
        public string DesignationCateg { get; set; }
    }

    public class ArticleDto
    {
        [DisplayName("Code")] public string CodeArticle { get; set; }
        [DisplayName("Désignation")] public string Designation { get; set; }
        public string Marque { get; set; }
        [Browsable(false)] public string CodeCateg { get; set; }
        [DisplayName("Catégorie")] public string Categorie { get; set; }
        [DisplayName("Prix de vente")] public decimal? PrixVente { get; set; }
        [DisplayName("TVA")] public decimal TauxTVA { get; set; }
        [DisplayName("Stock")] public int StockTotal { get; set; }
        public bool Actif { get; set; }
    }

    public class ArticleController
    {
        public List<CategorieDto> GetCategories()
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                return db.Categories
                    .OrderBy(c => c.DesignationCateg)
                    .Select(c => new CategorieDto
                    {
                        CodeCateg = c.CodeCateg,
                        DesignationCateg = c.DesignationCateg
                    })
                    .ToList();
            }
        }

        public List<ArticleDto> GetAll(string recherche)
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                var q = db.Articles.AsQueryable();

                if (!string.IsNullOrWhiteSpace(recherche))
                {
                    string r = recherche.Trim();
                    q = q.Where(a => a.CodeArticle.Contains(r)
                                  || a.Designation.Contains(r)
                                  || (a.Marque != null && a.Marque.Contains(r)));
                }

                var liste = q.OrderBy(a => a.CodeArticle)
                    .Select(a => new ArticleDto
                    {
                        CodeArticle = a.CodeArticle,
                        Designation = a.Designation,
                        Marque = a.Marque,
                        TauxTVA = a.TauxTVA,
                        CodeCateg = a.CodeCateg,
                        Categorie = a.Categorie.DesignationCateg,
                        StockTotal = a.Variantes.Sum(v => (int?)v.QuantiteStock) ?? 0,
                        Actif = a.Actif
                    })
                    .ToList();

                // Prix de vente actuel : dernière ligne de l'historique dont la date d'effet est passée
                DateTime maintenant = DateTime.Now;
                var prix = db.Set<HistoriquePrix>()
                    .Where(h => h.DateEffet <= maintenant)
                    .Select(h => new { h.CodeArticle, h.PrixVente, h.DateEffet })
                    .ToList()
                    .GroupBy(h => h.CodeArticle)
                    .ToDictionary(g => g.Key, g => g.OrderByDescending(h => h.DateEffet).First().PrixVente);

                foreach (var a in liste)
                {
                    decimal p;
                    if (prix.TryGetValue(a.CodeArticle, out p)) a.PrixVente = p;
                }

                return liste;
            }
        }

        private static string Valider(ArticleDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.CodeArticle) || string.IsNullOrWhiteSpace(dto.Designation))
                return "Le code et la désignation sont obligatoires.";
            if (dto.TauxTVA < 0 || dto.TauxTVA >= 1)
                return "TVA invalide : saisissez une fraction entre 0 et 1 (ex : 0,19).";
            if (string.IsNullOrEmpty(dto.CodeCateg))
                return "Choisissez une catégorie.";
            return null;
        }

        public Resultat Ajouter(ArticleDto dto)
        {
            string erreur = Valider(dto);
            if (erreur != null) return Resultat.Erreur(erreur);

            using (var db = new BoutiqueStockDbEntities())
            {
                string code = dto.CodeArticle.Trim().ToUpperInvariant();
                if (db.Articles.Any(a => a.CodeArticle == code))
                    return Resultat.Erreur("Ce code article existe déjà.");

                db.Articles.Add(new Article
                {
                    CodeArticle = code,
                    Designation = dto.Designation.Trim(),
                    Marque = string.IsNullOrWhiteSpace(dto.Marque) ? null : dto.Marque.Trim(),
                    TauxTVA = dto.TauxTVA,
                    CodeCateg = dto.CodeCateg.Trim().ToUpperInvariant(),
                    Actif = dto.Actif
                });
                db.SaveChanges();
                return Resultat.Ok("Article ajouté. Ajoutez maintenant ses variantes et son prix.");
            }
        }

        public Resultat Modifier(ArticleDto dto)
        {
            string erreur = Valider(dto);
            if (erreur != null) return Resultat.Erreur(erreur);

            using (var db = new BoutiqueStockDbEntities())
            {
                var article = db.Articles.Find(dto.CodeArticle.Trim().ToUpperInvariant());
                if (article == null) return Resultat.Erreur("Article introuvable.");

                article.Designation = dto.Designation.Trim();
                article.Marque = string.IsNullOrWhiteSpace(dto.Marque) ? null : dto.Marque.Trim();
                article.TauxTVA = dto.TauxTVA;
                article.CodeCateg = dto.CodeCateg.Trim().ToUpperInvariant();
                article.Actif = dto.Actif;
                db.SaveChanges();
                return Resultat.Ok("Article modifié.");
            }
        }

        public Resultat Supprimer(string codeArticle)
        {
            try
            {
                using (var db = new BoutiqueStockDbEntities())
                {
                    var article = db.Articles.Find(codeArticle);
                    if (article == null) return Resultat.Erreur("Article introuvable.");

                    db.Articles.Remove(article);
                    db.SaveChanges();
                    return Resultat.Ok("Article supprimé.");
                }
            }
            catch (DbUpdateException)
            {
                // Déjà utilisé (variantes, prix, ventes...) : on garde l'historique et on désactive.
                using (var db = new BoutiqueStockDbEntities())
                {
                    var article = db.Articles.Find(codeArticle);
                    article.Actif = false;
                    db.SaveChanges();
                    return Resultat.Ok("Article déjà utilisé : il a été désactivé au lieu d'être supprimé.");
                }
            }
        }
    }
}
