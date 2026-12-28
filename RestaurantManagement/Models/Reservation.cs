using System.ComponentModel.DataAnnotations;

namespace RestaurantManagement.Models
{
    public class Reservation
    {
        [Key]
        public int IdReservation { get; set; }

        public int TableRestaurantId { get; set; }
        public TableRestaurant? TableRestaurant { get; set; }

        [Required, MaxLength(150)]
        public string NomClient { get; set; } = string.Empty;

        [Required, MaxLength(30)]
        public string TelephoneClient { get; set; } = string.Empty;

        public DateTime DateHeure { get; set; }

        public int NbPersonnes { get; set; }

        [Required, MaxLength(50)]
        public string Statut { get; set; } = "EN_ATTENTE";

        // Domain methods (UML)
        public void Confirmer()
        {
            Statut = "CONFIRMEE";
        }

        public void Annuler()
        {
            Statut = "ANNULEE";
        }
    }
}
