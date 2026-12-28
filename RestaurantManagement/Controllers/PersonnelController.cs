using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;

namespace RestaurantManagement.Controllers
{
    [Authorize(Roles = "GERANT")]
    public class PersonnelController : Controller
    {
        private readonly AppDbContext _context;

        public PersonnelController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var employes = await _context.Employes
                .OrderBy(e => e.Role)
                .ThenBy(e => e.Nom)
                .ToListAsync();

            var plannings = await _context.Plannings
                .Include(p => p.Employe)
                .OrderByDescending(p => p.DateShift)
                .ThenBy(p => p.HeureDebut)
                .ToListAsync();

            var taches = await _context.Taches
                .Include(t => t.Employe)
                .OrderBy(t => t.Statut)
                .ThenBy(t => t.DateEcheance)
                .ToListAsync();

            ViewBag.Plannings = plannings;
            ViewBag.Taches = taches;
            return View(employes);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreerEmploye(string nom, string prenom, string telephone, string email, string motDePasse, RoleEmploye role, double tauxHoraire)
        {
            if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(prenom) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(motDePasse))
            {
                TempData["Error"] = "Tous les champs obligatoires doivent être remplis.";
                return RedirectToAction(nameof(Index));
            }

            if (await _context.Employes.AnyAsync(e => e.Email.ToLower() == email.Trim().ToLower()))
            {
                TempData["Error"] = "Un employé avec cet e-mail existe déjà.";
                return RedirectToAction(nameof(Index));
            }

            var employe = new Employe
            {
                Nom = nom.Trim(),
                Prenom = prenom.Trim(),
                Telephone = telephone?.Trim() ?? string.Empty,
                Email = email.Trim(),
                MotDePasseHash = BCrypt.Net.BCrypt.HashPassword(motDePasse),
                Role = role,
                TauxHoraire = tauxHoraire,
                Actif = true
            };

            _context.Employes.Add(employe);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Employé {employe.Prenom} {employe.Nom} ({employe.Role}) créé.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActif(int id)
        {
            var employe = await _context.Employes.FindAsync(id);
            if (employe == null)
            {
                TempData["Error"] = "Employé introuvable.";
                return RedirectToAction(nameof(Index));
            }

            employe.Actif = !employe.Actif;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{employe.Prenom} {employe.Nom} est maintenant {(employe.Actif ? "actif" : "désactivé")}.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AjouterPlanning(int employeId, DateOnly dateShift, TimeOnly heureDebut, TimeOnly heureFin, string posteAssigne)
        {
            var planning = new Planning
            {
                EmployeId = employeId,
                DateShift = dateShift,
                HeureDebut = heureDebut,
                HeureFin = heureFin,
                PosteAssigne = posteAssigne?.Trim() ?? "Service"
            };

            _context.Plannings.Add(planning);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Créneau de planning ajouté.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AjouterTache(int employeId, string titre, string? description, DateTime dateEcheance)
        {
            if (string.IsNullOrWhiteSpace(titre))
            {
                TempData["Error"] = "Le titre de la tâche est requis.";
                return RedirectToAction(nameof(Index));
            }

            var tache = new Tache
            {
                EmployeId = employeId,
                Titre = titre.Trim(),
                Description = description?.Trim() ?? string.Empty,
                DateEcheance = dateEcheance,
                Statut = StatutTache.A_FAIRE
            };

            _context.Taches.Add(tache);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Tâche « {tache.Titre} » assignée.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TerminerTache(int id)
        {
            var tache = await _context.Taches.FindAsync(id);
            if (tache == null)
            {
                TempData["Error"] = "Tâche introuvable.";
                return RedirectToAction(nameof(Index));
            }

            tache.MarquerTerminee();
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Tâche « {tache.Titre} » marquée comme terminée.";
            return RedirectToAction(nameof(Index));
        }
    }
}
