using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;

namespace RestaurantManagement.Services
{
    public class CommandeService
    {
        private readonly AppDbContext _context;

        public CommandeService(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Valide une commande dans une transaction explicite, vérifie et déduit les stocks,
        /// met à jour la disponibilité des plats et le statut de la table, puis retourne les alertes de stock bas.
        /// </summary>
        public async Task<List<Ingredient>> ValiderCommandeAsync(Commande commande)
        {
            if (commande.Lignes == null || commande.Lignes.Count == 0)
                throw new InvalidOperationException("La commande doit contenir au moins un plat.");

            if (commande.Type == TypeCommande.SUR_PLACE && !commande.TableRestaurantId.HasValue)
                throw new InvalidOperationException("Une commande sur place doit être associée à une table.");

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                if (string.IsNullOrWhiteSpace(commande.NumeroTicket))
                {
                    var count = await _context.Commandes.CountAsync() + 1;
                    commande.NumeroTicket = $"CMD-{DateTime.Now:yyyy}-{count:D4}";
                }

                var platIds = commande.Lignes.Select(l => l.PlatId).Distinct().ToList();
                var plats = await _context.Plats
                    .Include(p => p.Compositions)
                        .ThenInclude(c => c.Ingredient)
                    .Where(p => platIds.Contains(p.IdPlat))
                    .ToDictionaryAsync(p => p.IdPlat);

                // Calculer la consommation totale par ingrédient
                var besoinsParIngredient = new Dictionary<int, (Ingredient Ingredient, double QuantiteTotale)>();

                foreach (var ligne in commande.Lignes)
                {
                    if (ligne.Quantite <= 0)
                        throw new InvalidOperationException("La quantité d'un plat doit être supérieure à zéro.");

                    if (!plats.TryGetValue(ligne.PlatId, out var plat))
                        throw new InvalidOperationException($"Plat introuvable (ID: {ligne.PlatId}).");

                    // Figer le prix unitaire appliqué au moment de la commande
                    ligne.PrixUnitaireApplique = plat.PrixVente;

                    foreach (var comp in plat.Compositions)
                    {
                        if (comp.Ingredient == null)
                            continue;

                        var qteLigne = comp.QuantiteNecessaire * ligne.Quantite;
                        if (besoinsParIngredient.TryGetValue(comp.IngredientId, out var existant))
                        {
                            besoinsParIngredient[comp.IngredientId] = (existant.Ingredient, existant.QuantiteTotale + qteLigne);
                        }
                        else
                        {
                            besoinsParIngredient[comp.IngredientId] = (comp.Ingredient, qteLigne);
                        }
                    }
                }

                // Vérifier la disponibilité de tous les ingrédients avant toute déduction
                foreach (var (_, (ingredient, quantiteTotale)) in besoinsParIngredient)
                {
                    if (ingredient.QuantiteStock < quantiteTotale)
                    {
                        throw new InvalidOperationException(
                            $"Stock insuffisant pour l'ingrédient « {ingredient.Nom} » : requis {quantiteTotale:F2} {ingredient.UniteMesure}, disponible {ingredient.QuantiteStock:F2} {ingredient.UniteMesure}.");
                    }
                }

                // Déduire les stocks et tracer les mouvements SORTIE_VENTE
                var alertesStock = new List<Ingredient>();
                foreach (var (_, (ingredient, quantiteTotale)) in besoinsParIngredient)
                {
                    ingredient.DeduireStock(quantiteTotale);

                    _context.MouvementsStock.Add(new MouvementStock
                    {
                        IngredientId = ingredient.IdIngredient,
                        DateMouvement = DateTime.Now,
                        TypeMouvement = "SORTIE_VENTE",
                        Quantite = quantiteTotale,
                        Motif = $"Commande {commande.NumeroTicket}"
                    });

                    if (ingredient.EstSousSeuilAlerte())
                    {
                        alertesStock.Add(ingredient);
                    }
                }

                // Mettre à jour la disponibilité de tous les plats impactés par ces ingrédients
                var ingredientIdsImpactes = besoinsParIngredient.Keys.ToList();
                var platsImpactes = await _context.Plats
                    .Include(p => p.Compositions)
                        .ThenInclude(c => c.Ingredient)
                    .Where(p => p.Compositions.Any(c => ingredientIdsImpactes.Contains(c.IngredientId)))
                    .ToListAsync();

                foreach (var platImpacte in platsImpactes)
                {
                    if (!platImpacte.VerifierStock())
                    {
                        platImpacte.Disponible = false;
                    }
                }

                // Mettre à jour le statut de la table si commande SUR_PLACE
                if (commande.Type == TypeCommande.SUR_PLACE && commande.TableRestaurantId.HasValue)
                {
                    var table = await _context.TablesRestaurant.FindAsync(commande.TableRestaurantId.Value)
                        ?? throw new InvalidOperationException("Table sélectionnée introuvable.");
                    table.ChangerStatut(StatutTable.OCCUPEE);
                }

                commande.DateHeure = DateTime.Now;
                if (commande.Statut == StatutCommande.EN_ATTENTE)
                {
                    commande.ChangerStatut(StatutCommande.EN_PREPARATION);
                }

                if (commande.IdCommande == 0)
                {
                    _context.Commandes.Add(commande);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return alertesStock;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
