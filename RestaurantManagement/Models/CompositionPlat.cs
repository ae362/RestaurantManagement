using System.ComponentModel.DataAnnotations;

namespace RestaurantManagement.Models
{
    public class CompositionPlat
    {
        public int PlatId { get; set; }
        public Plat? Plat { get; set; }

        public int IngredientId { get; set; }
        public Ingredient? Ingredient { get; set; }

        public double QuantiteNecessaire { get; set; }

        [Required, MaxLength(30)]
        public string Unite { get; set; } = string.Empty;
    }
}
