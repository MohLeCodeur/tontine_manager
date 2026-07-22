using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TontineManager.Data;
using TontineManager.Models;

namespace TontineManager.Controllers
{
    [Authorize(Roles = "SuperAdmin")]
    public class AdminController : Controller
    {
        private readonly TontineDbContext _context;

        public AdminController(TontineDbContext context)
        {
            _context = context;
        }

        // GET: List all users (with optional search)
        public async Task<IActionResult> Users(string search)
        {
            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(u => u.NomComplet.ToLower().Contains(search) || u.Telephone.Contains(search) || (u.Email != null && u.Email.ToLower().Contains(search)));
            }

            var users = await query.OrderByDescending(u => u.Id).ToListAsync();
            ViewBag.Search = search;
            return View(users);
        }

        // GET: Create User
        public IActionResult CreateUser()
        {
            return View();
        }

        // POST: Create User
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(User model, string password)
        {
            ModelState.Remove("MotDePasseHash");

            if (string.IsNullOrWhiteSpace(password) || password.Length < 4)
            {
                ModelState.AddModelError("", "Le mot de passe doit contenir au moins 4 caractères.");
            }

            if (!string.IsNullOrWhiteSpace(model.Telephone))
            {
                model.Telephone = model.Telephone.Trim();
                if (await _context.Users.AnyAsync(u => u.Telephone == model.Telephone))
                {
                    ModelState.AddModelError("Telephone", "Ce numéro de téléphone est déjà utilisé par un autre compte.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var hasher = new PasswordHasher<User>();
            model.MotDePasseHash = hasher.HashPassword(model, password);
            model.DateInscription = DateTime.Now;

            _context.Users.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"L'utilisateur '{model.NomComplet}' a été créé avec succès !";
            return RedirectToAction(nameof(Users));
        }

        // GET: Edit User
        public async Task<IActionResult> EditUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                TempData["Error"] = "Utilisateur introuvable.";
                return RedirectToAction(nameof(Users));
            }
            return View(user);
        }

        // POST: Edit User
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(int id, User model, string? newPassword)
        {
            ModelState.Remove("MotDePasseHash");

            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                TempData["Error"] = "Utilisateur introuvable.";
                return RedirectToAction(nameof(Users));
            }

            if (!string.IsNullOrWhiteSpace(model.Telephone) && model.Telephone.Trim() != user.Telephone)
            {
                var cleanPhone = model.Telephone.Trim();
                if (await _context.Users.AnyAsync(u => u.Telephone == cleanPhone && u.Id != id))
                {
                    ModelState.AddModelError("Telephone", "Ce numéro de téléphone appartient déjà à un autre utilisateur.");
                }
                user.Telephone = cleanPhone;
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            user.NomComplet = model.NomComplet;
            user.Email = model.Email;
            user.Role = model.Role;

            if (!string.IsNullOrWhiteSpace(newPassword))
            {
                if (newPassword.Length < 4)
                {
                    ModelState.AddModelError("", "Le nouveau mot de passe doit contenir au moins 4 caractères.");
                    return View(model);
                }
                var hasher = new PasswordHasher<User>();
                user.MotDePasseHash = hasher.HashPassword(user, newPassword);
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Les informations de '{user.NomComplet}' ont été mises à jour avec succès !";
            return RedirectToAction(nameof(Users));
        }

        // POST: Delete User
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                TempData["Error"] = "Utilisateur introuvable.";
                return RedirectToAction(nameof(Users));
            }

            // Prevent SuperAdmin from deleting themselves
            var currentUserIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (currentUserIdStr != null && int.TryParse(currentUserIdStr, out int currentUserId) && currentUserId == id)
            {
                TempData["Error"] = "Vous ne pouvez pas supprimer votre propre compte SuperAdmin !";
                return RedirectToAction(nameof(Users));
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"L'utilisateur '{user.NomComplet}' a été supprimé.";
            return RedirectToAction(nameof(Users));
        }
    }
}
