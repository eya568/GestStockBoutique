namespace BoutiqueStock.Controllers
{
    /// <summary>Résultat d'une opération : succès ou erreur + message à afficher.</summary>
    public class Resultat
    {
        public bool Succes { get; set; }
        public string Message { get; set; }

        public static Resultat Ok(string message)
        {
            return new Resultat { Succes = true, Message = message };
        }

        public static Resultat Erreur(string message)
        {
            return new Resultat { Succes = false, Message = message };
        }
    }
}
