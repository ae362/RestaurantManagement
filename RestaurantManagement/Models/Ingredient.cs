using System.ComponentModel.DataAnnotations;

namespace RestaurantManagement.Models
{
    public class Ingredient
    {
        [Key]
        public int IdIngredient { get; set; }

        [Required, MaxLength(150)]
        public string Nom { get; set; } = string.Empty;

        public double QuantiteStock { get; set; }

        public double SeuilAlerte { get; set; }

        [Required, MaxLength(30)]
        public string UniteMesure { get; set; } = string.Empty;

        public double CoutUnitaire { get; set; }

        // Navigation properties
        public ICollection<CompositionPlat> Compositions { get; set; } = new List<CompositionPlat>();
        public ICollection<MouvementStock> Mouvements { get; set; } = new List<MouvementStock>();

        // Domain methods (UML)
        public bool EstEnRupture()
        {
            return QuantiteStock <= 0;
        }

        public bool EstSousSeuilAlerte()
        {
            return QuantiteStock <= SeuilAlerte;
        }

        public void DeduireStock(double qte)
        {
            if (qte < 0)
                throw new ArgumentException("La quantité à déduire doit être positive.", nameof(qte));

            if (QuantiteStock < qte)
                throw new InvalidOperationException($"Stock insuffisant pour l'ingrédient '{Nom}'.");

            QuantiteStock -= qte;
        }

        public void Reapprovisionner(double qte)
        {
            if (qte <= 0)
                throw new ArgumentException("La quantité de réapprovisionnement doit être positive.", nameof(qte));

            QuantiteStock += qte;
        }
    }
}
