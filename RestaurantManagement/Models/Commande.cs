using System.ComponentModel.DataAnnotations;

namespace RestaurantManagement.Models
{
    public class Commande
    {
        [Key]
        public int IdCommande { get; set; }

        [Required, MaxLength(50)]
        public string NumeroTicket { get; set; } = string.Empty;

        public DateTime DateHeure { get; set; } = DateTime.Now;

        public TypeCommande Type { get; set; }

        public StatutCommande Statut { get; set; } = StatutCommande.EN_ATTENTE;

        [MaxLength(500)]
        public string NotesGenerales { get; set; } = string.Empty;

        public int EmployeId { get; set; }
        public Employe? Employe { get; set; }

        public int? TableRestaurantId { get; set; }
        public TableRestaurant? TableRestaurant { get; set; }

        // Navigation properties
        public ICollection<LigneCommande> Lignes { get; set; } = new List<LigneCommande>();
        public Facture? Facture { get; set; }

        // Domain methods (UML)
        public double CalculerSousTotal()
        {
            return Lignes.Sum(l => l.CalculerMontant());
        }

        public void ChangerStatut(StatutCommande statut)
        {
            Statut = statut;
        }
    }
}
