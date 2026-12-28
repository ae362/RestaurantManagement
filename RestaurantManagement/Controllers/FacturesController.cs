using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;
using RestaurantManagement.Services;

namespace RestaurantManagement.Controllers
{
    [Authorize(Roles = "GERANT,CAISSIER")]
    public class FacturesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly FactureService _factureService;

        public FacturesController(AppDbContext context, FactureService factureService)
        {
            _context = context;
            _factureService = factureService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var commandesAEncaisser = await _context.Commandes
                .Include(c => c.TableRestaurant)
                .Include(c => c.Employe)
                .Include(c => c.Lignes)
                    .ThenInclude(l => l.Plat)
                .Where(c => (c.Statut == StatutCommande.SERVIE || c.Statut == StatutCommande.PRETE)
                         && c.Facture == null)
                .OrderBy(c => c.DateHeure)
                .ToListAsync();

            var facturesPayees = await _context.Factures
                .Include(f => f.Commande!)
                    .ThenInclude(c => c.TableRestaurant)
                .Include(f => f.Promotion)
                .OrderByDescending(f => f.DateEmission)
                .ToListAsync();

            var promotions = (await _context.Promotions.ToListAsync())
                .Where(p => p.EstValide(DateTime.Now))
                .OrderBy(p => p.Code)
                .ToList();

            ViewBag.CommandesAEncaisser = commandesAEncaisser;
            ViewBag.Promotions = promotions;
            return View(facturesPayees);
        }

        [HttpGet]
        public async Task<IActionResult> Encaisser(int id)
        {
            var commande = await _context.Commandes
                .Include(c => c.TableRestaurant)
                .Include(c => c.Lignes)
                    .ThenInclude(l => l.Plat)
                .Include(c => c.Facture!)
                    .ThenInclude(f => f.Promotion)
                .FirstOrDefaultAsync(c => c.IdCommande == id);

            if (commande == null)
            {
                TempData["Error"] = "Commande introuvable.";
                return RedirectToAction(nameof(Index));
            }

            var promotions = (await _context.Promotions.ToListAsync())
                .Where(p => p.EstValide(DateTime.Now))
                .OrderBy(p => p.Code)
                .ToList();

            ViewBag.Promotions = promotions;
            return View(commande);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Encaisser(int id, ModePaiement modePaiement, int? promotionId)
        {
            try
            {
                var (facture, _) = await _factureService.EncaisserEtFacturerAsync(id, modePaiement, promotionId);
                TempData["Success"] = $"Facture {facture.NumeroFacture} générée et encaissée ({facture.MontantTTC:F2} DH).";
                return RedirectToAction(nameof(Encaisser), new { id });
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Encaisser), new { id });
            }
        }

        [HttpGet]
        public async Task<IActionResult> TelechargerPdf(int id)
        {
            try
            {
                var pdfBytes = await _factureService.GenererPdfPourFactureAsync(id);
                return File(pdfBytes, "application/pdf", $"Facture-{id}.pdf");
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }
    }
}
