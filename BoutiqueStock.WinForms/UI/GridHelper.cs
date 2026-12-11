using System.Linq;
using System.Windows.Forms;

namespace BoutiqueStock.WinForms.UI
{
    public static class GridHelper
    {
        /// <summary>Seules les colonnes indiquées sont modifiables ; leur en-tête est mis en couleur.</summary>
        public static void ColonnesEditables(DataGridView g, params string[] editables)
        {
            foreach (DataGridViewColumn c in g.Columns)
            {
                bool editable = editables.Contains(c.Name);
                c.ReadOnly = !editable;
                if (editable) c.HeaderCell.Style.ForeColor = Theme.Accent;
            }
        }
    }
}
