using System.ComponentModel.DataAnnotations;

namespace RestaurantManagement.Models
{
    public class Tache
    {
        [Key]
        public int IdTache { get; set; }

        public int EmployeId { get; set; }
        public Employe? Employe { get; set; }

        [Required, MaxLength(150)]
        public string Titre { get; set; } = string.Empty;

        [MaxLength(500)]
        public string Description { get; set; } = string.Empty;

        public DateTime DateEcheance { get; set; }

        public StatutTache Statut { get; set; } = StatutTache.A_FAIRE;

        // Domain method (UML)
        public void MarquerTerminee()
        {
            Statut = StatutTache.TERMINEE;
        }
    }
}
