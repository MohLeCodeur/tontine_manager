using System;
using System.Collections.Generic;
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
    public class TontineController : Controller
    {
        private readonly TontineDbContext _context;

        public TontineController(TontineDbContext context)
        {
            _context = context;
        }

        private int GetCurrentUserId()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claim, out var id) ? id : 0;
        }

        // GET: List of all tontines
        public async Task<IActionResult> Index()
        {
            var tontines = await _context.Tontines
                .Include(t => t.Membres)
                .Include(t => t.CreePar)
                .OrderByDescending(t => t.Id)
                .ToListAsync();

            ViewBag.CurrentUserId = GetCurrentUserId();
            return View(tontines);
        }

        // GET: Details of a specific tontine
        public async Task<IActionResult> Details(int id)
        {
            var tontine = await _context.Tontines
                .Include(t => t.CreePar)
                .Include(t => t.Membres)
                    .ThenInclude(m => m.Utilisateur)
                .Include(t => t.Cotisations)
                    .ThenInclude(c => c.Cotiseur)
                .Include(t => t.Versements)
                    .ThenInclude(v => v.Beneficiaire)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (tontine == null)
            {
                TempData["Error"] = "Tontine introuvable.";
                return RedirectToAction(nameof(Index));
            }

            int currentUserId = GetCurrentUserId();
            var currentMember = tontine.Membres.FirstOrDefault(m => m.UtilisateurId == currentUserId);
            bool isMember = currentMember != null;
            bool isAdmin = tontine.CreeParUserId == currentUserId || User.IsInRole("SuperAdmin");
            int totalRounds = tontine.Membres.Count(m => m.Statut == "Actif");
            if (totalRounds == 0) totalRounds = 1;

            ViewBag.IsMember = isMember;
            ViewBag.CurrentMember = currentMember;
            ViewBag.CurrentUserId = currentUserId;
            ViewBag.IsAdmin = isAdmin;
            ViewBag.TotalRounds = totalRounds;

            return View(tontine);
        }

        // GET: Create Tontine
        public IActionResult Create()
        {
            return View();
        }

        // POST: Create Tontine
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Tontine tontine)
        {
            int currentUserId = GetCurrentUserId();
            tontine.CreeParUserId = currentUserId;
            tontine.Statut = "EnAttente";

            if (!ModelState.IsValid)
            {
                return View(tontine);
            }

            _context.Tontines.Add(tontine);
            await _context.SaveChangesAsync();

            // Automatically add creator as member #1
            var creatorMember = new MembreTontine
            {
                TontineId = tontine.Id,
                UtilisateurId = currentUserId,
                OrdreTirage = 1,
                DateIntegration = DateTime.Now,
                Statut = "Actif"
            };
            _context.MembresTontines.Add(creatorMember);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Tontine créée avec succès ! Vous en êtes le premier membre.";
            return RedirectToAction(nameof(Details), new { id = tontine.Id });
        }

        // POST: Join a Tontine
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Join(int id)
        {
            int currentUserId = GetCurrentUserId();

            var tontine = await _context.Tontines
                .Include(t => t.Membres)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (tontine == null)
            {
                TempData["Error"] = "Tontine introuvable.";
                return RedirectToAction(nameof(Index));
            }

            var existingMember = tontine.Membres.FirstOrDefault(m => m.UtilisateurId == currentUserId);
            if (existingMember != null)
            {
                if (existingMember.Statut == "Actif")
                {
                    TempData["Error"] = "Vous êtes déjà membre actif de cette tontine.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                else if (existingMember.Statut == "EnAttente")
                {
                    TempData["Error"] = "Votre demande d'adhésion est déjà en attente de confirmation par le responsable.";
                    return RedirectToAction(nameof(Details), new { id });
                }
                else
                {
                    // Update existing record if was previously rejected
                    existingMember.Statut = "EnAttente";
                    existingMember.DateIntegration = DateTime.Now;
                }
            }
            else
            {
                var membre = new MembreTontine
                {
                    TontineId = tontine.Id,
                    UtilisateurId = currentUserId,
                    OrdreTirage = 0,
                    DateIntegration = DateTime.Now,
                    Statut = "EnAttente"
                };

                _context.MembresTontines.Add(membre);
            }

            if (tontine.Statut == "Terminee")
            {
                TempData["Error"] = "Cette tontine est déjà terminée.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Notify tontine creator
            if (tontine.CreeParUserId != currentUserId)
            {
                _context.Notifications.Add(new Notification
                {
                    UtilisateurId = tontine.CreeParUserId,
                    Message = $"{User.Identity?.Name ?? "Un membre"} a demandé à rejoindre votre tontine '{tontine.Nom}'.",
                    DateCreation = DateTime.Now,
                    EstLu = false
                });
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Votre demande d'adhésion a été soumise avec succès ! Elle est en attente de confirmation par le responsable.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Approve Member Request (Creator / Admin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveMember(int tontineId, int userId)
        {
            int currentUserId = GetCurrentUserId();

            var tontine = await _context.Tontines
                .Include(t => t.Membres)
                .FirstOrDefaultAsync(t => t.Id == tontineId);

            if (tontine == null)
            {
                TempData["Error"] = "Tontine introuvable.";
                return RedirectToAction(nameof(Index));
            }

            bool isAdmin = tontine.CreeParUserId == currentUserId || User.IsInRole("SuperAdmin");
            if (!isAdmin)
            {
                TempData["Error"] = "Vous n'avez pas l'autorisation de valider les membres de cette tontine.";
                return RedirectToAction(nameof(Details), new { id = tontineId });
            }

            var membre = tontine.Membres.FirstOrDefault(m => m.UtilisateurId == userId);
            if (membre == null)
            {
                TempData["Error"] = "Demande d'adhésion introuvable.";
                return RedirectToAction(nameof(Details), new { id = tontineId });
            }

            int nextOrder = (tontine.Membres.Where(m => m.Statut == "Actif").Max(m => (int?)m.OrdreTirage) ?? 0) + 1;
            membre.Statut = "Actif";
            membre.OrdreTirage = nextOrder;

            _context.Notifications.Add(new Notification
            {
                UtilisateurId = userId,
                Message = $"Bonne nouvelle ! Votre adhésion à la tontine '{tontine.Nom}' a été confirmée par le responsable.",
                DateCreation = DateTime.Now,
                EstLu = false
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = "Membre confirmé avec succès !";
            return RedirectToAction(nameof(Details), new { id = tontineId });
        }

        // POST: Reject Member Request (Creator / Admin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectMember(int tontineId, int userId)
        {
            int currentUserId = GetCurrentUserId();

            var tontine = await _context.Tontines
                .Include(t => t.Membres)
                .FirstOrDefaultAsync(t => t.Id == tontineId);

            if (tontine == null)
            {
                TempData["Error"] = "Tontine introuvable.";
                return RedirectToAction(nameof(Index));
            }

            bool isAdmin = tontine.CreeParUserId == currentUserId || User.IsInRole("SuperAdmin");
            if (!isAdmin)
            {
                TempData["Error"] = "Vous n'avez pas l'autorisation de réfuter les membres de cette tontine.";
                return RedirectToAction(nameof(Details), new { id = tontineId });
            }

            var membre = tontine.Membres.FirstOrDefault(m => m.UtilisateurId == userId);
            if (membre != null)
            {
                _context.MembresTontines.Remove(membre);

                _context.Notifications.Add(new Notification
                {
                    UtilisateurId = userId,
                    Message = $"Votre demande d'adhésion à la tontine '{tontine.Nom}' n'a pas été retenue.",
                    DateCreation = DateTime.Now,
                    EstLu = false
                });

                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "La demande d'adhésion a été refusée.";
            return RedirectToAction(nameof(Details), new { id = tontineId });
        }

        // POST: Generate Draw Order & Activate Tontine (Admin / Creator)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateDrawOrder(int id, string method)
        {
            int currentUserId = GetCurrentUserId();

            var tontine = await _context.Tontines
                .Include(t => t.Membres)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (tontine == null)
            {
                TempData["Error"] = "Tontine introuvable.";
                return RedirectToAction(nameof(Index));
            }

            bool isAdmin = tontine.CreeParUserId == currentUserId || User.IsInRole("SuperAdmin");
            if (!isAdmin)
            {
                TempData["Error"] = "Seul le créateur ou l'administrateur principal peut activer la tontine.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var members = tontine.Membres.Where(m => m.Statut == "Actif").ToList();

            if (!members.Any())
            {
                TempData["Error"] = "Impossible d'activer une tontine sans aucun membre confirmé.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (method == "aleatoire")
            {
                var rng = new Random();
                members = members.OrderBy(m => rng.Next()).ToList();
            }
            else
            {
                members = members.OrderBy(m => m.OrdreTirage).ThenBy(m => m.DateIntegration).ToList();
            }

            for (int i = 0; i < members.Count; i++)
            {
                members[i].OrdreTirage = i + 1;
            }

            tontine.Statut = "Active";

            // Remove previous versements if any
            var existingVersements = _context.Versements.Where(v => v.TontineId == id);
            _context.Versements.RemoveRange(existingVersements);

            // Generate Versement records for each tour
            decimal potTotalPerRound = tontine.MontantPart * members.Count;

            foreach (var member in members)
            {
                var versement = new Versement
                {
                    TontineId = tontine.Id,
                    BeneficiaireId = member.UtilisateurId,
                    NumeroTour = member.OrdreTirage,
                    MontantVerse = potTotalPerRound,
                    DateVersement = tontine.DateDebut.AddMonths(member.OrdreTirage - 1),
                    Statut = "EnAttente"
                };
                _context.Versements.Add(versement);

                _context.Notifications.Add(new Notification
                {
                    UtilisateurId = member.UtilisateurId,
                    Message = $"La tontine '{tontine.Nom}' a été activée ! Votre tour de tirage est le #{member.OrdreTirage}.",
                    DateCreation = DateTime.Now,
                    EstLu = false
                });
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Les tirages ont été effectués et la tontine est maintenant active !";
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Delete Tontine (Creator / SuperAdmin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            int currentUserId = GetCurrentUserId();

            var tontine = await _context.Tontines.FindAsync(id);
            if (tontine == null)
            {
                TempData["Error"] = "Tontine introuvable.";
                return RedirectToAction(nameof(Index));
            }

            bool isAdmin = tontine.CreeParUserId == currentUserId || User.IsInRole("SuperAdmin");
            if (!isAdmin)
            {
                TempData["Error"] = "Vous n'avez pas l'autorisation de supprimer cette tontine.";
                return RedirectToAction(nameof(Details), new { id });
            }

            _context.Tontines.Remove(tontine);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"La tontine '{tontine.Nom}' a été supprimée avec succès.";
            return RedirectToAction(nameof(Index));
        }
    }
}
