using System.ComponentModel.DataAnnotations;

namespace RestaurantManagement.Models
{
    public class MouvementStock
    {
        [Key]
        public int IdMouvement { get; set; }

        public int IngredientId { get; set; }
        public Ingredient? Ingredient { get; set; }

        public DateTime DateMouvement { get; set; } = DateTime.Now;

        /// <summary>
        /// Valeurs attendues : ENTREE_ACHAT, SORTIE_VENTE, AJUSTEMENT
        /// </summary>
        [Required, MaxLength(30)]
        public string TypeMouvement { get; set; } = string.Empty;

        public double Quantite { get; set; }

        [MaxLength(300)]
        public string Motif { get; set; } = string.Empty;
    }
}
