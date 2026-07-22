using System;
using System.ComponentModel.DataAnnotations;

namespace TontineManager.Models
{
    public class MembreTontine
    {
        public int TontineId { get; set; }
        public virtual Tontine? Tontine { get; set; }

        public int UtilisateurId { get; set; }
        public virtual User? Utilisateur { get; set; }

        [Display(Name = "Ordre de passage")]
        [Range(1, 100, ErrorMessage = "L'ordre de passage doit être valide.")]
        public int OrdreTirage { get; set; } // Position dans le calendrier des tirages/tours

        [Display(Name = "Date d'intégration")]
        public DateTime DateIntegration { get; set; } = DateTime.Now;

        [Required]
        [StringLength(20)]
        public string Statut { get; set; } = "Actif"; // "Actif", "Suspendu"
    }
}
