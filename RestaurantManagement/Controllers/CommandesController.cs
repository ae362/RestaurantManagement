using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;
using RestaurantManagement.Services;

namespace RestaurantManagement.Controllers
{
    [Authorize(Roles = "GERANT,SERVEUR")]
    public class CommandesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly CommandeService _commandeService;

        public CommandesController(AppDbContext context, CommandeService commandeService)
        {
            _context = context;
            _commandeService = commandeService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var tables = await _context.TablesRestaurant
                .OrderBy(t => t.Zone)
                .ThenBy(t => t.Numero)
                .ToListAsync();

            var commandesActives = await _context.Commandes
                .Include(c => c.TableRestaurant)
                .Include(c => c.Lignes)
                .Where(c => c.Statut != StatutCommande.PAYEE && c.Statut != StatutCommande.ANNULEE)
                .OrderByDescending(c => c.DateHeure)
                .ToListAsync();

            ViewBag.CommandesActives = commandesActives;
            return View(tables);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarquerLibre(int id)
        {
            var table = await _context.TablesRestaurant.FindAsync(id);
            if (table == null)
            {
                TempData["Error"] = "Table introuvable.";
                return RedirectToAction(nameof(Index));
            }

            table.ChangerStatut(StatutTable.LIBRE);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"La table N°{table.Numero} est désormais libre.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Nouvelle(int? tableId = null)
        {
            var plats = await _context.Plats
                .Include(p => p.Compositions)
                    .ThenInclude(c => c.Ingredient)
                .OrderBy(p => p.Categorie)
                .ThenBy(p => p.Nom)
                .ToListAsync();

            var tables = await _context.TablesRestaurant
                .OrderBy(t => t.Numero)
                .ToListAsync();

            ViewBag.Tables = tables;
            ViewBag.SelectedTableId = tableId;
            return View(plats);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Valider(CommandeCreateInput input)
        {
            var employeIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(employeIdStr, out var employeId))
                return RedirectToAction("Login", "Account");

            var lignesValides = (input.Lignes ?? new List<LigneInput>())
                .Where(l => l.Quantite > 0 && l.PlatId > 0)
                .Select(l => new LigneCommande
                {
                    PlatId = l.PlatId,
                    Quantite = l.Quantite,
                    PreferencesClient = l.PreferencesClient?.Trim() ?? string.Empty
                })
                .ToList();

            var commande = new Commande
            {
                Type = input.Type,
                TableRestaurantId = input.Type == TypeCommande.SUR_PLACE ? input.TableRestaurantId : null,
                NotesGenerales = input.NotesGenerales?.Trim() ?? string.Empty,
                EmployeId = employeId,
                Statut = StatutCommande.EN_ATTENTE,
                Lignes = lignesValides
            };

            try
            {
                var alertes = await _commandeService.ValiderCommandeAsync(commande);
                var msg = $"Commande {commande.NumeroTicket} validée et envoyée en cuisine.";
                if (alertes.Any())
                {
                    msg += $" Alerte stock bas : {string.Join(", ", alertes.Select(a => a.Nom))}.";
                }
                TempData["Success"] = msg;
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Nouvelle), new { tableId = input.TableRestaurantId });
            }
        }
    }

    public class CommandeCreateInput
    {
        public TypeCommande Type { get; set; } = TypeCommande.SUR_PLACE;
        public int? TableRestaurantId { get; set; }
        public string? NotesGenerales { get; set; }
        public List<LigneInput>? Lignes { get; set; }
    }

    public class LigneInput
    {
        public int PlatId { get; set; }
        public int Quantite { get; set; }
        public string? PreferencesClient { get; set; }
    }
}
