using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;

namespace RestaurantManagement.Services
{
    public class ReservationService
    {
        private readonly AppDbContext _context;

        public ReservationService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Reservation> CreerReservationAsync(Reservation reservation)
        {
            var table = await _context.TablesRestaurant.FindAsync(reservation.TableRestaurantId)
                ?? throw new InvalidOperationException("Table introuvable.");

            if (reservation.NbPersonnes > table.Capacite)
                throw new InvalidOperationException($"La table N°{table.Numero} a une capacité maximale de {table.Capacite} personnes.");

            _context.Reservations.Add(reservation);
            await _context.SaveChangesAsync();
            return reservation;
        }

        public async Task ConfirmerReservationAsync(int reservationId)
        {
            var reservation = await _context.Reservations
                .Include(r => r.TableRestaurant)
                .FirstOrDefaultAsync(r => r.IdReservation == reservationId)
                ?? throw new InvalidOperationException("Réservation introuvable.");

            var fenetreDebut = reservation.DateHeure.AddHours(-2);
            var fenetreFin = reservation.DateHeure.AddHours(2);

            var conflit = await _context.Reservations.AnyAsync(r =>
                r.IdReservation != reservation.IdReservation &&
                r.TableRestaurantId == reservation.TableRestaurantId &&
                r.Statut == "CONFIRMEE" &&
                r.DateHeure >= fenetreDebut &&
                r.DateHeure <= fenetreFin);

            if (conflit)
            {
                throw new InvalidOperationException(
                    $"Impossible de confirmer : la table N°{reservation.TableRestaurant?.Numero} possède déjà une réservation confirmée dans un créneau de ±2 heures.");
            }

            reservation.Confirmer();

            if (reservation.TableRestaurant != null && reservation.TableRestaurant.Statut == StatutTable.LIBRE)
            {
                reservation.TableRestaurant.ChangerStatut(StatutTable.RESERVEE);
            }

            await _context.SaveChangesAsync();
        }

        public async Task AnnulerReservationAsync(int reservationId)
        {
            var reservation = await _context.Reservations
                .Include(r => r.TableRestaurant)
                .FirstOrDefaultAsync(r => r.IdReservation == reservationId)
                ?? throw new InvalidOperationException("Réservation introuvable.");

            reservation.Annuler();
            await _context.SaveChangesAsync();
        }
    }
}
