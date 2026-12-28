using System.ComponentModel.DataAnnotations;

namespace RestaurantManagement.Models
{
    public class LigneCommande
    {
        [Key]
        public int IdLigne { get; set; }

        public int CommandeId { get; set; }
        public Commande? Commande { get; set; }

        public int PlatId { get; set; }
        public Plat? Plat { get; set; }

        public int Quantite { get; set; }

        public double PrixUnitaireApplique { get; set; }

        [MaxLength(300)]
        public string PreferencesClient { get; set; } = string.Empty;

        // Domain method (UML)
        public double CalculerMontant()
        {
            return Quantite * PrixUnitaireApplique;
        }
    }
}
