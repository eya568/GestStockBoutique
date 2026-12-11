using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Entity.Infrastructure;
using System.Linq;
using BoutiqueStock.Data;

namespace BoutiqueStock.Controllers
{
    public class CategorieGestionDto
    {
        [DisplayName("Code")] public string CodeCateg { get; set; }
        [DisplayName("Désignation")] public string DesignationCateg { get; set; }
        [DisplayName("Articles")] public int NbArticles { get; set; }
    }

    public class CategorieController
    {
        public List<CategorieGestionDto> GetAll(string recherche)
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                var q = db.Set<Categorie>().AsQueryable();
                if (!string.IsNullOrWhiteSpace(recherche))
                {
                    string r = recherche.Trim();
                    q = q.Where(c => c.CodeCateg.Contains(r) || c.DesignationCateg.Contains(r));
                }

                var categories = q.OrderBy(c => c.DesignationCateg)
                    .Select(c => new { c.CodeCateg, c.DesignationCateg })
                    .ToList();

                var nombres = db.Set<Article>()
                    .GroupBy(a => a.CodeCateg)
                    .Select(g => new { Code = g.Key, N = g.Count() })
                    .ToList()
                    .ToDictionary(x => x.Code, x => x.N);

                return categories.Select(c =>
                {
                    int n;
                    nombres.TryGetValue(c.CodeCateg, out n);
                    return new CategorieGestionDto { CodeCateg = c.CodeCateg, DesignationCateg = c.DesignationCateg, NbArticles = n };
                }).ToList();
            }
        }

        private static string Valider(CategorieGestionDto d)
        {
            if (string.IsNullOrWhiteSpace(d.CodeCateg) || string.IsNullOrWhiteSpace(d.DesignationCateg))
                return "Le code et la désignation sont obligatoires.";
            return null;
        }

        public Resultat Ajouter(CategorieGestionDto d)
        {
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");
            string erreur = Valider(d);
            if (erreur != null) return Resultat.Erreur(erreur);

            using (var db = new BoutiqueStockDbEntities())
            {
                string code = d.CodeCateg.Trim().ToUpperInvariant();
                if (db.Set<Categorie>().Any(c => c.CodeCateg == code))
                    return Resultat.Erreur("Ce code catégorie existe déjà.");

                db.Set<Categorie>().Add(new Categorie { CodeCateg = code, DesignationCateg = d.DesignationCateg.Trim() });
                db.SaveChanges();
                return Resultat.Ok("Catégorie ajoutée.");
            }
        }

        public Resultat Modifier(CategorieGestionDto d)
        {
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");
            string erreur = Valider(d);
            if (erreur != null) return Resultat.Erreur(erreur);

            using (var db = new BoutiqueStockDbEntities())
            {
                var c = db.Set<Categorie>().Find(d.CodeCateg.Trim().ToUpperInvariant());
                if (c == null) return Resultat.Erreur("Catégorie introuvable.");

                c.DesignationCateg = d.DesignationCateg.Trim();
                db.SaveChanges();
                return Resultat.Ok("Catégorie modifiée.");
            }
        }

        public Resultat Supprimer(CategorieGestionDto d)
        {
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");
            try
            {
                using (var db = new BoutiqueStockDbEntities())
                {
                    string code = d.CodeCateg;
                    int n = db.Set<Article>().Count(a => a.CodeCateg == code);
                    if (n > 0)
                        return Resultat.Erreur("Cette catégorie contient " + n + " article(s) : déplacez-les ou supprimez-les d'abord.");

                    var c = db.Set<Categorie>().Find(code);
                    if (c == null) return Resultat.Erreur("Catégorie introuvable.");
                    db.Set<Categorie>().Remove(c);
                    db.SaveChanges();
                    return Resultat.Ok("Catégorie supprimée.");
                }
            }
            catch (DbUpdateException)
            {
                return Resultat.Erreur("Cette catégorie est utilisée : suppression impossible.");
            }
        }
    }
}
