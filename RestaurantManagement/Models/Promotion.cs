using System.ComponentModel.DataAnnotations;

namespace RestaurantManagement.Models
{
    public class Promotion
    {
        [Key]
        public int IdPromotion { get; set; }

        [Required, MaxLength(50)]
        public string Code { get; set; } = string.Empty;

        [Required, MaxLength(150)]
        public string Libelle { get; set; } = string.Empty;

        public double PourcentageRemise { get; set; }

        public double MontantFixeRemise { get; set; }

        public DateOnly DateDebut { get; set; }

        public DateOnly DateFin { get; set; }

        public bool Active { get; set; } = true;

        // Navigation properties
        public ICollection<Facture> Factures { get; set; } = new List<Facture>();
        public ICollection<Plat> PlatsCibles { get; set; } = new List<Plat>();

        // Domain methods (UML)
        public bool EstValide(DateTime date)
        {
            if (!Active)
                return false;

            var d = DateOnly.FromDateTime(date);
            return d >= DateDebut && d <= DateFin;
        }

        public double CalculerReduction(double montant)
        {
            if (montant <= 0)
                return 0;

            double reduction = 0;
            if (PourcentageRemise > 0)
                reduction += montant * (PourcentageRemise / 100.0);

            if (MontantFixeRemise > 0)
                reduction += MontantFixeRemise;

            return Math.Min(montant, Math.Round(reduction, 2));
        }
    }
}
