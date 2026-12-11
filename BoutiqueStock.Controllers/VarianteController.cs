using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Entity.Infrastructure;
using System.Linq;
using BoutiqueStock.Data;

namespace BoutiqueStock.Controllers
{
    public class VarianteDto
    {
        [DisplayName("SKU")] public string Sku { get; set; }
        [Browsable(false)] public string CodeArticle { get; set; }
        public string Taille { get; set; }
        public string Couleur { get; set; }
        [DisplayName("Code-barres")] public string CodeBarre { get; set; }
        public int Stock { get; set; }
        public int Seuil { get; set; }
        public bool Actif { get; set; }
        [Browsable(false)] public int StockInitial { get; set; }
    }

    public class VarianteController
    {
        public List<VarianteDto> GetByArticle(string codeArticle)
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                return db.Variantes
                    .Where(v => v.CodeArticle == codeArticle)
                    .OrderBy(v => v.Couleur).ThenBy(v => v.Taille)
                    .Select(v => new VarianteDto
                    {
                        Sku = v.Sku,
                        CodeArticle = v.CodeArticle,
                        Taille = v.Taille,
                        Couleur = v.Couleur,
                        CodeBarre = v.CodeBarre,
                        Stock = v.QuantiteStock,
                        Seuil = v.SeuilAlerte,
                        Actif = v.Actif
                    })
                    .ToList();
            }
        }

        private static string Valider(VarianteDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Sku)) return "Le SKU est obligatoire.";
            if (string.IsNullOrWhiteSpace(dto.Taille)) return "La taille est obligatoire.";
            if (string.IsNullOrWhiteSpace(dto.Couleur)) return "La couleur est obligatoire.";
            if (dto.Seuil < 0) return "Le seuil d'alerte ne peut pas être négatif.";
            if (dto.StockInitial < 0) return "Le stock initial ne peut pas être négatif.";
            return null;
        }

        public Resultat Ajouter(VarianteDto dto)
        {
            string erreur = Valider(dto);
            if (erreur != null) return Resultat.Erreur(erreur);
            if (Session.Utilisateur == null) return Resultat.Erreur("Aucun utilisateur connecté.");

            using (var db = new BoutiqueStockDbEntities())
            {
                string sku = dto.Sku.Trim();
                string taille = dto.Taille.Trim();
                string couleur = dto.Couleur.Trim();
                string barre = string.IsNullOrWhiteSpace(dto.CodeBarre) ? null : dto.CodeBarre.Trim();
                string codeArticle = dto.CodeArticle;

                if (db.Variantes.Any(v => v.Sku == sku))
                    return Resultat.Erreur("Ce SKU existe déjà.");
                if (db.Variantes.Any(v => v.CodeArticle == codeArticle && v.Taille == taille && v.Couleur == couleur))
                    return Resultat.Erreur("Cette combinaison taille / couleur existe déjà pour cet article.");
                if (barre != null && db.Variantes.Any(v => v.CodeBarre == barre))
                    return Resultat.Erreur("Ce code-barres est déjà utilisé.");

                db.Variantes.Add(new Variante
                {
                    Sku = sku,
                    CodeArticle = codeArticle,
                    CodeBarre = barre,
                    Taille = taille,
                    Couleur = couleur,
                    QuantiteStock = dto.StockInitial,
                    SeuilAlerte = dto.Seuil,
                    Actif = dto.Actif
                });

                // Le stock ne change jamais "dans le vide" : un stock initial = un mouvement d'entrée tracé.
                if (dto.StockInitial > 0)
                {
                    db.Set<MouvementStock>().Add(new MouvementStock
                    {
                        DateMouvement = DateTime.Now,
                        TypeMouvement = "Entree",
                        Quantite = dto.StockInitial,
                        StockApres = dto.StockInitial,
                        Motif = "Stock initial",
                        Sku = sku,
                        IdUtilisateur = Session.Utilisateur.IdUtilisateur
                    });
                }

                db.SaveChanges();   // une seule transaction : variante + mouvement
                return Resultat.Ok("Variante ajoutée.");
            }
        }

        public Resultat Modifier(VarianteDto dto)
        {
            string erreur = Valider(dto);
            if (erreur != null) return Resultat.Erreur(erreur);

            using (var db = new BoutiqueStockDbEntities())
            {
                string sku = dto.Sku.Trim();
                string taille = dto.Taille.Trim();
                string couleur = dto.Couleur.Trim();
                string barre = string.IsNullOrWhiteSpace(dto.CodeBarre) ? null : dto.CodeBarre.Trim();

                var variante = db.Variantes.Find(sku);
                if (variante == null) return Resultat.Erreur("Variante introuvable.");

                string codeArticle = variante.CodeArticle;
                if (db.Variantes.Any(v => v.Sku != sku && v.CodeArticle == codeArticle
                                          && v.Taille == taille && v.Couleur == couleur))
                    return Resultat.Erreur("Cette combinaison taille / couleur existe déjà pour cet article.");
                if (barre != null && db.Variantes.Any(v => v.Sku != sku && v.CodeBarre == barre))
                    return Resultat.Erreur("Ce code-barres est déjà utilisé.");

                variante.Taille = taille;
                variante.Couleur = couleur;
                variante.CodeBarre = barre;
                variante.SeuilAlerte = dto.Seuil;
                variante.Actif = dto.Actif;
                // QuantiteStock n'est volontairement PAS modifiable ici : seuls les mouvements changent le stock.

                db.SaveChanges();
                return Resultat.Ok("Variante modifiée.");
            }
        }

        public Resultat Supprimer(string sku)
        {
            try
            {
                using (var db = new BoutiqueStockDbEntities())
                {
                    var variante = db.Variantes.Find(sku);
                    if (variante == null) return Resultat.Erreur("Variante introuvable.");

                    db.Variantes.Remove(variante);
                    db.SaveChanges();
                    return Resultat.Ok("Variante supprimée.");
                }
            }
            catch (DbUpdateException)
            {
                // Elle a déjà des mouvements de stock / ventes : on garde l'historique et on la désactive.
                using (var db = new BoutiqueStockDbEntities())
                {
                    var variante = db.Variantes.Find(sku);
                    variante.Actif = false;
                    db.SaveChanges();
                    return Resultat.Ok("Variante déjà utilisée : elle a été désactivée au lieu d'être supprimée.");
                }
            }
        }
    }
}
