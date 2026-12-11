using System;
using System.Linq;
using BoutiqueStock.Data;

namespace BoutiqueStock.Controllers
{
    /// <summary>Annulation d'une vente : la vente passe à "Annulee" et les articles non retournés reviennent en stock.</summary>
    public class VenteAnnulationController
    {
        public Resultat Annuler(int numeroVente, string motif)
        {
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");
            if (string.IsNullOrWhiteSpace(motif)) return Resultat.Erreur("Indiquez le motif de l'annulation.");

            using (var db = new BoutiqueStockDbEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    DateTime maintenant = DateTime.Now;

                    // Changement de statut atomique : impossible d'annuler deux fois la même vente
                    int modifie = db.Database.ExecuteSqlCommand(
                        "UPDATE Vente SET Statut = 'Annulee' WHERE NumeroVente = {0} AND Statut = 'Validee'", numeroVente);
                    if (modifie == 0) return Resultat.Erreur("Cette vente n'existe pas ou est déjà annulée.");

                    var lignes = db.Set<LigneVente>()
                        .Where(l => l.NumeroVente == numeroVente)
                        .Select(l => new { l.Sku, l.Quantite })
                        .ToList();

                    // Ce qui a déjà été rapporté par un retour client est déjà revenu en stock : on ne le remet pas deux fois
                    var dejaRetourne = db.Set<LigneRetour>()
                        .Where(l => l.NumeroVente == numeroVente)
                        .GroupBy(l => l.Sku)
                        .Select(g => new { Sku = g.Key, Qte = g.Sum(x => x.Quantite) })
                        .ToList()
                        .ToDictionary(x => x.Sku, x => x.Qte);

                    string motifMvt = "Annulation de la vente n°" + numeroVente + " : " + motif.Trim();
                    if (motifMvt.Length > 250) motifMvt = motifMvt.Substring(0, 250);

                    int pieces = 0;
                    foreach (var l in lignes)
                    {
                        int deja;
                        dejaRetourne.TryGetValue(l.Sku, out deja);
                        int aRemettre = l.Quantite - deja;
                        if (aRemettre <= 0) continue;

                        db.Database.ExecuteSqlCommand(
                            "UPDATE Variante SET QuantiteStock = QuantiteStock + {0} WHERE Sku = {1}", aRemettre, l.Sku);
                        int apres = db.Database
                            .SqlQuery<int>("SELECT QuantiteStock FROM Variante WHERE Sku = {0}", l.Sku)
                            .Single();

                        db.Set<MouvementStock>().Add(new MouvementStock
                        {
                            DateMouvement = maintenant,
                            TypeMouvement = "Retour",
                            Quantite = aRemettre,
                            StockApres = apres,
                            Motif = motifMvt,
                            Sku = l.Sku,
                            IdUtilisateur = Session.Utilisateur.IdUtilisateur
                        });
                        pieces += aRemettre;
                    }

                    db.SaveChanges();
                    tx.Commit();
                    return Resultat.Ok("Vente n°" + numeroVente + " annulée : " + pieces + " pièce(s) remise(s) en stock.");
                }
                catch (Exception ex)
                {
                    return Resultat.Erreur("Erreur : " + Outils.MessageProfond(ex));
                }
            }
        }
    }
}
