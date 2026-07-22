using System;
using System.ComponentModel.DataAnnotations;

namespace TontineManager.Models
{
    public class Versement
    {
        public int Id { get; set; }

        [Required]
        public int TontineId { get; set; }
        public virtual Tontine? Tontine { get; set; }

        [Required]
        public int BeneficiaireId { get; set; }
        public virtual User? Beneficiaire { get; set; }

        [Required]
        [Display(Name = "Numéro du Tour")]
        public int NumeroTour { get; set; }

        [Required]
        [Display(Name = "Montant Versé (FCFA)")]
        public decimal MontantVerse { get; set; }

        [Required]
        [Display(Name = "Date du Versement")]
        public DateTime DateVersement { get; set; } = DateTime.Now;

        [Required]
        [StringLength(20)]
        [Display(Name = "Statut")]
        public string Statut { get; set; } = "EnAttente"; // "EnAttente", "Effectue"
    }
}
