using System;

namespace BoutiqueStock.Controllers
{
    internal static class Outils
    {
        public static string MessageProfond(Exception ex)
        {
            while (ex.InnerException != null) ex = ex.InnerException;
            return ex.Message;
        }
    }
}
