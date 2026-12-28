using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;

namespace RestaurantManagement.Services
{
    public class FactureService
    {
        private readonly AppDbContext _context;

        public FactureService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<(Facture Facture, byte[] PdfBytes)> EncaisserEtFacturerAsync(
            int commandeId,
            ModePaiement modePaiement,
            int? promotionId = null,
            string? codePromo = null)
        {
            var commande = await _context.Commandes
                .Include(c => c.Lignes)
                    .ThenInclude(l => l.Plat)
                .Include(c => c.TableRestaurant)
                .Include(c => c.Facture)
                .FirstOrDefaultAsync(c => c.IdCommande == commandeId)
                ?? throw new InvalidOperationException("Commande introuvable.");

            if (commande.Facture != null || commande.Statut == StatutCommande.PAYEE)
                throw new InvalidOperationException("Cette commande a déjà été facturée et payée.");

            if (commande.Statut == StatutCommande.ANNULEE)
                throw new InvalidOperationException("Impossible de facturer une commande annulée.");

            Promotion? promotion = null;
            if (promotionId.HasValue)
            {
                promotion = await _context.Promotions.FindAsync(promotionId.Value);
            }
            else if (!string.IsNullOrWhiteSpace(codePromo))
            {
                promotion = await _context.Promotions
                    .FirstOrDefaultAsync(p => p.Code.ToUpper() == codePromo.Trim().ToUpper());
            }

            var maintenant = DateTime.Now;
            if (promotion != null && !promotion.EstValide(maintenant))
            {
                throw new InvalidOperationException($"La promotion « {promotion.Code} » n'est pas valide à cette date.");
            }

            var montantHT = Math.Round(commande.CalculerSousTotal(), 2);
            var montantRemise = promotion != null ? promotion.CalculerReduction(montantHT) : 0.0;

            var annee = maintenant.Year;
            var prefixe = $"FAC-{annee}-";
            var nbFacturesAnnee = await _context.Factures.CountAsync(f => f.NumeroFacture.StartsWith(prefixe));
            var numeroFacture = $"{prefixe}{nbFacturesAnnee + 1:D4}";

            var facture = new Facture
            {
                CommandeId = commande.IdCommande,
                Commande = commande,
                PromotionId = promotion?.IdPromotion,
                Promotion = promotion,
                NumeroFacture = numeroFacture,
                DateEmission = maintenant,
                MontantHT = montantHT,
                TauxTVA = 0.10,
                MontantRemise = montantRemise,
                ModePaiement = modePaiement
            };

            facture.CalculerTotalTTC();

            commande.ChangerStatut(StatutCommande.PAYEE);
            if (commande.TableRestaurant != null)
            {
                commande.TableRestaurant.ChangerStatut(StatutTable.A_NETTOYER);
            }

            _context.Factures.Add(facture);
            await _context.SaveChangesAsync();

            var pdfBytes = facture.GenererPDF();
            return (facture, pdfBytes);
        }

        public async Task<byte[]> GenererPdfPourFactureAsync(int factureId)
        {
            var facture = await _context.Factures
                .Include(f => f.Promotion)
                .Include(f => f.Commande!)
                    .ThenInclude(c => c.TableRestaurant)
                .Include(f => f.Commande!)
                    .ThenInclude(c => c.Lignes)
                        .ThenInclude(l => l.Plat)
                .FirstOrDefaultAsync(f => f.IdFacture == factureId)
                ?? throw new InvalidOperationException("Facture introuvable.");

            return facture.GenererPDF();
        }
    }
}
