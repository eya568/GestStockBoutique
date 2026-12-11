using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Entity.Infrastructure;
using System.Linq;
using BoutiqueStock.Data;

namespace BoutiqueStock.Controllers
{
    public class FournisseurDto
    {
        [DisplayName("N°")] public int IdFournisseur { get; set; }
        [DisplayName("Raison sociale")] public string RaisonSociale { get; set; }
        public string Adresse { get; set; }
        [DisplayName("Téléphone")] public string Telephone { get; set; }
        public string Email { get; set; }
    }

    public class FournisseurChoixDto
    {
        public int Id { get; set; }
        public string Libelle { get; set; }
    }

    public class FournisseurController
    {
        public List<FournisseurDto> GetAll(string recherche)
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                var q = db.Set<Fournisseur>().AsQueryable();
                if (!string.IsNullOrWhiteSpace(recherche))
                {
                    string r = recherche.Trim();
                    q = q.Where(f => f.RaisonSociale.Contains(r) || (f.Telephone != null && f.Telephone.Contains(r)));
                }

                return q.OrderBy(f => f.RaisonSociale)
                    .Select(f => new FournisseurDto
                    {
                        IdFournisseur = f.IdFournisseur,
                        RaisonSociale = f.RaisonSociale,
                        Adresse = f.Adresse,
                        Telephone = f.Telephone,
                        Email = f.Email
                    })
                    .ToList();
            }
        }

        public List<FournisseurChoixDto> GetChoix()
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                return db.Set<Fournisseur>()
                    .OrderBy(f => f.RaisonSociale)
                    .Select(f => new FournisseurChoixDto { Id = f.IdFournisseur, Libelle = f.RaisonSociale })
                    .ToList();
            }
        }

        private static string Valider(FournisseurDto d)
        {
            if (string.IsNullOrWhiteSpace(d.RaisonSociale)) return "La raison sociale est obligatoire.";
            if (!string.IsNullOrWhiteSpace(d.Email) && !d.Email.Contains("@")) return "Adresse e-mail invalide.";
            return null;
        }

        private static string Nettoyer(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        }

        public Resultat Ajouter(FournisseurDto d)
        {
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");
            string erreur = Valider(d);
            if (erreur != null) return Resultat.Erreur(erreur);

            using (var db = new BoutiqueStockDbEntities())
            {
                db.Set<Fournisseur>().Add(new Fournisseur
                {
                    RaisonSociale = d.RaisonSociale.Trim(),
                    Adresse = Nettoyer(d.Adresse),
                    Telephone = Nettoyer(d.Telephone),
                    Email = Nettoyer(d.Email)
                });
                db.SaveChanges();
                return Resultat.Ok("Fournisseur ajouté.");
            }
        }

        public Resultat Modifier(FournisseurDto d)
        {
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");
            string erreur = Valider(d);
            if (erreur != null) return Resultat.Erreur(erreur);

            using (var db = new BoutiqueStockDbEntities())
            {
                var f = db.Set<Fournisseur>().Find(d.IdFournisseur);
                if (f == null) return Resultat.Erreur("Fournisseur introuvable.");

                f.RaisonSociale = d.RaisonSociale.Trim();
                f.Adresse = Nettoyer(d.Adresse);
                f.Telephone = Nettoyer(d.Telephone);
                f.Email = Nettoyer(d.Email);
                db.SaveChanges();
                return Resultat.Ok("Fournisseur modifié.");
            }
        }

        public Resultat Supprimer(FournisseurDto d)
        {
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");
            try
            {
                using (var db = new BoutiqueStockDbEntities())
                {
                    var f = db.Set<Fournisseur>().Find(d.IdFournisseur);
                    if (f == null) return Resultat.Erreur("Fournisseur introuvable.");
                    db.Set<Fournisseur>().Remove(f);
                    db.SaveChanges();
                    return Resultat.Ok("Fournisseur supprimé.");
                }
            }
            catch (DbUpdateException)
            {
                return Resultat.Erreur("Ce fournisseur a des approvisionnements : suppression impossible.");
            }
        }
    }
}
