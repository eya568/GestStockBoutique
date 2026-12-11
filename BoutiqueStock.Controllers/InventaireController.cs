using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using BoutiqueStock.Data;

namespace BoutiqueStock.Controllers
{
    public class InventaireListeDto
    {
        [DisplayName("N°")] public int Numero { get; set; }
        public DateTime Date { get; set; }
        public string Commentaire { get; set; }
        [DisplayName("Statut")] public string StatutAffiche { get; set; }
        [DisplayName("Lignes")] public int NbLignes { get; set; }
        [DisplayName("Écarts")] public int NbEcarts { get; set; }
        [Browsable(false)] public string Statut { get; set; }
    }

    public class LigneInventaireDto
    {
        [DisplayName("SKU"), ReadOnly(true)] public string Sku { get; set; }
        [ReadOnly(true)] public string Article { get; set; }
        [ReadOnly(true)] public string Taille { get; set; }
        [ReadOnly(true)] public string Couleur { get; set; }
        [DisplayName("Théorique"), ReadOnly(true)] public int Theorique { get; set; }
        [DisplayName("Compté")] public int? Physique { get; set; }
        [DisplayName("Écart")]
        public int? Ecart
        {
            get { return Physique.HasValue ? Physique.Value - Theorique : (int?)null; }
        }
    }

    public class InventaireController
    {
        public const string EnCours = "EnCours";
        public const string Valide = "Valide";

        public List<InventaireListeDto> GetAll()
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                var inventaires = db.Set<Inventaire>()
                    .OrderByDescending(i => i.NumeroInventaire)
                    .Select(i => new { i.NumeroInventaire, i.DateInventaire, i.Commentaire, i.Statut })
                    .ToList();

                var stats = db.Set<LigneInventaire>()
                    .GroupBy(l => l.NumeroInventaire)
                    .Select(g => new
                    {
                        Numero = g.Key,
                        Nb = g.Count(),
                        Ecarts = g.Count(x => x.QuantitePhysique != null && x.QuantitePhysique != x.QuantiteTheorique)
                    })
                    .ToList()
                    .ToDictionary(x => x.Numero);

                return inventaires.Select(i =>
                {
                    int nb = 0, ecarts = 0;
                    if (stats.ContainsKey(i.NumeroInventaire))
                    {
                        nb = stats[i.NumeroInventaire].Nb;
                        ecarts = stats[i.NumeroInventaire].Ecarts;
                    }
                    return new InventaireListeDto
                    {
                        Numero = i.NumeroInventaire,
                        Date = i.DateInventaire,
                        Commentaire = i.Commentaire,
                        Statut = i.Statut,
                        StatutAffiche = i.Statut == EnCours ? "En cours" : "Validé",
                        NbLignes = nb,
                        NbEcarts = ecarts
                    };
                }).ToList();
            }
        }

        public List<LigneInventaireDto> GetLignes(int numero)
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                return db.Set<LigneInventaire>()
                    .Where(l => l.NumeroInventaire == numero)
                    .OrderBy(l => l.Variante.Article.Designation).ThenBy(l => l.Variante.Couleur).ThenBy(l => l.Variante.Taille)
                    .Select(l => new LigneInventaireDto
                    {
                        Sku = l.Sku,
                        Article = l.Variante.Article.Designation,
                        Taille = l.Variante.Taille,
                        Couleur = l.Variante.Couleur,
                        Theorique = l.QuantiteTheorique,
                        Physique = l.QuantitePhysique
                    })
                    .ToList();
            }
        }

        /// <summary>Crée un inventaire et fige le stock théorique de chaque variante concernée.</summary>
        public Resultat Creer(string commentaire, string codeCateg)
        {
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");

            using (var db = new BoutiqueStockDbEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    var enCours = db.Set<Inventaire>().Where(i => i.Statut == EnCours)
                        .Select(i => (int?)i.NumeroInventaire).FirstOrDefault();
                    if (enCours != null)
                        return Resultat.Erreur("L'inventaire n°" + enCours + " est déjà en cours : validez-le ou abandonnez-le d'abord.");

                    bool tout = string.IsNullOrEmpty(codeCateg);
                    var variantes = db.Variantes
                        .Where(v => v.Actif && v.Article.Actif && (tout || v.Article.CodeCateg == codeCateg))
                        .Select(v => new { v.Sku, v.QuantiteStock })
                        .ToList();

                    if (variantes.Count == 0)
                        return Resultat.Erreur("Aucune variante à compter dans ce périmètre.");

                    var inv = new Inventaire
                    {
                        DateInventaire = DateTime.Now,
                        Commentaire = string.IsNullOrWhiteSpace(commentaire) ? null : commentaire.Trim(),
                        Statut = EnCours
                    };
                    db.Set<Inventaire>().Add(inv);
                    db.SaveChanges();

                    foreach (var v in variantes)
                    {
                        db.Set<LigneInventaire>().Add(new LigneInventaire
                        {
                            NumeroInventaire = inv.NumeroInventaire,
                            Sku = v.Sku,
                            QuantiteTheorique = v.QuantiteStock,
                            QuantitePhysique = null
                        });
                    }
                    db.SaveChanges();
                    tx.Commit();

                    return Resultat.Ok("Inventaire n°" + inv.NumeroInventaire + " créé : " + variantes.Count + " variante(s) à compter.");
                }
                catch (Exception ex)
                {
                    return Resultat.Erreur("Erreur : " + Outils.MessageProfond(ex));
                }
            }
        }

        public Resultat EnregistrerComptage(int numero, IList<LigneInventaireDto> lignes)
        {
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");
            if (lignes.Any(l => l.Physique.HasValue && l.Physique.Value < 0))
                return Resultat.Erreur("Une quantité comptée ne peut pas être négative.");

            using (var db = new BoutiqueStockDbEntities())
            {
                var inv = db.Set<Inventaire>().Find(numero);
                if (inv == null) return Resultat.Erreur("Inventaire introuvable.");
                if (inv.Statut != EnCours) return Resultat.Erreur("Cet inventaire est validé : il n'est plus modifiable.");

                var existantes = db.Set<LigneInventaire>().Where(l => l.NumeroInventaire == numero).ToList();
                foreach (var e in existantes)
                {
                    var dto = lignes.FirstOrDefault(l => l.Sku == e.Sku);
                    if (dto != null) e.QuantitePhysique = dto.Physique;
                }
                db.SaveChanges();
                return Resultat.Ok("Comptage enregistré.");
            }
        }

        /// <summary>
        /// Valide l'inventaire : un mouvement d'ajustement par écart, dans une seule transaction.
        /// L'ajustement est calculé par rapport au stock RÉEL au moment de la validation.
        /// </summary>
        public Resultat ValiderInventaire(int numero)
        {
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");

            using (var db = new BoutiqueStockDbEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    // Changement de statut atomique : impossible de valider deux fois
                    int modifie = db.Database.ExecuteSqlCommand(
                        "UPDATE Inventaire SET Statut = 'Valide' WHERE NumeroInventaire = {0} AND Statut = 'EnCours'", numero);
                    if (modifie == 0) return Resultat.Erreur("Cet inventaire est déjà validé ou introuvable.");

                    var lignes = db.Set<LigneInventaire>()
                        .Where(l => l.NumeroInventaire == numero)
                        .Select(l => new { l.Sku, l.QuantitePhysique })
                        .ToList();

                    int nonComptees = lignes.Count(l => l.QuantitePhysique == null);
                    if (nonComptees > 0)
                        return Resultat.Erreur(nonComptees + " variante(s) ne sont pas encore comptées.");

                    DateTime maintenant = DateTime.Now;
                    int ajustements = 0;

                    foreach (var l in lignes)
                    {
                        int physique = l.QuantitePhysique.Value;
                        int actuel = db.Database
                            .SqlQuery<int>("SELECT QuantiteStock FROM Variante WHERE Sku = {0}", l.Sku)
                            .Single();

                        int delta = physique - actuel;
                        if (delta == 0) continue;

                        db.Database.ExecuteSqlCommand(
                            "UPDATE Variante SET QuantiteStock = {0} WHERE Sku = {1}", physique, l.Sku);

                        db.Set<MouvementStock>().Add(new MouvementStock
                        {
                            DateMouvement = maintenant,
                            TypeMouvement = "Ajustement",
                            Quantite = delta,
                            StockApres = physique,
                            Motif = "Inventaire n°" + numero,
                            Sku = l.Sku,
                            IdUtilisateur = Session.Utilisateur.IdUtilisateur
                        });
                        ajustements++;
                    }

                    db.SaveChanges();
                    tx.Commit();
                    return Resultat.Ok("Inventaire n°" + numero + " validé : " + ajustements + " ajustement(s) de stock enregistré(s).");
                }
                catch (Exception ex)
                {
                    return Resultat.Erreur("Erreur : " + Outils.MessageProfond(ex));
                }
            }
        }

        public Resultat Abandonner(int numero)
        {
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");

            using (var db = new BoutiqueStockDbEntities())
            {
                var inv = db.Set<Inventaire>().Find(numero);
                if (inv == null) return Resultat.Erreur("Inventaire introuvable.");
                if (inv.Statut != EnCours) return Resultat.Erreur("Un inventaire validé ne peut pas être supprimé.");

                db.Set<Inventaire>().Remove(inv);   // les lignes sont supprimées en cascade par la base
                db.SaveChanges();
                return Resultat.Ok("Inventaire n°" + numero + " abandonné.");
            }
        }
    }
}
