using System.ComponentModel.DataAnnotations;

namespace RestaurantManagement.Models
{
    public class Plat
    {
        [Key]
        public int IdPlat { get; set; }

        [Required, MaxLength(150)]
        public string Nom { get; set; } = string.Empty;

        [MaxLength(500)]
        public string Description { get; set; } = string.Empty;

        [Required, MaxLength(80)]
        public string Categorie { get; set; } = string.Empty;

        public double PrixVente { get; set; }

        public bool Disponible { get; set; } = true;

        // Navigation properties
        public ICollection<CompositionPlat> Compositions { get; set; } = new List<CompositionPlat>();
        public ICollection<LigneCommande> LignesCommande { get; set; } = new List<LigneCommande>();
        public ICollection<Promotion> Promotions { get; set; } = new List<Promotion>();

        // Domain methods (UML)
        public double CalculerCoutRevient()
        {
            return Compositions.Sum(c =>
                c.Ingredient != null ? c.QuantiteNecessaire * c.Ingredient.CoutUnitaire : 0);
        }

        public bool VerifierStock()
        {
            if (Compositions.Count == 0)
                return Disponible;

            return Compositions.All(c =>
                c.Ingredient != null && c.Ingredient.QuantiteStock >= c.QuantiteNecessaire);
        }
    }
}
