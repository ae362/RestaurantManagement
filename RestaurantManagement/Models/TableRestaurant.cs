using System.ComponentModel.DataAnnotations;

namespace RestaurantManagement.Models
{
    public class TableRestaurant
    {
        [Key]
        public int IdTable { get; set; }

        public int Numero { get; set; }

        public int Capacite { get; set; }

        [Required, MaxLength(100)]
        public string Zone { get; set; } = string.Empty;

        public StatutTable Statut { get; set; } = StatutTable.LIBRE;

        // Navigation properties
        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
        public ICollection<Commande> Commandes { get; set; } = new List<Commande>();

        // Domain method (UML)
        public void ChangerStatut(StatutTable statut)
        {
            Statut = statut;
        }
    }
}
