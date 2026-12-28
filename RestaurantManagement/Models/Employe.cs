using System.ComponentModel.DataAnnotations;

namespace RestaurantManagement.Models
{
    public class Employe
    {
        [Key]
        public int IdEmploye { get; set; }

        [Required, MaxLength(100)]
        public string Nom { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Prenom { get; set; } = string.Empty;

        [MaxLength(30)]
        public string Telephone { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string MotDePasseHash { get; set; } = string.Empty;

        public RoleEmploye Role { get; set; }

        public double TauxHoraire { get; set; }

        public bool Actif { get; set; } = true;

        // Navigation properties
        public ICollection<Planning> Plannings { get; set; } = new List<Planning>();
        public ICollection<Tache> Taches { get; set; } = new List<Tache>();
        public ICollection<Commande> Commandes { get; set; } = new List<Commande>();

        // Domain methods (UML)
        public bool Authentifier(string email, string mdp)
        {
            if (!Actif || !string.Equals(Email, email, StringComparison.OrdinalIgnoreCase))
                return false;

            return BCrypt.Net.BCrypt.Verify(mdp, MotDePasseHash);
        }

        public List<Planning> ConsulterPlanning()
        {
            return Plannings.OrderBy(p => p.DateShift).ThenBy(p => p.HeureDebut).ToList();
        }
    }
}
