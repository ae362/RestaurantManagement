using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;
using RestaurantManagement.Services;

namespace RestaurantManagement.Controllers
{
    [Authorize(Roles = "GERANT,SERVEUR")]
    public class ReservationsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ReservationService _reservationService;

        public ReservationsController(AppDbContext context, ReservationService reservationService)
        {
            _context = context;
            _reservationService = reservationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var reservations = await _context.Reservations
                .Include(r => r.TableRestaurant)
                .OrderByDescending(r => r.DateHeure)
                .ToListAsync();

            ViewBag.Tables = await _context.TablesRestaurant
                .OrderBy(t => t.Numero)
                .ToListAsync();

            return View(reservations);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Creer(int tableRestaurantId, string nomClient, string telephoneClient, DateTime dateHeure, int nbPersonnes)
        {
            try
            {
                var reservation = new Reservation
                {
                    TableRestaurantId = tableRestaurantId,
                    NomClient = nomClient.Trim(),
                    TelephoneClient = telephoneClient.Trim(),
                    DateHeure = dateHeure,
                    NbPersonnes = nbPersonnes,
                    Statut = "EN_ATTENTE"
                };

                await _reservationService.CreerReservationAsync(reservation);
                TempData["Success"] = $"Réservation enregistrée pour {reservation.NomClient} (en attente de confirmation).";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirmer(int id)
        {
            try
            {
                await _reservationService.ConfirmerReservationAsync(id);
                TempData["Success"] = "Réservation confirmée avec succès.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Annuler(int id)
        {
            try
            {
                await _reservationService.AnnulerReservationAsync(id);
                TempData["Success"] = "Réservation annulée.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
