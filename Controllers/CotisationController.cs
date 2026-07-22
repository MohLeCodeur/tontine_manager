using System;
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
    public class CotisationController : Controller
    {
        private readonly TontineDbContext _context;

        public CotisationController(TontineDbContext context)
        {
            _context = context;
        }

        private int GetCurrentUserId()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claim, out var id) ? id : 0;
        }

        // GET: Register payment
        [HttpGet]
        public async Task<IActionResult> Declarer(int tontineId, int tour)
        {
            var tontine = await _context.Tontines.FindAsync(tontineId);
            if (tontine == null)
            {
                TempData["Error"] = "Tontine introuvable.";
                return RedirectToAction("Index", "Tontine");
            }

            var model = new Cotisation
            {
                TontineId = tontineId,
                NumeroTour = tour > 0 ? tour : 1,
                MontantPaye = tontine.MontantPart,
                DatePaiement = DateTime.Now,
                MethodePaiement = "Orange Money"
            };

            ViewBag.TontineNom = tontine.Nom;
            ViewBag.MontantPart = tontine.MontantPart;
            return View(model);
        }

        // POST: Register payment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Declarer(Cotisation model)
        {
            int currentUserId = GetCurrentUserId();
            model.CotiseurId = currentUserId;
            model.Statut = "EnAttente";
            model.DatePaiement = DateTime.Now;

            var tontine = await _context.Tontines.FindAsync(model.TontineId);
            if (tontine == null)
            {
                TempData["Error"] = "Tontine introuvable.";
                return RedirectToAction("Index", "Tontine");
            }

            if (string.IsNullOrWhiteSpace(model.TransactionReference))
            {
                ModelState.AddModelError("TransactionReference", "La référence de la transaction est obligatoire.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.TontineNom = tontine.Nom;
                ViewBag.MontantPart = tontine.MontantPart;
                return View(model);
            }

            _context.Cotisations.Add(model);

            // Notify creator/admin
            if (tontine.CreeParUserId != currentUserId)
            {
                _context.Notifications.Add(new Notification
                {
                    UtilisateurId = tontine.CreeParUserId,
                    Message = $"{User.Identity?.Name ?? "Un membre"} a déclaré une cotisation de {model.MontantPaye:N0} FCFA pour le tour #{model.NumeroTour} de la tontine '{tontine.Nom}'.",
                    DateCreation = DateTime.Now,
                    EstLu = false
                });
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Votre déclaration de cotisation a été enregistrée avec succès ! Elle est en attente de validation.";
            return RedirectToAction("Details", "Tontine", new { id = model.TontineId });
        }

        // POST: Validate payment (Admin or Tontine Creator)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Valider(int id, string decision)
        {
            int currentUserId = GetCurrentUserId();

            var cotisation = await _context.Cotisations
                .Include(c => c.Tontine)
                    .ThenInclude(t => t.Membres)
                .Include(c => c.Cotiseur)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (cotisation == null)
            {
                TempData["Error"] = "Cotisation introuvable.";
                return RedirectToAction("Index", "Home");
            }

            bool isAdmin = User.IsInRole("Admin") || cotisation.Tontine?.CreeParUserId == currentUserId;
            if (!isAdmin)
            {
                TempData["Error"] = "Vous n'avez pas l'autorisation de valider cette cotisation.";
                return RedirectToAction("Details", "Tontine", new { id = cotisation.TontineId });
            }

            if (decision == "valider")
            {
                cotisation.Statut = "Valide";

                _context.Notifications.Add(new Notification
                {
                    UtilisateurId = cotisation.CotiseurId,
                    Message = $"Votre paiement de {cotisation.MontantPaye:N0} FCFA pour le tour #{cotisation.NumeroTour} de la tontine '{cotisation.Tontine?.Nom}' a été VALIDÉ.",
                    DateCreation = DateTime.Now,
                    EstLu = false
                });

                // Check if all members paid for this round to complete payout
                if (cotisation.Tontine != null)
                {
                    int totalMembers = cotisation.Tontine.Membres.Count;
                    int validatedCount = await _context.Cotisations
                        .CountAsync(c => c.TontineId == cotisation.TontineId && c.NumeroTour == cotisation.NumeroTour && c.Statut == "Valide");

                    if (validatedCount >= totalMembers && totalMembers > 0)
                    {
                        var versement = await _context.Versements
                            .FirstOrDefaultAsync(v => v.TontineId == cotisation.TontineId && v.NumeroTour == cotisation.NumeroTour);

                        if (versement != null)
                        {
                            versement.Statut = "Effectue";
                            _context.Notifications.Add(new Notification
                            {
                                UtilisateurId = versement.BeneficiaireId,
                                Message = $"Félicitations ! Toutes les cotisations du tour #{cotisation.NumeroTour} de '{cotisation.Tontine.Nom}' sont au complet. Le versement de {versement.MontantVerse:N0} FCFA est disponible.",
                                DateCreation = DateTime.Now,
                                EstLu = false
                            });
                        }
                    }
                }

                TempData["Success"] = "La cotisation a été validée avec succès.";
            }
            else
            {
                cotisation.Statut = "Rejete";

                _context.Notifications.Add(new Notification
                {
                    UtilisateurId = cotisation.CotiseurId,
                    Message = $"Votre paiement de {cotisation.MontantPaye:N0} FCFA pour le tour #{cotisation.NumeroTour} de la tontine '{cotisation.Tontine?.Nom}' a été REJETÉ.",
                    DateCreation = DateTime.Now,
                    EstLu = false
                });

                TempData["Success"] = "La cotisation a été rejetée.";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("Details", "Tontine", new { id = cotisation.TontineId });
        }
    }
}
