using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;

namespace RestaurantManagement.Controllers
{
    [Authorize(Roles = "GERANT,CUISINIER,SERVEUR")]
    public class CuisineController : Controller
    {
        private readonly AppDbContext _context;

        public CuisineController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var commandes = await _context.Commandes
                .Include(c => c.TableRestaurant)
                .Include(c => c.Employe)
                .Include(c => c.Lignes)
                    .ThenInclude(l => l.Plat)
                .Where(c => c.Statut == StatutCommande.EN_ATTENTE
                         || c.Statut == StatutCommande.EN_PREPARATION
                         || c.Statut == StatutCommande.PRETE)
                .OrderBy(c => c.DateHeure)
                .ToListAsync();

            return View(commandes);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangerStatut(int id, StatutCommande statut)
        {
            var commande = await _context.Commandes.FindAsync(id);
            if (commande == null)
            {
                TempData["Error"] = "Commande introuvable.";
                return RedirectToAction(nameof(Index));
            }

            commande.ChangerStatut(statut);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Ticket {commande.NumeroTicket} passé au statut : {statut}.";
            return RedirectToAction(nameof(Index));
        }
    }
}
