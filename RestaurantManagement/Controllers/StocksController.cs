using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;

namespace RestaurantManagement.Controllers
{
    [Authorize(Roles = "GERANT,CUISINIER")]
    public class StocksController : Controller
    {
        private readonly AppDbContext _context;

        public StocksController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var ingredients = await _context.Ingredients
                .OrderBy(i => i.Nom)
                .ToListAsync();

            var mouvements = await _context.MouvementsStock
                .Include(m => m.Ingredient)
                .OrderByDescending(m => m.DateMouvement)
                .Take(30)
                .ToListAsync();

            ViewBag.Mouvements = mouvements;
            return View(ingredients);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reapprovisionner(int id, double quantite, string? motif)
        {
            var ingredient = await _context.Ingredients.FindAsync(id);
            if (ingredient == null)
            {
                TempData["Error"] = "Ingrédient introuvable.";
                return RedirectToAction(nameof(Index));
            }

            if (quantite <= 0)
            {
                TempData["Error"] = "La quantité de réapprovisionnement doit être positive.";
                return RedirectToAction(nameof(Index));
            }

            ingredient.Reapprovisionner(quantite);

            _context.MouvementsStock.Add(new MouvementStock
            {
                IngredientId = ingredient.IdIngredient,
                DateMouvement = DateTime.Now,
                TypeMouvement = "ENTREE_ACHAT",
                Quantite = quantite,
                Motif = string.IsNullOrWhiteSpace(motif) ? "Réapprovisionnement fournisseur" : motif.Trim()
            });

            // Réactiver automatiquement les plats dont les ingrédients sont de nouveau suffisants
            var platsLies = await _context.Plats
                .Include(p => p.Compositions)
                    .ThenInclude(c => c.Ingredient)
                .Where(p => p.Compositions.Any(c => c.IngredientId == ingredient.IdIngredient))
                .ToListAsync();

            foreach (var plat in platsLies)
            {
                if (plat.VerifierStock())
                    plat.Disponible = true;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"Stock de « {ingredient.Nom} » réapprovisionné (+{quantite:F2} {ingredient.UniteMesure}).";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "GERANT")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreerIngredient(string nom, double quantiteStock, double seuilAlerte, string uniteMesure, double coutUnitaire)
        {
            if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(uniteMesure))
            {
                TempData["Error"] = "Nom et unité de mesure requis.";
                return RedirectToAction(nameof(Index));
            }

            var ingredient = new Ingredient
            {
                Nom = nom.Trim(),
                QuantiteStock = Math.Max(0, quantiteStock),
                SeuilAlerte = Math.Max(0, seuilAlerte),
                UniteMesure = uniteMesure.Trim(),
                CoutUnitaire = Math.Max(0, coutUnitaire)
            };

            _context.Ingredients.Add(ingredient);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Ingrédient « {ingredient.Nom} » ajouté.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "GERANT")]
        public async Task<IActionResult> Plats()
        {
            var plats = await _context.Plats
                .Include(p => p.Compositions)
                    .ThenInclude(c => c.Ingredient)
                .OrderBy(p => p.Categorie)
                .ThenBy(p => p.Nom)
                .ToListAsync();

            ViewBag.Ingredients = await _context.Ingredients
                .OrderBy(i => i.Nom)
                .ToListAsync();

            return View(plats);
        }

        [HttpPost]
        [Authorize(Roles = "GERANT")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreerPlat(string nom, string? description, string categorie, double prixVente)
        {
            if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(categorie) || prixVente <= 0)
            {
                TempData["Error"] = "Veuillez renseigner un nom, une catégorie et un prix de vente valide.";
                return RedirectToAction(nameof(Plats));
            }

            var plat = new Plat
            {
                Nom = nom.Trim(),
                Description = description?.Trim() ?? string.Empty,
                Categorie = categorie.Trim(),
                PrixVente = prixVente,
                Disponible = true
            };

            _context.Plats.Add(plat);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Plat « {plat.Nom} » créé. Ajoutez maintenant ses ingrédients ci-dessous.";
            return RedirectToAction(nameof(Plats));
        }

        [HttpPost]
        [Authorize(Roles = "GERANT")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AjouterComposition(int platId, int ingredientId, double quantiteNecessaire)
        {
            if (quantiteNecessaire <= 0)
            {
                TempData["Error"] = "La quantité nécessaire doit être supérieure à zéro.";
                return RedirectToAction(nameof(Plats));
            }

            var ingredient = await _context.Ingredients.FindAsync(ingredientId);
            var plat = await _context.Plats.FindAsync(platId);
            if (ingredient == null || plat == null)
            {
                TempData["Error"] = "Plat ou ingrédient introuvable.";
                return RedirectToAction(nameof(Plats));
            }

            var existant = await _context.CompositionsPlat
                .FirstOrDefaultAsync(c => c.PlatId == platId && c.IngredientId == ingredientId);

            if (existant != null)
            {
                existant.QuantiteNecessaire = quantiteNecessaire;
                existant.Unite = ingredient.UniteMesure;
            }
            else
            {
                _context.CompositionsPlat.Add(new CompositionPlat
                {
                    PlatId = platId,
                    IngredientId = ingredientId,
                    QuantiteNecessaire = quantiteNecessaire,
                    Unite = ingredient.UniteMesure
                });
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"Fiche technique de « {plat.Nom} » mise à jour ({ingredient.Nom}).";
            return RedirectToAction(nameof(Plats));
        }

        [HttpPost]
        [Authorize(Roles = "GERANT")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RetirerIngredient(int platId, int ingredientId)
        {
            var comp = await _context.CompositionsPlat
                .Include(c => c.Plat)
                .Include(c => c.Ingredient)
                .FirstOrDefaultAsync(c => c.PlatId == platId && c.IngredientId == ingredientId);

            if (comp == null)
            {
                TempData["Error"] = "Ingrédient introuvable dans cette fiche technique.";
                return RedirectToAction(nameof(Plats));
            }

            _context.CompositionsPlat.Remove(comp);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Ingrédient « {comp.Ingredient?.Nom} » retiré de « {comp.Plat?.Nom} ».";
            return RedirectToAction(nameof(Plats));
        }
    }
}
