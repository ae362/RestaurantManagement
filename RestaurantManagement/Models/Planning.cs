using System.ComponentModel.DataAnnotations;

namespace RestaurantManagement.Models
{
    public class Planning
    {
        [Key]
        public int IdPlanning { get; set; }

        public int EmployeId { get; set; }
        public Employe? Employe { get; set; }

        public DateOnly DateShift { get; set; }

        public TimeOnly HeureDebut { get; set; }

        public TimeOnly HeureFin { get; set; }

        [Required, MaxLength(100)]
        public string PosteAssigne { get; set; } = string.Empty;

        // Domain method (UML)
        public double CalculerHeures()
        {
            var debut = HeureDebut.ToTimeSpan();
            var fin = HeureFin.ToTimeSpan();

            if (fin < debut)
                fin = fin.Add(TimeSpan.FromDays(1));

            return (fin - debut).TotalHours;
        }
    }
}
