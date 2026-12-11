using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Entity.Infrastructure;
using System.Linq;
using BoutiqueStock.Data;

namespace BoutiqueStock.Controllers
{
    public class UtilisateurGestionDto
    {
        [DisplayName("N°")] public int IdUtilisateur { get; set; }
        [DisplayName("Identifiant")] public string Login { get; set; }
        [DisplayName("Rôle")] public string Role { get; set; }
        public bool Actif { get; set; }
        [Browsable(false)] public string MotDePasse { get; set; }
    }

    public class UtilisateurController
    {
        private const string DroitAdmin = "Action réservée à l'administrateur.";

        public List<UtilisateurGestionDto> GetAll(string recherche)
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                var q = db.Set<Utilisateur>().AsQueryable();
                if (!string.IsNullOrWhiteSpace(recherche))
                {
                    string r = recherche.Trim();
                    q = q.Where(u => u.Login.Contains(r) || u.Role.Contains(r));
                }

                return q.OrderBy(u => u.Login)
                    .Select(u => new UtilisateurGestionDto
                    {
                        IdUtilisateur = u.IdUtilisateur,
                        Login = u.Login,
                        Role = u.Role,
                        Actif = u.Actif
                    })
                    .ToList();
            }
        }

        private static string Valider(UtilisateurGestionDto d, bool motDePasseObligatoire)
        {
            if (string.IsNullOrWhiteSpace(d.Login)) return "L'identifiant est obligatoire.";
            if (!Roles.Tous.Contains(d.Role)) return "Choisissez un rôle valide.";
            if (motDePasseObligatoire && (d.MotDePasse == null || d.MotDePasse.Length < 6))
                return "Le mot de passe doit contenir au moins 6 caractères.";
            if (!motDePasseObligatoire && !string.IsNullOrEmpty(d.MotDePasse) && d.MotDePasse.Length < 6)
                return "Le nouveau mot de passe doit contenir au moins 6 caractères.";
            return null;
        }

        public Resultat Ajouter(UtilisateurGestionDto d)
        {
            if (!Session.AuMoins(Roles.Admin)) return Resultat.Erreur(DroitAdmin);
            string erreur = Valider(d, true);
            if (erreur != null) return Resultat.Erreur(erreur);

            using (var db = new BoutiqueStockDbEntities())
            {
                string login = d.Login.Trim();
                if (db.Set<Utilisateur>().Any(u => u.Login == login))
                    return Resultat.Erreur("Cet identifiant existe déjà.");

                db.Set<Utilisateur>().Add(new Utilisateur
                {
                    Login = login,
                    MotDePasseHash = AuthController.Hacher(d.MotDePasse),
                    Role = d.Role,
                    Actif = d.Actif
                });
                db.SaveChanges();
                return Resultat.Ok("Utilisateur ajouté.");
            }
        }

        public Resultat Modifier(UtilisateurGestionDto d)
        {
            if (!Session.AuMoins(Roles.Admin)) return Resultat.Erreur(DroitAdmin);
            string erreur = Valider(d, false);
            if (erreur != null) return Resultat.Erreur(erreur);

            using (var db = new BoutiqueStockDbEntities())
            {
                var u = db.Set<Utilisateur>().Find(d.IdUtilisateur);
                if (u == null) return Resultat.Erreur("Utilisateur introuvable.");

                string login = d.Login.Trim();
                if (db.Set<Utilisateur>().Any(x => x.Login == login && x.IdUtilisateur != d.IdUtilisateur))
                    return Resultat.Erreur("Cet identifiant existe déjà.");

                bool perdAdmin = u.Role == Roles.Admin && u.Actif && (d.Role != Roles.Admin || !d.Actif);
                if (perdAdmin)
                {
                    if (Session.Utilisateur != null && Session.Utilisateur.IdUtilisateur == u.IdUtilisateur)
                        return Resultat.Erreur("Vous ne pouvez pas retirer vos propres droits d'administrateur.");
                    if (!AutreAdminActif(db, u.IdUtilisateur))
                        return Resultat.Erreur("Il doit rester au moins un administrateur actif.");
                }

                u.Login = login;
                u.Role = d.Role;
                u.Actif = d.Actif;
                if (!string.IsNullOrEmpty(d.MotDePasse))
                    u.MotDePasseHash = AuthController.Hacher(d.MotDePasse);

                db.SaveChanges();
                return Resultat.Ok("Utilisateur modifié.");
            }
        }

        public Resultat Supprimer(UtilisateurGestionDto d)
        {
            if (!Session.AuMoins(Roles.Admin)) return Resultat.Erreur(DroitAdmin);
            if (Session.Utilisateur != null && Session.Utilisateur.IdUtilisateur == d.IdUtilisateur)
                return Resultat.Erreur("Vous ne pouvez pas supprimer votre propre compte.");

            using (var db = new BoutiqueStockDbEntities())
            {
                var u = db.Set<Utilisateur>().Find(d.IdUtilisateur);
                if (u == null) return Resultat.Erreur("Utilisateur introuvable.");

                if (u.Role == Roles.Admin && u.Actif && !AutreAdminActif(db, u.IdUtilisateur))
                    return Resultat.Erreur("Il doit rester au moins un administrateur actif.");
            }

            try
            {
                using (var db = new BoutiqueStockDbEntities())
                {
                    var u = db.Set<Utilisateur>().Find(d.IdUtilisateur);
                    db.Set<Utilisateur>().Remove(u);
                    db.SaveChanges();
                    return Resultat.Ok("Utilisateur supprimé.");
                }
            }
            catch (DbUpdateException)
            {
                // Il a déjà fait des ventes / mouvements : on garde l'historique et on désactive le compte.
                using (var db = new BoutiqueStockDbEntities())
                {
                    var u = db.Set<Utilisateur>().Find(d.IdUtilisateur);
                    u.Actif = false;
                    db.SaveChanges();
                    return Resultat.Ok("Utilisateur déjà utilisé : son compte a été désactivé au lieu d'être supprimé.");
                }
            }
        }

        private static bool AutreAdminActif(BoutiqueStockDbEntities db, int idExclu)
        {
            return db.Set<Utilisateur>().Any(x => x.Role == Roles.Admin && x.Actif && x.IdUtilisateur != idExclu);
        }
    }
}
