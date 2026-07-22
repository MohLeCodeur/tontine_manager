using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TontineManager.Data;
using TontineManager.Models;

namespace TontineManager.Controllers
{
    public class AuthController : Controller
    {
        private readonly TontineDbContext _context;

        public AuthController(TontineDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string telephone, string password)
        {
            if (string.IsNullOrWhiteSpace(telephone) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("", "Veuillez saisir le numéro de téléphone et le mot de passe.");
                return View();
            }

            var cleanPhone = telephone.Trim();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Telephone == cleanPhone);

            if (user == null)
            {
                ModelState.AddModelError("", "Numéro de téléphone ou mot de passe incorrect.");
                return View();
            }

            var hasher = new PasswordHasher<User>();
            bool isValid = false;

            try
            {
                var verifyResult = hasher.VerifyHashedPassword(user, user.MotDePasseHash, password);
                isValid = verifyResult != PasswordVerificationResult.Failed;
            }
            catch (FormatException)
            {
                isValid = false;
            }
            catch (Exception)
            {
                isValid = false;
            }

            // Fallback: Check plain text password if entered manually in database
            if (!isValid && user.MotDePasseHash == password)
            {
                isValid = true;
                user.MotDePasseHash = hasher.HashPassword(user, password);
                await _context.SaveChangesAsync();
            }

            if (!isValid)
            {
                ModelState.AddModelError("", "Numéro de téléphone ou mot de passe incorrect.");
                return View();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.NomComplet),
                new Claim(ClaimTypes.MobilePhone, user.Telephone),
                new Claim(ClaimTypes.Role, user.Role ?? "Membre")
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity), authProperties);

            TempData["Success"] = $"Bienvenue {user.NomComplet} !";
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(User model, string password, string confirmPassword)
        {
            ModelState.Remove("MotDePasseHash");

            if (string.IsNullOrWhiteSpace(password) || password.Length < 4)
            {
                ModelState.AddModelError("", "Le mot de passe doit contenir au moins 4 caractères.");
            }

            if (password != confirmPassword)
            {
                ModelState.AddModelError("", "Les deux mots de passe ne correspondent pas.");
            }

            if (!string.IsNullOrWhiteSpace(model.Telephone))
            {
                model.Telephone = model.Telephone.Trim();
                if (await _context.Users.AnyAsync(u => u.Telephone == model.Telephone))
                {
                    ModelState.AddModelError("Telephone", "Ce numéro de téléphone est déjà enregistré.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var hasher = new PasswordHasher<User>();
            model.MotDePasseHash = hasher.HashPassword(model, password);
            model.Role = "Membre";
            model.DateInscription = DateTime.Now;

            _context.Users.Add(model);
            await _context.SaveChangesAsync();

            // Auto Sign In after registration
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, model.Id.ToString()),
                new Claim(ClaimTypes.Name, model.NomComplet),
                new Claim(ClaimTypes.MobilePhone, model.Telephone),
                new Claim(ClaimTypes.Role, model.Role)
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity));

            TempData["Success"] = "Votre compte a été créé avec succès !";
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Success"] = "Vous avez été déconnecté avec succès.";
            return RedirectToAction("Login", "Auth");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            TempData["Error"] = "Accès refusé. Vous n'avez pas la permission d'accéder à cette page.";
            return RedirectToAction("Login", "Auth");
        }
    }
}