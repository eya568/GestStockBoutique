using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Entity.Infrastructure;
using System.Linq;
using BoutiqueStock.Data;

namespace BoutiqueStock.Controllers
{
    public class ClientDto
    {
        [DisplayName("Code")] public string CodeClient { get; set; }
        public string Nom { get; set; }
        [DisplayName("Prénom")] public string Prenom { get; set; }
        [DisplayName("Téléphone")] public string Telephone { get; set; }
        public string Email { get; set; }
    }

    public class ClientController
    {
        public List<ClientDto> GetAll(string recherche)
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                var q = db.Set<Client>().AsQueryable();
                if (!string.IsNullOrWhiteSpace(recherche))
                {
                    string r = recherche.Trim();
                    q = q.Where(c => c.CodeClient.Contains(r) || c.Nom.Contains(r) || c.Prenom.Contains(r)
                                  || (c.Telephone != null && c.Telephone.Contains(r)));
                }

                return q.OrderBy(c => c.Nom).ThenBy(c => c.Prenom)
                    .Select(c => new ClientDto
                    {
                        CodeClient = c.CodeClient,
                        Nom = c.Nom,
                        Prenom = c.Prenom,
                        Telephone = c.Telephone,
                        Email = c.Email
                    })
                    .ToList();
            }
        }

        private static string Valider(ClientDto d)
        {
            if (string.IsNullOrWhiteSpace(d.CodeClient) || string.IsNullOrWhiteSpace(d.Nom) || string.IsNullOrWhiteSpace(d.Prenom))
                return "Le code, le nom et le prénom sont obligatoires.";
            if (!string.IsNullOrWhiteSpace(d.Email) && !d.Email.Contains("@"))
                return "Adresse e-mail invalide.";
            return null;
        }

        private static string Nettoyer(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        }

        public Resultat Ajouter(ClientDto d)
        {
            string erreur = Valider(d);
            if (erreur != null) return Resultat.Erreur(erreur);

            using (var db = new BoutiqueStockDbEntities())
            {
                string code = d.CodeClient.Trim().ToUpperInvariant();
                if (db.Set<Client>().Any(c => c.CodeClient == code))
                    return Resultat.Erreur("Ce code client existe déjà.");

                db.Set<Client>().Add(new Client
                {
                    CodeClient = code,
                    Nom = d.Nom.Trim(),
                    Prenom = d.Prenom.Trim(),
                    Telephone = Nettoyer(d.Telephone),
                    Email = Nettoyer(d.Email)
                });
                db.SaveChanges();
                return Resultat.Ok("Client ajouté.");
            }
        }

        public Resultat Modifier(ClientDto d)
        {
            string erreur = Valider(d);
            if (erreur != null) return Resultat.Erreur(erreur);

            using (var db = new BoutiqueStockDbEntities())
            {
                var c = db.Set<Client>().Find(d.CodeClient.Trim().ToUpperInvariant());
                if (c == null) return Resultat.Erreur("Client introuvable.");

                c.Nom = d.Nom.Trim();
                c.Prenom = d.Prenom.Trim();
                c.Telephone = Nettoyer(d.Telephone);
                c.Email = Nettoyer(d.Email);
                db.SaveChanges();
                return Resultat.Ok("Client modifié.");
            }
        }

        public Resultat Supprimer(ClientDto d)
        {
            try
            {
                using (var db = new BoutiqueStockDbEntities())
                {
                    var c = db.Set<Client>().Find(d.CodeClient);
                    if (c == null) return Resultat.Erreur("Client introuvable.");
                    db.Set<Client>().Remove(c);
                    db.SaveChanges();
                    return Resultat.Ok("Client supprimé.");
                }
            }
            catch (DbUpdateException)
            {
                return Resultat.Erreur("Ce client a des ventes enregistrées : suppression impossible.");
            }
        }
    }
}
