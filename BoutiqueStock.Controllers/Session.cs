namespace BoutiqueStock.Controllers
{
    public class UtilisateurDto
    {
        public int IdUtilisateur { get; set; }
        public string Login { get; set; }
        public string Role { get; set; }
    }

    /// <summary>Les trois rôles. Chaque rôle hérite des droits du précédent.</summary>
    public static class Roles
    {
        public const string Vendeur = "Vendeur";
        public const string Gestionnaire = "Gestionnaire";
        public const string Admin = "Admin";

        public static readonly string[] Tous = { Vendeur, Gestionnaire, Admin };

        public static int Niveau(string role)
        {
            switch (role)
            {
                case Admin: return 3;
                case Gestionnaire: return 2;
                case Vendeur: return 1;
                default: return 0;
            }
        }
    }

    /// <summary>Utilisateur actuellement connecté.</summary>
    public static class Session
    {
        public static UtilisateurDto Utilisateur { get; set; }

        /// <summary>Vrai si l'utilisateur connecté a au moins le rôle indiqué.</summary>
        public static bool AuMoins(string role)
        {
            return Utilisateur != null && Roles.Niveau(Utilisateur.Role) >= Roles.Niveau(role);
        }
    }
}
