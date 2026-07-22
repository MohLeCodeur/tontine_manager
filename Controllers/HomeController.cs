using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TontineManager.Data;
using TontineManager.Models;

namespace TontineManager.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly TontineDbContext _context;

        public HomeController(TontineDbContext context)
        {
            _context = context;
        }

        private int GetCurrentUserId()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claim, out var id) ? id : 0;
        }

        public async Task<IActionResult> Index()
        {
            int userId = GetCurrentUserId();

            var myParticipations = await _context.MembresTontines
                .Include(m => m.Tontine)
                    .ThenInclude(t => t.Membres)
                .Where(m => m.UtilisateurId == userId)
                .ToListAsync();

            var totalSaved = await _context.Cotisations
                .Where(c => c.CotiseurId == userId && c.Statut == "Valide")
                .SumAsync(c => (decimal?)c.MontantPaye) ?? 0m;

            var isUserAdmin = User.IsInRole("Admin");

            var pendingValidationsCount = await _context.Cotisations
                .Include(c => c.Tontine)
                .Where(c => c.Statut == "EnAttente" && (isUserAdmin || c.Tontine.CreeParUserId == userId))
                .CountAsync();

            var activeTontineIds = myParticipations
                .Where(m => m.Tontine != null && m.Tontine.Statut == "Active")
                .Select(m => m.TontineId)
                .ToList();

            var nextPaymentsCount = activeTontineIds.Count;

            var notifications = await _context.Notifications
                .Where(n => n.UtilisateurId == userId)
                .OrderByDescending(n => n.DateCreation)
                .Take(10)
                .ToListAsync();

            ViewBag.MyParticipations = myParticipations;
            ViewBag.PendingValidationsCount = pendingValidationsCount;
            ViewBag.TotalSaved = totalSaved;
            ViewBag.NextPaymentsCount = nextPaymentsCount;
            ViewBag.Notifications = notifications;

            return View();
        }

        public async Task<IActionResult> Notifications()
        {
            int userId = GetCurrentUserId();

            var notifications = await _context.Notifications
                .Where(n => n.UtilisateurId == userId)
                .OrderByDescending(n => n.DateCreation)
                .ToListAsync();

            var unread = notifications.Where(n => !n.EstLu).ToList();
            if (unread.Any())
            {
                foreach (var n in unread)
                {
                    n.EstLu = true;
                }
                await _context.SaveChangesAsync();
            }

            return View(notifications);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
