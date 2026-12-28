using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;

namespace RestaurantManagement.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var role = User.FindFirstValue(ClaimTypes.Role);
            if (role == RoleEmploye.SERVEUR.ToString())
                return RedirectToAction("Index", "Commandes");
            if (role == RoleEmploye.CUISINIER.ToString())
                return RedirectToAction("Index", "Cuisine");
            if (role == RoleEmploye.CAISSIER.ToString())
                return RedirectToAction("Index", "Factures");

            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var facturesDuJour = await _context.Factures
                .Include(f => f.Commande!)
                    .ThenInclude(c => c.Lignes)
                        .ThenInclude(l => l.Plat!)
                            .ThenInclude(p => p.Compositions)
                                .ThenInclude(cp => cp.Ingredient)
                .Where(f => f.DateEmission >= today && f.DateEmission < tomorrow)
                .ToListAsync();

            var chiffreAffairesJour = facturesDuJour.Sum(f => f.MontantTTC);

            double coutMatiereJour = 0;
            foreach (var f in facturesDuJour)
            {
                if (f.Commande?.Lignes == null) continue;
                foreach (var l in f.Commande.Lignes)
                {
                    if (l.Plat != null)
                        coutMatiereJour += l.Plat.CalculerCoutRevient() * l.Quantite;
                }
            }

            var caHTJour = facturesDuJour.Sum(f => Math.Max(0, f.MontantHT - f.MontantRemise));
            var margeBruteReelle = Math.Round(caHTJour - coutMatiereJour, 2);

            var commandesTraitees = await _context.Commandes
                .CountAsync(c => c.DateHeure >= today && c.DateHeure < tomorrow && c.Statut != StatutCommande.ANNULEE);

            var alertesStock = await _context.Ingredients
                .Where(i => i.QuantiteStock <= i.SeuilAlerte)
                .OrderBy(i => i.QuantiteStock)
                .ToListAsync();

            var plats = await _context.Plats
                .Include(p => p.Compositions)
                    .ThenInclude(c => c.Ingredient)
                .OrderBy(p => p.Categorie)
                .ThenBy(p => p.Nom)
                .ToListAsync();

            // Hourly sales (08h-15h or up to current hour)
            var heures = new[] { 8, 9, 10, 11, 12, 13, 14, 15 };
            var hourlyLabels = heures.Select(h => $"{h:D2}h").ToArray();
            var hourlyValues = heures
                .Select(h => Math.Round(facturesDuJour.Where(f => f.DateEmission.Hour == h).Sum(f => f.MontantTTC), 2))
                .ToArray();

            // Category revenue totals (Plats, Entrées, Desserts, Boissons)
            var categoriesOrdre = new[] { "Plats", "Entrées", "Desserts", "Boissons" };
            var categoryTotals = categoriesOrdre.ToDictionary(c => c, _ => 0.0);
            foreach (var f in facturesDuJour)
            {
                if (f.Commande?.Lignes == null) continue;
                foreach (var l in f.Commande.Lignes)
                {
                    var cat = l.Plat?.Categorie ?? "Plats";
                    if (categoryTotals.ContainsKey(cat))
                        categoryTotals[cat] += l.CalculerMontant();
                    else
                        categoryTotals["Plats"] += l.CalculerMontant();
                }
            }

            ViewBag.ChiffreAffairesJour = chiffreAffairesJour;
            ViewBag.MargeBruteReelle = margeBruteReelle;
            ViewBag.CommandesTraitees = commandesTraitees;
            ViewBag.AlertesStock = alertesStock;
            ViewBag.Plats = plats;
            ViewBag.HourlyLabels = hourlyLabels;
            ViewBag.HourlyValues = hourlyValues;
            ViewBag.CategoryLabels = categoriesOrdre;
            ViewBag.CategoryValues = categoriesOrdre.Select(c => Math.Round(categoryTotals[c], 2)).ToArray();

            return View();
        }

        [AllowAnonymous]
        public IActionResult Error()
        {
            return View();
        }
    }
}
