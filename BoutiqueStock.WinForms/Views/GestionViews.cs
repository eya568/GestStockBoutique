using System.Collections.Generic;
using System.Windows.Forms;
using BoutiqueStock.Controllers;
using BoutiqueStock.WinForms.UI;

namespace BoutiqueStock.WinForms.Views
{
    /// <summary>Les écrans de gestion simples (clients, fournisseurs, utilisateurs) : de la configuration, pas de code.</summary>
    public static class GestionViews
    {
        public static Control Categories()
        {
            var ctrl = new CategorieController();
            return new CrudView<CategorieGestionDto>(new CrudConfig<CategorieGestionDto>
            {
                TitreNouveau = "Nouvelle catégorie",
                TitreModification = "Modifier la catégorie",
                TexteRecherche = "Rechercher (code, désignation)",
                Pluriel = "catégories",
                Singulier = "cette catégorie",
                ProprieteCle = "CodeCateg",
                Champs = new List<ChampDef>
                {
                    new ChampDef { Propriete = "CodeCateg", Libelle = "Code catégorie", LectureSeuleEnEdition = true },
                    new ChampDef { Propriete = "DesignationCateg", Libelle = "Désignation" }
                },
                Charger = s => ctrl.GetAll(s),
                Ajouter = d => ctrl.Ajouter(d),
                Modifier = d => ctrl.Modifier(d),
                Supprimer = d => ctrl.Supprimer(d)
            });
        }

        public static Control Clients()
        {
            var ctrl = new ClientController();
            return new CrudView<ClientDto>(new CrudConfig<ClientDto>
            {
                TitreNouveau = "Nouveau client",
                TitreModification = "Modifier le client",
                TexteRecherche = "Rechercher (code, nom, prénom, téléphone)",
                Pluriel = "clients",
                Singulier = "ce client",
                ProprieteCle = "CodeClient",
                Champs = new List<ChampDef>
                {
                    new ChampDef { Propriete = "CodeClient", Libelle = "Code client", LectureSeuleEnEdition = true },
                    new ChampDef { Propriete = "Nom", Libelle = "Nom" },
                    new ChampDef { Propriete = "Prenom", Libelle = "Prénom" },
                    new ChampDef { Propriete = "Telephone", Libelle = "Téléphone" },
                    new ChampDef { Propriete = "Email", Libelle = "E-mail" }
                },
                Charger = s => ctrl.GetAll(s),
                Ajouter = d => ctrl.Ajouter(d),
                Modifier = d => ctrl.Modifier(d),
                Supprimer = d => ctrl.Supprimer(d)
            });
        }

        public static Control Fournisseurs()
        {
            var ctrl = new FournisseurController();
            return new CrudView<FournisseurDto>(new CrudConfig<FournisseurDto>
            {
                TitreNouveau = "Nouveau fournisseur",
                TitreModification = "Modifier le fournisseur",
                TexteRecherche = "Rechercher (raison sociale, téléphone)",
                Pluriel = "fournisseurs",
                Singulier = "ce fournisseur",
                ProprieteCle = "IdFournisseur",
                Champs = new List<ChampDef>
                {
                    new ChampDef { Propriete = "RaisonSociale", Libelle = "Raison sociale" },
                    new ChampDef { Propriete = "Adresse", Libelle = "Adresse" },
                    new ChampDef { Propriete = "Telephone", Libelle = "Téléphone" },
                    new ChampDef { Propriete = "Email", Libelle = "E-mail" }
                },
                Charger = s => ctrl.GetAll(s),
                Ajouter = d => ctrl.Ajouter(d),
                Modifier = d => ctrl.Modifier(d),
                Supprimer = d => ctrl.Supprimer(d)
            });
        }

        public static Control Utilisateurs()
        {
            var ctrl = new UtilisateurController();
            return new CrudView<UtilisateurGestionDto>(new CrudConfig<UtilisateurGestionDto>
            {
                TitreNouveau = "Nouvel utilisateur",
                TitreModification = "Modifier l'utilisateur",
                TexteRecherche = "Rechercher (identifiant, rôle)",
                Pluriel = "utilisateurs",
                Singulier = "cet utilisateur",
                ProprieteCle = "IdUtilisateur",
                Champs = new List<ChampDef>
                {
                    new ChampDef { Propriete = "Login", Libelle = "Identifiant" },
                    new ChampDef { Propriete = "MotDePasse", Libelle = "Mot de passe (vide = inchangé)", Type = TypeChamp.MotDePasse },
                    new ChampDef { Propriete = "Role", Libelle = "Rôle", Type = TypeChamp.Liste, Valeurs = Roles.Tous },
                    new ChampDef { Propriete = "Actif", Libelle = "Compte actif", Type = TypeChamp.Case }
                },
                Charger = s => ctrl.GetAll(s),
                Ajouter = d => ctrl.Ajouter(d),
                Modifier = d => ctrl.Modifier(d),
                Supprimer = d => ctrl.Supprimer(d)
            });
        }
    }
}
