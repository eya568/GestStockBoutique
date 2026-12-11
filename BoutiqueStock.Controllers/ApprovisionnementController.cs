using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using BoutiqueStock.Data;

namespace BoutiqueStock.Controllers
{
    public class ApproListeDto
    {
        [DisplayName("N°")] public int NumeroAppro { get; set; }
        public DateTime Date { get; set; }
        public string Fournisseur { get; set; }
        [DisplayName("Statut")] public string StatutAffiche { get; set; }
        [DisplayName("Lignes")] public int NbLignes { get; set; }
        public decimal Total { get; set; }
        [DisplayName("Reçue le")] public DateTime? DateReception { get; set; }
        [Browsable(false)] public string Statut { get; set; }
    }

    public class LigneApproDto
    {
        [DisplayName("SKU"), ReadOnly(true)] public string Sku { get; set; }
        [ReadOnly(true)] public string Article { get; set; }
        [ReadOnly(true)] public string Taille { get; set; }
        [ReadOnly(true)] public string Couleur { get; set; }
        [DisplayName("Qté")] public int Quantite { get; set; }
        [DisplayName("Prix d'achat")] public decimal PrixAchat { get; set; }
        public decimal Total { get { return Quantite * PrixAchat; } }
    }

    public class ArticleChoixDto
    {
        public string Code { get; set; }
        public string Libelle { get; set; }
    }

    /// <summary>Création d'une nouvelle référence : article (si nouveau) + variante, avec un stock de 0.</summary>
    public class ReferenceDto
    {
        public bool NouvelArticle { get; set; }
        public string CodeArticle { get; set; }
        public string Designation { get; set; }
        public string Marque { get; set; }
        public string CodeCateg { get; set; }
        public decimal TauxTVA { get; set; }
        public decimal PrixVente { get; set; }
        public decimal PrixAchat { get; set; }
        public string Sku { get; set; }
        public string Taille { get; set; }
        public string Couleur { get; set; }
        public string CodeBarre { get; set; }
    }

    public class ApprovisionnementController
    {
        public const string Commandee = "Commandee";
        public const string Recue = "Recue";
        public const string Annulee = "Annulee";

        public static string Libelle(string statut)
        {
            switch (statut)
            {
                case Commandee: return "Commandée";
                case Recue: return "Reçue";
                case Annulee: return "Annulée";
                default: return statut;
            }
        }

        public List<ApproListeDto> GetAll(string statut)
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                var q = db.Set<Approvisionnement>().AsQueryable();
                if (!string.IsNullOrEmpty(statut)) q = q.Where(a => a.Statut == statut);

                var appros = q.OrderByDescending(a => a.NumeroAppro)
                    .Select(a => new
                    {
                        a.NumeroAppro,
                        a.DateAppro,
                        a.DateReception,
                        a.Statut,
                        Fournisseur = a.Fournisseur.RaisonSociale
                    })
                    .ToList();

                var totaux = db.Set<LigneAppro>()
                    .GroupBy(l => l.NumeroAppro)
                    .Select(g => new { Numero = g.Key, Nb = g.Count(), Total = g.Sum(x => x.Quantite * x.PrixAchat) })
                    .ToList()
                    .ToDictionary(x => x.Numero);

                var liste = new List<ApproListeDto>();
                foreach (var a in appros)
                {
                    int nb = 0;
                    decimal total = 0m;
                    var t = totaux.ContainsKey(a.NumeroAppro) ? totaux[a.NumeroAppro] : null;
                    if (t != null) { nb = t.Nb; total = t.Total; }

                    liste.Add(new ApproListeDto
                    {
                        NumeroAppro = a.NumeroAppro,
                        Date = a.DateAppro,
                        Fournisseur = a.Fournisseur,
                        Statut = a.Statut,
                        StatutAffiche = Libelle(a.Statut),
                        NbLignes = nb,
                        Total = total,
                        DateReception = a.DateReception
                    });
                }
                return liste;
            }
        }

        public List<LigneApproDto> GetLignes(int numeroAppro)
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                return db.Set<LigneAppro>()
                    .Where(l => l.NumeroAppro == numeroAppro)
                    .OrderBy(l => l.Sku)
                    .Select(l => new LigneApproDto
                    {
                        Sku = l.Sku,
                        Article = l.Variante.Article.Designation,
                        Taille = l.Variante.Taille,
                        Couleur = l.Variante.Couleur,
                        Quantite = l.Quantite,
                        PrixAchat = l.PrixAchat
                    })
                    .ToList();
            }
        }

        public List<string> GetSkus()
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                return db.Variantes
                    .Where(v => v.Actif && v.Article.Actif)
                    .OrderBy(v => v.Sku)
                    .Select(v => v.Sku)
                    .ToList();
            }
        }

        /// <summary>Retrouve une variante (SKU ou code-barres) et propose le dernier prix d'achat connu.</summary>
        public LigneApproDto TrouverVariante(string saisie, out string erreur)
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
                        x.Actif,
                        Designation = x.Article.Designation,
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
                    erreur = "Cette variante est inactive.";
                    return null;
                }

                DateTime maintenant = DateTime.Now;
                decimal prixAchat = db.Set<HistoriquePrix>()
                    .Where(h => h.CodeArticle == v.CodeArticle && h.DateEffet <= maintenant)
                    .OrderByDescending(h => h.DateEffet)
                    .Select(h => (decimal?)h.PrixAchat)
                    .FirstOrDefault() ?? 0m;

                return new LigneApproDto
                {
                    Sku = v.Sku,
                    Article = v.Designation,
                    Taille = v.Taille,
                    Couleur = v.Couleur,
                    Quantite = 1,
                    PrixAchat = prixAchat
                };
            }
        }

        public Resultat Creer(int idFournisseur, IList<LigneApproDto> lignes, out int numeroAppro)
        {
            numeroAppro = 0;
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");
            if (idFournisseur <= 0) return Resultat.Erreur("Choisissez un fournisseur.");
            if (lignes == null || lignes.Count == 0) return Resultat.Erreur("Ajoutez au moins une variante à la commande.");

            foreach (var l in lignes)
            {
                if (l.Quantite < 1) return Resultat.Erreur("Quantité invalide pour " + l.Sku + ".");
                if (l.PrixAchat < 0) return Resultat.Erreur("Prix d'achat invalide pour " + l.Sku + ".");
            }
            if (lignes.GroupBy(l => l.Sku).Any(g => g.Count() > 1))
                return Resultat.Erreur("Une même variante apparaît deux fois dans la commande.");

            using (var db = new BoutiqueStockDbEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    if (!db.Set<Fournisseur>().Any(f => f.IdFournisseur == idFournisseur))
                        return Resultat.Erreur("Fournisseur introuvable.");

                    var appro = new Approvisionnement
                    {
                        DateAppro = DateTime.Now,
                        Statut = Commandee,
                        IdFournisseur = idFournisseur
                    };
                    db.Set<Approvisionnement>().Add(appro);
                    db.SaveChanges();

                    foreach (var l in lignes)
                    {
                        db.Set<LigneAppro>().Add(new LigneAppro
                        {
                            NumeroAppro = appro.NumeroAppro,
                            Sku = l.Sku,
                            Quantite = l.Quantite,
                            PrixAchat = l.PrixAchat
                        });
                    }
                    db.SaveChanges();
                    tx.Commit();

                    numeroAppro = appro.NumeroAppro;
                    return Resultat.Ok("Commande n°" + appro.NumeroAppro + " enregistrée.");
                }
                catch (Exception ex)
                {
                    return Resultat.Erreur("Erreur : " + Outils.MessageProfond(ex));
                }
            }
        }

        /// <summary>Réception de la livraison : une entrée de stock par ligne, dans une seule transaction.</summary>
        public Resultat Receptionner(int numeroAppro)
        {
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");

            using (var db = new BoutiqueStockDbEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    DateTime maintenant = DateTime.Now;

                    // Changement de statut atomique : impossible de réceptionner deux fois la même commande
                    int modifie = db.Database.ExecuteSqlCommand(
                        "UPDATE Approvisionnement SET Statut = 'Recue', DateReception = {0} WHERE NumeroAppro = {1} AND Statut = 'Commandee'",
                        maintenant, numeroAppro);
                    if (modifie == 0)
                        return Resultat.Erreur("Cette commande n'est pas en attente de réception.");

                    var lignes = db.Set<LigneAppro>()
                        .Where(l => l.NumeroAppro == numeroAppro)
                        .Select(l => new { l.Sku, l.Quantite })
                        .ToList();

                    int pieces = 0;
                    foreach (var l in lignes)
                    {
                        db.Database.ExecuteSqlCommand(
                            "UPDATE Variante SET QuantiteStock = QuantiteStock + {0} WHERE Sku = {1}",
                            l.Quantite, l.Sku);

                        int stockApres = db.Database
                            .SqlQuery<int>("SELECT QuantiteStock FROM Variante WHERE Sku = {0}", l.Sku)
                            .Single();

                        db.Set<MouvementStock>().Add(new MouvementStock
                        {
                            DateMouvement = maintenant,
                            TypeMouvement = "Entree",
                            Quantite = l.Quantite,
                            StockApres = stockApres,
                            Motif = "Approvisionnement n°" + numeroAppro,
                            Sku = l.Sku,
                            IdUtilisateur = Session.Utilisateur.IdUtilisateur
                        });
                        pieces += l.Quantite;
                    }

                    db.SaveChanges();
                    tx.Commit();
                    return Resultat.Ok("Commande n°" + numeroAppro + " réceptionnée : " + pieces + " pièce(s) ajoutée(s) au stock.");
                }
                catch (Exception ex)
                {
                    return Resultat.Erreur("Erreur : " + Outils.MessageProfond(ex));
                }
            }
        }

        public int GetFournisseurId(int numeroAppro)
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                return db.Set<Approvisionnement>()
                    .Where(a => a.NumeroAppro == numeroAppro)
                    .Select(a => a.IdFournisseur)
                    .FirstOrDefault();
            }
        }

        public List<ArticleChoixDto> GetArticlesChoix()
        {
            using (var db = new BoutiqueStockDbEntities())
            {
                return db.Articles
                    .Where(a => a.Actif)
                    .OrderBy(a => a.Designation)
                    .Select(a => new ArticleChoixDto { Code = a.CodeArticle, Libelle = a.CodeArticle + " - " + a.Designation })
                    .ToList();
            }
        }

        /// <summary>Corrige une commande encore "Commandée" : fournisseur et lignes sont remplacés dans une seule transaction.</summary>
        public Resultat Modifier(int numeroAppro, int idFournisseur, IList<LigneApproDto> lignes)
        {
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");
            if (idFournisseur <= 0) return Resultat.Erreur("Choisissez un fournisseur.");
            if (lignes == null || lignes.Count == 0) return Resultat.Erreur("La commande doit contenir au moins une ligne (sinon annulez-la).");

            foreach (var l in lignes)
            {
                if (l.Quantite < 1) return Resultat.Erreur("Quantité invalide pour " + l.Sku + ".");
                if (l.PrixAchat < 0) return Resultat.Erreur("Prix d'achat invalide pour " + l.Sku + ".");
            }
            if (lignes.GroupBy(l => l.Sku).Any(g => g.Count() > 1))
                return Resultat.Erreur("Une même variante apparaît deux fois dans la commande.");

            using (var db = new BoutiqueStockDbEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    // Verrou + contrôle du statut en une seule instruction : si la commande vient d'être réceptionnée, rien ne change
                    int modifie = db.Database.ExecuteSqlCommand(
                        "UPDATE Approvisionnement SET IdFournisseur = {0} WHERE NumeroAppro = {1} AND Statut = 'Commandee'",
                        idFournisseur, numeroAppro);
                    if (modifie == 0)
                        return Resultat.Erreur("Seule une commande en attente peut être modifiée.");

                    db.Database.ExecuteSqlCommand("DELETE FROM LigneAppro WHERE NumeroAppro = {0}", numeroAppro);

                    foreach (var l in lignes)
                    {
                        db.Set<LigneAppro>().Add(new LigneAppro
                        {
                            NumeroAppro = numeroAppro,
                            Sku = l.Sku,
                            Quantite = l.Quantite,
                            PrixAchat = l.PrixAchat
                        });
                    }
                    db.SaveChanges();
                    tx.Commit();
                    return Resultat.Ok("Commande n°" + numeroAppro + " modifiée.");
                }
                catch (Exception ex)
                {
                    return Resultat.Erreur("Erreur : " + Outils.MessageProfond(ex));
                }
            }
        }

        /// <summary>
        /// Crée (dans une seule transaction) l'article s'il est nouveau, son prix, et la variante avec un stock de 0.
        /// La variante ne pourra pas être vendue tant que la commande n'est pas réceptionnée.
        /// </summary>
        public Resultat CreerReference(ReferenceDto d, out string sku)
        {
            sku = null;
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");

            string codeArticle = (d.CodeArticle ?? "").Trim();
            string skuSaisi = (d.Sku ?? "").Trim();
            string taille = (d.Taille ?? "").Trim();
            string couleur = (d.Couleur ?? "").Trim();
            string barre = string.IsNullOrWhiteSpace(d.CodeBarre) ? null : d.CodeBarre.Trim();

            if (codeArticle.Length == 0) return Resultat.Erreur("Choisissez ou saisissez un article.");
            if (skuSaisi.Length == 0 || taille.Length == 0 || couleur.Length == 0)
                return Resultat.Erreur("La taille, la couleur et le SKU sont obligatoires.");

            if (d.NouvelArticle)
            {
                if (string.IsNullOrWhiteSpace(d.Designation)) return Resultat.Erreur("La désignation de l'article est obligatoire.");
                if (string.IsNullOrEmpty(d.CodeCateg)) return Resultat.Erreur("Choisissez une catégorie.");
                if (d.TauxTVA < 0 || d.TauxTVA >= 1) return Resultat.Erreur("TVA invalide : saisissez une fraction (ex : 0,19).");
                if (d.PrixVente < 0 || d.PrixAchat < 0) return Resultat.Erreur("Les prix ne peuvent pas être négatifs.");
            }

            using (var db = new BoutiqueStockDbEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    bool existe = db.Set<Article>().Any(a => a.CodeArticle == codeArticle);
                    if (d.NouvelArticle)
                    {
                        if (existe) return Resultat.Erreur("Ce code article existe déjà : choisissez-le dans la liste.");

                        DateTime maintenant = DateTime.Now;
                        maintenant = maintenant.AddTicks(-(maintenant.Ticks % TimeSpan.TicksPerSecond));

                        db.Set<Article>().Add(new Article
                        {
                            CodeArticle = codeArticle,
                            Designation = d.Designation.Trim(),
                            Marque = string.IsNullOrWhiteSpace(d.Marque) ? null : d.Marque.Trim(),
                            TauxTVA = d.TauxTVA,
                            CodeCateg = d.CodeCateg,
                            Actif = true
                        });
                        db.Set<HistoriquePrix>().Add(new HistoriquePrix
                        {
                            CodeArticle = codeArticle,
                            PrixVente = d.PrixVente,
                            PrixAchat = d.PrixAchat,
                            DateEffet = maintenant
                        });
                    }
                    else if (!existe)
                    {
                        return Resultat.Erreur("Article introuvable.");
                    }

                    if (db.Variantes.Any(v => v.Sku == skuSaisi))
                        return Resultat.Erreur("Ce SKU existe déjà.");
                    if (db.Variantes.Any(v => v.CodeArticle == codeArticle && v.Taille == taille && v.Couleur == couleur))
                        return Resultat.Erreur("Cette combinaison taille / couleur existe déjà pour cet article.");
                    if (barre != null && db.Variantes.Any(v => v.CodeBarre == barre))
                        return Resultat.Erreur("Ce code-barres est déjà utilisé.");

                    db.Variantes.Add(new Variante
                    {
                        Sku = skuSaisi,
                        CodeArticle = codeArticle,
                        CodeBarre = barre,
                        Taille = taille,
                        Couleur = couleur,
                        QuantiteStock = 0,
                        SeuilAlerte = 3,
                        Actif = true
                    });

                    db.SaveChanges();
                    tx.Commit();

                    sku = skuSaisi;
                    return Resultat.Ok("Référence " + skuSaisi + " créée (stock 0).");
                }
                catch (Exception ex)
                {
                    return Resultat.Erreur("Erreur : " + Outils.MessageProfond(ex));
                }
            }
        }

        public Resultat Annuler(int numeroAppro)
        {
            if (!Session.AuMoins(Roles.Gestionnaire)) return Resultat.Erreur("Action réservée aux gestionnaires.");

            using (var db = new BoutiqueStockDbEntities())
            {
                int modifie = db.Database.ExecuteSqlCommand(
                    "UPDATE Approvisionnement SET Statut = 'Annulee' WHERE NumeroAppro = {0} AND Statut = 'Commandee'",
                    numeroAppro);
                return modifie == 0
                    ? Resultat.Erreur("Seule une commande en attente peut être annulée.")
                    : Resultat.Ok("Commande n°" + numeroAppro + " annulée.");
            }
        }
    }
}
