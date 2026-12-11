using System.Linq;
using System.Security.Cryptography;
using System.Text;
using BoutiqueStock.Data;

namespace BoutiqueStock.Controllers
{
    public class AuthController
    {
        /// <summary>Retourne l'utilisateur si les identifiants sont corrects et le compte actif, sinon null.</summary>
        public UtilisateurDto Connecter(string login, string motDePasse)
        {
            string hash = Hacher(motDePasse);

            using (var db = new BoutiqueStockDbEntities())
            {
                var u = db.Set<Utilisateur>()
                    .FirstOrDefault(x => x.Login == login && x.MotDePasseHash == hash && x.Actif);

                if (u == null) return null;

                var dto = new UtilisateurDto
                {
                    IdUtilisateur = u.IdUtilisateur,
                    Login = u.Login,
                    Role = u.Role
                };
                Session.Utilisateur = dto;
                return dto;
            }
        }

        // SHA-256 en hexadécimal majuscule : identique à CONVERT(..., HASHBYTES('SHA2_256', ...), 2) de SQL Server
        public static string Hacher(string texte)
        {
            using (var sha = SHA256.Create())
            {
                byte[] octets = sha.ComputeHash(Encoding.UTF8.GetBytes(texte ?? ""));
                var sb = new StringBuilder();
                foreach (byte b in octets) sb.Append(b.ToString("X2"));
                return sb.ToString();
            }
        }
    }
}
