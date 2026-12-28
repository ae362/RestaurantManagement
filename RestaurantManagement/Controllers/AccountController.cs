using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;

namespace RestaurantManagement.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;

        public AccountController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string motDePasse, string? returnUrl = null)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(motDePasse))
            {
                TempData["Error"] = "Veuillez saisir votre adresse e-mail et votre mot de passe.";
                return View();
            }

            var employe = await _context.Employes
                .FirstOrDefaultAsync(e => e.Email.ToLower() == email.Trim().ToLower());

            if (employe == null || !employe.Authentifier(email.Trim(), motDePasse))
            {
                TempData["Error"] = "Identifiants invalides ou compte désactivé.";
                return View();
            }

            await SignInEmployeAsync(employe);

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectByRole(employe.Role);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DemoLogin(RoleEmploye role, string? email = null)
        {
            Employe? employe = null;

            if (!string.IsNullOrWhiteSpace(email))
            {
                employe = await _context.Employes
                    .FirstOrDefaultAsync(e => e.Email.ToLower() == email.Trim().ToLower() && e.Actif);
            }

            employe ??= await _context.Employes
                .FirstOrDefaultAsync(e => e.Role == role && e.Actif);

            if (employe == null)
            {
                TempData["Error"] = $"Aucun compte actif trouvé pour le rôle {role}.";
                return RedirectToAction(nameof(Login));
            }

            await SignInEmployeAsync(employe);
            return RedirectByRole(employe.Role);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        private async Task SignInEmployeAsync(Employe employe)
        {
            var displayName = string.IsNullOrWhiteSpace(employe.Nom)
                ? employe.Prenom
                : $"{employe.Prenom} {employe.Nom}";

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, employe.IdEmploye.ToString()),
                new(ClaimTypes.Name, displayName),
                new(ClaimTypes.Email, employe.Email),
                new(ClaimTypes.Role, employe.Role.ToString())
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
                });
        }

        private IActionResult RedirectByRole(RoleEmploye role)
        {
            return role switch
            {
                RoleEmploye.GERANT => RedirectToAction("Index", "Home"),
                RoleEmploye.SERVEUR => RedirectToAction("Index", "Commandes"),
                RoleEmploye.CUISINIER => RedirectToAction("Index", "Cuisine"),
                RoleEmploye.CAISSIER => RedirectToAction("Index", "Factures"),
                _ => RedirectToAction("Index", "Home")
            };
        }
    }
}
